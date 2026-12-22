// Paving mapped in world space, so it never stretches on curved tiles, ramps or scaled blocks.
Shader "SkyRuins/Toon Road"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Paving", 2D) = "white" {}
        _Meters ("Meters per Repeat", Float) = 9
        _ShadowTint ("Shadow Tint", Color) = (0.62,0.68,0.86,1)
        _RampEdge ("Ramp Edge", Range(0,1)) = 0.52
        _RampSoft ("Ramp Softness", Range(0.001,0.5)) = 0.06
        _SideTint ("Side Tint", Color) = (0.72,0.62,0.55,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf ToonRamp fullforwardshadows noforwardadd nolightmap nodynlightmap
        #pragma target 3.0
        #include "ToonLighting.cginc"
        sampler2D _MainTex; fixed4 _Color, _SideTint; float _Meters;
        fixed4 _ThemeRoadTint; // set by LevelTheme; alpha 0 until a theme is applied
        struct Input { float3 worldPos; float3 worldNormal; };
        void surf (Input IN, inout SurfaceOutput o)
        {
            float3 n = abs(IN.worldNormal); float3 p = IN.worldPos / _Meters;
            float2 uv = n.y > 0.5 ? p.xz : (n.x > n.z ? p.zy : p.xy);
            fixed3 c = tex2D(_MainTex, uv).rgb;
            half macro = tex2Dlod(_MainTex, float4(p.xz * 0.13, 0, 4)).g;
            c *= lerp(0.94, 1.05, saturate(macro * 1.6 - 0.6));
            c *= _Color.rgb * lerp(fixed3(1,1,1), _ThemeRoadTint.rgb, _ThemeRoadTint.a);
            c *= n.y > 0.5 ? fixed3(1,1,1) : _SideTint.rgb;
            o.Albedo = c; o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
