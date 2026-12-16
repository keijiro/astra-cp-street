Shader "After Rain/Aerosol"
{
    Properties
    {
        _Grain("Turbulence", 2D) = "gray" {}
        _Scatter("Scattering", Range(0, 2)) = 1
        _Steam("Steam", Range(0, 2)) = 1
    }

HLSLINCLUDE

#include "Atmosphere.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

CBUFFER_START(UnityPerMaterial)
float _Scatter, _Steam;
CBUFFER_END

void VertHaze(float3 vertex : POSITION, float4 color : COLOR, float4 data : TEXCOORD0,
              float3 centre : NORMAL, out float4 clipPos : SV_Position,
              out float3 ray : TEXCOORD0, out float4 tint : TEXCOORD1,
              out float4 info : TEXCOORD2, out float3 origin : TEXCOORD3)
{
    float3 p = TransformObjectToWorld(vertex);
    clipPos = TransformWorldToHClip(p);
    ray = p-GetCameraPositionWS();
    origin = TransformObjectToWorld(centre);
    tint = float4(color.rgb*color.rgb*data.x,data.y);
    info = data;
}

float4 FragHaze(float4 screen : SV_Position, float3 ray : TEXCOORD0,
                float4 tint : TEXCOORD1, float4 info : TEXCOORD2,
                float3 origin : TEXCOORD3) : SV_Target
{
    float2 uv = GetNormalizedScreenSpaceUV(screen);
    float depth = SampleSceneDepth(uv);
    float3 eye = GetCameraPositionWS();
    float3 d = normalize(ray);
    float3 p = ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
    float len = length(p-eye);
    if (d.y<-.0001) len=min(len,max(0,-eye.y/d.y));
    float3 axis = origin-eye;
    float3 stretch = float3(1,info.z,1);
    float3 metric = d*stretch;
    float t = dot(axis*stretch,metric) / dot(metric,metric);
    float radius = tint.a;
    float3 delta = (axis-t*d)*stretch;
    float falloff = saturate(1-dot(delta,delta)/(radius*radius));
    float visibility = smoothstep(-radius*.56,radius*.18,len-t);
    float3 col = tint.rgb*visibility*falloff*falloff;
    if (info.w>0)
    {
        float2 coord = float2(delta.x+delta.z*.47,delta.y)/radius;
        float clock = _Time.y*.13+info.w;
        float2 swirl = noiseAt(coord*.22+float2(clock*.043,clock*.32)).gb;
        float billow = noiseAt(coord*.48+.14*swirl+float2(-clock*.09,clock*.41)).g;
        col *= _Steam * smoothstep(.2,.72,.52*billow+.48*swirl.x);
    }
    else
    {
        col *= _Scatter * (.105+.036/(1.044-falloff));
    }
    return float4(col,0);
}
ENDHLSL

    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Scatter"
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma vertex VertHaze
            #pragma fragment FragHaze
            ENDHLSL
        }
    }
}
