Shader "CrazePath/Atmosphere/Local Ground Mist"
{
    Properties
    {
        _FogColor ("Mist color", Color) = (0.27,0.4,0.51,1)
        _Density ("Density per world meter", Range(0,1)) = 0.22
        _NoiseAmount ("Drifting variation", Range(0,1)) = 0.6
        _NoiseScale ("World noise scale", Float) = 0.16
        _Wind ("World wind XZ", Vector) = (0.045,0.025,0,0)
        _EdgeFade ("Soft edge fraction", Range(0.01,0.5)) = 0.18
        _Visibility ("Visibility", Range(0,1)) = 1
        [HideInInspector] _SampleCount ("Integration steps", Float) = 10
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
            float4 _FogColor, _Wind;
            float _Density, _NoiseAmount, _NoiseScale, _EdgeFade, _Visibility, _SampleCount;
            struct appdata { float4 vertex:POSITION; };
            struct v2f { float4 pos:SV_POSITION; float4 screen:TEXCOORD0; float3 world:TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                // Integrate only the part of the box in front of the opaque scene, as in the lower-hall mist.
                float3 direction = normalize(i.world - _WorldSpaceCameraPos);
                float3 origin = mul(unity_WorldToObject, float4(_WorldSpaceCameraPos,1)).xyz;
                float3 ray = mul((float3x3)unity_WorldToObject, direction);
                float3 safeRay = lerp(-1.0,1.0,step(0,ray)) * max(abs(ray),0.000001);
                float3 a = (-0.5-origin)/safeRay, b = (0.5-origin)/safeRay;
                float3 lo = min(a,b), hi = max(a,b);
                float start = max(0,max(lo.x,max(lo.y,lo.z)));
                float scene = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(i.screen)));
                float end = min(min(hi.x,min(hi.y,hi.z)),scene/max(0.0001,-mul((float3x3)UNITY_MATRIX_V,direction).z));
                float length = max(0,end-start);
                if(length <= 0) return 0;
                float sum = 0;
                int steps = (int)clamp(_SampleCount,4,10);
                [loop] for(int s=0;s<steps;s++)
                {
                    float t = start+(s+0.5)*length/steps;
                    float3 p = origin+ray*t;
                    float2 world = (_WorldSpaceCameraPos+direction*t).xz-_Time.y*_Wind.xy;
                    float edge = smoothstep(0,_EdgeFade,0.5-max(abs(p.x),abs(p.z)));
                    float height = pow(saturate(0.5-p.y),1.6)*smoothstep(0,0.22,0.5-p.y);
                    // World coordinates keep the pattern still when the volume follows the player.
                    float wave = 0.55+0.25*sin(world.x*_NoiseScale+sin(world.y*_NoiseScale*0.83))+0.2*sin(dot(world,float2(0.71,-0.91))*_NoiseScale*1.7);
                    sum += edge*height*lerp(1,wave,_NoiseAmount);
                }
                return float4(_FogColor.rgb,(1-exp(-sum*length*_Density/steps))*_Visibility);
            }
            ENDCG
        }
    }
    FallBack Off
}
