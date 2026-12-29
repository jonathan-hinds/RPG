using System.Collections.Generic;
using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Vfx.Physical;
using RPGClone.Vfx.Warrior;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    // Cosmetic consumer of the same releases, confirmations and buffs as the
    // original prefabs. No hit requests, movement, random state or RPCs.
    public sealed partial class WarriorSpellVfx : MonoBehaviour, IMMOAbilityVfxInstance
    {

        enum Phase { None, Bash, Swing, Wound, Rush, Quake, Rage, Press }
        public static GameObject Spawn(MMOAbilityDefinition ability, GameObject prefab, Vector3 position,
            Quaternion rotation, Transform parent)
        {
            var d = ability.VisualEffects;
            Phase phase = ability.AbilityId switch
            {
                "warrior_bash" or "warrior_bash_rank2" when prefab == d.HitPrefab => Phase.Bash,
                "warrior_gouge" when prefab == d.CastPrefab => Phase.Swing,
                "warrior_gouge" when prefab == d.HitPrefab => Phase.Wound,
                "warrior_charge" when prefab == d.CastPrefab => Phase.Rush,
                "warrior_thunderclap" or "bristleback_invader_thunderclap" when prefab == d.CastPrefab => Phase.Quake,
                "warrior_berzerkitis" when prefab == d.HitPrefab => Phase.Rage,
                "warrior_press_the_attack" when prefab == d.CastPrefab => Phase.Press,
                _ => Phase.None
            };
            if (phase == Phase.None) return MageSpellVfx.Spawn(ability,prefab,position,rotation,parent);
            if (!Supported()) return MMOAbilityVfxPool.Spawn(prefab,position,rotation,parent);

            var obj = new GameObject("Warrior • " + phase);
            obj.transform.SetPositionAndRotation(position, rotation);
            var fx = obj.AddComponent<WarriorSpellVfx>();
            fx.phase = phase;
            if (phase == Phase.Quake && prefab.TryGetComponent(out ThunderClapVFX clap) && clap.Profile)
            {
                fx.windup = clap.Profile.AnticipationDuration;
                fx.travel = Max(.01f,clap.Profile.ExpansionDuration);
            }
            if (phase == Phase.Rush && prefab.TryGetComponent(out ChargeVFX charge) && charge.Profile)
                fx.rushLimit = charge.Profile.MaximumTravelDuration;
            return obj;
        }

        Phase phase;
        MMOAbilityVfxContext ctx;
        MageSpellRenderer draw;
        Transform owner;
        MMOAbilityVfxAnchors anchors;
        MMOCombatant actor;
        MMOCharacterBuffController buffs;
        Vector3 center, contact, direction, localHit, confirmedAt;
        float confirmed = -10;
        float start, stop, radius, windup=.14f, travel=.42f, rushLimit=6;
        float impact=float.PositiveInfinity, pulse=-10, timeout;
        bool observed, critical;
        int stacks=1;
        float Age => Time.time-start;
        bool Stance => phase == Phase.Rage || phase == Phase.Press;
        List<(Transform target,float due)> reactions;

        public void Initialize(MMOAbilityVfxContext context)
        {
            ctx = context;
            start = Time.time;
            center = ctx.Source ? ctx.Source.position : ctx.SourcePosition;
            contact = ctx.TargetPosition;
            owner = phase == Phase.Wound || (phase == Phase.Rage && ctx.Target) ? ctx.Target : ctx.Source;
            Aim(ctx.Target ? ctx.Target.position : contact);
            if (phase == Phase.Quake)
            {
                center = ctx.HasGroundTarget ? contact : ctx.Target ? ctx.Target.position : center;
                radius = Max(.1f,ctx.Ability.AreaRadius);
                stop = windup + travel + 1.65f;
                reactions = new();
                MMOCombatEventStream.CombatEventResolved += OnDamage;
                return;
            }
            if (phase == Phase.Bash || phase == Phase.Swing)
            {
                if (phase == Phase.Swing && ctx.Source) anchors = ctx.Source.GetComponent<MMOAbilityVfxAnchors>();
                stop = phase == Phase.Swing ? .21f : .9f;
                return;
            }
            if (!owner) { Destroy(gameObject); return; }
            if (phase == Phase.Rush)
            {
                stop = rushLimit + .85f;
                trail = new Footfall[13];
                if (ctx.SourceSystem)
                {
                    ctx.SourceSystem.ChargeImpactStarted += OnCollision;
                    ctx.SourceSystem.ChargeCompleted += OnArrival;
                    ctx.SourceSystem.ChargeCancelled += OnChargeCancelled;
                }
                return;
            }

            actor = owner.GetComponent<MMOCombatant>();
            transform.SetParent(owner,true);
            float duration = 0;
            int limit = 1;
            foreach (var effect in ctx.Ability.Effects)
            {
                if (effect == null) continue;
                duration = Max(duration,effect.DurationSeconds);
                limit = Max(limit,effect.StackLimit);
            }
            foreach (var old in owner.GetComponentsInChildren<WarriorSpellVfx>())
            {
                if (old == this || old.phase != phase || old.owner != owner) continue;
                if (phase == Phase.Wound) stacks = Min(limit,old.stacks+1);
                old.enabled = false;
                Destroy(old.gameObject);
            }
            if (phase == Phase.Wound)
            {
                stop = duration+.26f;
                localHit = owner.InverseTransformPoint(contact-direction*.22f);
                critical = GougeVFXEventRelay.TryGetRecent(actor,.45f,out var hit) && hit.Record.isCritical;
                GougeVFXEventRelay.DamageResolved += OnBleed;
                return;
            }
            center = owner.position;
            anchors = owner.GetComponent<MMOAbilityVfxAnchors>();
            buffs = owner.GetComponent<MMOCharacterBuffController>();
            timeout = phase == Phase.Press ? 2 : duration;
            stop = float.PositiveInfinity;
            MMOCombatEventStream.CombatEventResolved += OnDamage;
            if (phase == Phase.Press && ctx.SourceSystem) ctx.SourceSystem.AbilityReleased += OnAttack;
        }

        void Aim(Vector3 target)
        {
            direction = ProjectOnPlane(target-center,up).normalized;
            if (direction == zero) direction = ctx.Source ? ctx.Source.forward : forward;
        }

        void OnAttack(MMOAbilitySystem system, MMOAbilityDefinition ability, MMOCharacterIdentity target, Vector3 at, bool ground)
        {
            if (ability && ability != ctx.Ability) pulse = Age;
        }

        void OnDamage(CombatEventRecord record, MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability)
        {
            if (record == null || record.eventType != CombatEventType.DamageResolved || !source) return;
            if (Stance)
            {
                if (actor != source || (phase == Phase.Rage && record.damageAmount <= 0)) return;
                pulse = Age;
                if (phase == Phase.Press && target)
                {
                    confirmedAt = target.transform.position+up*1.05f;
                    confirmed = Age;
                }
                return;
            }
            if (!target || !ctx.Source || (ability ? ability.AbilityId : record.abilityId) != ctx.Ability.AbilityId ||
                !(source.transform == ctx.Source || source.transform.IsChildOf(ctx.Source) || ctx.Source.IsChildOf(source.transform))) return;
            foreach (var hit in reactions) if (hit.target == target.transform) return;
            float delay = travel * Clamp01(Distance(center,target.transform.position)/radius);
            reactions.Add((target.transform,Max(Age,windup+delay)));
        }

        void OnBleed(GougeVFXEventRelay.DamagePresentation damage)
        {
            if (!actor || damage.Target != actor) return;
            if (Age <= .8f) critical |= damage.Record.isCritical;
            else pulse = Age;
        }

        void OnChargeCancelled(MMOAbilitySystem source, MMOAbilityDefinition ability)
        {
            if (source == ctx.SourceSystem && ability == ctx.Ability) Destroy(gameObject);
        }

        void OnCollision(MMOAbilitySystem source, MMOAbilityDefinition ability, MMOCharacterIdentity target, float delay)
            => OnArrival(source,ability,target);

        void OnArrival(MMOAbilitySystem source, MMOAbilityDefinition ability, MMOCharacterIdentity target)
        {
            if (source != ctx.SourceSystem || ability != ctx.Ability || impact < float.PositiveInfinity) return;
            Transform victim = target ? target.transform : ctx.Target;
            contact = victim ? victim.position : owner ? owner.position+direction*.6f : ctx.TargetPosition;
            Aim(contact);
            impact = Age;
            stop = impact+1;
        }

        void OnDisable()
        {
            if (phase == Phase.Rush && ctx.SourceSystem)
            {
                ctx.SourceSystem.ChargeImpactStarted -= OnCollision;
                ctx.SourceSystem.ChargeCompleted -= OnArrival;
                ctx.SourceSystem.ChargeCancelled -= OnChargeCancelled;
            }
            if (phase == Phase.Press)
            {
                if (ctx.SourceSystem) ctx.SourceSystem.AbilityReleased -= OnAttack;
                ReleaseArmor();
            }
            if (phase == Phase.Quake || Stance) MMOCombatEventStream.CombatEventResolved -= OnDamage;
            if (phase == Phase.Wound) GougeVFXEventRelay.DamageResolved -= OnBleed;
            ReturnGeometry();
        }

        void OnEnable()
        {
            // Owners can be pooled. Never resume a detached listener on reuse.
            if (ctx.Ability && (Stance || phase == Phase.Wound)) Destroy(gameObject);
        }

        void ReturnGeometry()
        {
            if (draw) draw.Recycle();
            draw = null;
        }

        void LateUpdate()
        {
            float t = Age;
            if (Stance && owner && float.IsPositiveInfinity(stop))
            {
                if (!buffs) buffs = owner.GetComponent<MMOCharacterBuffController>();
                if (buffs && buffs.FindBuff(ctx.Ability.AbilityId) != null) observed = true;
                else if (observed || t >= timeout) stop = t+.29f;
            }
            if (actor && !actor.IsAlive) stop = Min(stop,t+.22f);
            if (t >= stop || ((Stance || phase == Phase.Wound || phase == Phase.Rush) && !owner))
            {
                Destroy(gameObject);
                return;
            }

            var camera = Camera.main;
            Vector3 focus = phase == Phase.Quake ? center : phase == Phase.Bash ? contact : owner ? owner.position : center;
            float range = camera ? Distance(focus,camera.transform.position) : 0;
            if (phase == Phase.Press) UpdateArmor(t,range);
            if (range > 65+radius) { ReturnGeometry(); return; }
            if (!draw) draw = Acquire();
            draw.Begin(range > 22);
            float fade = SmoothStep(0,1,(stop-t)/.26f);
            switch (phase)
            {
                case Phase.Bash: Bash(t); break;
                case Phase.Swing: Cut(t); break;
                case Phase.Wound: Bleed(t,fade); break;
                case Phase.Rush: Charge(t); break;
                case Phase.Quake: Thunder(t-windup); break;
                case Phase.Rage: Rage(t,fade); break;
                case Phase.Press: Momentum(t,fade); break;
            }
            draw.Finish();
        }
    }
}
