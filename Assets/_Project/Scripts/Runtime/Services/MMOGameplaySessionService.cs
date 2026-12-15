using System;
using System.Threading.Tasks;
using RPGClone.Characters;
using RPGClone.Multiplayer;
using RPGClone.Social;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGClone.Services
{
    public static class MMOGameplaySessionService
    {
        private static MMOPlayerRegistry playerRegistry;
        private static MMOLocalPlayerContext localPlayer;
        private static MMOPartyService partyService;

        public static event Action SessionChanged;

        public static string SessionId { get; private set; }
        public static string HostCharacterId { get; private set; }
        public static string SessionSceneName { get; private set; }
        public static string JoinCode { get; private set; }
        public static string LastError { get; private set; } = string.Empty;
        public static bool IsHosting => MMONetcodeSessionService.IsConnected && MMONetcodeSessionService.IsHost;
        public static bool IsHostAuthority => IsHosting;
        public static MMOPlayerRegistry Players => playerRegistry ??= new MMOPlayerRegistry();
        public static MMOLocalPlayerContext LocalPlayer => localPlayer ??= new MMOLocalPlayerContext(Players);
        public static MMOPartyService Party => partyService ??= new MMOPartyService();

        public static void StartHostedSession(string sessionName = null)
        {
            _ = StartHostedSessionAsync(sessionName);
        }

        public static async Task<bool> StartHostedSessionAsync(string sessionName = null)
        {
            if (!IsHosting)
            {
                ClearSessionState();
            }

            MMONetcodeSessionService.StartHost(sessionName);
            bool connectionCompleted = await MMONetcodeSessionService.WaitForConnectionAsync();
            bool hosted = connectionCompleted && MMONetcodeSessionService.IsConnected;
            LastError = hosted
                ? string.Empty
                : !string.IsNullOrWhiteSpace(MMONetcodeSessionService.LastError)
                    ? MMONetcodeSessionService.LastError
                    : "The dedicated realm connection was not established.";
            return hosted;
        }

        public static void JoinHostedSession(string sessionId, string sceneName, string hostCharacterId)
        {
            _ = JoinHostedSessionAsync(sessionId, sceneName, hostCharacterId);
        }

        public static async Task<bool> JoinHostedSessionAsync(string sessionId, string sceneName, string hostCharacterId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                return false;
            }

            MMONetcodeSessionService.JoinByCode(sessionId);
            bool connected = await MMONetcodeSessionService.WaitForConnectionAsync()
                && MMONetcodeSessionService.IsClientOnly;
            if (connected)
            {
                LastError = string.Empty;
                HostCharacterId = hostCharacterId ?? string.Empty;
                JoinCode = sessionId;
                SessionSceneName = string.IsNullOrWhiteSpace(sceneName) ? SceneManager.GetActiveScene().name : sceneName;
                return true;
            }

            string joinError = MMONetcodeSessionService.LastError;
            ClearSessionState();
            LastError = joinError;
            return false;
        }

        public static void CompleteUnityHostedSession(string sessionId, string joinCode)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                return;
            }

            MMOSharedSessionState.Reset();
            SessionId = sessionId;
            JoinCode = joinCode ?? string.Empty;
            SessionSceneName = SceneManager.GetActiveScene().name;
            SessionChanged?.Invoke();
        }

        public static void CompleteUnityJoinedSession(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                return;
            }

            MMOSharedSessionState.Reset();
            SessionId = sessionId;
            SessionSceneName = SceneManager.GetActiveScene().name;
            Players.Clear();
            LocalPlayer.ClearLocalPlayer();
            SessionChanged?.Invoke();
        }

        public static void EnsureHostedSession()
        {
            EnsureSession();
        }

        public static void RegisterLocalPlayer(GameObject playerObject, string characterId = null, string participantId = null)
        {
            EnsureSession();
            string resolvedParticipantId = !string.IsNullOrWhiteSpace(participantId)
                ? participantId
                : !string.IsNullOrWhiteSpace(MMOSocialIdentityService.SessionId)
                    ? MMOSocialIdentityService.SessionId
                    : MMOSocialIdentityService.AccountId;
            LocalPlayer.SetLocalPlayer(playerObject, resolvedParticipantId, characterId ?? string.Empty);
        }

        public static void UnregisterLocalPlayer(GameObject playerObject)
        {
            LocalPlayer.ClearLocalPlayer(playerObject);
        }

        public static void RegisterPlayerCharacter(
            MMOCharacterIdentity identity,
            string participantId,
            string characterId,
            bool isLocal,
            bool isHostAuthority)
        {
            EnsureSession();
            Players.Register(new MMOPlayerParticipant(participantId, characterId, isLocal, isHostAuthority, identity));
            if (isLocal && identity != null)
            {
                LocalPlayer.SetLocalPlayer(identity.gameObject, participantId, characterId);
            }
        }

        public static void UnregisterPlayerCharacter(MMOCharacterIdentity identity)
        {
            Players.Unregister(identity);
        }

        internal static void InvalidateSceneReferences()
        {
            LocalPlayer.InvalidateResolvedReferences();
        }

        private static void EnsureSession()
        {
            if (!MMORealmConfiguration.IsServerProcess && string.IsNullOrWhiteSpace(SessionId)
                && RPGClone.CharacterSelection.MMOCharacterSession.HasSelectedCharacter)
            {
                StartHostedSession();
            }
        }

        private static void ClearSessionState()
        {
            MMORealmGroups.Reset();
            SessionId = string.Empty;
            HostCharacterId = string.Empty;
            SessionSceneName = string.Empty;
            JoinCode = string.Empty;
            LastError = string.Empty;
            Players.Clear();
            LocalPlayer.ClearLocalPlayer();
            SessionChanged?.Invoke();
        }

        public static void EndSession()
        {
            ClearSessionState();
            MMOSharedSessionState.Reset();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            playerRegistry = new MMOPlayerRegistry();
            localPlayer = new MMOLocalPlayerContext(playerRegistry);
            partyService = new MMOPartyService();
            SessionId = string.Empty;
            HostCharacterId = string.Empty;
            SessionSceneName = string.Empty;
            JoinCode = string.Empty;
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
        }

        private static void OnActiveSceneChanged(Scene oldScene, Scene newScene)
        {
            InvalidateSceneReferences();
        }
    }
}
