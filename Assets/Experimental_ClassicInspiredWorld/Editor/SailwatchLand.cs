using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

namespace ClassicStudy
{
    public static partial class Sailwatch
    {
        const string Art = "Assets/Experimental_ClassicInspiredWorld/";
        const string Banks = "Sailwatch embankments and yards";
        const int Pixels = 2048;
        const int West = 1824, South = 2196;

        static byte[] ExchangeData()
        {
            var bytes = File.ReadAllBytes(Work+"Exchange.rgba");
            if (bytes.Length != Pixels*Pixels*4) throw new InvalidDataException("Run ArtSource/Sailwatch/Exchange.py");
            return bytes;
        }

        [MenuItem("Tools/Classic Study/Sailwatch/Import ground")]
        static void ImportExchange()
        {
            Start();
            var mat = terrain.materialTemplate;
            if (AssetDatabase.GetAssetPath(mat) != Art+"Highland.mat" || !mat.HasProperty("_SailwatchArea"))
                throw new InvalidOperationException("Expected the Highlands terrain shader.");
            const string path = Art+"Sailwatch ground.png";
            var marks=ExchangeData();
            var tex = new Texture2D(Pixels,Pixels,TextureFormat.RGBA32,false,true);
            try
            {
                tex.LoadRawTextureData(marks);
                tex.Apply();
                File.WriteAllBytes(path,tex.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(tex); }
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.sRGBTexture = false;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.alphaIsTransparency = false;
            imp.SaveAndReimport();
            mat.SetTexture("_SailwatchMap",Read<Texture2D>(path));
            mat.SetVector("_SailwatchArea",new Vector4(West,South,1f/256,1));
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            Existing();
            if (town.Find(Banks))
            {
                Land(terrain.terrainData,marks,false);
                SweepInteriors(terrain.terrainData,marks);
                AssetDatabase.SaveAssetIfDirty(terrain.terrainData);
            }
            terrain.Flush();
        }

        static float Ease(float a,float b,float v) => SmoothStep(0,1,InverseLerp(a,b,v));

        // Long shoulders outside the curtain. Keep the saddles at the four roads.
        // Interior spurs back the blind walls, away from stairs and residents.
        static readonly (float x,float z,float rx,float rz,float yaw,float rise)[] Spurs =
        {
            (1850,2378,21,29,23,5.5f), (1844,2359,10,18,16,2.5f),
            (1886,2408,40,13,-5,3.5f), (1921,2407,18,10,-3,1.9f),
            (1935,2399,8,8,0,1.65f), (1966,2409,14,10,0,2.2f),
            (2016,2399,39,16,35,4.8f), (2056,2370,29,16,39,5.8f),
            (2062,2352,12,11,0,2.7f), (2029,2369,13,10,27,1.8f),
            (2044,2307,17,9,-33,2.45f), (2056,2307,16,11,-30,2.65f),
            (2004,2239,24,12,2,3.6f), (1984,2240,24,8,5,1.2f),
            (1951,2246,17,9,8,1.8f), (1942,2250,11,6,8,1.12f),
            (1910,2261,17,9,35,1.55f), (1892,2271,12,8,-20,1.9f),
            (1866,2262,23,12,-12,3.8f), (1847,2285,16,37,12,5.6f),
            (1849,2319,13,15,0,2.85f), (1856,2321,12,8,36,1.05f),
            (1897,2326,9,6,-10,.63f), (1901,2378,7,5,-36,.72f),
            (1969,2356,10,5,0,.84f), (2008,2376,11,11,0,1.28f),
            (1996,2290,10,5,34,.49f), (1910,2300,5,10,-14,.52f)
        };

        static float Rise(float x,float z)
        {
            float crest = 0;
            foreach (var (cx,cz,rx,rz,angle,h) in Spurs)
            {
                float c=Cos(angle*Deg2Rad), s=Sin(angle*Deg2Rad);
                float u=((x-cx)*c-(z-cz)*s)/rx, v=((x-cx)*s+(z-cz)*c)/rz;
                crest = Max(crest,h*Ease(1,.08f,Sqrt(u*u+v*v)));
            }
            crest *= .86f+.28f*PerlinNoise(x*.154f,z*.154f);
            // Give the millers a shared shelf above their neighbours and a walkable
            // descent to the pot. Leave the north watch and the cart road at grade.
            float shelf = Ease(1861,1873,x)*Ease(1936,1929,x)*Ease(2375,2385,z)*Ease(2411,2399,z);
            float mills = shelf*(1.58f-.62f*Ease(1897,1906,x));
            float loft = Ease(2021,2032,x)*Ease(2065,2050,x)*Ease(2332,2341,z)*Ease(2370,2361,z);
            return Max(crest, Max(mills,1.02f*loft));
        }

        static void Land(TerrainData d,byte[] marks,bool sculpt=true)
        {
            const int x0=1216, z0=1464, n=170;
            var height = d.GetHeights(x0,z0,n,n);
            var map = d.GetAlphamaps(x0,z0,n,n);
            float Sample(float x,float z,int ch) =>
                marks[4*(FloorToInt((z-South)*8)*Pixels+FloorToInt((x-West)*8))+ch]/255f;
            for (int j=0;j<n;j++)
            for (int i=0;i<n;i++)
            {
                float x=(x0+i)*1.5f,z=(z0+j)*1.5f;
                float amount=Rise(x,z);
                height[j,i]+=amount/400;
                x+=.75f; z+=.75f;
                float a=Sample(x,z,3);
                if (a<=0 && amount<=0) continue;
                // On art iterations keep the already blended outer seam intact.
                if (!sculpt && a<1) continue;
                float variation=PerlinNoise(.077f*x,.077f*z);
                float rock=Ease(.28f,3.8f,amount)*(.22f+.49f*variation);
                float wear=Sample(x,z,1)*.94f*(1-rock);
                float grass=(.19f+variation*.6f)*(1-rock-wear);
                float mix=Max(a,Ease(.08f,1.8f,amount));
                map[j,i,0]=Lerp(map[j,i,0],grass,mix);
                map[j,i,1]=Lerp(map[j,i,1],1-rock-wear-grass,mix);
                map[j,i,2]=Lerp(map[j,i,2],rock,mix);
                map[j,i,3]=Lerp(map[j,i,3],wear,mix);
            }
            if (sculpt) d.SetHeights(x0,z0,height);
            d.SetAlphamaps(x0,z0,map);
            d.SetBaseMapDirty();
            d.alphamapTextures[0].Apply(true);
            EditorUtility.SetDirty(d.alphamapTextures[0]);
            EditorUtility.SetDirty(d);
            if (!sculpt) return;

            // Paint into the zone's existing terrain layers. Reserve a headland at
            // each doorway and limit woody cover to groups on banks and lee sides.
            float cell=d.size.x/d.detailWidth;
            int sx=CeilToInt(West/cell),sz=CeilToInt(South/cell);
            int count=FloorToInt(254/cell);
            for (int k=0;k<3;k++)
            {
                var detail=d.GetDetailLayer(sx,sz,count,count,k);
                for (int j=0;j<count;j++)
                for (int i=0;i<count;i++)
                {
                    float x=(sx+i+.5f)*cell,z=(sz+j+.5f)*cell;
                    if (x>=West+256 || z>=South+256) continue;
                    float road=Sample(x,z,1),shade=Sample(x,z,0),rise=Rise(x,z);
                    if (Sample(x,z,3)<.45f && rise<.16f) continue;
                    float pocket=PerlinNoise(x*.138f,z*.138f);
                    float scatter=PerlinNoise(i*.83f+19.67f,j*.77f+15.22f);
                    int amount=0;
                    if (road<.34f && shade<.36f && Sample(x,z,2)<.05f && d.GetSteepness(x/3072,z/3072)<25)
                    {
                        bool bank=rise>.19f || shade>.08f || pocket>.59f;
                        if (k==0 && (bank || scatter>.59f)) amount=bank?RoundToInt(3+8*scatter):2;
                        if (bank && road<.21f && shade<.24f && pocket>.42f && scatter>.49f &&
                            k==(pocket>.63f?2:1)) amount=2;
                    }
                    detail[j,i]=amount;
                }
                d.SetDetailLayer(sx,sz,k,detail);
            }
            EditorUtility.SetDirty(d);
            terrain.Flush();
        }

        // Detail cell centres can fall outside a building while their jittered
        // plants end up inside. Test the actual instances over the town.
        static void SweepInteriors(TerrainData d,byte[] marks)
        {
            var buildings=town.Cast<Transform>().SelectMany(ward=>ward.Cast<Transform>())
                .Concat(GameObject.Find("03 Sailwatch").transform.Cast<Transform>())
                .Where(t=>t.name=="North Watch" || t.name=="DrapersRoof" ||
                    t.name.StartsWith("House") || t.name.Contains("row ") || t.name.EndsWith("grain bin") ||
                    t.name is "Gatehouse" or "Guard quarters" or "Stillhouse" or "Tack workshop" or
                        "Sailcloth loft" or "Team stable and hayloft")
                .Select(t=>BoundsOf(t)).ToArray();
            float cell=3072f/d.detailWidth;
            float patch=cell*d.detailResolutionPerPatch;
            int x0=FloorToInt(West/cell),z0=FloorToInt(South/cell),n=CeilToInt(256/cell)+1;
            for (int k=0;k<3;k++)
            {
                var detail=d.GetDetailLayer(x0,z0,n,n,k);
                for (int pz=FloorToInt(South/patch);pz*patch<South+256;pz++)
                for (int px=FloorToInt(West/patch);px*patch<West+256;px++)
                foreach (var plant in d.ComputeDetailInstanceTransforms(px,pz,k,1,out _))
                {
                    float x=plant.posX,z=plant.posZ;
                    if (x<West || x>=West+256 || z<South || z>=South+256) continue;
                    int p=4*(FloorToInt((z-South)*8)*Pixels+FloorToInt((x-West)*8));
                    if (marks[p+3]<128) continue;
                    if (marks[p+1]>135 || marks[p+2]>35 || buildings.Any(b=>
                        Abs(x-b.center.x)<b.extents.x*.92f && Abs(z-b.center.z)<b.extents.z*.92f))
                        detail[FloorToInt(z/cell)-z0,FloorToInt(x/cell)-x0]=0;
                }
                d.SetDetailLayer(x0,z0,k,detail);
            }
            EditorUtility.SetDirty(d);
            terrain.Flush();
        }

        [MenuItem("Tools/Classic Study/Sailwatch/Shape banks and yards once")]
        static void ShapeTown()
        {
            var scene=Start();
            Existing();
            var d=terrain.terrainData;
            if (town.Find(Banks) || AssetDatabase.GetAssetPath(d)!=Art+"Highland.asset" ||
                d.heightmapResolution!=2049 || d.alphamapWidth!=2048 || d.alphamapLayers!=4 ||
                d.size!=new Vector3(3072,400,3072) || Ground(1879,2391).y>105)
                throw new InvalidOperationException("Requires the original Sailwatch bench.");
            Atlas.VerifyStarterCover(terrain);
            var north=town.Find("Granaries and rear courts");
            var props=town.Cast<Transform>().Where(t=>!t.GetComponent<MonoBehaviour>() && t.name!="Curtain walls")
                .SelectMany(t=>t.Cast<Transform>())
                .Where(t=>t.name!="Stair threshold" && t.name!="North Watch" && !t.name.Contains("shelf"))
                .ToArray();
            var bases=props.Select(t=>Ground(t.position.x,t.position.z).y).ToArray();
            var stakes=GameObject.Find("03 Sailwatch").transform.Cast<Transform>()
                .Where(t=>t.name.Contains("Barbed_Timber_Barrica")).ToArray();
            var marks=ExchangeData();
            Land(d,marks);
            foreach (var t in stakes)
            {
                float dy=Rise(t.position.x,t.position.z);
                if (dy<.05f) continue;
                t.position+=Vector3.up*(dy-.15f);
                t.rotation=Quaternion.FromToRotation(Vector3.up,d.GetInterpolatedNormal(t.position.x/3072,t.position.z/3072))*t.rotation;
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            for (int i=0;i<props.Length;i++)
            {
                var t=props[i];
                float dy=Ground(t.position.x,t.position.z).y-bases[i];
                if (t.name.StartsWith("Millers' row")) dy-=.16f;
                if (Abs(dy)<.008f) continue;
                t.position+=Vector3.up*dy;
                if (PrefabUtility.IsPartOfPrefabInstance(t)) PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            DressYards(Group(town,Banks),north);
            RaiseDistricts();
            AdjustCourts(Plots());
            SweepInteriors(d,marks);
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
            AssetDatabase.SaveAssetIfDirty(d);
            if (EditorSceneManager.OpenScene(ScenePath).rootCount==0) throw new IOException("Empty Highlands");
        }
    }
}
