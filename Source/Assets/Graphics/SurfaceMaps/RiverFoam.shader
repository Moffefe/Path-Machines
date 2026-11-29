Shader "CrazePath/River Foam"
{
    Properties
    {
        _TextureSample0 ("Foam Noise A", 2D) = "white" {}
        _TextureSample1 ("Foam Noise B", 2D) = "white" {}
        _Color0 ("Foam Tint / Opacity", Color) = (0.48, 0.65, 0.7, 0.28)
        _ScaleWidth ("Width Scale", Float) = 12.49
        _Acceleration ("Length Scale", Float) = -26.1
        _AScaleX ("Noise A X", Float) = 0.21
        _AScaleY ("Noise A Y", Float) = 0.12
        _BScaleX ("Noise B X", Float) = 0.5
        _BScaleY ("Noise B Y", Float) = 0.22
        _HorizontalSpeed ("Flow Speed", Float) = 0.1
        _VerticalSpeed ("Cross Flow", Float) = 0
        _BSpeed ("Secondary Flow", Float) = 0.04
        _Bias ("Band Centre", Float) = 0.5
        _Cutoff ("Foam Threshold", Range(0, 1)) = 0.32
        _Feather ("Foam Softness", Range(0.01, 0.5)) = 0.22
    }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _TextureSample0, _TextureSample1;
            fixed4 _Color0;
            float _ScaleWidth, _Acceleration, _AScaleX, _AScaleY, _BScaleX, _BScaleY;
            float _HorizontalSpeed, _VerticalSpeed, _BSpeed, _Bias, _Cutoff, _Feather;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                UNITY_TRANSFER_FOG(o, o.vertex);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv * float2(_ScaleWidth, _Acceleration);
                float2 a = (uv + float2(_Time.y * _HorizontalSpeed, -_Time.y * _VerticalSpeed)) * float2(_AScaleX, _AScaleY);
                float2 b = (uv - float2(_Time.y * _HorizontalSpeed * 0.35, _Time.y * _BSpeed)) * float2(_BScaleX, _BScaleY);
                half noise = tex2D(_TextureSample0, a).r * tex2D(_TextureSample1, b).r;
                half band = saturate(1 - abs(i.uv.y - _Bias) * 2);
                half foam = smoothstep(_Cutoff, _Cutoff + _Feather, noise * band);
                half3 illumination = max(ShadeSH9(half4(0, 1, 0, 1)), half3(0.25, 0.3, 0.35));
                fixed4 color = fixed4(_Color0.rgb * illumination, foam * _Color0.a);
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
}
