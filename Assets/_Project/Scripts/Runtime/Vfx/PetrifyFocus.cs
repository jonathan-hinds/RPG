using RPGClone.Abilities;
using UnityEngine;
using static UnityEngine.Mathf;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    internal sealed class PetrifyFocus : MonoBehaviour
    {
        private MMOAbilitySystem source;
        private MMOAbilityVfxAnchors hands;
        private MageSpellRenderer fx;

        public void Begin(MMOAbilitySystem caster, MMOAbilityVfxAnchors anchors)
        {
            source = caster;
            hands = anchors;
            if (Supported()) fx = Acquire();
        }

        private void LateUpdate()
        {
            if (!fx || !source) return;
            Draw(source.CurrentCastNormalized);
        }

        internal void Draw(float progress)
        {
            fx.Begin(false);
            for (int side = -1; side <= 1; side += 2)
            {
                var hand = !hands ? null : side < 0 ? hands.LeftHandAnchor : hands.RightHandAnchor;
                Vector3 center = hand ? hand.position : transform.position + transform.rotation * new Vector3(side*.33f,1.26f,.5f);
                fx.Glow(center, .26f + .27f*progress, Density.Violet, .8f + progress);
                for (int i = 0; i < 14; i++)
                {
                    float t = Repeat(progress*2.4f+i*.371f, 1);
                    float a = side*(i*2.4f + t*3);
                    Vector3 v = new Vector3(Cos(a), .82f*Sin(a*1.6f), Sin(a));
                    Vector3 p = center + v*(.09f+.33f*(1-t))*(1-.45f*progress);
                    fx.Fragment(p, v*.093f, .027f, new Color(.62f,.27f,2.6f,Sin(t*PI)),true);
                }
            }
            fx.Finish();
        }

        private void OnDestroy() { if (fx) fx.Recycle(); }
    }
}
