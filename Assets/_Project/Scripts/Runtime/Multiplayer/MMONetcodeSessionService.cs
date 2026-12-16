using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using RPGClone.CharacterSelection;
using RPGClone.Services;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace RPGClone.Multiplayer
{
    /// <summary>Every human joins the fixed realm; only the server process has authority.</summary>
    public static class MMONetcodeSessionService
    {
        private static Task<bool> connectionTask;
        private static readonly HashSet<ulong> PendingApprovals = new();
        public static event Action Changed;
        public static bool IsConnected => NetworkManager.Singleton != null &&
            (NetworkManager.Singleton.IsServer && NetworkManager.Singleton.IsListening || NetworkManager.Singleton.IsConnectedClient);
        public static bool IsHost => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
        public static bool IsClientOnly => NetworkManager.Singleton != null && NetworkManager.Singleton.IsClient && !NetworkManager.Singleton.IsServer;
        public static string SessionId => IsConnected ? MMORealmConfiguration.RealmId : string.Empty;
        public static string JoinCode => string.Empty;
        public static string LastError { get; private set; } = string.Empty;
        public static bool IsConnecting => connectionTask != null && !connectionTask.IsCompleted;

        // Compatibility names for existing consumers; neither entry point creates a host.
        public static void StartHost(string requestedSessionName = null) => Connect();
        public static void JoinByCode(string joinCode) => Connect();
        public static void Connect()
        {
            if (!IsConnecting) connectionTask = ConnectAsync();
        }
        public static Task<bool> WaitForConnectionAsync() => connectionTask ?? Task.FromResult(IsConnected);

        public static async Task DisconnectAsync()
        {
            NetworkManager manager = NetworkManager.Singleton;
            if (manager != null && !manager.IsServer)
            {
                MMONetcodeSharedSessionTransport.ResetRegistration();
                MMORealmMessages.ResetRegistration();
                manager.Shutdown();
                float deadline = Time.realtimeSinceStartup + 5f;
                while (manager.IsListening && Time.realtimeSinceStartup < deadline) await Task.Yield();
            }
            connectionTask = null;
            MMOGameplaySessionService.EndSession();
            Changed?.Invoke();
        }

        private static async Task<bool> ConnectAsync()
        {
            try
            {
                LastError = string.Empty;
                if (IsConnected) return true;
                if (MMORealmConfiguration.IsServerProcess) throw new InvalidOperationException("A realm server cannot log in as a player.");
                if (!MMOCharacterSession.HasSelectedCharacter) throw new InvalidOperationException("Select a character first.");
                await MMOUnityServicesBootstrap.EnsureAuthenticatedAsync();
                TicketResponse ticket = await MMORealmApi.SendAsync<TicketResponse>("/v1/ticket", new TicketRequest { characterId = MMOCharacterSession.SelectedCharacter.characterId });
                NetworkManager manager = EnsureNetworkManager();
                UnityTransport transport = (UnityTransport)manager.NetworkConfig.NetworkTransport;
                transport.SetConnectionData(MMORealmConfiguration.Address, MMORealmConfiguration.Port);
                transport.UseEncryption = true;
                transport.SetClientSecrets("rpg-realm", MMORealmConfiguration.PublicCertificate);
                manager.NetworkConfig.ConnectionData = Encoding.ASCII.GetBytes(ticket.ticket);
                MMONetcodeSharedSessionTransport.Initialize();
                MMORealmMessages.Initialize();
                if (!manager.StartClient()) throw new InvalidOperationException("The game connection could not start.");
                MMONetcodeSharedSessionTransport.Initialize();
                MMORealmMessages.Initialize();
                float deadline = Time.realtimeSinceStartup + 25f;
                while (!manager.IsConnectedClient && manager.IsListening && Time.realtimeSinceStartup < deadline) await Task.Yield();
                if (!manager.IsConnectedClient)
                {
                    string reason = manager.DisconnectReason;
                    manager.Shutdown();
                    throw new InvalidOperationException(string.IsNullOrWhiteSpace(reason) ? "The realm did not respond. Please retry." : reason);
                }
                MMOGameplaySessionService.CompleteUnityJoinedSession(MMORealmConfiguration.RealmId);
                MMONetcodeSharedSessionTransport.RequestSnapshotFromHost();
                Changed?.Invoke();
                return true;
            }
            catch (Exception exception)
            {
                MMONetcodeSharedSessionTransport.ResetRegistration();
                MMORealmMessages.ResetRegistration();
                if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown();
                LastError = exception.Message;
                Debug.LogError($"Realm connection failed: {LastError}");
                Changed?.Invoke();
                return false;
            }
        }

        public static void StartDedicatedServer()
        {
            if (!MMORealmConfiguration.IsServerProcess) throw new InvalidOperationException("Dedicated server startup requires -realmServer.");
            NetworkManager manager = EnsureNetworkManager();
            UnityTransport transport = (UnityTransport)manager.NetworkConfig.NetworkTransport;
            transport.SetConnectionData("127.0.0.1", MMORealmConfiguration.Port, "0.0.0.0");
            transport.UseEncryption = true;
            transport.SetServerSecrets(MMORealmConfiguration.ReadServerFile("realm.crt"), MMORealmConfiguration.ReadServerFile("realm.key"));
            manager.ConnectionApprovalCallback = ApproveConnection;
            MMONetcodeSharedSessionTransport.Initialize();
            MMORealmMessages.Initialize();
            if (!manager.StartServer()) throw new InvalidOperationException("Realm socket could not start.");
            MMONetcodeSharedSessionTransport.Initialize();
            MMORealmMessages.Initialize();
            MMOGameplaySessionService.CompleteUnityHostedSession(MMORealmConfiguration.RealmId, string.Empty);
            Changed?.Invoke();
        }

        private static async void ApproveConnection(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.Pending = true;
            response.CreatePlayerObject = false;
            ulong clientId = request.ClientNetworkId;
            try
            {
                NetworkManager manager = NetworkManager.Singleton;
                if (manager.ConnectedClientsIds.Count + PendingApprovals.Count >= MMORealmConfiguration.MaximumPlayers)
                    throw new InvalidOperationException("This realm is full (five players).");
                if (request.Payload == null || request.Payload.Length < 32 || request.Payload.Length > 64)
                    throw new InvalidOperationException("Invalid join ticket.");
                PendingApprovals.Add(clientId);
                MMORealmAdmission admission = await MMORealmApi.SendAsync<MMORealmAdmission>("/internal/consume", new TicketResponse { ticket = Encoding.ASCII.GetString(request.Payload) });
                MMORealmServer.StageAdmission(clientId, admission);
                response.Approved = true;
            }
            catch (Exception exception)
            {
                response.Approved = false;
                response.Reason = exception.Message;
            }
            finally
            {
                PendingApprovals.Remove(clientId);
                response.Pending = false;
            }
        }

        private static NetworkManager EnsureNetworkManager()
        {
            NetworkManager manager = NetworkManager.Singleton;
            if (manager == null)
            {
                GameObject root = new("Realm Network");
                UnityEngine.Object.DontDestroyOnLoad(root);
                manager = root.AddComponent<NetworkManager>();
            }
            manager.NetworkConfig ??= new NetworkConfig();
            manager.NetworkConfig.ProtocolVersion = MMORealmConfiguration.GameProtocolVersion;
            manager.NetworkConfig.NetworkTransport = manager.GetComponent<UnityTransport>() ?? manager.gameObject.AddComponent<UnityTransport>();
            // Leave room for multiple viewers and fragmented reliable gameplay traffic.
            UnityTransport transport = (UnityTransport)manager.NetworkConfig.NetworkTransport;
            transport.MaxPacketQueueSize = Mathf.Max(transport.MaxPacketQueueSize, 512);
            manager.NetworkConfig.EnableSceneManagement = false;
            manager.NetworkConfig.ConnectionApproval = true;
            manager.NetworkConfig.ClientConnectionBufferTimeout = 25;
            return manager;
        }

        [Serializable] private sealed class TicketRequest { public string characterId; }
        [Serializable] private sealed class TicketResponse { public string ticket; }
    }
}
