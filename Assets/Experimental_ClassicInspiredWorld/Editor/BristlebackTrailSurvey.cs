using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace ClassicStudy {
public static partial class Atlas {
    const string RoadArt="Bristleback trails";
    const string RoadWork="Library/Bristlebacks/Trails/";
    // Matched to the bend samples of the existing Raider spur, West patrol,
    // Watch to the breach, Redoubt cut and Ledger cut. Distances follow the road.
    static readonly string[] Journeys={"Hide thieves to Bone market","Bone market to Raider gate",
        "Western probes to Spear line","First orders to Banner hill","Banner hill to Ledger guards",
        "Ledger guards to Horn sentries","First orders to Hidden line","Hidden line to Horn sentries","Ledger approach"};
    static readonly Vector2[][] Bends={
        new Vector2[]{new(1880,655),new(1865,640),new(1850,630),new(1835,620),new(1818,612),new(1801,605),new(1790,600)},
        new Vector2[]{new(1790,600),new(1767,591),new(1750,584),new(1733,578),new(1716,572),new(1699,567),new(1680,560)},
        new Vector2[]{new(730,1550),new(720,1559),new(707,1572),new(696,1587),new(687,1603),new(680,1621),new(676,1639),new(675,1660)},
        new Vector2[]{new(1580,2400),new(1564,2420),new(1552,2435),new(1541,2451),new(1530,2466),new(1518,2481),new(1507,2495),new(1495,2508),new(1482,2520),new(1469,2530),new(1450,2540)},
        new Vector2[]{new(1450,2540),new(1440,2544),new(1423,2548),new(1406,2550),new(1388,2552),new(1369,2554),new(1351,2555),new(1332,2558),new(1320,2560)},
        new Vector2[]{new(1320,2560),new(1295,2567),new(1276,2573),new(1258,2580),new(1241,2587),new(1223,2594),new(1206,2600),new(1189,2606),new(1172,2609),new(1156,2611),new(1140,2610)},
        new Vector2[]{new(1580,2400),new(1569,2386),new(1558,2371),new(1547,2357),new(1535,2343),new(1523,2330),new(1511,2317),new(1498,2304),new(1484,2293),new(1469,2282),new(1453,2272),new(1437,2263),new(1420,2255),new(1402,2249),new(1384,2244),new(1366,2240),new(1348,2238),new(1330,2238),new(1310,2240)},
        new Vector2[]{new(1310,2240),new(1294,2244),new(1276,2249),new(1259,2256),new(1243,2265),new(1227,2276),new(1212,2287),new(1198,2300),new(1186,2314),new(1174,2328),new(1164,2344),new(1155,2359),new(1148,2376),new(1142,2392),new(1138,2409),new(1134,2426),new(1132,2444),new(1130,2462),new(1130,2480),new(1130,2499),new(1131,2517),new(1132,2536),new(1134,2555),new(1136,2574),new(1140,2610)},
        new Vector2[]{new(1320,2560),new(1318,2578),new(1317,2596),new(1316,2614),new(1316,2640)},
    };
    static Vector3 RoadPoint(int r,float dist,float side=0){
        var bend=Bends[r];
        for(int i=1;i<bend.Length;i++){
            var d=bend[i]-bend[i-1];
            if(dist<=d.magnitude||i==bend.Length-1){
                var t=d.normalized;
                var p=bend[i-1]+dist*t+side*new Vector2(t.y,-t.x);
                return Ground(p.x,p.y);
            }
            dist-=d.magnitude;
        }
        throw new System.InvalidOperationException();
    }
    static float RoadLength(int r)=>Bends[r].Zip(Bends[r].Skip(1),Vector2.Distance).Sum();
    static readonly int[][] ForwardShots={
        new[]{16,48},new[]{15,59},new[]{17,46,83},new[]{20,70,126},new[]{21,64},new[]{18,66,115},
        new[]{24,94,161,232,275},new[]{25,94,163,225,304,361,405},new[]{19}
    };
    [MenuItem(CampMenu+"Photograph roads")]
    static void PhotographTrails(){
        CheckScene();ground=All<Terrain>().Single().terrainData;
        var root=GameObject.Find(RoadArt);
        string path=RoadWork+(root?"After/":"Before/");
        Directory.CreateDirectory(path);
        using var log=new StreamWriter(path+"Survey.txt");
        var cam=All<Camera>().Single(c=>c.name=="Main Camera");
        var g=EditorUtility.CreateGameObjectWithHideFlags("Trail survey",HideFlags.HideAndDontSave,typeof(Camera));
        try{
            var c=g.GetComponent<Camera>();c.CopyFrom(cam);c.enabled=false;
            var data=g.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            EditorUtility.CopySerialized(cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(),data);
            c.nearClipPlane=.1f;c.farClipPlane=880;c.fieldOfView=59;
            var scene=SceneManager.GetActiveScene();
            log.WriteLine($"Scene roots {scene.rootCount}, dirty {scene.isDirty}, missing prefabs {All<Transform>().Count(t=>PrefabUtility.IsPrefabAssetMissing(t.gameObject))}");
            Physics.SyncTransforms();
            if(root){
                // Oblique and reverse views for the turning points, in addition to
                // the fixed forward comparisons along each centreline.
                void Look(int r,float dist,float side,float end,float bias,float height,string key){
                    var eye=RoadPoint(r,dist,side)+Vector3.up*height;
                    var aim=RoadPoint(r,end,bias)+Vector3.up*1.18f;
                    c.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
                    Shot(c,path+key,1600,900);
                }
                Look(0,24,.7f,43,-5,2.62f,"Scrape");
                Look(0,57,-1,75,6,3.27f,"Market");
                Look(1,54,0,32,5,2.57f,"Return");
                Look(2,24,1,41,-5,2.92f,"Probe");
                Look(2,49,0,68,5,3.45f,"Saddle");
                Look(2,76,1,100,-3,3.1f,"Picket");
                Look(3,33,-1,53,6,2.64f,"Freight");
                Look(3,83,0,105,6,2.61f,"Spill");
                Look(4,24,0,47,-8,3.5f,"Skins");
                Look(5,103,0,79,7,2.67f,"HalfLoad");
                Look(5,128,-1,145,7,2.76f,"Tusk");
                Look(6,63,0,86,-6,2.64f,"Woodland");
                Look(6,216,0,187,5,3.15f,"Ridge");
                Look(7,202,0,223,-6,2.66f,"Spine");
                Look(7,337,0,319,-6,2.62f,"Culling");
                Look(7,368,2,391,-5,3.37f,"Descent");
                Look(7,403,0,427,5,2.63f,"Horn");
            }
            for(int r=0;r<Bends.Length;r++){
                float length=RoadLength(r);
                log.WriteLine($"{r} {Journeys[r]} {length:F0} m");
                foreach(int dist in ForwardShots[r]){
                    var p=RoadPoint(r,dist)+Vector3.up*2.45f;
                    var q=RoadPoint(r,dist+22)+Vector3.up*1.45f;
                    c.transform.SetPositionAndRotation(p,Quaternion.LookRotation(q-p));
                    Shot(c,path+r+"-"+dist,1280,720);
                }
                var route=new NavMeshPath();
                int samples=0,pass=0,hits=0,edgeHits=0;
                Vector3 last=default;
                for(int j=0;j<=RoundToInt(length/3);j++){
                    float d=j*length/RoundToInt(length/3);
                    var p=RoadPoint(r,d);
                    samples++;
                    if(NavMesh.SamplePosition(p,out var nav,1.4f,-1)){
                        if(j==0||NavMesh.CalculatePath(last,nav.position,-1,route)&&route.status==NavMeshPathStatus.PathComplete)pass++;
                        last=nav.position;
                    }
                    if(root&&Physics.OverlapCapsule(p+Vector3.up*.74f,p+Vector3.up*1.65f,.65f,-1,QueryTriggerInteraction.Ignore)
                        .Any(a=>a.transform.IsChildOf(root.transform)))hits++;
                    if(root)foreach(float lateral in new[]{-2f,2f}){
                        var q=RoadPoint(r,d,lateral);
                        if(Physics.OverlapCapsule(q+Vector3.up*.74f,q+Vector3.up*1.65f,.65f,-1,QueryTriggerInteraction.Ignore)
                            .Any(a=>a.transform.IsChildOf(root.transform)))edgeHits++;
                    }
                }
                log.WriteLine($"Road samples {pass}/{samples} new obstructions {hits}, two-metre offsets {edgeHits}");
                for(int j=20;j<length-15;j+=10){
                    var a=RoadPoint(r,j,-7);var b=RoadPoint(r,j,7);
                    float S(Vector3 v)=>ground.GetSteepness(v.x/3072,v.z/3072);
                    log.WriteLine($"{j}m {RoadPoint(r,j):F0} sides {S(a):F0} {S(b):F0}");
                }
            }
        }finally{Object.DestroyImmediate(g);}
    }
}}

