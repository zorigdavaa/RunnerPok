Shader "SkyRuins/Stylized Sea"
{
    Properties
    {
        _Near ("Near", Color) = (0.13,0.72,0.74,1)
        _Far ("Far", Color) = (0.10,0.50,0.74,1)
        _Foam ("Foam", Color) = (0.86,1,0.98,1)
        _Cell ("Cell Size", Float) = 7
        _Speed ("Speed", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma target 3.0
            #include "UnityCG.cginc"
            fixed4 _Near, _Far, _Foam; float _Cell, _Speed;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; UNITY_TRANSFER_FOG(o, o.pos); return o; }
            float2 hash (float2 p) { p = fmod(p, 289); return frac(sin(float2(dot(p, float2(127.1,311.7)), dot(p, float2(269.5,183.3)))) * 437.585); }
            // distance to the border between cells: thin where cells meet
            float cells (float2 p, float t)
            {
                float2 n = floor(p), f = frac(p); float a = 8, b = 8;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
                {
                    float2 g = float2(x, y); float2 o = 0.5 + 0.4 * sin(t + 6.2831 * hash(n + g));
                    float d = length(g + o - f);
                    if (d < a) { b = a; a = d; } else if (d < b) b = d;
                }
                return b - a;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float dist = length(i.w - _WorldSpaceCameraPos);
                float t = _Time.y * _Speed;
                float2 p = i.w.xz / _Cell; p += 0.18 * sin(p.yx * 1.7 + t);
                float edge = cells(p, t * 1.6);
                float fade = saturate(1 - dist / 150);              // lines vanish before they can shimmer
                float line1 = (1 - smoothstep(0.03, 0.09, edge)) * fade;
                float soft = (1 - smoothstep(0.0, 0.45, edge)) * 0.16 * fade;
                fixed3 c = lerp(_Near.rgb, _Far.rgb, saturate(dist / 140));
                c = lerp(c, _Foam.rgb, saturate(line1 * 0.55 + soft));
                fixed4 col = fixed4(c, 1); UNITY_APPLY_FOG(i.fogCoord, col); return col;
            }
            ENDCG
        }
    }
}
