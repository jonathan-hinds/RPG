using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace RPGClone.Vfx
{
    // Use the existing pool, dynamic geometry buffers and volume bounds.
    internal sealed partial class MageSpellRenderer
    {
        static Material current, forge;
        internal static Material Forge => forge;
        internal enum Element { Charge, Stream, Life, Vapor, Tide, Drop }
        internal static bool SupportsShaman()
        {
            if (!Supported()) return false;
            if (current && forge) return true;
            var a=Resources.Load<Shader>("ShamanCurrent");
            var b=Resources.Load<Shader>("ShamanForge");
            if (!a || !b || !a.isSupported || !b.isSupported) return false;
            current=new Material(a);
            forge=new Material(b);
            current.SetTexture("_Field",noise);
            forge.SetTexture("_Field",noise);
            return true;
        }

        internal void Field(Vector3 start,Vector3 path,float radius,Element type,float t,float alpha,float pulse=0,float seed=0)
        {
            float length=path.magnitude;
            if (length<.012f || radius<.006f || alpha<.004f) return;
            Box(current,start+path*.5f,Quaternion.FromToRotation(up,path/length),
                new Vector3(radius,length*.5f,radius),new Vector4(t,alpha,(int)type,Distant ? 8 : 16),
                new Vector4(pulse,seed,length,0));
        }

        // A folded leaf with a curved midrib. The two sides twist in
        // opposite directions as it opens, keeping its profile in side view.
        internal void Leaf(Vector3 root, Vector3 reach, Vector3 across, float width,
            float fold, float alpha, float sun)
        {
            if(alpha < .01f || width < .001f) return;
            Vector3 normal = Cross(across, reach).normalized;
            Vector3 side = Cross(reach.normalized, normal);
            int segments = Distant ? 4 : 8;
            for(int j=0; j<=segments; j++)
            {
                float u = (float)j/segments;
                float profile = Sqrt(Max(0,Sin(u*PI)))*(.74f+.46f*u);
                Vector3 vein = root + reach*u + normal*(profile*fold);
                Vector3 span = (side + normal*(u-.5f)*.79f)*(profile*width);
                Vector3 cup = normal*(width*profile*.52f);
                Color tint = Color.Lerp(new Color(.008f,.36f,.23f),
                    new Color(.079f+sun,1.27f,.52f),u);
                tint.a = alpha;
                int k = positions.Count;
                Vertex(vein-span+cup,tint,0,-8);
                Vertex(vein,tint,.5f,-8);
                Vertex(vein+span+cup*.72f,tint,1,-8);
                if(j==0) continue;
                for(int n=k; n<=k+1; n++)
                {
                    Triangle(n-3,n-2,n);
                    Triangle(n-2,n+1,n);
                }
            }
        }

        // The lip of a breaker rolls back over itself. Its height and
        // direction also drive the spray, so it leaves the moving crest.
        internal void Breaker(Vector3 center, float angle, float t, float wave, float alpha)
        {
            int steps = Distant ? 12 : 32;
            const int layers = 6;
            for(int j=0; j<=steps; j++)
            {
                float u = (float)j/steps;
                float a = angle - u*(1.42f+.59f*wave);
                float lobe = Max(0,Sin(PI*Pow(u,.7f)));
                float foam = .65f*Sin(7*a-3*t)+.23f*Cos(11*a+5*t)+.12f*Sin(22*a-8*t);
                float h = (.36f+.79f*wave)*lobe*(1+.23f*foam);
                float bob = .31f*Sin(2*a+t);
                Vector3 radial = new(Cos(a),0,Sin(a));
                Vector3 point = center + radial*(.93f+.13f*wave-.19f*u*u)
                    + up*(bob-.27f*u-.43f*h);
                Vector3 tangent = Cross(radial,up);
                float opacity = alpha*lobe;
                for(int v=0; v<=layers; v++)
                {
                    float y = (float)v/layers;
                    float curl = Sin(y*3.21f)*.27f-.049f;
                    Vector3 surface = point + h*(up*(y+.19f*Sin(y*PI))
                        + radial*(curl+.093f*foam) + Cross(radial,up)*(.28f*y*y));
                    int k = positions.Count;
                    // Encode the curved normal in RGB. The crest must stay
                    // smooth when the mesh drops to twelve steps at range.
                    Vector3 normal = radial*(1+.19f*PI*Cos(y*PI))
                        - up*(.867f*Cos(y*3.21f)+.14f*foam) + tangent*(.21f*foam);
                    Vector3 packed = normal.normalized*.5f + one*.5f;
                    Vertex(surface,new Color(packed.x,packed.y,packed.z,opacity),y,-9);
                    if(j>0 && v>0)
                    {
                        Triangle(k-layers-2,k-1,k);
                        Triangle(k-layers-2,k,k-layers-1);
                    }
                }
            }
        }

        // A chisel fracture with a flared heel, asymmetric shoulder and
        // angled broken cap. Short layered slabs and tall glacial splinters
        // have different cross-sections. Positions are world-space.
        internal void Fracture(Vector3 foot, Vector3 axis, Vector3 cross, float width,
            float seed, Color tint, bool ice)
        {
            if (width<.003f || axis.sqrMagnitude<.00001f || tint.a<.008f) return;
            Vector3 d=axis.normalized;
            Vector3 z=Cross(d,cross).normalized;
            Vector3 x=Cross(z,d);
            int start=positions.Count;
            float material=ice ? -7 : -6;
            int count=ice ? 5 : 7;
            Vector3 cap=foot+axis+x*(width*.24f);
            Vertex(foot-axis*.23f,tint,0,material);
            Vertex(cap,tint,1,material);
            for(int j=0;j<count;j++)
            {
                float a=j*(2*PI/count)+seed;
                float fault=Sin(73.1f*a+seed*12);
                Vector3 facet=(x*Cos(a)+z*Sin(a)*(ice ? .5f : .77f))*width*(1+.17f*fault);
                Vector3 heel=foot+facet-axis*.16f;
                Vector3 ridge=foot+axis*(.52f+.13f*fault)+facet*(ice ? .83f : 1.12f);
                Vector3 tip=cap+facet*(ice ? .19f : .87f)-axis*((ice ? .23f : .13f)*(.95f+.8f*Cos(a)));
                Vertex(heel,tint,0,material);
                Vertex(ridge,tint,.45f,material);
                Vertex(tip,tint,.84f,material);
                int m=start+2+j*3,n=start+2+(j+1)%count*3;
                Triangle(start,m,n);
                Triangle(m,n,m+1); Triangle(m+1,n,n+1);
                Triangle(m+1,n+1,m+2); Triangle(m+2,n+1,n+2);
                Triangle(m+2,n+2,start+1);
            }
        }
    }
}
