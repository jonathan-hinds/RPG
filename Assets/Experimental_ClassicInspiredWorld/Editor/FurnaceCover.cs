using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using RPGClone.Enemies;
using static UnityEngine.Mathf;

namespace ClassicStudy {
public static partial class Atlas {
    // Dry grass around a smaller core of scrub. Radii in metres. The last
    // number selects one of the two existing bush layers, or 0 for grass alone.
    static readonly (float x,float z,float rx,float rz,int bush)[] FurnacePockets={
        // Gate returns, drying court and the road down to the lower crossing.
        (537,1280,6,4,1),(545,1274,5,4,0),(523,1265,5,4,0),(515,1278,4,6,1),
        (496,1265,5,7,2),(507,1255,8,4,1),(486,1282,6,9,2),(479,1276,4,5,0),
        // Break up the two sides of the pool without closing the swim ramps.
        (478,1288,4,7,1),(464,1268,5,5,0),(485,1305,5,8,1),(490,1326,6,9,2),
        (453,1317,5,5,0),(451,1339,5,8,1),(454,1364,5,8,0),(455,1385,6,9,2),
        (462,1398,5,9,1),(481,1394,5,8,2),(490,1402,6,6,0),(489,1378,6,6,1),
        // Sheltered side of the east ledges. Leave the firing aprons bare.
        (547,1307,6,8,2),(538,1332,5,6,1),(526,1334,7,5,0),(512,1339,6,9,1),
        (519,1351,7,5,2),(532,1352,6,5,0),(538,1363,6,8,1),(517,1386,7,5,1),
        (529,1398,8,6,2),(542,1397,6,7,0),(499,1355,6,4,0),
        // West homes, cave-side terrace and the quarry seam.
        (423,1288,6,6,1),(431,1287,4,4,0),(448,1288,6,4,0),(431,1269,6,6,2),
        (422,1309,7,4,0),(444,1313,5,4,0),(423,1336,6,9,1),(432,1345,7,6,2),
        (444,1359,5,4,0),(422,1355,6,4,1),(412,1368,5,7,0),(401,1387,7,5,1),
        (424,1386,8,6,2),(431,1399,6,7,1),(456,1396,6,6,0),(488,1412,7,4,0),
        (494,1425,6,6,1),(476,1429,5,7,0),(475,1444,6,7,2),(499,1444,7,7,0)
    };

