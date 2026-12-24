using System.Linq;
using NUnit.Framework;
using RPGClone.Characters;
using RPGClone.Player;
using UnityEditor;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public class MMOCharacterMotionTests
    {
        const string Prefix = "Assets/Player/Animations/Clips/CharacterTest_";
        static readonly string[] Keys = { "SwimIdle", "Swim", "SwimBackwards", "Walk", "Loot", "SitGroundDown",
            "SitGroundUp", "Death", "UseStandingStart", "UseStandingLoop" };
        static AnimationClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AnimationClip>(Prefix + name + ".anim");
        static MMOPlayerLocomotionAnimationSet Set => AssetDatabase.LoadAssetAtPath<MMOPlayerLocomotionAnimationSet>(Prefix+"PlayerLocomotion.asset");
        static GameObject Model() => Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Player/Models/Idle.fbx"));

        [Test]
        public void RigBindingsLoopsAndSeatedEndpoints()
        {
            var model = Model();
            try
            {
                var runPaths = AnimationUtility.GetCurveBindings(Clip("Run")).Select(b=>b.path).Distinct().OrderBy(x=>x).ToArray();
                var bones = runPaths.Select(path=>model.transform.Find(path)).ToArray();
                Assert.AreEqual(35, bones.Length);
                Assert.IsTrue(bones.All(b=>b));
                Matrix4x4[] Pose(string key, float time)
                {
                    Clip(key).SampleAnimation(model,time);
                    return bones.Select(b=>b.localToWorldMatrix).ToArray();
                }
                void Match(Matrix4x4[] first, Matrix4x4[] last)
                {
                    for(int i=0;i<bones.Length;i++)
                        for(int j=0;j<16;j++) Assert.AreEqual(first[i][j],last[i][j],.0001f,bones[i].name);
                }
                foreach(var key in Keys)
                {
                    var clip = Clip(key);
                    CollectionAssert.AreEqual(runPaths, AnimationUtility.GetCurveBindings(clip).Select(b=>b.path).Distinct().OrderBy(x=>x).ToArray());
                    bool loop = key.StartsWith("Swim") || key == "Walk" || key == "UseStandingLoop";
                    Assert.AreEqual(loop,clip.isLooping,key);
                    if(loop) Match(Pose(key,0), Pose(key,clip.length));
                    for(int i=0;i<=10;i++)
                    {
                        Pose(key,clip.length*i/10);
                        foreach(var b in bones) Assert.IsTrue(float.IsFinite(b.position.sqrMagnitude));
                        if(key=="Walk") Assert.Greater(model.transform.Find("root/root.x/spine_01.x/spine_02.x/neck.x/head.x").position.y,.65f);
                    }
                }
                Match(Pose("SitGroundDown",Clip("SitGroundDown").length),Pose("SitGroundUp",0));
                Match(Pose("SitGroundUp",Clip("SitGroundUp").length),Pose("SitGroundDown",0));
                Match(Pose("UseStandingStart",Clip("UseStandingStart").length),Pose("UseStandingLoop",0));
                Assert.AreEqual(3.2f,Clip("Death").length,.0001f);
                Assert.AreEqual(.5f,Clip("UseStandingStart").length,.0001f);
                Assert.AreEqual(.78f,Clip("UseStandingLoop").length,.0001f);
                Assert.AreEqual(Clip("Walk"),Set.NpcWalk);
                Assert.AreEqual(Set.Run,Set.Walk);
                Assert.AreEqual(Clip("WalkBackwards"),Set.WalkBackwards);
                Assert.AreEqual(Clip("SwimIdle"),Set.GetSwimClip(Set.BaseController.animationClips.First(x=>x.name=="MMO_Idle"),1));
            }
            finally { Object.DestroyImmediate(model); }
        }

        [Test]
        public void EquippedAndStowedModelsCanUseTheAnimatedSkeleton()
        {
            var model = Model();
            var mesh = new Mesh();
            try
            {
                var skeleton=MMOSkinnedVisualBindingUtility.BuildSkeletonLookup(model.transform);
                int armor=0, weapons=0;
                string Normalize(string value)=>value.Replace("_","").Replace(".","").ToLowerInvariant();
                var sockets=skeleton.Keys.Select(Normalize).ToHashSet();
                foreach(var id in AssetDatabase.FindAssets("t:MMOEquipmentVisualDefinition",new[]{"Assets/_Project/Equipment"}))
                {
                    var def = AssetDatabase.LoadAssetAtPath<MMOEquipmentVisualDefinition>(AssetDatabase.GUIDToAssetPath(id));
                    if(!def.ModelPrefab) continue;
                    if(def.BindingMode == MMOEquipmentVisualBindingMode.AttachmentSocket)
                    {
                        foreach (string name in new[]{def.SocketName,def.StowedSocketName,def.CombatMovementSocketName})
                            Assert.IsTrue(sockets.Contains(Normalize(name)),def.name+" "+name);
                        weapons++;
                        continue;
                    }
                    var visual=Object.Instantiate(def.ModelPrefab);
                    try
                    {
                        foreach(var skin in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        {
                            Assert.IsTrue(MMOSkinnedVisualBindingUtility.TryRebind(skin,skeleton,out var missing),def.name+" "+string.Join(",",missing));
                            foreach(var key in Keys)
                            {
                                Clip(key).SampleAnimation(model,Clip(key).length*.73f);
                                skin.BakeMesh(mesh);
                                Assert.Greater(mesh.bounds.size.sqrMagnitude,0f,def.name+" "+key);
                                Assert.IsTrue(float.IsFinite(mesh.bounds.size.sqrMagnitude));
                            }
                            armor++;
                        }
                    }
                    finally { Object.DestroyImmediate(visual); }
                }
                Debug.Log($"Motion binding check passed on {armor} armor renderers and {weapons} weapon definitions.");
                Assert.Greater(armor,0);
                Assert.Greater(weapons,0);
            }
            finally { Object.DestroyImmediate(mesh); Object.DestroyImmediate(model); }
        }

        [Test]
        public void InteractionStatesKneelReverseHoldStandAndInterrupt()
        {
            var model=Model();
            try
            {
                var animator=model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                animator.runtimeAnimatorController=Set.BaseController;
                animator.Rebind();
                animator.Update(0);
                var type=typeof(MMOPlayerMotor).Assembly.GetType("RPGClone.Player.MMOGroundInteraction",true);
                var driver=System.Activator.CreateInstance(type,true);
                void Step(MMOGroundPose pose,int count,bool moving=false)
                {
                    type.GetMethod("Request").Invoke(driver,new object[]{pose});
                    for(int i=0;i<count;i++)
                    {
                        type.GetMethod("Tick").Invoke(driver,new object[]{animator,moving,false,.02f});
                        animator.Update(.02f);
                    }
                }
                var hip=model.transform.Find("root/root.x");
                Step(MMOGroundPose.Using,6,true);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Locomotion"));
                Step(MMOGroundPose.Using,12);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.UseStandingStart"));
                Step(MMOGroundPose.Standing,10);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Locomotion"));
                Step(MMOGroundPose.Using,120);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.UseStandingLoop"));
                Assert.Greater(animator.GetCurrentAnimatorStateInfo(0).normalizedTime,2);
                Step(MMOGroundPose.Standing,10);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Locomotion"));
                Step(MMOGroundPose.Using,40);
                Step(MMOGroundPose.Looting,1);
                Assert.IsTrue(animator.GetNextAnimatorStateInfo(0).IsName("Base Layer.Loot"));
                Step(MMOGroundPose.Looting,35);
                Step(MMOGroundPose.Standing,40);
                Step(MMOGroundPose.Looting,1);
                Assert.IsTrue(animator.GetNextAnimatorStateInfo(0).IsName("Base Layer.Loot"));
                Step(MMOGroundPose.Looting,35);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Loot"));
                Assert.Less(hip.position.y,.29f);
                Step(MMOGroundPose.Standing,12);
                Assert.Greater(hip.position.y,.31f);
                Step(MMOGroundPose.Standing,30);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Locomotion"));
                Step(MMOGroundPose.Seated,150);
                Assert.Less(hip.position.y,.15f);
                Step(MMOGroundPose.Standing,35);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.SitGroundUp"));
                Step(MMOGroundPose.Standing,90);
                foreach(var pose in new[]{MMOGroundPose.Seated,MMOGroundPose.Looting,MMOGroundPose.Using})
                {
                    Step(pose,115);
                    Step(pose,10,true);
                    Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Locomotion"));
                    Step(MMOGroundPose.Standing,5);
                }
            }
            finally { Object.DestroyImmediate(model); }
        }

        [Test]
        public void SwimDirectionAndBreachRespectMovementAxes()
        {
            for(int forward=-1;forward<=1;forward++)
            for(int side=-1;side<=1;side++)
            for(int vertical=-1;vertical<=1;vertical++)
            {
                var input = new MMOInputState(forward,side,0,false,false,false,Vector2.zero,0,vertical>0,vertical<0);
                var v=MMOPlayerMotor.SwimDirection(input,0);
                Assert.LessOrEqual(v.magnitude,1.001f);
                var pitch=MMOPlayerLocomotionAnimator.SwimPitch(new Vector2(v.x,v.z),v.y,.05f);
                if(side==0 && forward==0 || vertical==0) Assert.AreEqual(0,pitch);
                else Assert.AreEqual(forward<0 ? vertical : -vertical,System.Math.Sign(pitch));
            }
            Assert.IsTrue(MMOPlayerMotor.CanSurfaceJump(.01f,false,false,true));
            Assert.IsFalse(MMOPlayerMotor.CanSurfaceJump(.5f,false,false,true));
            Assert.IsFalse(MMOPlayerMotor.CanSurfaceJump(0,false,false,false));
            Assert.IsFalse(MMOPlayerMotor.CanSurfaceJump(0,false,true,true));
            Assert.IsFalse(MMOPlayerMotor.CanSurfaceJump(0,true,false,true));
        }
    }
}
