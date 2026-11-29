Shader "CrazePath/Basement Window Shafts"
{
    Properties
    {
        [HDR] _BeamColor ("Scattered light", Color) = (0.48,0.78,1.2,1)
        [PerRendererData] _Visibility ("Visibility", Float) = 1
        [PerRendererData] _Phase ("Phase", Float) = 0
        _Density ("Density per world meter", Range(0,0.4)) = 0.1
        _DustContrast ("Dust contrast", Range(0,1)) = 0.45
        _StreakContrast ("Separated shaft contrast", Range(0,1)) = 0.9
    }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        ZTest Always
        Cull Front
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _BeamColor;
            float _Density, _DustContrast, _StreakContrast, _Visibility, _Phase;
            struct appdata { float4 vertex:POSITION; };
            struct v2f { float4 pos:SV_POSITION; float4 screen:TEXCOORD0; float3 world:TEXCOORD1; UNITY_FOG_COORDS(2) };
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.world=mul(unity_ObjectToWorld,v.vertex).xyz; o.screen=ComputeScreenPos(o.pos); UNITY_TRANSFER_FOG(o,o.pos); return o; }
            float hash(float3 p) { p=frac(p*0.1031); p+=dot(p,p.yzx+33.33); return frac((p.x+p.y)*p.z); }
            float noise(float3 p)
            {
                float3 c=floor(p), f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(lerp(hash(c),hash(c+float3(1,0,0)),f.x),lerp(hash(c+float3(0,1,0)),hash(c+float3(1,1,0)),f.x),f.y),lerp(lerp(hash(c+float3(0,0,1)),hash(c+float3(1,0,1)),f.x),lerp(hash(c+float3(0,1,1)),hash(c+float3(1,1,1)),f.x),f.y),f.z);
            }
            float stripe(float x,float center,float width) { return exp(-pow(abs(x-center)/width,4)); }
            float4 frag(v2f i):SV_Target
            {
                float3 direction=normalize(i.world-_WorldSpaceCameraPos);
                float3 origin=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz;
                float3 ray=mul((float3x3)unity_WorldToObject,direction);
                float3 safeRay=lerp(float3(-1,-1,-1),float3(1,1,1),step(0,ray))*max(abs(ray),0.000001);
                float3 a=(float3(-1,-1,0)-origin)/safeRay;
                float3 b=(float3(1,1,1)-origin)/safeRay;
                float3 lo=min(a,b), hi=max(a,b);
                float scene=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(i.screen)));
                float start=max(0,max(lo.x,max(lo.y,lo.z)));
                float end=min(min(hi.x,min(hi.y,hi.z)),scene/max(0.0001,-mul((float3x3)UNITY_MATRIX_V,direction).z));
                float length=max(0,end-start), sum=0;
                [unroll] for(int s=0;s<48;s++)
                {
                    float t=start+(s+0.5)*length/48.0;
                    float3 p=origin+ray*t;
                    float radius=0.36+0.64*p.z;
                    float2 q=p.xy/radius;
                    float silhouette=smoothstep(1,0.65,abs(q.x))*smoothstep(1,0.5,abs(q.y));
                    float streaks=saturate(stripe(q.x,-0.7,0.075)*0.55+stripe(q.x,-0.43,0.12)+stripe(q.x,-0.12,0.065)*0.6+stripe(q.x,0.13,0.14)*0.88+stripe(q.x,0.53,0.09)*0.65);
                    float mask=lerp(1,0.03+streaks,_StreakContrast);
                    float caps=smoothstep(0,0.08,p.z)*(1-smoothstep(0.83,1,p.z));
                    float dust=lerp(1,0.5+noise((_WorldSpaceCameraPos+direction*t)*0.05+p*float3(9,6,13)+float3(_Phase,_Time.y*0.035,0)),_DustContrast);
                    sum+=silhouette*mask*caps*dust;
                }
                float scatter=(1-exp(-sum*length/48.0*_Density))*_Visibility;
                float4 color=float4(_BeamColor.rgb*scatter,0);
                UNITY_APPLY_FOG_COLOR(i.fogCoord,color,float4(0,0,0,0));
                return color;
            }
            ENDCG
        }
    }
    FallBack Off
}