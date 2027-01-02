using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace ClassicStudy
{
    public static partial class Atlas
    {
        // Both versions use the same world units, grade, camera and lighting.
        [MenuItem("Tools/Classic Study/Cinderhook/Inspect Breach models")]
        static void ReviewToll()
        {
            CheckScene();
            var yard=All<Transform>().Single(t=>t.name=="Broken Barricade - Cinderhook receiving yard");
            const string dir="Library/BreachModels/";
            Directory.CreateDirectory(dir);
            using var log=new StreamWriter(dir+"counts.tsv");
            using var sizes=new StreamWriter(dir+"density.tsv");
            sizes.WriteLine("Mesh\tSurface\tBase pixels\tArea m2\tP10 px/m\tMedian px/m\tP90 px/m");
            log.WriteLine("Model\tInstances\tTriangles\tVertices\tSubmeshes\tMaterials\tSize");
            var g=EditorUtility.CreateGameObjectWithHideFlags("Breach view",HideFlags.HideAndDontSave,typeof(Camera));
            var c=g.GetComponent<Camera>();
            c.enabled=false;
            c.nearClipPlane=.1f;c.farClipPlane=450;
            bool fog=RenderSettings.fog;
            var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.hideFlags=HideFlags.HideAndDontSave;
            var slate=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            try{
                RenderSettings.fog=false;
                var at=new Vector3(0,560,0);
                slate.color=new Color(.29f,.308f,.32f);
                slate.SetFloat("_Smoothness",0);
                floor.layer=31;floor.transform.position=at;
                floor.transform.localScale=Vector3.one*50;
                floor.GetComponent<Renderer>().sharedMaterial=slate;
                c.cullingMask=1<<31;c.orthographic=true;
                c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=slate.color;
                var lamp=new GameObject("Fill");
                lamp.transform.SetParent(g.transform,false);
                var light=lamp.AddComponent<Light>();
                light.type=LightType.Directional;light.intensity=1.12f;
                lamp.transform.localRotation=Quaternion.Euler(18,-28,0);light.cullingMask=1<<31;
                void Plate(string key,float center,float size,float pitch,float yaw){
                    var pieces=yard.Cast<Transform>().Where(t=>t.name==key).ToArray();
                    var src=pieces[0];
                    var mesh=src.GetComponent<MeshFilter>().sharedMesh;
                    var materials=src.GetComponent<MeshRenderer>().sharedMaterials;
                    if(!mesh||mesh.subMeshCount!=materials.Length||materials.Any(m=>!m)||
                       pieces.Any(t=>t.GetComponent<MeshFilter>().sharedMesh!=mesh))throw new InvalidDataException(key);
                    int tris=Enumerable.Range(0,mesh.subMeshCount).Sum(i=>(int)mesh.GetIndexCount(i)/3);
                    if(pieces.Any(t=>t.lossyScale!=Vector3.one))throw new InvalidDataException("Unexpected scale "+key);
                    var points=mesh.vertices;
                    var uv=mesh.uv;
                    for(int i=0;i<materials.Length;i++){
                        var ids=mesh.GetTriangles(i);
                        var tex=materials[i].mainTexture;
                        var scale=Vector2.Scale(materials[i].mainTextureScale,new Vector2(tex.width,tex.height));
                        var data=new System.Collections.Generic.List<(float density,float area)>();
                        for(int j=0;j<ids.Length;j+=3){
                            int a=ids[j],b=ids[j+1],d=ids[j+2];
                            float area=Vector3.Cross(points[b]-points[a],points[d]-points[a]).magnitude*.5f;
                            var u=Vector2.Scale(uv[b]-uv[a],scale);
                            var v=Vector2.Scale(uv[d]-uv[a],scale);
                            float pixels=Mathf.Abs(u.x*v.y-u.y*v.x)*.5f;
                            if(area<=0||pixels<=0)throw new InvalidDataException("Degenerate triangle in "+key);
                            data.Add((Mathf.Sqrt(pixels/area),area));
                        }
                        float total=data.Sum(v=>v.area);
                        float Percentile(float f){
                            float amount=0;
                            foreach(var row in data.OrderBy(v=>v.density)){
                                amount+=row.area;
                                if(amount>=total*f)return row.density;
                            }
                            return 0;
                        }
                        sizes.WriteLine($"{key}\t{materials[i].name}\t{tex.width}x{tex.height}\t{total:F2}\t{Percentile(.1f):F0}\t{Percentile(.5f):F0}\t{Percentile(.9f):F0}");
                    }
                    log.WriteLine($"{key}\t{pieces.Length}\t{tris}\t{mesh.vertexCount}\t{materials.Length}\t{string.Join(", ",materials.Select(m=>m.name))}\t{mesh.bounds.size:F2}");
                    var model=EditorUtility.CreateGameObjectWithHideFlags(key,HideFlags.HideAndDontSave,typeof(MeshFilter),typeof(MeshRenderer));
                    try{
                        model.layer=31;model.transform.position=at;
                        model.GetComponent<MeshFilter>().sharedMesh=mesh;
                        model.GetComponent<MeshRenderer>().sharedMaterials=materials;
                        c.orthographicSize=size;
                        c.transform.rotation=Quaternion.Euler(pitch,180+yaw,0);
                        c.transform.position=at+Vector3.up*center-c.transform.forward*64;
                        Shot(c,dir+key,1440,1080);
                    }finally{Object.DestroyImmediate(model);}
                }
                Plate("TollFrame",5.3f,9.75f,12,23);
                Plate("TollColour",4,4.85f,9,-27);
                Plate("BrokenRail",1.48f,4.03f,15,24);
                Plate("RationSacks",1,2.07f,24,-29);
                Plate("RationScales",2.88f,3.72f,11,-19);
                lamp.SetActive(false);
                c.orthographic=false;c.cullingMask=~(1<<31);c.fieldOfView=54;
                void Street(string label,Vector3 pos,Vector3 target){
                    c.clearFlags=CameraClearFlags.Skybox;
                    c.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(target-pos));
                    Shot(c,dir+label,1600,900);
                }
                Street("Road",new Vector3(652,116.7f,2445),new Vector3(626,116.1f,2437));
                Street("Yard",new Vector3(604,114.4f,2433),new Vector3(609,113.4f,2446));
                Street("Fork",new Vector3(596,114,2424),new Vector3(598,113,2404));
            }finally{
                RenderSettings.fog=fog;
                Object.DestroyImmediate(floor);Object.DestroyImmediate(slate);Object.DestroyImmediate(g);
            }
        }
    }
}
