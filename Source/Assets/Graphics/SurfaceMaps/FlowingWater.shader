Shader "CrazePath/Flowing Water"
{
    Properties
    {
        _Color ("Deep Water", Color) = (0.018, 0.13, 0.21, 1)
        _ShallowColor ("Shallow Water", Color) = (0.12, 0.29, 0.31, 1)
        [NoScaleOffset] _NormalMap ("Seamless Ripple Normal", 2D) = "bump" {}
        _NormalStrength ("Ripple Strength", Range(0, 1)) = 0.32
        _WaveScale ("World Ripple Scale", Float) = 0.22
        _FlowDirection ("Local Flow X/Y", Vector) = (0.94, 0.34, 0, 0)
        _FlowSpeed ("Flow Speed (Metres/Second)", Float) = 0.12
        _Smoothness ("Smoothness", Range(0, 1)) = 0.88
        _Opacity ("Deep Opacity", Range(0, 1)) = 0.94
        _DepthDistance ("Depth Colour Distance", Float) = 0.85
        _ShoreFade ("Soft Shore Distance", Float) = 0.16
        _FoamColor ("Shore Foam", Color) = (0.48, 0.65, 0.7, 1)
        _FoamStrength ("Shore Foam Strength", Range(0, 1)) = 0.14
        _FoamWidth ("Shore Foam Width", Float) = 0.28
        _Reflectivity ("Water Reflection F0", Color) = (0.04, 0.04, 0.04, 1)
        _PlanarDistortion ("Reflection Ripple Distortion", Float) = 0.22
        [HideInInspector] _WaterDepthAvailable ("Water Depth Available", Float) = 0
        [HideInInspector] _PlanarReflectionEnabled ("Planar Reflection Enabled", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        LOD 250
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf FlowingWater alpha:fade fullforwardshadows vertex:vert
        #include "UnityPBSLighting.cginc"

        sampler2D _NormalMap, _PlanarReflectionTexture;
        UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
        fixed4 _Color, _ShallowColor, _FoamColor;
        half3 _Reflectivity;
        half _NormalStrength, _WaveScale, _FlowSpeed, _Smoothness, _Opacity;
        half _DepthDistance, _ShoreFade, _FoamStrength, _FoamWidth, _WaterDepthAvailable;
        float4 _FlowDirection, _PlanarReflectionPlane;
        float4x4 _PlanarReflectionVP;
        half _PlanarReflectionEnabled, _PlanarReflectionMaxMip, _PlanarDistortion, _CrazePathPlanarCapture;
        half _CrazePathReflectionAttenuation;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
            float4 screenPos;
            INTERNAL_DATA
        };

        void vert(inout appdata_full v)
        {
            // Imported river meshes do not always contain tangents.
            if (dot(v.tangent.xyz, v.tangent.xyz) < 0.01)
            {
                float3 reference = abs(v.normal.y) < 0.99 ? float3(0, 1, 0) : float3(1, 0, 0);
                v.tangent = float4(normalize(cross(reference, v.normal)), 1);
            }
        }

        half4 LightingFlowingWater(SurfaceOutputStandardSpecular s, float3 viewDirection, UnityGI gi)
        {
            return LightingStandardSpecular(s, viewDirection, gi);
        }

        void LightingFlowingWater_GI(SurfaceOutputStandardSpecular s, UnityGIInput data, inout UnityGI gi)
        {
            LightingStandardSpecular_GI(s, data, gi);
            if (_CrazePathPlanarCapture > 0.5)
                gi.indirect.specular = 0;
            else if (_PlanarReflectionEnabled > 0.5)
            {
                float3 planeNormal = normalize(_PlanarReflectionPlane.xyz);
                float3 surfacePoint = data.worldPos - planeNormal * (dot(planeNormal, data.worldPos) + _PlanarReflectionPlane.w);
                float3 ripple = s.Normal - planeNormal * dot(s.Normal, planeNormal);
                float4 projected = mul(_PlanarReflectionVP, float4(surfacePoint + ripple * _PlanarDistortion, 1));
                float2 uv = projected.xy / max(projected.w, 0.001) * 0.5 + 0.5;
                #if UNITY_UV_STARTS_AT_TOP
                    uv.y = 1 - uv.y;
                #endif
                half mip = min(_PlanarReflectionMaxMip, (1 - s.Smoothness) * 5);
                half3 reflection = tex2Dlod(_PlanarReflectionTexture, float4(saturate(uv), 0, mip)).rgb;
                half edge = saturate(min(min(uv.x, uv.y), min(1 - uv.x, 1 - uv.y)) * 30);
                gi.indirect.specular = lerp(gi.indirect.specular, reflection, edge * step(0.001, projected.w));
            }
            gi.indirect.specular *= 1 - saturate(_CrazePathReflectionAttenuation);
        }

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            float2 flow = mul((float3x3)unity_ObjectToWorld, float3(_FlowDirection.xy, 0)).xz;
            flow /= max(length(flow), 0.001);
            float2 position = IN.worldPos.xz - flow * (_Time.y * _FlowSpeed);
            half3 broad = UnpackNormal(tex2D(_NormalMap, position * _WaveScale));
            half3 fine = UnpackNormal(tex2D(_NormalMap, position * (_WaveScale * 2.73) + float2(0.37, 0.19)));
            half2 ripple = (broad.xy + fine.xy * 0.32) * _NormalStrength;
            half3 geometryNormal = normalize(WorldNormalVector(IN, float3(0, 0, 1)));
            half3 perturbation = half3(ripple.x, 0, ripple.y);
            perturbation -= geometryNormal * dot(perturbation, geometryNormal);
            half3 normal = normalize(geometryNormal + perturbation);
            o.Normal = half3(dot(normal, WorldNormalVector(IN, float3(1, 0, 0))), dot(normal, WorldNormalVector(IN, float3(0, 1, 0))), dot(normal, geometryNormal));

            float eyeDepth = -mul(UNITY_MATRIX_V, float4(IN.worldPos, 1)).z;
            float sceneDepth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(IN.screenPos)));
            float3 view = normalize(UnityWorldSpaceViewDir(IN.worldPos));
            float thickness = max(0, sceneDepth - eyeDepth) * abs(dot(view, geometryNormal)) / max(abs(mul((float3x3)UNITY_MATRIX_V, view).z), 0.1);
            thickness = lerp(_DepthDistance * 2, thickness, _WaterDepthAvailable);
            half depthBlend = 1 - exp2(-thickness / max(_DepthDistance, 0.001));
            half shore = saturate(thickness / max(_ShoreFade, 0.001));
            half foamNoise = saturate(0.55 + broad.x * 1.7 + fine.y);
            half foam = (1 - smoothstep(0, max(_FoamWidth, 0.001), thickness)) * foamNoise * _FoamStrength;
            o.Albedo = lerp(lerp(_ShallowColor.rgb, _Color.rgb, depthBlend), _FoamColor.rgb, foam);
            o.Specular = _Reflectivity;
            o.Smoothness = _Smoothness - foam * 0.25;
            o.Occlusion = 1;
            o.Emission = o.Albedo * 0.035;
            half fresnel = pow(1 - saturate(dot(view, normal)), 4);
            o.Alpha = saturate(lerp(0.5, _Opacity, depthBlend) + fresnel * 0.1) * shore;
        }
        ENDCG
    }
    Fallback "Transparent/VertexLit"
}
