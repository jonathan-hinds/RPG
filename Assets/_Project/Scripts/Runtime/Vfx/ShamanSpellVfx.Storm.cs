using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    public sealed partial class ShamanSpellVfx
    {
        // Nested scales of deflection keep the forks attached to their
        // parent bolt as it restrikes. Stable for several frames per path.
        void Arc(Vector3 a, Vector3 b,int seed,float width,float alpha,int depth=0)
        {
            if(alpha<.015f) return;
            Vector3 axis=b-a;
            float length=axis.magnitude;
            if(length<.02f) return;
            Vector3 d=axis/length;
            Vector3 x=Cross(d,Abs(d.y)<.9f ? up : right).normalized;
            Vector3 y=Cross(d,x);
            int n=depth>0 ? (draw.Distant ? 19 : 37) : 9;
            Vector3 last=a;
            float bend=Min(.85f,length*.156f);
            for(int j=0;j<=n;j++)
            {
                float u=j/(float)n;
                float s=Sin(PI*u);
                int k=seed+j*19;
                float f=Sin(u*11+seed)*.41f+Hash(k)*.73f-.365f;
                float g=Cos(u*14+seed)*.39f+Hash(k+6)*.68f-.34f;
                Vector3 p=a+axis*u+(x*f+y*g)*bend*Sqrt(Abs(s));
                Vector3 tangent=j==0 ? d : (p-last).normalized;
                float w=width*(.77f+.52f*Hash(k+2))*(depth>0 ? 1 : 1-u*.77f);
                // Two separate passes below are contiguous geometry strips.
                draw.Strand(p,tangent,w,Spark(alpha),j==0);
                if(depth>0 && j%6==3 && u<.91f && !draw.Distant)
                {
                    forks[j/6]=p;
                    draw.Glow(p,.58f+width*6,Density.Cold,alpha*1.28f);
                }
                last=p;
            }
            if(depth==0) return;
            for(int j=0;j<=n;j++)
            {
                float u=j/(float)n;
                int k=seed+j*19;
                float f=Sin(u*11+seed)*.41f+Hash(k)*.73f-.365f;
                float g=Cos(u*14+seed)*.39f+Hash(k+6)*.68f-.34f;
                Vector3 p=a+axis*u+(x*f+y*g)*bend*Sqrt(Abs(Sin(PI*u)));
                draw.Strand(p,d,width*2.43f,new Color(.03f,.34f,2.49f,.18f*alpha),j==0);
            }
            if(draw.Distant) return;
            for(int j=0;j<6;j++)
            {
                int k=seed+j*17;
                Vector3 tip=forks[j]+(d*.61f+x*(j%2==0 ? 1 : -1)+y*(Hash(k)-.5f))*Min(1.8f,length*.24f)*(.44f+Hash(k+3));
                Arc(forks[j],tip,k,width*.49f,alpha*.9f);
                Arc(tip,tip+(y+d*.48f)*(.22f+Hash(k+6)*.45f),k+4,width*.19f,alpha*.73f);
            }
        }
        Vector3[] forks;

        void Gather(float t,float charge,float fade)
        {
            Vector3 p=Palm;
            float strength=fade*(.24f+.76f*charge);
            int step=FloorToInt(t*17);
            for(int i=-1;i<=1;i+=2)
            {
                Transform hand=hands ? i<0 ? hands.LeftHandAnchor : hands.RightHandAnchor : null;
                Vector3 q=hand ? hand.position : p+ctx.Source.right*i*.23f;
                float size=.17f+.28f*charge;
                draw.Field(q-up*size,up*size*2,size,Element.Charge,t,strength,seed:i*.42f);
                draw.Glow(q,.72f,Density.Cold,strength);
                for(int j=0;j<3;j++)
                {
                    Vector3 tip=q+(Disc(j*2.1f+i+t*3)+up*Sin(t*7+j))*(.12f+charge*.27f);
                    Arc(q,tip,step*13+i*5+j,.017f,strength);
                }
            }
            if(charge>.33f)
            {
                // Build a peaked discharge above the hands. The peak tips
                // forward just before release and collapses into the bolt.
                float k = (charge-.33f)/.67f;
                Vector3 rise = up*(1.09f-.44f*k*k)+ctx.Source.forward*(.35f+.84f*k*k);
                Vector3 tip = p + k*rise + ctx.Source.right*(Hash(step)-.5f)*.32f;
                for(int j=-1; j<=1; j+=2)
                {
                    Transform hand = hands ? (j<0 ? hands.LeftHandAnchor : hands.RightHandAnchor) : null;
                    Vector3 root = hand ? hand.position : p+ctx.Source.right*j*.23f;
                    Vector3 fork = Lerp(root,tip,.55f) + ctx.Source.right*j*k*.22f;
                    Arc(root,fork,step+j,.033f,k*fade);
                    Arc(fork,tip,step+j+5,.018f,k*fade);
                    Arc(fork,fork+up*(k*.51f)+ctx.Source.right*j*.19f,step+j+11,.014f,k*fade);
                }
                draw.Glow(tip,.58f,Density.Cold,k*fade);
            }
        }

        void Discharge(float t)
        {
            forks ??= new Vector3[6];
            float pulse=Fall(t,.32f)*(.87f+.13f*Cos(72*t));
            Vector3 target=Target;
            int step=FloorToInt(t*19);
            Vector3 from=Palm;
            Arc(from,target,step*41+83,.058f,pulse,1);
            if(t<.19f)
            {
                Arc(from,target,step*17+51,.026f,pulse*.77f);
                draw.Field(from-up*.61f,up*1.22f,.62f,Element.Charge,t,pulse);
            }
        }

        void Strike(float t)
        {
            float flash=Fall(t,.46f);
            draw.Field(contact-up*.87f,up*1.74f,.88f,Element.Charge,t,flash);
            draw.Glow(contact,1.61f,Density.Cold,flash*1.12f);
            // The discharge punches through the target. Each branch
            // restrikes on its own clock and dies from the root outwards.
            Vector3 through = ProjectOnPlane(contact-origin,up).normalized;
            if(through.sqrMagnitude<.01f) through=forward;
            Vector3 side = Cross(up,through);
            for(int i=0; i<(draw.Distant ? 3 : 6); i++)
            {
                float age = t-Hash(i)*.047f;
                if(age<0) continue;
                int seed = i*27+FloorToInt(age*(10+Hash(i)*8));
                float fade = Fall(age,.37f+.34f*Hash(i+12));
                Vector3 hot = contact + side*((i%2==0 ? 1 : -1)*(.29f+.38f*Hash(i+7)));
                Vector3 kink = hot + through*(.21f+.43f*Hash(seed))
                    + up*(i%2==0 ? .39f : -.31f);
                float height = i%2==0 ? .56f+Hash(i+23)*1.16f : -.78f;
                Vector3 end = hot + through*(.53f+1.06f*Hash(i+32)) + up*height;
                end.y = Max(center.y+.06f,end.y);
                Arc(contact,kink,seed,.051f,fade*flash);
                if(i%2==0) draw.Glow(kink,.58f,Density.Cold,fade*flash*1.45f);
                Arc(kink,end,seed+9,.023f,fade);
                Arc(kink,kink+side*(Hash(seed+3)-.5f)+up*height*.65f,seed+11,.017f,fade*.82f);
            }
            Burst(contact,t,44,.89f,Spark(1),through*2.7f+up*.67f);
        }

        // A small bud closes at the palms. Its leaves open and lift away
        // from the recipient, carrying the same shape through both casts.
        void Blossom(Vector3 center, float t, float size, float open, float alpha)
        {
            int count = draw.Distant ? 5 : 9;
            for(int j=0; j<count; j++)
            {
                float k = Hash(j+53);
                Vector3 outwards = Disc(j*2.4f+t*.94f);
                Vector3 across = Cross(up,outwards);
                float spread = (.16f+open*(.29f+.28f*k))*size;
                float height = (.53f+.21f*Hash(j)-.42f*k*open)*size;
                Vector3 stem = center+outwards*size*(.06f+.31f*open)
                    + up*(.39f*size*open*(Hash(j+7)-.47f));
                draw.Leaf(stem,outwards*spread+up*height+across*open*size*.32f,across,size*(.11f+.071f*k),
                    size*.089f,alpha*(.71f+.2f*k),.34f*k);
            }
        }

        void Mend(float t,float power,float fade)
        {
            Vector3 p=Palm;
            float size=.18f+.32f*power;
            draw.Field(p-up*size,up*2*size,size,Element.Life,t,fade);
            Blossom(p-up*size*.38f,t,size*1.15f,1-power*.87f,fade);
            if(!draw.Distant)
            {
                for(int i=0;i<8;i++)
                {
                    float u = Repeat(t*.77f+Hash(i),1);
                    Vector3 radial = Disc(i*2.4f+t*1.76f);
                    Vector3 leaf = p+radial*(1-u)*.79f-up*(1-u)*(.64f+.54f*Hash(i));
                    draw.Leaf(leaf,up*.19f-radial*.14f,Cross(up,radial),.054f,.05f,Sin(PI*u)*fade,.64f);
                }
            }
            for(int i=0;i<(draw.Distant ? 13 : 51);i++)
            {
                float u=Repeat(t*(.66f+Hash(i)*.32f)+Hash(i+7),1);
                Vector3 q=Lerp(p-up*1.02f,p,u)+Disc(i*2.4f+u*2.7f)*(1-u)*.68f;
                draw.Fleck(q,-up*.081f,.019f,new Color(.69f,1.97f,.74f,Sin(PI*u)*fade));
            }
        }

        void Heal(float t,float fade)
        {
            Vector3 end=Target;
            bool self=ctx.Source==ctx.Target || (end-Palm).sqrMagnitude<.25f;
            Vector3 from=self ? ctx.Source.position+up*.63f : Palm;
            Vector3 axis=self ? up*1.21f : end-from;
            float k=Clamp01(t/.3f);
            float age=t-pulse;
            float confirm=age<.84f ? Fall(age,.84f) : 0;
            float front=confirm>0 ? age*1.7f : k;
            float width=self ? .61f : .58f;
            draw.Field(from,axis*Max(.01f,k),width,Element.Stream,t,self ? fade*.61f : fade,front);
            draw.Field(from-up*.43f,up*.86f,.48f,Element.Life,t,fade);
            if(k<1) draw.Field(from+axis*k-up*.38f,up*.76f,.38f,Element.Life,t,fade*.87f);
            if(t>.16f)
            {
                float bloom=Clamp01((t-.16f)/.17f)*fade;
                Vector3 foot=ctx.Target ? ctx.Target.position : end-up*.94f;
                float unfold = SmoothStep(0,1,(t-.21f)/.43f);
                Vector3 bud = foot+up*(.29f+.44f*unfold);
                Blossom(bud,t, (.47f+.52f*unfold)*bloom, unfold, bloom*Fall(t-.56f,.37f));
                if(!draw.Distant)
                {
                    for(int j=0;j<13;j++)
                    {
                        float u = Clamp01((t-.29f-.28f*Hash(j))/.62f);
                        Vector3 radial = Disc(j*2.4f+u*1.39f);
                        Vector3 leaf = bud+radial*(.37f+u*.57f)+up*(.14f+u*(.72f+.52f*Hash(j)));
                        draw.Leaf(leaf,(radial+up*Cos(4*u+j))*.16f,Cross(up,radial),
                            .061f,.03f,Sin(PI*u)*bloom,.86f);
                    }
                }
                draw.Field(foot,up*2.18f,.94f,Element.Life,t,bloom*(.57f+.41f*confirm));
                Burst(end,t-.22f,34,.75f,new Color(.37f,1.94f,.68f,bloom),up);
                if(confirm>0) Burst(end,age-.46f,27,.74f,new Color(2.1f,1.93f,.51f,fade),up);
            }
            if(draw.Distant) return;
            for(int j=0;j<65;j++)
            {
                float u=Repeat(t*1.72f+Hash(j),1);
                if(u>k) continue;
                Vector3 point=self ? from+axis*u+Disc(j*2.4f+u*3)*(.25f+.29f*Hash(j+7)) :
                    from+axis*u+Disc(j*2.4f+t*4)*.19f+up*(.21f*Sin(j*7+u*5));
                draw.Fleck(point,-axis.normalized*.11f,.015f,new Color(1.31f,2.27f,.67f,fade*Sin(PI*u)));
            }
        }
    }
}
