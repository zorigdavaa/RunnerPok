Shader "SkyRuins/Gradient Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.18,0.52,0.90,1)
        _Mid ("Middle", Color) = (0.50,0.80,0.97,1)
        _Horizon ("Horizon", Color) = (0.86,0.95,0.98,1)
        _SunColor ("Sun", Color) = (1,0.95,0.78,1)
        _SunDir ("Sun Direction", Vector) = (0.3,0.4,0.85,0)
        _Stars ("Stars", Range(0,1)) = 0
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
            fixed4 _Top, _Mid, _Horizon, _SunColor; float4 _SunDir; half _SunSize, _Stars;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                fixed3 c = lerp(_Horizon.rgb, _Mid.rgb, smoothstep(0.0, 0.20, d.y));
                c = lerp(c, _Top.rgb, smoothstep(0.14, 0.65, d.y));
                half s = dot(d, normalize(_SunDir.xyz));
                c += _SunColor.rgb * (smoothstep(_SunSize, _SunSize + 0.0002, s) * 0.6 + pow(saturate(s), 14) * 0.22);
                if (_Stars > 0)
                {
                    float2 uv = float2(atan2(d.x, d.z) * 24, d.y * 34);
                    float2 cell = floor(uv);
                    float3 r = frac(sin(float3(dot(cell, float2(12.9, 78.2)), dot(cell, float2(39.3, 11.1)), dot(cell, float2(73.1, 52.2)))) * 4375.8);
                    float gap = length(frac(uv) - 0.2 - 0.6 * r.xy);
                    float twinkle = 0.7 + 0.3 * sin(_Time.y * (1 + r.y * 2) + r.x * 40);
                    c += (1 - smoothstep(0.03, 0.09, gap)) * step(0.62, r.z) * twinkle * _Stars * smoothstep(0.05, 0.25, d.y);
                }
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
