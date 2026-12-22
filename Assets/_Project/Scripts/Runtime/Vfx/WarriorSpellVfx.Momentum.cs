using System.Collections.Generic;
using RPGClone.Player;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static RPGClone.Vfx.MageSpellRenderer;

namespace RPGClone.Vfx
{
    public sealed partial class WarriorSpellVfx
    {
        // One additive pass on the actual armor geometry. Share the rig and
        // mesh, never touch the source material or the character's animation.
        static Material gold;
        static readonly int BasePoint=Shader.PropertyToID("_BasePoint");
        static readonly int Pulse=Shader.PropertyToID("_Pulse");
        List<(Renderer source,Renderer overlay)> layers;
        MMOPlayerEquipmentVisuals equipment;
        MaterialPropertyBlock block;
        bool rebuild;

        void GearChanged(MMOPlayerEquipmentVisuals _) => rebuild=true;

        void ReleaseArmor()
        {
            if (equipment) equipment.VisualsRebuilt-=GearChanged;
            equipment=null;
            if (layers==null) return;
            foreach (var layer in layers)
            {
                if (!layer.overlay) continue;
                layer.overlay.enabled=false;
                Destroy(layer.overlay.gameObject);
            }
            layers.Clear();
            rebuild=true;
        }

        void FitArmor()
        {
            ReleaseArmor();
            layers ??= new();
            block ??= new MaterialPropertyBlock();
            rebuild=false;
            if (!gold)
            {
                Shader shader=Resources.Load<Shader>("WarriorMomentum");
                if (!shader || !shader.isSupported) return;
                gold=new Material(shader);
                gold.SetTexture("_Field",Turbulence);
            }
            equipment=owner.GetComponent<MMOPlayerEquipmentVisuals>();
            if (equipment) equipment.VisualsRebuilt+=GearChanged;
            foreach(var source in owner.GetComponentsInChildren<Renderer>())
            {
                if (!source.enabled || source.forceRenderingOff || source is not (MeshRenderer or SkinnedMeshRenderer)
                    || source.GetComponent<PressTheAttackSurfaceOverlayMarker>()
                    || source.GetComponentInParent<Canvas>() || source.GetComponentInParent<IMMOAbilityVfxInstance>()!=null)
                    continue;
                var skin=source as SkinnedMeshRenderer;
                Mesh mesh=skin ? skin.sharedMesh : source.GetComponent<MeshFilter>()?.sharedMesh;
                if (!mesh || mesh.subMeshCount==0 || !source.sharedMaterial ||
                    source.sharedMaterial.renderQueue>(int)RenderQueue.AlphaTest) continue;

                var child=new GameObject("Momentum light") { layer=source.gameObject.layer };
                child.AddComponent<PressTheAttackSurfaceOverlayMarker>();
                child.transform.SetParent(source.transform,false);
                Renderer layer;
                if (skin)
                {
                    var copy=child.AddComponent<SkinnedMeshRenderer>();
                    copy.sharedMesh=mesh;
                    copy.bones=skin.bones;
                    copy.rootBone=skin.rootBone;
                    copy.localBounds=skin.localBounds;
                    layer=copy;
                }
                else
                {
                    child.AddComponent<MeshFilter>().sharedMesh=mesh;
                    layer=child.AddComponent<MeshRenderer>();
                }
                var materials=new Material[mesh.subMeshCount];
                System.Array.Fill(materials,gold);
                layer.sharedMaterials=materials;
                layer.shadowCastingMode=ShadowCastingMode.Off;
                layer.receiveShadows=false;
                layer.lightProbeUsage=LightProbeUsage.Off;
                layer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                layer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
                layers.Add((source,layer));
            }
        }

        void UpdateArmor(float t,float range)
        {
            if (range>24)
            {
                if (layers!=null && layers.Count>0) ReleaseArmor();
                return;
            }
            if (layers==null || rebuild) FitArmor();
            block.SetVector(BasePoint,owner.position);
            block.SetVector(Pulse,new Vector4(t,Fall(t-pulse,.38f),SmoothStep(0,1,(stop-t)/.26f),0));
            foreach (var layer in layers)
            {
                if (!layer.overlay) continue;
                layer.overlay.enabled=layer.source && layer.source.enabled && !layer.source.forceRenderingOff;
                layer.overlay.SetPropertyBlock(block);
            }
        }

        void Momentum(float t,float fade)
        {
            Vector3 p=owner.position;
            float beat=Fall(t-pulse,.38f);
            float open=Fall(Max(0,t-.26f),.64f);
            float lift=1-Fall(t,.74f);
            float strength=(.48f+.096f*Sin(t*8)+.52f*beat)*fade;
            if (t<1.06f)
            {
                draw.Project(center,1.94f,Surface.Rally,t,Fall(t,1.06f)*.77f,1-lift,open);
                draw.Glow(p+up*(.24f+lift*1.61f),1.23f,Density.Heat,open*.48f);
                for (int i=0;i<(draw.Distant ? 3 : 6);i++)
                {
                    Vector3 offset=Radial(i*2.4f);
                    Vector3 origin=center+offset*(.98f-lift*.44f)+up*(lift*.64f);
                    Vector3 path=up*(.69f+lift*1.24f+Seed(i)*.39f)-offset*.34f;
                    draw.Plume(origin,path,.42f,Density.Momentum,t*.49f,open*.46f,Seed(i));
                }
            }
            if (t-confirmed<.31f)
            {
                float age=t-confirmed;
                draw.Glow(confirmedAt,.56f,Density.Heat,Fall(age,.21f)*.74f);
                Scatter(confirmedAt,up,age,9,.59f,Copper(Fall(age,.31f)));
            }
            draw.Project(p,1.19f,Surface.Rally,t,strength*.57f,.63f,beat);
            if (draw.Distant)
            {
                draw.Plume(p,up*2.1f,.84f,Density.Momentum,t*.62f,strength);
                return;
            }
            // Fast sparks climb from the greaves and dissipate just past
            // the shoulders. Their radius follows the initial contraction.
            for (int i=0;i<63;i++)
            {
                float seed=Seed(i+12);
                float u=Repeat(t*(.65f+seed*.75f)+Seed(i+3),1);
                float a=2.4f*i+u*.63f;
                Vector3 delta=Radial(a)*(.33f+.41f*Seed(i+9)+open*.39f*(1-u));
                Vector3 at=p+delta+up*(u*(1.42f+.77f*seed));
                float v=Clamp01(4*u*(1-u))*(strength+open*.46f);
                Color c=new(2.39f,1.11f+.55f*seed,.16f+.59f*seed,v);
                draw.Fleck(at,-up*(.034f+seed*.062f),.006f+.008f*seed,c);
            }
        }
    }
}