    [MenuItem("Tools/Classic Study/Furnace/Paint sheltered ground cover")]
    static void PaintFurnacePockets(){
        CheckScene();
        var land=All<Terrain>().Single();
        ground=land.terrainData;
        var town=KilnTown();
        if(!town.Find("Cave reach")||SceneManager.GetActiveScene().isDirty||EditorUtility.IsDirty(ground)
            ||AssetDatabase.GetAssetPath(ground)!=Folder+"Highland.asset")
            throw new InvalidOperationException("Requires the saved Furnace with its western inlet.");
        VerifyStarterCover(land);
        var layers=ground.detailPrototypes;
        var parts=town.GetComponentsInChildren<LODGroup>().Select(g=>g.transform)
            .Where(t=>Pieces.Contains(t.name)).ToArray();
        var guards=All<MMOEnemyController>().Select(e=>e.transform.position)
            .Where(p=>p.x>380&&p.x<570&&p.z>1230&&p.z<1460).ToArray();

        // Grass grows against the skirt and out under the eaves. Pick one
        // sheltered flank per building and let the smaller tufts trail off
        // along the wall. Use the end posts as anchors on the palisade.
        var edges=parts.Where(t=>t.name is "Roundhouse" or "DryingCourt" or "RibGate" or "Stavewall" or "Breach").ToArray();
        float Flank(Transform t,float x,float z,out int bush){
            var q=t.InverseTransformPoint(new Vector3(x,t.position.y,z));
            int seed=RoundToInt(t.position.x+2*t.position.z);
            int side=seed%2==0?1:-1;
            bush=seed%3==0?2:1;
            if(t.name is "Roundhouse" or "DryingCourt"){
                float a=Abs(q.x);
                if(a<3.9f)return 0;
                float r=Sqrt(q.x*q.x+q.z*q.z);
                float main=1-Sqr((r-8.55f)/2.8f)-Sqr((q.z-1.5f*side)/6.9f);
                if(q.x*side<0){bush=0;main*=.71f;}
                return main;
            }
            if(t.name=="RibGate"){
                bush=q.x>0?1:0;
                return 1-Sqr((Abs(q.x)-7.6f)/3.35f)-Sqr((q.z-3.55f)/2.58f);
            }
            int face=seed%5<2?-1:1;
            if(seed%4==0)bush=0;
            return 1-Sqr((q.x-4*side)/5.25f)-Sqr((q.z-2.62f*face)/2.4f);
        }

        bool Clear(float x,float z,bool bush){
            if(Track(x,z)<(bush?4.4f:3.25f))return false;
            if(Abs(x-471)<(bush?6.8f:4.7f)&&Abs(z-1336)>37&&Abs(z-1336)<76)return false;
            var p=Ground(x,z);
            if(p.y<54.4f||ground.GetSteepness(x/3072,z/3072)>(bush?24:29))return false;
            if(guards.Any(q=>(q-p).sqrMagnitude<(bush?14:4)))return false;
            foreach(var t in parts){
                if((t.position-p).sqrMagnitude>900)continue;
                var v=t.InverseTransformPoint(p);
                float u=Abs(v.x),w=Abs(v.z),r=bush?1.35f:.4f;
                switch(t.name){
                    case "Roundhouse":case "DryingCourt":
                        if(u*u+w*w<Sqr(6.45f+r)||u<3+r&&w<11) return false;
                        break;
                    case "QuenchSpan":if(u<24+r&&w<4+r)return false;break;
                    case "MotherKiln":if(u<5.3f+r&&v.z>-5-r&&v.z<9+r)return false;break;
                    case "RibGate":if(u<6.98f+r&&w<1.85f+r)return false;break;
                    case "Stavewall":case "Breach":if(u<6&&w<1+r*.45f)return false;break;
                    default:if(u<2.2f+r&&w<1.5f+r)return false;break;
                }
            }
            return true;
        }
        float Sqr(float v)=>v*v;
        float cell=ground.size.x/ground.detailWidth;
        int x0=FloorToInt(391/cell),z0=FloorToInt(1242/cell),n=CeilToInt(166/cell),m=CeilToInt(216/cell);
        var maps=layers.Select((_,k)=>ground.GetDetailLayer(x0,z0,n,m,k)).ToArray();
        var source=maps.Select(a=>(int[,])a.Clone()).ToArray();
        for(int j=0;j<m;j++)for(int i=0;i<n;i++){
            float x=(x0+i+.5f)*cell,z=(z0+j+.5f)*cell;
            float weight=0;int kind=0;
            foreach(var p in FurnacePockets){
                float v=1-Sqr((x-p.x)/p.rx)-Sqr((z-p.z)/p.rz);
                if(v>weight){weight=v;kind=p.bush;}
            }
            foreach(var t in edges){
                if(Abs(t.position.x-x)>14||Abs(t.position.z-z)>14)continue;
                float v=Flank(t,x,z,out int bush);
                if(v>weight){weight=v;kind=bush;}
            }
            if(weight<=0||!Clear(x,z,false))continue;
            float noise=PerlinNoise(.38f*x,.38f*z);
            int grass=RoundToInt(14*weight*(.43f+noise));
            if(grass>=3)maps[0][j,i]=Max(maps[0][j,i],grass);
            if(kind>0&&weight+.46f*noise>1.02f&&Clear(x,z,true)&&source[3-kind][j,i]==0)
                maps[kind][j,i]=Max(3,maps[kind][j,i]);
        }

        // Check the actual jittered positions as well as the brush centres.
        // Reject only new strokes. Existing painted densities stay intact.
        int size=ground.detailResolutionPerPatch;
        Directory.CreateDirectory("Library/Furnace");
        using var report=new StreamWriter("Library/Furnace/Cover.txt");
        for(int k=0;k<maps.Length;k++){
            var map=maps[k];
            for(int pass=0;pass<5;pass++){
                ground.SetDetailLayer(x0,z0,k,map);
                bool rejected=false;
                for(int b=z0/size;b<=(z0+m-1)/size;b++)for(int a=x0/size;a<=(x0+n-1)/size;a++)
                    foreach(var pose in ground.ComputeDetailInstanceTransforms(a,b,k,1,out _)){
                        int i=(int)(pose.posX/cell)-x0,j=(int)(pose.posZ/cell)-z0;
                        if(i<0||i>=n||j<0||j>=m||map[j,i]==source[k][j,i])continue;
                        if(Clear(pose.posX,pose.posZ,k>0))continue;
                        map[j,i]=source[k][j,i];rejected=true;
                    }
                if(!rejected)break;
                if(pass==4)ground.SetDetailLayer(x0,z0,k,map);
            }
            int count=0,added=0;
            for(int j=0;j<m;j++)for(int i=0;i<n;i++){
                int delta=map[j,i]-source[k][j,i];
                if(delta>0){count++;added+=delta;}
            }
            report.WriteLine($"{layers[k].prototype.name} painted cells {count}, added density {added}");
        }
        VerifyStarterCover(land);
        land.Flush();EditorUtility.SetDirty(ground);AssetDatabase.SaveAssetIfDirty(ground);
    }
}}

