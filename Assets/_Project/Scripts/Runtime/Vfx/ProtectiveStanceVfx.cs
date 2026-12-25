using System.Collections.Generic;
using RPGClone.Player;
using UnityEngine;
using static RPGClone.Vfx.MageSpellRenderer;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace RPGClone.Vfx
{
    public sealed class ProtectiveStanceVfx : MonoBehaviour
    {
        const float Lifetime = 2.65f;
        static Mesh plate;
        static Material steel;
        static readonly int Feet = Shader.PropertyToID("_Feet"), Phase = Shader.PropertyToID("_Phase");
        readonly Renderer[] shields = new Renderer[3];
        MaterialPropertyBlock props;
        Transform owner;
        ArmorSurface surfaces;
        MMOPlayerEquipmentVisuals gear;
        MageSpellRenderer fx;
        float start, height, heading;
        bool refit;

        public static void Play(Transform caster, float age)
        {
            if (!caster || age >= Lifetime || !Supported()) return;
            if (!steel)
            {
                var shader = Resources.Load<Shader>("ProtectiveStance");
                if (!shader || !shader.isSupported) return;
                steel = new Material(shader);
                steel.SetTexture("_Field", Turbulence);
            }
            var ward = new GameObject("Protective Stance").AddComponent<ProtectiveStanceVfx>();
            ward.Initialize(caster);
            ward.start -= age;
        }

        void Initialize(Transform caster)
        {
            owner = caster;
            props = new MaterialPropertyBlock();
            start = Time.time;
            heading = caster.eulerAngles.y;
            fx = Acquire();
            height = caster.TryGetComponent(out CharacterController body) ? body.height * Abs(owner.lossyScale.y) : 2;
            surfaces = new ArmorSurface(transform, caster, steel);
            if (!plate) plate = Forge();
            for (int i = 0; i < shields.Length; i++)
            {
                shields[i] = surfaces.SurfaceCopy(plate, null);
                shields[i].enabled = false;
            }
            gear = caster.GetComponent<MMOPlayerEquipmentVisuals>();
            if (gear) gear.VisualsRebuilt += Refit;
            refit = true;
        }

        void Refit(MMOPlayerEquipmentVisuals _) => refit = true;

        void LateUpdate()
        {
            float t = Time.time - start;
            if (!owner || !owner.gameObject.activeInHierarchy || t >= Lifetime)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            Draw(t, Camera.main);
        }

        void OnDisable()
        {
            if (gear) gear.VisualsRebuilt -= Refit;
            if (fx) fx.Recycle();
            fx = null;
        }

        void Draw(float t, Camera view)
        {
            Vector3 p = owner.position;
            float h = height, range = view ? Distance(p, view.transform.position) : 0;
            fx.Begin(range > 22);
            float form = SmoothStep(0, 1, t/.25f);
            float pull = Clamp01((t-1.04f)/.33f);
            pull *= pull;
            float impact = Exp(-Abs(t-1.36f)*11);
            float fade = 1-SmoothStep(0,1,(t-1.38f)/1.22f);
            props.SetVector(Feet, new Vector4(p.x,p.y,p.z,1/h));
            props.SetVector(Phase, new Vector4(t,1,pull,impact));
            for (int i=0; i<3; i++)
            {
                var piece = shields[i];
                piece.enabled = t < 1.37f && range < 65;
                if (!piece.enabled) continue;
                var rotation = Quaternion.Euler(0,heading+120*i-21+54*t+13*pull,0);
                var radial = rotation*forward;
                float radius = .68f+.079f*form+.055f*Sin(PI*pull)-.7f*pull;
                var center = p+h*(radial*radius+up*(.34f+.225f*form+.023f*Sin(4*t+i*2)));
                piece.transform.SetPositionAndRotation(center,rotation*Quaternion.Euler(-16+12*form-11*pull,0,0));
                piece.transform.localScale = one*h*(.56f+.19f*form-.21f*pull);
                piece.SetPropertyBlock(props);
                fx.Glow(center,.46f*h,Density.Cold,.13f*form+impact*.24f);
                for (int j=-1;j<=1;j++)
                {
                    var at = center + h*(rotation*right*(j*.155f)-radial*.061f-up*.147f);
                    fx.Plume(at,up*h*(.47f+.13f*Sin(j*5+i+5*t)),h*.088f,Density.Hoarfrost,t,.24f*form,i+j*.73f);
                }
            }

            if (t > 1.1f && range < 55 && refit) { surfaces.Fit(); refit = false; }
            props.SetVector(Phase, new Vector4(t,0,fade,impact));
            surfaces.Draw(range,props);
            if (range < 65)
            {
                fx.Project(p,h*(.48f+.4f*form),Surface.Rally,t,(.32f*form+impact)*fade);
                fx.Glow(p+up*h*.56f,h*.61f,Density.Cold,impact*.72f);
                if (t > 1.26f)
                    fx.Glow(p+up*h*.53f,h*.49f,Density.Heat,impact*.45f);
                Sparks(p,h,t);
            }
            fx.Finish();
        }

        void Sparks(Vector3 p, float h, float t)
        {
            for (int i=0; i<(fx.Distant ? 34 : 138); i++)
            {
                float k = Seed(i+12), a = i*2.4f;
                bool burst = i%2 == 0;
                float dt = t-(burst ? 1.3f+.15f*k : k*1.08f);
                float u = dt/(.32f+.53f*Seed(i+31));
                if (u <= 0 || u >= 1) continue;
                var dir = new Vector3(Cos(a),0,Sin(a));
                Vector3 v = dir*(.35f+.73f*Seed(i+5))+up*(.5f+.74f*k);
                Vector3 at = burst ? up*(.19f+.63f*Seed(i+13))+dt*(v-up*dt*1.38f)
                    : dir*(.76f-.31f*u*u)+up*(.1f+u*(.54f+.46f*Seed(i+63)));
                var c = burst ? new Color(3.2f,1.45f,.27f) : new Color(.38f,1.57f,3);
                c.a = Sin(PI*u);
                fx.Fleck(p+h*at,-h*.021f*(burst ? v-up*dt*2.76f : up-dir*u),h*(.004f+.006f*k),c);
            }
        }

        static float Seed(int i) => Repeat(Sin(i*127.1f+17.7f)*43758.54f,1);

        // Bowed, double-faced kite shields. Split the bevel normals so each plane catches light independently.
        static Mesh Forge()
        {
            var vertices = new List<Vector3>();
            var trim = new List<Vector2>();
            var triangles = new List<int>();
            Vector2[] outline = { new(0,.52f),new(.18f,.419f),new(.374f,.358f),new(.36f,.087f),
                new(.299f,-.146f),new(.19f,-.31f),new(0,-.535f),new(-.19f,-.31f),
                new(-.299f,-.146f),new(-.36f,.087f),new(-.374f,.358f),new(-.18f,.419f) };
            Vector2[] star = { new(0,.365f),new(.059f,.119f),new(.286f,.048f),new(.059f,-.017f),
                new(0,-.382f),new(-.059f,-.017f),new(-.286f,.048f),new(-.059f,.119f) };
            void Ring(Vector2[] shape, float r, float z, float rr, float zz, int side, float metal, float light=0, Vector2 center=default)
            {
                Vector3 Point(int i,float scale,float depth)
                {
                    var v = center + shape[i%shape.Length]*scale;
                    return new Vector3(v.x,v.y,side*depth-.64f*v.x*v.x-.19f*v.y*v.y);
                }
                for (int i=0;i<shape.Length;i++)
                {
                    int n=vertices.Count;
                    vertices.Add(Point(i,r,z)); vertices.Add(Point(i+1,r,z));
                    vertices.Add(Point(i,rr,zz)); vertices.Add(Point(i+1,rr,zz));
                    for (int j=0;j<4;j++) trim.Add(new Vector2(metal,light));
                    int a=side>0 ? n+2:n+1, b=side>0 ? n+1:n+2;
                    triangles.Add(n); triangles.Add(a); triangles.Add(b);
                    if (rr==0) continue;
                    triangles.Add(a); triangles.Add(n+3); triangles.Add(b);
                }
            }
            foreach (int s in new[]{1,-1})
            {
                Ring(outline,1,0,1,.035f,s,1,.15f);
                Ring(outline,1,.035f,.968f,.05f,s,1,1);
                Ring(outline,.968f,.05f,.925f,.065f,s,1);
                Ring(outline,.925f,.065f,.835f,.06f,s,.85f);
                Ring(outline,.835f,.06f,.802f,.028f,s,.5f);
                Ring(outline,.802f,.028f,.774f,.03f,s,1,.6f);
                Ring(outline,.774f,.03f,0,.063f,s,0);
                foreach (int j in new[]{0,2,4,6,8,10})
                {
                    var rivet = new Vector2[8];
                    for (int k=0; k<8; ++k)
                        rivet[k] = .019f*new Vector2(Sin(k*PI/4),Cos(k*PI/4));
                    Ring(rivet,1,.064f,.76f,.077f,s,2,0,outline[j]*.884f);
                    Ring(rivet,.76f,.077f,0,.081f,s,2,0,outline[j]*.884f);
                }
                Ring(star,1,.061f,.85f,.077f,s,2);
                Ring(star,.85f,.077f,0,.149f,s,2);
                Vector2[] gem = { new(0,.143f),new(.076f,.043f),new(0,-.079f),new(-.076f,.043f) };
                Ring(gem,1,.14f,.73f,.157f,s,2);
                Ring(gem,.73f,.157f,0,.179f,s,2,1);
            }
            var mesh = new Mesh { name="Northstar kite" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,trim);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
