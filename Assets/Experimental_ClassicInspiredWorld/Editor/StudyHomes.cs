using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.AI;
using RPGClone.Characters;

namespace ClassicStudy {
public static partial class Atlas {
    static Transform[] Houses()=>All<Transform>().Where(t=>t.name.StartsWith("House")&&t.name!="Household yards"&&
        PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)).ToArray();

    const string Yards="02 Settlements/01 Oathfire/Household yards";
    static Transform Yard(string area)=>GameObject.Find(Yards+"/"+area).transform;

    [MenuItem(Menu+"Inspect rooms")]
    static void InspectRooms(){
        CheckScene();Directory.CreateDirectory(Work);
        ground=All<Terrain>().Single().terrainData;
        using var log=new StreamWriter(Work+"rooms.txt"){AutoFlush=true};
        Physics.SyncTransforms();
        foreach(var h in Houses().Where(t=>t.position.z<1000)){
            log.WriteLine($"{h.parent.name} at {h.position:F2} colliders {h.GetComponentsInChildren<MeshCollider>().Length}");
            foreach(var f in h.GetComponentsInChildren<MeshRenderer>().Where(f=>f.name.Contains("Archway")||f.name=="StoneFoundation"||f.name.Contains("deck")||f.name=="Cube.004"))
                log.WriteLine($"{f.name} {f.bounds}");
        }
        foreach(var t in Yard("Armoury").Cast<Transform>())log.WriteLine($"{t.name} {BoundsOf(t.gameObject)}");
        var origin=Ground(2070,445);var route=new NavMeshPath();
        foreach(var a in All<MMOStandardNpcIdentity>()){
            var p=a.transform.position;if(p.z>505)continue;
            var below=Physics.RaycastAll(p+Vector3.up*.2f,Vector3.down,2).Where(q=>q.collider is MeshCollider||q.collider is TerrainCollider).OrderBy(q=>q.distance).FirstOrDefault();
            var ok=NavMesh.SamplePosition(origin,out var start,2,NavMesh.AllAreas)&&NavMesh.SamplePosition(p,out var hit,2,NavMesh.AllAreas)&&NavMesh.CalculatePath(start.position,hit.position,NavMesh.AllAreas,route)&&route.status==NavMeshPathStatus.PathComplete;
            log.WriteLine($"{a.name} at {p:F3} standing on {below.collider?.name} gap {p.y-below.point.y:F3} route {ok} "+(ok?string.Join(" ",route.corners.Reverse().Take(7).Reverse().Select(v=>v.ToString("F1"))):""));
        }
    }

    [MenuItem(Menu+"Check doorways")]
    static void DoorChecks(){
        CheckScene();Directory.CreateDirectory(Work);
        Physics.SyncTransforms();ground=All<Terrain>().Single().terrainData;
        var pl=All<CharacterController>().Single(t=>t.name=="Player");
        using var log=new StreamWriter(Work+"doors.txt");
        log.WriteLine($"Player radius {pl.radius}, height {pl.height}, step {pl.stepOffset}, skin {pl.skinWidth}");
        foreach(var (name,x,z,dx,dz) in new[]{
            ("Hall",2094.7f,464.88f,1,0),("Tailor",2042,456.65f,-1,0),("School",2070.91f,421,0,-1),
            ("Smithy",2096.26f,442,0,-1),("Armoury",2110.97f,447,0,-1),("Side door",2102.5f,435.02f,1,0)}){
            float step=0,last=-1;var obstacles=new HashSet<string>();int n=0,nav=0;
            for(int i=0;i<=60;i++){
                float a=x+i*.1f*dx,b=z+i*.1f*dz;
                var hits=Physics.RaycastAll(new Vector3(a,50.46f,b),Vector3.down,1.8f,~0,QueryTriggerInteraction.Ignore)
                    .Where(r=>r.normal.y>.68f&&(r.collider is MeshCollider||r.collider is TerrainCollider)).OrderBy(r=>r.distance);
                if(!hits.Any()){obstacles.Add("No floor");continue;}
                var point=hits.First().point;
                if(last>=0)step=Mathf.Max(step,Mathf.Abs(point.y-last));
                last=point.y;
                // Reserve the controller's step clearance at foot height.
                var cols=Physics.OverlapCapsule(point+Vector3.up*(pl.radius+pl.stepOffset),point+Vector3.up*(pl.height-pl.radius),pl.radius,~0,QueryTriggerInteraction.Ignore);
                foreach(var c in cols)if(!(c is TerrainCollider))obstacles.Add(c.name);
                if(NavMesh.SamplePosition(point,out _,.6f,NavMesh.AllAreas))nav++;
                n++;
            }
            log.WriteLine($"{name} floor samples {n}/61, max step {step:F3}, capsule obstacles {obstacles.Count} {string.Join(", ",obstacles)}, near navigation {nav}/61");
        }
    }

