using RPGClone.Multiplayer;
using RPGClone.Player;
using UnityEngine;
using static RPGClone.Vfx.MageSpellRenderer;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace RPGClone.Vfx
{
    // Only confirmed applications and heal events play these short one-shots.
    public sealed class CleansingRainVfx : MonoBehaviour
    {
        static Material water;
        static readonly int Feet = Shader.PropertyToID("_Feet");
        static readonly int Age = Shader.PropertyToID("_Age");
        Transform owner;
        MMOPlayerEquipmentVisuals gear;
        ArmorSurface skin;
        MaterialPropertyBlock props;
        MageSpellRenderer draw;
        bool refit, volumes;
        float start, height;
        int seed;

        public static void Play(Transform target)
        {
            if (!Application.isPlaying || !target || MMORealmConfiguration.IsServerProcess) return;
            var rain = new GameObject("Cleansing Rain");
            rain.AddComponent<CleansingRainVfx>().Initialize(target);
        }

        void Initialize(Transform target)
        {
            if (!SupportsFacets())
            {
                Destroy(gameObject);
                return;
            }
            owner = target;
            start = Time.time;
            seed = Time.frameCount % 997;
            var body = target.GetComponent<CharacterController>();
            height = body ? Clamp(body.height * Abs(target.lossyScale.y), 1.2f, 3.5f) : 2f;
            draw = Acquire();

            volumes = SupportsShaman();
            if (!Supported()) return;
            if (!water)
            {
                var shader = Resources.Load<Shader>("CleansingRain");
                if (!shader || !shader.isSupported) return;
                water = new Material(shader);
                water.SetTexture("_Field", Turbulence);
            }
            props = new MaterialPropertyBlock();
            skin = new ArmorSurface(transform, owner, water);
            gear = owner.GetComponent<MMOPlayerEquipmentVisuals>();
            if (gear) gear.VisualsRebuilt += Refit;
            refit = true;
        }

        void Refit(MMOPlayerEquipmentVisuals _) => refit = true;

        void OnDisable()
        {
            if (gear) gear.VisualsRebuilt -= Refit;
            if (draw) draw.Recycle();
            draw = null;
        }

        void LateUpdate()
        {
            float t = Time.time - start;
            if (!owner || !owner.gameObject.activeInHierarchy || t >= 1.32f)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            Draw(t, Camera.main);
        }

        void Draw(float t, Camera view)
        {
            Vector3 p = owner.position;
            float range = view ? Distance(view.transform.position, p) : 0;
            draw.Begin(range > 22);
            if (skin != null)
            {
                if (refit && range < 55) { skin.Fit(); refit = false; }
                props.SetVector(Feet, new Vector4(p.x, p.y, p.z, 1 / height));
                props.SetFloat(Age, t);
                skin.Draw(range, props);
            }
            if (range < 65) Absorb(p, t);
            draw.Finish();
        }

        static float Hash(int i) => Repeat(Sin(i * 71.13f + 17.9f) * 27973.41f, 1);
        static Vector3 Radial(float a) => new(Cos(a), 0, Sin(a));

        // Each drop hits the crown or shoulders, rebounds, then reverses course
        // and sinks into the same chest pulse that runs over the animated skin.
        void Absorb(Vector3 p, float t)
        {
            if (t > .95f) return;
            if (volumes)
            {
                float pulse = SmoothStep(0, 1, (t - .43f) / .2f) * SmoothStep(1, 0, (t - .63f) / .29f);
                draw.Field(p + up * (.515f * height), up * (.25f * height),
                    height * .16f, Element.Life, t, .62f * pulse);
            }
            if (t > .74f) return;
            Quaternion facing = owner.rotation;
            Vector3 shoulder = facing * right;
            int count = draw.Distant ? 28 : 76;
            for (int i = 0; i < count; i++)
            {
                int id = seed + i * 7;
                float size = Hash(id);
                float launch = .22f * Hash(id + 1);
                float age = t - launch;
                if (age < 0) continue;

                // An oval footprint follows the shoulders. Larger drops have
                // round, reflective heads while fine spray tapers to mist.
                Vector3 dir = facing * Radial(i * 2.39996f + seed);
                float r = Sqrt(Hash(id + 2));
                Vector3 reach = dir * (.13f * r) + shoulder * (.09f * r * Dot(dir, shoulder));
                float hit = Lerp(1.01f, .73f, SmoothStep(0, 1, (r - .32f) / .58f));
                float top = 1.17f + .22f * Hash(id + 3);
                float fall = (top - hit) / (3.5f + size);
                float width = (.004f + size * size * .012f) * height;
                Vector3 contact = reach + up * hit;
                Vector3 head, tail;
                float opacity;
                if (age < fall)
                {
                    float u = age / fall;
                    float y = (top - hit) * (1 - u * (.65f + .35f * u));
                    head = contact + (up + dir * .12f) * y;
                    tail = (up + dir * .12f) * Min(.09f + .12f * size, (top - hit - y) + .02f);
                    opacity = SmoothStep(0, 1, age * 40);
                }
                else
                {
                    float flight = age - fall;
                    float duration = .59f + .13f * Hash(id + 4) - launch - fall;
                    if (flight >= duration) continue;
                    float u = flight / duration;
                    float pull = SmoothStep(0, 1, (u - .36f) / .64f);
                    float spread = (.048f + .083f * Hash(id + 5)) * (1 - Pow(1 - u, 4));
                    float y = (.34f + .46f * Hash(id + 6)) * u - 1.13f * u * u;
                    Vector3 bead = contact + dir * spread + up * y;
                    head = Lerp(bead, up * .64f, pull);
                    tail = Lerp(-dir * .03f - up * (.025f - u * .1f),
                        (bead - up * .64f) * .28f, pull);
                    opacity = SmoothStep(1, 0, (u - .78f) / .22f);
                    width *= 1 - .55f * pull;
                }
                Vector3 point = p + height * head;
                if (size > .68f && !draw.Distant)
                    draw.Raindrop(point, height * tail, width, opacity);
                else
                    draw.Fleck(point, height * tail, width, new Color(.23f, 1.45f, 1.53f, opacity * .8f));
            }
        }
    }

    internal sealed partial class MageSpellRenderer
    {
        // Use the same water shading as Water Shield, on a collection of
        // individual teardrops. All drops share the existing dynamic mesh.
        internal void Raindrop(Vector3 point, Vector3 tail, float width, float opacity)
        {
            if (opacity < .01f || tail.sqrMagnitude < .000001f) return;
            Vector3 axis = tail.normalized;
            Vector3 side = Cross(axis, Abs(axis.y) > .9f ? right : up).normalized;
            Vector3 across = Cross(axis, side);
            int start = positions.Count;
            const int segments = 6;
            void WetVertex(Vector3 at, Vector3 normal, float foam, float alpha)
            {
                Vector3 packed = .5f * (one + normal);
                Vertex(at, new Color(packed.x, packed.y, packed.z, alpha * opacity), foam, -9);
            }
            WetVertex(point - axis * width, -axis, .84f, 1);
            WetVertex(point + tail, axis, .35f, .05f);
            for (int i = 0; i < segments; i++)
            {
                float a = i * (2 * PI / segments);
                Vector3 radial = side * Cos(a) + across * Sin(a);
                WetVertex(point + radial * width, radial, .68f, .93f);
                WetVertex(point + tail * .32f + radial * width * .7f, radial, .42f, .71f);
                int j = start + 2 + i * 2, k = start + 2 + (i + 1) % segments * 2;
                Triangle(start, k, j);
                Triangle(j, k, j + 1);
                Triangle(j + 1, k, k + 1);
                Triangle(j + 1, k + 1, start + 1);
            }
        }
    }
}
