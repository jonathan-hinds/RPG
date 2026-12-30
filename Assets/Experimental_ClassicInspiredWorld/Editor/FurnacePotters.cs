using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

namespace ClassicStudy {
public static partial class Atlas {
    [MenuItem("Tools/Classic Study/Furnace/Fit retaining stone and potters yard")]
    static void PottersYard(){
        CheckScene();var s=SceneManager.GetActiveScene();
        var root=KilnTown();var banks=root.Find("10 Canyon returns");
        if(s.isDirty||!banks||banks.Find("Broken firing"))throw new InvalidOperationException("Use the saved reshaped banks.");
        ground=All<Terrain>().Single().terrainData;
        // Catch unsupported ends of the clay walls. Preserve the irregular lip
        // and sink the lower half of each bearing deep into the cut.
        var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Ochre shelf.mat");
        foreach(var wall in root.GetComponentsInChildren<LODGroup>().Where(o=>o.name is "Stavewall" or "Breach")){
            var t=wall.transform;
            for(int i=-2;i<=2;i++){
                var p=t.TransformPoint(i*2.46f,0,0);
                float drop=p.y-Ground(p.x,p.z).y;
                if(drop<1.16f)continue;
                var m=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"Shelf "+(i+3)+".asset");
                var g=new GameObject("Retaining ledge",typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));
                g.transform.SetParent(banks,false);
                g.transform.SetPositionAndRotation(p-Vector3.up*(drop+.9f),t.rotation*Quaternion.Euler(0,i*8,0));
                g.transform.localScale=new Vector3(2.46f,drop+1.05f,2.25f);
                g.GetComponent<MeshCollider>().sharedMesh=g.GetComponent<MeshFilter>().sharedMesh=m;
                g.GetComponent<MeshRenderer>().sharedMaterial=material;
            }
        }

        // A cracked ring and its loose pieces retain the rolled rim and dark
        // brush line of the slip jars. The broken arcs are shallow and inert.
        var vertices=new List<Vector3>();var tris=new List<int>();
        var colors=new List<Color>();var uv=new List<Vector2>();
        void Shard(float x,float z,float radius,float yaw,float arc,float pitch){
            var normal=ground.GetInterpolatedNormal(x/3072,z/3072);
            var rotation=Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(pitch,yaw,0);
            var foot=Ground(x,z)-normal*.033f;
            var section=new (float r,float h,float shade)[]{
                (.48f,-.18f,.33f),(.99f,.34f,.71f),(1.04f,.45f,.92f),(.97f,.54f,1),
                (.87f,.48f,.84f),(.86f,.39f,.48f),(.51f,.13f,.37f),(.48f,-.18f,.33f)};
            int n=CeilToInt(arc/19),start=vertices.Count;
            for(int a=0;a<=n;a++){
                float u=(float)a/n;
                for(int b=0;b<section.Length;b++){
                    var (r,h,shade)=section[b];
                    float angle=(u*arc+Sin(b*4.2f+x)*(a==0||a==n?7:1))*Deg2Rad;
                    float height=h*(.83f+.16f*Cos(angle*3))+u*.05f;
                    var p=radius*new Vector3(Sin(angle)*r,height,Cos(angle)*r);
                    vertices.Add(foot+rotation*p);
                    colors.Add(new Color(shade,shade*.89f,shade*.79f,h));
                    uv.Add(new Vector2(angle,h)*radius/1.725f);
                    if(a==0||b==0)continue;
                    int j=vertices.Count-1,k=j-section.Length;
                    tris.AddRange(new[]{k-1,j-1,j,k-1,j,k});
                }
            }
            foreach(int end in new[]{0,n}){
                int j=start+end*section.Length;
                for(int i=1;i<6;i++)
                    tris.AddRange(end==0?new[]{j,j+i,j+i+1}:new[]{j,j+i+1,j+i});
            }
        }
        Shard(511.7f,1310.45f,.49f,22,208,5);
        Shard(511.41f,1309.77f,.44f,134,71,-12);
        Shard(512.1f,1310.12f,.35f,115,57,8);
        Shard(512.68f,1309.8f,.24f,63,72,3);
        Shard(503.21f,1276.53f,.38f,115,142,9);
        Shard(502.87f,1276.32f,.36f,291,78,3);
        var mesh=new Mesh{name="Split rims"};
        mesh.SetVertices(vertices);mesh.SetTriangles(tris,0);mesh.SetUVs(0,uv);mesh.SetColors(colors);
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,Kilns+"Split rims.asset");
        var piece=new GameObject("Broken firing",typeof(MeshFilter),typeof(MeshRenderer),typeof(LODGroup));
        piece.transform.SetParent(banks,false);
        piece.GetComponent<MeshFilter>().sharedMesh=mesh;
        var mr=piece.GetComponent<MeshRenderer>();mr.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Kilns+"Slip.mat");
        var lod=piece.GetComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.57f,new Renderer[]{mr})});lod.RecalculateBounds();
        EditorSceneManager.MarkSceneDirty(s);
        if(!EditorSceneManager.SaveScene(s))throw new IOException(s.path);
        Bake();
    }
}}

