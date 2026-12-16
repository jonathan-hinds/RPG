using RPGClone.Multiplayer;
using RPGClone.UI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

namespace RPGClone.Water
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Camera))]
    public sealed class MMOWaterView : MonoBehaviour
    {
        public RectTransform hud;
        private MeshRenderer lens;
        private Image frame, fill;
        private Text label;
        private float displayed = MMOBreath.Capacity;

        private void LateUpdate()
        {
            if (MMORealmConfiguration.IsServerProcess) return;
            var body = MMOWaterBody.At(transform.position);
            ShowUnderwater(body);

            float seconds = MMORealmMessages.BreathSeconds;
            if (seconds == displayed || !hud) return;
            displayed = seconds;
            if (!frame) BuildMeter();
            frame.gameObject.SetActive(seconds < MMOBreath.Capacity);
            fill.rectTransform.anchorMax = new Vector2(seconds / MMOBreath.Capacity, 1);
            fill.color = seconds > 12 ? new Color(.08f,.51f,.65f) : new Color(.78f,.22f,.09f);
            label.text = seconds <= 0 ? "Drowning" : $"Breath   {Mathf.CeilToInt(seconds)}";
        }

        public void ShowUnderwater(MMOWaterBody body)
        {
            if (body && body.underwater)
            {
                if (!lens)
                {
                    var go = new GameObject("Submerged", typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = Vector3.forward * (GetComponent<Camera>().nearClipPlane + .1f);
                    go.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                    lens = go.GetComponent<MeshRenderer>();
                    lens.shadowCastingMode = ShadowCastingMode.Off;
                    lens.receiveShadows = false;
                    lens.allowOcclusionWhenDynamic = false;
                }
                lens.sharedMaterial = body.underwater;
                lens.enabled = true;
            }
            else if (lens) lens.enabled = false;
        }

        private void BuildMeter()
        {
            frame = MMOUiFactory.CreateImage("Breath", hud, new Color(.78f,.61f,.32f), false);
            var rect = frame.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f,.78f);
            rect.sizeDelta = new Vector2(212,23);
            rect.anchoredPosition = Vector2.zero;
            var inset = MMOUiFactory.CreateImage("Inset", rect, new Color(.04f,.08f,.11f), false).rectTransform;
            MMOUiFactory.Stretch(inset);
            inset.offsetMin = Vector2.one * 2;
            inset.offsetMax = -inset.offsetMin;
            fill = MMOUiFactory.CreateImage("Air", inset, Color.cyan, false);
            MMOUiFactory.Stretch(fill.rectTransform);
            label = MMOUiFactory.CreateText("Time", inset, 13, FontStyle.Bold, TextAnchor.MiddleCenter);
            label.raycastTarget = false;
            label.color = Color.white;
            label.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1,-1);
            MMOUiFactory.Stretch(label.rectTransform);
        }

        private void OnDisable()
        {
            if (lens) lens.enabled = false;
            if (frame) frame.gameObject.SetActive(false);
            displayed = MMOBreath.Capacity;
        }
    }
}
