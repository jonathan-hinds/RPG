using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    public sealed partial class MageSpellVfx
    {
        static Color Rime(float alpha) => new(.52f, 1.75f, 2.6f, alpha);

        void Condense(Vector3 palm, float t, float fade)
        {
            float charge = SmoothStep(0, 1, t / Max(.01f, duration));
            float size = (.1f + .21f * charge) * fade;
            Vector3 aim = (Target - palm).normalized;
            if (aim.sqrMagnitude < .1f) aim = transform.forward;
            Quaternion frame = Quaternion.LookRotation(aim);
            draw.Glow(palm, size * 2.8f, Density.Cold, fade);
            draw.Plume(palm - up * size, up * size * 2.4f, size * 1.45f, Density.Hoarfrost, t, fade);
            // Fragments draw inward and turn point-first just before release.
            for (int i = 0; i < (draw.Distant ? 5 : 11); ++i)
            {
                float u = Repeat(t * (.76f + Hash(i) * .46f) + Hash(i+19), 1);
                float angle = i * 2.4f + t * 2.1f + u;
                Vector3 spoke = frame * new Vector3(Cos(angle), Sin(angle), .45f - Hash(i+12));
                Vector3 point = palm + spoke * size * (.26f + 2 * (1-u) * (1-u));
                float weight = Sin(PI*u) * fade;
                draw.Crystal(point, (aim * (.37f+charge) - spoke * (1-u)) * size * weight,
                    .23f * size * weight, Ice(weight), angle);
            }
        }

        void IceLance(Vector3 p, Vector3 axis, float t)
        {
            float distance = Distance(ctx.SourcePosition, p);
            float length = Min(3.65f, distance + .16f);
            float scale = .44f + .56f * SmoothStep(0, 1, distance / 1.35f);
            Quaternion frame = transform.rotation;
            Vector3 point = p + axis * (.42f * scale);
            Vector3 shoulder = point - axis * (1.03f * scale);
            float roll = 4.2f * t;
            draw.Lance(point, frame, scale, roll);
            draw.Glow(shoulder, 1.21f * scale, Density.Cold, 1.28f);
            draw.Plume(p, -axis * length, .76f * scale, Density.Hoarfrost, t, 1.12f);
            // Swept fins surround a hollow, luminous heel, visible from the caster's view.
            for (int i = 0; i < 5; ++i)
            {
                float a = roll + i * (2*PI/5);
                Vector3 spoke = frame * new Vector3(Cos(a), Sin(a), 0);
                Vector3 heel = shoulder + scale * (.34f * spoke - axis * (.28f + .41f * Hash(i+7)));
                draw.Crystal(heel, scale * (axis * (.68f + .28f * Hash(i)) - spoke * .24f),
                    .115f * scale, Ice(.94f), a);
            }
            for (int i = 0; i < (draw.Distant ? 10 : 42); ++i)
            {
                // Advance one wake length at flight speed so the shed chips hang in space.
                float u = Repeat(t * ctx.Ability.Projectile.Speed / 3.65f + Hash(i+53), 1);
                if (u * 3.65f > length) continue;
                float a = i * 2.4f + u * .64f;
                Vector3 spoke = frame * new Vector3(Cos(a), Sin(a), 0);
                Vector3 at = p - axis * (u * 3.65f) + spoke * (.2f + u * (.12f + .48f * Hash(i)));
                float size = .017f + .032f * Hash(i+6);
                if (i % 4 == 0)
                    draw.Crystal(at, axis * size * 5 + spoke * size, size, Ice(1-u), a);
                else
                    draw.Fleck(at, -axis * size * 4, size, Rime(1-u));
            }
        }

        void Splinter(Vector3 p, float t)
        {
            Vector3 direction = p - ctx.SourcePosition;
            Quaternion frame = direction.sqrMagnitude > .001f ? Quaternion.LookRotation(direction) : transform.rotation;
            float opening = 1 - Pow(1 - Clamp01(t / .24f), 3);
            float mist = 1 - SmoothStep(0, 1, t / .68f);
            draw.Glow(p, 1.2f + opening, Density.Cold, 2.8f * (1 - SmoothStep(0, 1, t / .23f)));
            draw.Plume(p + frame * forward * .61f, frame * back * (1.1f + opening * 1.3f),
                .43f + opening * .93f, Density.Hoarfrost, t, mist * .92f);
            if (!draw.Distant)
            {
                for (int i = 0; i < 3; ++i)
                {
                    Vector3 jet = frame * new Vector3(Cos(i*2.1f), Sin(i*2.1f), -.48f);
                    draw.Plume(p, jet * (.32f + opening * 1.45f), .54f, Density.Hoarfrost, t, mist * .65f, i*.38f);
                }
            }
            // Split across the incoming trajectory, then let each piece tumble and drop.
            for (int i = 0; i < (draw.Distant ? 12 : 33); ++i)
            {
                float seed = Hash(i+20);
                float age = t - .072f * seed;
                float u = age / (.34f + Hash(i+48) * .52f);
                if (u < 0 || u >= 1) continue;
                float a = i * 2.4f;
                Vector3 radial = frame * new Vector3(Cos(a), Sin(a), .94f * Hash(i+32) - .62f);
                Vector3 pos = p + radial * ((.62f + 1.14f * seed) * (1 - Exp(-age * 7)))
                    + up * age * (1.64f - age * 5.8f);
                if (pos.y < p.y - .82f) continue;
                float spin = (i % 2 == 0 ? -1 : 1) * age * (4 + 8 * seed);
                Vector3 axis = radial * Cos(spin) + frame * forward * Sin(spin);
                float size = (.16f + .54f * Pow(Hash(i+13), 2)) * (1-u*u);
                draw.Crystal(pos, axis * size, size * .26f, Ice(1-u*u), a + spin);
            }
            Sparks(p, t, 60, .84f, Rime(.96f), -1.35f);
        }
    }

    internal sealed partial class MageSpellRenderer
    {
        // Two offset rings give the spear a long cutting edge and a broken back.
        internal void Lance(Vector3 point, Quaternion frame, float scale, float roll)
        {
            int first = positions.Count;
            Vertex(point, new Color(.72f, 1.8f, 2.5f), 1, 1);
            Vertex(point + frame * back * (1.57f * scale), new Color(.37f, 1.55f, 2.7f), .9f, 1);
            for (int j = 0; j < 6; ++j)
            {
                float a = roll + j * PI / 3;
                float depth = .91f + .16f * Sin(j * 4);
                Vector3 ridge = new(Cos(a) * .31f, Sin(a) * .29f, -depth);
                Vector3 heel = new(Cos(a+.26f) * .21f, Sin(a+.26f) * .2f, -1.32f);
                Vertex(point + frame * ridge * scale, new Color(.016f, .34f, 1.24f), .44f, 1);
                Vertex(point + frame * heel * scale, new Color(.065f, .84f, 1.48f), .15f, 1);
                int m = first + 2 + j*2, n = first + 2 + (j+1)%6*2;
                Triangle(first,m,n);
                Triangle(m,m+1,n);
                Triangle(n,m+1,n+1);
                Triangle(first+1,n+1,m+1);
            }
        }
    }
}
