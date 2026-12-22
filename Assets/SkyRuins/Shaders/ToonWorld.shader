// Soft two-band toon lighting shared by the road kit, obstacles and pickups.
Shader "SkyRuins/Toon World"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        _ShadowTint ("Shadow Tint", Color) = (0.62,0.68,0.86,1)
        _RampEdge ("Ramp Edge", Range(0,1)) = 0.52
        _RampSoft ("Ramp Softness", Range(0.001,0.5)) = 0.06
        _RimColor ("Rim Color", Color) = (1,0.95,0.8,1)
        _RimPower ("Rim Power", Range(0.5,8)) = 4
        _RimStrength ("Rim Strength", Range(0,1)) = 0.25
        _Glow ("Self Glow", Range(0,1)) = 0
        _LampGlow ("Lamp Glow (palette lamp cell only)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf ToonRamp fullforwardshadows noforwardadd nolightmap nodynlightmap
        #pragma multi_compile_instancing
        #pragma target 3.0
        #include "ToonLighting.cginc"
        sampler2D _MainTex; fixed4 _Color, _RimColor; half _RimPower, _RimStrength, _Glow, _LampGlow;
        struct Input { float2 uv_MainTex; float3 viewDir; };
        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            half rim = pow(1 - saturate(dot(normalize(IN.viewDir), o.Normal)), _RimPower);
            o.Emission = _RimColor.rgb * c.rgb * rim * _RimStrength + c.rgb * _Glow;
            // The palette is 8 x 4 cells; lamps and windows use column 4 of the third row.
            half lamp = step(0.5, IN.uv_MainTex.x) * step(IN.uv_MainTex.x, 0.625) * step(0.25, IN.uv_MainTex.y) * step(IN.uv_MainTex.y, 0.5);
            o.Emission += c.rgb * lamp * _LampGlow;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
