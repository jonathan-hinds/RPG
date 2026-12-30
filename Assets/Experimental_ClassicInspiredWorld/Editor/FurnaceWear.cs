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
        var mask=new float[n*n];
        void Stroke(Vector3 a,Vector3 b,float w,float strength){
            var v=new Vector2(b.x-a.x,b.z-a.z);float sq=Max(v.sqrMagnitude,.001f);
            int i0=Max(0,FloorToInt((Min(a.x,b.x)-x0-w)*8)),i1=Min(n,CeilToInt((Max(a.x,b.x)-x0+w)*8));
            int j0=Max(0,FloorToInt((Min(a.z,b.z)-z0-w)*8)),j1=Min(n,CeilToInt((Max(a.z,b.z)-z0+w)*8));
            for(int j=j0;j<j1;j++)for(int i=i0;i<i1;i++){
                var u=new Vector2(x0+(i+.5f)/8-a.x,z0+(j+.5f)/8-a.z);
                float d=(u-v*Clamp01(Vector2.Dot(v,u)/sq)).magnitude;
                int index=j*n+i;
                mask[index]=Max(mask[index],strength*Falloff(w,.09f*w,d));
            }
        }
        foreach(var lod in root.GetComponentsInChildren<LODGroup>()){
            var t=lod.transform;
            void Mark(float x,float z,float u,float v,float w,float strength)=>Stroke(t.TransformPoint(x,0,z),t.TransformPoint(u,0,v),w*t.localScale.x,strength);
            switch(t.name){
                case "Roundhouse":case "DryingCourt":
                    Mark(0,0,0,0,10,.53f);
                    for(int i=0;i<16;i++){
                        if(i%8==0||i%8==7)continue;
                        float a=i*PI/8,b=a+PI/8;
                        Mark(6*Sin(a),6*Cos(a),6*Sin(b),6*Cos(b),2,.59f);
                    }
                    break;
                case "MotherKiln":
                    Mark(0,0,0,0,9,.81f);Mark(0,4,0,7,4,.8f);Mark(-.7f,6,-2,10,1.3f,.53f);break;
                case "QuenchSpan":
                    foreach(int s in new[]{-1,1})Mark(21*s,-3,21*s,3,4,.46f);break;
                case "Stavewall":case "Breach":Mark(-5.6f,0,5.6f,0,3,.52f);break;
                case "RibGate":foreach(int s in new[]{-1,1})Mark(5.8f*s,-1,5.8f*s,1,4.38f,.69f);break;
                case "Heelstones":Mark(-2,0,2,0,1.8f,.46f);break;
                default: Mark(-.72f,0,.72f,0,2.4f,.59f);break;
            }
        }
        foreach(var lane in FurnaceLanes)for(int i=0;i+3<lane.Length;i+=2){
            var p=new Vector3(lane[i],0,lane[i+1]);var q=new Vector3(lane[i+2],0,lane[i+3]);
            var dir=Vector3.Cross(Vector3.up,(q-p).normalized);
            foreach(float side in new[]{-1,1}){
                Stroke(p+dir*side*3.55f,q+dir*side*3.55f,2.6f,.23f);
                Stroke(p+dir*side*.86f,q+dir*side*.86f,.66f,.115f);
            }
        }
        var pixels=new byte[n*n];
        for(int j=0;j<n;j++)for(int i=0;i<n;i++){
            int k=j*n+i;float dust=.54f+PerlinNoise(i*.046f,j*.046f)*.61f+PerlinNoise(i*.33f,j*.33f)*.27f;
            pixels[k]=(byte)RoundToInt(255*Clamp01(1-mask[k]*dust));
        }
        var texture=new Texture2D(n,n,TextureFormat.R8,false,true);
        const string path=Kilns+"HearthWear.png";
        try{texture.SetPixelData(pixels,0);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());}
        finally{Object.DestroyImmediate(texture);}
        AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.SingleChannel;
        var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
        settings.singleChannelComponent=TextureImporterSingleChannelComponent.Red;importer.SetTextureSettings(settings);
        importer.sRGBTexture=false;importer.wrapMode=TextureWrapMode.Clamp;
        importer.mipmapEnabled=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        mat.SetTexture("_KilnWear",AssetDatabase.LoadAssetAtPath<Texture2D>(path));mat.SetVector("_KilnArea",new Vector4(x0,z0,1/256f,1));
        EditorUtility.SetDirty(mat);AssetDatabase.SaveAssetIfDirty(mat);land.Flush();
    }
}}
