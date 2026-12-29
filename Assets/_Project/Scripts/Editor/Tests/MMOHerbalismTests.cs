using System.Linq;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.CharacterSelection;
using RPGClone.Characters;
using RPGClone.Crafting;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using RPGClone.Trainers;
using RPGClone.UI;
using RPGClone.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.EditorTests
{
    public sealed class MMOHerbalismTests
    {
        private GameObject player;
        private MMOProfession job;
        private MMOCrafting skills;
        private MMOInventoryContainer bags;
        private MMOAbilitySystem spells;
        private MMOGatheringCatalog catalog;

        [SetUp]
        public void Setup()
        {
            job = MMOProfession.Herbalism;
            catalog = Resources.Load<MMOGatheringCatalog>("RPGClone/HighlandResources");
            player = new GameObject("Herbalist");
            spells = player.AddComponent<MMOAbilitySystem>();
            skills = player.AddComponent<MMOCrafting>();
            bags = player.AddComponent<MMOInventoryContainer>();
            player.AddComponent<MMOCurrencyWallet>().SetCopper(100);
        }

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(player);

        [Test]
        public void TrainerTeachesTrackingAsPartOfOnePrimaryLesson()
        {
            Assert.IsTrue(job.gathering && !job.secondary && job.cap == 75 && job.icon);
            Assert.IsTrue(job.trackingAbility.IsToggled && job.trackingAbility.Icon);
            var npc = new GameObject("Nema");
            try
            {
                npc.AddComponent<CapsuleCollider>();
                var trainer = npc.AddComponent<MMOClassTrainerNpc>();
                trainer.ConfigureProfession("oathfire_herbalism", "Nema", job);
                Assert.AreSame(job, trainer.Offers.Single().Profession);
                Assert.IsFalse(skills.ToggleTracking(job, out _));
                Assert.IsTrue(skills.Learn(MMOProfession.Skinning, null, out _));
                Assert.IsTrue(trainer.CanTrain(trainer.Offers.Single(), player, out _));
                Assert.IsTrue(skills.Learn(job, null, out _));
                Assert.AreEqual(80, player.GetComponent<MMOCurrencyWallet>().Copper);
                Assert.AreEqual(2, skills.PrimaryCount);
                Assert.IsTrue(skills.Learn(MMOProfession.Cooking, null, out _));
                Assert.AreEqual(2, skills.PrimaryCount);
                Assert.IsTrue(spells.KnowsAbility(job.trackingAbility));
                Assert.IsTrue(skills.ToggleTracking(job, out _));
                Assert.AreSame(job, skills.Tracked);
                Assert.IsTrue(skills.ToggleTracking(job, out _));
                Assert.IsNull(skills.Tracked);
            }
            finally { Object.DestroyImmediate(npc); }
        }

        [Test]
        public void UnlearningReleasesSlotAndRestoresOnlyStarterRankAfterSave()
        {
            var agent = player.AddComponent<MMOCharacterPersistenceAgent>();
            agent.ApplyRealmState(new MMOCharacterSaveData { copper = 100 }, false);
            Assert.IsTrue(skills.Learn(job, null, out _));
            Assert.IsTrue(skills.Learn(MMOProfession.Skinning, null, out _));
            skills.Get(job).skill = 63;
            skills.Get(MMOProfession.Skinning).skill = 31;
            Assert.IsTrue(skills.ToggleTracking(job, out _));
            Assert.IsTrue(skills.Unlearn(job, out _));
            Assert.IsFalse(skills.Unlearn(job, out _));
            Assert.IsNull(skills.Tracked);
            Assert.IsFalse(spells.KnowsAbility(job.trackingAbility));
            Assert.AreEqual(1, skills.PrimaryCount);
            Assert.IsTrue(skills.CanLearn(MMOProfession.Alchemy, null, out _));
            var data = JsonUtility.FromJson<MMOCharacterSaveData>(JsonUtility.ToJson(agent.CaptureCurrentCharacterData()));
            skills.Restore(data.professions, data.forgottenProfessions);
            Assert.IsNull(skills.Get(job));
            Assert.IsTrue(skills.Learn(job, null, out _));
            Assert.AreEqual(0, skills.Get(job).skill);
            Assert.AreEqual(31, skills.Get(MMOProfession.Skinning).skill);
            Assert.AreEqual(2, skills.PrimaryCount);
            Assert.IsTrue(skills.ToggleTracking(job, out _));
            Assert.IsFalse(skills.Learn(job, null, out _));
            Assert.IsFalse(skills.CanLearn(MMOProfession.Alchemy, null, out _));
            var type = catalog.types.First(t => t.required == 1);
            Assert.IsTrue(type.CanGather(skills.Get(job).WorkingRank, bags, 1, out _));
        }

        [Test]
        public void RelearningClearsPurchasedRecipesButKeepsStarterRecipesUsable()
        {
            var craft = MMOProfession.Alchemy;
            skills.Restore(new() { new() { id = craft.id, skill = 75,
                recipes = craft.recipes.Select(r => r.Id).ToList() } });
            Assert.IsTrue(skills.Unlearn(craft, out _));
            Assert.IsTrue(skills.Learn(craft, null, out _));
            var progress = skills.Get(craft);
            Assert.AreEqual(0, progress.skill);
            CollectionAssert.AreEquivalent(craft.recipes.Where(r => r.trainingCopper == 0 && r.required == 1)
                .Select(r => r.Id), progress.recipes);
            Assert.Greater(craft.recipes.First(r => progress.recipes.Contains(r.Id)).Chance(progress.WorkingRank, craft.cap), 0);
        }

        [Test]
        public void TrackingIsDerivedFromSavedProfessionAndShowsInSpellbook()
        {
            var agent = player.AddComponent<MMOCharacterPersistenceAgent>();
            var abilities = AssetDatabase.LoadAssetAtPath<MMOAbilityCatalog>("Assets/_Project/Configs/Abilities/Starter_Ability_Catalog.asset");
            agent.SetAbilityCatalog(abilities);
            var data = new MMOCharacterSaveData { learnedAbilityIds = new() { "track_herbs" } };
            agent.ApplyRealmState(data, false);
            Assert.IsFalse(spells.KnowsAbility(job.trackingAbility));
            data.professions = new() { new MMOProfessionProgress { id = job.id, skill = 45 } };
            agent.ApplyRealmState(data, false);
            Assert.AreSame(job.trackingAbility, agent.FindAbilityById("track_herbs"));
            Assert.AreEqual(1, spells.KnownAbilities.Count(a => a == job.trackingAbility));
            skills.ToggleTracking(job, out _);
            var window = new GameObject("Book", typeof(RectTransform));
            window.transform.SetParent(player.transform);
            window.AddComponent<MMOSpellBookPresenter>().Configure(spells);
            var labels = window.GetComponentsInChildren<Text>(true);
            Assert.IsTrue(labels.Any(t => t.text.Contains("45/75")));
            var tracker = labels.Single(t => t.text.StartsWith("Track Herbs"));
            StringAssert.Contains("Tracking", tracker.text);
            Assert.IsNotNull(tracker.GetComponentInParent<MMOSpellBookAbilityView>());
        }

        [Test]
        public void BuildContentIncludesAllHerbsAndStarterRoutes()
        {
            var content = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            Assert.AreSame(job.trackingAbility, content.FindAbility("track_herbs"));
            Assert.AreEqual(3, catalog.types.Count(t => t.profession == job));
            var home = MMOPatrolWorld.OathfireHerbalistLocation + Vector3.up * 49;
            for (int i = 0; i < catalog.types.Count; ++i)
            {
                var t = catalog.types[i];
                if (t.profession != job) continue;
                Assert.IsTrue(t.mesh && t.material && t.item.Icon && !t.tool);
                Assert.IsTrue(t.material.IsKeywordEnabled("_ALPHATEST_ON"));
                Assert.That(t.mesh.bounds.size.y, Is.InRange(.8f, 1.5f));
                Assert.AreSame(t.item, content.FindItem(t.item.ItemId));
                Assert.AreEqual(MMOItemType.Material, t.item.ItemType);
                Assert.IsTrue(catalog.sites.Any(s => s.type == i && Vector3.Distance(s.position, home) < 160));
                Assert.AreEqual(5, t.seconds);
                Assert.AreEqual(0, t.Chance(75));
            }
            Assert.AreEqual(catalog.sites.Count, catalog.sites.Select(s => s.position).Distinct().Count());
            Assert.IsTrue(catalog.sites.All(s => s.type >= 0 && s.type < catalog.types.Count && s.scale > 0));
        }

        [Test]
        public void GatheringRequiresRangeSkillAndRoomForEntireStack()
        {
            skills.Learn(job, null, out _);
            var type = catalog.types.Single(t => t.item.ItemId == "cindercoil");
            var site = new MMOResourceSite { position = Vector3.forward * 4 };
            var node = new MMOResourceNode(0, site, type);
            Assert.IsFalse(node.Check(skills, 0, out string failure));
            StringAssert.Contains("15", failure);
            skills.Get(job).skill = 15;
            Assert.IsTrue(node.Check(skills, 0, out _));
            Assert.AreEqual(1, type.Chance(15));
            Assert.AreEqual(.65f, type.Chance(40));
            Assert.AreEqual(.25f, type.Chance(65));
            Assert.Less(type.FailureChance(40), type.FailureChance(15));
            player.transform.position = -Vector3.forward * 2;
            Assert.IsFalse(node.Check(skills, 0, out _));
            bags.Resize(1);
            bags.SetSlot(0, type.item, type.item.MaxStackSize - 1);
            Assert.IsFalse(type.CanGather(75, bags, 2, out _));
            Assert.IsTrue(type.CanGather(75, bags, 1, out _));
        }

        [Test]
        public void SnapshotVersionsProtectSharedDepletionAndNearbyMarkers()
        {
            var node = new MMOResourceNode(5, catalog.sites[0], catalog.types[catalog.sites[0].type]);
            var eye = node.Site.position;
            Assert.IsFalse(node.TryMarker(null, eye, 72, out _));
            Assert.IsFalse(node.TryMarker(MMOProfession.Skinning, eye, 72, out _));
            Assert.IsFalse(node.TryMarker(job, eye + Vector3.right * 90, 72, out _));
            Assert.IsTrue(node.TryMarker(job, eye, 72, out var marker));
            Assert.AreEqual(MMOMapMarkerType.Resource, marker.MarkerType);
            Assert.AreEqual(node.Type.item.DisplayName, marker.Label);
            Assert.IsTrue(node.Apply(1));
            Assert.IsFalse(node.Apply(0));
            Assert.IsFalse(node.TryMarker(job, eye, 72, out _));
            Assert.IsTrue(node.Apply(2));
            Assert.IsFalse(node.Apply(1));
            Assert.IsTrue(node.TryMarker(job, eye, 72, out _));
            Assert.IsFalse(node.Check(skills, 0, out var reason));
            StringAssert.Contains("no longer", reason);
        }

        [Test]
        public void HoverChangesOnlyOneRendererAndLeavesNoCollisionBarrier()
        {
            var type = catalog.types[catalog.sites[0].type];
            var node = new MMOResourceNode(0, catalog.sites[0], type);
            var view = MMOGatheringView.Create(node, player.transform);
            var renderer = view.GetComponent<MeshRenderer>();
            Assert.IsTrue(view.GetComponent<Collider>().isTrigger);
            Assert.AreSame(type.material, renderer.sharedMaterial);
            view.Highlight(true);
            Assert.IsTrue(renderer.HasPropertyBlock());
            view.Highlight(false);
            Assert.IsFalse(renderer.HasPropertyBlock());
            Assert.AreSame(type.material, renderer.sharedMaterial);
        }
    }
}
