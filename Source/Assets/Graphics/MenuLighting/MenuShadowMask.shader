Shader "Hidden/CrazePath/Menu/Shadow Mask"
{
    Properties { _MainTex ("Mask", 2D) = "black" {} }
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        Pass
        {
            Blend One One
            BlendOp Max
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Region;
            float4 _Projection;
            struct v2f { float4 vertex : SV_POSITION; float height : TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.height = world.y - _Projection.z;
                float2 projected = world.xz - _Projection.xy * o.height;
                float2 uv = (projected - _Region.xy) * _Region.zw + 0.5;
                o.vertex = float4(uv * 2 - 1, 0.5, 1);
                #if UNITY_UV_STARTS_AT_TOP
                    o.vertex.y = -o.vertex.y;
                #endif
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                clip(i.height + 0.02);
                return 1;
            }
            ENDCG
        }
        Pass
        {
            Blend Off
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _BlurStep;
            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 step = _BlurStep.xy * 0.5;
                float mask = tex2D(_MainTex, i.uv).r * 0.204164;
                mask += (tex2D(_MainTex, i.uv + step).r + tex2D(_MainTex, i.uv - step).r) * 0.180174;
                mask += (tex2D(_MainTex, i.uv + step * 2).r + tex2D(_MainTex, i.uv - step * 2).r) * 0.123832;
                mask += (tex2D(_MainTex, i.uv + step * 3).r + tex2D(_MainTex, i.uv - step * 3).r) * 0.066282;
                mask += (tex2D(_MainTex, i.uv + step * 4).r + tex2D(_MainTex, i.uv - step * 4).r) * 0.027631;
                return mask;
            }
            ENDCG
        }
    }
}
