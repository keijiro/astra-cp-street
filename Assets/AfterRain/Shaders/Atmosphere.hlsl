#ifndef AFTER_RAIN_ATMOSPHERE
#define AFTER_RAIN_ATMOSPHERE

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D(_Grain);
SAMPLER(sampler_Grain);

float hash(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * .1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float4 noiseAt(float2 p)
{
    return SAMPLE_TEXTURE2D(_Grain, sampler_Grain, p);
}

// Violet dust high above the roofs, pink scattered light near street level.
float3 mist(float3 direction, float3 pos, float d)
{
    float h = max(0, direction.y);
    float stripe = noiseAt(pos.xy * float2(.006,.015) + pos.z * .004).g;
    float horizon = exp2(-h*4);
    float3 high = float3(.026,.063,.152);
    float3 low = float3(.114,.167,.415);
    float3 haze = lerp(high,low,horizon);
    float layer = exp2(-abs(pos.y-12)*.072);
    float core = exp2(-abs(pos.x)*.056);
    float deep = smoothstep(60,171,d);
    haze += (.25+.75*deep) * layer * (float3(.89,.097,.261)+core*float3(.29,.143,.065));
    haze += float3(.82,.245,.09)*core*horizon*horizon*exp2(-abs(pos.y)*.167);
    haze *= .65+.72*stripe;
    return lerp(float3(.078,.087,.217),haze,smoothstep(17,103,d));
}

float3 fogged(float3 col, float3 p, float3 eye)
{
    float d = distance(p,eye);
    float3 ray = (p-eye) / d;
    float trans = exp2(-.0075 * d - .006 * max(0,d-46));
    float depth = smoothstep(1,29,d);
    float scatter = lerp(.73,1.0,smoothstep(86,149,d));
    if (p.z>58)
    {
        float downtown = smoothstep(58,77,p.z);
        float distanceFade = smoothstep(68,180,p.z);
        scatter *= lerp(1,.34+.56*distanceFade,downtown);
        float metropolis = smoothstep(73,125,p.z) * exp2(-abs(p.y-14)*.129);
        col += float3(.58,.088,.163) * metropolis * (.4+noiseAt(p.xy*.056).g);
    }
    return col*trans + mist(ray,p,d) * ((1-trans)*depth*scatter);
}
#endif
