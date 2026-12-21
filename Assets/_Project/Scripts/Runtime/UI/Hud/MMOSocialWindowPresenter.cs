using RPGClone.CharacterSelection;
using RPGClone.Multiplayer;
using RPGClone.Services;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class MMOSocialWindowPresenter : MonoBehaviour
    {
        private Text characterText;
        private Text realmText;
        private Text partyText;
        private float refreshAt;

        private void Awake() => Build();
        private void OnEnable() { Build(); Refresh(); }
        private void Update() { if (Time.unscaledTime >= refreshAt) Refresh(); }
        public void Toggle() { gameObject.SetActive(!gameObject.activeSelf); }

        private void Build()
        {
            if (realmText != null) return;
            bool authored = MMOStandardWindow.HasAuthoredWindowLayout(gameObject);
            if (!authored && transform.childCount > 0) MMOUiFactory.DestroyChildren(transform);
            if (!authored) MMOStandardWindow.ApplySecondaryPlacement((RectTransform)transform);
            MMOStandardWindow window = MMOStandardWindow.Ensure(gameObject, "Realm and Group", () => gameObject.SetActive(false));
            RectTransform content = window.ContentRoot;
            characterText = Label(content, "Character", -18f, 30f);
            realmText = Label(content, "Realm", -58f, 52f);
            partyText = Label(content, "Group", -120f, 150f);
            Text help = Label(content, "Help", -286f, 80f);
            help.text = "Right-click another player's target frame to invite them to a group, trade, or duel. Group leaders can promote or remove members from the same menu.";
            Button leave = MMOUiFactory.CreateTextButton("Leave Group", content, "Leave Group", new Vector2(160f, 34f), MMONpcWindowFrame.ButtonColor);
            RectTransform rect = leave.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(14f, -378f);
            leave.onClick.AddListener(() => MMORealmCommands.Send("group.leave"));
            if (MMOWindowStyle.Active)
            {
                ((RectTransform)transform).sizeDelta = new(462, 496);
                MMOHudStyle.Lettering(characterText, 20, MMOHudStyle.Gold);
                realmText.color = MMOWindowStyle.Accent;
                realmText.fontSize = 15;
                partyText.fontSize = 15;
                partyText.lineSpacing = 1.2f;
                help.color = MMOWindowStyle.Muted;
                help.fontSize = 14;
                MMOWindowStyle.Caption(content, "PARTY", 14, 89, 100);
                var members = MMOUiFactory.CreateRect("Party members", content);
                MMOHudStyle.Place(members, Vector2.up, 0, -115, 406, 158);
                MMOWindowStyle.Panel(members, MMOHudGraphic.Shape.Card, false);
                members.SetAsFirstSibling();
                partyText.rectTransform.anchoredPosition = new(14, -128);
                MMOWindowStyle.ButtonSkin(leave);
                MMOHudStyle.Place(leave.transform, Vector2.right, 0, 0, 148, 36);
            }
        }

        private static Text Label(Transform parent, string name, float y, float height)
        {
            Text label = MMOUiFactory.CreateText(name, parent, 13, FontStyle.Normal, TextAnchor.UpperLeft);
            RectTransform rect = label.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(14f, y);
            rect.sizeDelta = new Vector2(-28f, height);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            return label;
        }

        private void Refresh()
        {
            if (realmText == null) return;
            refreshAt = Time.unscaledTime + 0.5f;
            characterText.text = MMOCharacterSession.HasSelectedCharacter ? MMOCharacterSession.SelectedCharacter.DisplayName : "No character selected";
            realmText.text = MMONetcodeSessionService.IsConnected ? "Virginia realm — online" : "Realm disconnected";
            MMOPartySnapshot party = MMOGameplaySessionService.Party.GetCurrentParty();
            partyText.text = party.members.Count <= 1 ? "You are not in a group." : $"Group ({party.members.Count}/5)";
            if (party.members.Count > 1)
                foreach (MMOPartyMember member in party.members)
                    partyText.text += "\n" + member.displayName + (member.isLeader ? " (Leader)" : string.Empty);
        }
    }
}
