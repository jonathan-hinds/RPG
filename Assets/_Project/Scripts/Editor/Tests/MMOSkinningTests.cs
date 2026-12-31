using System.Linq;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.CharacterSelection;
using RPGClone.Crafting;
using RPGClone.Inventory;
using RPGClone.Loot;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using RPGClone.Trainers;
using RPGClone.UI;
using RPGClone.Vendors;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor.SceneManagement;

namespace RPGClone.EditorTests
{
    public sealed class MMOSkinningTests
    {
        private GameObject player, npc;
        private MMOCrafting skills;
        private MMOCurrencyWallet wallet;
        private MMOInventoryContainer bags;
        private MMORealmContent content;
        private MMOProfession job;
        private MMOSkinningTable table;

        [SetUp]
        public void Setup()
        {
            job = MMOProfession.Skinning;
            table = MMOSkinningTable.Current;
            content = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            player = new GameObject("Skinner");
            skills = player.AddComponent<MMOCrafting>();
            bags = player.AddComponent<MMOInventoryContainer>();
            wallet = player.AddComponent<MMOCurrencyWallet>();
            wallet.SetCopper(200);
            npc = new GameObject("Trainer");
            npc.AddComponent<CapsuleCollider>();
        }

        [TearDown]
        public void Cleanup()
        {
            Object.DestroyImmediate(npc);
            Object.DestroyImmediate(player);
        }

        [Test]
        public void TrainerTeachesOnePrimarySkillOnceAndItSurvivesRealmRestore()
        {
            var trainer = npc.AddComponent<MMOClassTrainerNpc>();
            trainer.ConfigureProfession("oathfire_skinning", "Kavra", job);
            var offer = trainer.Offers.Single();
            Assert.IsTrue(job.gathering && !job.secondary && job.icon);
            Assert.AreEqual(75, job.cap);
            Assert.IsTrue(trainer.CanTrain(offer, player, out _));
            Assert.IsTrue(skills.Learn(job, null, out _));
            Assert.IsFalse(trainer.CanTrain(offer, player, out _));
            Assert.IsFalse(skills.Learn(job, null, out _));
            Assert.AreEqual(190, wallet.Copper);
            Assert.AreEqual(1, skills.Get(job).skill);
            Assert.AreEqual(1, skills.PrimaryCount);
            Assert.IsTrue(skills.Learn(MMOProfession.Cooking, null, out _));
            skills.Get(job).skill = 75;
            var state = new MMOCharacterSaveData { professions = skills.Progress, copper = 180 };
            player.AddComponent<MMOCharacterPersistenceAgent>().ApplyRealmState(
                JsonUtility.FromJson<MMOCharacterSaveData>(JsonUtility.ToJson(state)), false);
            Assert.AreEqual(75, skills.Get(job).skill);
            Assert.AreEqual(1, skills.PrimaryCount);
            Assert.AreEqual(2, skills.Get(MMOProfession.Cooking).recipes.Count);
        }

        [Test]
        public void ThirdPrimaryDeniedBeforePaymentAndCookingStillAvailable()
        {
            var other = ScriptableObject.CreateInstance<MMOProfession>();
            var third = ScriptableObject.CreateInstance<MMOProfession>();
            try
            {
                other.id = "test_mining";
                third.id = "test_tailoring";
                Assert.IsTrue(skills.Learn(other, null, out _));
                Assert.IsTrue(skills.Learn(job, null, out _));
                Assert.AreEqual(2, skills.PrimaryCount);
                Assert.IsFalse(skills.Learn(third, null, out string reason));
                StringAssert.Contains("primary", reason);
                Assert.AreEqual(180, wallet.Copper);
                Assert.IsTrue(skills.Learn(MMOProfession.Cooking, null, out _));
                Assert.AreEqual(2, skills.PrimaryCount);
                Assert.IsNull(skills.Get(third));
            }
            finally { Object.DestroyImmediate(other); Object.DestroyImmediate(third); }
        }

        [Test]
        public void ActualSpellbookListsOnlyTrainedProfessionsAndSkinningIsPassive()
        {
            var system = player.AddComponent<MMOAbilitySystem>();
            var window = new GameObject("Spellbook", typeof(RectTransform));
            window.transform.SetParent(player.transform);
            var book = window.AddComponent<MMOSpellBookPresenter>();
            book.Configure(system);
            Assert.IsEmpty(book.GetComponentsInChildren<MMOProfessionTooltipTrigger>(true));
            skills.Learn(MMOProfession.Cooking, null, out _);
            skills.Learn(job, null, out _);
            book.Configure(system);
            Assert.AreEqual(2, book.GetComponentsInChildren<MMOProfessionTooltipTrigger>(true).Length);
            var label = book.GetComponentsInChildren<Text>(true).Single(t => t.text.StartsWith("Skinning"));
            StringAssert.Contains("1/75", label.text);
            label.GetComponentInParent<Button>().onClick.Invoke();
            Assert.IsNull(player.GetComponentInChildren<MMOCraftingPresenter>(true));
        }

