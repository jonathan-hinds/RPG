using UnityEngine;
using UnityEditor;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Vfx;
using System.IO;
using System.Linq;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;

namespace RPGClone.EditorTools
{
    // Art review only. No character, session, input, combat or network components are driven here.
    public sealed class TotemCapture
    {
        const string Dir = "Temp/Totems/";
        const int Fps=30;
        GameObject rig, model;
        Camera cam;
        AncestralPoleView view;
        RenderTexture target;
        Texture2D pixels;
        AnimationClip idle,run,cast,walk;
        TotemPole pole;
        TotemMotion motion = new();
        int frame, shot;
        bool proof;
        Vector3 origin;
        float heading;
        static TotemCapture current;

        [MenuItem("Tools/RPG Clone/Totems/Sample")]
        static void Sample() => Begin(true);
        [MenuItem("Tools/RPG Clone/Totems/Capture")]
        static void Capture() => Begin(false);

        static void Begin(bool sample)
        {
            if(current!=null || Application.isPlaying) return;
            current=new TotemCapture{ proof=sample };
            try { current.Setup(); EditorApplication.update+=current.Step; }
            catch { current.Stop(); throw; }
        }

        void Setup()
        {
            Directory.CreateDirectory(Dir);

            var p=Object.FindFirstObjectByType<Player.MMOPlayerMotor>(FindObjectsInactive.Include);
            var visual=p.GetComponentInChildren<Animator>(true);
            rig=new GameObject("Totem review"){hideFlags=HideFlags.HideAndDontSave};
            view=rig.AddComponent<AncestralPoleView>();
            model=Object.Instantiate(visual.gameObject,rig.transform,false);
            model.SetActive(true);
            model.GetComponent<Animator>().enabled=false;
            model.name="Character Visual";
            var original=model.GetComponentsInChildren<SkinnedMeshRenderer>();
            var style=rig.AddComponent<MMONpcVisualAuthoring>();
            var looks=Resources.Load<MMOCharacterAppearanceCatalog>("RPGClone/Character_Appearance_Catalog");
            MMOEquipmentVisualDefinition Gear(string name)=>AssetDatabase.LoadAssetAtPath<MMOEquipmentVisualDefinition>(
                $"Assets/_Project/Equipment/Armor/Cloth/{name}/EV_{name.Replace(" ","_")}.asset");
            style.Configure(looks,looks.DefaultHairstyleId,looks.DefaultFaceId,
                Gear("Astral Seer Vestments"),Gear("Starwoven Handwraps"),Gear("Astral Seer Trousers"),Gear("Celestial Sandals"));
            foreach (var r in original) r.enabled=false;
            foreach (var r in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!r.enabled)continue;
                var o=new GameObject("Review skin");
                o.transform.SetParent(r.transform,false);
                o.transform.localScale=one;
                var mesh=new Mesh();
                o.AddComponent<MeshFilter>().sharedMesh=mesh;
                var draw=o.AddComponent<MeshRenderer>();
                draw.sharedMaterials=r.sharedMaterials;
                var block=new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                draw.SetPropertyBlock(block);
                r.enabled=false;
                skins.Add((r,mesh));
            }
            idle=Clip("Idle"); run=Clip("Run"); cast=Clip("Cast"); walk=Clip("Walk");
            cam=new GameObject("Review lens"){hideFlags=HideFlags.HideAndDontSave}.AddComponent<Camera>();
            cam.enabled=false;
            cam.nearClipPlane=.03f;
            cam.farClipPlane=105;
            cam.clearFlags=CameraClearFlags.Skybox;
            cam.fieldOfView=34;
            var data=cam.GetUniversalAdditionalCameraData();
            data.requiresDepthTexture=true;
            data.renderPostProcessing=true;
            target=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);
            pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
            cam.targetTexture=target;
            origin=new Vector3(2072,49,499);
            if(File.Exists(Dir+"stage.txt"))
            {
                var args=File.ReadAllText(Dir+"stage.txt").Trim().Split(' ').Select(float.Parse).ToArray();
                origin=new Vector3(args[0],args[1],args[2]);
                heading=args[3];
            }
            File.WriteAllText(Dir+"capture.log","Starting\n");
            Reset();
        }
        static AnimationClip Clip(string id)=>AssetDatabase.LoadAssetAtPath<AnimationClip>(
            $"Assets/Player/Animations/Clips/CharacterTest_{id}.anim");
        readonly System.Collections.Generic.List<(SkinnedMeshRenderer skin,Mesh mesh)> skins=new();
        void Stop()
        {
            EditorApplication.update-=Step;
            if(cam) Object.DestroyImmediate(cam.gameObject);
            foreach (var pair in skins) Object.DestroyImmediate(pair.mesh);
            if(view)view.ReleaseGeometry();
            if(rig) Object.DestroyImmediate(rig);
            if(target) Object.DestroyImmediate(target);
            if(pixels) Object.DestroyImmediate(pixels);
            current=null;
            File.AppendAllText(Dir+"capture.log","Stopped\n");
        }
        Vector3 Ground(Vector3 pos)
        {
            var terrain=Terrain.activeTerrain;
            if(terrain)pos.y=terrain.SampleHeight(pos)+terrain.transform.position.y;
            return pos;
        }
        void Reset()
        {
            pole=default;
            frame=0;
            motion.Reset(Ground(origin),10);
            if (shot==1 || shot==2 || shot==4)
            {
                foreach(int i in new[]{2,0,3,1})pole.Summon(i,2);
                pole.anchor=Ground(origin)+TotemPole.Offset(heading);
                pole.planted=true;
                pole.yaw=heading;
                pole.changedAt=4;
            }
        }
        void Step()
        {
            try
            {
                for(int j=0;j<(proof?28:4);j++)
                {
                    Render();
                    frame++;
                    if(frame>=Fps*(shot==0?10:shot==1?7:shot==2?13:shot==3?12:9))
                    {
                        File.AppendAllText(Dir+"capture.log",$"Shot {shot} complete\n");
                        if(++shot>4){ Stop();return; }
                        Reset();
                    }
                }
            }
            catch(System.Exception e){File.AppendAllText(Dir+"capture.log",e.ToString());Stop();}
        }
        void Render()
        {
            float t=(float)frame/Fps;
            double now=10+frame/(double)Fps;
            var rot=Quaternion.Euler(0,heading,0);
            float travel=shot==2?4.25f*Clamp(t-2,0,6):shot==3?4.25f*Min(t,7):shot==4?1.38f*Clamp(t-.5f,0,4):0;
            float shuffle=shot==2 && t<2?.34f*Sin(t*PI):0;
            var pos=Ground(origin+rot*new Vector3(shuffle,0,travel));
            rig.transform.SetPositionAndRotation(pos,rot);
            if(shot==0 && frame%60==0 && frame<=180)pole.Summon(frame/60,now);
            if(shot==3 && frame%54==0 && frame<=162)pole.Summon(new[]{3,1,0,2}[frame/54],now);
            if(shot==1 && (frame==36 || frame==114 || frame==159))pole.Summon(0,now);
            motion.Step(ref pole,pos,heading,now);
            bool moving=shot==2 && t>=2 && t<8 || shot==3 && t<7 || shot==4 && t>.5f && t<4.5f;
            var clip=moving?(shot==4?walk:run):now-pole.castAt<.59?cast:idle;
            clip.SampleAnimation(model,clip==cast?(float)(now-pole.castAt)%clip.length:t%clip.length);
            var focus=pos+rot*new Vector3(.82f,1.31f,-.53f);
            var eye=new Vector3(1.23f,1.18f,-5.54f);
            if(shot==0)
            {
                float zoom=SmoothStep(0,1,t/6);
                focus=pos+rot*Vector3.Lerp(new Vector3(1.25f,.84f,-.84f),new Vector3(1.17f,1.44f,-.86f),zoom);
                eye=Vector3.Lerp(new Vector3(.12f,.51f,-3.76f),new Vector3(1.21f,.68f,-5.91f),zoom);
            }
            if(shot==1)
            {
                focus=pos+rot*new Vector3(1.44f,1.45f,-.94f);
                eye=Quaternion.Euler(0,-26+6*t,0)*new Vector3(0,.56f,-5.98f);
            }
            if(shot==2)
            {
                float wide=SmoothStep(0,1,(t-2)/3)*(1-SmoothStep(0,1,(t-5.5f)/1.15f));
                focus+=rot*new Vector3(0,0,-7.53f*wide);
                eye=Vector3.Lerp(new Vector3(-1.12f,1.52f,-6.88f),new Vector3(15.1f,6.4f,-3.6f),wide);
            }
            cam.transform.position=focus+rot*eye;
            cam.transform.LookAt(focus);
            if(shot==3)
            {
                focus=pos+rot*new Vector3(1.02f,1.59f,-.68f);
                cam.transform.position=focus+rot*new Vector3(-.57f,1.15f,-7.14f);
                cam.transform.LookAt(focus);
            }
            if(shot==4)
            {
                float pan=SmoothStep(0,1,(t-4.15f)/.95f);
                focus=Ground(origin+rot*new Vector3(1.2f,0,-.94f+travel*pan))+up*(1.5f+.42f*SmoothStep(0,1,(t-3.7f)/.52f)*(1-SmoothStep(0,1,(t-5)/2)));
                cam.transform.position=focus+rot*new Vector3(-.7f,.6f,-7.16f);
                cam.transform.LookAt(focus);
            }
            view.Draw(pole,now,1f/Fps,cam);
            if(proof && !(shot==0 ? new[]{9,41,100,108,141,208,279}.Contains(frame) :
                shot==1 ? new[]{24,45,91,195}.Contains(frame) : new[]{28,123,151,160,175,217,290,344,379}.Contains(frame)))return;
            foreach(var pair in skins) pair.skin.BakeMesh(pair.mesh,true);
            var previous=RenderTexture.active;
            try
            {
                cam.Render();
                RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,1280,720),0,0,false);
                File.WriteAllBytes(Dir+$"{shot}_{frame:D4}.jpg",pixels.EncodeToJPG(94));
            }
            finally {RenderTexture.active=previous;}
        }
    }
}
