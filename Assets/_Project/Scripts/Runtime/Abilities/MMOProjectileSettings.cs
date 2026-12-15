using System;
using UnityEngine;

namespace RPGClone.Abilities
{
    [Serializable]
    public sealed class MMOProjectileSettings
    {
        [SerializeField] private bool enabled;
        [SerializeField] private float speed = 18f;
        [SerializeField] private float lifetime = 4f;
        [SerializeField] private float minimumTravelSeconds;
        [SerializeField] private float maximumTravelSeconds;
        [SerializeField] private Vector3 originOffset;
        [SerializeField] private Vector3 impactOffset;
        public bool Enabled => enabled;
        public float Speed => speed;
        public float Lifetime => lifetime;
        public bool Timed => maximumTravelSeconds > 0f;
        public MMOProjectileSettings() { }
        public MMOProjectileSettings(float speed, float lifetime, Vector3 origin, Vector3 impact, float minimum = 0, float maximum = 0)
        {
            enabled = true;
            this.speed = Mathf.Max(0.1f, speed);
            this.lifetime = Mathf.Max(0.01f, lifetime);
            minimumTravelSeconds = Mathf.Max(0f, minimum);
            maximumTravelSeconds = Mathf.Max(minimumTravelSeconds, maximum);
            originOffset = origin;
            impactOffset = impact;
        }
        public Vector3 Origin(Transform source) => source.TransformPoint(originOffset);
        public Vector3 Target(Transform target) => target.TransformPoint(impactOffset);
        public float TravelSeconds(float distance) => Timed
            ? Mathf.Clamp(distance / Speed, minimumTravelSeconds, maximumTravelSeconds) : distance / Speed;
    }

    public enum MMOProjectileResult { Flying, Impact, Expired }

    /// <summary>Shared flight math. Only the authoritative launcher supplies a gameplay impact callback.</summary>
    public sealed class MMOProjectileFlight
    {
        private readonly MMOProjectileSettings settings;
        private readonly Vector3 origin;
        private readonly float duration;
        private readonly Action impact;
        private float elapsed;
        private MMOProjectileResult result;
        public Vector3 Position { get; private set; }
        public MMOProjectileFlight(MMOProjectileSettings settings, Vector3 origin, Vector3 initialTarget, Action impact = null)
        {
            this.settings = settings;
            this.origin = origin;
            Position = origin;
            duration = settings.TravelSeconds(Vector3.Distance(origin, initialTarget));
            this.impact = impact;
        }
        public MMOProjectileResult Advance(Vector3 target, float deltaSeconds)
        {
            if (result != MMOProjectileResult.Flying) return result;
            float stepSeconds = Mathf.Min(Mathf.Max(0f, deltaSeconds), Mathf.Max(0f, settings.Lifetime - elapsed));
            elapsed += stepSeconds;
            bool arrived;
            if (settings.Timed)
            {
                float progress = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
                Position = Vector3.Lerp(origin, target, Mathf.SmoothStep(0, 1, progress));
                arrived = progress >= 1f;
            }
            else
            {
                float step = settings.Speed * stepSeconds;
                arrived = (target - Position).sqrMagnitude <= step * step;
                Position = arrived ? target : Vector3.MoveTowards(Position, target, step);
            }
            if (arrived) { result = MMOProjectileResult.Impact; impact?.Invoke(); }
            else if (elapsed >= settings.Lifetime) result = MMOProjectileResult.Expired;
            return result;
        }
    }
}
