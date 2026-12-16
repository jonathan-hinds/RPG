using UnityEngine;
using UnityEditor;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using RPGClone.Water;
using System.IO;
using System.Linq;

namespace ClassicStudy
{
    public static partial class Atlas
    {
        [MenuItem(Menu+"Inspect ponds")]
        static void InspectPonds()
        {
            CheckScene();
            var land = All<Terrain>().Single();
            ground = land.terrainData;
            var go = EditorUtility.CreateGameObjectWithHideFlags("Review",HideFlags.HideAndDontSave,typeof(Camera));
            var c = go.GetComponent<Camera>();
            c.enabled=false; c.nearClipPlane=.1f; c.farClipPlane=900; c.fieldOfView=58;
            using var w = new StreamWriter("Library/waters.txt");
            w.WriteLine(SceneManager.GetActiveScene().rootCount+" roots");
            var trees = All<Transform>().Where(t=>t.name=="Trunk").ToArray();
            var mismatched = trees.Count(t=>!t.GetComponent<CapsuleCollider>() ||
                t.parent.lossyScale!=Vector3.one || !ScenicGuids.Contains(AssetDatabase.AssetPathToGUID(
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.parent.gameObject))));
            int bankTrees = trees.Count(t=>PathOf(t).StartsWith("09 Groves/Pond banks/"));
            w.WriteLine($"Scenic trees {trees.Length}, nonstandard trees {mismatched}, pond trees {bankTrees}");
            try
            {
                foreach(var body in All<MMOWaterBody>())
                {
                    var t=body.transform;
                    int wet=0, above=0, total=0, exits=0;
                    for(int i=0;i<72;i++)
                    {
                        float angle=i*Mathf.PI/36;
                        var d=new Vector3(Mathf.Cos(angle)*body.halfSize.x,0,Mathf.Sin(angle)*body.halfSize.y)*body.Radius(angle);
                        var outPoint=t.TransformPoint(d*1.32f);
                        if(NavMesh.SamplePosition(Ground(outPoint.x,outPoint.z),out _,1.5f,NavMesh.AllAreas)) exits++;
                        for(int j=0;j<=20;j++)
                        {
                            var p=t.TransformPoint(d*(j*.05f));
                            var bed=Ground(p.x,p.z);
                            if(j<19 && bed.y>=body.Level) above++;
                            if(NavMesh.SamplePosition(bed,out var hit,.4f,NavMesh.AllAreas) && body.Fraction(t.InverseTransformPoint(hit.position))<1) wet++;
                            total++;
                        }
                    }
                    w.WriteLine($"{body.name} {t.position} depth {body.Level-land.SampleHeight(t.position)} nav in water {wet}/{total} raised bed {above} dry approaches {exits}/72");
                    void Snap(string id,Vector3 p,Vector3 look)
                    {
                        c.transform.position=t.TransformPoint(p);
                        c.transform.LookAt(t.TransformPoint(look));
                        Shot(c,"Library/"+body.name+id,1280,720);
                    }
                    foreach(var ps in body.GetComponentsInChildren<ParticleSystem>())
                        if(ps.name=="Whitewater") ps.Simulate(2);
                    float high = body.transform.Find("Cascade") ? 10 : 0;
                    float length = body.halfSize.x;
                    var min = Vector3.positiveInfinity;
                    var max = Vector3.negativeInfinity;
                    float area = 0;
                    Vector3 previous = Vector3.right * (length * body.Radius(0));
                    for(int i=1;i<=360;i++)
                    {
                        float a = i*Mathf.PI/180;
                        var pt = new Vector3(length*Mathf.Cos(a),0,body.halfSize.y*Mathf.Sin(a))*body.Radius(a);
                        min=Vector3.Min(min,pt);
                        max=Vector3.Max(max,pt);
                        area+=previous.x*pt.z-previous.z*pt.x;
                        previous=pt;
                    }
                    w.WriteLine($"Shoreline bounds {max.x-min.x:F1} by {max.z-min.z:F1} m, surface {area*.5f:F0} m2");
                    Snap("overview",new Vector3(0,length*1.27f,-length*.56f),Vector3.zero);
                    var bank = new Vector3(1,4,-body.halfSize.y*body.Radius(-Mathf.PI*.5f)-2);
                    bank.y = Mathf.Max(bank.y,land.SampleHeight(t.TransformPoint(bank))-body.Level+3);
                    Snap("shore",bank,new Vector3(0,high,10));
                    // Approach Cloudbreak from the open end of the valley.
                    float end = body.name=="Cloudbreak Falls" ? 1 : -1;
                    Snap("air",new Vector3(end*length*.87f,length*1.17f,-length*.52f),new Vector3(end*length*.2f,0,3));
                    Snap("side",new Vector3(-body.halfSize.x*.8f,3,-6),new Vector3(0,high*.75f,13));
                    var view = go.GetComponent<MMOWaterView>() ?? go.AddComponent<MMOWaterView>();
                    view.ShowUnderwater(body);
                    Snap("below",new Vector3(1,-3,-5),new Vector3(3,-1,10));
                    view.ShowUnderwater(null);
                }
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
