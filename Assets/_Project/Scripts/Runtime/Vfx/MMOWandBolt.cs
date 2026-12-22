using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Player;
using UnityEngine;
using static UnityEngine.Mathf;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    // Presentation only. Damage and the projectile deadline belong to the realm.
    [DefaultExecutionOrder(150)]
    public sealed class MMOWandBolt : MonoBehaviour
    {
        private MageSpellRenderer draw;
        private Transform target;
        private Vector3 aim, tip, offset, previous, direction;
        private MMOProjectileSettings settings;
        private MMOProjectileFlight flight;
        private MMODamageSchool school;
        private float age, burst;
        private bool arrived;
        private MMOPlayerEquipmentVisuals wielder;

        internal static void Launch(MMOAbilitySystem owner, MMOAbilityDefinition ability,
            MMOCharacterIdentity victim, Vector3 point)
        {
            if (Application.isBatchMode || !Supported()) return;
            var wand = MMOAutoAttackController.EquippedWand(owner);
            var renderer = Acquire();
            if (!renderer.TryGetComponent(out MMOWandBolt bolt)) bolt = renderer.gameObject.AddComponent<MMOWandBolt>();
            bolt.draw = renderer;
            bolt.enabled = true;
            bolt.wielder = owner.GetComponent<MMOPlayerEquipmentVisuals>();
            bolt.school = wand ? wand.WandSchool : MMODamageSchool.Arcane;
            bolt.target = victim ? victim.transform : null;
            bolt.settings = ability.Projectile;
            bolt.aim = bolt.target ? bolt.settings.Target(bolt.target) : point + Vector3.up * .85f;
            bolt.tip = bolt.previous = bolt.settings.Origin(owner.transform);
            bolt.direction = (bolt.aim - bolt.tip).normalized;
            bolt.flight = new MMOProjectileFlight(bolt.settings, bolt.tip, bolt.aim);
            bolt.age = bolt.burst = 0f;
            bolt.arrived = false;
            bolt.offset = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (wielder)
            {
                var visual = wielder.FindActiveEquipmentVisual(MMOEquipmentSlotType.Ranged);
                var end = visual ? visual.transform.Find("WandTip") : null;
                if (end)
                {
                    offset = end.position - tip;
                    tip = previous = end.position;
                }
                wielder = null;
            }
            if (target && !arrived) aim = settings.Target(target);
            float dt = Time.deltaTime;
            age += dt;
            if (arrived) burst += dt;
            else
            {
                var result = flight.Advance(aim, dt);
                arrived = result == MMOProjectileResult.Impact;
                if (result == MMOProjectileResult.Expired) { FinishBolt(); return; }
            }
            if (burst > .32f) { FinishBolt(); return; }
            // Keep the simulated duration even when an animated hand is far from the nominal origin.
            Vector3 p = arrived ? aim : flight.Position + offset * (1 - SmoothStep(0, 1, age / .13f));
            if ((p - previous).sqrMagnitude > .0001f) direction = (p - previous).normalized;
            previous = p;
            Paint(draw, school, tip, p, direction, age, arrived ? burst : -1);
        }

        private void FinishBolt()
        {
            enabled = false;
            target = null;
            flight = null;
            draw.Recycle();
        }

        internal static void Paint(MageSpellRenderer art, MMODamageSchool school, Vector3 origin, Vector3 p,
            Vector3 dir, float time, float impact)
        {
            bool fire = school == MMODamageSchool.Fire, ice = school == MMODamageSchool.Frost;
            Density glow = fire ? Density.Heat : ice ? Density.Cold : Density.Violet;
            Color tint = fire ? new Color(2.6f, .38f, .05f) : ice ? new Color(.38f, 1.6f, 2.4f) : new Color(1.15f, .36f, 2.6f);
            var cam = Camera.main;
            art.Begin(cam && (cam.transform.position - p).sqrMagnitude > 900f);
            var side = Vector3.Cross(dir, Abs(dir.y) > .95f ? Vector3.right : Vector3.up).normalized;
            var up = Vector3.Cross(side, dir);
            float flash = Clamp01(1 - time / .14f);
            if (flash > 0) art.Glow(origin, .48f, glow, 1.6f * flash);
            if (impact < 0)
            {
                float length = Min((p - origin).magnitude, .86f);
                art.Glow(p, .47f, glow, 1.3f);
                if (ice)
                {
                    art.Crystal(p - dir * .25f, dir * .4f, .086f, tint, time * 12);
                    art.Plume(p, -dir * length, .14f, Density.Cold, time, 1);
                }
                else
                {
                    art.Plume(p + dir * .08f, -dir * (length + .1f), .27f,
                        fire ? Density.Flame : Density.Aether, time * 1.6f, 1.35f);
                }
                for (int i = 0; i < (art.Distant ? 3 : 9); i++)
                {
                    float t = Repeat(i * .618f + time * 2.7f, 1);
                    float a = i * 2.4f + time * (fire ? 2 : 13);
                    Vector3 radial = (side * Cos(a) + up * Sin(a)) * (.04f + t * .10f);
                    var q = p - dir * (t * length) + radial;
                    tint.a = 1 - t;
                    if (ice) art.Fragment(q, dir * .07f, .026f * (1 - t), tint);
                    else art.Fleck(q, -dir * (fire ? .046f : .12f), .026f * (1 - t), tint);
                }
            }
            else
            {
                float t = Clamp01(impact / .32f), power = 1 - t, size = (1 - power * power) * .56f;
                art.Glow(p, .55f + size, glow, 2 * power * power);
                if (fire) art.Plume(p - up * .16f, up * (.44f + size), .37f, Density.Blast, impact, power * power);
                for (int i = 0; i < (art.Distant ? 6 : 17); i++)
                {
                    float a = i * 2.39996f;
                    var radial = (side * Cos(a) + up * Sin(a) - dir * (.15f + .64f * Sin(i * 4.7f))).normalized;
                    Vector3 q = p + radial * (size * (.85f + .33f * Cos(8 * i))) - Vector3.up * (t * t * (fire ? -.15f : .25f));
                    tint.a = power;
                    if (ice) art.Crystal(q, radial * (.14f * power), .036f * power, tint, a + time * 8);
                    else art.Fleck(q, -radial * (fire ? .06f : .18f) * power, .042f * power, tint);
                }
            }
            art.Finish();
        }
    }
}
