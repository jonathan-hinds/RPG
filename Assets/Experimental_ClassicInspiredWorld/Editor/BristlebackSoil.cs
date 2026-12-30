using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using RPGClone.Enemies;
using RPGClone.Quests;
using static UnityEngine.Mathf;

namespace ClassicStudy {
public static partial class Atlas {
    static float Sqr(float x)=>x*x;
    // Which way the access track leaves the clearing, and its bend before the fire.
    static readonly (int x,int z,int bend)[] Approaches={
        (7,-21,1),(22,-18,7),(21,-22,5),(23,-6,8),(-29,-10,-7),
        (-25,-20,-6),(-27,-6,-5),(19,-24,4),(26,-12,7),(-23,-18,-4),
        (-3,-16,-2),(6,-17,1),(14,-14,2),(-5,-16,0),(0,0,0)
    };
    static List<(Vector2 a,Vector2 b,float width)> Trails(int i){
        var lines=new List<(Vector2,Vector2,float)>();
        void Line(float width,params float[] points){
            for(int k=2;k<points.Length;k+=2)lines.Add((new Vector2(points[k-2],points[k-1]),new Vector2(points[k],points[k+1]),width));
        }
        var a=Approaches[i];
        if(i<10){
            Line(3.2f,a.x,a.z,a.bend,-1,0,6,0,11);
            Line(2.1f,0,10,5,9.5f,9,11);
            Line(1.85f,4,10,5,14,6,17);
            Line(1.6f,0,11,-2,14,-3,16);
            if(!SmallCamp(i)){
                Line(2.65f,0,8,-6,8,-12,6,-17,10,-18,14);
                Line(2.17f,-2,10,-7,14,-9,18,-8,24);
            }
            switch(i){
                case 0:Line(1.58f,-3,14,-8,9,-16,8);break;
                case 1:Line(2.8f,-11,13,-6,11,0,8,9,9,12,11);break;
                case 2:Line(3.8f,-25,-7,-9,2,0,4,8,2,22,-6);break;
                case 3:Line(1.56f,-17,-4,-6,4,0,10);break;
                case 4:Line(1.95f,-17,9,-8,5,5,6,13,8,20,7);break;
                case 5:Line(2.14f,-17,15,-16,19,-11,21);break;
                case 6:Line(1.65f,0,10,0,18);break;
                case 7:Line(2.03f,10,11,14,8,14,3,18,-5);break;
                case 8:Line(1.56f,-25,-1,-17,1,-8,6);break;
                case 9:Line(2.62f,1,4,6,3,11,-2,14,-16);break;
            }
        }else if(i<14){
            Line(2.35f,a.x,a.z,a.bend,-5,0,0,0,4);
            if(i%2==0)Line(1.73f,0,-2,-5,-1,-10,2);
        }else{
            Line(4.3f,-36,1,-18,1,-9,0,0,1,13,0,28,0);
            Line(2.4f,-10,0,-6,-6,-1,-10,5,-11);
            Line(2,-17,0,-12,7,-9,11);
        }
        return lines;
    }
    static float Tread(List<(Vector2 a,Vector2 b,float width)> lines,Vector2 p){
        float top=0;
        foreach(var line in lines){
            var d=line.b-line.a;var q=p-line.a;
            float t=Clamp01(Vector2.Dot(q,d)/d.sqrMagnitude);
            float v=1-(q-t*d).sqrMagnitude/Sqr(line.width);
            top=Max(top,v);
        }
        return top;
    }
    static void PaintSite(int i,Transform group,Color32[] atlas,Vector3[] guards,bool detail){
        const int n=512;
        var s=Camps[i];var yaw=Quaternion.Euler(0,-s.yaw,0);
        var trail=Trails(i);
        var feet=new List<(Vector2 center,float radius,float darkness)>();
        void Foot(Vector3 p,float radius,float darkness)=>feet.Add((new Vector2(p.x-s.x,p.z-s.z),radius,darkness));
        foreach(Transform t in group){
            if(!t.name.StartsWith("Meshy_AI"))continue;
            var b=BoundsOf(t.gameObject);
            var p=b.center;
            if(t.name.Contains("Canopy")||t.name.Contains("Timber_Plat")){
                bool roof=t.name.Contains("Canopy");float scale=t.localScale.x/(roof?130:160);
                Foot(p,7.5f*scale,.45f);
                foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                    Foot(p+Quaternion.Euler(0,t.eulerAngles.y,0)*new Vector3(x*4,0,z*(roof?3.32f:3.75f))*scale,1.25f,.83f);
            }else if(t.name.Contains("Barrica")){
                for(int k=-2;k<=2;k++)Foot(p+Quaternion.Euler(0,t.eulerAngles.y,0)*Vector3.right*k,1.6f,.68f);
            }else if(t.name.Contains("Cauldron")){
                Foot(p,3.62f,.68f);Foot(p,1.84f,.99f);
            }else Foot(p,t.name.Contains("Skull")?3.95f:1.97f,.74f);
        }
        foreach(Transform t in group.Find(Dressed)){
            if(t.name is "Lair" or "LeanTo"){
                Foot(t.position,5.12f,.65f);
                var mouth=InCamp(i,t.position-t.forward*2.6f);
                var end=InCamp(i,t.position-t.forward*7.8f);
                trail.Add((new Vector2(mouth.x,mouth.z),new Vector2(end.x,end.z),2.2f));
            }
            if(t.name is "Thornwork" or "StretchingFrame"){
                for(int k=-2;k<=2;k++)Foot(t.position+t.right*k,1.86f,.54f);
            }
            if(t.name is "Quills" or "RibLash" or "SleepingHide" or "Exposed ochre")
                Foot(t.position,t.name=="Exposed ochre"?t.localScale.x*1.38f:2.1f,.71f);
        }
        if(i==14){Foot(Ground(2489,710),4,.72f);Foot(Ground(2490,734),6,.63f);}
        float Shade(Vector2 p){
            float mask=0;
            foreach(var f in feet){
                float weight=1-(f.center-p).sqrMagnitude/Sqr(f.radius);
                if(weight>0)mask=Max(mask,weight*weight*f.darkness);
            }
            return mask;
        }
        byte Pack(float value)=>(byte)RoundToInt(Clamp01(value)*255);
        Vector2 Local(float x,float z){
            var p=yaw*new Vector3(x,0,z);return new Vector2(p.x,p.z);
        }
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            var p=new Vector2((x+.5f)*80/n-40,(y+.5f)*80/n-40);
            float edge=SmoothStep(0,1,(37-p.magnitude)/6);
            if(edge<=0)continue;
            var a=Local(p.x,p.y);
            float chunks=PerlinNoise(110+p.x*.48f,i*37+55+p.y*.48f);
            float broad=PerlinNoise(145+p.x*.16f,i*31+47+p.y*.16f);
            float grit=PerlinNoise(300+p.x*1.73f,143+p.y*1.73f);
            var q=a+new Vector2(chunks-.5f,broad-.5f)*1.72f;
            float tread=Tread(trail,q);
            BankAt(i,q.x,q.y,out float stone);
            float dark=Shade(p);
            float apron=i>=10?1-Sqr(a.x/13)-Sqr(a.y/11):
                1-Sqr((a.x+(SmallCamp(i)?-4:2))/(SmallCamp(i)?21:30))-Sqr((a.y-10)/21);
            float fan=Clamp01(apron*1.8f+(broad-.5f)*.77f);
            float weight=Max(fan,Max(2*tread,Max(stone*1.65f,dark*4)));
            if(i==14&&a.x>-10)weight*=.65f;
            float grain=.51f+.47f*chunks+.42f*grit;
            float gravel=stone*(.25f+.73f*chunks)+.29f*Clamp01((chunks+grit-1.14f)*3);
            float stain=dark*grain+.17f*tread+.11f*(1-broad);
            atlas[(i/4*n+y)*2048+(i%4*n+x)]=new Color32(Pack(stain),Pack(tread*grain*1.39f),Pack(gravel),Pack(edge*Clamp01(weight)));
        }
        if(!detail)return;
        float cell=ground.size.x/ground.detailWidth;
        int cx=RoundToInt(s.x/cell)-14,cz=RoundToInt(s.z/cell)-14;
        var maps=Enumerable.Range(0,3).Select(k=>ground.GetDetailLayer(cx,cz,28,28,k)).ToArray();
        for(int y=0;y<28;y++)for(int x=0;x<28;x++){
            var p=new Vector2((x+cx+.5f)*cell-s.x,(y+cz+.5f)*cell-s.z);
            var q=Local(p.x,p.y);
            float wx=p.x+s.x,wz=p.y+s.z;
            if(p.sqrMagnitude>34*34||Tread(trail,q)>.02f||Shade(p)>.16f)continue;
            float density=0;
            foreach(var b in CampBanks[i])
                density=Max(density,1-Sqr((q.x-b.x)/(b.rx+1))-Sqr((q.y-b.z)/(b.rz+2)));
            if(i<10){
                density=Max(density,1-Sqr((q.x-17)/8)-Sqr((q.y-5)/4));
                density=Max(density,1-Sqr((q.x-6)/9)-Sqr((q.y-22)/5));
                if(!SmallCamp(i))density=Max(density,1-Sqr((q.x+23)/8)-Sqr((q.y-6)/5));
                if((q-new Vector2(6,17)).magnitude<6||(!SmallCamp(i)&&((q-new Vector2(-9,24)).magnitude<6.8f||(q-new Vector2(-18,15)).magnitude<6.4f)))continue;
            }else if(i==14)density=Max(0,1-Sqr((q.x+14)/8)-Sqr((Abs(q.y)-12)/4));
            if(density<.12f||guards.Any(v=>Sqr(wx-v.x)+Sqr(wz-v.z)<20)||ground.GetSteepness(wx/3072,wz/3072)>26)continue;
            float noise=PerlinNoise(.28f*wx,.28f*wz);
            maps[0][y,x]=Max(maps[0][y,x],RoundToInt(16*density*(.5f+noise)));
            int kind=1+(i+x/4)%2;
            if(density+.53f*noise>1.01f&&maps[3-kind][y,x]==0)maps[kind][y,x]=Max(maps[kind][y,x],3);
        }
        for(int k=0;k<3;k++)ground.SetDetailLayer(cx,cz,k,maps[k]);
    }

