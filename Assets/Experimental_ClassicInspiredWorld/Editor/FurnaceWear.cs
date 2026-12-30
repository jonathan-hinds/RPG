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
    [MenuItem("Tools/Classic Study/Furnace/Bake hearth wear")]
    static void WearKilns(){
        CheckScene();
        var root=KilnTown();var land=All<Terrain>().Single();var mat=land.materialTemplate;
        if(!mat.HasProperty("_KilnWear")||AssetDatabase.GetAssetPath(mat)!=Folder+"Highland.mat")throw new InvalidOperationException("Check terrain material");
        const int n=2048;
        const float x0=330,z0=1220;
        // One texture fetch for contact/soot, packed clay, exposed rock
        // and the boundary feather. Trails are narrower than combat space.
        var mask=new float[n*n];var tread=new float[n*n];var stone=new float[n*n];
        void Stroke(Vector3 a,Vector3 b,float w,float strength,float[] channel=null){
            channel??=mask;
            var v=new Vector2(b.x-a.x,b.z-a.z);float sq=Max(v.sqrMagnitude,.001f);
            int i0=Max(0,FloorToInt((Min(a.x,b.x)-x0-w)*8)),i1=Min(n,CeilToInt((Max(a.x,b.x)-x0+w)*8));
            int j0=Max(0,FloorToInt((Min(a.z,b.z)-z0-w)*8)),j1=Min(n,CeilToInt((Max(a.z,b.z)-z0+w)*8));
            for(int j=j0;j<j1;j++)for(int i=i0;i<i1;i++){
                var u=new Vector2(x0+(i+.5f)/8-a.x,z0+(j+.5f)/8-a.z);
                float d=(u-v*Clamp01(Vector2.Dot(v,u)/sq)).magnitude;
                if(d>=w)continue;
                int index=j*n+i;
                float fringe=.5f+.46f*PerlinNoise(i*.026f,j*.026f)+.12f*PerlinNoise(j*.15f,i*.15f);
                float core=channel==tread?.31f:.09f;
                channel[index]=Max(channel[index],strength*Falloff(w*fringe,w*core,d));
            }
        }
        foreach(var lod in root.GetComponentsInChildren<LODGroup>()){
            var t=lod.transform;
            void Mark(float x,float z,float u,float v,float w,float strength,float[] target=null)=>
                Stroke(t.TransformPoint(x,0,z),t.TransformPoint(u,0,v),w*t.localScale.x,strength,target);
            switch(t.name){
                case "Roundhouse":case "DryingCourt":
                    Mark(0,0,0,0,9,.48f);
                    Mark(0,-8,.4f,8,3.35f,.66f,tread);
                    for(int i=0;i<16;i++){
                        if(i%8==0||i%8==7)continue;
                        float a=i*PI/8,b=a+PI/8;
                        Mark(6*Sin(a),6*Cos(a),6*Sin(b),6*Cos(b),2.9f,.85f);
                    }
                    if(t.name=="DryingCourt")Mark(3,.1f,1.6f,5,2.4f,.65f,tread);
                    break;
                case "MotherKiln":
                    Mark(0,0,0,0,9,.85f);
                    Mark(.2f,4,-.7f,7.4f,5.6f,.94f);
                    Mark(-.7f,6,-2,10,2,.68f);
                    Mark(0,5,4.7f,5.5f,2.1f,.76f);
                    Mark(-1,4,-1,8,4.1f,.67f,stone);
                    break;
                case "QuenchSpan":
                    foreach(int s in new[]{-1,1}){
                        Mark(21*s,-3,21*s,3,4,.56f);
                        Mark(22*s,0,26*s,0,4.6f,.93f,tread);
                    }
                    break;
                case "Stavewall":case "Breach":
                    Mark(-6,0,6,0,4.1f,.67f);
                    Mark(-4,1,5,1.5f,2.5f,.42f,stone);break;
                case "RibGate":
                    foreach(int s in new[]{-1,1})Mark(5.8f*s,-1,5.8f*s,1,5.1f,.83f);
                    break;
                case "Heelstones":Mark(-2,0,2,0,2,.62f);break;
                case "09 Bank work":case "Broken firing":break;
                default:Mark(-.74f,0,.74f,0,2.36f,.74f);break;
            }
        }
        foreach(var t in root.GetComponentsInChildren<Transform>().Where(t=>t.name is "Ochre seam" or "Fractured ochre")){
            float r=t.localScale.x;
            var d=t.right*r*.53f;
            Stroke(t.position-d,t.position+d,2.5f+t.localScale.z,.89f,stone);
            Stroke(t.position-d,t.position+d,3.7f+t.localScale.z,.69f);
        }
        for(int l=0;l<FurnaceLanes.Length;l++){
            var lane=FurnaceLanes[l];
            for(int i=0;i+3<lane.Length;i+=2){
                var p=new Vector3(lane[i],0,lane[i+1]);var q=new Vector3(lane[i+2],0,lane[i+3]);
                // The walkway casts shade on the pool. Road paint ends at the abutments.
                if((p-q).magnitude>39)continue;
                float width=l==0?5.8f:l==1?4.65f:l<=3?4.05f:3.24f;
                var dir=Vector3.Cross(Vector3.up,(q-p).normalized);
                float traffic=l<2?.95f:l<4?.78f:.62f;
                var mid=(p+q)*.5f+dir*(1.23f*Sin(.24f*p.x+.08f*q.z));
                Stroke(p,mid,width,traffic,tread);
                Stroke(mid,q,width*.91f,traffic,tread);
                foreach(float side in new[]{-1,1})
                    Stroke(p+dir*side*width*.64f,q+dir*side*width*.64f,2.44f,.38f);
            }
        }
        // Short desire lines connect the drying rack, clay jars and kiln sill.
        void Walk(float x,float z,float u,float v,float w)=>
            Stroke(new Vector3(x,0,z),new Vector3(u,0,v),w,.85f,tread);
        Walk(505,1272,501,1281,3);Walk(506,1274,513,1291,2.7f);
        Stroke(new Vector3(512,0,1310),new Vector3(513,0,1311),1.73f,.53f);
        Walk(513,1312,520,1311,2.3f);Walk(523,1313,531,1309,3.4f);
        Walk(526,1299,522,1302,2.6f);Walk(535,1323,530,1328,2.7f);
        Walk(522,1367,516,1372,2.4f);Walk(510,1378,518,1372,3);
        Walk(421,1376,413,1397,2.3f);Walk(440,1371,434,1364,3);
        Walk(441,1287,444,1287,2.1f);Walk(444,1287,454,1278,2.42f);
        Walk(486,1434,487,1423,3.3f);Walk(490,1431,486,1427,1.8f);
        var pixels=new Color32[n*n];
        byte Pack(float f)=>(byte)RoundToInt(255*Clamp01(f));
        for(int j=0;j<n;j++)for(int i=0;i<n;i++){
            int k=j*n+i;
            float x=x0+(i+.5f)/8,z=z0+(j+.5f)/8;
            float clod=PerlinNoise(i*.04f,j*.04f);
            float dust=PerlinNoise(i*.33f,j*.33f);
            float grain=.59f+clod*.6f+dust*.25f;
            float traffic=SmoothStep(0,1,Clamp01((tread[k]*grain-.07f)*1.28f));
            float fleck=Falloff(.52f,.83f,clod*.73f+dust*.27f);
            float gravel=stone[k]*(.49f+.86f*fleck)+.23f*fleck*(1-traffic);
            float contact=mask[k]*grain+.16f*fleck*KilnWeight(x,z);
            pixels[k]=new Color32(Pack(Min(.95f,contact)),Pack(traffic),Pack(gravel),Pack(KilnWeight(x,z)));
        }
        var texture=new Texture2D(n,n,TextureFormat.RGBA32,false,true);
        const string path=Kilns+"HearthWear.png";
        try{texture.SetPixelData(pixels,0);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());}
        finally{Object.DestroyImmediate(texture);}
        AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Default;
        importer.alphaSource=TextureImporterAlphaSource.FromInput;
        importer.sRGBTexture=false;importer.wrapMode=TextureWrapMode.Clamp;
        importer.mipmapEnabled=true;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
        mat.SetTexture("_KilnWear",AssetDatabase.LoadAssetAtPath<Texture2D>(path));mat.SetVector("_KilnArea",new Vector4(x0,z0,1/256f,1));
        EditorUtility.SetDirty(mat);AssetDatabase.SaveAssetIfDirty(mat);land.Flush();
    }
}}
