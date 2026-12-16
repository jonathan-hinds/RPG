using System.Collections.Generic;
using UnityEngine;

namespace RPGClone.Water
{
    // The transform origin is the still water line. Use yaw only, unit scale.
    public sealed class MMOWaterBody : MonoBehaviour
    {
        public enum Outline { Inland, CoastalRectangle }
        public Outline outline;
        public Vector2 halfSize = new(24, 20);
        public float phase;
        [Min(1)] public float volumeDepth = 16;
        public Material underwater;
        public ParticleSystem spray;
        public ParticleSystem ripples;

        private static readonly List<MMOWaterBody> Active = new();
        public float Level => transform.position.y;
        public const float FloatDepth = 1.38f;
        public const float BreathDepth = 1.78f;

        private void OnEnable()
        {
            Active.Add(this);
            if (Multiplayer.MMORealmConfiguration.IsServerProcess)
                foreach (var effect in GetComponentsInChildren<ParticleSystem>()) effect.gameObject.SetActive(false);
        }
        private void OnDisable() => Active.Remove(this);

        public float Radius(float angle) => 1 + .079f * Mathf.Sin(3 * angle + phase)
            + .055f * Mathf.Cos(5 * angle - phase) + .027f * Mathf.Sin(8 * angle + phase);

        public float Fraction(Vector3 local)
        {
            float x = local.x / halfSize.x, z = local.z / halfSize.y;
            if (outline == Outline.CoastalRectangle) return Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            return Mathf.Sqrt(x * x + z * z) / Radius(Mathf.Atan2(z, x));
        }

        public static MMOWaterBody At(Vector3 point, float minDepth = 0)
        {
            foreach (var body in Active)
            {
                Vector3 p = body.transform.InverseTransformPoint(point);
                if (-p.y >= minDepth && -p.y <= body.volumeDepth &&
                    Mathf.Abs(p.x) <= body.halfSize.x * 1.17f && Mathf.Abs(p.z) <= body.halfSize.y * 1.17f &&
                    body.Fraction(p) <= 1) return body;
            }
            return null;
        }

        // Last dry point on the pursuit line, allowing room for the baked nav margin.
        public Vector3 Shore(Vector3 from, Vector3 target)
        {
            Vector3 a = transform.InverseTransformPoint(from);
            Vector3 b = transform.InverseTransformPoint(target);
            a.y = b.y = 0;
            Vector3 outward = (a - b).normalized;
            for (int i = 0; i < 12; i++)
            {
                var mid = (a + b) * .5f;
                if (Fraction(mid) > 1) a = mid;
                else b = mid;
            }
            return transform.TransformPoint(a + outward * 2.8f);
        }

        public void Disturb(Vector3 p, bool splash)
        {
            p.y = Level + .075f;
            var emission = new ParticleSystem.EmitParams { position = p };
            if (ripples) ripples.Emit(emission, 1);
            if (!splash || !spray) return;
            for (int i = 0; i < 19; i++)
            {
                float angle = i * 2.4f;
                float radius = 1 + .45f * (i % 4);
                emission.velocity = new Vector3(Mathf.Cos(angle) * radius, 2.2f + .52f * (i % 5), Mathf.Sin(angle) * radius);
                spray.Emit(emission, 1);
            }
        }
    }

    public struct WaterTrail
    {
        private MMOWaterBody previous;
        private float nextRipple;

        public void Update(Vector3 feet, float speed)
        {
            var body = MMOWaterBody.At(feet, .12f);
            bool crossing = body != previous;
            if (crossing || (body && speed > .25f && Time.time >= nextRipple))
            {
                var water = body ? body : previous;
                if (water && Mathf.Abs(water.Level - feet.y) < MMOWaterBody.BreathDepth)
                    water.Disturb(feet, crossing);
                nextRipple = Time.time + .22f;
            }
            previous = body;
        }
    }
}
