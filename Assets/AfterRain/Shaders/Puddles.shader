Shader "After Rain/Puddles"
{
    Properties
    {
        _Grain("Weathering", 2D) = "gray" {}
        _Ripple("Water displacement", Float) = 1
        _Lights("Luminaires", 2D) = "black" {}
        _LampCount("Active sources", Float) = 0
        _Wetness("Water level", Range(0,1)) = .55
        _Reflect("Reflection", Float) = 1
    }

HLSLINCLUDE
#include "Atmosphere.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
TEXTURE2D(_Lights);
CBUFFER_START(UnityPerMaterial)
float _LampCount;
float _Ripple, _Wetness, _Reflect;
CBUFFER_END

void VertWater(float3 vertex : POSITION, out float4 clipPos : SV_Position,
               out float3 world : TEXCOORD0)
{
    world = TransformObjectToWorld(vertex);
    clipPos = TransformWorldToHClip(world);
}

// Ring fronts from the last drops falling off the awnings.
float2 impact(float2 x, float t)
{
    float2 cell = floor(x);
    float seed = hash(cell);
    float phase = frac(t*.76+seed*13);
    float2 local = frac(x)-.5 + .42*(float2(hash(cell+13),seed)-.5);
    float dist = length(local);
    float r = dist-.29*phase;
    float ring = sin(164*r) * exp2(-abs(r)*58) * (1-phase);
    return step(.71,seed)*ring*local/(dist+.01);
}

float3 specularLobes(float3 pos, float3 v, float3 n, float gloss)
{
    float3 sum = 0;
    [loop] for (int i=0;i<(int)_LampCount;i++)
    {
        float4 source = LOAD_TEXTURE2D(_Lights,int2(i,0));
        float3 delta = source.xyz - pos;
        float d2 = dot(delta,delta);
        float atten = saturate(1-d2*source.w*.43);
        if (atten<=0) continue;
        float3 l = delta*rsqrt(max(d2,.01));
        float4 lamp = LOAD_TEXTURE2D(_Lights,int2(i,1));
        float3 h = SafeNormalize(v+l);
        float nv = saturate(dot(n,v));
        float nh = saturate(dot(n,h));
        float f = .05+.95*pow(1-saturate(dot(v,h)),5);
        float a = lerp(.105,.012,gloss);
        float ggx = a/pow(1+nh*nh*(a-1),2);
        float spec = ggx * f * .0796 / (nv+.13);
        sum += lamp.rgb * (atten*atten / (.72+d2)) * (spec+.014*l.y);
    }
    return sum;
}

float4 FragWater(float4 clipPos : SV_Position, float3 p : TEXCOORD0) : SV_Target
{
    float2 uv = GetNormalizedScreenSpaceUV(clipPos);
    float2 scale = float2(1.06,.81);
    float2 tile = p.xz/scale;
    float2 index = floor(tile);
    float seed = hash(index);
    float2 edge = (.5 - abs(frac(tile)-.5))*scale;
    float joint = min(edge.x,edge.y);
    float4 low = noiseAt(p.xz*.18);
    float4 mid = noiseAt(p.xz*.82);
    float4 high = noiseAt(p.xz*2.35);
    float4 eddy = noiseAt(p.zx*.392+float2(.73,.17));
    float level = .37*low.g+.25*mid.g+.115*seed+.084*high.b+.24*eddy.g;
    float pool = smoothstep(.483,.542,level+_Wetness-.55);
    float fissure = smoothstep(.004,.012,joint-.013*mid.b+.005*high.r);
    float bevel = saturate(1-abs(joint-.018)*55);
    float3 view = normalize(GetCameraPositionWS()-p);
    float2 water = noiseAt(p.xz*float2(.35,1.5)+_Time.y*float2(.007,.013)).gb;
    float2 offset = .018*(water-.5)+.009*(low.rb-.5)+.009*(mid.gb-.5);
    offset += .095*pool*impact(p.xz*1.8,_Time.y);
    offset += (1-pool)*(.105*(mid.gb-.5)+.061*(high.rb-.5));
    offset += .009*(float2(seed,hash(index+7))-.5);
    offset += .027*bevel * sign(frac(tile)-.5);
    float2 sampleUV = uv + offset * float2(.81,1.32)*_Ripple;
    float spread = .0005+.013*(1-pool)*(1-pool);
    float3 mirror = SampleSceneColor(sampleUV)*.4;
    [unroll] for (int i=0;i<6;i++)
    {
        float2 dir = float2(cos(i*2.4),sin(i*2.4));
        mirror += .1*SampleSceneColor(sampleUV + dir*spread*float2(.36,1));
    }
    float fresnel = .21+.73*pow(1-saturate(view.y),4);
    float wear = .42 + .78*high.r;
    float3 stone = float3(.019,.026,.051)*wear*(.25+.8*seed);
    float gloss = lerp(.071+.155*mid.g,1,pool);
    float3 n = normalize(float3(offset.x*2,1,offset.y*2));
    float3 lamps = specularLobes(p,view,n,gloss);
    float pitting = smoothstep(.66,.86,high.b*.52+mid.b*.28+high.r*.2);
    gloss *= 1-.91*pitting;
    float3 col = stone * (.86-.57*pool) + mirror * fresnel * gloss * _Reflect * 1.48;
    col += lamps * (.44+.55*mid.b+.37*high.b);
    col *= .055+.945*fissure;
    // Flush, dark steel studs at the corners of the removable covers.
    float stud = length(edge-.054);
    float mask = 1-smoothstep(.016,.022,stud);
    col = lerp(col,float3(.008,.01,.017)+.14*mirror,mask);
    col += (.6*lamps+.13*mirror)*saturate(1-abs(stud-.023)*182);
    col += bevel*high.b*mirror*.12;
    return float4(lerp(col,fogged(col,p,GetCameraPositionWS()),.37),1);
}
ENDHLSL

    SubShader
    {
        Tags { "Queue"="Transparent-100" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Water"
            ZWrite On
            HLSLPROGRAM
            #pragma vertex VertWater
            #pragma fragment FragWater
            ENDHLSL
        }
    }
}
