Shader "CrazePath/Basement/Lower Hall Mist"
{
    Properties
    {
        _FogColor ("Mist color", Color) = (0.075,0.15,0.22,1)
        _Density ("Density per world meter", Range(0,0.4)) = 0.09
        _NoiseAmount ("Soft drifting variation", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "Queue"="Transparent-40" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Front
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _FogColor;
            float _Density, _NoiseAmount;
            struct appdata { float4 vertex:POSITION; };
            struct v2f { float4 pos:SV_POSITION; float4 screen:TEXCOORD0; float3 world:TEXCOORD1; };
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.world=mul(unity_ObjectToWorld,v.vertex).xyz; o.screen=ComputeScreenPos(o.pos); return o; }
            float4 frag(v2f i):SV_Target
            {
                float3 direction=normalize(i.world-_WorldSpaceCameraPos);
                float3 origin=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz;
                float3 ray=mul((float3x3)unity_WorldToObject,direction);
                float3 safeRay=lerp(float3(-1,-1,-1),float3(1,1,1),step(0,ray))*max(abs(ray),0.000001);
                float3 a=(-0.5-origin)/safeRay;
                float3 b=(0.5-origin)/safeRay;
                float3 lo=min(a,b), hi=max(a,b);
                float start=max(0,max(lo.x,max(lo.y,lo.z)));
                float scene=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(i.screen)));
                float end=min(min(hi.x,min(hi.y,hi.z)),scene/max(0.0001,-mul((float3x3)UNITY_MATRIX_V,direction).z));
                float length=max(0,end-start);
                float sum=0;
                [unroll] for(int s=0;s<10;s++)
                {
                    float t=start+(s+0.5)*length/10.0;
                    float3 p=origin+ray*t;
                    float edge=smoothstep(0,0.15,0.5-max(abs(p.x),abs(p.z)));
                    float height=pow(saturate(0.5-p.y),0.7)*smoothstep(0,0.14,0.5-p.y);
                    float wave=0.72+0.28*sin(p.x*8+p.z*6+sin(p.z*5-_Time.y*0.05));
                    sum+=edge*height*lerp(1,wave,_NoiseAmount);
                }
                return float4(_FogColor.rgb,1-exp(-sum*length*0.1*_Density));
            }
            ENDCG
        }
    }
    FallBack Off
}