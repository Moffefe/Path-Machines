Shader "CrazePath/Atmosphere/Backdrop Surface"
{
    Properties
    {
        _MainTex ("Complete source atlas", 2D) = "white" {}
        _Color ("Tint", Color) = (0.7,0.82,0.84,1)
        _WorldScale ("Ground world repeats (zero uses atlas UV)", Float) = 0
        _Variation ("Broad ground variation", Range(0,1)) = 0
        _Cutoff ("Foliage alpha cutoff", Range(0,1)) = 0
        _Visibility ("Visibility", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="CrazePathBackdrop" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST, _Color;
            float _WorldScale, _Variation, _Cutoff;
            UNITY_INSTANCING_BUFFER_START(Backdrop)
                UNITY_DEFINE_INSTANCED_PROP(float, _Visibility)
            UNITY_INSTANCING_BUFFER_END(Backdrop)
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 light:TEXCOORD1; float3 world:TEXCOORD2; float4 screen:TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v,o);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.uv=_WorldScale>0 ? o.world.xz*_WorldScale : TRANSFORM_TEX(v.uv,_MainTex);
                float3 normal=UnityObjectToWorldNormal(v.normal);
                o.light=max(float3(0.5,0.56,0.62),ShadeSH9(float4(normal,1)))+_LightColor0.rgb*saturate(dot(normal,_WorldSpaceLightPos0.xyz))*0.65;
                o.screen=ComputeScreenPos(o.pos);
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float visibility=UNITY_ACCESS_INSTANCED_PROP(Backdrop,_Visibility);
                float2 pixel=floor(i.screen.xy/i.screen.w*_ScreenParams.xy);
                clip(visibility-frac(52.9829189*frac(dot(pixel,float2(0.06711056,0.00583715)))));
                float variation=1-_Variation*(0.5+0.25*sin(i.world.x*0.075+sin(i.world.z*0.091))+0.25*sin(i.world.z*0.13));
                fixed4 albedo=tex2D(_MainTex,i.uv);
                clip(albedo.a-_Cutoff);
                fixed4 color=fixed4(albedo.rgb*_Color.rgb*i.light*variation,1);
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                    // Evaluate fog at the visible world point; large overlapping ground quads must agree even on mobile.
                    UNITY_CALC_FOG_FACTOR_RAW(max(0,-UnityWorldToViewPos(i.world).z));
                    UNITY_FOG_LERP_COLOR(color,unity_FogColor,unityFogFactor);
                #endif
                return color;
            }
            ENDCG
        }
        // Depth is required for the mist to stop at the distant ground and vegetation.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _WorldScale, _Cutoff;
            UNITY_INSTANCING_BUFFER_START(Backdrop)
                UNITY_DEFINE_INSTANCED_PROP(float, _Visibility)
            UNITY_INSTANCING_BUFFER_END(Backdrop)
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { V2F_SHADOW_CASTER; float2 uv:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v,o);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.uv=_WorldScale>0 ? world.xz*_WorldScale : TRANSFORM_TEX(v.uv,_MainTex);
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                clip(tex2D(_MainTex,i.uv).a-_Cutoff);
                float2 pixel=floor(i.pos.xy);
                clip(UNITY_ACCESS_INSTANCED_PROP(Backdrop,_Visibility)-frac(52.9829189*frac(dot(pixel,float2(0.06711056,0.00583715)))));
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
