using System.Linq;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ClassicStudy {
public static partial class Atlas {
    // The graded road and occupied floors stay at their original elevations.
    // Slide the highland banks into the uphill side of existing boundary walls.
    static void RedwaterLand(Terrain terrain,Transform town,Transform court){
        var sites=town.GetComponentsInChildren<Transform>()
            .Where(t=>t.name.StartsWith("House") && t.parent.name.Length>2 && char.IsDigit(t.parent.name[0])
                || t.name=="CrossroadsTradingHall" || t.name=="WayfarersLodge"
                || t.parent==court && t.name.EndsWith(" watch"))
            .Select(t=>BoundsOf(t.gameObject)).Where(b=>b.size.y>7).ToArray();
        if(sites.Length!=11)throw new System.InvalidOperationException("Check Redwater building extents: "+sites.Length);
        float Clearance(float x,float z){
            float d=100;
            foreach(var b in sites)
                d=Min(d,Max(Abs(x-b.center.x)-b.extents.x,Abs(z-b.center.z)-b.extents.z));
            return d;
        }
        float Bank(float x,float z){
            float Rise(float a,float b,float w,float d,float h){
                float u=(x-a)/w,v=(z-b)/d;
                float f=Clamp01(1-u*u-v*v);
                return h*f*f;
            }
            float level=
                // West road, inn orchard and the old pass wall.
                Rise(981,1133,10,13,1.64f)+Rise(994,1141,19,9,1.93f)
                +Rise(1009,1149,14,20,2.22f)+Rise(1009,1131,5,11,.63f)
                +Rise(1024,1149,16,7,1.07f)+Rise(1035,1147,8,7,.86f)
                +Rise(1018,1171,13,11,1.48f)+Rise(1026,1176,9,9,.73f)
                // Bones emerge from a single spur, with a saddle behind the council wall.
                +Rise(1056,1159,10,12,1.55f)+Rise(1067,1165,15,13,2.34f)
                +Rise(1083,1159,14,10,1.27f)+Rise(1097,1157,14,12,2.56f)
                +Rise(1109,1144,16,10,1.18f)+Rise(1119,1135,13,16,2.17f)
                +Rise(1123,1121,11,8,1.48f)+Rise(1129,1117,10,6,.65f)
                // Below the smithy and behind the caravan sheds.
                +Rise(995,1099,14,9,1.62f)+Rise(1005,1087,12,16,2.05f)
                +Rise(1016,1081,16,9,1.36f)+Rise(1035,1078,18,8,1.51f)
                +Rise(1048,1085,9,12,.61f)+Rise(1067,1071,11,7,.92f)
                +Rise(1086,1070,17,10,1.77f)+Rise(1102,1077,16,9,1.69f)
                +Rise(1122,1088,9,12,1.31f)
                // Eroded shoulders at the yard walls and a little fill against the fence ends.
                +Rise(1073,1087,4,11,.42f)+Rise(1054,1085,4,12,.46f)
                +Rise(1096,1083,5,9,.53f)+Rise(1078,1097,6,3.4f,.39f)
                +Rise(1092,1122,9,3,.36f)+Rise(1053,1144,4,10,.48f)
                +Rise(1019,1106,7,3.7f,.36f)+Rise(1049,1108,6,3.8f,.35f)
                +Rise(1076,1145,5,6,.71f)+Rise(1033,1143,7,4,.49f)
                +Rise(1071,1135,4,3,.27f)+Rise(1109,1101,5,3,.29f);
            return Min(2.75f,level*(.82f+.4f*PerlinNoise(x*.19f,z*.19f)))
                *Falloff(.04f,3.4f,Clearance(x,z));
        }
        const int left=646,bottom=703,width=116,depth=90;
        var h=ground.GetHeights(left,bottom,width,depth);
        for(int j=0;j<depth;j++)for(int i=0;i<width;i++)
            h[j,i]+=Bank((left+i)*1.5f,(bottom+j)*1.5f)/ground.size.y;
        ground.SetHeights(left,bottom,h);

        // Read the same traffic field used by the shader. Keep the road, market
        // floors, working fronts and graveyard clear of brush.
        float pitch=ground.size.x/ground.detailWidth;
        int sx=FloorToInt(973/pitch),sz=FloorToInt(1060/pitch);
        var marks=System.IO.File.ReadAllBytes(RedwaterData);
        for(int k=0;k<3;k++){
            var layer=ground.GetDetailLayer(sx,sz,61,46,k);
            for(int j=0;j<46;j++)for(int i=0;i<61;i++){
                float x=(sx+i+.5f)*pitch,z=(sz+j+.5f)*pitch;
                float gap=Clearance(x,z);
                int pixel=4*(FloorToInt((z-1024)*2048/192)*2048+FloorToInt((x-964)*2048/192));
                if(marks[pixel+3]<95)continue;
                bool market=Abs(x-1039)<6.8f&&Abs(z-1135)<5.5f ||
                    Abs(x-1035)<6&&Abs(z-1107)<5 || Abs(x-1079)<7&&Abs(z-1105)<6.5f;
                if(market || marks[pixel+1]>70 || gap<(k==0?1.32f:2.95f)){
                    layer[j,i]=0;
                    continue;
                }
                float cover=Bank(x,z);
                float n=PerlinNoise(.28f*x,.21f*z);
                if(cover>.06f || gap<4.3f && n>.42f){
                    if(k==0)layer[j,i]=Max(layer[j,i],RoundToInt((cover>.24f?11:5)+10*n));
                    else if(cover>.12f && n>.41f && k==1+(i/3+j/2)%2)layer[j,i]=Max(layer[j,i],3);
                }
            }
            ground.SetDetailLayer(sx,sz,k,layer);
        }
        terrain.Flush();
        EditorUtility.SetDirty(ground);

        // Outcroppings follow the high sides of the cuts. Bury the meshes
        // through the slope so their broad faces continue below the turf.
        var shelf=GameObject.Find("08 Stone/Scree/Weathered shelf");
        void Ledge(float x,float z,float a,float b,float height,float yaw,int variant){
            var obj=Object.Instantiate(shelf,court);
            obj.name="Exposed ironstone";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"Shelf "+variant+".asset");
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            obj.GetComponent<MeshCollider>().sharedMesh=mesh;
            var t=obj.transform;
            t.localScale=new(a,height,b);
            t.SetPositionAndRotation(Ground(x,z)-Vector3.up*(height*.16f),Quaternion.Euler(4,yaw,-7));
        }
        Ledge(1117,1126,4.1f,2.2f,2.45f,115,3);
        Ledge(1116,1122.8f,2.2f,1.62f,1.22f,138,1);
        Ledge(1115.2f,1121,1.23f,.9f,.83f,136,5);
        Ledge(1121,1137,5,3.8f,3,71,0);
        Ledge(1105,1148,3.7f,1.8f,1.75f,32,4);
        Ledge(1066,1158.4f,4.4f,2.05f,1.72f,-22,5);
        Ledge(1062.8f,1157,1.7f,1.1f,1.21f,-8,0);
        Ledge(1083,1156,3.8f,2.7f,1.48f,18,3);
        Ledge(1036,1148,3.45f,2,1.91f,-32,2);
        Ledge(1038.7f,1146.6f,1.51f,1,1.15f,152,0);
        Ledge(1009.4f,1133,2.25f,3.33f,1.53f,-7,2);
        Ledge(1003,1101,4.3f,2.2f,2.03f,13,4);
        Ledge(1004,1103,2.43f,1.24f,.89f,-20,2);
        Ledge(998,1098,3.43f,2.82f,2.53f,76,1);
        Ledge(1046,1078,3.85f,2.4f,1.53f,44,2);
        Ledge(1123,1093,2.4f,3.07f,1.42f,15,3);
        Ledge(1122,1095,1.3f,1.4f,.86f,54,1);
    }
}
}
