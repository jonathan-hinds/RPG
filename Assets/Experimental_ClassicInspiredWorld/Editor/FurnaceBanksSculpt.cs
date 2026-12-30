using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using RPGClone.Enemies;
using static UnityEngine.Mathf;

namespace ClassicStudy {
public static partial class Atlas {
    // Long axis follows the outcrop, short axis runs down its face.
    // The last two columns give the lift of the soil and the exposed cap.
    static readonly (float x,float z,float yaw,float length,float width,float lift,float cap)[] Returns={
        // Two unequal banks either side of the Redwater cut.
        (520,1268,-36,10,6,1.47f,1.52f),(524,1273,-28,5,3,.62f,0),
        (513,1261,-74,9,6,1.64f,0),(503,1253,5,11,5,1.05f,0),
        (534,1284,-32,7,4,.95f,0),(545,1288,-50,11,6,1.7f,2.9f),
        (548,1304,-74,8,5,.89f,0),
        // Slip bank behind the drying court, lower fire and the kiln road.
        (499,1264,74,9,5,.98f,1.21f),(510,1299,22,8,4,.92f,0),
        (517,1328,9,10,6,1.65f,2.15f),(526,1332,22,7,5,1.04f,0),
        (541,1315,30,8,4,.93f,0),(548,1330,-38,13,7,2.42f,3.7f),
        // Tuck the high lodge into the spur. Leave its NW and SE doors clear.
        (519,1356,-24,9,5,1.04f,1.21f),(533,1365,-32,9,4,.95f,0),
        (539,1350,8,11,6,1.86f,2.36f),(547,1388,-68,14,7,2.35f,3.7f),
        (521,1393,32,12,5,1.29f,0),(499,1377,47,7,4,.61f,0),
        // The other end of the high span is a sheltered sleeping terrace.
        (420,1377,13,8,5,1.22f,1.33f),(413,1362,24,10,6,1.5f,0),
        (406,1391,24,12,6,1.75f,2.96f),(420,1404,9,10,5,1.27f,0),
        (439,1382,62,7,4,.76f,0),(449,1382,-69,8,4,.86f,0),
        // Cave side and the retaining walls above the swim-out.
        (427,1279,-53,12,7,2.23f,3.12f),(443,1275,51,7,4,.62f,0),
        (425,1298,12,9,5,1.18f,0),(449,1293,-62,8,5,1.09f,1.55f),
        (417,1313,66,7,4,.82f,0),(422,1327,-16,9,4,.95f,1.17f),
        (449,1332,-15,8,5,1.18f,0),
        // Quarry seam curves behind the court and breaks at the haul road.
        (497,1446,-48,15,8,2.98f,5.75f),(489,1449,-12,11,6,1.72f,2.45f),
        (500,1435,74,11,6,1.54f,2.28f),(479,1436,75,7,4,.65f,0)
    };
    static float Shoulder(float x,float z,int i){
        var r=Returns[i];
        float a=r.yaw*Deg2Rad,dx=x-r.x,dz=z-r.z;
        float u=(dx*Cos(a)-dz*Sin(a))/r.length,v=(dz*Cos(a)+dx*Sin(a))/r.width;
        return Falloff(1,.09f,Sqrt(u*u+v*v));
    }

