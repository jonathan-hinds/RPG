using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RPGClone.EditorTools;
using RPGClone.Water;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ClassicStudy
{
    public static partial class Atlas
    {
        // Regenerate our named mesh assets in place so existing references keep their GUIDs.
        private static Mesh SaveHighlandMesh(Mesh source)
        {
            string path = MMOWaterBuilder.Folder + source.name + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!saved)
            {
                AssetDatabase.CreateAsset(source,path);
                return source;
            }
            // Assign mesh streams explicitly. CopySerialized can leave stale GPU buffers
            // on an already-loaded mesh even though the saved vertex data has changed.
            saved.Clear(false);
            saved.vertices = source.vertices;
            if (source.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)) saved.uv = source.uv;
            if (source.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1)) saved.uv2 = source.uv2;
            if (source.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)) saved.colors = source.colors;
            saved.triangles = source.triangles;
            saved.bounds = source.bounds;
            saved.UploadMeshData(false);
            Object.DestroyImmediate(source);
            EditorUtility.SetDirty(saved);
            AssetDatabase.SaveAssetIfDirty(saved);
            return saved;
        }

        [MenuItem(Menu+"Apply highland water palette")]
        private static void WaterPalette()
        {
            // Muted teal against burnt orange, with straw reflected near the bank.
            foreach (string name in new[] { "Pool", "Basin", "Cascade" })
            {
                var material = MMOWaterBuilder.Material(name);
                bool falls = name == "Cascade";
                material.SetColor("_Deep",new Color(.085f,.282f,.313f));
                material.SetColor("_Shallows",falls ? new Color(.41f,.57f,.53f) : new Color(.24f,.458f,.42f));
                material.SetColor("_Bank",new Color(.47f,.468f,.322f));
                material.SetColor("_Sky",new Color(.65f,.675f,.633f));
                material.SetColor("_Foam",falls ? new Color(.838f,.825f,.745f) : new Color(.779f,.76f,.648f));
                material.SetFloat("_Inland",1f);
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }
        }

        [MenuItem(Menu+"Install highland ponds")]
        private static void InstallWater()
        {
            CheckScene();
            var scene = SceneManager.GetActiveScene();
            var terrain = All<Terrain>().Single();
            ground = terrain.terrainData;
            if (scene.isDirty || All<MMOWaterBody>().Any() || AssetDatabase.GetAssetPath(ground) != Folder+"Highland.asset")
                throw new InvalidOperationException("Expected the saved, dry Highlands.");
            VerifyStarterCover(terrain);
            var camera = All<Camera>().Single(c => c.name == "Main Camera");
            var hud = All<RectTransform>().Single(c => c.name == "HUD Canvas");
            MMOWaterBuilder.Prepare();
            WaterPalette();
            var plants = MMOWaterBuilder.Material("Reeds");
            if (!plants)
            {
                plants = new Material(AssetDatabase.LoadAssetAtPath<Shader>(MMOWaterBuilder.Folder+"Shore.shader"));
                AssetDatabase.CreateAsset(plants, MMOWaterBuilder.Folder+"Reeds.mat");
            }
            rock = AssetDatabase.LoadAssetAtPath<Material>(Folder+"Ochre shelf.mat");
            mesas = Enumerable.Range(0,6).Select(i=>AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"Shelf "+i+".asset")).ToArray();
            camera.gameObject.AddComponent<MMOWaterView>().hud = hud;
            var parent = new GameObject("10 Inland waters").transform;
            PopulatePonds(parent, terrain, plants);
            terrain.Flush();
            EditorUtility.SetDirty(ground);
            AssetDatabase.SaveAssetIfDirty(ground);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Water scene save failed.");
            Bake();
        }

        private static void PopulatePonds(Transform parent, Terrain terrain, Material plants)
        {
            int seed = 0;
            void Pond(string name, Vector3 pos, float yaw, float x, float z, float depth, float phase, float fall = 0, float source = 0, float width = 0)
            {
                var body = new GameObject(name).AddComponent<MMOWaterBody>();
                body.transform.SetParent(parent);
                body.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0));
                body.halfSize = new Vector2(x,z);
                body.phase = phase;
                seed++;
                Carve(body, depth);
                TrimBankCover(terrain,body);
                MMOWaterBuilder.Build(body,terrain,fall,source,width,SaveHighlandMesh);
                Banks(body, seed, fall, source, plants);
            }
            // The long axes follow the valleys. Each phase places the coves away from paths and spawns.
            Pond("Oathfire Spring", new Vector3(2113.8f,52,368.4f), 181.6f, 77.9f, 24.5f, 6.7f, 1.971f);
            Pond("Copperstep Falls", new Vector3(1579.3f,69,524.2f), -56.7f, 97.2f, 29.8f, 8.6f, 4.963f, 24, 46, 10);
            Pond("Reedmere", new Vector3(844,42,1236), -114, 108, 39.5f, 9.2f, 2.392f);
            Pond("Cloudbreak Falls", new Vector3(1680.5f,55,1627.4f), -35.1f, 121.6f, 34.4f, 10, 2.37f, 31, 54, 13);
        }

        private static void Carve(MMOWaterBody body, float depth)
        {
            var origin = body.transform.position;
            float Radius(Vector3 p) => body.Fraction(body.transform.InverseTransformPoint(p));
            float range = 1.64f*Mathf.Max(body.halfSize.x,body.halfSize.y);
            float grid = ground.heightmapScale.x;
            // Measure the bank in metres. A fixed fraction would cut far into the land at each tip.
            var rim = new Vector2[256];
            for (int k=0;k<rim.Length;k++)
            {
                float angle = k * Mathf.PI * 2 / rim.Length;
                var edge = body.transform.TransformVector(new Vector3(body.halfSize.x*Mathf.Cos(angle),0,
                    body.halfSize.y*Mathf.Sin(angle)) * body.Radius(angle));
                rim[k] = new Vector2(origin.x+edge.x,origin.z+edge.z);
            }
            float BankDistance(Vector2 point)
            {
                float best = float.PositiveInfinity;
                Vector2 a = rim[rim.Length-1];
                foreach (var b in rim)
                {
                    var v = b-a;
                    float u = Mathf.Clamp01(Vector2.Dot(point-a,v)/v.sqrMagnitude);
                    best = Mathf.Min(best,(point-a-u*v).sqrMagnitude);
                    a = b;
                }
                return Mathf.Sqrt(best);
            }
            int x0 = Mathf.FloorToInt((origin.x-range)/grid), z0 = Mathf.FloorToInt((origin.z-range)/grid);
            int n = Mathf.CeilToInt(2*range/grid)+2;
            var heights = ground.GetHeights(x0,z0,n,n);
            for (int j=0; j<n; j++)
            for (int i=0; i<n; i++)
            {
                float r = Radius(new Vector3((x0+i)*grid,0,(z0+j)*grid));
                if (r >= 1.65f) continue;
                float blend = 0;
                if (r > 1)
                {
                    float distance = BankDistance(new Vector2((x0+i)*grid,(z0+j)*grid));
                    // Blend farther up steep rock faces, with a shorter transition on walkable banks.
                    float width = Mathf.Lerp(8,19,Mathf.InverseLerp(12,35,heights[j,i]*ground.size.y-origin.y));
                    if (distance >= width) continue;
                    blend = Mathf.SmoothStep(0,1,(distance-1.5f)/(width-1.5f));
                    if (heights[j,i]*ground.size.y < origin.y)
                        blend *= Mathf.SmoothStep(0,1,(r-1.06f)/.06f);
                }
                float bowl = depth * Mathf.Pow(Mathf.Max(0,1-r*r),1.38f);
                float bank = (r-1)*depth*.56f;
                float target = origin.y + (r < 1 ? -.76f*bowl + .24f*depth*(r*r-1) : bank);
                heights[j,i] = Mathf.Lerp(target/ground.size.y, heights[j,i], blend);
            }
            ground.SetHeights(x0,z0,heights);
        }

        // Only clear unsuitable cells from the zone's original painted cover. Check the
        // scattered positions as well as cell centres, as in PaintStarterCover.
        private static void TrimBankCover(Terrain terrain, MMOWaterBody body)
        {
            var data = terrain.terrainData;
            var origin = body.transform.position;
            float limit = terrain.GetComponent<RPGClone.World.Foliage.MMOTerrainDetailSlopeFilter>().MaximumAllowedSlopeDegrees;
            float step = data.size.x/data.detailWidth;
            float range = Mathf.Max(body.halfSize.x,body.halfSize.y)*1.2f+24;
            int x0 = Mathf.FloorToInt((origin.x-range)/step), z0 = Mathf.FloorToInt((origin.z-range)/step);
            int n = Mathf.CeilToInt(2*range/step)+2;
            int patch = data.detailResolutionPerPatch;
            bool Unsuitable(float x,float z) =>
                body.Fraction(body.transform.InverseTransformPoint(new Vector3(x,0,z))) < 1.055f ||
                data.GetSteepness(x/data.size.x,z/data.size.z) > limit;
            var densities = new[]{1f,terrain.detailObjectDensity};
            for (int layer=0;layer<data.detailPrototypes.Length;layer++)
            {
                var cells = data.GetDetailLayer(x0,z0,n,n,layer);
                for (int j=0;j<n;j++)
                for (int i=0;i<n;i++)
                    if (Unsuitable((x0+i+.5f)*step,(z0+j+.5f)*step)) cells[j,i]=0;
                data.SetDetailLayer(x0,z0,layer,cells);
                for (int pass=0;pass<4;pass++)
                {
                    bool changed = false;
                    for (int z=z0/patch;z<=(z0+n-1)/patch;z++)
                    for (int x=x0/patch;x<=(x0+n-1)/patch;x++)
                    foreach (float density in densities)
                    foreach (var v in data.ComputeDetailInstanceTransforms(x,z,layer,density,out _))
                    {
                        int i = Mathf.FloorToInt(v.posX/step)-x0, j = Mathf.FloorToInt(v.posZ/step)-z0;
                        if (i<0 || j<0 || i>=n || j>=n || cells[j,i]==0 || !Unsuitable(v.posX,v.posZ)) continue;
                        cells[j,i]=0;
                        changed=true;
                    }
                    if (!changed) break;
                    data.SetDetailLayer(x0,z0,layer,cells);
                }
            }
        }

        private static void Banks(MMOWaterBody body, int seed, float fall, float source, Material plants)
        {
            var rng = new System.Random(135*seed);
            float R() => (float)rng.NextDouble();
            var root = body.transform;
            Vector3 Rim(float a, float r)
            {
                float radius = r*body.Radius(a);
                return new Vector3(body.halfSize.x*Mathf.Cos(a),0,body.halfSize.y*Mathf.Sin(a))*radius;
            }
            Vector3 Soil(Vector3 p)
            {
                Vector3 v = root.TransformPoint(p);
                return root.InverseTransformPoint(Ground(v.x,v.z));
            }
            void Stone(Vector3 p, float x, float y, float z, float yaw)
            {
                var go = new GameObject("Ochre ledge",typeof(MeshFilter),typeof(MeshRenderer));
                go.transform.SetParent(root,false);
                go.transform.localPosition = p;
                go.transform.localRotation = Quaternion.Euler(0,yaw,0);
                go.transform.localScale = new Vector3(x,y,z);
                var mesh = mesas[rng.Next(6)];
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterial = rock;
                if (x>1.25f) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            if (fall>0)
            {
                float offset = source - (seed == 2 ? 42 : 43);
                Stone(new Vector3(0,0,34+offset),14,fall-.3f,16,0);
                Stone(new Vector3(-10,0,29+offset),8,fall*1.09f,11,-17);
                Stone(new Vector3(11,0,30+offset),8,fall*.87f,13,13);
                Stone(new Vector3(-9,0,21+offset),5,fall*.40f,6,-33);
                Stone(new Vector3(8,0,22+offset),5,fall*.25f,7,15);
            }
            for (int cluster=0;cluster<13;cluster++)
            {
                float a = cluster*.4833f + seed*.47f;
                Vector3 p = Rim(a,1.04f);
                if (fall>0 && p.z>12 && Mathf.Abs(p.x)<14) continue;
                for (int i=0;i<5;i++)
                {
                    float s = (i==0 ? 2.2f : 1.15f)*(.46f+R());
                    var pos = Soil(p+new Vector3(R()-.5f,0,R()-.5f)*5);
                    Stone(pos-Vector3.up*s*.1f,s,s*(.45f+.38f*R()),s*.85f,R()*360);
                }
            }
            // Full-size bank trees use the same ScenicTrees.tsv layout as the other groves.
            var verts = new List<Vector3>();
            var colors = new List<Color>();
            var tris = new List<int>();
            void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color, bool blade = false)
            {
                int k=verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                colors.Add(new Color(color.r*.45f,color.g*.45f,color.b*.45f,0));
                colors.Add(new Color(color.r,color.g,color.b,blade?1:0));
                colors.Add(new Color(color.r*.84f,color.g*.84f,color.b*.84f,0));
                tris.Add(k); tris.Add(k+1); tris.Add(k+2);
            }
            Vector3 Dir(float a) => new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            for (int group=0;group<35;group++)
            {
                float a = (group+R())*Mathf.PI*2/35;
                var p = Rim(a,.985f);
                if (fall>0 && p.z>11 && Mathf.Abs(p.x)<14) continue;
                for (int j=0;j<54;j++)
                {
                    var v = Soil(p + Dir(R()*6.28f)*R()*1.68f)-Vector3.up*.12f;
                    var side = Dir(R()*6.28f)*.076f;
                    var tip = v+Vector3.up*(.7f+R()*1.15f)+Dir(R()*6.28f)*R()*.6f;
                    Triangle(v-side,tip,v+side,Color.Lerp(new Color(.075f,.078f,.021f),new Color(.348f,.184f,.041f),R()),true);
                }
                for (int j=0;j<6;j++)
                {
                    var v = Rim(a+R()*.18f,.68f+R()*.205f)+Vector3.up*(.067f+R()*.034f);
                    float s = .18f+R()*.36f;
                    for (int k=0;k<10;k++)
                    {
                        Triangle(v,v+Dir(.58f*k)*s,v+Dir(.58f*(k+1))*s,new Color(.115f,.15f,.044f));
                        if (j==0) Triangle(v+Dir(.62f*k)*.12f,v+Dir(.62f*k)*.21f+Vector3.up*.18f,v+Dir(.62f*(k+1))*.12f,new Color(.72f,.442f,.138f));
                    }
                }
            }
            var mesh = new Mesh { name=body.name+" reeds",vertices=verts.ToArray(),colors=colors.ToArray(),triangles=tris.ToArray() };
            mesh.RecalculateBounds();
            mesh = SaveHighlandMesh(mesh);
            var reeds = new GameObject("Rushes and lilies",typeof(MeshFilter),typeof(MeshRenderer));
            reeds.transform.SetParent(root,false);
            reeds.GetComponent<MeshFilter>().sharedMesh = mesh;
            reeds.GetComponent<MeshRenderer>().sharedMaterial = plants;
        }
    }
}
