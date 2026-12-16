Shader "After Rain/Key plate"
{
    Properties
    {
        _Weight ("Ink", Range(0,1)) = .8
        _Paper ("Paper tooth", Range(0,1)) = .27
        _Rim ("Light edge", Range(0,2)) = .72
    }

HLSLINCLUDE

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

CBUFFER_START(UnityPerMaterial)
float _Weight, _Paper, _Rim;
CBUFFER_END

float Eye(float2 uv)
{
    return LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
}

float3 InkSample(float2 uv)
{
    return SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv).rgb;
}

float4 FragPrint(Varyings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float2 uv = input.texcoord;
    float3 c = InkSample(uv);
    float d = Eye(uv);
    float grain = InterleavedGradientNoise(input.positionCS.xy,0);
    float2 px = rcp(_ScaledScreenParams.xy) * max(1, _ScaledScreenParams.y/960);
    float2 x = float2(px.x,0);
    float2 y = float2(0,px.y);
    float4 depths = float4(Eye(uv-x),Eye(uv+x),Eye(uv-y),Eye(uv+y));
    float4 delta = (depths - d) / max(.3,d);
    // Ignore a constant depth gradient on a receding plane. Weight the outline
    // towards the occluded side to keep wires and railings legible at distance.
    float2 jumps = abs(delta.xz + delta.yw);
    float weight = smoothstep(.003,.027,max(jumps.x,jumps.y));
    float back = saturate(-min(min(delta.x,delta.y),min(delta.z,delta.w))*53);
    float front = saturate(max(delta.y,delta.z)*53);
    float ink = weight * (.49+.51*back) * (1-smoothstep(21,98,d)*.84);

    float3 neighbors = (InkSample(uv-1.4*x)+InkSample(uv+1.4*x)
                      + InkSample(uv-1.4*y)+InkSample(uv+1.4*y))*.25;
    float3 local = c - neighbors;
    c += clamp(local*.39,-c*.45,c*.44);
    float lum = dot(c,float3(.25,.64,.11));
    float sparkle = smoothstep(.61,.92,grain) * weight * front;
    c += _Rim * sparkle * min(.82,neighbors*.29+c*.78);
    c *= 1 - ink * _Weight * (1-smoothstep(.21,1.2,lum));
    c *= 1 + (grain-.5)*_Paper;
    c *= lerp(.63,1.45,smoothstep(.012,.28,lum));
    c = max(0,lerp(dot(c,float3(.26,.66,.08)).xxx,c,1.13));
    return float4(c,1);
}

ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Ink"
            Cull Off ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragPrint
            ENDHLSL
        }
    }
}
