using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    public sealed partial class WarriorSpellVfx
    {
        static float Seed(int i) => Repeat(Sin(i*123.781f+9.55f)*33415.51f,1);
        static Vector3 Radial(float a) => new(Cos(a),0,Sin(a));
        static Color Steel(float a) => new(2.08f,2.32f,2.75f,a);
        static Color Copper(float a) => new(2.18f,.35f,.035f,a);
        static Color Wine(float a) => new(.61f,.003f,.013f,a);
        static Color Storm(float a) => new(.17f,.73f,1.98f,a);
        static float Fall(float t,float duration) => 1-SmoothStep(0,1,t/duration);

        // The broken outer lip of Thunderclap.
        // The edge and the trailing skirt sit at different depths.
        void Sweep(Vector3 p, Vector3 x, Vector3 y, Vector3 drift, float angle,
            float arc, float width, Color edge, Color body, float roughness=0)
        {
            if (edge.a < .005f || arc < .001f) return;
            int n = Max(6,CeilToInt(arc*(draw.Distant ? 6 : 13)));
            for (int j=0;j<=n;j++)
            {
                float u = (float)j/n;
                float a = angle + arc*u;
                Vector3 radial = x*Cos(a)+y*Sin(a);
                float w = Sin(PI*u);
                float wear = roughness*(Seed(j)-.5f);
                Vector3 tip = p + radial*(1+wear*.14f) + drift*(u-.5f);
                Vector3 skirt = -radial.normalized*(width*w*(1+wear));
                Color c = edge, b = body;
                c.a *= Clamp01(w*3);
                b.a *= w;
                draw.Bevel(tip,tip+skirt*.17f+Cross(x,y).normalized*(width*.076f*w),
                    tip+skirt-drift*.14f*w,c,b,u,j==0);
            }
        }

        // Momentum is biased along the swing. The small dark pieces tumble
        // separately from the faster incandescent iron filings.
        void Scatter(Vector3 p, Vector3 push, float t, int count, float size, Color tint, bool rock=false)
        {
            if (t<0 || t>1.1f) return;
            if (draw.Distant) count = Max(1,count/3);
            for (int i=0;i<count;i++)
            {
                float life = (rock ? .53f : .23f)+Seed(i)*.48f;
                if (t>=life) continue;
                float a = i*2.39996f;
                float mix = Seed(i+55);
                Vector3 v = push*(.4f+mix) + size*(Radial(a)*(.75f+Seed(i+23)*3.6f)
                    + up*((rock ? 1 : -1.7f)+5.6f*Seed(i+103)));
                Vector3 q = p + t*(v - up*(7.8f*t));
                if (q.y < p.y-(rock ? .05f : 1.05f)) continue;
                float w = size*(.006f+.016f*mix)*(1-t/life);
                Color c=tint;
                c.a *= Clamp01(3*(1-t/life));
                if (rock)
                {
                    Vector3 x = (Radial(a)*Cos(a+t*11)+up*Sin(a+t*11))*w;
                    draw.Rubble(q,x*9,Radial(a+PI*.5f)*(w*5),new Color(.19f,.121f,.076f,c.a));
                }
                else draw.Fleck(q,(up*(15.6f*t)-v)*(.02f+mix*.027f),w,c);
            }
        }

        void Dust(Vector3 p, Vector3 path, float t, float size, float opacity, int seed)
        {
            if (opacity<.02f) return;
            draw.Plume(p+path*.62f-up*size*.42f,path*.76f+up*size*1.46f,size,Density.Dust,t*.28f,opacity,Seed(seed));
        }

        void Bash(float t)
        {
            Vector3 hit=contact-direction*.31f+up*.18f;
            Vector3 floor=contact-up*.85f;
            float snap=Fall(t,.21f);
            float expansion=1-Fall(t,.38f);
            float pressure=Fall(t,.43f);
            if (pressure>0)
            {
                // A shield displaces a short, wide pocket of air. The front
                // rolls out and back toward the rim as the metal strikes.
                Vector3 origin=hit+direction*(t*1.65f-.54f);
                draw.Plume(origin,direction*(.7f+expansion*.43f),.36f+expansion*1.24f,
                    Density.Compression,t*.61f,pressure*.88f);
                draw.Glow(hit,.89f+expansion*.7f,Density.Cold,1.22f*snap);
                draw.Glow(hit-direction*.13f,.53f,Density.Heat,.9f*snap);
                Scatter(hit,direction*4.1f,t,68,1.32f,Steel(pressure));
                Scatter(hit,-direction*2,t,31,.93f,Copper(pressure));
            }
            // Spalling metal has a dark side and a brief specular glint.
            int count=draw.Distant ? 8 : 32;
            Vector3 side=Cross(up,direction);
            for(int i=0;i<count;i++)
            {
                float a=2.4f*i;
                float f=Seed(i);
                Vector3 radial=side*Cos(a)+up*Sin(a);
                Vector3 v=direction*(f*6-1.6f)+radial*(2.2f+Seed(i+31)*4)+up*1.21f;
                Vector3 at=hit+(v-up*9*t)*t;
                if(at.y<=floor.y) continue;
                Vector3 edge=direction*Cos(a+t*22)+radial*Sin(a+t*22);
                float size=(.026f+f*.047f)*Fall(t,.66f);
                draw.Fragment(at,edge*size*1.76f,size,new Color(.49f,.64f,.76f,1),true);
            }
            draw.Project(floor,1.37f,Surface.Scuff,t,Fall(t,.73f),Clamp01(t*4),0);
            Scatter(floor,direction*1.57f,t,15,.56f,Color.white,true);
            for(int i=-1;i<=1;i+=2)
                Dust(floor,(direction*.54f+side*i)*t*2.5f,t,.23f+t,Fall(t,.79f)*.87f,i+2);
        }

        void Cut(float t)
        {
            // A brief, dark transfer on the weapon hand. The wound takes
            // over at the hit anchor without drawing a trail between actors.
            float flash=Fall(t,.19f);
            if (flash<=0) return;
            Vector3 hand=ctx.SourcePosition;
            if (anchors && anchors.RightHandAnchor) hand=anchors.RightHandAnchor.position;
            draw.Plume(hand-direction*.08f,direction*.53f+up*.13f,.24f,Density.Blood,t,flash*.86f);
            Scatter(hand,direction*2,t,9,.41f,Steel(flash*.69f));
        }

        void Bleed(float t,float fade)
        {
            float burst=Min(t,t-pulse);
            Vector3 point=owner.TransformPoint(localHit);
            Vector3 side=Cross(up,direction);
            bool opening=burst==t;
            float size=(critical ? 1.19f : 1)*(opening ? 1 : .53f);
            if (burst<.79f)
            {
                Vector3 p=opening ? contact-direction*.23f : point;
                Vector3 pull=(-direction*.84f+side*.06f+up*.63f).normalized;
                float jet=Fall(burst,.46f);
                if(jet>0)
                {
                    float spread=1-Fall(burst,.27f);
                    draw.Plume(p-pull*.14f,pull*(.33f+spread*1.13f)*size,
                        (.25f+.32f*spread)*size,Density.Spray,burst*.6f,jet*1.26f);
                    draw.Plume(p+up*.19f,-pull*(.44f+spread*.84f)*size,
                        .49f*size,Density.Blood,burst,jet*1.13f,.4f);
                    Scatter(p,pull*3.36f,burst,17,size*.73f,Steel(Fall(burst,.15f)));
                }
                // A few heavy clots break into smaller satellites as the fan
                // opens. Keep their own velocities after leaving the wound.
                int drops=draw.Distant ? 22 : opening ? 84 : 37;
                for(int i=0;i<drops;i++)
                {
                    float age=burst-Seed(i+40)*.059f;
                    if(age<=0) continue;
                    float f=Seed(i+17);
                    Vector3 v=pull*(i%5==0 ? -3.15f : 1.84f+4.14f*f)
                        +Radial(i*2.4f)*(.45f+Seed(i)*1.69f)+up*(Seed(i+90)*3.58f-1.71f);
                    v*=size;
                    v+=side*((Seed(i+51)-.5f)*3.1f*size);
                    Vector3 pos=p+age*(v-up*10.8f*age);
                    if(pos.y<p.y-1.02f) continue;
                    float w=(.012f+.033f*Pow(Seed(i+16),2))*size*Fall(age,.76f);
                    Vector3 axis=(v-up*(21.6f*age))*w*.57f;
                    draw.Fragment(pos,axis,w,Wine(1));
                    if(i%4==0 && !draw.Distant)
                        draw.Fragment(pos-axis*1.55f,axis*.29f,w*.45f,Wine(.85f));
                }
            }
            if(t>.18f && t<1.22f)
                draw.Project(contact-up*1.01f,.92f,Surface.Bleed,t,
                    SmoothStep(0,1,(t-.18f)*6)*Fall(t-.46f,.76f));
            for(int i=0;i<stacks;i++)
            {
                Vector3 at=point+up*(i*.1f);
                draw.Plume(at-up*.14f,up*.31f,.23f,Density.Blood,t*.1f,fade*(.77f+.24f*Cos(t*5)),i*.37f);
                float drop=Repeat(t*.94f+i*.34f,1);
                draw.Fragment(at-up*(drop*drop*.84f),-up*.056f,.024f,Wine(fade*(1-drop)));
            }
        }
    }
}
