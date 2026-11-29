Shader "CrazePath/Basement Soft Particle"
{
    Properties
    {
        _MainTex ("Particle texture", 2D) = "white" {}
        [HDR] _TintColor ("Tint", Color) = (1,1,1,1)
        _SoftDistance ("Soft intersection distance", Float) = 0.8
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination blend", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Blend SrcAlpha [_DstBlend]
        ColorMask RGB
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_particles
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _MainTex_ST, _TintColor;
            float _SoftDistance, _DstBlend;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 position : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float4 screenPosition : TEXCOORD1; UNITY_FOG_COORDS(2) UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _TintColor;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.screenPosition = ComputeScreenPos(o.position);
                COMPUTE_EYEDEPTH(o.screenPosition.z);
                UNITY_TRANSFER_FOG(o, o.position);
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float sceneDepth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screenPosition)));
                float softFade = saturate((sceneDepth - i.screenPosition.z) / max(0.01, _SoftDistance));
                float cameraFade = saturate((i.screenPosition.z - 0.35) / 0.8);
                float4 color = tex2D(_MainTex, i.uv) * i.color;
                color.a *= softFade * cameraFade;
                float4 fogColor = _DstBlend > 5.0 ? unity_FogColor : float4(0,0,0,0);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, color, fogColor);
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}
