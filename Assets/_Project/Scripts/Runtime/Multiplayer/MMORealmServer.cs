using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using RPGClone.CharacterSelection;
using RPGClone.Characters;
using RPGClone.Enemies;
using RPGClone.Player;
using RPGClone.PlayerInteraction;
using RPGClone.Quests;
using RPGClone.Services;
using RPGClone.Targeting;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGClone.Multiplayer
{
    [Serializable]
    public sealed class MMORealmAdmission
    {
        public string lease;
        public long revision;
        public MMORealmCharacterData characterData;
    }

    /// <summary>Owns actor lifetimes and durable checkpoints independently of any human player.</summary>
    public sealed class MMORealmServer : MonoBehaviour
    {
        private static MMORealmServer instance;
        private readonly Dictionary<ulong, MMORealmAdmission> admissions = new();
        private readonly Dictionary<ulong, MMORealmActor> actors = new();
        private readonly List<MMORealmActor> departing = new();
        private GameObject playerTemplate;
        private Vector3 spawnPosition;
        private float checkpointAt;
        private bool checkpointInFlight;
        private bool failed;
        private bool draining;
        private float nextControlCheck;
        private float nextHealthReport;
        public static IReadOnlyDictionary<ulong, MMORealmActor> Actors => instance.actors;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            Application.runInBackground = true;
            if (!MMORealmConfiguration.IsServerProcess) return;
            Application.targetFrameRate = 30;
            QualitySettings.vSyncCount = 0;
            GameObject root = new("Dedicated Realm");
            DontDestroyOnLoad(root);
            instance = root.AddComponent<MMORealmServer>();
            SceneManager.sceneLoaded += instance.OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != MMORealmConfiguration.WorldScene)
            {
                SceneManager.LoadScene(MMORealmConfiguration.WorldScene);
                return;
            }
            foreach (Unity.AI.Navigation.NavMeshSurface surface in FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (surface.navMeshData == null) throw new InvalidOperationException("The realm navigation surface has no baked data.");
                surface.gameObject.SetActive(true);
                surface.enabled = true;
                surface.AddData();
            }
            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) canvas.gameObject.SetActive(false);
            foreach (Camera camera in FindObjectsByType<Camera>(FindObjectsSortMode.None)) camera.enabled = false;
            foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) listener.enabled = false;
            MMOCharacterPersistenceAgent template = FindFirstObjectByType<MMOCharacterPersistenceAgent>();
            if (template == null) throw new InvalidOperationException("The world has no player actor template.");
            playerTemplate = template.gameObject;
            spawnPosition = playerTemplate.transform.position;
            playerTemplate.SetActive(false);
            gameObject.AddComponent<MMOSharedSessionReplicator>();
            StartCoroutine(StartRealmAfterSceneInitialization());
        }

        private IEnumerator StartRealmAfterSceneInitialization()
        {
            // NGO's generated message registration runs after the initial scene
            // loads. Starting from sceneLoaded runs before that registration.
            yield return null;
            try
            {
                MMONetcodeSessionService.StartDedicatedServer();
                NetworkManager.Singleton.OnClientConnectedCallback += OnConnected;
                NetworkManager.Singleton.OnClientDisconnectCallback += OnDisconnected;
                MMORealmMessages.Initialize();
                Debug.Log($"Dedicated realm ready: {MMORealmConfiguration.RealmId}, UDP {MMORealmConfiguration.Port}.");
            }
            catch (Exception exception)
            {
                failed = true;
                Debug.LogError("Realm startup failed: " + exception);
                Application.Quit(1);
            }
        }

        public static void StageAdmission(ulong clientId, MMORealmAdmission admission)
        {
            if (instance == null || instance.failed || instance.draining || admission?.characterData == null)
                throw new InvalidOperationException("The realm is not ready.");
            instance.admissions.Add(clientId, admission);
        }

        private void OnConnected(ulong clientId)
        {
            if (!admissions.Remove(clientId, out MMORealmAdmission admission))
            {
                NetworkManager.Singleton.DisconnectClient(clientId, "Missing authenticated character admission.");
                return;
            }
            GameObject actorObject = Instantiate(playerTemplate);
            actorObject.name = $"Realm Player - {admission.characterData.DisplayName}";
            actorObject.tag = "Untagged";
            Disable<MMOInputReader>(actorObject);
            Disable<MMOThirdPersonCamera>(actorObject);
            Disable<MMOTargetSelectionController>(actorObject);
            Disable<MMOGroundTargetingController>(actorObject);
            Disable<MMOInteractionCastController>(actorObject);
            MMORealmActor actor = actorObject.AddComponent<MMORealmActor>();
            actor.Initialize(clientId, admission, spawnPosition);
            actors.Add(clientId, actor);
            MMONetcodeSharedSessionTransport.BindAuthenticatedClient(clientId, actor.CharacterId);
            actorObject.SetActive(true);
            actor.PublishCharacter();
            MMORealmMessages.BroadcastGroups();
        }

        private static void Disable<T>(GameObject actor) where T : Behaviour
        {
            if (actor.TryGetComponent(out T component)) component.enabled = false;
        }

        private void OnDisconnected(ulong clientId)
        {
            if (admissions.Remove(clientId, out MMORealmAdmission pending)) _ = ReleaseAsync(pending.lease);
            if (!actors.Remove(clientId, out MMORealmActor actor)) return;
            MMORealmGroups.Disconnected(actor.CharacterId);
            actor.enabled = false;
            if (actor.TryGetComponent(out MMOPlayerMotor motor)) motor.enabled = false;
            actor.gameObject.SetActive(false);
            departing.Add(actor);
            checkpointAt = 0;
            MMOGameplaySessionService.UnregisterPlayerCharacter(actor.GetComponent<MMOCharacterIdentity>());
            MMOSharedSessionState.RemoveParticipant(MMORealmConfiguration.RealmId, actor.CharacterId);
        }

        private void Update()
        {
            if (failed || draining || playerTemplate == null) return;
            if (Time.unscaledTime >= nextHealthReport)
            {
                nextHealthReport = Time.unscaledTime + 10f;
                UnityEngine.AI.NavMeshAgent[] agents = FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None);
                int onMesh = 0;
                foreach (UnityEngine.AI.NavMeshAgent agent in agents) if (agent.enabled && agent.isOnNavMesh) onMesh++;
                HealthReport report = new() { ready = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening,
                    connectedPlayers = actors.Count, enemies = MMOEnemyController.ActiveEnemies.Count,
                    patrols = MMOPatrolWorld.Instance != null ? MMOPatrolWorld.Instance.Count : 0,
                    worldObjects = MMOSharedWorldObjectStateService.ActiveInteractables.Count, gameProtocol = MMORealmConfiguration.GameProtocolVersion,
                    navigationAgents = agents.Length, agentsOnNavMesh = onMesh, updatedUtc = DateTime.UtcNow.ToString("O") };
                File.WriteAllText("/var/lib/rpg-clone/realm-health.json", JsonUtility.ToJson(report));
            }
            if (Time.unscaledTime >= nextControlCheck)
            {
                nextControlCheck = Time.unscaledTime + 0.5f;
                string request = Path.Combine(Environment.GetEnvironmentVariable("HOME") ?? "/var/lib/rpg-clone", "shutdown.request");
                if (File.Exists(request))
                {
                    File.Delete(request);
                    _ = DrainAndStopAsync();
                    return;
                }
            }
            MMOPlayerInteractionService.Tick();
            MMORealmGroups.Tick();
            if (actors.Count != 0)
            {
                double now = NetworkManager.Singleton.ServerTime.Time;
                foreach (var actor in actors.Values) actor.AdvancePole(now);
                foreach (var actor in actors.Values) actor.RefreshTotems();
            }
            if (!checkpointInFlight && Time.unscaledTime >= checkpointAt)
            {
                checkpointAt = Time.unscaledTime + 2f;
                _ = CheckpointAsync();
            }
        }

        public static bool TryGetActor(ulong clientId, out MMORealmActor actor)
        {
            actor = null;
            return instance != null && !instance.failed && !instance.draining && instance.actors.TryGetValue(clientId, out actor);
        }

        public static void RequestCheckpoint() { if (instance != null) instance.checkpointAt = 0; }

        // Coalesce simultaneous mail transfers and bound extra full-realm saves.
        private float nextMailSave;
        public static void RequestMailCheckpoint()
        {
            if (instance) instance.checkpointAt = Mathf.Min(instance.checkpointAt, instance.nextMailSave);
        }

        private async Task CheckpointAsync()
        {
            List<MMORealmActor> capturedActors = new(actors.Values);
            capturedActors.AddRange(departing);
            HashSet<MMORealmActor> departuresAtCapture = new(departing);
            if (capturedActors.Count == 0) return;
            checkpointInFlight = true;
            nextMailSave = Time.unscaledTime + .5f;
            try
            {
                Checkpoint request = new() { checkpointId = Guid.NewGuid().ToString("N") };
                foreach (MMORealmActor actor in capturedActors)
                    request.actors.Add(new ActorCheckpoint { lease = actor.Admission.lease, revision = actor.Admission.revision, mail = actor.Mail.Pending, characterData = actor.Capture() });
                var result = await MMORealmApi.SendAsync<OkResponse>("/internal/checkpoint", request);
                for (int i = 0; i < capturedActors.Count; i++)
                {
                    var actor = capturedActors[i];
                    actor.Admission.revision++;
                    // Retire the transfer even if logout raced the save. The final departure
                    // checkpoint must not submit the same parcel or claim a second time.
                    var connected = TryGetActor(actor.ClientId, out var current) && current == actor;
                    actor.Mail.Saved(connected ? actor : null, request.actors[i].mail,
                        result.unread?.Length == capturedActors.Count ? result.unread[i] : null);
                    if (!departuresAtCapture.Contains(actor) || !departing.Remove(actor)) continue;
                    await ReleaseAsync(actor.Admission.lease);
                    Destroy(actor.gameObject);
                }
            }
            catch (Exception exception)
            {
                failed = true;
                Debug.LogError($"Realm persistence failed; stopping to prevent divergent character state: {exception.Message}");
                NetworkManager.Singleton.Shutdown();
                Application.Quit(1);
            }
            finally { checkpointInFlight = false; }
        }

        private async Task DrainAndStopAsync()
        {
            draining = true;
            foreach (MMORealmActor actor in new List<MMORealmActor>(actors.Values)) actor.gameObject.SetActive(false);
            foreach (MMOEnemyController enemy in new List<MMOEnemyController>(MMOEnemyController.ActiveEnemies)) enemy.gameObject.SetActive(false);
            NetworkManager.Singleton.Shutdown();
            while (checkpointInFlight) await Task.Yield();
            await CheckpointAsync();
            Debug.Log("Realm stopped after its final durable checkpoint.");
            Application.Quit(failed ? 1 : 0);
        }

        private static Task<OkResponse> ReleaseAsync(string lease) => MMORealmApi.SendAsync<OkResponse>("/internal/release", new ReleaseRequest { lease = lease });
        [Serializable] private sealed class ReleaseRequest { public string lease; }
        [Serializable] private sealed class OkResponse { public bool ok; public string[] unread; }
        [Serializable] private sealed class Checkpoint { public string checkpointId; public List<ActorCheckpoint> actors = new(); }
        [Serializable] private sealed class ActorCheckpoint { public MMOMailTransfer mail; public string lease; public long revision; public MMORealmCharacterData characterData; }
        [Serializable] private sealed class HealthReport { public bool ready; public int connectedPlayers; public int enemies; public int worldObjects; public int gameProtocol; public int patrols; public int navigationAgents; public int agentsOnNavMesh; public string updatedUtc; }
    }

}
