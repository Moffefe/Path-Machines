#ifndef CRAZEPATH_ATLAS_SURFACES_INCLUDED
#define CRAZEPATH_ATLAS_SURFACES_INCLUDED

        #include "UnityPBSLighting.cginc"
        #include "Assets/Resources/Materials/Shaders/WindowSoftShadows.cginc"

        sampler2D _MainTex, _MatCap, _ReflectionMask, _MetalMask, _AtlasNormalMap, _AtlasSurfaceMap, _DetailNormalMap, _SurfaceDetail, _EmissionMask;
        sampler2D _PlanarReflectionTexture;
        fixed4 _Color, _ReflectionTint;
        half3 _Reflectivity, _MetalReflectivity, _WetReflectivity, _EmissionColor;
        half _MatCapStrength, _MatCapDetailStrength, _DiffuseStrength, _MatteDiffuseStrength, _Smoothness;
        half _MetalMaskStrength, _MetalSmoothness, _MetalDiffuseStrength, _MetalDetailNormalStrength, _MetalAtlasSurfaceStrength;
        half _AtlasReliefStrength, _AtlasSurfaceStrength;
        half _DetailScale, _DetailNormalStrength, _SmoothnessVariation, _DetailAlbedoStrength;
        half _Dampness, _Wetness, _WetScale, _WetThreshold, _WetSmoothness, _WetDarkening, _WetFacing, _WetNormalFlattening;
        half _PuddleDarkening, _PuddleEdgeSoftness, _WetHighlightFiltering;
        half _EmissionThreshold, _EmissionFeather, _EmissionFacing, _EmissionAlbedoWeight, _EmissionTintWeight;
        float4x4 _PlanarReflectionVP;
        half _PlanarReflectionEnabled, _CrazePathPlanarCapture;
        half _CrazePathReflectionAttenuation;
        float4 _PlanarReflectionPlane;
        half _PlanarNormalDistortion, _PlanarRoughnessBlur, _PlanarReflectionMaxMip;

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            // Some original low-poly imports have no tangents. Their atlas UVs remain unchanged.
            if (dot(v.tangent.xyz, v.tangent.xyz) < 0.01)
            {
                float3 reference = abs(v.normal.y) < 0.99 ? float3(0, 1, 0) : float3(1, 0, 0);
                v.tangent = float4(normalize(cross(reference, v.normal)), 1);
            }
        }

        half3 WorldDetail(float3 position, half3 weights)
        {
            return tex2D(_SurfaceDetail, position.zy).rgb * weights.x + tex2D(_SurfaceDetail, position.xz).rgb * weights.y + tex2D(_SurfaceDetail, position.xy).rgb * weights.z;
        }

        float3 ReflectionViewDirection(float3 viewDirection)
        {
            return normalize(lerp(viewDirection, UNITY_MATRIX_V[2].xyz, unity_OrthoParams.w));
        }

        half4 LightingAtlasSurfaces(SurfaceOutputStandardSpecular s, float3 viewDirection, UnityGI gi)
        {
            return LightingStandardSpecular(s, ReflectionViewDirection(viewDirection), gi);
        }

        void LightingAtlasSurfaces_GI(SurfaceOutputStandardSpecular s, UnityGIInput data, inout UnityGI gi)
        {
            data.worldViewDir = ReflectionViewDirection(data.worldViewDir);
            LightingStandardSpecular_GI(s, data, gi);
            if (_CrazePathPlanarCapture > 0.5 && _Dampness + _Wetness > 0.001)
            {
                // A wet floor must not feed the moving environment cubemap back into another reflection.
                gi.indirect.specular = 0;
            }
            else if (_PlanarReflectionEnabled > 0.5)
            {
                half3 planeNormal = normalize(_PlanarReflectionPlane.xyz);
                // Relief changes the reflected image, but must not switch wet pixels back to the moving probe.
                float3 geometryNormal = normalize(cross(ddx(data.worldPos), ddy(data.worldPos)));
                half planeFacing = smoothstep(0.1, 0.8, abs(dot(geometryNormal, planeNormal)));
                float3 surfacePoint = data.worldPos - planeNormal * (dot(planeNormal, data.worldPos) + _PlanarReflectionPlane.w);
                float3 reliefOffset = s.Normal - planeNormal * dot(s.Normal, planeNormal);
                float4 reflectedPosition = mul(_PlanarReflectionVP, float4(surfacePoint + reliefOffset * _PlanarNormalDistortion, 1));
                float2 reflectionUV = reflectedPosition.xy / reflectedPosition.w * 0.5 + 0.5;
                #if UNITY_UV_STARTS_AT_TOP
                    reflectionUV.y = 1 - reflectionUV.y;
                #endif
                half roughness = 1 - s.Smoothness;
                half mip = min(_PlanarReflectionMaxMip, roughness * (1.7 - 0.7 * roughness) * _PlanarRoughnessBlur);
                half3 reflection = tex2Dlod(_PlanarReflectionTexture, float4(saturate(reflectionUV), 0, mip)).rgb;
                gi.indirect.specular = lerp(gi.indirect.specular, reflection, planeFacing);
            }
            gi.indirect.specular *= 1 - saturate(_CrazePathReflectionAttenuation);
        }

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            fixed3 atlas = tex2D(_MainTex, IN.uv_MainTex).rgb;
            half metalMask = 0;
            UNITY_BRANCH
            if (_MetalMaskStrength > 0.001)
                metalMask = tex2D(_MetalMask, IN.uv_MainTex).r * _MetalMaskStrength;
            half3 worldNormal = normalize(WorldNormalVector(IN, float3(0, 0, 1)));
            half4 atlasSurface = half4(0.5, 0.5, 1, 1);
            UNITY_BRANCH
            if (_AtlasSurfaceStrength > 0.001)
                atlasSurface = tex2D(_AtlasSurfaceMap, IN.uv_MainTex);
            half3 reliefNormal = worldNormal;
            UNITY_BRANCH
            if (_AtlasReliefStrength > 0.001)
            {
                // Recover the atlas orientation even on imports with missing or unrelated tangents.
                float3 positionDX = ddx(IN.worldPos);
                float3 positionDY = ddy(IN.worldPos);
                float2 uvDX = ddx(IN.uv_MainTex);
                float2 uvDY = ddy(IN.uv_MainTex);
                float determinant = uvDX.x * uvDY.y - uvDX.y * uvDY.x;
                half3 atlasNormal = UnpackNormal(tex2D(_AtlasNormalMap, IN.uv_MainTex));
                atlasNormal = normalize(half3(atlasNormal.xy * _AtlasReliefStrength, max(atlasNormal.z, 0.001)));
                if (abs(determinant) > 0.0000000001)
                {
                    float orientation = determinant < 0 ? -1 : 1;
                    float3 tangent = (positionDX * uvDY.y - positionDY * uvDX.y) * orientation;
                    tangent -= worldNormal * dot(tangent, worldNormal);
                    if (dot(tangent, tangent) > 0.0000000000000001)
                    {
                        tangent = normalize(tangent);
                        float3 bitangentDirection = (positionDY * uvDX.x - positionDX * uvDY.x) * orientation;
                        float3 bitangent = cross(worldNormal, tangent);
                        bitangent *= dot(bitangent, bitangentDirection) < 0 ? -1 : 1;
                        reliefNormal = normalize(tangent * atlasNormal.x + bitangent * atlasNormal.y + worldNormal * atlasNormal.z);
                    }
                }
            }
            half3 weights = pow(abs(worldNormal), 4);
            weights /= max(dot(weights, half3(1, 1, 1)), 0.0001);
            float3 detailPosition = IN.worldPos * _DetailScale;
            half3 detail = WorldDetail(detailPosition, weights);
            half3 normalX = UnpackNormal(tex2D(_DetailNormalMap, detailPosition.zy));
            half3 normalY = UnpackNormal(tex2D(_DetailNormalMap, detailPosition.xz));
            half3 normalZ = UnpackNormal(tex2D(_DetailNormalMap, detailPosition.xy));
            half3 perturbation = half3(0, normalX.y, normalX.x) * weights.x + half3(normalY.x, 0, normalY.y) * weights.y + half3(normalZ.x, normalZ.y, 0) * weights.z;
            perturbation -= worldNormal * dot(perturbation, worldNormal);
            half puddle = 0;
            UNITY_BRANCH
            if (_Wetness > 0.001)
            {
                half patchNoise = WorldDetail(IN.worldPos * _WetScale, weights).r;
                puddle = smoothstep(_WetThreshold, min(1, _WetThreshold + max(0.01, _PuddleEdgeSoftness)), patchNoise) * _Wetness;
            }
            half waterEligibility = lerp(1, smoothstep(0.15, 0.85, worldNormal.y), _WetFacing) * lerp(1, atlasSurface.a, _AtlasSurfaceStrength);
            puddle *= waterEligibility;
            half wet = max(_Dampness * waterEligibility, puddle);
            half normalStrength = lerp(_DetailNormalStrength, _MetalDetailNormalStrength, metalMask) * (1 - wet * _WetNormalFlattening);
            // Water softens the stone grain while tile bevels and drain bars retain their shape.
            perturbation -= reliefNormal * dot(perturbation, reliefNormal);
            half3 detailNormal = normalize(reliefNormal + perturbation * normalStrength);
            o.Normal = half3(dot(detailNormal, WorldNormalVector(IN, float3(1, 0, 0))), dot(detailNormal, WorldNormalVector(IN, float3(0, 1, 0))), dot(detailNormal, worldNormal));
            half reflectionMask = tex2D(_ReflectionMask, IN.uv_MainTex).r;
            half3 baseColor = atlas * _Color.rgb * lerp(1, _ReflectionTint.rgb, reflectionMask);
            half3 matcapNormal = normalize(lerp(worldNormal, detailNormal, _MatCapDetailStrength));
            half3 viewNormal = mul((float3x3)UNITY_MATRIX_V, matcapNormal);
            half3 matcap = tex2D(_MatCap, viewNormal.xy * 0.5 + 0.5).rgb * 2;
            o.Albedo = baseColor * lerp(1, matcap, _MatCapStrength) * lerp(_MatteDiffuseStrength, _DiffuseStrength, reflectionMask);
            o.Albedo *= lerp(1, _WetDarkening, wet) * lerp(1, lerp(0.7, 1.1, detail.b), _DetailAlbedoStrength);
            // The puddle silhouette remains visible when a highlight or environment reflection moves away.
            o.Albedo *= lerp(1, _PuddleDarkening, puddle);
            o.Albedo *= lerp(1, _MetalDiffuseStrength, metalMask);
            o.Specular = lerp(_Reflectivity, _WetReflectivity, wet) * reflectionMask;
            o.Specular = lerp(o.Specular, _MetalReflectivity, metalMask);
            half reflectionOcclusion = lerp(1, atlasSurface.b, _AtlasSurfaceStrength);
            o.Specular *= reflectionOcclusion;
            half drySmoothness = lerp(_Smoothness, 1 - atlasSurface.g, _AtlasSurfaceStrength);
            drySmoothness = saturate(drySmoothness + (detail.g - 0.5) * _SmoothnessVariation);
            o.Smoothness = lerp(drySmoothness, _WetSmoothness, wet) * reflectionMask;
            half metalSmoothness = lerp(saturate(_MetalSmoothness + (detail.g - 0.5) * _SmoothnessVariation), drySmoothness, _MetalAtlasSurfaceStrength * _AtlasSurfaceStrength);
            o.Smoothness = lerp(o.Smoothness, metalSmoothness, metalMask);
            UNITY_BRANCH
            if (_WetHighlightFiltering > 0.001)
            {
                float3 normalDX = ddx(detailNormal);
                float3 normalDY = ddy(detailNormal);
                float variance = 0.5 * (dot(normalDX, normalDX) + dot(normalDY, normalDY));
                float roughness = 1 - o.Smoothness;
                o.Smoothness = 1 - sqrt(saturate(roughness * roughness + min(0.15, variance * _WetHighlightFiltering) * wet));
            }
            o.Emission = 0;
            UNITY_BRANCH
            if (dot(_EmissionColor, half3(1, 1, 1)) > 0.001)
            {
                half emissionLuminance = dot(atlas, half3(0.2126, 0.7152, 0.0722));
                half emission = tex2D(_EmissionMask, IN.uv_MainTex).r * smoothstep(_EmissionThreshold, _EmissionThreshold + _EmissionFeather, emissionLuminance);
                emission *= lerp(1, smoothstep(0.05, 0.7, worldNormal.y), _EmissionFacing);
                o.Emission = _EmissionColor * emission * lerp(half3(1, 1, 1), atlas, _EmissionAlbedoWeight);
                o.Emission *= lerp(half3(1, 1, 1), _Color.rgb, _EmissionTintWeight);
            }
            o.Occlusion = reflectionOcclusion;
            o.Alpha = 1;
        }

#endif
