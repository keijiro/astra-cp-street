Shader "After Rain/Printed Steel"
{
    Properties
    {
        _Type ("Neon lettering", 2D) = "black" {}
        _Patina ("Pools / brush / grain", 2D) = "gray" {}
        _Ink ("Contour weight", Range(0, 2)) = 0.82
        _LightGain ("Lamp gain", Range(0, 3)) = 1
        _SkyGain ("Skylight", Range(0, 3)) = 1
        _Rain ("Water coverage", Range(0, 1)) = 0.6
    }

HLSLINCLUDE

#pragma target 4.5
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"

TEXTURE2D(_Type);
SAMPLER(sampler_Type);
TEXTURE2D(_Patina);
SAMPLER(sampler_Patina);

CBUFFER_START(UnityPerMaterial)
float _Ink, _LightGain, _SkyGain, _Rain;
CBUFFER_END

// Local panel UV, surface code (positive = radiance), glyph index + 1.
void VertCity(float4 position : POSITION, float3 normal : NORMAL,
              float4 panel : TEXCOORD0, float4 color : COLOR,
              out float4 clipPos : SV_Position, out float3 world : TEXCOORD0,
              out float3 n : TEXCOORD1, out float4 data : TEXCOORD2,
              out float3 paint : COLOR)
{
    world = TransformObjectToWorld(position.xyz);
    clipPos = TransformWorldToHClip(world);
    n = TransformObjectToWorldNormal(normal);
    data = panel;
    paint = color.rgb * color.rgb;
}

float Hash(float2 p)
{
    float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float3 Grain(float2 p)
{
    return SAMPLE_TEXTURE2D(_Patina, sampler_Patina, p).rgb;
}

float2 PanelBorder(float2 uv)
{
    return min(uv, 1 - uv) / max(fwidth(uv), .00001);
}

// The same water field drives ink breaks, glints and the URP SSR normal buffer.
float2 Droplet(float2 p)
{
    float2 cell = floor(p);
    float id = Hash(cell);
    float phase = frac(_Time.y*.44 + id*12);
    float2 v = frac(p)-.5 + (float2(id,Hash(cell.yx))-.5)*.34;
    float r = length(v);
    float wave = r - phase*.54;
    float crest = sin(wave*136) * saturate(1-abs(wave)*16);
    return v / max(.01,r) * crest * (1-smoothstep(.03,.3,r)) * step(.47,id);
}

float4 Water(float3 world, float2 uv)
{
    float2 p = world.xz;
    float3 a = Grain(p * .117);
    float3 b = Grain(p * .32);
    float pool = smoothstep(.46, .56, a.r * .68 + b.r * .32 + _Rain - .5);
    float2 edge = PanelBorder(uv);
    float rim = smoothstep(.15, 1.65, min(edge.x,edge.y));
    float2 bend = (float2(a.b, a.g) + float2(b.b,b.g) * .43 - .715)
                * float2(.107, .184) * (1.25 - pool * .73);
    bend.y += (a.r - .5) * .024;
    bend += Droplet(p*1.31) * .044 * pool;
    return float4(normalize(float3(bend.x, 1, bend.y)), rim * lerp(.14,.984,pool));
}

float4 FragNormals(float4 clipPos : SV_Position, float3 world : TEXCOORD0,
                   float3 n : TEXCOORD1, float4 data : TEXCOORD2,
                   bool front : SV_IsFrontFace) : SV_Target
{
    float4 v = float4(front ? n : -n, 0);
    if (data.z == -2) v = Water(world, data.xy);
    return float4(PackNormalWSToTexture(normalize(v.xyz)), v.w);
}

float3 Horizon(float3 dir)
{
    float mist = exp(-abs(dir.y - .095) * 12);
    return lerp(float3(.005,.018,.068),float3(.62,.104,.355), mist)
         + float3(.007,.06,.19)*exp(-abs(dir.y-.22)*8);
}

float3 Windows(float2 p, float3 paint)
{
    float2 grid = p * float2(1.89,1.31);
    float2 cell = floor(grid);
    float2 f = frac(grid);
    float id = Hash(cell);
    float lane = Hash(float2(cell.x,7));
    float on = step(.74,id) * step(.18,lane);
    float3 hue = lerp(float3(1,.43,.2),float3(.16,.56,1),step(.79,Hash(cell.yx)));
    float2 d = abs(f - .5);
    float window = step(d.x,.235) * step(d.y,.213);
    float row = .5 + .5 * step(.1, f.y) * step(.12, f.x);
    float spine = step(.965, lane) * step(.84, f.x);
    return paint * (.047 + .19*lane) * row + hue * on * (.009 + window * (.092 + 5.67 * pow(id,37)))
         + spine * float3(.062, .041, .12);
}

// Vertical sources leave long glints on the wet brushed metal. This lobe
// supplies the off-screen light, while visible signs are traced by URP.
float3 Glint(float3 p, float3 ray, float3 lamp, float3 tint, float streak)
{
    float3 v = lamp-p;
    float range = max(.001,length(v.xz));
    float2 axis = v.xz/range;
    float crossTrack = dot(ray.xz,float2(axis.y,-axis.x));
    float falloff = saturate(1-range*.057)*saturate(dot(ray.xz,axis)*2);
    float lobe = exp2(-abs(crossTrack)*41) * exp2(-abs(ray.y-v.y/range)*2.7);
    return tint * falloff * lobe * streak * saturate(3-abs(v.y)*.46);
}

float4 FragCity(float4 clipPos : SV_Position, float3 world : TEXCOORD0,
                float3 n : TEXCOORD1, float4 data : TEXCOORD2,
                float3 paint : COLOR, bool front : SV_IsFrontFace) : SV_Target
{
    n = normalize(front ? n : -n);
    float3 view = _WorldSpaceCameraPos - world;
    float dist = length(view);
    view /= max(.001, dist);
    float2 uv = data.xy;
    float mode = data.z;
    float2 p = float2(world.x + world.z, world.y + world.z * abs(n.y));
    float3 grain = Grain(p * .18);
    float3 fleck = Grain(p * .87);
    if (mode == -4)
        return float4(Horizon(-view) * (.85 + .32 * grain.r), 1);

    float3 col = 0;
    if (mode == -3)
    {
        col = Windows(p, paint);
    }
    else if (data.w > .5)
    {
        float glyph = data.w - 1;
        float2 st = (float2(fmod(glyph,16),9-floor(glyph/16)) + uv) / float2(16,10);
        float3 type = SAMPLE_TEXTURE2D(_Type,sampler_Type,st).rgb;
        float3 tube = paint * (.019 + type.b*.89 + type.g*.68 + type.r*mode);
        col = tube + type.r * mode * .077;
    }
    else if (mode > 0)
    {
        float glow = smoothstep(0,.36,min(min(uv.x,uv.y),min(1-uv.x,1-uv.y)));
        float beacon = step(5,mode) * step(28,world.y);
        float phase = frac(_Time.y*.58 + Hash(floor(world.xz)));
        float pulse = smoothstep(.05,.13,phase) * (1-smoothstep(.23,.46,phase));
        col = paint * mode * (.18 + .93*glow + .43*grain.x);
        col *= lerp(1, .13 + pulse, beacon * step(paint.g,.03));
    }
    else
    {
        float2 border = PanelBorder(uv);
        float edge = min(border.x, border.y);
        float water = 0;
        if (mode == -2)
        {
            float4 w = Water(world,uv);
            n = w.xyz;
            water = w.w;
        }
        InputData inputData = (InputData)0;
        inputData.positionWS = world;
        inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(clipPos);
        float ao = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV).indirectAmbientOcclusion;
        float shade = saturate(.48 + .38*n.y - .23*n.x - .14*n.z);
        float3 light = float3(.061,.106,.26) * (.11 + shade*shade) * _SkyGain;
        float3 spec = 0;
        float3 mirrored = reflect(-view,n);
        LIGHT_LOOP_BEGIN((uint)GetAdditionalLightsCount())
            Light lamp = GetAdditionalLight(lightIndex,world);
            float d = saturate(dot(n,lamp.direction)*.86+.14);
            float3 l = lamp.color * min(2.5,lamp.distanceAttenuation) * _LightGain;
            float bands = floor(5*d + grain.r) * .2;
            light += l * lerp(d,bands,.54);
            float h = saturate(dot(n,normalize(view + lamp.direction)));
            spec += l * pow(h,mode == -2 ? 106 : 52) * (.11 + water * 1.47);
            if (mode == -2)
            {
                // Anisotropic streaks under the vertical tubes, broken up by the water.
                float align = saturate(dot(normalize(mirrored.xz), normalize(lamp.direction.xz)));
                float shine = pow(align,310) * saturate(1.1-abs(mirrored.y-lamp.direction.y)*1.19);
                spec += l * shine * (1.5+6.1*water) * (.35+1.55*grain.g);
            }
        LIGHT_LOOP_END
        if (mode == -2)
        {
            float streak = smoothstep(.22,.58,grain.g*.45 + fleck.r*.21 + fleck.b*.34);
            streak *= .14 + 1.33*water;
            float3 magenta = float3(1.57,.017,.35);
            float3 gold = float3(1.91,.42,.095);
            float3 cyan = float3(.022,.85,1.58);
            spec += Glint(world,mirrored,float3(-2.16,3.16,12.24),magenta,streak);
            spec += Glint(world,mirrored,float3(2.83,4.31,7.21),magenta,streak);
            spec += Glint(world,mirrored,float3(-1.62,2.4,17.8),cyan,streak);
            spec += Glint(world,mirrored,float3(-2.61,2.35,10.24),gold,streak);
            spec += Glint(world,mirrored,float3(2.86,2.31,10.54),gold,streak);
            spec += Glint(world,mirrored,float3(15.41,12.31,8),float3(2,.029,.093),streak);
            spec += Glint(world,mirrored,float3(15.59,13.47,12.2),gold,streak);
            spec += Glint(world,mirrored,float3(26.9,11.9,15.45),cyan,streak);
            spec += Glint(world,mirrored,float3(18,14.3,14),magenta,streak);
            spec += Glint(world,mirrored,float3(32.1,14.61,6.9),gold,streak);
            spec += Glint(world,mirrored,float3(35.57,15.12,12.1),cyan,streak);
            spec += Glint(world,mirrored,float3(38.24,14.91,11.4),magenta,streak);
        }
        float dirt = grain.r*.53 + fleck.b*.24 + grain.g*.23;
        float tone = .32 + .26*floor(3.4*dirt) + .28*fleck.b;
        if (mode == -2) tone *= .36;
        float ink = mode == -1 ? 1 : smoothstep(.02,_Ink*1.55+.01,edge + (grain.g-.5)*.53);
        float chip = step(.572, dirt) * step(edge, 2.8) * step(.4,edge) * step(-.1,mode);
        float rim = pow(1-saturate(dot(n,view)),4);
        col = (paint*tone + chip*.36) * light + spec;
        col += float3(.008,.014,.036)*rim * (.3 + water);
        col *= lerp(.055,1,ink) * ao * ao;
    }

    float fog = 1 - exp(-max(0,dist-6)*.011);
    float3 haze = lerp(float3(.027,.073,.205),float3(.53,.136,.259),
                       exp(-abs(world.y-6)*.082) * saturate(dist/53));
    // Warm reflected light over the canopy, giving way to cold haze at altitude.
    float bank = exp(-abs(world.y-19)*.14) * smoothstep(36,111,dist);
    haze += float3(.79,.088,.29) * bank;
    col = col * (1-.86*fog) + haze * fog * fog;
    return float4(max(0,col-.0017),1);
}

ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull Off

        Pass
        {
            Name "Street"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex VertCity
            #pragma fragment FragCity
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex VertCity
            #pragma fragment FragNormals
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex VertCity
            #pragma fragment FragNormals
            ENDHLSL
        }
    }
}
