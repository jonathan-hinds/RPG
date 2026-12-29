using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RPGClone.CharacterSelection;
using RPGClone.Characters;
using RPGClone.Player;
using RPGClone.Services;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace RPGClone.Multiplayer
{
    [Serializable]
    public sealed class MMORealmCommand
    {
        public string requestId;
        public string kind;
        public string id;
        public string target;
        public string choice;
        public int index;
        public int otherIndex;
        public int quantity;
        public int stackCount;
        public int bankRevision;
        public long mailSequence;
        public MMOLetter letter;
        public bool flag;
        public Vector3SaveData position;
        public List<MMOActionBarSlotSaveData> actionBarSlots;
    }

    [Serializable]
    public sealed class MMORealmInput
    {
        public uint sequence;
        public int lifeRevision;
        public float forward;
        public float strafe;
        public float turn;
        public float yaw;
        public float pitch;
        // Cosmetic intent only. Item transfers still require a validated loot command.
        public bool lootWindowOpen;
        public bool interactionCasting;
        public bool ascend;
        public bool descend;
        public bool jump;
        public bool facingCamera;
        public uint jumpSequence;
    }

    public static class MMORealmMessages
    {
        private const string CommandMessage = "realm_command_v1";
        private const string BreathMessage = "realm_breath_v1";
        private const string StatisticsMessage = "realm_statistics_v1";
        public static float BreathSeconds { get; private set; } = Water.MMOBreath.Capacity;
        private const string InputMessage = "realm_input_v1";
        private const string ResultMessage = "realm_result_v1";
        private const string GroupMessage = "realm_groups_v1";
        private const string ResourceMessage = "realm_resources_v1";
        private const string PatrolMessage = "realm_patrol_v1";
        private static NetworkManager registered;
        private static uint sequence;
        private static uint jumpSequence;
        private static float nextInputTime;
        private static bool jumpQueued;
        private static readonly Dictionary<ulong, RateLimit> Limits = new();
        private static readonly Dictionary<string, TaskCompletionSource<bool>> PendingResults = new();
        public static event Action<string, string, MMOMailResult> MailResult;
        public static bool HasUnreadMail { get; private set; }
        internal static event Action<MMOCharacterStatistics> StatisticsReceived;
        public static event Action<string> CommandFailed;
        public static event Action<string, string, Inventory.MMOBankData> BankResult;

        public static void Initialize()
        {
            NetworkManager manager = NetworkManager.Singleton;
            if (manager == null || manager.CustomMessagingManager == null || manager == registered) return;
            registered = manager;
            manager.CustomMessagingManager.RegisterNamedMessageHandler(CommandMessage, OnCommand);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(InputMessage, OnInput);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(ResultMessage, OnResult);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(GroupMessage, OnGroups);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(PatrolMessage, OnPatrol);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(ResourceMessage, OnResources);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(BreathMessage, OnBreath);
            manager.CustomMessagingManager.RegisterNamedMessageHandler(StatisticsMessage, OnStatistics);
            manager.OnClientDisconnectCallback += OnDisconnected;
        }

        public static void ResetRegistration()
        {
            if (registered != null && registered.CustomMessagingManager != null)
            {
                registered.CustomMessagingManager.UnregisterNamedMessageHandler(CommandMessage);
                registered.CustomMessagingManager.UnregisterNamedMessageHandler(InputMessage);
                registered.CustomMessagingManager.UnregisterNamedMessageHandler(ResultMessage);
                registered.CustomMessagingManager.UnregisterNamedMessageHandler(GroupMessage);
                registered.CustomMessagingManager.UnregisterNamedMessageHandler(PatrolMessage);
                registered.CustomMessagingManager.UnregisterNamedMessageHandler(ResourceMessage);
                registered.CustomMessagingManager.UnregisterNamedMessageHandler(BreathMessage);
                registered.CustomMessagingManager.UnregisterNamedMessageHandler(StatisticsMessage);
                registered.OnClientDisconnectCallback -= OnDisconnected;
            }
            registered = null;
            HasUnreadMail = false;
            BreathSeconds = Water.MMOBreath.Capacity;
            foreach (TaskCompletionSource<bool> completion in PendingResults.Values) completion.TrySetResult(false);
            PendingResults.Clear();
            Limits.Clear();
            jumpQueued = false;
            jumpSequence = 0;
            nextInputTime = 0;
        }

        private static void OnDisconnected(ulong id)
        {
            Limits.Remove(id);
            HasUnreadMail = false;
            if (!MMORealmConfiguration.IsServerProcess) MMORealmGroups.Reset();
        }

        public static bool SendCommand(MMORealmCommand command)
        {
            Initialize();
            if (!MMONetcodeSessionService.IsConnected || !MMONetcodeSessionService.IsClientOnly) return false;
            command.requestId ??= Guid.NewGuid().ToString("N");
            Send(CommandMessage, NetworkManager.ServerClientId, command, NetworkDelivery.ReliableFragmentedSequenced);
            return true;
        }

        public static async Task<bool> SendAndWaitAsync(MMORealmCommand command)
        {
            command.requestId = Guid.NewGuid().ToString("N");
            TaskCompletionSource<bool> completion = new();
            PendingResults[command.requestId] = completion;
            try
            {
                if (!SendCommand(command)) return false;
                float deadline = Time.realtimeSinceStartup + 10f;
                while (!completion.Task.IsCompleted && Time.realtimeSinceStartup < deadline) await Task.Yield();
                return completion.Task.IsCompleted && await completion.Task;
            }
            finally { PendingResults.Remove(command.requestId); }
        }

        [Serializable] private sealed class BreathUpdate { public float seconds; }

        public static void SendBreath(ulong owner, float seconds) =>
            Send(BreathMessage, owner, new BreathUpdate { seconds = seconds }, NetworkDelivery.ReliableSequenced);

        private static void OnBreath(ulong sender, FastBufferReader reader)
        {
            if (!NetworkManager.Singleton.IsServer && sender == NetworkManager.ServerClientId &&
                TryRead(reader, out BreathUpdate update)) BreathSeconds = update.seconds;
        }

        public static uint SendInput(MMOInputState input, float yaw, float pitch = 0, int lifeRevision = 0)
        {
            Initialize();
            jumpQueued |= input.JumpPressed;
            if (input.JumpPressed) jumpSequence++;
            if (!MMONetcodeSessionService.IsConnected || Time.unscaledTime < nextInputTime) return 0;
            nextInputTime = Time.unscaledTime + 0.05f;
            Send(InputMessage, NetworkManager.ServerClientId, new MMORealmInput
            {
                lifeRevision = lifeRevision, sequence = ++sequence, forward = input.Forward, strafe = input.Strafe, turn = input.Turn,
                lootWindowOpen = UI.MMOLootWindowPresenter.IsLooting,
                interactionCasting = MMOGameplaySessionService.LocalPlayer.TryGetComponent(
                    out Quests.MMOInteractionCastController caster) && caster.IsCasting,
                ascend = input.Ascend, descend = input.Descend, pitch = pitch,
                jump = jumpQueued, jumpSequence = jumpSequence, yaw = yaw, facingCamera = input.RightMouseHeld
            }, NetworkDelivery.UnreliableSequenced);
            jumpQueued = false;
            return sequence;
        }

        private static void OnInput(ulong clientId, FastBufferReader reader)
        {
            if (!NetworkManager.Singleton.IsServer || !MMORealmServer.TryGetActor(clientId, out MMORealmActor actor)
                || !Allow(clientId, true) || !TryRead(reader, out MMORealmInput input)) return;
            if (!Finite(input.forward) || !Finite(input.strafe) || !Finite(input.turn) || !Finite(input.yaw) || !Finite(input.pitch)) return;
            actor.ReceiveInput(input);
        }

        private static void OnCommand(ulong clientId, FastBufferReader reader)
        {
            if (!NetworkManager.Singleton.IsServer || !MMORealmServer.TryGetActor(clientId, out MMORealmActor actor)
                || !Allow(clientId, false) || !TryRead(reader, out MMORealmCommand command)) return;
            string failure = null;
            try
            {
                if (string.IsNullOrWhiteSpace(command.requestId) || command.requestId.Length != 32
                    || !actor.RememberCommand(command.requestId)) return;
                if (command.kind?.StartsWith("mail.", StringComparison.Ordinal) == true)
                {
                    _ = actor.Mail.Execute(actor, command);
                    return;
                }
                if (command.kind == "gather.release")
                {
                    actor.GetComponent<Crafting.MMOCrafting>().ReleaseGather(command.id);
                    return;
                }
                if (command.kind == "resources.sync")
                {
                    var limit = Limits[clientId];
                    if (Time.unscaledTime >= limit.nextResourceSync && Crafting.MMOGatheringWorld.Instance)
                    {
                        limit.nextResourceSync = Time.unscaledTime + 2;
                        Send(ResourceMessage, clientId, Crafting.MMOGatheringWorld.Instance.Capture(), NetworkDelivery.ReliableFragmentedSequenced);
                    }
                    return;
                }
                if (!MMORealmCommandRouter.Execute(actor, command, out failure))
                    failure ??= "That action is not available.";
                else
                {
                    actor.PublishCharacter();
                    MMORealmServer.RequestCheckpoint();
                }
            }
            catch (Exception exception)
            {
                Debug.LogError($"Realm command '{command.kind}' failed: {exception}");
                failure = "The realm could not perform that action.";
            }
            Send(ResultMessage, clientId, new CommandResult
            {
                requestId = command.requestId, error = failure,
                bank = command.kind?.StartsWith("bank.", StringComparison.Ordinal) == true && failure == null
                    ? JsonUtility.ToJson(actor.Bank.Capture()) : null
            }, NetworkDelivery.ReliableFragmentedSequenced);
        }

        public static void MailReply(MMORealmActor actor, string request, string error,
            MMOMailResult mail = null, bool unread = false)
        {
            try
            {
                Send(ResultMessage, actor.ClientId, new CommandResult { isMail = true, requestId = request,
                    error = error, mail = mail, unread = unread }, NetworkDelivery.ReliableFragmentedSequenced);
            }
            catch (Exception e)
            {
                // A client disconnect during notification must never abort a durable checkpoint.
                Debug.LogWarning("Could not deliver mail update: " + e.Message);
            }
        }

        // The client can only toggle its own subscription. The actor coalesces
        // changes at the existing 0.5 s cadence, without triggering a save.
        internal static void WatchStatistics(bool open)
        {
            if (!MMONetcodeSessionService.IsConnected || !MMONetcodeSessionService.IsClientOnly) return;
            using FastBufferWriter writer = new(1, Allocator.Temp);
            writer.WriteValueSafe((byte)(open ? 1 : 0));
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(
                StatisticsMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
        }

        internal static void SendStatistics(ulong owner, MMOCharacterStatistics totals)
        {
            using FastBufferWriter writer = new(FastBufferWriter.GetWriteSize<MMOCharacterStatistics>(), Allocator.Temp);
            writer.WriteValueSafe(totals);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(
                StatisticsMessage, owner, writer, NetworkDelivery.ReliableSequenced);
        }

        private static void OnStatistics(ulong sender, FastBufferReader reader)
        {
            int size = reader.Length - reader.Position;
            if (NetworkManager.Singleton.IsServer)
            {
                if (size != 1 || !MMORealmServer.TryGetActor(sender, out var actor)) return;
                reader.ReadValueSafe(out byte open);
                if (open <= 1) actor.Statistics.SetVisible(open == 1);
            }
            else if (sender == NetworkManager.ServerClientId && size == FastBufferWriter.GetWriteSize<MMOCharacterStatistics>())
            {
                reader.ReadValueSafe(out MMOCharacterStatistics totals);
                StatisticsReceived?.Invoke(totals);
            }
        }

        internal static void GatheringFailed(MMORealmActor actor, string reason) =>
            Send(ResultMessage, actor.ClientId, new CommandResult { error = reason },
                NetworkDelivery.ReliableFragmentedSequenced);

        internal static void OfferLoot(MMORealmActor actor, Loot.MMOGatherOffer offer) =>
            Send(ResultMessage, actor.ClientId, new CommandResult { gather = offer },
                NetworkDelivery.ReliableFragmentedSequenced);

        private static void OnResult(ulong clientId, FastBufferReader reader)
        {
            if (NetworkManager.Singleton.IsServer || clientId != NetworkManager.ServerClientId || !TryRead(reader, out CommandResult result)) return;
            if (!string.IsNullOrEmpty(result.gather?.id))
            {
                result.gather.Present();
                return;
            }
            if (result.isMail)
            {
                if (string.IsNullOrEmpty(result.requestId)) HasUnreadMail = result.unread;
                MailResult?.Invoke(result.requestId, result.error, result.mail);
                return;
            }
            if (!string.IsNullOrEmpty(result.bank) || !string.IsNullOrEmpty(result.error))
                BankResult?.Invoke(result.requestId, result.error, string.IsNullOrEmpty(result.bank)
                    ? null : JsonUtility.FromJson<Inventory.MMOBankData>(result.bank));
            if (!string.IsNullOrWhiteSpace(result.requestId) && PendingResults.TryGetValue(result.requestId, out TaskCompletionSource<bool> completion))
                completion.TrySetResult(string.IsNullOrEmpty(result.error));
            if (!string.IsNullOrEmpty(result.error))
            {
                Debug.LogWarning(result.error);
                CommandFailed?.Invoke(result.error);
            }
        }

        // Route zero requests the current clocks after the client has loaded the world.
        public static void RequestPatrol(byte id, bool talking)
        {
            if (!MMONetcodeSessionService.IsConnected || !MMONetcodeSessionService.IsClientOnly) return;
            using FastBufferWriter writer = new(2, Allocator.Temp);
            writer.WriteValueSafe(id);
            writer.WriteValueSafe((byte)(talking ? 1 : 0));
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(
                PatrolMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
        }

        private static void OnPatrol(ulong sender, FastBufferReader reader)
        {
            if (MMOPatrolWorld.Instance == null) return;
            if (NetworkManager.Singleton.IsServer)
            {
                if (reader.Length - reader.Position != 2 || !MMORealmServer.TryGetActor(sender, out var actor)
                    || !Allow(sender, false)) return;
                reader.ReadValueSafe(out byte id);
                reader.ReadValueSafe(out byte talking);
                if (id == 0)
                {
                    var limit = Limits[sender];
                    if (Time.unscaledTime < limit.nextPatrolSync) return;
                    limit.nextPatrolSync = Time.unscaledTime + 2f;
                }
                MMOPatrolWorld.Instance.HandleRequest(actor, id, talking == 1);
            }
            else if (sender == NetworkManager.ServerClientId && TryRead(reader, out PatrolUpdate update))
            {
                MMOPatrolWorld.Instance.Apply(update.schedule);
            }
        }

        [Serializable] private sealed class PatrolUpdate { public MMOPatrolSchedule schedule; }

        internal static void SendPatrol(ulong client, MMOPatrolSchedule schedule) =>
            Send(PatrolMessage, client, new PatrolUpdate { schedule = schedule }, NetworkDelivery.ReliableSequenced);

        internal static void BroadcastResources()
        {
            var manager = NetworkManager.Singleton;
            if (!manager || !manager.IsServer) return;
            var state = Crafting.MMOGatheringWorld.Instance.Capture();
            foreach (ulong client in manager.ConnectedClientsIds)
                Send(ResourceMessage, client, state, NetworkDelivery.ReliableFragmentedSequenced);
        }

        private static void OnResources(ulong sender, FastBufferReader reader)
        {
            if (NetworkManager.Singleton.IsServer || sender != NetworkManager.ServerClientId ||
                !Crafting.MMOGatheringWorld.Instance || !TryRead(reader, out Crafting.MMOGatheringSnapshot state)) return;
            Crafting.MMOGatheringWorld.Instance.Apply(state);
        }

        public static void BroadcastGroups()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
            foreach (ulong client in NetworkManager.Singleton.ConnectedClientsIds)
                Send(GroupMessage, client, MMORealmGroups.State, NetworkDelivery.ReliableFragmentedSequenced);
        }

        private static void OnGroups(ulong clientId, FastBufferReader reader)
        {
            if (NetworkManager.Singleton.IsServer || clientId != NetworkManager.ServerClientId || !TryRead(reader, out MMORealmGroupState snapshot)) return;
            MMORealmGroups.Apply(snapshot);
        }

        private static bool TryRead<T>(FastBufferReader reader, out T value) where T : class
        {
            value = null;
            if (reader.Length > 65536) return false;
            try
            {
                reader.ReadValueSafe(out string json);
                value = JsonUtility.FromJson<T>(json);
                return value != null;
            }
            catch (Exception) { return false; }
        }

        private static void Send(string name, ulong target, object payload, NetworkDelivery delivery)
        {
            string json = JsonUtility.ToJson(payload);
            int capacity = json.Length * sizeof(char) + 8;
            if (capacity > 65536) throw new InvalidOperationException("Realm command exceeds the message size limit.");
            using FastBufferWriter writer = new(capacity, Allocator.Temp);
            writer.WriteValueSafe(json);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(name, target, writer, delivery);
        }

        private static bool Allow(ulong clientId, bool input)
        {
            if (!Limits.TryGetValue(clientId, out RateLimit limit)) Limits[clientId] = limit = new RateLimit();
            float now = Time.unscaledTime;
            if (now - limit.window >= 1f) { limit.window = now; limit.inputs = 0; limit.commands = 0; }
            return input ? ++limit.inputs <= 50 : ++limit.commands <= 30;
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private sealed class RateLimit { public float window; public int inputs; public int commands; public float nextPatrolSync, nextResourceSync; }
        [Serializable] private sealed class CommandResult { public Loot.MMOGatherOffer gather; public bool isMail, unread; public MMOMailResult mail; public string bank; public string requestId; public string error; }
    }

    /// <summary>Routes intentions; projection restores never submit commands.</summary>
    public static class MMORealmCommands
    {
        private static int projectionDepth;
        public static bool IsProjecting => projectionDepth > 0;
        public static bool ShouldRoute(Component owner) => !MMORealmConfiguration.IsServerProcess && projectionDepth == 0
            && MMOCharacterSession.HasSelectedCharacter && owner != null
            && owner.gameObject == MMOGameplaySessionService.LocalPlayer.PlayerObject;
        public static bool Send(string kind, string id = null, int index = 0, int otherIndex = 0, string target = null, string choice = null, bool flag = false, Vector3? position = null)
            => MMORealmMessages.SendCommand(new MMORealmCommand { kind = kind, id = id, index = index, otherIndex = otherIndex,
                target = target, choice = choice, flag = flag, position = new Vector3SaveData(position ?? Vector3.zero) });
        public static IDisposable Projection() { projectionDepth++; return new ProjectionScope(); }
        private sealed class ProjectionScope : IDisposable { public void Dispose() { projectionDepth--; } }
    }
}
