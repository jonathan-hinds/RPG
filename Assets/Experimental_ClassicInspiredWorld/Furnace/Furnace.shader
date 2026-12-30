Shader "Classic Study/Furnace"
{
    Properties
    {
        [MainTexture] _BaseMap("Surface", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Smoothness("Smoothness", Range(0,1)) = 0.05
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        [HDR] _EmissionColor("Heat", Color) = (0,0,0,0)
        _DetailAlbedoMap("Fissures or cut grain", 2D) = "white" {}
        _DetailAlbedoMapScale("Fissure contrast", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ _FURNACE_LASH _FURNACE_CUT _FURNACE_TOOTH _FURNACE_SLIP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 paint : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 lightFog : TEXCOORD3;
                half4 paint : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                // All kit transforms are uniform, checked by the scene scale survey.
                float metres = length(TransformObjectToWorldDir(float3(1,0,0), false));
                o.uv = v.uv * metres * _BaseMap_ST.xy + _BaseMap_ST.zw;
                o.paint = v.paint;
                o.lightFog = half4(VertexLighting(pos.positionWS,o.normalWS), ComputeFogFactor(pos.positionCS.z));
                return o;
            }
            half4 Frag(Varyings i, FRONT_FACE_TYPE front : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                InputData d = (InputData)0;
                d.positionCS = i.positionCS;
                d.positionWS = i.positionWS;
                d.normalWS = NormalizeNormalPerPixel(i.normalWS) * IS_FRONT_VFACE(front,1,-1);
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.bakedGI = SampleSH(d.normalWS);
                d.vertexLighting = i.lightFog.xyz;
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = 1;
                SurfaceData s = (SurfaceData)0;
                half3 base = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                if (_DetailAlbedoMapScale > 0)
                {
                    half cracks = SAMPLE_TEXTURE2D(_DetailAlbedoMap,sampler_DetailAlbedoMap,i.uv).r;
                    base *= lerp(1.0h, clamp(cracks * 2.65h, 0.14h, 1.35h), _DetailAlbedoMapScale);
                }
                // The fourth painted channel is distance across a strip or down a tooth,
                // independent of the metre-scaled grain. Keep fraying local to the edge.
                #if defined(_FURNACE_LASH)
                    half u = i.paint.a;
                    half edge = min(u,1.0h-u);
                    half fibre = saturate((base.r-.12h)*4.4h);
                    half fray = edge + (fibre-.5h)*.049h;
                    half visible = saturate(1.4h - 4.0h * fwidth(u));
                    half lip = 1.0h-smoothstep(.013h,.071h,abs(fray-.112h));
                    half pressed = 1.0h-smoothstep(.012h,.074h,abs(fray-.201h));
                    half rub = lip * (.36h + .64h*fibre);
                    base *= lerp(1.0h, .83h + .35h*fibre - .31h*pressed + .46h*rub, visible);
                    base += half3(.049h,.024h,.009h)*rub*visible;
                #elif defined(_FURNACE_CUT)
                    // Radial end-grain uses a half-size swatch at the same pixels/metre.
                    float2 endUV = i.uv*2.0 + .5;
                    float2 dx=ddx(endUV),dy=ddy(endUV);
                    UNITY_BRANCH if(i.paint.a > .5h)
                    {
                        half3 rings = SAMPLE_TEXTURE2D_GRAD(_DetailAlbedoMap,sampler_DetailAlbedoMap,endUV,dx,dy).rgb;
                        base = lerp(rings,rings.rrr,.17h) * half3(.84h,1.03h,.77h);
                    }
                #elif defined(_FURNACE_TOOTH)
                    half root = 1.0h-smoothstep(.0h,.46h,i.paint.a);
                    half stain = 1.0h-smoothstep(.015h,.072h,abs(i.paint.a-.16h+(base.g-.5h)*.058h));
                    base *= (1.0h - stain*.22h) * lerp(half3(1,1,1),half3(.72h,.61h,.49h),root);
                #elif defined(_FURNACE_SLIP)
                    // The pale slip is dragged around the pot before firing.
                    half h=i.paint.a + (base.r-.3h)*.021h;
                    half stroke=1.0h-smoothstep(.004h,.013h,abs(h-.327h));
                    half ash=1.0h-smoothstep(.024h,.061h,abs(h-.395h));
                    half visible=saturate(1.3h-15.0h*fwidth(i.paint.a));
                    base *= 1.0h - half3(.56h,.50h,.28h)*ash*visible;
                    base += half3(.15h,.099h,.043h)*stroke*visible*saturate(base.r*3.0h);
                #endif
                s.albedo = base * _BaseColor.rgb * (i.paint.rgb * 1.35h);
                s.emission = base.r * _EmissionColor.rgb * i.paint.rgb;
                s.normalTS = half3(0,0,1);
                s.occlusion = 1;
                s.alpha = 1;
                s.smoothness = _Smoothness;
                half4 color = UniversalFragmentPBR(d,s);
                color.rgb = MixFog(color.rgb,i.lightFog.w);
                return color;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
