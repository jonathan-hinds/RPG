Shader "RPGClone/Mage/Ground"
{
    Properties { _Field("Turbulence", 3D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
        Pass
        {
            Cull Front ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE3D(_Field);
            SAMPLER(sampler_Field);
            CBUFFER_START(UnityPerMaterial)
                float4 _Shape; // time, opacity, kind, front
                float4 _Flow;  // pulse, radius in metres, validity, reserved
            CBUFFER_END
            float4 Vert(float3 pos:POSITION):SV_POSITION { return TransformObjectToHClip(pos); }
            float4 Noise(float2 uv,float z) { return SAMPLE_TEXTURE3D_LOD(_Field,sampler_Field,float3(uv,z),0); }
            half4 Frag(float4 screen:SV_POSITION):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(screen);
                float depth=SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    depth=lerp(UNITY_NEAR_CLIP_VALUE,1,depth);
                #endif
                float3 world=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
                float3 p=TransformWorldToObject(world);
                float3 normal=normalize(cross(ddy(world),ddx(world)));
                float2 v=p.xz*1.12;
                float r=length(v);
                clip(1.11-r);
                clip(1-abs(p.y));
                float t=_Shape.x;
                float theta=atan2(v.y,v.x);
                float4 a=Noise(v*.19,.33)-.5;
                float4 b=Noise(v*.51+a.rg*.036,.19)-.5;
                float4 c=Noise(v*1.7+b.xy*.028,.1+t*.024)-.5;
                float f=a.x+.53*b.x+.27*c.z;
                float front=_Shape.w;
                float dist=front-r;
                float feather=saturate((1.11-r)*14)*saturate((1-abs(p.y))*4)*smoothstep(.24,.7,abs(normal.y))*_Shape.y;
                float alpha=0;
                float3 rgb=0;
                float pulse=_Flow.x;
                if(_Shape.z<.5) // branching veins, blackened earth, breathing coals
                {
                    float burnt=smoothstep(-.03,.18,dist+f*.18);
                    float veins=abs(a.y+.54*b.y+.125*c.y);
                    float cracks=exp2(-veins*43);
                    float coal=saturate(f+.19+.2*sin(4*t+theta*3));
                    float rim=exp2(-abs(dist+f*.065)*35);
                    float hot=(cracks*(.34+coal*2)+coal*coal*.6)*burnt+rim*(.55+f);
                    hot*=.8+pulse;
                    alpha=.79*burnt;
                    rgb=float3(.043,.009,.007)*burnt+float3(2.5,.18,.006)*hot+float3(1,.62,.04)*hot*hot;
                }
                else if(_Shape.z<1.5) // ice propagates in radial fans
                {
                    float ice=smoothstep(-.022,.07,dist+f*.1);
                    float edge=exp2(-abs(dist+f*.047)*32);
                    float splinters=abs(sin(theta*39+f*3.2+sin(theta*73)*1.9));
                    float branches=exp2(-abs(a.z+.41*b.z+.16*c.x)*32);
                    float flake=ice*(.11+branches*.73+pow(splinters,12)*.16+f*.25);
                    alpha=ice*.85;
                    rgb=float3(.015,.084,.21)*ice+float3(.28,.77,1.45)*max(0,flake)+float3(.17,1.12,2.85)*edge;
                }
                else if(_Shape.z<2.5) // true boundary, inset engraved lancets
                {
                    float d=abs(r-1);
                    float x=abs(frac(theta*1.909859+0.5)-.5);
                    float y=abs(r-.86);
                    float diamond=abs(x*1.3+y*2-.225);
                    float mark=exp2(-diamond*90)*step(.66,r)+exp2(-x*60)*step(.68,r)*step(r,.94);
                    float ring=exp2(-d*155)*1.65+exp2(-abs(r-.938)*260)+exp2(-d*20)*.34;
                    float center=exp2(-abs(r-.08)*160)+exp2(-r*14);
                    float3 tint=_Flow.z>.5 ? float3(1.98,.39,.024) : float3(2,.009,.02);
                    rgb=tint*(ring+center+mark*(.8+.26*cos(t*4+theta*6))+.065*step(r,1));
                    alpha=step(r,1)*.29;
                }
                else if(_Shape.z>7.5)
                {
                    float inside=smoothstep(-.04,.09,dist+.084*f);
                    // Fractures are boundaries between irregular stones.
                    float2 x=v*4.26+a.xy*.68+b.xy*.24+c.xy*.13;
                    float2 id=floor(x);
                    float d1=20,d2=20;
                    [unroll] for(int j=-1;j<=1;j++)
                    [unroll] for(int k=-1;k<=1;k++)
                    {
                        float2 cell=id+float2(j,k);
                        float2 delta=cell+.14+.72*Noise(cell/32+.016,.81).xy-x;
                        float d=dot(delta,delta);
                        d2=min(d2,max(d,d1));
                        d1=min(d1,d);
                    }
                    float crack=exp2(-abs(d2-d1)*25);
                    float fresh=exp2(-abs(dist+f*.056)*9);
                    float heat=(crack*(.55+f)+fresh*.12)*pulse;
                    alpha=inside*saturate(.83+f*.32);
                    rgb=inside*(float3(.076,.034,.016)*(.58+f)+float3(2.61,.41,.034)*heat+
                        float3(1.9,1.41,.21)*heat*heat);
                }
                else if(_Shape.z>6.5) // Light travels inward before climbing the body
                {
                    float falloff=saturate(1-r);
                    float striation=pow(abs(sin(theta*17+3*a.x+2*b.x)),7);
                    float flare=exp2(-abs(r-front+f*.19)*12);
                    float flecks=smoothstep(.13,.37,f+.13*striation);
                    float glow=falloff*falloff*(.49+flecks)+flare*(.18+flecks)*pulse;
                    rgb=float3(1.96,.64,.056)*glow+float3(1,.7,.43)*glow*glow;
                    alpha=.17*falloff;
                }
                else if(_Shape.z>5.5)
                {
                    float stain=smoothstep(.025,.13,.32+f*.75-r*.93);
                    alpha=.83*stain;
                    rgb=float3(.092,.001,.004)*stain;
                }
                else if(_Shape.z>3.5)
                {
                    float arrived=smoothstep(-.022,.035,dist+f*.046);
                    float crest=exp2(-abs(dist+f*.067)*38);
                    float spoke=abs(sin(theta*6+2.27*a.y+1.18*b.y+.36*c.x+sin(theta*3)*2));
                    float branches=abs(a.z+.47*b.z+.17*c.y);
                    float fault=min(spoke*.13,branches+.008);
                    float trench=exp2(-fault*46)*arrived;
                    float broken=arrived*saturate(1.25-r+f*.74);
                    alpha=saturate(.73*broken+.67*trench+.22*crest);
                    rgb=float3(.061,.038,.023)*broken*saturate(.58+f);
                    if(_Shape.z<4.5)
                    {
                        float bolt=trench*trench*(.41+1.48*saturate(f+.41))*saturate(1.2-r);
                        rgb+=float3(.23,.69,1.46)*(bolt+crest*(1+f))*pulse;
                        rgb+=float3(.8,1,1.3)*pulse*pow(crest,4);
                    }
                    else rgb+=float3(1,.195,.023)*pulse*(broken*.37+crest*saturate(.44+f));
                }
                else // reflected heat on surrounding surfaces
                {
                    rgb=float3(1,.147,.013)*pow(saturate(1-r),2)*(1+f*.39);
                }
                return float4(rgb,alpha)*feather;
            }
            ENDHLSL
        }
    }
}
