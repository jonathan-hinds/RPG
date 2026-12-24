using System.Collections.Generic;
using RPGClone.Abilities;
using RPGClone.Combat;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    // A presentation-only alternative at the existing prefab spawn points.
    // Never calls combat methods or supplies a gameplay impact callback.
    public sealed partial class MageSpellVfx : MonoBehaviour, IMMOAbilityVfxInstance,
        IMMOAbilityVfxReleaseHandler, IMMOGroundTargetingVfx
    {

        // Frostbolt has no legacy variant. Its three prefabs carry the renderer
        // directly.
        enum Phase { None, Gather, Bolt, Impact, Blast, Channel, Ward, Wave, Invocation, Inferno, Aim,
            Condense = 20, IceLance = 21, Splinter = 22 }
        static Phase Resolve(MMOAbilityDefinition ability, GameObject prefab)
        {
            var d = ability.VisualEffects;
            return ability.AbilityId switch
            {
                "mage_fireball" or "mage_fireball_rank2" => prefab == d.CastingPrefab ? Phase.Gather : prefab == d.CastPrefab ? Phase.Bolt : Phase.Impact,
                "mage_fire_blast" => Phase.Blast,
                "mage_arcane_missile" => Phase.Channel,
                "mage_mage_armor" => Phase.Ward,
                "mage_frost_wave" => Phase.Wave,
                "mage_flamestrike" => prefab == d.TargetingPrefab ? Phase.Aim : prefab == d.CastingPrefab ? Phase.Invocation : Phase.Inferno,
                _ => Phase.None
            };
        }

        public static GameObject Spawn(MMOAbilityDefinition ability, GameObject prefab, Vector3 position, Quaternion rotation, Transform parent)
        {
            Phase phase = Resolve(ability, prefab);
            if (phase == Phase.None || !Supported())
                return MMOAbilityVfxPool.Spawn(prefab, position, rotation, parent);

            GameObject obj = new("Mage • " + phase);
            if (phase == Phase.Gather || phase == Phase.Ward || phase == Phase.Channel || phase == Phase.Invocation)
                obj.transform.SetParent(parent, false);
            obj.transform.SetPositionAndRotation(position, rotation);
            var fx = obj.AddComponent<MageSpellVfx>();
            fx.phase = phase;
            fx.start = Time.time;
            if (phase == Phase.Bolt)
            {
                var existing = prefab.GetComponent<MMOAbilityVfxProjectile>();
                var driver = obj.AddComponent<MMOAbilityVfxProjectile>();
                if (existing) driver.Configure(existing.Speed, 0, existing.MaximumLifetime, true);
            }
            return obj;
        }

        [SerializeField] Phase phase;
        MMOAbilityVfxContext ctx;
        MMOCombatant victim;
        MMOAbilityVfxAnchors targetAnchors, hands;
        MageSpellRenderer draw;
        float start, duration, interval, radius, stop = float.PositiveInfinity;
        float pulseAt = -10, arcHit = -10;
        int confirmed;
        bool valid, interrupted, released;
        Vector3 center;
        struct Contact
        {
            public Transform target;
            public float time;
        }
        readonly List<Contact> contacts = new();
        const float WaveTime = .38f;
        float Age => Time.time - start;

        public void Initialize(MMOAbilityVfxContext context)
        {
            ctx = context;
            start = Time.time;
            center = transform.position;
            if (phase is Phase.Condense or Phase.IceLance or Phase.Splinter)
            {
                if (phase != Phase.Condense) transform.SetParent(null, true);
                if (phase == Phase.Splinter && ctx.Target)
                {
                    center = ctx.Ability.Projectile.Target(ctx.Target);
                    transform.position = center;
                    ShamanSpellVfx.ShowFrostSlow(ctx);
                }
                if (!Supported() && !SupportsFacets())
                {
                    // The separate projectile driver must still deliver its hit.
                    if (phase == Phase.IceLance) enabled = false;
                    else Destroy(gameObject);
                    return;
                }
            }
            if (ctx.Target) targetAnchors = ctx.Target.GetComponent<MMOAbilityVfxAnchors>();
            if (ctx.Source) hands = ctx.Source.GetComponent<MMOAbilityVfxAnchors>();
            duration = ctx.SourceSystem && ctx.SourceSystem.CurrentCastDuration > 0
                ? ctx.SourceSystem.CurrentCastDuration : ctx.Ability.CastTimeSeconds;
            interval = 1;
            radius = ctx.Ability.AreaRadius;
            if (phase == Phase.Wave || phase == Phase.Inferno || phase == Phase.Channel)
            {
                foreach (var effect in ctx.Ability.Effects)
                {
                    if (effect == null) continue;
                    if (effect.EffectType == MMOAbilityEffectType.PeriodicDamage)
                    {
                        interval = effect.TickSeconds;
                        if (phase == Phase.Channel && ctx.Ability.CastTimeSeconds > 0f)
                            interval *= duration / ctx.Ability.CastTimeSeconds;
                        if (phase == Phase.Inferno) duration = effect.DurationSeconds;
                    }
                    if (phase == Phase.Wave && effect.PreventsMovement) duration = effect.DurationSeconds;
                }
                if (phase == Phase.Channel)
                {
                    victim = ctx.Target ? ctx.Target.GetComponent<MMOCombatant>() : null;
                    if (victim) victim.Damaged += OnMissileHit;
                }
                else
                {
                    if (phase == Phase.Wave && ctx.Source) center = ctx.Source.position;
                    MMOCombatEventStream.CombatEventResolved += OnAreaHit;
                }
            }

            stop = phase switch
            {
                Phase.Blast => 1.05f,
                Phase.Impact => 1.38f,
                Phase.Ward => 1.58f,
                Phase.Wave => duration + WaveTime + .4f,
                Phase.Inferno => duration + .7f,
                Phase.Splinter => .94f,
                Phase.Bolt or Phase.IceLance => float.PositiveInfinity, // released by MMOAbilityVfxProjectile
                _ => duration + 1
            };
        }

        public void UpdatePreview(Vector3 position, Vector3 normal, float size, bool isValid)
        {
            center = position;
            radius = size;
            valid = isValid;
        }

        bool Matches(MMOCombatant source) => source && ctx.Source &&
            (source.transform == ctx.Source || source.transform.IsChildOf(ctx.Source) || ctx.Source.IsChildOf(source.transform));

        void OnMissileHit(MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability, int damage)
        {
            if (interrupted || ability != ctx.Ability || target != victim || (source && !Matches(source))) return;
            arcHit = Age;
            confirmed = Max(confirmed + 1, RoundToInt(arcHit / interval));
        }

        void OnAreaHit(CombatEventRecord record, MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability)
        {
            if (record == null || record.eventType != CombatEventType.DamageResolved || !target || !Matches(source) ||
                (ability ? ability.AbilityId : record.abilityId) != ctx.Ability.AbilityId) return;
            float range = Distance(center, target.transform.position);
            if (range > radius + 1.2f) return;
            float age = Age;
            if (phase == Phase.Inferno && age - pulseAt > .18f) pulseAt = age;
            for (int i=contacts.Count-1;i>=0;i--)
            {
                if (!contacts[i].target || phase == Phase.Inferno && age-contacts[i].time > .48f) contacts.RemoveAt(i);
                else if (contacts[i].target == target.transform) return;
            }
            if (contacts.Count < 24)
                contacts.Add(new Contact { target = target.transform, time = phase == Phase.Wave ?
                    Max(age,WaveTime*Clamp01(range/radius)) : age });
        }

        public void Release(bool immediate)
        {
            released = true;
            interrupted = immediate;
            stop = Age + (immediate ? .13f : phase == Phase.Channel ? .42f : .22f);
        }

        void OnDisable()
        {
            if (victim) victim.Damaged -= OnMissileHit;
            if (phase == Phase.Wave || phase == Phase.Inferno)
                MMOCombatEventStream.CombatEventResolved -= OnAreaHit;
            if (draw) draw.Recycle();
            draw = null;
        }

        Vector3 Target => targetAnchors ? targetAnchors.ResolveHitPosition(ctx.Definition) :
            ctx.Target ? ctx.Target.TransformPoint(ctx.Definition.HitLocalOffset) : ctx.TargetPosition;

        void LateUpdate()
        {
            // Snapshots can start midway through a cast. Use the progress already
            // resolved by the session, including pushback, until release.
            if (!released && (phase is Phase.Channel or Phase.Gather or Phase.Invocation or Phase.Condense)
                && ctx.SourceSystem && ctx.SourceSystem.CurrentCastAbility == ctx.Ability)
            {
                duration = Max(.01f, ctx.SourceSystem.CurrentCastDuration);
                float progress = ctx.SourceSystem.CurrentCastNormalized * duration;
                start = Time.time - progress;
                stop = duration + 1;
            }
            float t = Age;
            if (t >= stop) { Destroy(gameObject); return; }
            Vector3 p = transform.position;
            var camera = Camera.main;
            Vector3 focus = phase == Phase.Aim || phase == Phase.Wave ? center : p;
            float range = camera ? Distance(focus, camera.transform.position) : 0;
            if (camera && (phase == Phase.Channel || phase == Phase.Blast || phase == Phase.Invocation))
                range = Min(range,Distance(ctx.TargetPosition,camera.transform.position));
            if ((range > 65 + radius && phase != Phase.Aim) ||
                (phase == Phase.Wave && t > 1.4f && contacts.Count == 0))
            {
                if (draw) draw.Recycle();
                draw = null;
                return;
            }
            if (!draw) draw = Acquire();
            draw.Begin(range > 22);
            float fade = SmoothStep(0,1,(stop-t)/(interrupted ? .13f : .22f));
            switch (phase)
            {
                case Phase.Aim: draw.Project(center,radius,Surface.Aim,t,1,valid:valid); break;
                case Phase.Gather: Kindle(p,t,fade); break;
                case Phase.Bolt: Comet(p,transform.forward,t); break;
                case Phase.Impact: Detonate(center,t,1,false); break;
                case Phase.Blast: Flash(t); break;
                case Phase.Invocation: InvokeFire(t,fade); break;
                case Phase.Inferno: Erupt(t); break;
                case Phase.Channel: Barrage(t,fade); break;
                case Phase.Ward: Ward(t); break;
                case Phase.Wave: Freeze(t); break;
                case Phase.Condense: Condense(p,t,fade); break;
                case Phase.IceLance: IceLance(p,transform.forward,t); break;
                case Phase.Splinter: Splinter(center,t); break;
            }
            draw.Finish();
        }

        static float Hash(int i) => Repeat(Sin(i*127.1f+17.7f)*43758.54f,1);
        static Vector3 Radial(float a) => new(Cos(a),0,Sin(a));
        static Color Amber(float a) => new(2.65f,.56f,.028f,a);
        static Color Ice(float a) => new(.034f,.51f,1.54f,a);
        static Color Violet(float a) => new(.41f,.061f,1.77f,a);

        void Sparks(Vector3 origin, float time, int count, float scale, Color tint, float lift = .5f)
        {
            if (time < 0 || time > .9f) return;
            if (draw.Distant) count /= 3;
            for (int i=0;i<count;i++)
            {
                float u = time/(.28f+.62f*Hash(i));
                if (u>=1) continue;
                Vector3 v = Radial(i*2.4f)*(1+Hash(i+20)*3.6f)+up*(lift+Hash(i+70)*4);
                Vector3 p = origin+scale*(v*(time-.46f*time*time)-up*(3.2f*time*time));
                Vector3 tail = scale*(-v*(1-time)+up*(6.4f*time))*(.015f+.067f*Hash(i+8));
                Color c=tint;
                c.a*=1-u;
                draw.Fleck(p,tail,scale*(.009f+.024f*Hash(i+13)),c);
            }
        }
    }
}
