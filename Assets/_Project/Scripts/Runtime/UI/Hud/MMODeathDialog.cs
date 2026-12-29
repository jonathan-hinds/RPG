using RPGClone.Multiplayer;
using RPGClone.Services;
using RPGClone.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RPGClone.UI
{
    public sealed class MMODeathDialog : MonoBehaviour
    {
        private Transform player;
        private MMODeathWalk state;
        private long lastSequence;
        private float releaseAt;
        private Text message;
        private Button release, recover, talk, accept, cancel;
        private bool speaking;
        private RectTransform rect;

        public static MMODeathDialog Create(Transform player)
        {
            var hud = FindAnyObjectByType<MMOMapHudPresenter>();
            var canvas = hud ? hud.GetComponentInParent<Canvas>().rootCanvas : FindAnyObjectByType<Canvas>();
            if (!canvas) return null;
            var panel = MMOUiFactory.CreateImage("Death",canvas.transform,MMONpcWindowFrame.BackgroundColor);
            if (MMOWindowStyle.Active) MMOWindowStyle.Panel(panel.transform);
            var ui = panel.gameObject.AddComponent<MMODeathDialog>();
            ui.player = player;
            ui.rect = panel.rectTransform;
            ui.rect.anchorMin = ui.rect.anchorMax = new Vector2(.5f,.81f);
            ui.message = MMOUiFactory.CreateText("Message",panel.transform,15,FontStyle.Bold,TextAnchor.MiddleCenter);
            ui.message.rectTransform.sizeDelta = new Vector2(382,64);
            ui.message.supportRichText = true;
            ui.release = ui.Action("Release Spirit",() => ui.Send("death.release"));
            ui.recover = ui.Action("Resurrect",() => ui.Send("death.recover"));
            ui.talk = ui.Action("Spirit Healer",() => ui.speaking = true);
            ui.accept = ui.Action("Return to life",() => ui.Send("death.healer"));
            ui.cancel = ui.Action("Cancel",() => ui.speaking = false);
            return ui;
        }

        private Button Action(string label, UnityEngine.Events.UnityAction action)
        {
            var button = MMOStandardWindow.CreateQuestActionButton(label,transform,label);
            var r = (RectTransform)button.transform;
            r.anchorMin = r.anchorMax = r.pivot = Vector2.one * .5f;
            r.sizeDelta = new Vector2(158,34);
            button.onClick.AddListener(action);
            return button;
        }

        private void Send(string action) => MMORealmCommands.Send(action,index:state.revision);

        public void Sync(MMODeathWalk life, long sequence)
        {
            if (sequence <= lastSequence) return;
            lastSequence = sequence;
            if (life.revision != state.revision) speaking = false;
            state = life;
            releaseAt = Time.unscaledTime + life.secondsLeft;
            Refresh();
        }

        private void Update()
        {
            if (!player) { Destroy(gameObject); return; }
            if (speaking && Keyboard.current?.escapeKey.wasPressedThisFrame == true) speaking = false;
            var mouse = Mouse.current;
            var camera = MMORuntimeSceneReferences.MainCamera;
            if (state.CanTalk(player.position) && camera && mouse != null && mouse.rightButton.wasPressedThisFrame &&
                (!EventSystem.current || !EventSystem.current.IsPointerOverGameObject()) &&
                Physics.Raycast(camera.ScreenPointToRay(mouse.position.ReadValue()),out var hit,100,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Collide) && hit.transform.GetComponentInParent<MMOGraveyard>()) speaking = true;
            Refresh();
        }

        private void Refresh()
        {
            bool fallen = state.phase == MMOLifePhase.Fallen;
            bool near = state.CanRecover(player.position);
            bool healer = state.CanTalk(player.position);
            speaking &= healer;
            bool buttons = fallen || near || healer;
            rect.sizeDelta = new Vector2(410, buttons ? 128 : 74);
            message.rectTransform.anchoredPosition = new Vector2(0,buttons ? 21 : 0);
            Show(release,fallen,0);
            Show(recover,near && !speaking,healer ? -85 : 0);
            Show(talk,healer && !speaking,near ? 85 : 0);
            Show(accept,speaking,-85);
            Show(cancel,speaking,85);
            string yard = state.Graveyard.Name;
            if (fallen)
            {
                int left = Mathf.Max(0,Mathf.CeilToInt(releaseAt-Time.unscaledTime));
                message.text = $"<color=#ffd080>You have died</color>\nRelease at {yard} in {left/60}:{left%60:00}";
            }
            else if (speaking)
                message.text = $"<color=#92eafa>Spirit Healer</color>\nReturn to life at {yard} with half health and mana?";
            else if (near)
                message.text = "<color=#92eafa>Your body is nearby</color>\nReturn to life here with half health and mana?";
            else
            {
                var delta = state.corpse - player.position;
                int compass = (Mathf.RoundToInt(Mathf.Atan2(delta.x,delta.z) * Mathf.Rad2Deg / 45)+8)%8;
                message.text = $"<color=#92eafa>Your body  ·  {Mathf.CeilToInt(delta.magnitude)} m {Directions[compass]}</color>\n" +
                    (healer ? "Find your body or speak to the Spirit Healer." : "Follow the blue diamond on your map.");
            }
        }

        private static readonly string[] Directions = { "N","NE","E","SE","S","SW","W","NW" };
        private static void Show(Button button, bool visible, int x)
        {
            button.gameObject.SetActive(visible);
            if (visible) ((RectTransform)button.transform).anchoredPosition = new Vector2(x,-30);
        }
    }
}
