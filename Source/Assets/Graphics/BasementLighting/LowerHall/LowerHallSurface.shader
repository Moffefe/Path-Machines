Shader "CrazePath/Basement/Lower Hall Surface"
{
    Properties
    {
        _Color ("Surface tint", Color) = (0.24,0.3,0.36,1)
        _SurfaceTex ("Floor base color", 2D) = "white" {}
        _WorldUVScale ("Texture repeats per world meter", Float) = 0.2
        _TextureStrength ("World texture influence", Range(0,1)) = 0
        _FogColor ("Distant atmosphere", Color) = (0.025,0.05,0.08,1)
        _FogStart ("Atmosphere start", Float) = 18
        _FogEnd ("Atmosphere end", Float) = 80
        _FloorHeight ("Lower floor height", Float) = -12
        _LowMistStrength ("Low atmosphere", Range(0,1)) = 0.45
        [PerRendererData] _CeilingHeight ("Maximum background world height", Float) = -3.25
        [PerRendererData] _Visibility ("Visibility", Range(0,1)) = 1
        [PerRendererData] _Tint ("Cell tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="CrazePathNoOutline" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _SurfaceTex;
            float4 _Color, _FogColor;
            float _WorldUVScale, _TextureStrength, _FogStart, _FogEnd, _FloorHeight, _LowMistStrength;
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _Visibility)
                UNITY_DEFINE_INSTANCED_PROP(float, _CeilingHeight)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            v2f vert(appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v,o);
                o.pos=UnityObjectToClipPos(v.vertex); o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal); o.color=v.color; return o;
            }
            float4 frag(v2f i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                // Background geometry must stay below the route, including depth and shadow rendering.
                clip(UNITY_ACCESS_INSTANCED_PROP(Props,_CeilingHeight)-i.world.y);
                float visibility=UNITY_ACCESS_INSTANCED_PROP(Props,_Visibility);
                float dither=frac(sin(dot(floor(i.world*20),float3(12.9898,78.233,37.719)))*43758.5453);
                clip(visibility+0.0001-dither);
                float3 n=normalize(i.normal);
                float shape=0.36+0.3*saturate(n.y)+0.22*saturate(dot(n,normalize(float3(-0.4,0.7,-0.6))));
                float3 albedoSample=tex2D(_SurfaceTex,i.world.xz*_WorldUVScale).rgb;
                float3 color=i.color.rgb*_Color.rgb*UNITY_ACCESS_INSTANCED_PROP(Props,_Tint).rgb*shape*lerp(1,albedoSample,_TextureStrength);
                float distanceFog=smoothstep(_FogStart,max(_FogStart+1,_FogEnd),distance(_WorldSpaceCameraPos,i.world));
                float lowFog=(1-smoothstep(_FloorHeight+0.5,_FloorHeight+7,i.world.y))*_LowMistStrength;
                return float4(lerp(color,_FogColor.rgb,1-(1-distanceFog)*(1-lowFog)),1);
            }
            ENDCG
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            CGPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #pragma target 3.0
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _Visibility)
                UNITY_DEFINE_INSTANCED_PROP(float, _CeilingHeight)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct v2fDepth { V2F_SHADOW_CASTER; float3 world:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            v2fDepth vertDepth(appdata_base v)
            {
                v2fDepth o;
                UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v,o);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 fragDepth(v2fDepth i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                // Background geometry must stay below the route, including depth and shadow rendering.
                clip(UNITY_ACCESS_INSTANCED_PROP(Props,_CeilingHeight)-i.world.y);
                float visibility=UNITY_ACCESS_INSTANCED_PROP(Props,_Visibility);
                float dither=frac(sin(dot(floor(i.world*20),float3(12.9898,78.233,37.719)))*43758.5453);
                clip(visibility+0.0001-dither);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    FallBack Off
}