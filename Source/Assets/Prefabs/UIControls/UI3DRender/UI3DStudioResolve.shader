Shader "Hidden/CrazePath/UI3DStudioResolve"
{
    Properties { _MainTex ("HDR portrait", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            float4 frag(v2f_img input) : SV_Target
            {
                float4 portrait = tex2D(_MainTex, input.uv);
                // MSAA resolves against transparent black; UI/Default expects straight alpha.
                float3 color = max(portrait.rgb / max(portrait.a, .0001), 0);
                #if defined(UNITY_COLORSPACE_GAMMA)
                    color = float3(GammaToLinearSpaceExact(color.r), GammaToLinearSpaceExact(color.g), GammaToLinearSpaceExact(color.b));
                #endif
                // Preserve the material's midtones and hue, rolling only bright reflections towards white.
                float peak = max(color.r, max(color.g, color.b));
                float excess = max(peak - .75, 0);
                float mappedPeak = .75 + .25 * excess / (excess + .25);
                if (peak > .75) color *= mappedPeak / peak;
                #if defined(UNITY_COLORSPACE_GAMMA)
                    color = float3(LinearToGammaSpaceExact(color.r), LinearToGammaSpaceExact(color.g), LinearToGammaSpaceExact(color.b));
                #endif
                return float4(color, portrait.a);
            }
            ENDCG
        }
    }
}
