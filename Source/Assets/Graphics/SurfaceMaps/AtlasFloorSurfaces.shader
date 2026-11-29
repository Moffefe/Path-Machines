Shader "CrazePath/Atlas Floor Surfaces"
{
    Properties
    {
        _Color ("Atlas Tint", Color) = (1, 1, 1, 1)
        _MainTex ("Color Atlas (RGB)", 2D) = "white" {}
        _MatCap ("MatCap (RGB)", 2D) = "white" {}
        _MatCapStrength ("MatCap Influence", Range(0, 1)) = 0
        _MatCapDetailStrength ("Detail Influence On MatCap", Range(0, 1)) = 0.5
        _DiffuseStrength ("Diffuse Strength", Range(0, 1)) = 1
        [NoScaleOffset] _ReflectionMask ("Atlas Reflection Mask", 2D) = "white" {}
        _ReflectionTint ("Reflective Surface Tint", Color) = (1, 1, 1, 1)
        _MatteDiffuseStrength ("Unmasked Diffuse Strength", Range(0, 1)) = 1
        _Reflectivity ("Reflection Color (F0)", Color) = (0.04, 0.04, 0.04, 1)
        _Smoothness ("Dry Smoothness", Range(0, 1)) = 0.3
        [NoScaleOffset] _MetalMask ("Atlas Metal Mask", 2D) = "black" {}
        _MetalMaskStrength ("Atlas Metal Mask Strength", Range(0, 1)) = 0
        _MetalReflectivity ("Masked Metal Reflection Color (F0)", Color) = (0.45, 0.48, 0.5, 1)
        _MetalSmoothness ("Masked Metal Smoothness", Range(0, 1)) = 0.65
        _MetalAtlasSurfaceStrength ("Masked Metal Atlas Roughness", Range(0, 1)) = 0
        _MetalDiffuseStrength ("Masked Metal Diffuse Strength", Range(0, 1)) = 0.72
        _MetalDetailNormalStrength ("Masked Metal Detail Normal Strength", Range(0, 1)) = 0
        [NoScaleOffset] _AtlasNormalMap ("Atlas Relief Normal", 2D) = "bump" {}
        _AtlasReliefStrength ("Atlas Relief Strength", Range(0, 8)) = 0
        [NoScaleOffset] _AtlasSurfaceMap ("Atlas Surface (R Height, G Roughness, B Reflection Occlusion, A Water)", 2D) = "white" {}
        _AtlasSurfaceStrength ("Atlas Surface Influence", Range(0, 1)) = 0
        [NoScaleOffset] _DetailNormalMap ("World Detail Normal", 2D) = "bump" {}
        [NoScaleOffset] _SurfaceDetail ("World Detail (R Wetness, G Smoothness, B Height)", 2D) = "gray" {}
        _DetailScale ("Detail Repeats Per World Unit", Range(0.05, 8)) = 1
        _DetailNormalStrength ("Detail Normal Strength", Range(0, 1)) = 0
        _SmoothnessVariation ("Smoothness Variation", Range(0, 1)) = 0
        _DetailAlbedoStrength ("Subtle Detail Shading", Range(0, 0.3)) = 0
        _Dampness ("Overall Surface Dampness", Range(0, 1)) = 0
        _Wetness ("Wet Patch Amount", Range(0, 1)) = 0
        _WetScale ("Wet Patch Repeats Per World Unit", Range(0.05, 4)) = 0.22
        _WetThreshold ("Wet Patch Threshold", Range(0, 1)) = 0.5
        _PuddleEdgeSoftness ("Puddle Edge Softness", Range(0.01, 0.5)) = 0.2
        _WetSmoothness ("Wet Patch Smoothness", Range(0, 1)) = 0.88
        _WetReflectivity ("Wet Reflection Color (F0)", Color) = (0.055, 0.055, 0.055, 1)
        _WetDarkening ("Wet Patch Color Multiplier", Range(0.2, 1)) = 0.72
        _PuddleDarkening ("Puddle Shape Color Multiplier", Range(0.2, 1)) = 1
        _WetFacing ("Restrict Wetness To Upward Faces", Range(0, 1)) = 1
        _WetNormalFlattening ("Wet Surface Detail Flattening", Range(0, 1)) = 0
        _WetHighlightFiltering ("Wet Highlight Filtering", Range(0, 1)) = 0
        _PlanarNormalDistortion ("Planar Relief Distortion (World Units)", Range(0, 0.25)) = 0.08
        _PlanarRoughnessBlur ("Planar Roughness Blur", Range(0, 8)) = 6
        [NoScaleOffset] _EmissionMask ("Atlas Emission Mask", 2D) = "white" {}
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _EmissionThreshold ("Emission Atlas Brightness Threshold", Range(0, 1)) = 0
        _EmissionFeather ("Emission Threshold Feather", Range(0.01, 0.5)) = 0.1
        _EmissionFacing ("Restrict Emission To Upward Faces", Range(0, 1)) = 0
        _EmissionAlbedoWeight ("Emission Uses Atlas Color", Range(0, 1)) = 0
        _EmissionTintWeight ("Emission Uses Material Tint", Range(0, 1)) = 0
        [HideInInspector] _PlanarReflectionTexture ("Planar Reflection", 2D) = "black" {}
        [HideInInspector] _PlanarReflectionEnabled ("Planar Reflection Enabled", Float) = 0
        [HideInInspector] _PlanarReflectionPlane ("Planar Reflection Plane", Vector) = (0, 1, 0, 0)
        [HideInInspector] _PlanarReflectionMaxMip ("Planar Reflection Maximum Mip", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="CrazePathFloor" "Queue"="Geometry+2" "CrazePathReflections"="True" }
        Stencil { Ref 1 Comp NotEqual }
        LOD 300

        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf AtlasSurfaces fullforwardshadows vertex:vert exclude_path:deferred
        #pragma multi_compile _ CRAZEPATH_WINDOW_SOFT_SHADOWS
        #pragma target 4.0 CRAZEPATH_WINDOW_SOFT_SHADOWS
        #include "Assets/Graphics/SurfaceMaps/AtlasSurfaces.cginc"
        ENDCG
    }

    Fallback "Diffuse"
}
