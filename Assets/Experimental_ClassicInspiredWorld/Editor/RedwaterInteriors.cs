using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ClassicStudy {
public static partial class Atlas {
    const string RoomWork=Work+"RedwaterRooms/";
    static Transform[] HousesOfRedwater(){
        return GameObject.Find(RedwaterRoot+"/Town quarters").transform.Cast<Transform>()
            .OrderBy(t=>t.name).SelectMany(t=>t.Cast<Transform>())
            .Where(t=>t.name.StartsWith("House")||t.name=="CrossroadsTradingHall"||t.name=="WayfarersLodge")
            .OrderBy(t=>t.parent.name).ThenBy(t=>t.position.x).ToArray();
    }

    static (Vector3 position,Quaternion rotation,float scale) RoomPose(Transform t,int i){
        if(i>=6)return (new Vector3(i==6?1090:991,33.582f,i==6?1135:1128),Quaternion.identity,1);
        var p=t.position;
        if(t.name=="HouseTwoStory")p=t.TransformPoint(new Vector3(0,.96f,0));
        else{
            var floor=t.GetComponentsInChildren<Collider>().Single(c=>c.name=="StoneFoundation");
            if(!floor.Raycast(new Ray(p+Vector3.up*3,Vector3.down),out var hit,4))
                throw new InvalidDataException("Missing room floor "+p);
            p.y=hit.point.y;
        }
        return (p,t.rotation,t.lossyScale.x);
    }

    [MenuItem(Menu+"Redwater/Survey floors")]
    static void RedwaterFloors(){
        CheckScene();
        Directory.CreateDirectory(RoomWork);
        var set=GameObject.Find(RedwaterRoot+"/Households");
        Physics.SyncTransforms();
        var houses=HousesOfRedwater();
        var go=EditorUtility.CreateGameObjectWithHideFlags("Interiors",HideFlags.HideAndDontSave,typeof(Camera));
        var cam=go.GetComponent<Camera>();cam.enabled=false;cam.nearClipPlane=.05f;cam.farClipPlane=480;cam.fieldOfView=71;
        try{
            string path=RoomWork+(set?"After/":"Before/");
            Directory.CreateDirectory(path);
            void Look(int i,string name,float x,float z,float yaw,float height=2.03f,float pitch=10){
                var room=RoomPose(houses[i],i);
                var p=room.position+room.rotation*new Vector3(x*room.scale,height,z*room.scale);
                cam.transform.SetPositionAndRotation(p,room.rotation*Quaternion.Euler(pitch,yaw,0));
                Shot(cam,path+name,1000,600);
            }
            Look(0,"council",.93f,3.96f,212);
            Look(0,"records",-4.8f,3.7f,151,7.76f);
            Look(0,"alcove",-4.12f,-1.32f,-90);
            Look(1,"inn",.93f,3.96f,212);
            Look(1,"beds",1.25f,4.33f,214,7.58f);
            Look(1,"pantry",-4.12f,-1.32f,-90);
            Look(2,"smith",-4.7f,0,93);
            Look(3,"guild",-4.87f,0,89,2.17f,6);
            Look(4,"caravan",.9f,3.88f,213);
            Look(4,"drivers",1.1f,4.4f,210,7.1f);
            Look(5,"warehouse",-4.47f,0,90);
            Look(6,"trade",-6.2f,0,90);
            Look(6,"registry",4.1f,.53f,94);
            Look(6,"registrySide",7.04f,-.26f,173);
            Look(6,"weaver",-.83f,4.31f,-38);
            Look(6,"dyes",-.9f,-4.28f,221);
            Look(7,"lodge",.45f,-7.68f,14,2.17f,4);
            Look(7,"kitchen",6.35f,-.44f,77);
            Look(7,"gallery",-3.42f,6.53f,88,6.37f);
            Look(7,"supper",-1.96f,-2.66f,33,2.4f,13);
            Look(6,"water",-29,-18.5f,29,2.27f,8);
            Look(6,"market",-21,-20,-132,2.5f,7);
            Look(6,"innFront",-48,-17,-44,2.64f,6);
            Look(6,"carters",5,-23.3f,-123,2.4f,8);
            Look(6,"cloth",-19,-13,43,2.2f,7);
            Look(6,"dispatch",-15,-21.5f,143,1.82f,7);
            Look(6,"notices",-23,-3,15,1.65f,8);
            Look(6,"basin",-12,-4.8f,-67,1.67f,13);
            Look(7,"service",7.53f,1.07f,145,2.02f,8);
            Look(7,"sleep",5.28f,2.28f,180,6.4f,16);
            Look(0,"map",-3.49f,3.94f,157,2.76f,26);
        }finally{
            Object.DestroyImmediate(go);
        }
    }
}
}
