using System.Collections.Generic;
using RPGClone.Multiplayer;
using RPGClone.Services;
using RPGClone.UI;
using RPGClone.Vendors;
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
        private readonly List<(string town, Transform banker, Transform mailbox)> branches = new();
        public static readonly Vector3 OathfireMailboxLocation = new(2078, 0, 469);
        // The registry's wooden floor is 56 cm above the terrain.
        public static readonly Vector3 RedwaterBankerLocation = new(1099.62f, 33.582f, 1135);
        public static readonly Vector3 RedwaterMailboxLocation = new(1101.55f, 0, 1135.1f);
        public const float BankRangeSquared = (TalkRange + .5f) * (TalkRange + .5f);
        public const float MailRangeSquared = TalkRange * TalkRange;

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
            if (Instance.terrain) Instance.PlaceBranches();
            Instance.PlaceTrainer(Crafting.MMOProfession.Herbalism, OathfireHerbalistLocation,
                new MMOHighlandPatrols.Walker(35, "Nema", "Herbalism Trainer", "", "hair_chestnut",
                    "reedbank_jerkin", "heatherwind_handwraps", "heatherwind_breeches", "reedbank_treads", null));
            Instance.PlaceTrainer(Crafting.MMOProfession.Enchanting, OathfireEnchanterLocation,
                new MMOHighlandPatrols.Walker(37, "Ilyra", "Enchanting Trainer", "", "hair_chestnut",
                    "heatherwind_tunic", "heatherwind_handwraps", "heatherwind_breeches", "reedbank_treads", null));
            Instance.PlaceTrainer(Crafting.MMOProfession.Alchemy, OathfireAlchemistLocation,
                new MMOHighlandPatrols.Walker(36, "Velra", "Alchemy Trainer", "", "hair_black",
                    "heatherwind_tunic", "heatherwind_handwraps", "reedbank_leggings", "reedbank_treads", null));
            Instance.PlaceTrainer(Crafting.MMOProfession.Cooking, OathfireCookLocation,
                new MMOHighlandPatrols.Walker(33, "Morga", "Cooking Trainer", "", "hair_copper",
                    "heatherwind_tunic", "threadbare_cloth_gloves", "reedbank_leggings", "reedbank_treads", null));
            Instance.PlaceTrainer(Crafting.MMOProfession.Skinning, OathfireSkinnerLocation,
                new MMOHighlandPatrols.Walker(34, "Kavra", "Skinning Trainer", "", "hair_dark_brown",
                    "wolfpelt_vest", "wolfpelt_grips", "duskhide_leggings", "duskhide_treads", null));
            Instance.PlaceTrainer(Crafting.MMOProfession.Tailoring, OathfireTailorLocation,
                new MMOHighlandPatrols.Walker(40, "Sella", "Tailoring Trainer", "", "hair_black",
                    "sweetfern_tunic", "darning_gloves", "quarry_breeches", "hearthstep_shoes", null));
            Instance.PlaceTrainer(Crafting.MMOProfession.Leatherworking, OathfireLeatherworkerLocation,
                new MMOHighlandPatrols.Walker(41, "Tavra", "Leatherworking Trainer", "", "hair_copper",
                    "raincaller_mantlecoat", "stormdrum_grips", "red_mesa_leggings", "cloudstep_boots", null));
            if (Instance.terrain) Instance.PlaceWeaponMerchant();
            foreach (var walker in MMOHighlandPatrols.Create())
                Instance.patrols.Add(walker.Id, new Patrol { Walker = walker, Schedule = new MMOPatrolSchedule { id = walker.Id } });
        }

        public static readonly Vector3 OathfireBankerLocation = new(2078, 0, 466);
        public static readonly Vector3 OathfireHerbalistLocation = new(2042, 0, 452);
        public static readonly Vector3 OathfireEnchanterLocation = new(2054, 0, 455);
        public static readonly Vector3 OathfireAlchemistLocation = new(2042, 0, 456);
        public static readonly Vector3 OathfireCookLocation = new(2055, 0, 450);
        public static readonly Vector3 OathfireTailorLocation = new(2046, 0, 458);
        public static readonly Vector3 OathfireSkinnerLocation = new(2046, 0, 450);
        public static readonly Vector3 OathfireLeatherworkerLocation = new(2052, 0, 452);

        // Around the existing western timber canopy, clear of the east road.
        public static readonly Vector3 TradeCourt = new(2049, 0, 455);
        public static Vector3 VendorSite(string id) => id switch
        {
            "quartermaster_grakka" => new(2050, 0, 450),
            "oathfire_weapon_merchant" => new(2054, 0, 459),
            "blacksmith_durgan" => new(2050, 0, 460),
            "tailor_velara" => new(2042, 0, 460),
            "huntsman_roka" => new(2046, 0, 462),
            _ => default
        };

        // Anchor the capsule and selection ring directly to the terrain.
        // Physics bounds can still describe the old site until the next sync.
        public static void PlaceTradeNpc(Transform npc, Terrain ground, Vector3 site)
        {
            site.y = ground.SampleHeight(site) + ground.transform.position.y;
            Vector3 toward = TradeCourt - site;
            toward.y = 0;
            npc.SetPositionAndRotation(site, Quaternion.LookRotation(toward));

            AlignBoots(npc);
        }

        private static void AlignBoots(Transform npc)
        {
            // Measured lowest soles over the idle cycle, relative to the model pivot.
            // Use absolute offsets so configuring an existing vendor again cannot accumulate lift.
            var model = npc.GetComponentInChildren<Animator>(true);
            if (!model || model.transform.parent != npc) return;
            var boots = npc.GetComponent<MMONpcVisualAuthoring>()?.Boots;
            var offset = model.transform.localPosition;
            offset.y = boots ? boots.name switch
            {
                "EV_Trailbreakers_Boots_Cloth" => .005f,
                "EV_hearthstep_shoes" => 0f,
                _ => -.011f
            } : -.011f;
            model.transform.localPosition = offset;
        }

        private void PlaceBranches()
        {
            Vector3 point = OathfireBankerLocation;
            point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
            PlaceBranch("Oathfire", point, -100, OathfireMailboxLocation, -100,
                new MMOHighlandPatrols.Walker(38, "Branna", "Banker", "", "hair_copper",
                    "reedbank_jerkin", "threadbare_cloth_gloves", "heatherwind_breeches", "reedbank_treads", null));
            PlaceBranch("Redwater", RedwaterBankerLocation, -90, RedwaterMailboxLocation, 90,
                new MMOHighlandPatrols.Walker(39, "Vessa", "Banker", "", "hair_dark_brown",
                    "heatherwind_tunic", "heatherwind_handwraps", "reedbank_leggings", "reedbank_treads", null));
        }

        private void PlaceBranch(string town, Vector3 desk, float facing, Vector3 site, float postFacing,
            MMOHighlandPatrols.Walker clerk)
        {
            Transform banker = CreateVisual(clerk, desk);
            banker.GetComponent<MMOStandardNpcIdentity>().Configure(null, clerk.Name, MMONpcIdentityRole.Banker, true);
            banker.rotation = Quaternion.Euler(0, facing, 0);
            AlignBoots(banker);
            site.y = terrain.SampleHeight(site) + terrain.transform.position.y;
            var mailbox = Instantiate(Resources.Load<GameObject>("RPGClone/Cinderpost"),
                site, Quaternion.Euler(0, postFacing, 0), transform).transform;
            mailbox.name = town + " Mailbox";
            branches.Add((town, banker, mailbox));
        }

        public bool NearBanker(Vector3 position)
        {
            foreach (var branch in branches)
                if (branch.banker && (branch.banker.position - position).sqrMagnitude <= BankRangeSquared)
                    return true;
            return false;
        }

        public bool NearMailbox(Vector3 position)
        {
            foreach (var branch in branches)
                if (branch.mailbox && (branch.mailbox.position - position).sqrMagnitude <= MailRangeSquared)
                    return true;
            return false;
        }

        public bool TryGetMailbox(Transform hit, out Transform mailbox, out string town)
        {
            foreach (var branch in branches)
                if (branch.mailbox && hit.IsChildOf(branch.mailbox))
                {
                    mailbox = branch.mailbox;
                    town = branch.town;
                    return true;
                }
            mailbox = null;
            town = null;
            return false;
        }

        // Stock order is part of the vendor.buy command. Both builds use the same catalog and indices.
        public static MMOVendorStockEntry[] WeaponStock(MMORealmContent content)
        {
            MMOVendorStockEntry Offer(string id, int copper) => new(content.FindItem(id), 1, copper);
            return new[]
            {
                Offer("picket_shield", 30),
                Offer("oathfire_mallet", 45),
                Offer("wayfarers_staff", 75),
                Offer("watch_saber", 85),
                Offer("barracks_maul", 140),
                Offer("patrol_hammer", 200),
                Offer("garrison_greatsword", 250),
                Offer("roadwardens_guard", 190),
                Offer("hearthkeepers_staff", 265),
                Offer("smiths_sledge", 320),
            };
        }

        private void PlaceWeaponMerchant()
        {
            const string id = "oathfire_weapon_merchant";
            var smith = new MMOHighlandPatrols.Walker(42, "Runa Ironhand", "Weapons Merchant", "", "hair_dark_brown",
                "wolfpelt_vest", "stormdrum_grips", "red_mesa_leggings", "duskhide_treads", null);
            var visual = CreateVisual(smith, VendorSite(id));
            visual.gameObject.SetActive(false);
            visual.gameObject.AddComponent<MMOVendorNpc>()
                .Configure(id, smith.Name, smith.Title, WeaponStock(MMORealmContent.Current), true);
            visual.gameObject.SetActive(true);
        }

        private void PlaceTrainer(Crafting.MMOProfession job, Vector3 position, MMOHighlandPatrols.Walker trainer)
        {
            if (!terrain || !job) return;
            Transform visual = CreateVisual(trainer, position);
            PlaceTradeNpc(visual, terrain, position);
            visual.gameObject.SetActive(false);
            visual.gameObject.AddComponent<Trainers.MMOClassTrainerNpc>()
                .ConfigureProfession("oathfire_" + job.id, trainer.Name, job, alreadyGrounded: true);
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
            if (mouse != null && !RPGClone.UI.MMOEnchantTarget.BlocksClick && mouse.rightButton.wasPressedThisFrame &&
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
            if (TryGetMailbox(hit.transform, out var post, out var town))
            {
                MMOMailPresenter.Open(post, player, town);
                return;
            }
            foreach (var branch in branches)
            {
                if (branch.banker && hit.transform.IsChildOf(branch.banker))
                {
                    MMOBankPresenter.Open(branch.banker, player, branch.town);
                    return;
                }
            }
            foreach (var patrol in patrols.Values)
            {
                if (patrol.Visual == null || !hit.collider.transform.IsChildOf(patrol.Visual)) continue;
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
