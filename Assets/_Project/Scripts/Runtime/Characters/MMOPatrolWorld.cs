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

        [System.Serializable]
        public struct Resident
        {
            public byte id;
            public Transform visual;
        }

        // The placed bodies are the same actors used by the realm. Keep moving
        // residents hidden until Present receives the session clock and schedule.
        [SerializeField] private Resident[] residents = System.Array.Empty<Resident>();
        [SerializeField] private Transform oathfirePost;

        private Transform Placed(byte id)
        {
            foreach (var resident in residents)
                if (resident.id == id) return resident.visual;
            return null;
        }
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
            foreach (var root in scene.GetRootGameObjects())
                if (root.TryGetComponent<MMOPatrolWorld>(out var placed))
                {
                    Instance = placed;
                    break;
                }
            if (!Instance)
            {
                var host = new GameObject("Highland patrols");
                SceneManager.MoveGameObjectToScene(host, scene);
                Instance = host.AddComponent<MMOPatrolWorld>();
            }
            foreach (var resident in Instance.residents)
                if (resident.visual) resident.visual.gameObject.SetActive(false);
            Instance.terrain = Terrain.activeTerrain;
            Instance.gameObject.AddComponent<Crafting.MMOGatheringWorld>();
            if (Instance.terrain) Instance.PlaceBranches();
            foreach (var entry in OathfireTrainers())
                Instance.PlaceTrainer(entry.job, entry.site, entry.person);
            foreach (var entry in MMOHighlandPatrols.SailwatchTrainers())
                Instance.PlaceTrainer(entry.job, entry.site, entry.person, "sw_", entry.facing);
            if (Instance.terrain) Instance.PlaceWeaponMerchant();
            foreach (var walker in MMOHighlandPatrols.Create())
                Instance.patrols.Add(walker.Id, new Patrol { Walker = walker, Schedule = new MMOPatrolSchedule { id = walker.Id } });
        }

        public static IEnumerable<(Crafting.MMOProfession job, Vector3 site, MMOHighlandPatrols.Walker person)> OathfireTrainers()
        {
            yield return (Crafting.MMOProfession.Herbalism, OathfireHerbalistLocation,
                new MMOHighlandPatrols.Walker(35, "Nema", "Herbalism Trainer", "", "hair_chestnut",
                    "reedbank_jerkin", "heatherwind_handwraps", "heatherwind_breeches", "reedbank_treads", null));
            yield return (Crafting.MMOProfession.Enchanting, OathfireEnchanterLocation,
                new MMOHighlandPatrols.Walker(37, "Ilyra", "Enchanting Trainer", "", "hair_chestnut",
                    "heatherwind_tunic", "heatherwind_handwraps", "heatherwind_breeches", "reedbank_treads", null));
            yield return (Crafting.MMOProfession.Alchemy, OathfireAlchemistLocation,
                new MMOHighlandPatrols.Walker(36, "Velra", "Alchemy Trainer", "", "hair_black",
                    "heatherwind_tunic", "heatherwind_handwraps", "reedbank_leggings", "reedbank_treads", null));
            yield return (Crafting.MMOProfession.Cooking, OathfireCookLocation,
                new MMOHighlandPatrols.Walker(33, "Morga", "Cooking Trainer", "", "hair_copper",
                    "heatherwind_tunic", "threadbare_cloth_gloves", "reedbank_leggings", "reedbank_treads", null));
            yield return (Crafting.MMOProfession.Skinning, OathfireSkinnerLocation,
                new MMOHighlandPatrols.Walker(34, "Kavra", "Skinning Trainer", "", "hair_dark_brown",
                    "wolfpelt_vest", "wolfpelt_grips", "duskhide_leggings", "duskhide_treads", null));
            yield return (Crafting.MMOProfession.Tailoring, OathfireTailorLocation,
                new MMOHighlandPatrols.Walker(40, "Sella", "Tailoring Trainer", "", "hair_black",
                    "sweetfern_tunic", "darning_gloves", "quarry_breeches", "hearthstep_shoes", null));
            yield return (Crafting.MMOProfession.Leatherworking, OathfireLeatherworkerLocation,
                new MMOHighlandPatrols.Walker(41, "Tavra", "Leatherworking Trainer", "", "hair_copper",
                    "raincaller_mantlecoat", "stormdrum_grips", "red_mesa_leggings", "cloudstep_boots", null));
        }

        public static MMOHighlandPatrols.Walker OathfireBanker() =>
            new MMOHighlandPatrols.Walker(38, "Branna", "Banker", "", "hair_copper",
                    "reedbank_jerkin", "threadbare_cloth_gloves", "heatherwind_breeches", "reedbank_treads", null);

        public static MMOHighlandPatrols.Walker OathfireWeapons() =>
            new MMOHighlandPatrols.Walker(42, "Runa Ironhand", "Weapons Merchant", "", "hair_dark_brown",
                "wolfpelt_vest", "stormdrum_grips", "red_mesa_leggings", "duskhide_treads", null);

        public static readonly Vector3 OathfireBankerLocation = new(2078, 0, 466);
        // Face customers approaching each workplace. Only the tailor and smith
        // stand on built floors, so they retain the height of the shop interior.
        public static readonly Vector3 OathfireHerbalistLocation = new(2046.6f, 0, 466);
        public static readonly Vector3 OathfireEnchanterLocation = new(2067.5f, 0, 423.8f);
        public static readonly Vector3 OathfireAlchemistLocation = new(2052.6f, 0, 436.8f);
        public static readonly Vector3 OathfireCookLocation = new(2061, 0, 451.7f);
        public static readonly Vector3 OathfireTailorLocation = new(2053.5f, 0, 457.7f);
        public static readonly Vector3 OathfireSkinnerLocation = new(2082.3f, 0, 457.6f);
        public static readonly Vector3 OathfireLeatherworkerLocation = new(2048.3f, 0, 453.2f);

        public static Vector3 VendorSite(string id) => id switch
        {
            "quartermaster_grakka" => new(2078, 0, 457),
            "oathfire_weapon_merchant" => new(2094, 0, 443),
            "blacksmith_durgan" => new(2099.1f, 50.24f, 435.25f),
            "tailor_velara" => new(2034.15f, 50.07f, 459.6f),
            "huntsman_roka" => new(2046, 0, 448),
            _ => default
        };

        private static float TradeFacing(Vector3 site)
        {
            if (site == OathfireHerbalistLocation) return 150;
            if (site == OathfireEnchanterLocation) return 62;
            if (site == OathfireAlchemistLocation) return 52;
            if (site == OathfireCookLocation) return 47;
            if (site == OathfireTailorLocation) return 207;
            if (site == OathfireSkinnerLocation) return 196;
            if (site == OathfireLeatherworkerLocation) return 54;
            if (site == VendorSite("quartermaster_grakka")) return 263;
            if (site == VendorSite("oathfire_weapon_merchant")) return 320;
            if (site == VendorSite("blacksmith_durgan")) return 330;
            if (site == VendorSite("tailor_velara")) return 125;
            if (site == VendorSite("huntsman_roka")) return 69;
            return -100;
        }

        public static Vector3 TradePosition(Terrain ground, Vector3 site)
        {
            if (site.y == 0) site.y = ground.SampleHeight(site) + ground.transform.position.y;
            else if (Physics.Raycast(site + Vector3.up * .4f, Vector3.down, out var floor, .6f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && floor.normal.y > .95f)
                site.y = floor.point.y;
            return site;
        }

        public static void PlaceTradeNpc(Transform npc, Terrain ground, Vector3 site)
        {
            npc.SetPositionAndRotation(TradePosition(ground, site), Quaternion.Euler(0, TradeFacing(site), 0));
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
                OathfireBanker());
            PlaceBranch("Redwater", RedwaterBankerLocation, -90, RedwaterMailboxLocation, 90,
                new MMOHighlandPatrols.Walker(39, "Vessa", "Banker", "", "hair_dark_brown",
                    "heatherwind_tunic", "heatherwind_handwraps", "reedbank_leggings", "reedbank_treads", null));
            PlaceBranch("Sailwatch", TradePosition(terrain, MMOHighlandPatrols.Bank), 135,
                MMOHighlandPatrols.Mail, 135, MMOHighlandPatrols.Clerk);
        }

        private void PlaceBranch(string town, Vector3 desk, float facing, Vector3 site, float postFacing,
            MMOHighlandPatrols.Walker clerk)
        {
            Transform banker = CreateVisual(clerk, desk);
            banker.GetComponent<MMOStandardNpcIdentity>().Configure(null, clerk.Name, MMONpcIdentityRole.Banker, true);
            banker.rotation = Quaternion.Euler(0, facing, 0);
            AlignBoots(banker);
            site.y = terrain.SampleHeight(site) + terrain.transform.position.y;
            var mailbox = town == "Oathfire" && oathfirePost ? oathfirePost :
                Instantiate(Resources.Load<GameObject>("RPGClone/Cinderpost"), transform).transform;
            mailbox.SetPositionAndRotation(site, Quaternion.Euler(0, postFacing, 0));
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
            var smith = OathfireWeapons();
            var visual = CreateVisual(smith, VendorSite(id));
            visual.gameObject.SetActive(false);
            visual.gameObject.AddComponent<MMOVendorNpc>()
                .Configure(id, smith.Name, smith.Title, WeaponStock(MMORealmContent.Current), true);
            visual.gameObject.SetActive(true);
        }

        private void PlaceTrainer(Crafting.MMOProfession job, Vector3 position, MMOHighlandPatrols.Walker trainer,
            string townPrefix = "oathfire_", float? facing = null)
        {
            if (!terrain || !job) return;
            Transform visual = CreateVisual(trainer, position);
            PlaceTradeNpc(visual, terrain, position);
            if (facing.HasValue) visual.rotation = Quaternion.Euler(0, facing.Value, 0);
            visual.gameObject.SetActive(false);
            visual.gameObject.AddComponent<Trainers.MMOClassTrainerNpc>()
                .ConfigureProfession(townPrefix + job.id, trainer.Name, job, alreadyGrounded: true);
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
            var body = Placed(walker.Id);
            if (!body)
            {
                if (prefab == null) prefab = Resources.Load<GameObject>("RPGClone/HighlandWalker");
                body = Instantiate(prefab, position, Quaternion.identity, transform).transform;
            }
            body.position = position;
            ConfigureVisual(body.gameObject, walker, MMORealmContent.Current);
            body.gameObject.SetActive(true);
            return body;
        }

        public static void ConfigureVisual(GameObject go, MMOHighlandPatrols.Walker walker, MMORealmContent content)
        {
            go.name = walker.Name;
            go.GetComponent<MMOStandardNpcIdentity>().Configure(null, walker.Name, walker.Title, MMONpcIdentityRole.Friendly, true);
            var visuals = go.GetComponent<MMONpcVisualAuthoring>();
            visuals.Configure(visuals.AppearanceCatalog, "hair_" + (1 + walker.Id % 6), walker.HairColor,
                "face_" + (1 + (walker.Id * 5) % 6), content.FindItem(walker.Chest)?.EquipmentVisual,
                content.FindItem(walker.Hands)?.EquipmentVisual, content.FindItem(walker.Legs)?.EquipmentVisual,
                content.FindItem(walker.Feet)?.EquipmentVisual);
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