        [Test]
        public void KavraHasClearStandingRoomAndWildlifeIsPresentInHighlands()
        {
            const string path = "Assets/Experimental_ClassicInspiredWorld/Experimental_ClassicInspiredWorld.unity";
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                Physics.SyncTransforms();
                var point = MMOPatrolWorld.OathfireSkinnerLocation;
                var roots = scene.GetRootGameObjects();
                var terrain = roots.SelectMany(r => r.GetComponentsInChildren<Terrain>()).First();
                point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
                var hits = Physics.OverlapCapsule(point + Vector3.up * .55f, point + Vector3.up * 1.62f,
                    .37f, ~0, QueryTriggerInteraction.Ignore);
                Assert.IsEmpty(hits.Where(c => !(c is TerrainCollider)).Select(c => c.name).ToArray());
                var grakka = roots.SelectMany(r => r.GetComponentsInChildren<MMOVendorNpc>(true))
                    .Single(v => v.VendorId == "quartermaster_grakka");
                var sites = new System.Collections.Generic.List<Vector3> {
                    MMOPatrolWorld.OathfireSkinnerLocation, MMOPatrolWorld.OathfireHerbalistLocation,
                    MMOPatrolWorld.OathfireCookLocation, MMOPatrolWorld.OathfireAlchemistLocation,
                    MMOPatrolWorld.OathfireEnchanterLocation, MMOPatrolWorld.OathfireTailorLocation
                };
                foreach (var vendor in roots.SelectMany(r => r.GetComponentsInChildren<MMOVendorNpc>(true)))
                {
                    var site = MMOPatrolWorld.VendorSite(vendor.VendorId);
                    if (site != default) sites.Add(site);
                }
                Assert.AreEqual(10, sites.Count);
                Assert.That(Vector3.Distance(MMOPatrolWorld.VendorSite(grakka.VendorId), sites[0]), Is.InRange(2f, 5f));
                foreach (var site in sites)
                {
                    Assert.That(sites.Count(other => Vector3.Distance(other, site) < 2), Is.EqualTo(1), site.ToString());
                    var standing = MMOPatrolWorld.TradePosition(terrain, site);
                    var obstacles = Physics.OverlapCapsule(standing + Vector3.up * .55f, standing + Vector3.up * 1.62f,
                        .37f, ~0, QueryTriggerInteraction.Ignore);
                    Assert.IsEmpty(obstacles.Where(c => !(c is TerrainCollider) &&
                        !(c.TryGetComponent<MMOVendorNpc>(out var occupant) && MMOPatrolWorld.VendorSite(occupant.VendorId) == site))
                        .Select(c => c.name).ToArray(), site.ToString());
                }
                var animals = roots.SelectMany(r => r.GetComponentsInChildren<Enemies.MMOEnemyController>(true))
                    .Where(e => table.wildlife.Contains(e.Definition)).ToList();
                Assert.IsTrue(animals.Any(e => e.Definition.Level >= 8));
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void GrakkaSellsSuppliesAndOnlyTheStarterWand()
        {
            var vendor = npc.AddComponent<MMOVendorNpc>();
            var gear = new MMOVendorStockEntry(content.items.First(item => item.IsEquipment), 1, 0);
            var bag = new MMOVendorStockEntry(content.items.First(item => item.IsContainer), 1, 2500);
            vendor.Configure("other", "Other", new[] { gear }, true);
            Assert.AreSame(gear, vendor.Stock.Single());
            vendor.Configure("quartermaster_grakka", "Grakka", new[] { gear, bag }, true);
            var wand = vendor.Stock.Single(s => s.Item.IsEquipment);
            Assert.AreEqual("hearthtwig_wand", wand.Item.ItemId);
            Assert.AreEqual(10, wand.PriceCopper);
            Assert.Contains(bag, vendor.Stock.ToList());
            Assert.IsTrue(vendor.Stock.Any(s => s.Item.ItemId == "rock_salt"));
            var offer = vendor.Stock.Single(s => s.Item == table.knife);
            Assert.AreEqual(82, offer.PriceCopper);
            Assert.IsTrue(vendor.TryBuy(offer, bags, wallet));
            Assert.AreEqual(118, wallet.Copper);
            Assert.AreEqual(1, bags.CountItem(table.knife));
            var thread = content.FindItem("coarse_thread");
            var spool = vendor.Stock.Single(s => s.Item == thread);
            Assert.AreEqual(2, spool.PriceCopper);
            Assert.IsTrue(vendor.TryBuy(spool, bags, wallet));
            Assert.AreEqual(1, bags.CountItem(thread));
            Assert.AreEqual(MMOItemType.Tool, table.knife.ItemType);
            Assert.IsNotNull(table.knife.Icon);
        }

        [Test]
        public void LevelTablesCoverEveryRollAndOnlyUseRealmMaterials()
        {
            CollectionAssert.AreEquivalent(new[] { "Boar", "Orjin", "SunscaleOrjin", "Wolf", "Embercrest", "Spiralhorn", "RustmaneSpiralhorn" },
                table.wildlife.Where(e => !UnityEditor.AssetDatabase.GetAssetPath(e).Contains("/Enemies/Sailwatch/")).Select(e => e.name.Split('_')[0]).Distinct());
            CollectionAssert.AreEquivalent(new[] { "sicklefur_wolf", "marrow_wolf", "whistling_wolf", "sailcloth_embercrest",
                    "hearthguard_embercrest", "scree_orjin", "huskback_boar" },
                table.wildlife.Where(e => UnityEditor.AssetDatabase.GetAssetPath(e).Contains("/Enemies/Sailwatch/")).Select(e => e.PopulationId).Distinct());
            foreach (var level in Enumerable.Range(1, 17))
                for (int roll = 0; roll < 100; roll++)
                {
                    var item = table.Yield(level, roll);
                    Assert.IsTrue(item && item.Icon);
                    Assert.AreSame(item, content.FindItem(item.ItemId));
                    Assert.AreEqual(MMOItemType.Material, item.ItemType);
                }
            Assert.AreSame(table.scraps, table.Yield(2, 70));
            Assert.AreSame(table.light, table.Yield(7, 70));
            Assert.AreSame(table.hide, table.Yield(9, 99));
            Assert.AreSame(table.medium, table.Yield(16, 99));
        }

        [Test]
        public void ExistingWildlifeCanReachCapAndTrivialKillsStopGivingPoints()
        {
            for (int i = 1; i < 75; ++i)
                Assert.IsTrue(table.wildlife.Any(e => MMOSkinningTable.Chance(e.Level, i, job.cap) > 0));
            Assert.That(MMOSkinningTable.Chance(9, 1, 75), Is.InRange(.8f, .99f));
            Assert.AreEqual(0, MMOSkinningTable.Chance(2, 50, 75));
            Assert.AreEqual(0, MMOSkinningTable.Chance(9, 75, 75));
            Assert.AreEqual(1, MMOSkinningTable.Required(10));
            Assert.AreEqual(10, MMOSkinningTable.Required(11));
            Assert.AreEqual(70, MMOSkinningTable.Required(17));
            Assert.AreEqual(80, MMOSkinningTable.Required(18));
        }

        [Test]
        public void ToolSkillAndBagSpaceAreRequiredEvenAtCompletion()
        {
            bags.Resize(1);
            Assert.IsFalse(table.CanGather(2, 1, bags, table.light, out string reason));
            StringAssert.Contains("Knife", reason);
            bags.SetSlot(0, table.knife, 1);
            Assert.IsFalse(table.CanGather(2, 1, bags, table.light, out reason));
            StringAssert.Contains("full", reason);
            bags.Resize(2);
            Assert.IsFalse(table.CanGather(11, 9, bags, table.light, out _));
            Assert.IsTrue(table.CanGather(11, 10, bags, table.light, out _));
            bags.TryRemoveItem(table.knife, 1);
            Assert.IsFalse(table.CanGather(11, 10, bags, table.light, out _));
        }

        [Test]
        public void OneSkinPerKillAndDelayedSnapshotsCannotReopenIt()
        {
            var state = new MMOCorpseLootState { corpseId = "kill", enemySpawnId = "spawn", revision = 4,
                skinningLevel = 7, personalLoot = new()
                {
                    new() { characterId = "a", looted = true },
                    new() { characterId = "b", items = new() { new() { itemId = "boar_meat", quantity = 1 } } }
                } };
            Assert.IsTrue(state.CanSkin("a", "kill"));
            Assert.IsFalse(state.CanSkin("b", "kill"));
            Assert.IsFalse(state.CanSkin("a", "old"));
            Assert.IsFalse(state.CanSkin("stranger", "kill"));
            var corpse = npc.AddComponent<MMOLootableCorpse>();
            corpse.SetPersonalLoot(state);
            var claimed = corpse.CreatePersonalLootSnapshot();
            claimed.skinned = true;
            claimed.revision++;
            corpse.ApplyPersonalLootSnapshot(claimed);
            corpse.ApplyPersonalLootSnapshot(state);
            Assert.IsFalse(corpse.HasSkin);
            Assert.IsTrue(corpse.HasAnyPersonalLoot());
            Assert.IsFalse(corpse.CreatePersonalLootSnapshot().CanSkin("a", "kill"));
            corpse.ClearLoot();
            Assert.IsNull(corpse.KillId);
        }
    }
}
