Shader "CrazePath/Menu Atlas Surfaces"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Base (RGB)", 2D) = "white" {}
        [NoScaleOffset] _SurfaceMask ("Surface Mask (R Glass, G Metal)", 2D) = "black" {}
        _GlassReflectivity ("Glass Reflection Color (F0)", Color) = (0.14, 0.18, 0.22, 1)
        _GlassSmoothness ("Glass Smoothness", Range(0, 1)) = 0.9
        _GlassDiffuseStrength ("Glass Diffuse Strength", Range(0, 1)) = 0.65
        _MetalReflectivity ("Metal Reflection Color (F0)", Color) = (0.24, 0.25, 0.26, 1)
        _MetalSmoothness ("Metal Smoothness", Range(0, 1)) = 0.66
        _MetalDiffuseStrength ("Metal Diffuse Strength", Range(0, 1)) = 0.8
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "CrazePathReflections"="True" }
        LOD 300

        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf MenuSurfaces fullforwardshadows exclude_path:deferred
        #include "UnityPBSLighting.cginc"

        sampler2D _MainTex;
        sampler2D _SurfaceMask;
        fixed4 _Color;
        half3 _GlassReflectivity;
        half _GlassSmoothness;
        half _GlassDiffuseStrength;
        half3 _MetalReflectivity;
        half _MetalSmoothness;
        half _MetalDiffuseStrength;

        struct Input
        {
            float2 uv_MainTex;
        };

        float3 ReflectionViewDirection(float3 viewDirection)
        {
            return normalize(lerp(viewDirection, UNITY_MATRIX_V[2].xyz, unity_OrthoParams.w));
        }

        half4 LightingMenuSurfaces(SurfaceOutputStandardSpecular s, float3 viewDirection, UnityGI gi)
        {
            half4 reflective = LightingStandardSpecular(s, ReflectionViewDirection(viewDirection), gi);
            half3 matte = s.Albedo * (gi.light.color * saturate(dot(s.Normal, gi.light.dir)) + gi.indirect.diffuse);
            half hasReflection = step(0.0001h, dot(s.Specular, half3(1, 1, 1)));
            return lerp(half4(matte, s.Alpha), reflective, hasReflection);
        }

        void LightingMenuSurfaces_GI(SurfaceOutputStandardSpecular s, UnityGIInput data, inout UnityGI gi)
        {
            data.worldViewDir = ReflectionViewDirection(data.worldViewDir);
            LightingStandardSpecular_GI(s, data, gi);
        }

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            // The menu atlas reuses colors. This authored mask covers only UVs exclusive to the selected glass and metal polygons.
            half2 surfaces = saturate(tex2D(_SurfaceMask, IN.uv_MainTex).rg);
            half diffuseStrength = 1 - surfaces.r * (1 - _GlassDiffuseStrength) - surfaces.g * (1 - _MetalDiffuseStrength);
            o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb * diffuseStrength;
            o.Specular = _GlassReflectivity * surfaces.r + _MetalReflectivity * surfaces.g;
            o.Smoothness = _GlassSmoothness * surfaces.r + _MetalSmoothness * surfaces.g;
            o.Occlusion = 1;
            o.Alpha = 1;
        }
        ENDCG
    }

    Fallback "Diffuse"
}
