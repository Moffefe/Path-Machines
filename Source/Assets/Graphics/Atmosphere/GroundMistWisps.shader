Shader "CrazePath/Atmosphere/Ground Mist Wisps"
{
    Properties
    {
        _MainTex ("Soft cloud", 2D) = "white" {}
        _Color ("Mist color", Color) = (0.27,0.4,0.51,0.12)
        _Softness ("Intersection distance", Float) = 1.5
        _Height ("Mist height", Float) = 2.2
        [HideInInspector] _BaseHeight ("Ground height", Float) = -5.15
    }
    SubShader
    {
        Tags { "Queue"="Transparent-30" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _Color;
            float _Softness, _Height, _BaseHeight;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 screen:TEXCOORD1; float3 world:TEXCOORD2; float eye:TEXCOORD3; fixed4 color:COLOR; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.screen=ComputeScreenPos(o.pos);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.eye=-UnityObjectToViewPos(v.vertex).z;
                o.color=v.color*_Color;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float scene=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(i.screen)));
                float soft=saturate((scene-i.eye)/max(_Softness,0.01));
                float height=(i.world.y-_BaseHeight)/max(_Height,0.01);
                float band=smoothstep(-0.1,0.12,height)*(1-smoothstep(0.25,1,height));
                float distanceFade=1-smoothstep(55,85,distance(i.world,_WorldSpaceCameraPos));
                return fixed4(i.color.rgb,i.color.a*tex2D(_MainTex,i.uv).a*soft*band*distanceFade);
            }
            ENDCG
        }
    }
    FallBack Off
}
