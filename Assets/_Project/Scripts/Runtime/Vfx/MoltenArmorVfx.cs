using System.Collections.Generic;
using RPGClone.Player;
using UnityEngine;
using static RPGClone.Vfx.MageSpellRenderer;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace RPGClone.Vfx
{
    // A one-shot on confirmed application. Keep copies outside the avatar so
    // equipment rebuilds and remote avatar cloning never pick up the hot layer.
    public sealed class MoltenArmorVfx : MonoBehaviour
    {
        const float Lifetime = 1.58f;
        static Mesh shieldMesh;
        static Material lava;
        static readonly int Feet = Shader.PropertyToID("_Feet"), Forge = Shader.PropertyToID("_Forge");
        ArmorSurface surfaces;
        MaterialPropertyBlock props;
        Transform owner;
        MMOPlayerEquipmentVisuals gear;
        MageSpellRenderer fx;
        MeshRenderer shield;
        float start, height;
        bool refit;

        public static void Play(Transform caster)
        {
            if (!caster || !Supported()) return;
            var ward = new GameObject("Molten Armor").AddComponent<MoltenArmorVfx>();
            ward.Initialize(caster);
        }

        void Initialize(Transform caster)
        {
            owner = caster;
            start = Time.time;
            props = new MaterialPropertyBlock();
            fx = Acquire();
            if (!lava)
            {
                var shader = Resources.Load<Shader>("Mage/MoltenArmor");
                if (!shader || !shader.isSupported) return;
                lava = new Material(shader);
                lava.SetTexture("_Field", Turbulence);
            }
            if (!shieldMesh) shieldMesh = ForgeShield();
            surfaces = new ArmorSurface(transform, owner, lava);
            shield = (MeshRenderer)surfaces.SurfaceCopy(shieldMesh, null);
            shield.enabled = false;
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
            float range = view ? Distance(p, view.transform.position) : 0;
            if (height == 0)
            {
                var body = owner.GetComponent<CharacterController>();
                height = body ? body.height * Abs(owner.lossyScale.y) : 2f;
            }
            float h = height;
            fx.Begin(range > 22);
            if (refit && range < 55) { surfaces.Fit(); refit = false; }
            props.SetVector(Feet, new Vector4(p.x,p.y,p.z,1/h));
            props.SetVector(Forge, new Vector4(t,0,0,0));
            surfaces.Draw(range, props);

            float lift = SmoothStep(0,1,t/.16f);
            Vector3 crest = p + up*h*(1.21f+.081f*lift+.055f*t);
            Quaternion facing = view ? view.transform.rotation : owner.rotation;
            if (shield)
            {
                shield.enabled = t < 1.02f && range < 65;
                shield.transform.SetPositionAndRotation(crest, facing*Quaternion.Euler(0,18-33*t,0));
                shield.transform.localScale = one*h*(.5f+.116f*lift);
                props.SetVector(Forge, new Vector4(t,1,0,0));
                shield.SetPropertyBlock(props);
            }
            if (range < 65) Embers(p,crest,facing,t,h);
            fx.Finish();
        }

        void Embers(Vector3 p, Vector3 crest, Quaternion facing, float t, float h)
        {
            float heat = SmoothStep(1,0,t/1.34f);
            float burst = SmoothStep(1,0,t/.47f);
            float flare = SmoothStep(1,0,Max(0,t-.35f)/.49f);
            fx.Glow(crest,h*.56f,Density.Heat,flare*.38f);
            fx.Glow(p+up*h*Min(t*2,.74f),h*.64f,Density.Heat,heat*.46f);
            fx.Project(p,h*(.45f+.32f*(1-burst)),Surface.Light,t,heat*.89f);
            for (int i=0;i<(fx.Distant ? 3 : 9);i++)
            {
                float k = Seed(i+31);
                Vector3 dir = new(Cos(i*2.4f),0,Sin(i*2.4f));
                var at = p + h*(dir*(.13f+.11f*k)+up*(t*(.28f+.38f*k)-.09f));
                fx.Plume(at, (up*(.27f+.21f*k)+dir*.074f)*h, h*.155f,Density.Flame,t*.78f,heat*.53f,k);
                if (i<5)
                {
                    var lip = crest + facing*new Vector3((i-2)*.107f,.16f+Abs(i-2)*.025f,.02f)*h;
                    fx.Plume(lip, up*h*(.12f+.19f*k),h*.105f,Density.Flame,t*.84f,flare*.95f,k);
                }
            }
            for (int i=0;i<(fx.Distant ? 28 : 116);i++)
            {
                float k = Seed(i+11), a = i*2.4f;
                bool high = i%3 == 0;
                float age = t - (high ? .24f+.41f*k : .92f*k);
                float u = age/(.28f+.37f*Seed(i+72));
                if (u <= 0 || u >= 1) continue;
                Vector3 dir = new(Cos(a),0,Sin(a));
                Vector3 at = high ? crest+facing*new Vector3(.21f*Cos(a),.24f*Sin(a),0)*h :
                    p+h*(dir*(.12f+.11f*k)+up*Seed(i+8)*Min(1,k*1.85f));
                Vector3 v = dir*(.14f+.65f*Seed(i+19)) + up*(.45f+1.05f*Seed(i+9));
                at += h*age*(v-up*age*.86f);
                fx.Fleck(at, -h*.021f*(v-up*age*1.72f),h*(.003f+.006f*k),
                    new Color(3.1f,.25f+.76f*k,.018f,Sin(PI*u)));
            }
        }

        static float Seed(int i) => Repeat(Sin(i*127.1f+17.7f)*43758.54f,1);

        // Successive rings form a bowed face with a raised, double-bevelled rim.
        static Mesh ForgeShield()
        {
            Vector2[] edge = { new(0,.5f),new(.17f,.398f),new(.325f,.36f),new(.427f,.405f),
                new(.397f,.128f),new(.351f,-.094f),new(.26f,-.264f),new(.112f,-.419f),new(0,-.524f) };
            var ring = new List<Vector2>(edge);
            for (int i=edge.Length-2;i>0;i--) ring.Add(new Vector2(-edge[i].x,edge[i].y));
            var vertices = new List<Vector3>();
            var trim = new List<Vector2>();
            var triangles = new List<int>();
            void Band(float radius,float z,float fire,float bronze)
            {
                int s = vertices.Count, n = ring.Count;
                for (int i=0;i<n;i++)
                {
                    var v = ring[i]*radius;
                    vertices.Add(new Vector3(v.x,v.y,z+.48f*v.x*v.x+.16f*v.y*v.y));
                    trim.Add(new Vector2(fire,bronze));
                    if (s==0) continue;
                    int a=s+i, b=s+(i+1)%n;
                    triangles.Add(a-n); triangles.Add(b-n); triangles.Add(a);
                    triangles.Add(a); triangles.Add(b-n); triangles.Add(b);
                }
            }
            Band(1,.061f,0,0);
            Band(1,0,.75f,1);
            Band(.957f,-.034f,1,1);
            Band(.91f,-.042f,.02f,.72f);
            Band(.85f,-.031f,0,.15f);
            Band(.81f,-.024f,.81f,1);
            Band(.785f,-.012f,0,0);
            Band(.52f,-.053f,0,0);
            Band(0,-.092f,0,0);
            var mesh = new Mesh { name="Forged ward" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,trim);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
