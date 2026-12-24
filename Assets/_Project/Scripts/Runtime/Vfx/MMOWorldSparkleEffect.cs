using UnityEngine;

namespace RPGClone.Vfx
{
    // Shared additive glints. Each mote brightens and fades on its own as it rises.
    public sealed class MMOWorldSparkleEffect : MonoBehaviour
    {
        private static Material glints;

        public void Configure(Color color, float radius)
        {
            if (Multiplayer.MMORealmConfiguration.IsServerProcess) return;
            var particles = GetComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.72f, 1.55f);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.055f, .34f);
            main.startColor = new ParticleSystem.MinMaxGradient(color, new Color(1f, .99f, .88f));
            main.startRotation = new ParticleSystem.MinMaxCurve(.51f, 1.04f);
            main.maxParticles = 60;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var emission = particles.emission;
            emission.rateOverTime = 34;
            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            shape.scale = new Vector3(1, .38f, 1);
            var drift = particles.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = new ParticleSystem.MinMaxCurve(-.07f, .07f);
            drift.y = new ParticleSystem.MinMaxCurve(.24f, .61f);
            drift.z = new ParticleSystem.MinMaxCurve(-.07f, .07f);
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0,0),
                new Keyframe(.29f,1), new Keyframe(.58f,.34f), new Keyframe(.72f,.55f), new Keyframe(1,0)));
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(color, 1) },
                new[] { new GradientAlphaKey(0,0), new GradientAlphaKey(1,.2f), new GradientAlphaKey(.8f,.6f), new GradientAlphaKey(0,1) });
            fade.color = gradient;
            var renderer = GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.minParticleSize = 0;
            renderer.maxParticleSize = .09f;
            if (!glints) glints = CreateGlint();
            renderer.sharedMaterial = glints;
        }

        private static Material CreateGlint()
        {
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float u = Mathf.Abs(x - 31.5f) / 32, v = Mathf.Abs(y - 31.5f) / 32;
                float r = Mathf.Sqrt(u*u + v*v);
                float core = Mathf.Exp(-48*r*r) + .47f * Mathf.Exp(-5*r*r);
                float flare = Mathf.Exp(-38 * Mathf.Min(u,v) * (.55f + r)) * Mathf.Max(0, 1-r);
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(core + 1.7f * flare)));
            }
            tex.Apply(true, true);
            var material = new Material(MMOParticleMaterialUtility.GetParticleMaterial(Color.white));
            foreach (string property in new[] { "_BaseMap", "_MainTex" })
                if (material.HasProperty(property)) material.SetTexture(property, tex);
            return material;
        }
    }
}
