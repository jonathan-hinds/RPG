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
    // Coordinates follow the Canyon Road and Quarry descent. Terrain weights,
    // clearance checks, foot traffic and the camera tour share the same bends.
    static readonly int[][] FurnaceLanes={
        new[]{566,1241,548,1260,526,1280,511,1294,501,1281,488,1266,476,1264,462,1277,442,1322,420,1320,402,1323,380,1320,359,1323},
        new[]{511,1294,528,1306,535,1325,528,1341,508,1357,502,1368,495,1368,449,1352,434,1364,412,1379,390,1378},
        new[]{501,1308,500,1329,505,1345,508,1357,518,1372,503,1397,486,1417,480,1437},
        new[]{434,1313,434,1332,442,1348,434,1364,446,1386,441,1401,424,1414},
        new[]{462,1277,453,1272,449,1257},
        new[]{501,1308,500,1281,488,1266,466,1255,449,1257},
        new[]{446,1386,461,1408,486,1417},
        new[]{501,1308,513,1308,528,1306},
        new[]{518,1372,533,1375,535,1392},
        new[]{453,1272,441,1269,424,1280,409,1276},
        new[]{434,1364,425,1358,412,1361,412,1379}
    };
    static float Falloff(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
    static float KilnWeight(float x,float z){
        float left=385+29*(1-Falloff(11,45,Abs(z-1320)));
        return Falloff(left,left+18,x)*Falloff(574,544,x)*Falloff(1236,1258,z)*Falloff(1456,1421,z);
    }
    static float Track(float x,float z){
        float d=99999;
        foreach(var lane in FurnaceLanes)
            for(int i=0;i+3<lane.Length;i+=2){
                float ax=lane[i],az=lane[i+1],dx=lane[i+2]-ax,dz=lane[i+3]-az;
                float f=Clamp01(((x-ax)*dx+(z-az)*dz)/(dx*dx+dz*dz));
                float u=x-ax-f*dx,v=z-az-f*dz;
                d=Min(d,u*u+v*v);
            }
        return Sqrt(d);
    }
    static readonly (float x,float z,float r,float h)[] KilnPads={
        (526,1280,11,61),(508,1267,10,60),(532,1296,9,62),
        (517,1321,10,64),(543,1322,10,63),(501,1327,6,64),
        (526,1361,10,71),(541,1387,10,70),(505,1382,9,70),
        (438,1280,10,64),(449,1327,7,64),(419,1333,7,64.02f),
        (421,1369,10,71),(444,1379,8,71),(413,1397,10,70),
        (487,1438,9,60),(392,1376,9,65)
    };
    static void CutPool(Terrain terrain,MMOWaterBody body){
        const int x0=246,z0=817,n=145,m=159;
        var heights=ground.GetHeights(x0,z0,n,m);
        float Wet(float x,float z)=>body.Fraction(new Vector3(x-471,0,z-1336));
        for(int j=0;j<m;j++)for(int i=0;i<n;i++){
            float x=(x0+i)*1.5f,z=(z0+j)*1.5f,mask=KilnWeight(x,z);
            if(mask<=0)continue;
            float level=64+7*Falloff(1332,1358,z)*Falloff(1426,1395,z)-4*Falloff(489,509,x)*Falloff(1306,1270,z)-4*Falloff(1394,1430,z);
            level+=1.26f*Sin(.122f*x+.079f*z)*Cos(z*.123f)+.74f*Sin(.18f*z);
            level+=3.7f*Falloff(16,0,Abs(x-517))*Falloff(14,0,Abs(z-1339));
            level=Lerp(level,64.01758f,Falloff(433,417,x)*Falloff(36,12,Abs(z-1320)));
            foreach(var p in KilnPads)
                level=Lerp(p.h,level,Falloff(p.r,p.r+9,new Vector2(x-p.x,z-p.z).magnitude));
            foreach(int deck in new[]{1310,1362})
                level=Lerp(deck==1310?64:71,level,Falloff(0,9,Max(Abs(x-471)-27,Abs(z-deck)-5)));
            float f=Wet(x,z);
            // The two ends run up to dry land. The cut side faces stay steep under both bridges.
            float edge=(f-1)*new Vector2(x-471,z-1336).magnitude/Max(.001f,f);
            float run=Lerp(2.52f,.39f,Falloff(28,46,Abs(z-1336)));
            if(f<1)level=body.Level-5.3f*(1-f*f);
            else level=Min(level,body.Level+edge*run);
            heights[j,i]=Lerp(heights[j,i],level/400,mask);
        }
        ground.SetHeights(x0,z0,heights);
        var map=ground.GetAlphamaps(x0,z0,n,m);
        for(int j=0;j<m;j++)for(int i=0;i<n;i++){
            float x=(x0+i+.5f)*1.5f,z=(z0+j+.5f)*1.5f,mask=KilnWeight(x,z);
            if(mask<=0)continue;
            float blot=PerlinNoise(x*.164f,z*.164f);
            float trail=Falloff(5.7f+blot*2,1.15f,Track(x,z))*(.68f+blot*.31f);
            float cut=Falloff(13,42,ground.GetSteepness(x/3072,z/3072));
            if(Wet(x,z)<1.16f)cut=Max(cut,.63f);
            float verge=(1-trail)*(.21f+.42f*PerlinNoise(x*.058f,z*.058f));
            float worn=(1-cut)*trail;
            map[j,i,0]=Lerp(map[j,i,0],verge*(1-cut-worn),mask);
            map[j,i,1]=Lerp(map[j,i,1],(1-verge)*(1-cut-worn),mask);
            map[j,i,2]=Lerp(map[j,i,2],cut,mask);
            map[j,i,3]=Lerp(map[j,i,3],worn,mask);
        }
        ground.SetAlphamaps(x0,z0,map);ground.SetBaseMapDirty();ground.alphamapTextures[0].Apply(true);
        EditorUtility.SetDirty(ground.alphamapTextures[0]);EditorUtility.SetDirty(ground);terrain.Flush();
    }
    static void SweepKilns(Transform root){
        float cell=3072f/ground.detailWidth;
        int x0=FloorToInt(375/cell),z0=FloorToInt(1230/cell),n=CeilToInt(209/cell),m=CeilToInt(233/cell);
        var feet=root.GetComponentsInChildren<LODGroup>().Select(o=>o.GetComponent<Renderer>().bounds).ToArray();
        for(int k=0;k<ground.detailPrototypes.Length;k++){
            var a=ground.GetDetailLayer(x0,z0,n,m,k);
            for(int j=0;j<m;j++)for(int i=0;i<n;i++){
                float x=(x0+i+.5f)*cell,z=(z0+j+.5f)*cell;
                if(KilnWeight(x,z)<=0)continue;
                if(Track(x,z)<4||Ground(x,z).y<55||ground.GetSteepness(x/3072,z/3072)>29||
                    feet.Any(b=>Abs(x-b.center.x)<b.extents.x+.6f&&Abs(z-b.center.z)<b.extents.z+.6f))a[j,i]=0;
            }
            ground.SetDetailLayer(x0,z0,k,a);
        }
        EditorUtility.SetDirty(ground);
    }
}}
