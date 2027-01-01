using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using RPGClone.Characters;
using RPGClone.Crafting;
using RPGClone.Enemies;
using RPGClone.Inventory;
using RPGClone.Loot;
using RPGClone.Quests;
using RPGClone.Trainers;
using RPGClone.Vendors;
using Object = UnityEngine.Object;

namespace ClassicStudy
{
    public static partial class Sailwatch
    {
        static Transform field, town, homes;
        static Vector3 loft;
        static readonly List<Vector3> safe = new(), occupied = new();
        static string Stable(string label)=>Hash128.Compute("sailwatch/"+label).ToString();
        static Transform Group(Transform parent,string name)
        {
            var g=new GameObject(name).transform;
            g.SetParent(parent,false);
            return g;
        }
        static Vector3 Site(float x,float z,string label,float radius,bool spawn=false,float separation=0)
        {
            Physics.SyncTransforms();
            for(int i=0;i<=radius*radius*4;i++)
            {
                float r=Mathf.Sqrt(i)*.5f;
                var p=Ground(x+r*Mathf.Sin(i*2.4f),z+r*Mathf.Cos(i*2.4f));
                if(!NavMesh.SamplePosition(p,out var hit,1.1f,NavMesh.AllAreas))continue;
                if(Mathf.Abs(hit.position.y-p.y)>.65f)continue;
                p=Ground(hit.position.x,hit.position.z);
                if(spawn && (safe.Any(q=>(q-p).sqrMagnitude<36*36)||occupied.Any(q=>(q-p).sqrMagnitude<separation*separation)))continue;
                if(Physics.OverlapCapsule(p+Vector3.up*.85f,p+Vector3.up*1.8f,.78f,~0,QueryTriggerInteraction.Ignore)
                    .Any(c=>!(c is TerrainCollider)))continue;
                return p;
            }
            throw new Exception($"No clearance for {label} near {x}, {z}");
        }

