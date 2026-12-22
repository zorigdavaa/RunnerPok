#ifndef SKYRUINS_TOON_LIGHTING
#define SKYRUINS_TOON_LIGHTING
fixed4 _ShadowTint; half _RampEdge, _RampSoft;
inline half4 LightingToonRamp (SurfaceOutput s, half3 lightDir, half atten)
{
    half wrapped = dot(s.Normal, lightDir) * 0.5 + 0.5;
    half band = smoothstep(_RampEdge - _RampSoft, _RampEdge + _RampSoft, wrapped);
    band *= smoothstep(0.25, 0.75, atten);
    half4 c;
    c.rgb = s.Albedo * _LightColor0.rgb * lerp(_ShadowTint.rgb * 0.62, half3(1,1,1), band);
    c.a = s.Alpha;
    return c;
}
#endif
