using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
namespace ClassicStudy {
public static partial class Atlas {
    static void Shot(Camera c,string path,int w,int h){
        var old=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        try{
            c.targetTexture=rt;c.aspect=(float)w/h;c.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
            File.WriteAllBytes(path+".jpg",tex.EncodeToJPG(94));
        }finally{c.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);}
    }
    [MenuItem(Menu+"Contact sheet")]
    static void Contact(){
        var s=EditorSceneManager.NewPreviewScene();
        try{
            var cg=EditorUtility.CreateGameObjectWithHideFlags("Survey",HideFlags.HideAndDontSave,typeof(Camera));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cg,s);
            var c=cg.GetComponent<Camera>();c.scene=s;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=Color.gray;c.enabled=false;
            var lg=EditorUtility.CreateGameObjectWithHideFlags("Key",HideFlags.HideAndDontSave,typeof(Light));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lg,s);
            var l=lg.GetComponent<Light>();l.type=LightType.Directional;l.intensity=1.4f;
            foreach(int i in new[]{7,8,9,10,11,12,13,14,17,36,37,38,39,40,41,42,43,46}){
                var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Models().ElementAt(i)),s);
                var b=BoundsOf(g);
                if(i==13){
                    g.GetComponent<Renderer>().sharedMaterial=All<Terrain>().First().materialTemplate;
                    var f=g.GetComponent<MeshFilter>();
                    using var md=Mesh.AcquireReadOnlyMeshData(f.sharedMesh);
                    using var vs=new Unity.Collections.NativeArray<Vector3>(md[0].vertexCount,Unity.Collections.Allocator.Temp);
                    md[0].GetVertices(vs);
                    using var w=new BinaryWriter(File.Create(Work+"cave.xyz"));
                    foreach(var v in vs){var a=f.transform.TransformPoint(v)-b.center;w.Write(a.x);w.Write(a.y);w.Write(a.z);}
                }
                for(int j=0;j<(i==13?4:2);j++){
                    c.transform.rotation=Quaternion.Euler(8,j*180+(j>=2?90:0),0);
                    l.transform.rotation=Quaternion.Euler(37,22+j*180+(j>=2?90:0),0);
                    c.transform.position=b.center-c.transform.forward*b.extents.magnitude*2.1f;
                    Shot(c,Work+"m"+i+"_"+j,320,280);
                }
                Object.DestroyImmediate(g);
            }
        }finally{EditorSceneManager.ClosePreviewScene(s);}
    }
}
}