    // Rectangles enclose the ground floors, covered smithy and stone steps.
    static readonly Rect[] Foundations={
        Rect.MinMaxRect(2098,456,2109.8f,468.5f),Rect.MinMaxRect(2101.6f,451.3f,2109,457),
        Rect.MinMaxRect(2029,453.4f,2039.5f,464.6f),Rect.MinMaxRect(2029,463,2036.6f,468.8f),
        Rect.MinMaxRect(2064.3f,405.35f,2077.6f,418.7f),Rect.MinMaxRect(2104.5f,430.8f,2117.3f,443.1f),
        Rect.MinMaxRect(2093,429.8f,2105.5f,439.4f)
    };
    static float EdgeGap(Rect[] areas,float x,float z,float extra=0){
        float gap=999;
        foreach(var r in areas){
            float dx=Mathf.Max(0,Mathf.Abs(x-r.center.x)-r.width*.5f-extra);
            float dz=Mathf.Max(0,Mathf.Abs(z-r.center.y)-r.height*.5f-extra);
            gap=Mathf.Min(gap,Mathf.Sqrt(dx*dx+dz*dz));
        }
        return gap;
    }
    [MenuItem(Menu+"Check household yards")]
    static void SurveyYards(){
        CheckScene();Directory.CreateDirectory(Work);
        var terrain=All<Terrain>().Single();VerifyStarterCover(terrain);
        ground=terrain.terrainData;
        using var log=new StreamWriter(Work+"yards.txt");
        int n=ground.detailPatchCount;
        foreach(float density in new[]{terrain.detailObjectDensity,1f})for(int k=0;k<3;k++){
            int total=0,inside=0,high=0,steep=0;
            float near=999,max=0;
            for(int j=(int)(387*n/3072);j<=500*n/3072;j++)for(int i=(int)(2000*n/3072);i<=2140*n/3072;i++)
            foreach(var v in ground.ComputeDetailInstanceTransforms(i,j,k,density,out _)){
                float gap=EdgeGap(Foundations,v.posX,v.posZ);
                if(gap>12)continue;
                total++;
                near=Mathf.Min(near,gap);
                // Maximum mesh radius over all rotations, plus margin for swaying tips.
                if(gap<(k==0?.85f:2.85f))inside++;
                float offset=Mathf.Abs(v.posY-Ground(v.posX,v.posZ).y);
                max=Mathf.Max(max,offset);
                if(offset>.025f)high++;
                if(ground.GetSteepness(v.posX/3072,v.posZ/3072)>30)steep++;
            }
            log.WriteLine($"{ground.detailPrototypes[k].prototype.name} at {density} density, {total} instances within 12 m, nearest {near:F2} m, within floor buffer {inside}, ungrounded {high}, max Y error {max:F5} m, over slope limit {steep}");
        }
    }

    [MenuItem(Menu+"Plant front borders")]
    static void PlantFrontBorders(){
        CheckScene();var terrain=All<Terrain>().Single();
        VerifyStarterCover(terrain);ground=terrain.terrainData;
        if(AssetDatabase.GetAssetPath(ground)!=Folder+"Highland.asset")throw new InvalidDataException();
        float step=ground.size.x/ground.detailWidth;
        int sx=(int)(2015/step),sz=(int)(395/step);
        var layers=Enumerable.Range(0,3).Select(k=>ground.GetDetailLayer(sx,sz,45,34,k)).ToArray();
        void Bed(int x,int z,int bush=0,int count=4){
            int col=(int)(x/step),row=(int)(z/step);
            float a=(col+.5f)*step,b=(row+.5f)*step;
            float gap=EdgeGap(Foundations,a,b);
            if(gap<1.56f)return;
            layers[0][row-sz,col-sx]=16;
            if(bush>0&&gap>=4.22f)layers[bush][row-sz,col-sx]=count;
        }
        Bed(2116,445);Bed(2116,448,1,5);Bed(2119,445);Bed(2114,445);
        Bed(2108,445);Bed(2105,445);Bed(2105,448,2);Bed(2103,445);Bed(2103,442);
        Bed(2100,442);Bed(2100,445,1);Bed(2092,442);Bed(2092,445,1,5);Bed(2089,442,2);
        Bed(2092,439);Bed(2092,431);Bed(2089,431);Bed(2089,428,1);
        Bed(2065,421);Bed(2067,421);Bed(2065,423,1);Bed(2075,421);Bed(2078,421);
        Bed(2075,423,1,3);Bed(2078,423,2);Bed(2081,421,1);
        Bed(2094,461);Bed(2094,458);Bed(2094,456);Bed(2097,453,1);
        Bed(2092,458,1);Bed(2094,469);Bed(2094,472,1);Bed(2097,472);
        Bed(2043,453);Bed(2046,453,1);Bed(2043,461);Bed(2043,464);
        Bed(2046,461,1);Bed(2040,467);Bed(2040,469);Bed(2040,472,2);
        // Retain only cells where all scattered details clear the floor, including the maximum tip spread.
        for(int k=0;k<3;k++){
            for(int pass=0;pass<5;pass++){
                ground.SetDetailLayer(sx,sz,k,layers[k]);
                int removed=0;
                foreach(float density in new[]{1f,terrain.detailObjectDensity})
                for(int j=sz/16;j<=(sz+33)/16;j++)for(int i=sx/16;i<=(sx+44)/16;i++)
                foreach(var v in ground.ComputeDetailInstanceTransforms(i,j,k,density,out _)){
                    if(EdgeGap(Foundations,v.posX,v.posZ)>(k==0?.89f:2.9f))continue;
                    int col=(int)(v.posX/step)-sx,row=(int)(v.posZ/step)-sz;
                    if(layers[k][row,col]>0){layers[k][row,col]=0;removed++;}
                }
                if(removed==0)break;
                if(pass==4)throw new Exception("Check border clearance");
            }
        }
        terrain.Flush();VerifyStarterCover(terrain);
        EditorUtility.SetDirty(ground);AssetDatabase.SaveAssetIfDirty(ground);
        SurveyYards();
    }
}
}
