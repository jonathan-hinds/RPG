using System.Collections.Generic;
using RPGClone.World;
using UnityEditor;
using UnityEngine;

namespace RPGClone.Authoring
{
    // UV0 carries the painted carvings. UV1 is the unique Local Meshy bake for each prop.
    public sealed class MMOGraveyardBuilder
    {
        private const string Path = "Assets/Resources/RPGClone/Graveyards.asset";
        private const string Textures = "Assets/_Project/Rendering/Graveyard/";
        private readonly List<Vector3> vertices = new();
        private readonly List<int> triangles = new();
        private readonly List<Color> paint = new();
        private readonly List<Vector2> details = new();
        private enum Design { Arch, Spire, Tablet, Pillar, Rail }
        private Design design;
        private enum Finish { Rock, Slate, Iron, Brass, Ember, Oak }

        [MenuItem("Tools/Razorcrag/Rebuild graveyard art")]
        public static void Build()
        {
            var art = AssetDatabase.LoadAssetAtPath<MMOGraveyardArt>(Path);
            if (!art)
            {
                art = ScriptableObject.CreateInstance<MMOGraveyardArt>();
                AssetDatabase.CreateAsset(art, Path);
            }
            art.death = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Player/Animations/Clips/CharacterTest_Death.anim");
            art.spirit = Shader.Find("RPG Clone/Returning Spirit");
            if (!art.stone) art.stone = Material("RPG Clone/Highlands Graveyard", art);
            if (!art.veil) art.veil = Material("Hidden/RPG Clone/Spirit Veil", art);
            Texture2D Map(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(Textures+file)
                ?? throw new System.InvalidOperationException("Missing graveyard texture " + file);
            art.stone.SetTexture("_Paint", Map("PaintedDetails.png"));
            art.stone.SetTexture("_Bake", Map("LocalMeshy.png"));
            EditorUtility.SetDirty(art.stone);
            var b = new MMOGraveyardBuilder();
            b.Grave(Design.Arch); art.arch = b.Bake(art, art.arch, "Sunken arch", 0,0,1024);
            b.Grave(Design.Spire); art.spire = b.Bake(art, art.spire, "Ancestor stone", 0,1024,1024);
            b.Grave(Design.Tablet); art.tablet = b.Bake(art, art.tablet, "Broken tablet", 1024,1024,512);
            b.Fence(); art.rail = b.Bake(art, art.rail, "Palisade", 1024,0,1024);
            b.Gate(); art.pillar = b.Bake(art, art.pillar, "Lantern pillar", 1536,1024,512);
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssetIfDirty(art);
        }

        private static Material Material(string shader, MMOGraveyardArt art)
        {
            var mat = new Material(Shader.Find(shader)) { name = shader };
            AssetDatabase.AddObjectToAsset(mat, art);
            return mat;
        }

        private Mesh Bake(MMOGraveyardArt art, Mesh mesh, string name, int x, int y, int width)
        {
            if (!mesh)
            {
                mesh = new Mesh { name = name };
                AssetDatabase.AddObjectToAsset(mesh, art);
            }
            if (mesh.vertexCount > 0 && (!System.Linq.Enumerable.SequenceEqual(vertices, mesh.vertices) ||
                !System.Linq.Enumerable.SequenceEqual(triangles, mesh.triangles)))
                throw new System.InvalidOperationException("Geometry changed. Re-bake the graveyard textures first.");
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(paint);
            mesh.SetUVs(0,details);
            details.Clear();
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            // Match the per-face unwrap used to texture the original models in Local Meshy.
            UnwrapParam.SetDefaults(out var settings);
            settings.packMargin = .012f;
            var corners = Unwrapping.GeneratePerTriangleUV(mesh, settings);
            var uv = new Vector2[vertices.Count];
            for (int i = 0; i < triangles.Count; i++)
                uv[triangles[i]] = (new Vector2(x,y) + corners[i]*width)/2048f;
            mesh.uv2 = uv;
            EditorUtility.SetDirty(mesh);
            vertices.Clear(); paint.Clear(); triangles.Clear();
            return mesh;
        }

        private void Face(Color c, params Vector3[] corners)
        {
            int start = vertices.Count;
            vertices.AddRange(corners);
            for (int i=0; i<corners.Length; i++) paint.Add(c);
            for (int i=2; i<corners.Length; i++) triangles.AddRange(new[]{start,start+i-1,start+i});
        }

        // Extrude a counterclockwise outline, cutting a highlight bevel into both rims.
        private void Slab(Vector3 center, Finish color, float depth, float cut, params Vector2[] outline)
        {
            Vector3 P(int i, int side, bool rim)
            {
                Vector2 p = outline[i%outline.Length] * (rim ? 1-cut : 1);
                return center + new Vector3(p.x,p.y, side * depth * (rim ? .5f : .35f));
            }
            var min = outline[0];
            var max = min;
            foreach (var p in outline)
            {
                min = Vector2.Min(min,p);
                max = Vector2.Max(max,p);
            }
            int start = vertices.Count;
            // Preserve readable edge highlights at the game's low render resolution.
            float value = color == Finish.Iron ? .78f : color == Finish.Slate ? .86f : .96f;
            float channel = color == Finish.Oak ? 0 : color == Finish.Ember ? 1 : .5f;
            Color baseTint = new(value,value,value,channel);
            Color edge = new(1,1,1,channel);
            for (int i=0;i<outline.Length;i++)
            {
                Face(baseTint,P(i,-1,false),P(i+1,-1,false),P(i+1,1,false),P(i,1,false));
                foreach (var s in new[]{-1,1})
                {
                    int a = s == 1 ? i : i+1, b = s == 1 ? i+1 : i;
                    Face(edge,P(a,s,false),P(b,s,false),P(b,s,true),P(a,s,true));
                    Face(baseTint,center+Vector3.forward*(s*depth*.5f),P(a,s,true),P(b,s,true));
                }
            }

            for (int i=start; i<vertices.Count; )
            {
                // The side and both bevels are quads. The two end caps are triangles.
                int face = (i-start)%18;
                int count = face == 8 || face == 15 ? 3 : 4;
                Vector3 normal = Vector3.Cross(vertices[i+1]-vertices[i],vertices[i+2]-vertices[i]).normalized;
                for (int j=0; j<count; ++j)
                    details.Add(Detail(vertices[i++], normal, center, max-min, depth, color));
            }
        }

        private Vector2 Detail(Vector3 p, Vector3 n, Vector3 center, Vector2 size, float depth, Finish color)
        {
            // Tile coordinates run from the lower left, inset to keep mipmaps off the joins.
            Vector2 Tile(int col, int row, float u, float v) =>
                new(.5f*col+.008f+.484f*Mathf.Clamp01(u),.5f*row+.008f+.484f*Mathf.Clamp01(v));
            Vector3 q = p - center;
            bool side = Mathf.Abs(n.x) > .7f, flat = Mathf.Abs(n.y) > .7f;
            float x = .5f + q.x/size.x;
            float y = .5f + q.y/size.y;
            float z = .5f + q.z/depth;
            float u = side ? z : x;
            float v = flat ? z : y;
            if (color == Finish.Oak)
                return size.x > size.y ? Tile(0,0,u,(center.y>.5f?.54f:.1f)+v*.30f)
                    : Tile(0,0,1-v,.23f+u*.39f);
            if (color == Finish.Brass)
            {
                if (size.y > .25f) return Tile(1,0,.404f+.192f*u,.006f+.181f*v);
                return Tile(1,0,size.x < .35f ? .37f+.26f*u : u,.855f+.132f*v);
            }
            if (color == Finish.Ember)
                return Tile(0,1,.443f+u*.123f,.673f+v*.146f);
            // Continue the face carving over the three narrow relief strips.
            if (color == Finish.Iron && size.y < .04f && size.x > .18f)
                return Carving(p, .5f+p.x/(design == Design.Spire ? .86f : design == Design.Arch ? .92f : .95f));
            if (color == Finish.Iron)
            {
                float offset = Mathf.Repeat(center.x*.84f,.62f);
                if (size.y > .5f) return Tile(1,0,.08f+offset+.09f*u,.22f+.593f*v);
                if (design == Design.Rail && size.y > .3f)
                    return Tile(1,0,.06f+offset+u*.235f,.45f+.366f*v);
                return Tile(1,0,.09f+u*.76f,.23f+.57f*v);
            }

            Vector2 Carving(Vector3 point, float across)
            {
                if (design == Design.Spire) return Tile(1,1,across,(point.y-.4f)/1.12f);
                if (design == Design.Pillar) return Tile(1,1,across,y);
                return Tile(0,1,across,(point.y-(design == Design.Arch?.25f:.22f))/(design == Design.Arch?1.01f:.8f));
            }
            if (size.y>.63f)
            {
                if (side || flat) return Tile(0,1,.015f+.16f*u,v);
                return Carving(p,x);
            }
            if (design == Design.Tablet && color == Finish.Slate && center.z > 0)
                return Tile(1,0,.18f+.23f*u,.34f+.3f*v);
            // Pick different uncarved bands for the footing and upper courses.
            if (center.y < .14f)
            {
                if (design == Design.Spire) return Tile(0,1,.94f-.78f*u,.026f+.196f*v);
                if (design == Design.Tablet) return Tile(1,1,.16f+.62f*u,.014f+.165f*v);
                return Tile(0,1,.04f+.9f*u,.024f+.205f*v);
            }
            if (center.y > .32f) return Tile(1,1,.11f+.67f*u,.884f+.115f*v);
            return Tile(1,1,.91f-.71f*u,.008f+.126f*v);
        }

        private void Block(float x,float y,float z,float w,float h,float d,Finish c)
        {
            w*=.5f; h*=.5f;
            Slab(new(x,y,z),c,d,.09f,new(-w,-h),new(w,-h),new(w,h),new(-w,h));
        }

        private void Jewel(float x,float y,float z,float w,float h,float d,Finish c) =>
            Slab(new(x,y,z),c,d,.28f,new(0,-h),new(w,0),new(0,h),new(-w,0));

        private void Grave(Design shape)
        {
            design = shape;
            Block(0,.06f,0,1.23f,.33f,.72f,Finish.Slate);
            Block(0,.229f,0,1.11f,.14f,.59f,Finish.Rock);
            if (shape == Design.Arch)
                Slab(new(0,.78f,0),Finish.Rock,.34f,.09f,new(-.42f,-.55f),new(.42f,-.55f),new(.46f,.21f),
                    new(.38f,.42f),new(.19f,.56f),new(-.1f,.59f),new(-.32f,.49f),new(-.46f,.29f));
            if (shape == Design.Spire)
            {
                Slab(new(0,1,0),Finish.Slate,.42f,.1f,new(-.43f,-.8f),new(.43f,-.8f),new(.33f,.65f),new(0,1.05f),new(-.33f,.65f));
                Block(0,1.48f,0,.82f,.14f,.52f,Finish.Brass);
                Block(0,.39f,0,.97f,.16f,.53f,Finish.Rock);
                Jewel(0,1.72f,.213f,.114f,.16f,.06f,Finish.Ember);
            }
            if (shape == Design.Tablet)
                Slab(new(0,.68f,0),Finish.Rock,.34f,.11f,new(-.43f,-.46f),new(.43f,-.46f),new(.51f,.14f),
                    new(.22f,.42f),new(-.44f,.49f));
            float y=shape == Design.Spire?1.14f:shape == Design.Tablet?.81f:1.01f;
            float z=shape == Design.Spire?.22f:.18f;
            Jewel(0,y,z,.206f,.244f,.06f,Finish.Iron);
            Jewel(0,y,z+.035f,.145f,.182f,.042f,Finish.Brass);
            Jewel(0,y,z+.059f,.07f,.122f,.034f,shape == Design.Tablet?Finish.Slate:Finish.Ember);
            for (int i=0;i<3;i++)
                Block(0,y-.28f-i*.076f,z,.41f-i*.075f,.033f,.032f,Finish.Iron);
        }

        private void Fence()
        {
            design = Design.Rail;
            foreach(float y in new[]{.32f,.76f}) Block(0,y,0,2.52f,.126f,.14f,Finish.Oak);
            for (int i=-3;i<=3;i++)
            {
                float x=i*.36f, h=1.02f+.072f*Mathf.Cos(i*2.1f);
                Block(x,h*.52f,.075f,.071f,h,.077f,Finish.Iron);
                Jewel(x,h,.075f,.099f,.192f,.11f,Finish.Iron);
                Block(x,.888f,.075f,.115f,.063f,.115f,Finish.Brass);
            }
            Block(-1.26f,.494f,0,.225f,1.25f,.22f,Finish.Oak);
            Block(-1.26f,1.04f,0,.279f,.14f,.27f,Finish.Iron);
            Jewel(-1.26f,1.18f,0,.144f,.23f,.235f,Finish.Brass);
        }

        private void Gate()
        {
            design = Design.Pillar;
            Block(0,.099f,0,.79f,.395f,.78f,Finish.Slate);
            Block(0,.83f,0,.55f,1.31f,.55f,Finish.Rock);
            Block(0,.4f,0,.66f,.135f,.66f,Finish.Slate);
            Block(0,1.36f,0,.74f,.185f,.74f,Finish.Slate);
            Block(0,1.5f,0,.6f,.12f,.6f,Finish.Brass);
            Block(0,1.79f,0,.36f,.5f,.36f,Finish.Ember);
            foreach(float x in new[]{-.2f,.2f})
                foreach(float z in new[]{-.2f,.2f}) Block(x,1.79f,z,.067f,.55f,.07f,Finish.Iron);
            Block(0,2.07f,0,.62f,.13f,.62f,Finish.Iron);
            Jewel(0,2.17f,0,.22f,.31f,.38f,Finish.Brass);
        }
    }
}
