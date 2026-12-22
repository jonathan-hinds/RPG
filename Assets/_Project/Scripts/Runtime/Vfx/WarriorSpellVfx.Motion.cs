using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    public sealed partial class WarriorSpellVfx
    {
        struct Footfall { public Vector3 p, outward; public float time; }
        Footfall[] trail;
        int steps;

        void Charge(float t)
        {
            Vector3 p = owner.position;
            if (t < impact) direction = owner.forward;
            Vector3 side = Cross(up,direction);
            if (t<impact && t<rushLimit)
            {
                Vector3 last = steps>0 ? trail[(steps-1)%trail.Length].p : center;
                if (steps==0 || (p-last).sqrMagnitude>.16f)
                {
                    trail[steps%trail.Length]=new Footfall { p=p, outward=side*(steps%2==0 ? 1 : -1), time=t };
                    steps++;
                }
                // A bow wave splits over the shoulders. Keep the billowing
                // ends in the space the runner has just vacated.
                for (int i=-1;i<=1;i+=2)
                {
                    Vector3 shoulder=p+up*1.24f+side*i*.31f+direction*.31f;
                    Vector3 wake=-direction*(2.57f+i*.27f)+side*i*.64f-up*.26f;
                    draw.Plume(shoulder,wake,.59f,Density.Wind,t,1.19f,i*.37f);
                    if (!draw.Distant)
                        draw.Plume(p+up*.47f+side*i*.14f,-direction*1.49f+side*i*.56f,
                            .53f,Density.Dust,t*.54f,.89f,i*.21f);
                }
                draw.Plume(p+up*1.22f+direction*.46f,-direction*1.71f-up*.34f,
                    .84f,Density.Wind,t,.64f,.37f);
                draw.Glow(p+up*.28f-direction*.41f,.95f,Density.Heat,.62f);
            }
            Scatter(center,-direction*2,t,36,1,Color.white,true);
            int count=Min(steps,trail.Length);
            for(int i=0;i<count;i++)
            {
                var mark=trail[(steps-1-i)%trail.Length];
                float age=t-mark.time;
                if (age>.78f) continue;
                Vector3 path=(mark.outward-direction*.31f)*(.09f+age*1.56f);
                if (!draw.Distant || i%3==0)
                    Dust(mark.p,path,age,.68f+1.1f*age,Fall(age,.78f)*.93f,steps-i);
                if (age<.28f && i%3==0)
                {
                    Scatter(mark.p+up*.1f,-direction*4.1f,age,21,1.13f,Copper(Fall(age,.27f)));
                }
                Scatter(mark.p,mark.outward*1.75f,age,6,.68f,Color.white,true);
            }
            if (t>=impact) Crash(t-impact);
        }

        void Crash(float age)
        {
            // The impact ploughs through the ground in the direction of travel.
            // The earth arrives in two banks and then collapses under gravity.
            float ram=Fall(age,.42f);
            float spread=1-Fall(age,.47f);
            Vector3 side=Cross(up,direction);
            Vector3 foot=contact-direction*.34f;
            draw.Project(foot,2.43f,Surface.Scuff,age,Fall(age,1),spread,ram*.76f);
            draw.Glow(foot+up*.6f,1.94f,Density.Heat,ram*1.19f);
            draw.Plume(foot+up*.42f-direction*.47f,direction*1.97f+up*.85f,
                1.12f,Density.Wind,age,ram*1.32f);
            Scatter(foot,direction*3.23f,age,37,1.12f,Color.white,true);
            Scatter(foot+up*.42f,direction*4.12f,age,50,1.21f,Copper(ram));
            for(int i=-1;i<=1;i+=2)
            {
                Vector3 bank=direction*1.49f+side*i*1.32f;
                Dust(foot,bank*spread,age,.69f+age*.78f,Fall(age,.84f),i);
                draw.Plume(foot,up*(.74f+spread*1.55f)+bank*spread,
                    .62f+age*.54f,Density.Dust,age*.4f,Fall(age,.95f),i*.41f);
                Scatter(foot,bank*2,age,18,.96f,Color.white,true);
            }
        }

        void Thunder(float t)
        {
            if (t<0)
            {
                draw.Glow(center+up*.23f,1.45f,Density.Cold,1+t/windup);
                return;
            }
            float k=Clamp01(t/travel);
            float r=Max(.04f,radius*k);
            float peak=Fall(Max(0,t-travel*.76f),.37f);
            draw.Project(center,radius,Surface.Rupture,t,Fall(t,travel+1.63f),k,Fall(t,travel+1.05f));
            draw.Glow(center+up*.47f,3.45f,Density.Cold,Fall(t,.54f)*2.38f);
            Scatter(center,zero,t,64,1.85f,Color.white,true);
            Scatter(center+up*.28f,zero,t,86,1.52f,Steel(Fall(t,.64f)));
            int segments=draw.Distant ? 7 : 16;
            for(int i=0;i<segments;i++)
            {
                float a=2*PI*i/segments;
                Vector3 outward=Radial(a);
                float h=Seed(i+43);
                float span=2*PI/segments;
                float lip=r*(.95f+.062f*h);
                Sweep(center+up*(.082f+.21f*h),right*lip,forward*lip,up*(h-.48f)*.38f,
                    a-.03f,span*1.14f,Min(r*.62f,.86f),Steel(peak),Storm(peak),.43f);
                float since=t-travel*(.13f+h*.78f);
                if (since>=0)
                {
                    Vector3 foot=center+outward*(.13f+h*.78f)*radius;
                    Scatter(foot,outward*1.8f,since,10,1.05f+h*.32f,Color.white,true);
                    if (i%2==0 || draw.Distant)
                        Dust(foot,outward*(.21f+since*1.88f),since,1.1f+1.11f*since,Fall(since,1.03f)*.72f,i);
                }
                // Short broken forks rise from the moving fault, then collapse.
                if (draw.Distant || peak<.01f || r<.56f) continue;
                Vector3 tangent=Cross(up,outward);
                for (int j=0;j<=11;j++)
                {
                    float u=j/11f;
                    float bend=Seed(i*17+j+FloorToInt(t*17)*31)-.5f;
                    float arch=Sin(PI*u);
                    Vector3 pt=center+outward*(r*(.61f+.35f*u)+bend*.47f)
                        +up*(.07f+arch*(.25f+h*.86f+bend*.56f))+tangent*(u-.5f)*.92f;
                    draw.Strand(pt,outward,.033f*arch,Storm(peak),j==0);
                }
            }
            foreach(var hit in reactions)
            {
                float age=Age-hit.due;
                if (!hit.target || age<0 || age>.49f) continue;
                Vector3 at=hit.target.position+up*.38f;
                draw.Glow(at,1.14f,Density.Cold,Fall(age,.37f));
                Scatter(at,up*2,age,16,.61f,Storm(Fall(age,.49f)));
            }
        }

        void Rage(float t,float fade)
        {
            Vector3 p=owner.position;
            float attack=Fall(t-pulse,.37f);
            float bloom=Fall(Max(0,t-.19f),.66f);
            float rise=1-Fall(t,.52f);
            float surge=(.76f+.14f*Sin(t*8)+.49f*attack)*fade;
            if (t<1.15f)
            {
                draw.Project(center,2.23f,Surface.Scuff,t,Fall(t,1.15f),rise,bloom*1.03f);
                Scatter(center,up*1.81f,t,52,.87f,Copper(bloom));
                Scatter(center,zero,t,24,.72f,Color.white,true);
                for(int i=0;i<4;i++)
                    Dust(center,Radial(i*PI*.5f)*rise*1.44f,t,.33f+t*.52f,bloom*.58f,i);
            }
            Vector3 x=owner.right,z=owner.forward;
            for(int i=-1;i<=1;i+=2)
            {
                Transform hand=anchors ? i<0 ? anchors.LeftHandAnchor : anchors.RightHandAnchor : null;
                Vector3 fist=hand ? hand.position : p+up*1.06f+x*i*.46f+z*.29f;
                Vector3 shoulder=p+up*1.43f+x*.32f*i;
                Vector3 axis=(fist-shoulder).normalized;
                draw.Plume(fist+axis*.16f,-axis*(.49f+attack*.21f)+up*.36f,
                    .34f+.068f*attack,Density.Fury,t*.57f,surge,i*.22f);
                draw.Glow(fist,.48f,Density.Heat,surge*.71f);
                if (bloom>0)
                    draw.Plume(p+x*i*.44f-up*.11f,up*(1.05f+rise*1.62f)+x*i*.48f-z*.27f,
                        .56f,Density.Fury,t,bloom*.82f,i*.29f);
                if (draw.Distant) continue;
                for(int j=0;j<16;j++)
                {
                    float u=Repeat(t*(.92f+Seed(j+5))+Seed(j),1);
                    Vector3 drift=up*(.23f+.58f*Seed(j+2));
                    Vector3 at=fist+Radial(j*2.4f)*(.14f+.22f*Seed(j+9))+drift*u;
                    draw.Fleck(at,-drift*.123f,.012f,Copper(surge*Sin(PI*u)));
                }
            }
        }
    }
}
