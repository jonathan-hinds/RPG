using System.Collections.Generic;
using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.Combat;
using RPGClone.Player;
using RPGClone.Vfx.Shaman;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    // The controller's hit callback only spawns the visual hit prefab.
    // Resolution, buffs and damage stay under session authority.
    public sealed partial class ShamanSpellVfx : MonoBehaviour, IMMOAbilityVfxInstance, IMMOAbilityVfxReleaseHandler
    {
        public static bool Supported() => SupportsShaman();

        enum Phase { None, Gather, Bolt, Strike, Mend, Beam, Flight, Freeze, Quake, Shield, Weapon }
        internal static bool TrySpawn(MMOAbilityDefinition ability,GameObject prefab,Vector3 position,
            Quaternion rotation,out GameObject instance)
        {
            instance=null;
            var d=ability.VisualEffects;
            Phase phase=ability.AbilityId switch
            {
                "shaman_lightning_bolt" or "trog_lightning_bolt" => prefab==d.CastingPrefab ? Phase.Gather : prefab==d.CastPrefab ? Phase.Bolt : Phase.Strike,
                "shaman_healing_beam" or MMOAbilityDefinition.HealingBeamRank2Id => prefab==d.CastingPrefab ? Phase.Mend : Phase.Beam,
                "shaman_frost_shock" => prefab==d.CastPrefab ? Phase.Flight : Phase.Freeze,
                "shaman_earthquake" => Phase.Quake,
                "shaman_water_shield" => Phase.Shield,
                "shaman_empower_weapon" => Phase.Weapon,
                _ => Phase.None
            };
            if (phase==Phase.None || !Supported()) return false;
            instance=new GameObject("Shaman • "+phase);
            instance.transform.SetPositionAndRotation(position,rotation);
            instance.AddComponent<ShamanSpellVfx>().phase=phase;
            return true;
        }

        // Share the confirmed ankle frost without replaying Frost Shock's impact.
        internal static void ShowFrostSlow(MMOAbilityVfxContext context)
        {
            if (!context.Target || !Supported()) return;
            foreach (var fx in context.Target.GetComponentsInChildren<ShamanSpellVfx>())
                if (fx.phase == Phase.Freeze && fx.owner == context.Target && fx.ctx.Ability == context.Ability
                    && float.IsPositiveInfinity(fx.stop) && fx.observed) return;
            var slow = new GameObject("Frost slow").AddComponent<ShamanSpellVfx>();
            slow.phase = Phase.Freeze;
            slow.slowOnly = true;
            slow.Initialize(context);
        }

        bool slowOnly;
        Phase phase;
        MMOAbilityVfxContext ctx;
        MageSpellRenderer draw;
        MMOAbilityVfxAnchors hands, targetAnchors;
        MMOCharacterBuffController buffs;
        MMOCombatant actor;
        Transform owner;
        Vector3 center, contact, origin;
        float start, stop, duration, travel, pulse=-10, releasedAt=float.PositiveInfinity;
        bool observed, released, delivered;
        float Age => Time.time-start;
        bool Charging => phase==Phase.Gather || phase==Phase.Mend;
        bool Persistent => phase==Phase.Freeze || phase==Phase.Shield || phase==Phase.Weapon;
        Vector3 Target => !ctx.Target ? contact : ctx.Ability.Projectile.Enabled ?
            ctx.Ability.Projectile.Target(ctx.Target) : targetAnchors ? targetAnchors.ResolveHitPosition(ctx.Definition) :
            ctx.Target.TransformPoint(ctx.Definition.HitLocalOffset);
        Vector3 Palm => hands ? hands.ResolveCastOriginPosition(ctx.Definition) : ctx.Source ?
            ctx.Source.TransformPoint(ctx.Definition.CastOriginLocalOffset) : origin;

        public void Initialize(MMOAbilityVfxContext context)
        {
            ctx=context;
            start=Time.time;
            center=ctx.Source ? ctx.Source.position : ctx.SourcePosition;
            origin=ctx.SourcePosition;
            contact=ctx.TargetPosition;
            if(ctx.Source) hands=ctx.Source.GetComponent<MMOAbilityVfxAnchors>();
            if(ctx.Target) targetAnchors=ctx.Target.GetComponent<MMOAbilityVfxAnchors>();
            switch(phase)
            {
                case Phase.Gather:
                case Phase.Mend:
                    duration=Max(.01f,ctx.Ability.CastTimeSeconds);
                    stop=duration+1;
                    break;
                case Phase.Bolt:
                    stop=.37f;
                    ctx.RequestHit?.Invoke();
                    break;
                case Phase.Strike:
                    center=ctx.Target ? ctx.Target.position : contact-up;
                    stop=1.04f;
                    break;
                case Phase.Beam:
                    stop=1.13f;
                    if(ctx.Target) actor=ctx.Target.GetComponent<MMOCombatant>();
                    if(actor) actor.Healed+=OnHeal;
                    break;
                case Phase.Flight:
                    float distance=Distance(origin,Target);
                    travel=Max(.001f,ctx.Ability.Projectile.Enabled ? ctx.Ability.Projectile.TravelSeconds(distance)
                        : Clamp(distance/72f,.05f,.2f));
                    stop=travel+.55f;
                    break;
                case Phase.Quake:
                    radius=Max(.1f,ctx.Ability.AreaRadius);
                    stop=.14f+radius/11.5f+2.27f;
                    contacts=new();
                    MMOCombatEventStream.CombatEventResolved+=OnQuakeHit;
                    break;
                default:
                    owner=phase==Phase.Weapon ? ctx.Source : ctx.Target ? ctx.Target : ctx.Source;
                    if (!owner) { Destroy(gameObject); return; }
                    center=owner.position;
                    transform.SetParent(owner,true);
                    foreach(var old in owner.GetComponentsInChildren<ShamanSpellVfx>())
                    {
                        if(old==this || old.owner!=owner || old.phase!=phase || old.ctx.Ability!=ctx.Ability) continue;
                        old.enabled=false;
                        Destroy(old.gameObject);
                    }
                    foreach(var effect in ctx.Ability.Effects)
                        if(effect!=null) duration=Max(duration,effect.DurationSeconds);
                    actor=owner.GetComponent<MMOCombatant>();
                    stop=float.PositiveInfinity;
                    BindBuffs();
                    if (phase==Phase.Freeze) FindFeet();
                    if (phase==Phase.Shield && actor) actor.Damaged+=OnDamaged;
                    if (phase==Phase.Weapon) BindWeapon();
                    break;
            }
        }

        void BindBuffs()
        {
            buffs=owner.GetComponent<MMOCharacterBuffController>();
            if (buffs && phase==Phase.Shield) buffs.DamageAbsorbedAsMana+=OnAbsorb;
        }

        void OnHeal(MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability,int amount)
        {
            if(amount<=0 || pulse>=0 || ability!=ctx.Ability || target!=actor ||
                (ctx.SourceSystem && ctx.SourceSystem.Combatant && source!=ctx.SourceSystem.Combatant)) return;
            pulse=Age;
            stop=pulse+1.06f;
        }

        public void Release(bool immediate)
        {
            if (released || !Charging) return;
            released=true;
            releasedAt=Age;
            stop=releasedAt+(immediate ? .09f : .17f);
        }

        void OnDisable()
        {
            if(phase==Phase.Beam && actor) actor.Healed-=OnHeal;
            if(phase==Phase.Shield)
            {
                if(actor) actor.Damaged-=OnDamaged;
                if(buffs) buffs.DamageAbsorbedAsMana-=OnAbsorb;
            }
            if(phase==Phase.Weapon) UnbindWeapon();
            if(phase==Phase.Quake) MMOCombatEventStream.CombatEventResolved-=OnQuakeHit;
            RecycleDraw();
        }

        void OnEnable()
        {
            if (ctx.Ability && Persistent) Destroy(gameObject);
        }

        void RecycleDraw()
        {
            if(draw) draw.Recycle();
            draw=null;
        }

        void LateUpdate()
        {
            if (Charging && !released && ctx.SourceSystem && ctx.SourceSystem.CurrentCastAbility==ctx.Ability)
            {
                duration=Max(.01f,ctx.SourceSystem.CurrentCastDuration);
                start=Time.time-duration*ctx.SourceSystem.CurrentCastNormalized;
                stop=duration+1;
            }
            float t=Age;
            if(Persistent && owner && float.IsPositiveInfinity(stop))
            {
                if(!buffs) BindBuffs();
                var buff=buffs ? buffs.FindBuff(ctx.Ability.AbilityId) : null;
                if(buff!=null && !buff.IsExpired)
                {
                    observed=true;
                    remaining=buff.RemainingSeconds;
                }
                else if(observed || t>=(phase==Phase.Shield ? duration : 1.5f))
                {
                    releasedAt=t;
                    stop=t+(phase==Phase.Freeze ? .55f : .38f);
                }
                if(actor && !actor.IsAlive) stop=Min(stop,t+.2f);
            }
            // Even an off-screen projectile must release its presentation hit.
            if(phase==Phase.Flight && !delivered && t>=travel)
            {
                delivered=true;
                contact=Target;
                ctx.RequestHit?.Invoke();
            }
            if(t>=stop || (Persistent && !owner) || (Charging && !ctx.Source))
            {
                Destroy(gameObject);
                return;
            }
            var camera=Camera.main;
            Vector3 focus=Persistent ? owner.position : Charging ? Palm : center;
            float dist=camera ? Distance(focus,camera.transform.position) : 0;
            if(camera && (phase==Phase.Beam || phase==Phase.Bolt || phase==Phase.Flight))
                dist=Min(dist,Distance(Target,camera.transform.position));
            if(dist>65+radius || (phase==Phase.Freeze && !observed && t>1.33f))
            {
                RecycleDraw();
                return;
            }
            if(!draw) draw=Acquire();
            draw.Begin(dist>22);
            float fade=SmoothStep(0,1,(stop-t)/(Charging ? .15f : .28f));
            switch(phase)
            {
                case Phase.Gather: Gather(t,Clamp01(t/duration),fade); break;
                case Phase.Bolt: Discharge(t); break;
                case Phase.Strike: Strike(t); break;
                case Phase.Mend: Mend(t,Clamp01(t/duration),fade); break;
                case Phase.Beam: Heal(t,fade); break;
                case Phase.Flight: Launch(t); break;
                case Phase.Freeze:
                    if(!slowOnly) Shatter(t);
                    if(observed) Slow(t,remaining,t-releasedAt);
                    break;
                case Phase.Quake: Quake(t-.14f); break;
                case Phase.Shield: Tide(t,fade); break;
                case Phase.Weapon: Imbue(t,fade); break;
            }
            draw.Finish();
        }

        static float Hash(int i) => Repeat(Sin(i*113.17f+15.7f)*43758.54f,1);
        static float Fall(float t,float length) => 1-SmoothStep(0,1,t/length);
        static Vector3 Disc(float a) => new(Cos(a),0,Sin(a));
        static Color Spark(float a) => new(1.33f,2.62f,4.26f,a);
        static Color Dew(float a) => new(.34f,1.39f,1.96f,a);

        void Burst(Vector3 p,float t,int count,float strength,Color color,Vector3 velocity)
        {
            if(t<0 || t>.88f || color.a<=.002f) return;
            if(draw.Distant) count/=3;
            for(int i=0;i<count;i++)
            {
                float k=Hash(i+46);
                float age=t-k*.06f;
                if(age<0 || age>k*.43f+.39f) continue;
                Vector3 v=velocity+strength*(Disc(i*2.4f)*(.63f+3.53f*k)+up*(5*Hash(i+5)-.74f));
                Vector3 at=p+age*(v-up*7*age);
                if(at.y<p.y-.54f) continue;
                Color c=color;
                c.a*=Fall(age,.36f+k*.51f);
                draw.Fleck(at,(up*(14*age)-v)*.035f,(.006f+.017f*k)*strength,c);
            }
        }
    }
}
