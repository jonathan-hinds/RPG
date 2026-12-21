using System.Collections.Generic;
using RPGClone.Multiplayer;
using RPGClone.Services;
using RPGClone.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RPGClone.Characters
{
    public sealed class MMOPatrolWorld : MonoBehaviour
    {
        public const float TalkRange = 5f;
        public const float CloseRange = TalkRange + .75f;
        private const float VisibleRange = 135f;
        private const float LeaseSeconds = 15f;
        private const float CullInterval = .5f;

        private sealed class Patrol
        {
            public MMOHighlandPatrols.Walker Walker;
            public MMOPatrolSchedule Schedule;
            public readonly List<(MMORealmActor actor, double until)> Visitors = new();
            public Transform Visual;
            public double NextCheck;
        }

        public static MMOPatrolWorld Instance { get; private set; }
        private readonly Dictionary<byte, Patrol> patrols = new();
        private Terrain terrain;
        private GameObject prefab;
        private bool connected;
        public int Count => patrols.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Experimental_ClassicInspiredWorld" || Instance != null) return;
            var root = new GameObject("Highland patrols");
            SceneManager.MoveGameObjectToScene(root, scene);
            Instance = root.AddComponent<MMOPatrolWorld>();
            Instance.terrain = Terrain.activeTerrain;
            root.AddComponent<Crafting.MMOGatheringWorld>();
            Instance.PlaceTrainer(Crafting.MMOProfession.Herbalism, OathfireHerbalistLocation,
                new MMOHighlandPatrols.Walker(35, "Nema", "Herbalism Trainer", "", "hair_chestnut",
                    "reedbank_jerkin", "heatherwind_handwraps", "heatherwind_breeches", "reedbank_treads", null));
            Instance.PlaceTrainer(Crafting.MMOProfession.Cooking, OathfireCookLocation,
                new MMOHighlandPatrols.Walker(33, "Morga", "Cooking Trainer", "", "hair_copper",
                    "heatherwind_tunic", "threadbare_cloth_gloves", "reedbank_leggings", "reedbank_treads", null));
            Instance.PlaceTrainer(Crafting.MMOProfession.Skinning, OathfireSkinnerLocation,
                new MMOHighlandPatrols.Walker(34, "Kavra", "Skinning Trainer", "", "hair_dark_brown",
                    "wolfpelt_vest", "wolfpelt_grips", "duskhide_leggings", "duskhide_treads", null));
            foreach (var walker in MMOHighlandPatrols.Create())
                Instance.patrols.Add(walker.Id, new Patrol { Walker = walker, Schedule = new MMOPatrolSchedule { id = walker.Id } });
        }

        public static readonly Vector3 OathfireHerbalistLocation = new(2078, 0, 451);
        public static readonly Vector3 OathfireCookLocation = new(2078, 0, 460);

        public static readonly Vector3 OathfireSkinnerLocation = new(2077, 0, 454.9f);

        private void PlaceTrainer(Crafting.MMOProfession job, Vector3 position, MMOHighlandPatrols.Walker trainer)
        {
            if (!terrain || !job) return;
            position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
            Transform visual = CreateVisual(trainer, position);
            visual.rotation = Quaternion.Euler(0, -100, 0);
            visual.gameObject.SetActive(false);
            visual.gameObject.AddComponent<Trainers.MMOClassTrainerNpc>()
                .ConfigureProfession("oathfire_" + job.id, trainer.Name, job);
            visual.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private Vector3 Position(Patrol patrol, double now, out Vector2 facing)
        {
            Vector2 point = patrol.Walker.Route.Sample(patrol.Walker.StartSeconds + patrol.Schedule.Elapsed(now), out facing);
            Vector3 position = new(point.x, 0, point.y);
            position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
            return position;
        }

        private void Update()
        {
            if (!MMONetcodeSessionService.IsConnected || terrain == null)
            {
                if (connected)
                {
                    foreach (var patrol in patrols.Values)
                    {
                        if (patrol.Visual != null) patrol.Visual.gameObject.SetActive(false);
                        patrol.Schedule = new MMOPatrolSchedule { id = patrol.Walker.Id };
                        patrol.Visitors.Clear();
                        patrol.NextCheck = 0;
                    }
                    connected = false;
                }
                return;
            }

            double now = NetworkManager.Singleton.ServerTime.Time;
            if (MMONetcodeSessionService.IsHost)
            {
                // Unattended routes require no transforms, navigation, or per-tick sampling on the realm.
                foreach (var patrol in patrols.Values)
                    if (patrol.Visitors.Count != 0) RefreshVisitors(patrol, now);
                return;
            }

            if (!connected)
            {
                connected = true;
                MMORealmMessages.RequestPatrol(0, false);
            }
            Transform player = MMORuntimeSceneReferences.PlayerTransform;
            if (player == null) return;
            foreach (var patrol in patrols.Values)
            {
                if (now < patrol.NextCheck) continue;
                Present(patrol, player.position, now);
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
                TryTalk(player, mouse.position.ReadValue());
        }

        private void Present(Patrol patrol, Vector3 viewer, double now)
        {
            Vector3 position = Position(patrol, now, out Vector2 facing);
            bool visible = patrol.Visual != null && patrol.Visual.gameObject.activeSelf;
            float range = VisibleRange + (visible ? 12f : 0f);
            if ((position - viewer).sqrMagnitude > range * range)
            {
                if (visible) patrol.Visual.gameObject.SetActive(false);
                patrol.NextCheck = now + CullInterval;
                return;
            }

            if (patrol.Visual == null) patrol.Visual = CreateVisual(patrol.Walker, position);
            Transform visual = patrol.Visual;
            visual.position = position;
            Vector3 look = position + new Vector3(facing.x, 0, facing.y);
            if (patrol.Schedule.Stopped)
            {
                look = MMOGameplaySessionService.Players.TryGetParticipantByCharacterId(patrol.Schedule.speaker, out var participant)
                    ? participant.Transform.position : patrol.Schedule.speakerPosition;
            }
            if (MMONpcInteractionFacing.TryGetPlanarFacingRotation(position, look, out Quaternion rotation))
                visual.rotation = visible ? Quaternion.RotateTowards(visual.rotation, rotation, 300f * Time.deltaTime) : rotation;
            if (!visible) visual.gameObject.SetActive(true);
        }

        private Transform CreateVisual(MMOHighlandPatrols.Walker walker, Vector3 position)
        {
            if (prefab == null) prefab = Resources.Load<GameObject>("RPGClone/HighlandWalker");
            var go = Instantiate(prefab, position, Quaternion.identity, transform);
            go.name = walker.Name;
            go.GetComponent<MMOStandardNpcIdentity>().Configure(null, walker.Name, walker.Title, MMONpcIdentityRole.Friendly, true);
            var visuals = go.GetComponent<MMONpcVisualAuthoring>();
            var content = MMORealmContent.Current;
            visuals.Configure(visuals.AppearanceCatalog, "hair_" + (1 + walker.Id % 6), walker.HairColor,
                "face_" + (1 + (walker.Id * 5) % 6), content.FindItem(walker.Chest)?.EquipmentVisual,
                content.FindItem(walker.Hands)?.EquipmentVisual, content.FindItem(walker.Legs)?.EquipmentVisual,
                content.FindItem(walker.Feet)?.EquipmentVisual);
            return go.transform;
        }

        private void TryTalk(Transform player, Vector2 pointer)
        {
            Camera camera = MMORuntimeSceneReferences.MainCamera;
            if (camera == null || !Physics.Raycast(camera.ScreenPointToRay(pointer), out var hit,
                250f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)) return;
            foreach (var patrol in patrols.Values)
            {
                if (patrol.Visual == null || hit.collider.transform != patrol.Visual) continue;
                if ((player.position - patrol.Visual.position).sqrMagnitude <= TalkRange * TalkRange)
                    MMOQuestDialogPresenter.OpenGreeting(patrol.Walker, patrol.Visual, player);
                return;
            }
        }

        internal void Apply(MMOPatrolSchedule schedule)
        {
            if (patrols.TryGetValue(schedule.id, out var patrol))
            {
                patrol.Schedule = schedule;
                patrol.NextCheck = 0;
            }
        }

        internal void HandleRequest(MMORealmActor actor, byte id, bool talking)
        {
            double now = NetworkManager.Singleton.ServerTime.Time;
            if (id == 0)
            {
                // Unchanged routes start at server time zero, including for late joiners.
                foreach (var p in patrols.Values)
                    if (p.Schedule.Stopped || p.Schedule.pausedSeconds > 0)
                        MMORealmMessages.SendPatrol(actor.ClientId, p.Schedule);
                return;
            }
            if (!patrols.TryGetValue(id, out var target)) return;
            if (talking && !InRange(actor, Position(target, now, out _))) return;
            foreach (var patrol in patrols.Values)
            {
                if (!talking && patrol != target) continue;
                var visitors = patrol.Visitors;
                for (int i = visitors.Count - 1; i >= 0; --i)
                {
                    if (visitors[i].actor != actor) continue;
                    if (talking && patrol == target)
                    {
                        visitors[i] = (actor, now + LeaseSeconds);
                        return;
                    }
                    visitors.RemoveAt(i);
                    RefreshVisitors(patrol, now);
                }
            }
            if (!talking) return;
            target.Visitors.Add((actor, now + LeaseSeconds));
            RefreshVisitors(target, now);
        }

        private static bool InRange(MMORealmActor actor, Vector3 position) =>
            actor != null && actor.isActiveAndEnabled && (actor.transform.position - position).sqrMagnitude <= CloseRange * CloseRange;

        private void RefreshVisitors(Patrol patrol, double now)
        {
            var visitors = patrol.Visitors;
            var position = Position(patrol, now, out _);
            for (int i = visitors.Count - 1; i >= 0; --i)
                if (now >= visitors[i].until || !InRange(visitors[i].actor, position))
                    visitors.RemoveAt(i);

            // Keep facing the first speaker until they leave. A second player's goodbye cannot release them.
            if (visitors.Count == 0)
            {
                if (!patrol.Schedule.Stopped) return;
                patrol.Schedule.Resume(now);
            }
            else
            {
                var speaker = visitors[0].actor;
                if (speaker.CharacterId == patrol.Schedule.speaker) return;
                patrol.Schedule.Face(speaker.CharacterId, speaker.transform.position, now);
            }
            foreach (ulong client in NetworkManager.Singleton.ConnectedClientsIds)
                MMORealmMessages.SendPatrol(client, patrol.Schedule);
        }
    }
}
