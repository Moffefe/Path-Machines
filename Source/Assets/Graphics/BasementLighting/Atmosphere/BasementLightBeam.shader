Shader "CrazePath/Basement Light Beam"
{
    Properties
    {
        [HDR] _BeamColor ("Scattered light", Color) = (0.38, 0.67, 0.82, 1)
        _Density ("Density per world unit", Range(0, 0.3)) = 0.06
        _NoiseStrength ("Drifting dust contrast", Range(0, 1)) = 0.4
        [PerRendererData] _Visibility ("Visibility", Float) = 1
        [PerRendererData] _Phase ("Dust phase", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        ZTest Always
        Cull Front

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _BeamColor;
            float _Density, _NoiseStrength, _Visibility, _Phase;

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float4 screenPosition : TEXCOORD0;
                float3 worldPosition : TEXCOORD1;
                UNITY_FOG_COORDS(2)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = UnityObjectToClipPos(v.vertex);
                o.worldPosition = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.screenPosition = ComputeScreenPos(o.position);
                UNITY_TRANSFER_FOG(o, o.position);
                return o;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float3 p)
            {
                float3 cell = floor(p);
                float3 t = frac(p);
                t = t * t * (3.0 - 2.0 * t);
                return lerp(lerp(lerp(Hash(cell), Hash(cell + float3(1,0,0)), t.x), lerp(Hash(cell + float3(0,1,0)), Hash(cell + float3(1,1,0)), t.x), t.y), lerp(lerp(Hash(cell + float3(0,0,1)), Hash(cell + float3(1,0,1)), t.x), lerp(Hash(cell + float3(0,1,1)), Hash(cell + float3(1,1,1)), t.x), t.y), t.z);
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 worldRay = normalize(i.worldPosition - _WorldSpaceCameraPos);
                float3 origin = mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1)).xyz;
                float3 ray = mul((float3x3)unity_WorldToObject, worldRay);
                float sceneDepth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screenPosition)));
                float rayDepth = max(0.0001, -mul((float3x3)UNITY_MATRIX_V, worldRay).z);
                float opaqueDistance = sceneDepth / rayDepth;

                // The mesh is a closed frustum along local Z, with radius 0.08 at its source and 1 at its end.
                // Clip a world-length ray against its caps and side before integrating six soft density samples.
                float safeZ = abs(ray.z) > 0.000001 ? ray.z : 0.000001;
                float capA = -origin.z / safeZ;
                float capB = (1.0 - origin.z) / safeZ;
                float start = max(0.0, min(capA, capB));
                float end = min(opaqueDistance, max(capA, capB));
                float r = 0.08 + 0.92 * origin.z;
                float a = dot(ray.xy, ray.xy) - 0.8464 * ray.z * ray.z;
                float b = dot(origin.xy, ray.xy) - 0.92 * ray.z * r;
                float c = dot(origin.xy, origin.xy) - r * r;
                float discriminant = b * b - a * c;
                if (discriminant >= 0.0 && abs(a) > 0.000001)
                {
                    float root = sqrt(discriminant);
                    float first = (-b - root) / a;
                    float last = (-b + root) / a;
                    float low = min(first, last);
                    float high = max(first, last);
                    if (a > 0.0)
                    {
                        start = max(start, low);
                        end = min(end, high);
                    }
                    else if (start > low)
                        start = max(start, high);
                    else
                        end = min(end, low);
                }
                float length = max(0.0, end - start);
                float step = length / 6.0;
                float density = 0.0;
                [unroll] for (int sampleIndex = 0; sampleIndex < 6; ++sampleIndex)
                {
                    float distance = start + (sampleIndex + 0.5) * step;
                    float3 p = origin + ray * distance;
                    float radius = max(0.08, 0.08 + 0.92 * p.z);
                    float radial = saturate(1.0 - dot(p.xy, p.xy) / (radius * radius));
                    float capFade = smoothstep(0.0, 0.08, p.z) * (1.0 - smoothstep(0.65, 1.0, p.z));
                    float dust = Noise(p * float3(7.0, 7.0, 9.0) + float3(_Phase, _Time.y * 0.06, _Time.y * 0.025));
                    density += radial * radial * capFade * lerp(1.0, 0.45 + dust, _NoiseStrength);
                }
                float scatter = (1.0 - exp(-density * step * _Density)) * _Visibility;
                float4 color = float4(_BeamColor.rgb * scatter, 0.0);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, color, float4(0,0,0,0));
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}
