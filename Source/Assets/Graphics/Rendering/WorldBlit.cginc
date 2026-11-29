#ifndef CRAZEPATH_WORLD_BLIT
#define CRAZEPATH_WORLD_BLIT
#include "UnityCG.cginc"
#define TWO_PI 6.28318530718
#define TEXTURE2D_SAMPLER2D(textureName, samplerName) sampler2D textureName
#define SAMPLE_TEXTURE2D(textureName, samplerName, uv) tex2D(textureName, uv)
struct VaryingsDefault { float4 vertex : SV_POSITION; float2 texcoord : TEXCOORD0; };
VaryingsDefault VertDefault(appdata_img v)
{
    VaryingsDefault o;
    o.vertex = UnityObjectToClipPos(v.vertex);
    o.texcoord = v.texcoord;
    return o;
}
#endif
