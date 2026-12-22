using System.Collections.Generic;
using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Player;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    public sealed partial class ShamanSpellVfx
    {
        bool absorbed;
        Vector3 incoming;
        void OnAbsorb(MMOCharacterBuffController source,int amount)
        {
            if(source==buffs && amount>0) absorbed=true;
        }

        void OnDamaged(MMOCombatant source,MMOCombatant target,MMOAbilityDefinition ability,int amount)
        {
            if(!absorbed || target!=actor) return;
            absorbed=false;
            pulse=Age;
            incoming=source ? (source.transform.position-owner.position).normalized : owner.forward;
        }

        void Tide(float t,float fade)
        {
            Vector3 p=owner.position;
            float raise=SmoothStep(0,1,t/.49f);
            float swell=Fall(t-.26f,.85f);
            float absorb=Fall(t-pulse,.66f);
            float wave=Max(swell,absorb);
            float h=.48f+.66f*raise+.21f*wave;
            float w=1.04f+.22f*wave+.043f*Sin(3.6f*t);
            // A surge closes the gaps on impact. Once it drains, only
            // the three moving breakers and their beads of water remain.
            if(wave>.01f)
                draw.Field(p+up*(.93f*raise-h+.08f),up*h*2,w,Element.Tide,t,fade*wave*.53f,wave);
            if(absorb>0)
            {
                Vector3 point=p+up*1.07f+incoming*.78f;
                draw.Glow(point,1.12f,Density.Cold,absorb*1.62f);
                Burst(point,t-pulse,49,.79f,Dew(fade),incoming*1.64f);
            }
            Vector3 level = p + up*(.39f+.59f*raise);
            for(int i=0;i<3;i++)
            {
                float a=i*2.094395f+1.94f*t;
                draw.Breaker(level,a,t,wave,fade);
                Vector3 orb=level+Disc(a)*(.93f+.13f*wave)+up*(.31f*Sin(2*a+t));
                float r=.136f+.027f*Cos(a*3)+wave*.045f;
                draw.Field(orb-up*r,up*2*r,r,Element.Drop,t,fade,.73f,.31f*i);
                if(draw.Distant) continue;
                for(int j=0;j<18;j++)
                {
                    float u=Repeat(t*1.53f+Hash(j),1);
                    float b=a-(.16f+.52f*Hash(j+16))*(1.42f+.59f*wave)-.57f*u;
                    float lift=(.28f+.76f*wave)*(.46f+1.53f*u-2.31f*u*u);
                    Vector3 at=level+Disc(b)*(.93f+.13f*wave+.21f*u)+up*(.31f*Sin(2*b+t)+lift);
                    draw.Fragment(at,up*(.024f-.084f*u)+Disc(b+1.57f)*.021f,.014f+.012f*Hash(j),Dew(fade*(1-u)));
                }
            }
        }

        MMOPlayerEquipmentVisuals equipment;
        MMOEquipmentVisualInstanceMarker weapon;
        List<MeshFilter> parts;
        MaterialPropertyBlock coating;
        float findAt, attack=-10;
        static readonly int Grip=Shader.PropertyToID("_Grip"), Pulse=Shader.PropertyToID("_Pulse");

        void BindWeapon()
        {
            parts=new();
            coating=new MaterialPropertyBlock();
            if(ctx.SourceSystem) ctx.SourceSystem.AbilityReleased+=OnSwing;
            if(actor) actor.DamageDealt+=OnMelee;
            RefreshWeapon(null);
        }

        void UnbindWeapon()
        {
            if(equipment) equipment.VisualsRebuilt-=RefreshWeapon;
            if(ctx.SourceSystem) ctx.SourceSystem.AbilityReleased-=OnSwing;
            if(actor) actor.DamageDealt-=OnMelee;
        }

        void RefreshWeapon(MMOPlayerEquipmentVisuals _)
        {
            if(!owner) return;
            if(!equipment)
            {
                equipment=owner.GetComponent<MMOPlayerEquipmentVisuals>();
                if(equipment) equipment.VisualsRebuilt+=RefreshWeapon;
            }
            weapon=equipment ? equipment.FindActiveEquipmentVisual(MMOEquipmentSlotType.MainHand) : null;
            if(!weapon && !equipment)
                foreach(var marker in owner.GetComponentsInChildren<MMOEquipmentVisualInstanceMarker>())
                    if(marker.EquipmentSlot==MMOEquipmentSlotType.MainHand) { weapon=marker; break; }
            parts.Clear();
            if(weapon) weapon.GetComponentsInChildren(false,parts);
            findAt=Age+1;
        }

        static bool Melee(MMOAbilityDefinition ability)
        {
            if(!ability) return false;
            if(ability.IsAutoAttack) return true;
            foreach(var effect in ability.Effects)
                if(effect!=null && effect.EffectType==MMOAbilityEffectType.Damage &&
                    effect.DamageSchool==MMODamageSchool.Physical &&
                    effect.AmountSource==MMOAbilityAmountSource.WeaponDamage) return true;
            return false;
        }

        void OnSwing(MMOAbilitySystem system,MMOAbilityDefinition ability,MMOCharacterIdentity target,Vector3 p,bool ground)
        {
            if(Melee(ability)) attack=Age;
        }

        void OnMelee(MMOCombatant source,MMOCombatant target,MMOAbilityDefinition ability,int amount)
        {
            if(source!=actor || !target || amount<=0 || !Melee(ability) || !buffs ||
                buffs.FindBuff(ctx.Ability.AbilityId)==null) return;
            pulse=Age;
            contact=target.transform.position+up*1.04f;
        }

        void Imbue(float t,float fade)
        {
            if((!weapon || !weapon.gameObject.activeInHierarchy) && t>=findAt) RefreshWeapon(equipment);
            Vector3 grip=weapon ? weapon.transform.position :
                hands && hands.RightHandAnchor ? hands.RightHandAnchor.position : Palm;
            float strike=Fall(t-attack,.36f);
            float flare=Fall(t-.27f,.72f);
            float active=Max(flare,strike);
            float heat=fade*SmoothStep(0,1,t/.22f);
            Vector3 head=grip;
            float reach=0;
            coating.SetVector(Grip,grip);
            coating.SetVector(Pulse,new Vector4(t,active*.45f,heat,0));
            // Use the exact mesh and transform of every visible weapon part.
            // No extra equipment objects or material changes on the player.
            foreach(var part in parts)
            {
                if(!part || !part.gameObject.activeInHierarchy || !part.sharedMesh ||
                    !part.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled || renderer.forceRenderingOff ||
                    !renderer.sharedMaterial || renderer.sharedMaterial.renderQueue>2500) continue;
                Mesh mesh=part.sharedMesh;
                var matrix=part.transform.localToWorldMatrix;
                Bounds bounds=mesh.bounds;
                for(int j=0;j<6;j++)
                {
                    Vector3 extent=zero;
                    extent[j/2]=bounds.extents[j/2]*(j%2==0 ? 1 : -1);
                    Vector3 tip=matrix.MultiplyPoint3x4(bounds.center+extent*.83f);
                    float distance=(tip-grip).sqrMagnitude;
                    if(distance>reach) { reach=distance; head=tip; }
                }
                var spec=new RenderParams(Forge)
                {
                    layer=part.gameObject.layer, matProps=coating,
                    shadowCastingMode=ShadowCastingMode.Off, receiveShadows=false,
                    lightProbeUsage=LightProbeUsage.Off
                };
                for(int j=0;j<mesh.subMeshCount;j++) Graphics.RenderMesh(spec,mesh,j,matrix);
            }
            if(reach<.001f) head=grip+up*.07f;
            if(t<1.11f)
            {
                draw.Project(center,1.48f,Surface.Scuff,t,flare,Clamp01(t*2),flare);
                Burst(grip,t,36,.62f,new Color(2.42f,.66f,.066f,fade),up);
            }
            if(reach>.001f || active>.02f)
            {
                draw.Glow(head,.45f+active*.58f,Density.Heat,heat*(.39f+active*.86f));
                if(active>.02f)
                    draw.Plume(head-up*.26f,up*(.59f+.38f*active),.38f,Density.Flame,t,active*.9f*heat);
                if(!draw.Distant)
                    for(int i=0;i<19;i++)
                    {
                        float u=Repeat(t*(1.26f+Hash(i+15))+Hash(i),1);
                        Vector3 q=Lerp(head,grip,Hash(i+3)*.58f)+Disc(i*2.4f)*u*.23f+up*u*u*.43f;
                        draw.Fleck(q,-up*.053f,.012f,new Color(2.63f,.49f,.024f,heat*(1-u)));
                    }
            }
            if(t-pulse<.6f)
            {
                draw.Plume(contact-up*.51f,up*1.06f,.63f,Density.Blast,t-pulse,Fall(t-pulse,.38f));
                Burst(contact,t-pulse,26,.75f,new Color(2.65f,.47f,.047f,1),up);
            }
        }
    }
}
