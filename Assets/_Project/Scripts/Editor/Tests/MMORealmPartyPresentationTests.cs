using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RPGClone.CharacterSelection;
using RPGClone.Characters;
using RPGClone.Multiplayer;
using RPGClone.Services;
using RPGClone.UI;
using RPGClone.World;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.EditorTests
{
    // Presentation regression checks using the real group snapshot/application path.
    // These do not simulate peers or establish end-to-end networking success.
    public sealed class MMORealmPartyPresentationTests
    {
        private readonly List<GameObject> objects = new();
        private MMOCharacterIdentity local;
        private MMOCharacterIdentity friend;

        [SetUp]
        public void SetUp()
        {
            MMOCharacterSession.Clear();
            MMOGameplaySessionService.EndSession();
            local = Character("Local");
            friend = Character("Friend");
            MMOGameplaySessionService.LocalPlayer.SetLocalPlayer(local.gameObject, "local-account", "local");
            MMOGameplaySessionService.Players.Register(new MMOPlayerParticipant("friend-account", "friend", false, false, friend));
            MMOGameplaySessionService.Players.Register(new MMOPlayerParticipant("other-account", "other", false, false, Character("Other")));
        }

        [TearDown]
        public void TearDown()
        {
            // Destroy the presenter first so its subscriptions cannot outlive its UI.
            for (int i = objects.Count - 1; i >= 0; i--)
            {
                if (objects[i].TryGetComponent(out MMOUnitFramePresenter presenter)) Lifecycle(presenter, "OnDisable");
                Object.DestroyImmediate(objects[i]);
            }
            objects.Clear();
            MMOGameplaySessionService.EndSession();
            MMOCharacterSession.Clear();
        }

        [Test]
        public void GroupSnapshots_AddAndRemoveFramesWithoutPlayerPresenceChanging()
        {
            GameObject hud = Hud();
            Assert.That(Frames(hud), Is.Empty);
            ApplyGroup("local", "friend");
            MMOUnitFrameView[] joined = Frames(hud);
            Assert.That(joined.Length, Is.EqualTo(1));
            Assert.That(joined[0].BoundCharacter, Is.SameAs(friend));
            friend.Health.SetCurrent(42);
            Assert.That(joined[0].GetComponentsInChildren<Text>().Any(text => text.text == $"42/{friend.Health.MaxValue}"), Is.True);
            ApplyGroup();
            Assert.That(Frames(hud), Is.Empty);
            Assert.That(MMOGameplaySessionService.Players.Participants.Count, Is.EqualTo(3));
        }

        [Test]
        public void Portrait_FollowsAnimatedHeadWhenBootsContainAnotherHeadBone()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Player/PlayerCapsule.prefab");
            var boots = UnityEditor.AssetDatabase.LoadAssetAtPath<MMOEquipmentVisualDefinition>(
                "Assets/_Project/Equipment/Armor/Leather/Wolfpelt Treads/EV_Wolfpelt_Treads.asset");
            var player = Object.Instantiate(prefab);
            objects.Add(player);
            var animator = player.GetComponentInChildren<Animator>();
            var expected = animator.transform.Find("root/root.x/spine_01.x/spine_02.x/neck.x/head.x");
            Assert.That(expected, Is.Not.Null);
            player.GetComponent<RPGClone.Player.MMOPlayerEquipmentVisuals>()
                .SetDirectVisualDefinitions(new[] { boots });
            Assert.That(animator.GetComponentsInChildren<Transform>().Count(t => t.name == "head.x"),
                Is.GreaterThan(1), "The outfit must include a duplicate head bone.");
            var type = typeof(MMOUnitFramePresenter).Assembly.GetType("RPGClone.UI.MMOUnitPortraits", true);
            var find = type.GetMethod("FindHead", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(find.Invoke(null, new object[] { animator }), Is.SameAs(expected));
        }

        [Test]
        public void SelectedPartyMember_SharesPortraitCameraAndKeepsAnimatingUntilBothFramesRelease()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Player/PlayerCapsule.prefab");
            var model = Object.Instantiate(prefab.GetComponentInChildren<Animator>(), friend.transform);
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.updateWhenOffscreen = false;
            var hud = Hud();
            var presenter = hud.GetComponent<MMOUnitFramePresenter>();
            var target = hud.GetComponentsInChildren<MMOUnitFrameView>(true)
                .Single(view => view.FrameStyle == MMOUnitFrameStyle.Target);
            ApplyGroup("local", "friend");
            target.Bind(friend);
            Lifecycle(presenter, "LateUpdate");

            var selected = target.GetComponentInChildren<RawImage>();
            var party = Frames(hud).Single().GetComponentInChildren<RawImage>();
            Assert.That(selected.texture, Is.InstanceOf<RenderTexture>());
            Assert.That(selected.texture, Is.SameAs(party.texture));
            Assert.That(selected.uvRect.Overlaps(party.uvRect), Is.False);
            Assert.That(selected.raycastTarget, Is.False);
            Assert.That(skin.updateWhenOffscreen, Is.True);
            Assert.That(friend.GetComponentsInChildren<Animator>().Length, Is.EqualTo(1));

            friend.Health.SetCurrent(42);
            target.Bind(friend);
            Assert.That(target.transform.Find("Portrait Mask/Portrait Initial").GetComponent<Text>().enabled, Is.False);
            target.Clear();
            Lifecycle(presenter, "LateUpdate");
            Assert.That(selected.texture, Is.Null);
            Assert.That(skin.updateWhenOffscreen, Is.True);
            ApplyGroup();
            Lifecycle(presenter, "LateUpdate");
            Assert.That(skin.updateWhenOffscreen, Is.False);
        }

        [Test]
        public void MapMarkers_TrackOnlyCurrentParty_AndDisappearOnLeave()
        {
            Assert.That(Markers(), Is.Empty);
            ApplyGroup("local", "friend");
            friend.transform.position = new Vector3(10, 0, 20);
            List<MMOMapMarkerData> joined = Markers();
            Assert.That(joined.Select(marker => marker.MarkerId), Is.EqualTo(new[] { "player_friend" }));
            Assert.That(joined[0].WorldPosition, Is.EqualTo(friend.transform.position));
            ApplyGroup();
            Assert.That(Markers(), Is.Empty);
            Assert.That(MMOGameplaySessionService.Players.Participants.Count, Is.EqualTo(3));
        }

        [Test]
        public void ReenabledHud_UsesLatestGroupSnapshot()
        {
            GameObject hud = Hud();
            ApplyGroup("local", "friend");
            Assert.That(Frames(hud).Length, Is.EqualTo(1));
            Lifecycle(hud.GetComponent<MMOUnitFramePresenter>(), "OnDisable");
            hud.SetActive(false);
            ApplyGroup();
            hud.SetActive(true);
            Lifecycle(hud.GetComponent<MMOUnitFramePresenter>(), "OnEnable");
            Assert.That(Frames(hud), Is.Empty);
        }

        [Test]
        public void EndingSession_ClearsGroupAndInvitationCache()
        {
            ApplyGroup("local", "friend");
            MMORealmGroups.State.invitations.Add(new MMORealmGroupInvite { id = "pending", sender = "other", recipient = "local" });
            int notifications = 0;
            System.Action onChanged = () => notifications++;
            MMOGameplaySessionService.Party.Changed += onChanged;
            try
            {
                MMOGameplaySessionService.EndSession();
                Assert.That(MMORealmGroups.State.groups, Is.Empty);
                Assert.That(MMORealmGroups.State.invitations, Is.Empty);
                Assert.That(notifications, Is.EqualTo(1));
                Assert.That(Markers(), Is.Empty);
            }
            finally { MMOGameplaySessionService.Party.Changed -= onChanged; }
        }

        private MMOCharacterIdentity Character(string name)
        {
            GameObject actor = new(name);
            objects.Add(actor);
            return actor.AddComponent<MMOCharacterIdentity>();
        }

        private GameObject Hud()
        {
            GameObject hud = new("Party Regression HUD", typeof(RectTransform));
            objects.Add(hud);
            hud.SetActive(false);
            MMOUnitFrameView player = Object.Instantiate(Resources.Load<MMOUnitFrameView>("RPGClone/UI/UnitFrames/PlayerUnitFrame"), hud.transform);
            MMOUnitFrameView target = Object.Instantiate(Resources.Load<MMOUnitFrameView>("RPGClone/UI/UnitFrames/TargetUnitFrame"), hud.transform);
            MMOUnitFramePresenter presenter = hud.AddComponent<MMOUnitFramePresenter>();
            typeof(MMOUnitFramePresenter).GetField("autoResolveReferences", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(presenter, false);
            presenter.Configure(local, null, player, target);
            hud.SetActive(true);
            // EditMode does not drive regular MonoBehaviour lifecycle callbacks.
            // Invoke the production subscription boundary, without a test runtime shim.
            Lifecycle(presenter, "OnEnable");
            return hud;
        }

        private static MMOUnitFrameView[] Frames(GameObject hud) => hud.transform.Find("Party Frames").GetComponentsInChildren<MMOUnitFrameView>();
        private static void Lifecycle(MMOUnitFramePresenter presenter, string method) =>
            typeof(MMOUnitFramePresenter).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(presenter, null);
        private static List<MMOMapMarkerData> Markers()
        {
            List<MMOMapMarkerData> result = new();
            MMOPlayerMapMarkerProvider.AddRemotePlayerMarkers(result);
            return result;
        }

        private static void ApplyGroup(params string[] members)
        {
            MMORealmGroupState snapshot = new();
            if (members.Length > 1) snapshot.groups.Add(new MMORealmGroup { id = "party", leader = members[0], members = new List<string>(members) });
            MMORealmGroups.Apply(JsonUtility.FromJson<MMORealmGroupState>(JsonUtility.ToJson(snapshot)));
        }
    }
}
