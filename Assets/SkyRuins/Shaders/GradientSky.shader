Shader "SkyRuins/Gradient Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.18,0.52,0.90,1)
        _Mid ("Middle", Color) = (0.50,0.80,0.97,1)
        _Horizon ("Horizon", Color) = (0.86,0.95,0.98,1)
        _SunColor ("Sun", Color) = (1,0.95,0.78,1)
        _SunDir ("Sun Direction", Vector) = (0.3,0.4,0.85,0)
        _SunSize ("Sun Size", Range(0.9,0.9999)) = 0.9995
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Top, _Mid, _Horizon, _SunColor; float4 _SunDir; half _SunSize;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                fixed3 c = lerp(_Horizon.rgb, _Mid.rgb, smoothstep(0.0, 0.20, d.y));
                c = lerp(c, _Top.rgb, smoothstep(0.14, 0.65, d.y));
                half s = dot(d, normalize(_SunDir.xyz));
                c += _SunColor.rgb * (smoothstep(_SunSize, _SunSize + 0.0002, s) * 0.6 + pow(saturate(s), 14) * 0.22);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