    [MenuItem("Tools/Classic Study/Furnace/Shape occupied banks")]
    static void OccupiedBanks(){
        CheckScene();
        var s=SceneManager.GetActiveScene();
        var root=KilnTown();
        var land=All<Terrain>().Single();
        ground=land.terrainData;
        const string label="10 Canyon returns";
        if(s.isDirty||root.Find(label)||!root.Find("09 Bank work")||
           AssetDatabase.GetAssetPath(ground)!=Folder+"Highland.asset"||EditorUtility.IsDirty(ground))
            throw new InvalidOperationException("Requires the saved Highlands before bank sculpting.");
        VerifyStarterCover(land);
        var kit=root.GetComponentsInChildren<LODGroup>().Select(o=>o.transform).ToArray();
        var homes=All<MMOEnemyController>().Select(e=>e.transform.position)
            .Where(p=>p.x>380&&p.x<580&&p.z>1230&&p.z<1470).ToArray();
        var rooms=kit.Where(t=>t.name is "Roundhouse" or "DryingCourt" or "RibGate").ToArray();
        var stores=kit.Where(t=>t.name is "SlipJars" or "KilnFuel" or "MoldRack" or "Heelstones").ToArray();

        // Keep floors, both exits, stockpiles, pulls and the pool grade intact.
        const int x0=258,z0=826,n=118,m=149;
        var heights=ground.GetHeights(x0,z0,n,m);
        for(int j=0;j<m;j++)for(int i=0;i<n;i++){
            float x=(x0+i)*1.5f,z=(z0+j)*1.5f;
            float rise=0;
            for(int k=0;k<Returns.Length;k++)rise=Max(rise,Returns[k].lift*Shoulder(x,z,k));
            if(rise<=0)continue;
            float w=Falloff(19,24,Abs(x-471))*Falloff(2.8f,5.4f,Track(x,z));
            if(z>1420)w=Falloff(1.9f,4.1f,Track(x,z));
            foreach(var p in homes)w=Min(w,Falloff(2.5f,5,new Vector2(x-p.x,z-p.z).magnitude));
            foreach(var t in rooms){
                var q=t.InverseTransformPoint(new Vector3(x,t.position.y,z));
                if(t.name!="RibGate")w=Min(w,Falloff(5.4f,7.9f,q.magnitude));
                if(Abs(q.z)<11)w=Min(w,Falloff(t.name=="RibGate"?4:3,6,Abs(q.x)));
            }
            foreach(var t in stores){
                float d=new Vector2(x-t.position.x,z-t.position.z).magnitude;
                w=Min(w,Falloff(t.name=="SlipJars"?1.6f:2.4f,4.5f,d));
            }
            heights[j,i]+=rise*w*(.88f+.24f*PerlinNoise(x*.21f,z*.21f))/ground.size.y;
        }
        ground.SetHeights(x0,z0,heights);
        land.Flush();
        var group=new GameObject(label).transform;
        group.SetParent(root,false);
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Ochre shelf.mat");
        var shelves=Enumerable.Range(0,6).Select(i=>AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"Shelf "+i+".asset")).ToArray();
        // Bed the same strata used by the surrounding cliffs. Offset the split
        // along the strike so the stone dies into earth at just one end.
        for(int i=0;i<Returns.Length;i++){
            var r=Returns[i];
            if(r.cap<=0)continue;
            var axis=Quaternion.Euler(0,r.yaw,0)*Vector3.right;
            void Cap(int index,float offset,float length,float height,float width,float tilt){
                var p=new Vector3(r.x,0,r.z)+axis*offset;
                var g=new GameObject("Ochre seam",typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));
                var t=g.transform;t.SetParent(group,false);
                t.SetPositionAndRotation(Ground(p.x,p.z)-Vector3.up*height*.38f,Quaternion.Euler(3,r.yaw+tilt,tilt*.57f));
                t.localScale=new Vector3(length,height*1.32f,width);
                g.GetComponent<MeshCollider>().sharedMesh=g.GetComponent<MeshFilter>().sharedMesh=shelves[index%6];
                g.GetComponent<MeshRenderer>().sharedMaterial=mat;
            }
            Cap(i,0,r.length*.38f,r.cap,r.width*.46f,i%2==0?6:-7);
            if(r.cap>=2)Cap(i+3,(i%2==0?1:-1)*r.length*.39f,r.length*.25f,r.cap*.43f,r.width*.39f,-13);
        }

