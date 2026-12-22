Shader "RPGClone/Shaman/Current"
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
                float4 _Flow;  // pulse, seed, length, reserved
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
                float t=_Shape.x;
                float mode=_Shape.z;
                float pulse=_Flow.x;
                float4 sum=0;
                if (mode>3.5)
                {
                    // Two depth-clipped interfaces. A moving waterline opens
                    // the upper half of the ward between swells.
                    float3 unitRay=normalize(ray);
                    float mid=dot(origin,unitRay);
                    float3 closest=origin-unitRay*mid;
                    float ripple=Field(closest*.082+float3(.06*t,.033*t,.03*t)).x-.5;
                    float radius=.84+.098*ripple;
                    float disc=radius*radius-dot(closest,closest);
                    clip(disc);
                    float chord=sqrt(max(0,disc));
                    [unroll] for(int face=0;face<2;face++)
                    {
                        float d=(mid+chord*(1-2*face))/length(ray);
                        if(d<end || d>start) continue;
                        float3 x=origin-ray*d;
                        float3 q=x*.098+float3(.062*t,-t*.058,.034*t)+_Flow.y;
                        float3 waves=Field(q).xyz-.5;
                        float3 n=Field(q*2.8+.13*waves).xyz-.5;
                        float3 norm=normalize(x+.32*waves+.24*n);
                        float rim=pow(1-saturate(abs(dot(norm,unitRay))),2.2);
                        float sparkle=pow(saturate(dot(reflect(unitRay,norm),normalize(float3(.4,1,-.37)))),14);
                        float az=atan2(x.z,x.x);
                        float crest=.23*sin(3*az+3.2*t)+.16*sin(5*az-1.83*t)+.21*waves.y;
                        float beach=x.y-crest+.035-pulse*.92;
                        // Between hits the water tears into rolling side currents.
                        float under=beach+.24+.22*waves.x+.18*n.y+.19*sin(az*3+5*t);
                        float breaks=smoothstep(-.17,.12,under)*smoothstep(-.18,.21,waves.z+.32*sin(az*3+4*t));
                        float swell=lerp(.12+.88*breaks,1,smoothstep(.01,.65,pulse));
                        float froth=exp2(-abs(beach+.11*n.z)*26);
                        float eddy=exp2(-abs(waves.x+.49*n.x)*22);
                        float sea=mode>4.5 ? 1 : saturate(.45-2.6*beach+.35*rim);
                        if(mode>4.5) { froth=0; swell=1; }
                        else swell*=smoothstep(-.67,-.32,x.y+pulse);
                        float3 c=lerp(float3(.009,.054,.21),float3(.009,.47,.78),saturate(x.y+.63+waves.z));
                        c+=float3(.14,.97,1.24)*(rim+eddy*.54)+float3(.98,1.21,1.28)*(sparkle+froth);
                        float alpha=saturate(.12+rim*.64+eddy*.29+froth*.69+sparkle*.83+waves.y*.18+pulse*.14);
                        float opacity=alpha*_Shape.y*saturate(sea+froth)*swell;
                        sum+=float4(c,1)*(1-sum.a)*saturate(opacity);
                    }
                    return sum;
                }

                float3 p=origin-ray*(start-dt*jitter);
                [loop] for(int k=0;k<(int)steps;k++,p+=ray*dt)
                {
                    float h=.5+.5*p.y;
                    float envelope=saturate(6*(1-max(length(p.xz),abs(p.y))));
                    float3 q=p*.102+_Flow.y;
                    q.y=q.y*min(4,1+_Flow.z*.25)-t*.27;
                    float3 curl=Field(q*.83+float3(.052*t,0,0)).rgb-.5;
                    float3 detail=Field(q*1.88+curl*.108).xyz-.5;
                    float f=curl.y+.54*detail.z;
                    float a;
                    float3 col;
                    if(mode<.5) // charge and contact, ionized air
                    {
                        float r=length(p+curl*.5);
                        float core=saturate(1.24-r*2.34+.35*f);
                        float arc=exp2(-abs(f)*26);
                        a=saturate(.78-r+.47*f)*2.45;
                        col=float3(.098,.11,1.41)+float3(.13,.93,1.39)*(arc+.72*core)
                            +float3(2.53,2.12,1.23)*pow(core,3);
                    }
                    else if(mode<1.5) // living current, broad and turbulent around a clear centre
                    {
                        float2 axis=p.xz+float2(.14*sin(h*8-t*5),.16*cos(h*11-t*4))*sin(3.14159*h);
                        float r=length(axis+curl.xz*.46);
                        float knot=exp2(-abs(h-pulse)*14);
                        float vein=length(axis-curl.xz*.24+float2(sin(19*h-t*6),cos(19*h-t*6))*.12);
                        float sap=exp2(-vein*16);
                        float bright=saturate(.49-r+.49*f+.37*knot);
                        float stream=exp2(-abs(f+.19*axis.x)*19);
                        a=2.55*saturate(.51-r+.49*f+.12*knot)+sap*3;
                        col=lerp(float3(.002,.36,.27),float3(.06,1.95,1.09),bright);
                        col+=float3(1.86,1.31,.43)*(bright*bright+stream*.23+knot*.41+sap*2);
                    }
                    else if(mode<2.5) // the healing bloom has a warmer heart
                    {
                        float r=length(p+curl*.59);
                        float bud=saturate(.91-r+.59*f);
                        a=2.15*bud*bud;
                        col=lerp(float3(.006,.46,.29),float3(.14,1.77,.84),bud);
                        col+=float3(2.41,1.48,.47)*pow(bud,3)*1.71;
                    }
                    else // cold rolling fog, lit from within
                    {
                        float r=length(p+curl*.59);
                        float billow=saturate(.71-r+.72*f);
                        a=billow*2.7;
                        col=lerp(float3(.043,.16,.39),float3(.63,1.17,1.4),saturate(.25+h*.51+.49*f));
                    }
                    a=saturate(a*ds*_Shape.y*envelope);
                    sum+=float4(col,mode>2.5?.96:.77)*a*(1-sum.a);
                }
                return sum;
            }
            ENDHLSL
        }
    }
}
