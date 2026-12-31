using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace ClassicStudy {
public static partial class Atlas {
    [MenuItem(Menu+"Redwater/Check material scale")]
    static void InspectRedwater(){
        CheckScene();
        ground=All<Terrain>().Single().terrainData;
        var town=GameObject.Find(RedwaterRoot).transform;
        var set=town.Find("Households");
        string dir=RoomWork+"Scale/";
        Directory.CreateDirectory(dir);
        using var log=new StreamWriter(dir+"Scale.txt");
        var yards=GameObject.Find(CourtRoot+"/Household yards");
        foreach(Transform yard in yards.transform){
            var stores=yard.Find("Stores");
            if(!stores)continue;
            foreach(Transform item in stores)
                log.WriteLine($"{yard.name} {item.name} {item.position:F2} {BoundsOf(item.gameObject).size:F2}");
        }
        foreach(Transform t in GameObject.Find(CourtRoot+"/"+CourtGroup).transform){
            if(t.name.Contains("tally")||t.name.Contains("minutes")||t.name.Contains("roster")||t.name.Contains("sale"))
                log.WriteLine($"{t.name} {t.position:F2}, {t.eulerAngles.y}, {BoundsOf(t.gameObject)}");
        }
        foreach(Transform t in set)log.WriteLine($"Households {t.name} {BoundsOf(t.gameObject)}");
        foreach(var model in set.GetComponentsInChildren<MeshFilter>().GroupBy(m=>AssetDatabase.GetAssetPath(m.sharedMesh))){
            log.WriteLine(model.Key);
            MeasureCourt(model.ToArray(),log,true);
        }
        MeasureCourt(town.Find(RedwaterWorks).GetComponentsInChildren<MeshFilter>()
            .Where(m=>AssetDatabase.GetAssetPath(m.sharedMesh).StartsWith(RedwaterArt)||AssetDatabase.GetAssetPath(m.sharedMesh).StartsWith(CourtArt))
            .ToArray(),log);
        foreach(int i in new[]{0,6}){
            var house=HousesOfRedwater()[i];
            log.WriteLine(house.name);
            MeasureCourt(house.GetComponentsInChildren<MeshFilter>(),log,true);
        }
        using(var nav=new StreamWriter(dir+"Arcade.txt")){
            NavMesh.SamplePosition(Ground(1060,1120),out var origin,.8f,-1);
            var route=new NavMeshPath();
            for(int j=0;j<19;j++){
                float z=1125.5f+j*.5f;
                nav.Write(z.ToString("F1")+" ");
                for(int i=0;i<25;i++){
                    float x=1083.5f+.5f*i;
                    bool found=NavMesh.SamplePosition(new Vector3(x,33.582f,z),out var b,.26f,-1);
                    if(found)NavMesh.CalculatePath(origin.position,b.position,-1,route);
                    nav.Write(!found?'.':route.status==NavMeshPathStatus.PathComplete?'+':'!');
                }
                nav.WriteLine();
            }
            foreach(var hit in Physics.OverlapBox(new Vector3(1088,34.7f,1130.45f),new Vector3(1.46f,1,.3f)))
                nav.WriteLine($"{hit.name} {hit.bounds}");
        }
        foreach(var item in set.GetComponentsInChildren<Collider>()){
            var b=item.bounds;
            var ext=b.extents*.77f;
            foreach(var hit in Physics.OverlapBox(b.center,ext,Quaternion.identity,~0,QueryTriggerInteraction.Ignore)){
                if(hit==item||hit is TerrainCollider)continue;
                log.WriteLine($"Check fit {item.transform.parent.name} {item.name} at {b.center} touches {hit.name}");
            }
        }
        foreach(var c in Physics.OverlapSphere(new Vector3(1088,34.73f,1131.75f),1.48f))
            log.WriteLine($"Arcade {c.name} {c.bounds}, trigger {c.isTrigger}, layer {c.gameObject.layer}");
        WithScaleCamera(dir,log,F=>{
            F("Approach",1118,1115,-45,4,8.5f);
            F("Water",1063,1124,42,12,6.3f);
            F("Well",1073,1133,211,13,4.6f);
            F("Court",1063,1133,9,10,5.6f);
            F("Cloth",1077,1136,46,11,5.8f);
            F("Kitchen",1041,1131,-21,9,5.2f);
            F("Entry",1052,1121,55,10,8.5f);
            F("Market",1075,1111,143,11,6.5f);
            F("WestGate",997,1115,-26,2,7.2f);
            F("Yard",1094,1106,184,10,7.5f);
            F("Oathfire",2104,460.22f,91,12,3.91f,.74f);
            F("OathCloth",2035.1f,461,286,11,3.1f,.675f);
            F("Council",1065.53f,1145.43f,38,11,2.82f,.75f);
            F("Stores",1110,1092.52f,32,12,3.68f,.83f);
            F("Inn",1020.12f,1132.8f,37,12,2.58f,.72f);
            F("Smith",1040.63f,1093,162,12,3.61f,.84f);
            F("Lodge",991,1124,16,9,4.14f,.57f);
            F("Bank",1093.54f,1135,86,10,4.5f,.57f);
            F("Trade",1087.56f,1141.66f,51,11,2.931f,.57f);
            F("Stair",1087,1133,166,13,3.6f,.57f);
            F("Canyon",1035,1126,-47,5,7.15f);
            F("South",1063,1097,181,4,6.8f);
            F("Apprentices",1063,1086,218,9,3.17f,.84f);
            F("West",1016,1111,209,4,6);
            F("North",1035,1172,218,4,7);
            F("Caravan",1083.23f,1112.76f,137,11,7);
            F("PassRoad",1039,1177,226,0,8);
            F("Road",1131,1094,-45,-3,6);
            F("CartOffice",1084.85f,1083.59f,200,12,2.63f,.658f);
            F("Lane",1045,1117,67,11,7.3f);
            F("Porch",1060,1130,12,4,6);
            F("Load",1109,1092.29f,29,11,3.04f,.823f);
            F("EastRoad",1125,1100,-44,2,8.5f);
            F("Wool",1079,1138,-9,10,4.85f);
            F("Counter",1096.525f,1135.375f,100,9,3.91f,.57f);
            F("Shipping",1092,1102,156,11,6);
        });
    }
}
}