        // Arrange clay in the lee of the rack and logs along the back of the
        // large kiln. Keep the clear side facing the worker's approach.
        void Shift(string name,float x,float z,float toX,float toZ,float yaw){
            var t=stores.Where(a=>a.name==name).OrderBy(a=>Vector3.Distance(a.position,Ground(x,z))).First();
            if(Vector3.Distance(t.position,Ground(x,z))>2)throw new InvalidOperationException(name+" moved");
            t.SetPositionAndRotation(Ground(toX,toZ)-Vector3.up*.045f,Quaternion.Euler(0,yaw,0));
            Record(t.gameObject);
        }
        Shift("SlipJars",524.9f,1320.5f,512.9f,1311.6f,15);
        Shift("KilnFuel",536.5f,1389.6f,539,1392.3f,105);
        Shift("SlipJars",448.94f,1374.47f,433.1f,1374.1f,124);
        Shift("SlipJars",449.5f,1322.4f,446.2f,1330.5f,26);
        FitCrossings(root,land,kit);
        PaintBankCover(rooms,stores);
        EditorUtility.SetDirty(ground);
        land.Flush();
        AssetDatabase.SaveAssetIfDirty(ground);
        EditorSceneManager.MarkSceneDirty(s);
        if(!EditorSceneManager.SaveScene(s))throw new IOException(s.path);
        Bake();
    }

    static void PaintBankCover(Transform[] rooms,Transform[] stores){
        // Islands of the native dry grass along seams, never a continuous fringe.
        float step=ground.size.x/ground.detailWidth;
        int x0=(int)(384/step),z0=(int)(1238/step),n=CeilToInt(180/step),m=CeilToInt(222/step);
        for(int k=0;k<3;k++){
            var cells=ground.GetDetailLayer(x0,z0,n,m,k);
            for(int j=0;j<m;j++)for(int i=0;i<n;i++){
                float x=(x0+i+.5f)*step,z=(z0+j+.5f)*step;
                float nearest=0;
                for(int a=0;a<Returns.Length;a++){
                    var r=Returns[a];
                    float d=new Vector2(x-r.x,z-r.z).magnitude;
                    nearest=Max(nearest,Falloff(r.length+2,r.width*.61f,d));
                }
                if(nearest<=0&&Abs(x-471)>24)continue;
                var p=Ground(x,z);
                if(p.y<56||Track(x,z)<3.9f||ground.GetSteepness(x/3072,z/3072)>20||
                   rooms.Any(t=>t.InverseTransformPoint(p).magnitude<(t.name=="RibGate"?8.1f:k==0?9:11))||
                   stores.Any(t=>(t.position-p).sqrMagnitude<10)){
                    cells[j,i]=0;continue;
                }
                float patch=PerlinNoise(x*.17f+13,z*.17f)+.42f*nearest;
                if(nearest>.1f&&patch>.62f&&k==0)cells[j,i]=Max(cells[j,i],patch>.89f?8:4);
                if(k>0&&nearest>.1f)cells[j,i]=nearest>.36f&&patch>.88f&&k==1+(i+j)%2?2:0;
            }
            ground.SetDetailLayer(x0,z0,k,cells);
            // Cells straddling a cliff can jitter onto its face.
            int size=ground.detailResolutionPerPatch;
            for(int pass=0;pass<4;pass++){
                bool changed=false;
                for(int b=z0/size;b<=(z0+m)/size;b++)for(int a=x0/size;a<=(x0+n)/size;a++)
                    foreach(var pose in ground.ComputeDetailInstanceTransforms(a,b,k,1,out _)){
                        int i=(int)(pose.posX/step)-x0,j=(int)(pose.posZ/step)-z0;
                        if(i<0||i>=n||j<0||j>=m||cells[j,i]==0)continue;
                        if(ground.GetSteepness(pose.posX/3072,pose.posZ/3072)<=30)continue;
                        cells[j,i]=0;changed=true;
                    }
                if(!changed)break;
                ground.SetDetailLayer(x0,z0,k,cells);
            }
        }
    }
}}

