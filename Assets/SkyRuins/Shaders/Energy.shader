// Clean see-through colour with a brighter rim, for shields and energy waves.
Shader "SkyRuins/Energy"
{
    Properties
    {
        _Color ("Middle", Color) = (0.1, 0.7, 1, 0.2)
        _RimColor ("Rim", Color) = (0.6, 0.95, 1, 0.95)
        _RimPower ("Rim thinness", Range(0.5, 8)) = 2.5
        _Flash ("Flash", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull [_Cull]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color, _RimColor;
            half _RimPower, _Flash;
            struct v2f { float4 pos : SV_POSITION; half3 normal : TEXCOORD0; float3 world : TEXCOORD1; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                half facing = abs(dot(normalize(i.normal), normalize(UnityWorldSpaceViewDir(i.world))));
                fixed4 c = lerp(_Color, _RimColor, pow(1 - saturate(facing), _RimPower));
                return lerp(c, fixed4(1, 1, 1, 0.9), _Flash);
            }
            ENDCG
        }
    }
}
