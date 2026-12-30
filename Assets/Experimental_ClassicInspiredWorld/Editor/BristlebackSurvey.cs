using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using RPGClone.Enemies;
using Object=UnityEngine.Object;

namespace ClassicStudy {
public static partial class Atlas {
    const string CampMenu=Menu+"Bristlebacks/";
    static readonly (string name,int x,int z,int yaw)[] Camps={
        ("Hide thieves",1880,655,-125),("Bone market",1790,600,160),
        ("Raider gate",1680,560,-30),("Western probes",730,1550,65),
        ("Spear line",675,1660,-75),("First orders",1580,2400,45),
        ("Banner hill",1450,2540,19),("Horn sentries",1140,2610,0),
        ("Hidden line",1310,2240,180),("Ledger guards",1320,2560,195),
        ("Outer picket",2345,740,-12),("Trackside",2389,728,18),("South shelf",2394,666,202),
        ("Inner picket",2441,699,180),("Den mouth",2496,719,0)
    };
    static Vector3 CampPoint(int i,float x,float z){
        var site=Camps[i];
        var p=new Vector3(site.x,0,site.z)+Quaternion.Euler(0,site.yaw,0)*new Vector3(x,0,z);
        return Ground(p.x,p.z);
    }
    static Vector3 InCamp(int i,Vector3 p){
        var site=Camps[i];
        return Quaternion.Euler(0,-site.yaw,0)*(p-new Vector3(site.x,0,site.z));
    }
    [MenuItem(CampMenu+"Survey")]
    static void CampSurvey(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();
        ground=All<Terrain>().Single().terrainData;
        string path="Library/Bristlebacks/";
        Directory.CreateDirectory(path);
        using var w=new StreamWriter(path+"scan.txt");
        w.WriteLine($"{scene.rootCount} dirty {scene.isDirty} terrain {ground.heightmapResolution} detail {ground.detailResolution} dirty {EditorUtility.IsDirty(ground)}");
        var cam=All<Camera>().Single(c=>c.name=="Main Camera");
        var g=EditorUtility.CreateGameObjectWithHideFlags("Camp survey",HideFlags.HideAndDontSave,typeof(Camera));
        try{
            var c=g.GetComponent<Camera>();c.CopyFrom(cam);c.enabled=false;
            var data=g.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            EditorUtility.CopySerialized(cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(),data);
            c.nearClipPlane=.1f;c.farClipPlane=880;c.fieldOfView=55;
            var enemies=All<MMOEnemyController>().Select(e=>e.transform).ToArray();
            for(int i=0;i<10;i++){
                var s=Camps[i];var t=GameObject.Find(s.name).transform;
                w.WriteLine($"{i} {s.name} {t.childCount} {t.parent}");
                foreach(Transform a in t){
                    var b=BoundsOf(a.gameObject);
                    w.WriteLine($"{a.name} {InCamp(i,b.center):F1} {b.size:F1} gap {b.min.y-Ground(b.center.x,b.center.z).y:F2} {a.eulerAngles:F0}");
                }
                w.WriteLine(string.Join(" ",enemies.Select(e=>InCamp(i,e.position)).Where(q=>Mathf.Abs(q.x)<36&&q.z>-19&&q.z<42).Select(q=>q.ToString("F0"))));
                for(int z=36;z>=-4;z-=8)
                    w.WriteLine(z+" | "+string.Join(" ",Enumerable.Range(-4,9).Select(x=>CampPoint(i,x*8,z).y.ToString("F1"))));
                bool small=SmallCamp(i);
                void View(string tag,Vector3 p,Vector3 target){
                    c.transform.SetPositionAndRotation(p,Quaternion.LookRotation(target-p));
                    Shot(c,path+tag+i,1280,720);
                }
                View("camp",CampPoint(i,small?-8:9,small?-9:-14)+Vector3.up*(small?4:6),CampPoint(i,small?5:0,14)+Vector3.up*2);
                View("walk",CampPoint(i,small?0:-2,1)+Vector3.up*2.35f,CampPoint(i,small?-5:9,16)+Vector3.up*2.1f);
                View("plan",CampPoint(i,0,11)+Vector3.up*47,CampPoint(i,0,11.1f));
            }
            void Track(string label,float x,float z,float u,float v,float height=3.65f){
                var p=Ground(x,z)+Vector3.up*height;
                c.transform.SetPositionAndRotation(p,Quaternion.LookRotation(Ground(u,v)+Vector3.up-p));
                Shot(c,path+label,1600,900);
            }
            Track("Downhill",1858,626,1834,618);
            Track("Spur",1747,590,1770,596);
            Track("GateClimb",1721,566,1694,560,6.8f);
            Track("Closer",1718,566,1696,558,4.7f);
            Track("South",2383,677,2395,663,5.5f);
            Track("SouthLow",2391,675,2395,663,2.4f);
            Track("Outer",2351,725,2343,742,4.7f);
            Track("Turn",2383,715,2390,731,4.35f);
            Track("Scout",1858,638,1833,620,3.4f);
            Track("West",690,1611,682,1632);
            Track("North",1418,2546,1390,2542);
            Track("Link",1852,549,1781,612,97);
            Track("Skins",1880,650,1866,637,2.6f);
            Track("Ridge",1449,2541,1444,2559,2.55f);
            Track("Ribs",1690,567,1683,581,2.48f);
            Track("Den",2463,721,2491,718,3.3f);
            foreach(var (x,z) in new[]{(2345,740),(2389,728),(2390,665),(2440,700),(2485,720)}){
                var p=Ground(x,z);
                c.transform.SetPositionAndRotation(p+new Vector3(-17,10,-10),Quaternion.LookRotation(new Vector3(17,-8,10)));
                Shot(c,path+"east"+x,1280,720);
            }
        }finally{Object.DestroyImmediate(g);}
    }
}}

