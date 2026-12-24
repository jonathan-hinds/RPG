using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace RPGClone.Vfx
{
    // One pooled set per visible spell. All filaments, ballistic debris and cut
    // stones share one dynamic mesh. Only the density fields need separate draws.
    internal sealed partial class MageSpellRenderer : MonoBehaviour
    {
        static readonly Stack<MageSpellRenderer> spare = new();
        static readonly int Shape = Shader.PropertyToID("_Shape"), Flow = Shader.PropertyToID("_Flow");
        static Material volume, ground, solid;
        static Mesh cube;
        static Texture3D noise;

        readonly List<MeshRenderer> boxes = new();
        readonly List<Vector3> positions = new(1024);
        readonly List<Vector2> uv = new(1024);
        readonly List<Color> colors = new(1024);
        readonly List<int> indices = new(4096);
        Mesh mesh;
        MeshRenderer strands;
        MaterialPropertyBlock props;
        int used;
        public bool Distant { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPool() => spare.Clear();

        internal static bool SupportsFacets()
        {
            if (solid) return true;
            var shader = Resources.Load<Shader>("Mage/Spellwork");
            if (!shader || !shader.isSupported) return false;
            solid = new Material(shader);
            return true;
        }

        public static bool Supported()
        {
            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset pipeline ||
                !pipeline.supportsCameraDepthTexture || !SystemInfo.supports3DTextures) return false;
            if (volume && ground && solid) return true;
            Shader a = Resources.Load<Shader>("Mage/ElementalVolume");
            Shader b = Resources.Load<Shader>("Mage/Ground");
            if (!a || !b || !a.isSupported || !b.isSupported || !SupportsFacets()) return false;

            // Tileable, filtered vector noise. Never consume gameplay's random stream.
            const int size = 32;
            byte[] samples = new byte[size * size * size * 4];
            new System.Random(4919).NextBytes(samples);
            noise = new Texture3D(size, size, size, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "Mage turbulence" };
            noise.SetPixelData(samples, 0);
            noise.Apply(false, true);
            volume = new Material(a);
            ground = new Material(b);
            volume.SetTexture("_Field", noise);
            ground.SetTexture("_Field", noise);
            cube = new Mesh { name = "Mage density bounds" };
            cube.vertices = new Vector3[] {
                new(-1,-1,-1),new(1,-1,-1),new(1,1,-1),new(-1,1,-1),
                new(-1,-1,1),new(1,-1,1),new(1,1,1),new(-1,1,1) };
            cube.triangles = new[] { 0,2,1,0,3,2, 4,5,6,4,6,7, 0,4,7,0,7,3,
                1,2,6,1,6,5, 3,7,6,3,6,2, 0,1,5,0,5,4 };
            cube.UploadMeshData(true);
            return true;
        }

        public static MageSpellRenderer Acquire()
        {
            while (spare.TryPop(out var item))
            {
                if (!item) continue;
                item.gameObject.SetActive(true);
                return item;
            }
            var rig = new GameObject("Mage spell geometry").AddComponent<MageSpellRenderer>();
            rig.props = new MaterialPropertyBlock();
            rig.mesh = new Mesh { name = "Mage filaments and facets" };
            rig.mesh.MarkDynamic();
            rig.strands = rig.NewRenderer(rig.mesh);
            rig.strands.sharedMaterial = solid;
            return rig;
        }

        MeshRenderer NewRenderer(Mesh geometry)
        {
            var node = new GameObject(geometry.name);
            node.transform.SetParent(transform, false);
            node.AddComponent<MeshFilter>().sharedMesh = geometry;
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.allowOcclusionWhenDynamic = false;
            return renderer;
        }

        public void Recycle()
        {
            gameObject.SetActive(false);
            if (spare.Count < 16) spare.Push(this);
            else Destroy(gameObject);
        }

        void OnDestroy() { if (mesh) Destroy(mesh); }

        public void Begin(bool distant)
        {
            Distant = distant;
            used = 0;
            positions.Clear();
            colors.Clear();
            uv.Clear();
            indices.Clear();
        }

        public void Finish()
        {
            for (int i = used; i < boxes.Count; ++i) boxes[i].enabled = false;
            strands.enabled = positions.Count > 0;
            if (!strands.enabled) return;
            mesh.Clear(false);
            mesh.SetVertices(positions);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
        }

        void Box(Material mat, Vector3 center, Quaternion rotation, Vector3 extents, Vector4 shape, Vector4 flow)
        {
            if (!mat || shape.y < .005f || extents.sqrMagnitude < .0001f) return;
            if (used == boxes.Count) boxes.Add(NewRenderer(cube));
            var renderer = boxes[used++];
            renderer.enabled = true;
            if (renderer.sharedMaterial != mat) renderer.sharedMaterial = mat;
            renderer.transform.SetPositionAndRotation(center, rotation);
            renderer.transform.localScale = extents;
            props.SetVector(Shape, shape);
            props.SetVector(Flow, flow);
            renderer.SetPropertyBlock(props);
        }

        internal static Texture3D Turbulence => noise;

        public enum Density { Flame, Blast, Aether, Heat, Cold, Violet, Dust, Fury, Blood, Bronze, Compression, Wind, Spray, Momentum, Hoarfrost, Smoke }
        public void Plume(Vector3 origin, Vector3 axis, float width, Density mode, float time, float alpha, float seed = 0)
        {
            float length = axis.magnitude;
            if (length < .01f || width < .01f) return;
            bool glow = mode == Density.Heat || mode == Density.Cold || mode == Density.Violet;
            int samples = glow ? 6 : Distant ? 9 : mode == Density.Dust ? 12 : 18;
            Box(volume, origin + axis * .5f, Quaternion.FromToRotation(Vector3.up, axis / length),
                new Vector3(width, length * .5f, width), new Vector4(time, alpha, (int)mode, samples),
                new Vector4(seed, mode == Density.Blast ? 2.2f : 4.7f, mode == Density.Flame ? .84f : .47f, seed * .7f));
        }

        public void Glow(Vector3 center, float radius, Density mode, float alpha)
        {
            if (!Distant) Plume(center - Vector3.up * radius, Vector3.up * (radius * 2), radius, mode, 0, alpha);
        }

        public enum Surface { Cinders, Rime, Aim, Light, Rupture, Scuff, Bleed, Rally, Fault }
        public void Project(Vector3 center, float radius, Surface kind, float time, float alpha,
            float front = 1, float pulse = 0, bool valid = true)
        {
            Box(ground, center, Quaternion.identity, new Vector3(radius*1.12f, Max(.65f,radius*.52f), radius*1.12f),
                new Vector4(time, alpha, (int)kind, front), new Vector4(pulse,radius,valid ? 1 : 0,0));
        }

        void Vertex(Vector3 p, Color c, float h = 0, float facet = 0)
        {
            positions.Add(p);
            colors.Add(c);
            uv.Add(new Vector2(h,facet));
        }

        void Triangle(int a, int b, int c) { indices.Add(a); indices.Add(b); indices.Add(c); }

        // Triangular cross-section, independent of view direction.
        Vector3 side;
        public void Strand(Vector3 center, Vector3 tangent, float width, Color color, bool first)
        {
            tangent.Normalize();
            if (first) side = Abs(tangent.y) < .85f ? Vector3.up : Vector3.right;
            Vector3 cross = Vector3.Cross(tangent,side).normalized;
            side = Vector3.Cross(cross,tangent);
            int at = positions.Count;
            Vertex(center + width * side, color);
            Vertex(center + width * (.866f * cross - .5f * side), color);
            Vertex(center - width * (.866f * cross + .5f * side), color);
            if (first) return;
            for (int i=0;i<3;i++)
            {
                int j=at+i, k=at+(i+1)%3;
                Triangle(j-3,k-3,j);
                Triangle(k-3,k,j);
            }
        }

        public void Fleck(Vector3 p, Vector3 tail, float width, Color c)
        {
            Vector3 dir=tail.normalized;
            Vector3 x=Vector3.Cross(dir,Abs(dir.y)<.9f?Vector3.up:Vector3.right).normalized * width;
            Vector3 y=Vector3.Cross(dir,x);
            int i=positions.Count;
            Vertex(p+x,c); Vertex(p-x*.5f+y,c); Vertex(p-x*.5f-y,c);
            c.a*=.06f;
            Vertex(p+tail,c);
            Triangle(i,i+1,i+3); Triangle(i+1,i+2,i+3); Triangle(i+2,i,i+3);
        }

        // Three rails along a curved cutting edge. Each cross section has
        // a sharp lip, a raised bevel and an independently eroded inside edge.
        public void Bevel(Vector3 lip, Vector3 spine, Vector3 skirt, Color edge, Color body, float u, bool first)
        {
            int i = positions.Count;
            Vertex(lip, edge, u, -1);
            Vertex(spine, body, u, -1.17f);
            body.a = 0;
            Vertex(skirt, body, u, -2);
            if (first) return;
            Triangle(i-3,i,i-2); Triangle(i,i+1,i-2);
            Triangle(i-2,i+1,i-1); Triangle(i+1,i+2,i-1);
        }

        // Split, tumbling chunks of earth, with a fresh fracture on the top.
        public void Rubble(Vector3 p, Vector3 x, Vector3 y, Color stone)
        {
            Vector3 z = Vector3.Cross(x.normalized, y);
            int at = positions.Count;
            Vertex(p+x,stone,0,-3); Vertex(p+z,stone,0,-3);
            Vertex(p-x*.74f,stone,0,-3); Vertex(p-z*.81f,stone,0,-3);
            Vertex(p+y*.73f+x*.26f,stone,1,-3); Vertex(p-y*.86f,stone,0,-3);
            for (int j=0;j<4;j++)
            {
                int k = at+(j+1)%4;
                Triangle(at+j, k, at+4);
                Triangle(k, at+j, at+5);
            }
        }

        // Closed, tapered drops and flat fragments share the debris batch.
        // The longitudinal profile and the specular response differ by material.
        public void Fragment(Vector3 p, Vector3 axis, float width, Color tint, bool metal=false)
        {
            if (width < .001f) return;
            Vector3 d=axis.normalized;
            Vector3 x=Vector3.Cross(d,Abs(d.y)<.88f ? Vector3.up : Vector3.right).normalized*width;
            Vector3 y=Vector3.Cross(d,x)*(metal ? .33f : 1);
            int i=positions.Count;
            float material=metal ? -5 : -4;
            Vertex(p+axis*.49f,tint,1,material);
            Vertex(p-axis,tint,0,material);
            for(int j=0;j<5;j++)
            {
                float a=j*1.256637f;
                Vertex(p+x*Cos(a)+y*Sin(a),tint,.7f,material);
                int k=i+2+j, n=i+2+(j+1)%5;
                Triangle(i,k,n);
                Triangle(i+1,n,k);
            }
        }

        // Each ward panel has its own curved profile and a two-sided enamel surface.
        public void Panel(Vector3 left, Vector3 middle, Vector3 right, float height, float opacity, float time)
        {
            int i=positions.Count;
            Color tint=new(time, 0, 0, opacity);
            Vertex(left,tint,height,2);
            Vertex(middle,tint,height,2.5f);
            Vertex(right,tint,height,3);
            if (height <= 0) return;
            Triangle(i-3,i,i-2); Triangle(i,i+1,i-2);
            Triangle(i-2,i+1,i-1); Triangle(i+1,i+2,i-1);
        }

        public void Crystal(Vector3 root, Vector3 axis, float radius, Color tint, float phase)
        {
            if (radius < .002f) return;
            Vector3 dir = axis.normalized;
            Vector3 x = Vector3.Cross(dir,Abs(dir.y)<.9f?Vector3.up:Vector3.right).normalized;
            Vector3 y = Vector3.Cross(dir,x);
            int start=positions.Count;
            Vertex(root-axis*.16f,tint,0,1);
            Vertex(root+axis+x*radius*.48f,tint,1,1);
            for (int j=0;j<5;j++)
            {
                float a = j*1.256637f+phase;
                Vector3 facet = (x*Cos(a)+y*Sin(a)*.63f)*radius;
                Vertex(root+facet*.68f,tint,.1f,1);
                Vertex(root+axis*(.58f+.14f*Cos(2*a))+facet,tint,.69f,1);
                int m=start+2+j*2, n=start+2+(j+1)%5*2;
                Triangle(start,m,n); Triangle(m,m+1,n); Triangle(m+1,n+1,n); Triangle(m+1,start+1,n+1);
            }
        }
    }
}
