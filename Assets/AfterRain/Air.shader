Shader "After Rain/Air"
{
    Properties
    {
        _Patina ("Turbulence", 2D) = "gray" {}
        _Intensity ("Scattering", Range(0, 3)) = 1
    }

HLSLINCLUDE

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

TEXTURE2D(_Patina);
SAMPLER(sampler_Patina);

CBUFFER_START(UnityPerMaterial)
float _Intensity;
CBUFFER_END

void VertAir(float4 position : POSITION, float4 panel : TEXCOORD0, float4 color : COLOR,
             out float4 clipPos : SV_Position, out float3 tint : COLOR,
             out float4 data : TEXCOORD0, out float2 info : TEXCOORD1)
{
    float2 offset = (panel.xy - .5) * panel.zw;
    float3 center = TransformObjectToWorld(position.xyz - float3(offset,0));
    float3 eye = TransformWorldToView(center);
    eye.xy += offset;
    clipPos = mul(UNITY_MATRIX_P, float4(eye,1));
    float power = color.a * 2 - 1;
    tint = color.rgb * color.rgb * abs(power) * _Intensity;
    data = float4(panel.xy, power, frac(center.x * 2.88 + center.z * .357));
    info = float2(-eye.z, panel.z);
}

float4 FragAir(float4 clipPos : SV_Position, float3 tint : COLOR,
               float4 data : TEXCOORD0, float2 info : TEXCOORD1) : SV_Target
{
    float depth = SampleSceneDepth(GetNormalizedScreenSpaceUV(clipPos));
    float gap = LinearEyeDepth(depth,_ZBufferParams) - info.x;
    float fade = saturate(gap / (.15 * info.y)) * smoothstep(.22,1.6,info.x);
    float2 p = data.xy * 2 - 1;
    float glow = 0;
    if (data.z > 0)
    {
        float d = dot(p,p);
        glow = exp2(-6.2*d) * saturate(1-d) + .54*exp2(-27*d);
    }
    else
    {
        float2 st = p * float2(.12,.24) + data.w;
        float t = _Time.y;
        float2 flow = SAMPLE_TEXTURE2D(_Patina,sampler_Patina,st-float2(.003,.043)*t).rb;
        st += .084 * flow;
        float3 cloud = SAMPLE_TEXTURE2D(_Patina,sampler_Patina,st-float2(.012,.066)*t).rgb;
        p.x += p.y*.23 + .18*(flow.x-.5);
        p.x /= .64 + p.y*.37;
        float wisp = saturate(cloud.x*.9+flow.x*.7-.39);
        glow = wisp * wisp * saturate(1-dot(p,p)) * (.9-.67*p.y);
    }
    return float4(tint * fade * glow,0);
}

ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Air"
            Cull Off
            Blend One One
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex VertAir
            #pragma fragment FragAir
            ENDHLSL
        }
    }
}
