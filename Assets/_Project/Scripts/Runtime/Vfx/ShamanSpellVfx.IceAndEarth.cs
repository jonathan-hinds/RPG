using System.Collections.Generic;
using RPGClone.Abilities;
using RPGClone.Combat;
using RPGClone.Vfx.Shaman;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    public sealed partial class ShamanSpellVfx
    {
        float remaining,radius;
        Transform leftFoot,rightFoot;
        Vector3 lastFootprint;
        float footprintTime=-10;
        static Color Ice(float alpha) => new(.079f,.64f,1.28f,alpha);

        void FindFeet()
        {
            var animator=owner.GetComponentInChildren<Animator>();
            if(animator && animator.isHuman)
            {
                leftFoot=animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightFoot=animator.GetBoneTransform(HumanBodyBones.RightFoot);
            }
            // Generic characters in this project use foot.l / foot.r.
            if(!leftFoot || !rightFoot) FindGenericFeet(owner);
            lastFootprint=owner.position;
        }

        void FindGenericFeet(Transform node)
        {
            string name=node.name;
            if(!leftFoot && name is "foot.l" or "LeftFoot" or "mixamorig:LeftFoot" or "CC_Base_L_Foot")
                leftFoot=node;
            if(!rightFoot && name is "foot.r" or "RightFoot" or "mixamorig:RightFoot" or "CC_Base_R_Foot")
                rightFoot=node;
            for(int i=0;i<node.childCount && (!leftFoot || !rightFoot);i++)
                FindGenericFeet(node.GetChild(i));
        }

        void Launch(float t)
        {
            Vector3 end=delivered ? contact : Target;
            float k=SmoothStep(0,1,t/travel);
            float tail=Fall(t-travel,.34f);
            Vector3 p=Lerp(origin,end,k);
            Vector3 axis=(end-origin).normalized;
            Vector3 side=Cross(axis,up).normalized;
            if(!delivered)
            {
                for(int i=0;i<7;i++)
                {
                    Vector3 spread=side*Cos(i*2.4f)+up*Sin(i*2.4f);
                    Vector3 heel=p-axis*(.39f+.46f*Hash(i))+spread*(i==0 ? 0 : .17f);
                    draw.Fracture(heel,axis*(i==0 ? 1.26f : .71f)+spread*.08f,side,
                        i==0 ? .23f : .13f,i*1.47f,Ice(1),true);
                }
                draw.Glow(p,.94f,Density.Cold,1.77f);
            }
            Vector3 wake=Lerp(origin,p,Clamp01((t-travel)*3.8f));
            draw.Field(wake,p-wake,.45f,Element.Vapor,t,tail*.88f);
            draw.Field(origin-up*.4f,up*.8f,.38f,Element.Vapor,t,Fall(t,.34f));
            Burst(origin,t,17,.51f,Dew(1),axis*2);
            for(int j=0;j<(draw.Distant ? 10 : 38);j++)
            {
                float u=Hash(j);
                if(u>k) continue;
                float age=t-travel*u;
                Vector3 at=Lerp(origin,end,u)+(side*Sin(j)+up*Cos(j))*(.12f+age*.88f)-up*age*age*4;
                draw.Fleck(at,-axis*.19f,.013f,Dew(Fall(age,.36f)));
            }
        }

        void Shatter(float t)
        {
            if(t>1.33f) return;
            float hit=Fall(t,.47f);
            draw.Field(contact-up*.8f,up*1.6f,.92f,Element.Vapor,t,hit*1.29f);
            draw.Glow(contact,1.48f,Density.Cold,hit*1.86f);
            // A narrow seam opens along the incoming shot. Fractures
            // lean with the impact, highest on the far side of the target.
            Vector3 forwardIce = ProjectOnPlane(contact-origin,up).normalized;
            if(forwardIce.sqrMagnitude<.01f) forwardIce=forward;
            Vector3 side = Cross(up,forwardIce);
            Burst(contact,t,61,.96f,Spark(1),up);
            // Fractures race down to the ground and break away at the tips.
            for(int i=0;i<(draw.Distant ? 9 : 23);i++)
            {
                float k=Hash(i+4);
                float u = Hash(i+26);
                float bank = (i%2==0 ? 1 : -1)*(.09f+.57f*Hash(i+84));
                Vector3 outwards = (forwardIce*.85f+side*bank).normalized;
                float age=t-.024f-u*.155f;
                if(age<=0) continue;
                Vector3 foot=center+forwardIce*(u*1.51f-.77f)+side*bank;
                float growth=SmoothStep(0,1,age/.122f);
                float thaw=Fall(age-.22f,.4f+k*.36f);
                Vector3 size=(up*(.12f+k*k*(.39f+1.17f*u))+outwards*(.17f+k*.54f))*growth*thaw;
                draw.Fracture(foot,size,Cross(up,outwards),(.114f+k*.24f)*growth*thaw,i*1.71f,Ice(thaw),true);
                if(!draw.Distant && i%4==0)
                    draw.Field(foot-up*.26f,up*.85f+outwards*(.72f+age),.69f,Element.Vapor,t,thaw*.84f,seed:k);
                float flight=age-.093f;
                if(flight<=0 || draw.Distant) continue;
                Vector3 v=outwards*(1.25f+2.62f*k)+up*(1.62f+Hash(i+3)*3.27f);
                Vector3 fragment=foot+up*.25f+(v-up*10*flight)*flight;
                if(fragment.y<=center.y) continue;
                Vector3 spin=up*Cos(i+flight*12)+outwards*Sin(i+flight*12);
                draw.Fracture(fragment,spin*(.095f+.17f*k),Cross(up,outwards),.046f+.057f*k,k,Ice(thaw),true);
            }
        }

        void Slow(float t,float left,float ending)
        {
            Vector3 ground=owner.position;
            float form=SmoothStep(0,1,t/.46f);
            float fade=Fall(ending,.45f);
            float intensity=form*fade*(.57f+.43f*Clamp01(left));
            if((ground-lastFootprint).sqrMagnitude>.55f)
            {
                lastFootprint=ground-owner.forward*.18f;
                footprintTime=t;
            }
            if(!draw.Distant && t-footprintTime<.55f)
            {
                float thaw = Fall(t-footprintTime,.55f)*fade;
                for(int j=0;j<7;j++)
                {
                    Vector3 drift = Disc(j*2.4f);
                    Vector3 basePoint = lastFootprint+drift*.19f;
                    draw.Fracture(basePoint,(drift*.14f+up*.081f)*thaw,Cross(up,drift),.05f*thaw,j,Ice(thaw),true);
                }
                Burst(lastFootprint,t-footprintTime,13,.47f,Dew(fade),up*.36f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Transform anchor=s<0 ? leftFoot : rightFoot;
                Vector3 foot=anchor ? anchor.position : ground+owner.right*s*.28f+up*.09f;
                foot.y=Clamp(foot.y,ground.y+.085f,ground.y+.89f);
                for(int j=0;j<(draw.Distant ? 4 : 11);j++)
                {
                    float k=Hash(j+21*s);
                    Vector3 outward=Disc(j*2.4f+s);
                    Vector3 basePoint=foot+outward*(.075f+.092f*k)-up*.058f;
                    Vector3 axis=up*(.085f+k*k*.31f)+outward*(.06f+.12f*Hash(j));
                    draw.Fracture(basePoint,axis*intensity,Cross(up,outward),(.068f+.067f*k)*intensity,k*4,Ice(fade),true);
                }
                if(!draw.Distant)
                {
                    draw.Field(foot-up*.21f,up*.75f,.49f,Element.Vapor,t*.52f,intensity,seed:s*.4f);
                    // Snow sheds from each ankle in little gusts.
                    for(int j=0;j<15;j++)
                    {
                        float u=Repeat(t*(.81f+.77f*Hash(j))+Hash(j+53),1);
                        Vector3 drift=Disc(j*2.4f+s+.66f*u);
                        Vector3 pos=foot+drift*(.12f+.29f*u)+up*(.13f+.68f*u-.87f*u*u);
                        draw.Fleck(pos,up*.027f-drift*.023f,.012f,Dew(intensity*Sin(u*PI)));
                    }
                }
                if(ending>=0) Burst(foot,ending,24,.59f,Dew(1),up*.77f);
            }
        }

        EarthquakeTerrainSample[] rocks;
        List<(Transform target,float due)> contacts;
        void OnQuakeHit(CombatEventRecord record,MMOCombatant source,MMOCombatant target,MMOAbilityDefinition ability)
        {
            if(record==null || record.eventType!=CombatEventType.DamageResolved || !source || !target || !ctx.Source ||
                (ability ? ability.AbilityId : record.abilityId)!=ctx.Ability.AbilityId ||
                !(ctx.Source==source.transform || ctx.Source.IsChildOf(source.transform) || source.transform.IsChildOf(ctx.Source))) return;
            float d=Distance(center,target.transform.position);
            if(d>radius+1.25f) return;
            foreach(var c in contacts) if(c.target==target.transform) return;
            contacts.Add((target.transform,Clamp(d/11.5f,.02f,radius/11.5f)));
        }

        void Quake(float t)
        {
            // Sample once per plate, and only when the cast is in visual range.
            if(rocks==null)
            {
                rocks=new EarthquakeTerrainSample[draw.Distant ? 21 : 43];
                for(int i=0;i<rocks.Length;i++)
                {
                    float r=radius*Sqrt((i+.86f)/rocks.Length)*.92f;
                    rocks[i]=EarthquakeTerrainSampler.Sample(center+Disc(i*2.39996f)*r,ctx.Source);
                }
            }
            if(t<0) { draw.Glow(center+up*.06f,1.49f,Density.Heat,(1+t/.14f)*.86f); return; }
            float front=Clamp01(t*11.5f/radius);
            float fade=Fall(t-.57f,1.72f);
            draw.Project(center,radius,Surface.Fault,t,fade,front,Fall(t-.29f,1.23f)*1.58f);
            draw.Glow(center+up*.15f,2.67f,Density.Heat,Fall(t,.53f));
            for(int i=0;i<rocks.Length;i++)
            {
                var sample=rocks[i];
                Vector3 radial=Disc(i*2.39996f);
                float k=Hash(i);
                float age=t-radius*Sqrt((i+.86f)/rocks.Length)*.92f/11.5f;
                if(age<0 || age>1.64f) continue;
                float h=SmoothStep(0,1,age/.135f)*Fall(age-.16f,.66f+k*.78f);
                float size=(.26f+.58f*Hash(i+26))*(i<3 ? .56f : 1);
                Vector3 axis=(sample.Normal*(.21f+k*k*1.17f)+radial*(k+.14f)*.79f)*h*(i<3 ? .43f : 1);
                Color stone=Color.Lerp(new Color(.074f,.039f,.024f),sample.Tint,.16f)*(.59f+.54f*Hash(i+8));
                stone.a=Clamp01(h*5);
                draw.Fracture(sample.Position,axis,Cross(radial,up),size,i*.39f,stone,false);
                if(i%3==0 && !draw.Distant)
                {
                    draw.Plume(sample.Position-up*.38f,up*(1.18f+age)+radial*(.94f+age),1.33f+age*.61f,
                        Density.Dust,age*.34f,Fall(age,1.26f)*1.44f,k);
                    Burst(sample.Position,age,12,.77f,new Color(2.34f,.39f,.014f,1),radial);
                }
                float rise=age*(2.7f+4*k-9.8f*age);
                if(rise>0)
                {
                    Vector3 p=sample.Position+radial*age*1.67f+up*rise;
                    Vector3 spin=radial*Cos(i+9*age)+up*Sin(i+9*age);
                    draw.Rubble(p,spin*(.13f+.31f*k),Cross(up,radial)*.21f,stone);
                    if(!draw.Distant)
                    {
                        for(int j=1;j<=3;j++)
                        {
                            Vector3 v=Disc(i*4+j*2);
                            Vector3 at=sample.Position+v*age*2.61f+up*(rise*(.48f+.83f*Hash(i*3+j)));
                            draw.Rubble(at,(spin+v)*.12f,Cross(up,v)*.085f,stone);
                        }
                    }
                }
            }
            foreach(var c in contacts)
                if(c.target) Burst(c.target.position,t-c.due,18,.66f,new Color(2.04f,.54f,.066f,1),up*1.44f);
        }
    }
}