        static Transform Prop(Transform parent,string art,Vector3 p,float yaw=0,float width=0,bool solid=false)
        {
            var src=GameObject.Find("03 Sailwatch").transform.Cast<Transform>().First(t=>t.name.Contains(art));
            var t=Object.Instantiate(src,parent);
            t.name=art;
            // The imported props have a -90 degree pitch. Rotate in world space about the up axis.
            t.SetPositionAndRotation(p,Quaternion.AngleAxis(yaw-src.eulerAngles.y,Vector3.up)*src.rotation);
            if(!solid)foreach(var c in t.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);
            var b=BoundsOf(t);
            if(width>0)t.localScale*=width/Mathf.Max(b.size.x,b.size.z);
            b=BoundsOf(t);
            t.position+=p-new Vector3(b.center.x,b.min.y+.055f,b.center.z);
            return t;
        }
        static Transform Court(Transform parent,string key,Vector3 p,float yaw=0,float scale=1,bool blue=false)
        {
            var asset=Read<GameObject>("Assets/Experimental_ClassicInspiredWorld/Oathfire/"+key+".fbx");
            var g=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);
            g.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
            g.transform.localScale=Vector3.one*scale;
            Atlas.DressKit(g,blue);
            void Box(Vector3 center,Vector3 size)
            {
                var c=g.AddComponent<BoxCollider>();
                c.center=center;
                c.size=size;
            }
            if(key=="DrapersRoof"){
                foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                    Box(new(x*4.58f,2.2f,z*3.78f),new(.82f,4.55f,.82f));
                Box(new(0,4.68f,0),new(10.7f,.38f,8.8f));
            }
            if(key=="HitchRail")Box(new(0,.7f,0),new(5.3f,1.48f,.62f));
            PrefabUtility.RecordPrefabInstancePropertyModifications(g.transform);
            return g.transform;
        }
        static Transform Shelf(Transform parent,Vector3 p,Vector3 size,float yaw,bool solid=false)
        {
            var t=Object.Instantiate(GameObject.Find("08 Stone/Scree/Weathered shelf").transform,parent);
            t.localScale=size;
            t.SetPositionAndRotation(p-Vector3.up*size.y*.13f,Quaternion.Euler(3,yaw,-7));
            if(!solid)Object.DestroyImmediate(t.GetComponent<MeshCollider>());
            return t;
        }
        static Transform Kit(Transform parent,string path,float x,float z,float yaw=0)
        {
            var asset=Read<GameObject>((path.StartsWith("Assets/")?path:"Assets/Experimental_ClassicInspiredWorld/"+path)+".prefab");
            var go=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);
            go.transform.SetPositionAndRotation(Ground(x,z),Quaternion.Euler(0,yaw,0));
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            return go.transform;
        }
        static Transform Dress(Transform parent,string title,string art,Vector3 p,bool interactive)
        {
            var t=Group(parent,title);
            t.position=p;
            void CampArt(string path,float yaw,float size)
            {
                var piece=Kit(t,path,p.x,p.z,yaw);
                piece.position=p;
                piece.localScale*=size;
                PrefabUtility.RecordPrefabInstancePropertyModifications(piece);
            }
            switch(art)
            {
                case "Drum":
                    CampArt("Bristlebacks/StretchingFrame",30,1);
                    break;
                case "Rack":
                    CampArt("Bristlebacks/SpearRest",19,.87f);
                    break;
                case "Bedding":
                    CampArt("Furnace/SleepingHide",47,.88f);
                    break;
                case "Cache":
                    Prop(t,"Rustic_Wooden_Crate",p,19,1.4f);
                    break;
                case "Drag":
                    CampArt("Bristlebacks/Drag",120,1);
                    break;
                case "Cart":
                    Prop(t,"Rustic_Wooden_Cart",p,38,4);
                    Prop(t,"Wooden_Barrel",p+new Vector3(1.4f,0,-1),22,.85f);
                    break;
                case "Nest":
                    CampArt("Furnace/SleepingHide",31,1.25f);
                    Court(t,"ClothStock",p+new Vector3(.28f,.13f,-.3f),17,.72f);
                    break;
                case "Tin":
                    CampArt("Furnace/SlipJars",15,1.15f);
                    break;
                case "Tracks":
                    Prop(t,"Campfire_Cauldron",p,24);
                    Prop(t,"Wooden_Bucket",p+new Vector3(1.34f,0,-.86f),-19);
                    break;
                case "Stone":
                    Shelf(t,p,new(2,1.5f,1.4f),27);
                    break;
                case "Trough":
                    CampArt("Bristlebacks/Offcuts",29,1);
                    Prop(t,"Wooden_Bucket",p+new Vector3(1.15f,0,.5f),40);
                    break;
                case "Scope":
                    Prop(t,"Barrel_of_Spears",p,0);
                    break;
                case "Flag":
                    CampArt("Bristlebacks/EmptyDrag",110,.93f);
                    break;
                case "Shutter":
                    CampArt("Furnace/MoldRack",0,1);
                    break;
                case "Scale":
                case "Ledger":
                    Prop(t,"Rustic_Wooden_Crate",p,0,1.7f);
                    float top=BoundsOf(t).max.y-p.y;
                    Court(t,"Ledgers",p+Vector3.up*top,12,.87f);
                    break;
                case "Bundle":
                    var caseTop=BoundsOf(Prop(t,"Rustic_Wooden_Crate",p,12,1.6f)).max.y;
                    Court(t,"ClothStock",new Vector3(p.x,caseTop,p.z),12,.85f);
                    break;
                default:throw new Exception(art);
            }
            if(interactive){
                var b=BoundsOf(t);
                var c=t.gameObject.AddComponent<BoxCollider>();
                c.center=b.center-p;
                c.size=b.size;
                c.isTrigger=true;
            }
            return t;
        }
    }
}