    static Texture2D SaveCampMap(string name,Color32[] image,int n,bool lookup){
        var t=new Texture2D(n,n,TextureFormat.RGBA32,false,true);
        var path=CampArt+name+".png";
        try{t.SetPixels32(image);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());}
        finally{Object.DestroyImmediate(t);}
        AssetDatabase.ImportAsset(path);
        var cfg=(TextureImporter)AssetImporter.GetAtPath(path);
        cfg.sRGBTexture=false;cfg.mipmapEnabled=!lookup;cfg.wrapMode=TextureWrapMode.Clamp;
        cfg.npotScale=TextureImporterNPOTScale.None;
        cfg.filterMode=lookup?FilterMode.Point:FilterMode.Bilinear;
        cfg.textureCompression=lookup?TextureImporterCompression.Uncompressed:TextureImporterCompression.CompressedHQ;
        cfg.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static void BakeCampSoil(Terrain land,Vector3[] guards,bool details){
        var cells=new Color32[768*768];var pixels=new Color32[2048*2048];
        for(int i=0;i<Camps.Length;i++){
            var s=Camps[i];
            for(int y=s.z/4-10;y<=s.z/4+10;y++)for(int x=s.x/4-10;x<=s.x/4+10;x++){
                int k=y*768+x;
                int dx=4*x+40-s.x,dz=4*y+40-s.z;
                if(dx<0||dz<0||dx>76||dz>76)continue;
                float dist=Sqr(dx-38)+Sqr(dz-38);
                if(cells[k].a!=0&&dist>=Sqr(cells[k].r-38)+Sqr(cells[k].g-38))continue;
                cells[k]=new Color32((byte)dx,(byte)dz,(byte)i,255);
            }
            PaintSite(i,CampGroup(i),pixels,guards,details);
        }
        var mat=land.materialTemplate;
        mat.SetTexture("_CampCells",SaveCampMap("Cells",cells,768,true));
        mat.SetTexture("_CampSoil",SaveCampMap("Ground",pixels,2048,false));
        mat.SetFloat("_CampStrength",1);
        EditorUtility.SetDirty(mat);AssetDatabase.SaveAssetIfDirty(mat);land.Flush();
    }
}}

