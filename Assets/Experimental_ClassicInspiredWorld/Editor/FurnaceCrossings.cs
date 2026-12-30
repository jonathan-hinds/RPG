using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Unity.AI.Navigation;
using RPGClone.EditorTools;
using RPGClone.Water;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace ClassicStudy {
public static partial class Atlas {
    // The pool's full water volume sits inside the cut. Alternating tongues of
    // dry land constrict the visible shoreline near the decks. The head of
    // each tongue remains submerged, with the middle clear for swimmers.
    static void TurnDecks(Transform root,Terrain land,Transform[] kit){
        var spans=kit.Where(t=>t.name=="QuenchSpan").OrderBy(t=>t.position.z).ToArray();
        if(spans.Length!=2)throw new InvalidOperationException("Expected two QuenchSpan instances");
        var water=root.Find("Quenching pool").GetComponent<MMOWaterBody>();
        var arm=new GameObject("Cave reach").AddComponent<MMOWaterBody>();
        arm.transform.SetParent(root,false);
        arm.transform.position=new Vector3(449,water.Level,1297.5f);
        arm.transform.rotation=Quaternion.Euler(0,-7,0);
        arm.halfSize=new Vector2(26.5f,8.4f);arm.phase=2.8f;arm.volumeDepth=8;
        var stones=water.transform.Cast<Transform>().Where(t=>t.name=="Ochre ledge")
            .Select(t=>(t,offset:t.position.y-Ground(t.position.x,t.position.z).y)).ToArray();
        var bearings=new[]{Quaternion.Euler(0,54,0),Quaternion.Euler(0,-20,0)};
        var centres=new[]{new Vector3(451,64.14f,1299),new Vector3(472,71.14f,1360)};
        const int x0=273,z0=843,n=63,m=102;
        var heights=ground.GetHeights(x0,z0,n,m);
        for(int j=0;j<m;j++)for(int i=0;i<n;i++){
            float x=(x0+i)*1.5f,z=(z0+j)*1.5f,dx=x-471;
            float h=heights[j,i]*ground.size.y;
            void Point(float side,float centre,float run,float reach,float rise){
                float d=(dx*side-reach)+1.18f*Sin(z*.46f)+.35f*Cos(z*1.15f);
                float beach=Falloff(-2,6,d)*Falloff(run,1,Abs(z-centre))*Falloff(20,14,Abs(dx));
                if(beach>0)h=Max(h,water.Level-5.4f+beach*rise);
            }
            Point(1,1319,16,5.9f,14);
            Point(-1,1331,19,6.2f,13);
            Point(1,1352,15,6.1f,17);
            Point(-1,1368,12,6.9f,15);
            // Cut the western inlet through the shoulder below the cave.
            var world=new Vector3(x,water.Level,z);
            float f=arm.Fraction(arm.transform.InverseTransformPoint(world));
            float shore=(f-1)*8.4f;
            if(shore<4.6f){
                float bed=water.Level+(shore<0?-4.86f*Falloff(0,-4,shore):shore*2.85f);
                h=Min(h,bed);
            }
            // The guard stands on a small nose of rock above the inlet.
            h=Lerp(h,64.34f,Falloff(5.2f,2.25f,new Vector2(x-439,z-1307).magnitude));
            for(int k=0;k<2;k++){
                var p=Quaternion.Inverse(bearings[k])*(new Vector3(x,0,z)-centres[k]);
                float u=Abs(p.x),v=Abs(p.z),y=centres[k].y-.14f;
                float landing=Falloff(16,20.5f,u)*Falloff(30,25,u)*Falloff(8.2f,4.6f,v);
                if(k==0&&x>464)landing*=Falloff(468,464,x);
                h=Lerp(h,y,landing);
                if(u<22.7f&&v<4.7f)h=Min(h,y);
            }
            heights[j,i]=h/ground.size.y;
        }
        ground.SetHeights(x0,z0,heights);land.Flush();
        foreach(var (stone,offset) in stones){
            var p=stone.position;
            stone.position=Ground(p.x,p.z)+Vector3.up*offset;
        }
        for(int k=0;k<2;k++){
            var t=spans[k];
            var before=t.position;
            var stops=kit.Where(o=>o.name is "RibLash" or "Heelstones")
                .Where(o=>Abs(o.position.x-471)<27&&Abs(o.position.z-before.z)<17).ToArray();
            t.SetPositionAndRotation(centres[k],bearings[k]);Record(t.gameObject);
            foreach(int s in new[]{-1,1}){
                var heel=stops.Where(o=>o.name=="Heelstones"&&Sign(o.position.x-471)==s).OrderBy(o=>Abs((o.position-before).magnitude-22.9f)).First();
                heel.SetPositionAndRotation(t.TransformPoint(22.9f*s,-.125f,0),t.rotation*Quaternion.Euler(0,s*90,0));
                Record(heel.gameObject);
                var ribs=stops.Single(o=>o.name=="RibLash"&&Sign(o.position.x-471)==s);
                var pt=t.TransformPoint(s*24,0,k==0?-5.7f:-s*5.5f);
                ribs.SetPositionAndRotation(Ground(pt.x,pt.z),t.rotation*Quaternion.Euler(0,90,0));
                Record(ribs.gameObject);
            }
        }
        // Pull two outcrops back from the new path and set them into the wall ends.
        foreach(var t in All<Transform>().Where(t=>t.name is "Fractured ochre" or "Weathered shelf")){
            var p=t.position;
            if(Abs(p.x-496)<.1f&&Abs(p.z-1348)<.1f)t.position=Ground(493,1343)-Vector3.up;
            if(Abs(p.x-446)<.1f&&Abs(p.z-1297)<.1f)t.position=Ground(427,1305)-Vector3.up*.45f;
            if(Abs(p.x-452)<.1f&&Abs(p.z-1345)<.1f)t.position=Ground(451,1342)-Vector3.up;
        }
        void Relocate(string key,int x,int z,float a,float b,float angle){
            var t=kit.Single(o=>o.name==key&&Abs(o.position.x-x)<.1f&&Abs(o.position.z-z)<.1f);
            t.SetPositionAndRotation(Ground(a,b),Quaternion.Euler(0,angle,0));Record(t.gameObject);
        }
        Relocate("Breach",435,1296,429,1308,16);
        Relocate("Breach",451,1294,452,1285,42);
        Relocate("Stavewall",424,1298,418,1297,-71);
        Relocate("Breach",499,1371,498,1359,-24);
        foreach(var t in root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Ochre seam"&&
            Abs(t.position.x-449)<.1f&&Abs(t.position.z-1293)<.1f))t.position=Ground(451,1284)-Vector3.up*.42f;
        foreach(Transform t in root.Find("08 Footings")){
            var p=t.position;
            if(Abs(p.x-451)<.1f&&Abs(p.z-1293)<.1f){
                t.position=Ground(447,1285)-Vector3.up*.51f;Record(t.gameObject);
            }
        }

        // Two real swim volumes, one continuous sheet so there is no double
        // alpha or discontinuity in the waves where the channels meet.
        MMOWaterBuilder.Build(arm,land,0,0,0,m=>m);
        var unused=arm.transform.Find("Pool");
        Object.DestroyImmediate(unused.GetComponent<MeshFilter>().sharedMesh);
        Object.DestroyImmediate(unused.gameObject);
        foreach(var v in arm.GetComponentsInChildren<NavMeshModifierVolume>()){
            v.center-=Vector3.up*3;v.size=new Vector3(v.size.x,14,v.size.z);
        }
        const int cols=75,rows=119;
        var vertices=new Vector3[cols*rows];var uv=new Vector2[vertices.Length];var depths=new Vector2[vertices.Length];
        var indices=new System.Collections.Generic.List<int>();
        for(int j=0;j<rows;j++)for(int i=0;i<cols;i++){
            int a=j*cols+i;
            var p=new Vector3(418+i,water.Level,1277+j);
            var local=vertices[a]=water.transform.InverseTransformPoint(p);
            uv[a]=new Vector2(-local.z,local.x-9.2f)/(6.6f*2.15f)+Vector2.one*.5f;
            depths[a]=new Vector2(Max(0,water.Level-Ground(p.x,p.z).y),0);
            if(i==cols-1||j==rows-1)continue;
            if(water.Fraction(local)>1.19f&&arm.Fraction(arm.transform.InverseTransformPoint(p))>1.26f)continue;
            indices.AddRange(new[]{a,a+cols,a+1,a+cols,a+cols+1,a+1});
        }
        var pool=water.transform.Find("Basin").GetComponent<MeshFilter>().sharedMesh;
        pool.Clear();pool.vertices=vertices;pool.uv=uv;pool.uv2=depths;pool.triangles=indices.ToArray();
        pool.RecalculateBounds();
        EditorUtility.SetDirty(pool);AssetDatabase.SaveAssetIfDirty(pool);
        SettleInlet(root,land,kit);
    }


    static void BendApproach(Transform root,Terrain land,Transform[] kit){
        var low=kit.Single(t=>t.name=="QuenchSpan"&&t.position.z<1336);
        var past=low.worldToLocalMatrix;
        low.SetPositionAndRotation(new Vector3(452,64.14f,1299.5f),Quaternion.Euler(0,67,0));
        Record(low.gameObject);
        const int x0=276,z0=843,n=38,m=43;
        var heights=ground.GetHeights(x0,z0,n,m);
        for(int j=0;j<m;j++)for(int i=0;i<n;i++){
            float x=(x0+i)*1.5f,z=(z0+j)*1.5f;
            float h=heights[j,i]*ground.size.y;
            float bluff=Falloff(423,430,x)*Falloff(450,445,x)*Falloff(1299.5f,1303,z)*Falloff(1318,1311,z);
            h=Lerp(h,64.34f,bluff);
            float apron=Falloff(426,434,x)*Falloff(451,446,x)*Falloff(1285,1289,z)*Falloff(1294.7f,1291.6f,z);
            h=Lerp(h,64,apron);
            var q=low.InverseTransformPoint(new Vector3(x,0,z));
            h=Lerp(h,64,Falloff(16.5f,20.5f,Abs(q.x))*Falloff(32,25,Abs(q.x))*Falloff(8,4.35f,Abs(q.z)));
            if(Abs(q.z)<4.7f&&Abs(q.x)<22.6f)h=Min(h,64);
            heights[j,i]=h/ground.size.y;
        }
        ground.SetHeights(x0,z0,heights);land.Flush();
        foreach(var t in kit){
            if(t.name!="Heelstones"&&t.name!="RibLash"&&t.name!="Breach")continue;
            var p=t.position;
            var old=past.MultiplyPoint3x4(p);
            if(t.name=="Heelstones"&&Abs(Abs(old.x)-22.9f)<.1f&&Abs(old.z)<.1f)
                t.SetPositionAndRotation(low.TransformPoint(Sign(old.x)*22.9f,-.125f,0),low.rotation*Quaternion.Euler(0,Sign(old.x)*90,0));
            else if(t.name=="RibLash"&&Abs(Abs(old.x)-24)<.1f&&Abs(old.z+5.7f)<.1f){
                var pt=low.TransformPoint(Sign(old.x)*24,0,-5.5f);
                t.SetPositionAndRotation(Ground(pt.x,pt.z),low.rotation*Quaternion.Euler(0,90,0));
            }
            else if(t.name=="Breach"&&Abs(p.x-429)<.1f)t.SetPositionAndRotation(Ground(422,1305),Quaternion.Euler(0,-32,0));
            else if(t.name=="Breach"&&Abs(p.x-452)<.1f)t.SetPositionAndRotation(Ground(449,1284),Quaternion.Euler(0,12,0));
            else continue;
            Record(t.gameObject);
        }
        // Extend the strata beneath the occupied ledges, undercut at water level.
        void Face(int i,float x,float z,float w,float y,float d,float yaw){
            var g=new GameObject("Inlet strata",typeof(MeshRenderer),typeof(MeshFilter),typeof(MeshCollider));
            g.transform.SetParent(root.Find("10 Canyon returns"),false);
            g.transform.SetPositionAndRotation(new Vector3(x,51,z),Quaternion.Euler(0,yaw,0));
            g.transform.localScale=new Vector3(w,y,d);
            var m=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"Shelf "+i+".asset");
            g.GetComponent<MeshCollider>().sharedMesh=g.GetComponent<MeshFilter>().sharedMesh=m;
            g.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Ochre shelf.mat");
        }
        Face(1,434,1291,5.4f,12.86f,3.65f,9);
        Face(4,445,1290,4.2f,12.18f,3.7f,-26);
        Face(2,429,1301,5.1f,10.62f,3.24f,-29);
        Face(5,455,1309,4.7f,10.2f,3.6f,-15);
    }
    static void SettleInlet(Transform root,Terrain land,Transform[] kit){
        var water=root.Find("Quenching pool");
        const int x0=278,z0=842,n=38,m=39;
        var heights=ground.GetHeights(x0,z0,n,m);
        // Keep the whole southern bridge shoe on a raised tongue of dry clay.
        // The central ramp to its east remains graded to the shallows.
        for(int j=0;j<m;j++)for(int i=0;i<n;i++){
            float x=(x0+i)*1.5f,z=(z0+j)*1.5f;
            float h=heights[j,i]*ground.size.y;
            float approach=Falloff(453,460,x)*Falloff(471,466.6f,x)*Falloff(1266,1276,z)*Falloff(1290,1284,z);
            h=Lerp(h,64,approach);
            float home=Falloff(427,431,x)*Falloff(452,445,x)*Falloff(1276,1281,z)*Falloff(1294,1290,z);
            h=Lerp(h,64,home);
            float bluff=Falloff(423,432,x)*Falloff(452,444,x)*Falloff(1300,1305,z)*Falloff(1318,1311,z);
            h=Lerp(h,64.34f,bluff);
            heights[j,i]=h/ground.size.y;
        }
        ground.SetHeights(x0,z0,heights);land.Flush();
        foreach(var t in root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Fractured ochre")){
            var p=t.position;
            if(Abs(p.x-451)<.2f&&Abs(p.z-1350)<.2f)t.position=Ground(447,1343)-Vector3.up*.49f;
        }
        foreach(var t in kit.Where(t=>t.name is "Breach" or "Stavewall" or "RibLash")){
            var p=t.position;
            if(p.x>=417&&p.x<470&&p.z>1273&&p.z<1315){
                t.position=Ground(p.x,p.z);Record(t.gameObject);
            }
        }
        BendApproach(root,land,kit);
        RefreshInlet(root,water,kit);
    }
    static void RefreshInlet(Transform root,Transform water,Transform[] kit){
        var pool=water.Find("Basin").GetComponent<MeshFilter>().sharedMesh;
        pool.uv2=pool.vertices.Select(v=>{
            var p=water.TransformPoint(v);
            return new Vector2(Max(0,p.y-Ground(p.x,p.z).y),0);
        }).ToArray();
        EditorUtility.SetDirty(pool);AssetDatabase.SaveAssetIfDirty(pool);
        RebedStones(kit,root.Find("09 Bank work").GetComponent<MeshFilter>().sharedMesh);
    }
    static void FitCrossings(Transform root,Terrain land,Transform[] kit){
        var body=root.GetComponentInChildren<MMOWaterBody>();
        const int x0=294,z0=843,n=41,m=98;
        var heights=ground.GetHeights(x0,z0,n,m);
        // Widen the rock cut, retaining the existing water plane, approach
        // grades and central swim ramps. Compress the banks toward the decks.
        const float width=15.4f;
        float stretch=body.halfSize.x/width;
        for(int j=0;j<m;j++)for(int i=0;i<n;i++){
            float x=(x0+i)*1.5f,z=(z0+j)*1.5f,dx=x-471;
            float remap=dx*Lerp(stretch,1,Falloff(width,21.5f,Abs(dx)));
            float h=Ground(471+remap,z).y;
            heights[j,i]=h/ground.size.y;
        }
        ground.SetHeights(x0,z0,heights);
        land.Flush();
        // Regenerate only the water builder's own children.
        foreach(var t in body.transform.Cast<Transform>().Where(t=>t.name is "Pool" or "Wake" or "Splash" or
            "Dry navigation boundary" or "Ochre ledge" or "Rushes and lilies").ToArray())Object.DestroyImmediate(t.gameObject);
        body.halfSize=new Vector2(width,48);
        const float impact=9.2f,lip=19.2f,fall=13.4f,sheet=6.6f;
        float offset=body.halfSize.y*.66f-impact;
        MMOWaterBuilder.Build(body,land,fall,lip+offset,sheet,mesh=>{
            if(mesh.name.EndsWith("Basin")){
                mesh.name=body.name+" Pool";
                mesh.uv=mesh.vertices.Select(p=>new Vector2(-p.z,p.x-impact)/(sheet*2.15f)+Vector2.one*.5f).ToArray();
            }
            return SaveHighlandMesh(mesh);
        });
        var cascade=body.transform.Find("Cascade");
        cascade.localRotation=Quaternion.Euler(0,90,0);
        cascade.localPosition=Vector3.left*offset;
        var mist=body.transform.Find("Whitewater");
        mist.localPosition=new Vector3(impact,.36f,0);
        mist.localRotation=cascade.localRotation*mist.localRotation;
        var basin=body.transform.Find("Basin").GetComponent<MeshRenderer>();
        var water=new Material(basin.sharedMaterial){name="Mineral spring"};
        water.SetColor("_Deep",new Color(.048f,.255f,.27f));
        water.SetColor("_Shallows",new Color(.29f,.54f,.45f));
        water.SetColor("_Bank",new Color(.52f,.41f,.23f));
        water.SetVector("_Flow",new Vector4(.046f,.007f,0,0));
        AssetDatabase.CreateAsset(water,Kilns+"Mineral spring.mat");
        basin.sharedMaterial=water;
        foreach(var v in body.GetComponentsInChildren<NavMeshModifierVolume>()){
            v.center-=Vector3.up*3;v.size=new Vector3(v.size.x,14,v.size.z);
        }
        rock=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Ochre shelf.mat");
        mesas=Enumerable.Range(0,6).Select(i=>AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"Shelf "+i+".asset")).ToArray();
        Banks(body,12,0,0,AssetDatabase.LoadAssetAtPath<Material>(MMOWaterBuilder.Folder+"Reeds.mat"));
        foreach(var t in body.transform.Cast<Transform>().Where(t=>t.name=="Ochre ledge")){
            var p=t.position;
            if(Abs(p.x-471)<6&&Abs(p.z-1336)>29){
                float x=471+Sign(p.x-471)*7.6f;
                t.position=Ground(x,p.z)-Vector3.up*(.21f*t.localScale.y);
            }
        }
        void Ledge(string name,int i,Vector3 p,float w,float h,float d,float yaw){
            var g=new GameObject(name,typeof(MeshRenderer),typeof(MeshFilter),typeof(MeshCollider));
            g.transform.SetParent(body.transform,false);
            g.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
            g.transform.localScale=new Vector3(w,h,d);
            g.GetComponent<MeshCollider>().sharedMesh=g.GetComponent<MeshFilter>().sharedMesh=mesas[i];
            g.GetComponent<MeshRenderer>().sharedMaterial=rock;
        }
        Ledge("Spring lip",1,new Vector3(489,53,1336),5.9f,12.85f,9,4);
        Ledge("Split face",4,new Vector3(488,51,1343),6.6f,19,5.2f,22);
        Ledge("Split face",2,new Vector3(487,50,1329),5.7f,16.5f,6.7f,-18);
        Ledge("Splash shelf",5,new Vector3(482,50,1341),4.9f,5.5f,3.6f,14);
        Ledge("Basalt tooth",3,new Vector3(459,51,1330),5.8f,8.3f,6,-23);
        Ledge("Basalt tooth",0,new Vector3(458,50,1324),4.9f,5,5,12);
        TurnDecks(root,land,kit);
    }
}}

