Shader "RPGClone/Mage/ElementalVolume"
{
    Properties { _Field("Turbulence", 3D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
        Pass
        {
            // Integrate from the near intersection to the first opaque surface.
            // Rendering exit faces also covers a camera inside the volume.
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
                float4 _Shape; // age, strength, mode, sample count
                float4 _Flow;  // noise phase, axial speed, turbulence, seed
            CBUFFER_END
            struct Varyings { float4 clipPos:SV_POSITION; float3 world:TEXCOORD0; };
            Varyings Vert(float3 pos:POSITION)
            {
                Varyings o;
                o.world=TransformObjectToWorld(pos);
                o.clipPos=TransformWorldToHClip(o.world);
                return o;
            }
            float4 Field(float3 p) { return SAMPLE_TEXTURE3D_LOD(_Field,sampler_Field,p,0); }
            half4 Frag(Varyings i):SV_Target
            {
                float3 dir=-GetWorldSpaceNormalizeViewDir(i.world);
                float3 ray=TransformWorldToObjectDir(dir,false);
                float3 origin=TransformWorldToObject(i.world);
                float3 inv=rcp(max(abs(ray),1e-6));
                float3 span=(1+origin*sign(ray))*inv;
                float limit=min(span.x,min(span.y,span.z));
                float eye=-TransformWorldToView(i.world).z;
                float cosView=max(0.001,-mul((float3x3)UNITY_MATRIX_V,dir).z);
                float raw=SampleSceneDepth(GetNormalizedScreenSpaceUV(i.clipPos));
                float scene=IsPerspectiveProjection()?LinearEyeDepth(raw,_ZBufferParams):LinearDepthToEyeDepth(raw);
                float end=max(0,(eye-scene)/cosView);
                float start=min(limit,(eye-_ProjectionParams.y)/cosView);
                clip(start-end-0.0001);
                float steps=_Shape.w;
                float dt=(start-end)/steps;
                float ds=dt*length(ray);
                float jitter=frac(52.982*frac(dot(floor(i.clipPos.xy),float2(.06711,.005837))));
                float3 p=origin-ray*(start-dt*jitter);
                // The soft outer falloff does not need turbulent noise samples.
                if (_Shape.z>2.5 && _Shape.z<5.5)
                {
                    float3 tint=_Shape.z<3.5?float3(3.1,.32,.015):_Shape.z<4.5?float3(.16,.78,2.5):float3(.39,.044,2.2);
                    float light=0;
                    [unroll] for (int j=0;j<6;++j)
                    {
                        float g=saturate(1-length(p));
                        light+=g*g*g;
                        p+=ray*dt;
                    }
                    light=saturate(light*ds*_Shape.y);
                    return float4(tint*light,.31*light);
                }
                float4 sum=0;
                float mode=_Shape.z;
                float t=_Shape.x;
                [loop] for(int k=0;k<(int)steps;++k,p+=ray*dt)
                {
                    float h=p.y*.5+.5;
                    float3 q=float3(p.x,p.y*1.5-t*_Flow.y,p.z);
                    q.xz+=float2(sin(4*h+t*5),cos(5*h+t*4))*.18*h;
                    q=q*.079+_Flow.x;
                    float4 curl=Field(q*.67+float3(.0,t*.053,_Flow.w))-.5;
                    float3 uv=q+curl.xyz*.067;
                    float4 n=Field(uv*1.78);
                    float f=(n.x-.5)*.83+(Field(uv*4.13).y-.5)*.38+curl.z*.53;
                    float3 bent=p+curl.xyz*_Flow.z*(.25+h);
                    float r=length(bent.xz);
                    float cap=saturate((1-max(abs(p.y),length(p.xz)))*6);
                    float density;
                    float3 col;
                    float a;
                    if(mode<1.5) // flame tongues and the rounder detonation
                    {
                        float d=mode<.5 ? .75-r-h*.64-.38*h*h-.81*smoothstep(.56,1,-p.y)
                                        : .64-length(bent*float3(1,.96,1));
                        float heat=d+f*.94;
                        density=smoothstep(-.11,.32,heat);
                        float hot=saturate(heat*1.81+.069-h*.25);
                        col=lerp(float3(.44,.009,.001),float3(2.86,.247,.005),smoothstep(0,.49,hot));
                        col=lerp(col,float3(5,2.38,.55),smoothstep(.47,1,hot));
                        float soot=smoothstep(-.29,.12,d+f*.62)*(1-density)*.52;
                        col=lerp(float3(.072,.022,.018),col,saturate(density*4));
                        a=saturate(ds*(density*4+soot*2)*cap);
                    }
                    else if(mode>14.5) // Dense, cool billows lit from above and inside.
                    {
                        float cloud=.72-length(bent)+.52*f;
                        float scatter=saturate(.26+.76*h+.61*f-.42*cloud);
                        col=lerp(float3(.074,.046,.14),float3(.94,.91,1.08),scatter);
                        col+=float3(.29,.074,.68)*saturate(1-3*t);
                        a=ds*cap*smoothstep(-.06,.23,cloud)*6.2;
                    }
                    else if(mode>13.5) // Cold vapour peels away from the dense head into a broken wake.
                    {
                        float envelope=smoothstep(0,.28,h)*(1-smoothstep(.25,1,h));
                        float core=exp2(-13*r*r);
                        float frost=.58-r+.9*f-.31*h+.11*sin(h*9-t*3+curl.y*5);
                        float mist=smoothstep(-.17,.32,frost);
                        col=lerp(float3(.018,.092,.52),float3(.35,.98,1.54),saturate(.27+f+core));
                        col+=float3(.29,.58,.93)*core*core;
                        a=saturate(ds*cap*(mist*1.37+core*.23)*envelope);
                    }
                    else if(mode>9.5)
                    {
                        float radial=length(p.xz);
                        if(mode<10.5) // Displaced air, rolling back behind the leading compression
                        {
                            float roll=length(float2(radial-.6+.19*curl.x,p.y*.55+.07));
                            float wall=abs(roll-.158+f*.16);
                            float shock=exp2(-wall*29)*saturate(.49+f*2.62);
                            float core=saturate(1-length(p*float3(1.52,.91,1.52))+f*.53);
                            float mist=saturate(.56-roll+f*.93);
                            a=ds*cap*(shock*3.1+core*1.73+mist*.55);
                            col=lerp(float3(.11,.18,.23),float3(.91,1.21,1.46),mist);
                            col+=float3(.73,1.33,2.23)*(shock+core*core*2.3);
                        }
                        else if(mode<11.5) // Stretched vortices peel away from the runner
                        {
                            float3 wake=float3(p.x,p.y*.33-t*2.4,p.z)*.125+_Flow.x;
                            float4 wind=Field(wake+curl.xyz*.026);
                            float eddy=wind.x+.51*wind.z-.72+.28*f;
                            float shear=radial+.42*eddy+.21*h;
                            float vapor=saturate(.69-shear)*saturate(.39+1.44*eddy+.53*f);
                            a=ds*cap*vapor*5*(1-.77*h);
                            col=lerp(float3(.22,.19,.17),float3(1.05,1.17,1.18),saturate(.5+eddy+f));
                        }
                        else if(mode<12.5) // Torn spray. A dense red root breaks up into fine mist.
                        {
                            float d=.51-r-.34*h+f*(.39+.62*h);
                            float jet=smoothstep(-.17,.23,d);
                            float hot=saturate(.11+.71*h+f);
                            col=lerp(float3(.067,.0006,.003),float3(.63,.004,.011),hot);
                            a=ds*cap*jet*(5-2.8*h);
                        }
                        else // Rising gold flecked vapour at the edge of the stance
                        {
                            float w=.47-r+.63*f-.25*h;
                            float flare=saturate(.27+1.3*w+f*.79);
                            a=ds*cap*smoothstep(-.16,.3,w)*2.65;
                            col=lerp(float3(.21,.052,.004),float3(2.49,1.11,.24),flare);
                            col+=float3(.74,.89,.51)*pow(flare,5);
                        }
                        a=saturate(a);
                    }
                    else if(mode>5.5)
                    {
                        // Dust folds back over itself. Fury and bronze lick up
                        // from an anchor, with the brightest heat at its base.
                        float l=length(bent*float3(1,.92,1));
                        if(mode<6.5 || (mode>7.5 && mode<8.5))
                        {
                            float d=.7-l+.74*f;
                            a=saturate(ds*cap*smoothstep(-.23,.45,d)*1.94);
                            float scatter=saturate(.28+.48*h+f*.42-.38*d);
                            col=mode<6.5 ? lerp(float3(.056,.029,.023),float3(.48,.319,.188),scatter)
                                         : lerp(float3(.035,.001,.004),float3(.63,.006,.013),scatter);
                        }
                        else
                        {
                            float heat=.68-r-.52*h-.76*smoothstep(.52,1,-p.y)+f*.74;
                            a=saturate(ds*cap*smoothstep(-.12,.29,heat)*3.9);
                            float hot=saturate(heat*1.8+.08-h*.17);
                            col=mode<7.5 ? lerp(float3(.096,.001,.009),float3(2.63,.05,.006),hot)
                                         : lerp(float3(.37,.045,.002),float3(2.9,.79,.087),hot);
                            col+=float3(1.5,.9,.24)*pow(hot,4);
                        }
                    }
                    else // ionized wake
                    {
                        float d=.44-r-.45*h+f*.48;
                        float core=smoothstep(.02,.37,d);
                        col=lerp(float3(.138,.009,1.26),float3(.13,1.14,3.2),core);
                        col+=float3(.51,.5,.8)*core*core;
                        a=saturate(ds*cap*(smoothstep(-.17,.22,d)*3+.17*saturate(1-r*1.2)));
                    }
                    a=saturate(a*_Shape.y);
                    sum.rgb+=(1-sum.a)*col*a;
                    sum.a+=(1-sum.a)*a*(mode>5.5?.98:mode<1.5?.91:.74);
                }
                return sum;
            }
            ENDHLSL
        }
    }
}
