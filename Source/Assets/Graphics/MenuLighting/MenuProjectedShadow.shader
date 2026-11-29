Shader "CrazePath/Menu/Projected Shadow"
{
    Properties
    {
        _ShadowTex ("Animated silhouette", 2D) = "black" {}
        _Color ("Shadow tint and strength", Color) = (0.20, 0.30, 0.38, 0.58)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Blend DstColor Zero
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            sampler2D _ShadowTex;
            float4 _Region;
            float4 _Contact;
            float _ContactStrength;
            struct v2f { float4 vertex : SV_POSITION; float2 world : TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xz;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = (i.world - _Region.xy) * _Region.zw + 0.5;
                float silhouette = tex2D(_ShadowTex, uv).r * _Color.a;
                float2 contact = (i.world - _Contact.xy) * _Contact.zw;
                float contactMask = pow(saturate(1 - dot(contact, contact)), 2) * _ContactStrength;
                float shadow = 1 - (1 - silhouette) * (1 - contactMask);
                return fixed4(lerp(1, _Color.rgb, shadow), 1);
            }
            ENDCG
        }
    }
}
