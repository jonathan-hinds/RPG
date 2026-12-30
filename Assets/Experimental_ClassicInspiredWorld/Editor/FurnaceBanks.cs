using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using Unity.AI.Navigation;
using RPGClone.Enemies;
using RPGClone.EditorTools;
using RPGClone.Water;
using RPGClone.Quests;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;
namespace ClassicStudy {
public static partial class Atlas {
    [MenuItem("Tools/Classic Study/Furnace/Bed the crossings")]
    static void BedKilns(){
        CheckScene();var s=SceneManager.GetActiveScene();var root=KilnTown();
        var land=All<Terrain>().Single();ground=land.terrainData;
        if(s.isDirty||!root.Find("08 Footings")||root.Find("09 Bank work"))throw new InvalidOperationException("Expected fitted terraces");
        var group=new GameObject("09 Bank work").transform;group.SetParent(root,false);
        var bone=AssetDatabase.LoadAssetAtPath<Material>(Kilns+"Bone.mat");
        bone.SetColor("_BaseColor",new Color(.69f,.76f,.87f));EditorUtility.SetDirty(bone);AssetDatabase.SaveAssetIfDirty(bone);
        var parts=root.GetComponentsInChildren<LODGroup>().Select(o=>o.transform).ToArray();
        foreach(var t in parts){
            var p=t.position;
            if(t.name=="RibLash"&&p.x==532){
                t.position=Ground(534,1283);Record(t.gameObject);
            }
            // Shallow slabs follow the surface tangent, even on sloping adobe pads.
            if(t.name=="Heelstones"&&Abs(p.x-471)>24){
                var normal=ground.GetInterpolatedNormal(p.x/3072,p.z/3072);
                t.rotation=Quaternion.FromToRotation(Vector3.up,normal)*t.rotation;
                t.position=Ground(p.x,p.z)-Vector3.up*.032f;Record(t.gameObject);
            }
            if(t.name=="KilnFuel"||t.name=="SlipJars"||t.name=="MoldRack"||t.name=="SleepingHide"){
                float min=Ground(p.x,p.z).y;
                for(int i=0;i<8;i++){
                    var pt=t.TransformPoint(Quaternion.Euler(0,i*45,0)*Vector3.forward*(t.name=="SlipJars"?.72f:1.47f));
                    min=Min(min,Ground(pt.x,pt.z).y);
                }
                t.position=new Vector3(p.x,Max(min,p.y-.38f),p.z);Record(t.gameObject);
            }
        }
        var mesh=new Mesh{name="Ochre spalls",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        RebedStones(parts,mesh);
        AssetDatabase.CreateAsset(mesh,Kilns+"Bankwork.asset");
        group.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var mr=group.gameObject.AddComponent<MeshRenderer>();
        mr.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Ochre shelf.mat");
        var lg=group.gameObject.AddComponent<LODGroup>();lg.SetLODs(new[]{new LOD(.35f,new Renderer[]{mr})});lg.RecalculateBounds();
        EditorSceneManager.MarkSceneDirty(s);if(!EditorSceneManager.SaveScene(s))throw new IOException("Save failed");Bake();
    }
    static void RebedStones(Transform[] parts,Mesh mesh){
        // A slumped revetment catches each end of the two bridges. The bridge
        // abutment colliders and original bank remain the solid walking surfaces.
        var wall=new List<CombineInstance>();
        var rng=new System.Random(117);
        float R()=> (float)rng.NextDouble();
        var stones=Enumerable.Range(0,6).Select(i=>AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"Shelf "+i+".asset")).ToArray();
        void Rock(float x,float z,float y,float w,float h,float d,float yaw){
            wall.Add(new CombineInstance{mesh=stones[rng.Next(6)],transform=Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,yaw,0),new Vector3(w,h,d))});
        }
        foreach(var t in parts){
            var p=t.position;
            if(t.name=="QuenchSpan"){
                foreach(int side in new[]{1,-1})foreach(int dir in new[]{1,-1}){
                    for(int i=0;i<7;i++){
                        var q=t.TransformPoint(side*(16.5f+R()*2.3f),0,dir*(3.5f+i*1.76f));
                        float x=q.x,z=q.z;
                        float y=Ground(x,z).y;
                        Rock(x,z,y-1.27f,1.9f+R(),1.51f+R()*.35f,1.55f+R(),R()*80);
                    }
                }
            }
            if(t.name!="Stavewall"&&t.name!="Breach"&&t.name!="RibGate"&&t.name!="MotherKiln")continue;
            for(int i=0;i<9;i++){
                float x=R()*12-6,z=R()*.8f+1;
                if(t.name=="RibGate"){x=Sign(x)*(4.6f+R()*2);z+=.97f;}
                if(t.name=="MotherKiln"){
                    float a=.56f+R()*5.12f,r=4.19f+R()*.73f;x=Sin(a)*r;z=Cos(a)*r;
                }
                var q=t.TransformPoint(x,0,z);float scale=.12f+.38f*R();
                Rock(q.x,q.z,Ground(q.x,q.z).y-.06f,scale,scale*.48f,scale*.78f,R()*360);
            }
        }
        mesh.Clear();mesh.CombineMeshes(wall.ToArray());
        if(AssetDatabase.Contains(mesh)){EditorUtility.SetDirty(mesh);AssetDatabase.SaveAssetIfDirty(mesh);}
    }
}}