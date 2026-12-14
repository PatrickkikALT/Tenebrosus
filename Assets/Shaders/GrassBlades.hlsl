#ifndef TENEBROSUS_GRASS_BLADES_INCLUDED
#define TENEBROSUS_GRASS_BLADES_INCLUDED

float GrassHash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float GrassValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = GrassHash(i);
    float b = GrassHash(i + float2(1.0, 0.0));
    float c = GrassHash(i + float2(0.0, 1.0));
    float d = GrassHash(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

void GrassWind_float(float3 PositionOS, float2 UV, out float3 Out)
{
    float3 positionRWS = TransformObjectToWorld(PositionOS);
    float3 positionAWS = GetAbsolutePositionWS(positionRWS);
    float bladeRandom = floor(UV.x) / 64.0;
    float2 direction = normalize(_WindDirection.xy + float2(0.0001, 0.0));
    float2 side = float2(-direction.y, direction.x);
    float time = _TimeParameters.x * _WindSpeed;

    float along = dot(positionAWS.xz, direction) * _WindScale - time;
    float across = dot(positionAWS.xz, side) * _WindScale * 0.5;
    float gust = GrassValueNoise(float2(along, across));
    gust = gust * gust * 1.6 + 0.15;

    float flutter = sin(time * 3.1 + bladeRandom * 40.0 + positionAWS.x * 2.3) * 0.18
                  + sin(time * 5.3 + bladeRandom * 17.0 + positionAWS.z * 1.7) * 0.08;

    float height = max(PositionOS.y, 0.0);
    float bend = saturate(UV.y) * height * _WindStrength;
    float2 offset = direction * (gust + flutter) * bend + side * flutter * 0.4 * bend;

    positionRWS.xz += offset;
    positionRWS.y -= dot(offset, offset) * 0.5 / max(height, 0.05);
    Out = TransformWorldToObject(positionRWS);
}

void GrassSurface_float(float2 UV, float3 PositionAWS, out float3 BaseColor, out float3 NormalTS, out float Smoothness, out float Occlusion)
{
    float bladeRandom = floor(UV.x) / 64.0;
    float acrossBlade = frac(UV.x);
    float h = saturate(UV.y);

    float patchNoise = GrassValueNoise(PositionAWS.xz * _VariationScale);
    float fineNoise = GrassValueNoise(PositionAWS.xz * _VariationScale * 7.0 + 17.0);

    float3 color = lerp(_RootColor.rgb, _BladeColor.rgb, smoothstep(0.0, 0.55, h));
    color = lerp(color, _TipColor.rgb, smoothstep(0.4, 1.0, h) * (0.35 + 0.65 * bladeRandom));

    float dry = smoothstep(1.0 - _DryAmount, 1.0, patchNoise * 0.75 + bladeRandom * 0.25);
    color = lerp(color, _DryColor.rgb * lerp(0.55, 1.0, h), dry);
    color *= lerp(0.8, 1.15, fineNoise) * lerp(0.85, 1.1, bladeRandom);

    BaseColor = color;
    NormalTS = normalize(float3((acrossBlade - 0.5) * 1.2, 0.0, 1.0));
    Smoothness = _Smoothness * lerp(0.5, 1.0, h);
    Occlusion = lerp(_RootOcclusion, 1.0, smoothstep(0.0, 0.6, h));
}

#endif
