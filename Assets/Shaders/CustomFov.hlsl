#ifndef CUSTOM_FOV_INCLUDED
#define CUSTOM_FOV_INCLUDED
#include <UnityShaderVariables.cginc>
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl"


void CustomFov_float(float3 ObjectPosition, float Fov, out float3 Out)
{
#if defined(SHADERPASS) && (SHADERPASS == SHADERPASS_SHADOWS)
    Out = ObjectPosition;
#else
    float3 worldPosition = TransformObjectToWorld(ObjectPosition);
    float3 viewPosition = TransformWorldToView(worldPosition);
    float scale = 1.0 / (abs(UNITY_MATRIX_P[1][1]) * tan(radians(Fov) * 0.5));
    viewPosition.xy *= scale;
    worldPosition = mul(UNITY_MATRIX_I_V, float4(viewPosition, 1.0)).xyz;
    Out = TransformWorldToObject(worldPosition);
#endif
}

void CustomFov_half(half3 ObjectPosition, half Fov, out half3 Out)
{
    float3 result;
    CustomFov_float(ObjectPosition, Fov, result);
    Out = result;
}

void CustomFovUV_float(float2 UV, float Fov, out float2 Out)
{
    float scale = abs(UNITY_MATRIX_P[1][1]) * tan(radians(Fov) * 0.5);
    Out = (UV - 0.5) * scale + 0.5;
}

void CustomFovUV_half(half2 UV, half Fov, out half2 Out)
{
    float2 result;
    CustomFovUV_float(UV, Fov, result);
    Out = result;
}

#endif
