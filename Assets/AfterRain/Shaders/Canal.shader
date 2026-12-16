Shader "After Rain/Canal"
{
    Properties
    {
        _Ink("Stencil", 2D) = "white" {}
        _Grain("Weathering", 2D) = "gray" {}
        _Lights("Luminaires", 2D) = "black" {}
        _Blocks("Street density", 3D) = "black" {}
        _LampCount("Active sources", Float) = 0
        _Power("Lamp flux", Float) = 1
        _Fill("Ambient", Float) = 1
        _Glow("Neon", Float) = 1
    }

HLSLINCLUDE

#include "Atmosphere.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_Ink);
SAMPLER(sampler_Ink);
TEXTURE2D(_Lights);
TEXTURE3D(_Blocks);
SAMPLER(sampler_Blocks);

CBUFFER_START(UnityPerMaterial)
float _LampCount, _Power, _Fill, _Glow;
CBUFFER_END

void VertStreet(float3 vertex : POSITION, float3 normal : NORMAL,
                float4 tint : COLOR, float4 data : TEXCOORD0,
                out float4 clipPos : SV_Position, out float3 pos : TEXCOORD0,
                out float3 n : TEXCOORD1, out float4 material : TEXCOORD2,
                out float4 param : TEXCOORD3)
{
    float3 world = TransformObjectToWorld(vertex);
    clipPos = TransformWorldToHClip(world);
    pos = world;
    n = TransformObjectToWorldNormal(normal);
    material = float4(tint.rgb * tint.rgb,tint.a);
    param = data;
}

float density(float3 p, float mip)
{
    float3 coord = (p + float3(8,0,4)) / float3(16,16,48);
    return SAMPLE_TEXTURE3D_LOD(_Blocks,sampler_Blocks,coord,mip).r;
}

float3 specular(float3 n, float3 v, float3 l, float r, float3 f0)
{
    float3 h = SafeNormalize(l+v);
    float noH = saturate(dot(n,h));
    float noV = saturate(dot(n,v));
    float noL = saturate(dot(n,l));
    float a2 = r*r*r*r;
    float b = noH*noH*(a2-1)+1;
    float D = a2 / (3.14159*b*b + .00001);
    float k = r*r*.5;
    float G = .25 / (lerp(noL,1,k)*lerp(noV,1,k)+.001);
    float3 F = f0 + (1-f0)*Pow4(1-saturate(dot(v,h)));
    return F * min(35,D*G);
}

float3 streetLight(float3 p, float3 n, float3 v, float3 base, float rough)
{
    float nearFade = 1-smoothstep(35,43,p.z);
    float ao = 1-.53*density(p+n*.135,1.25)-.40*density(p+n*.3,2.45);
    ao = lerp(1,max(.08,ao),nearFade);
    ao *= .42+.58*saturate(p.y*3);
    float3 f0 = lerp(float3(.042,.042,.042),base,saturate(1.1-rough*1.65));
    float3 refl = reflect(-v,n);
    float facing = saturate(dot(n,v));
    float fresnel = Pow4(1-facing);
    float3 ambient = float3(.135,.17,.315) * (.65 + .35*n.y);
    float3 col = ambient * base + float3(.091,.176,.34)*(f0+fresnel*.27)
               * smoothstep(-.1,.8,refl.y) * (1-rough*.8);
    col *= ao*_Fill;
    Light main = GetMainLight();
    float key = saturate(dot(n,main.direction));
    col += main.color * key * (base*.32+specular(n,v,main.direction,rough,f0)) * ao;

    [loop] for (int i = 0; i < (int)_LampCount; i++)
    {
        float4 source = LOAD_TEXTURE2D(_Lights,int2(i,0));
        float3 delta = source.xyz - p;
        float dist2 = dot(delta,delta);
        float att = saturate(1 - dist2*source.w);
        if (att <= 0) continue;
        float3 l = delta * rsqrt(max(.001,dist2));
        float nl = saturate(dot(n,l));
        float4 lamp = LOAD_TEXTURE2D(_Lights,int2(i,1));
        float3 flux = lamp.rgb * (att*att / (lamp.a + dist2));
        float3 bounce = base * (.094 * ao);
        float3 nearP = p + n*.12;
        float occlusion = density(lerp(nearP,source.xyz,.15),.65);
        occlusion += density(lerp(nearP,source.xyz,.37),1);
        occlusion += density(lerp(nearP,source.xyz,.64),1);
        occlusion += density(lerp(nearP,source.xyz,.84),1);
        float visibility = exp2(-1.94*occlusion * nearFade);
        col += _Power * flux * (bounce + visibility * nl * (base*.32 + specular(n,v,l,rough,f0)));
    }
    return col;
}

float3 skyline(float3 p, float3 n, float3 base, float4 data)
{
    float2 q = float2(dot(p.xz,abs(n.zx)),p.y);
    float2 grid = lerp(float2(1.06,.54),float2(1.72,.88),frac(data.x*3.7));
    float2 cell = q*grid+data.x;
    float2 id = floor(cell);
    float2 f = frac(cell);
    float row = hash(float2(id.y,data.x));
    float rand = hash(id);
    float2 facade = floor(cell / float2(4,7));
    float section = hash(facade);
    float ribs = smoothstep(.013,.081,abs(f.x-.5));
    float mask = step(.11+.26*row,f.y)*step(f.y,.76)*step(.21*section+.11,f.x)*step(f.x,.79)*ribs;
    float3 room = lerp(float3(.23,.56,1),float3(1,.39,.14),step(.24,hash(id+23)));
    float on = smoothstep(.76,1.09,rand+.12*row+.18*section);
    float strip = step(.93,row)*step(.47,section)*step(.51,f.y)*step(f.y,.68);
    float vertical = step(.927,hash(float2(id.x,data.x)))*step(.69,f.x);
    float3 exterior = base * (.033+.06*row+.095*section+.072*abs(n.x));
    exterior *= .45+.55*step(.046,f.y)*step(.07,f.x);
    exterior += float3(.028,.049,.10)*vertical;
    float3 light = room * (mask*on*on*(1.28+2.2*row)*(.61+.67*f.y)+.48*strip);
    return exterior + light * (1-abs(n.y));
}

float4 FragDepth(float4 data : TEXCOORD3) : SV_Target
{
    if (data.z>1.5 && data.z<2.5)
        clip(SAMPLE_TEXTURE2D(_Ink,sampler_Ink,data.xy).r-.16);
    return 0;
}

float4 FragStreet(float4 screen : SV_Position, float3 pos : TEXCOORD0,
                  float3 normal : TEXCOORD1, float4 material : TEXCOORD2,
                  float4 data : TEXCOORD3) : SV_Target
{
    float mirror = GetOddNegativeScale();
    float3 flip = float3(1,mirror,1);
    float3 eye = GetCameraPositionWS()*flip;
    float3 p = pos*flip;
    float3 v = normalize(eye-p);
    float3 n = SafeNormalize(normal*flip);
    float3 col = material.rgb;
    // Beyond the parapet the street drops away. Continue the city below the
    // sightline instead of showing the virtual image under the pavement.
    if (mirror<0 && eye.z + (p.z-eye.z)*(-eye.y/max(.001,p.y-eye.y)) > 56.48)
    {
        if (data.z < 2.5) discard;
        p.y = -p.y;
        data.x += 37;
    }

    if (data.z > 3.5)
    {
        float cloud = noiseAt(v.xy*float2(.23,.55)).g;
        return float4(mist(-v,p,300)*(.57+.58*cloud),1);
    }
    if (data.z > 2.5)
    {
        col = skyline(p,n,col,data);
    }
    else if (data.z > 1.5)
    {
        float ink = SAMPLE_TEXTURE2D(_Ink,sampler_Ink,data.xy).r;
        clip(ink-.16);
        float hum = .986+.012*sin(_Time.y*8+p.z)+.006*sin(_Time.y*27.5+p.x);
        col *= ink * data.w * _Glow * hum;
    }
    else if (data.z > .5)
    {
        float2 q = float2(p.x+p.z,p.y);
        float grime = noiseAt(q*float2(.8,.09)).g;
        col *= data.w * (.65+.65*grime) * _Glow;
    }
    else
    {
        float2 uv = float2(p.x+p.z*.73,p.y+p.z*.31);
        if (abs(n.y)>.82) uv = p.xz;
        if (abs(n.x)>.82) uv = p.zy;
        float4 weather = noiseAt(uv*.25);
        float4 drip = noiseAt(uv*float2(.72,.048));
        float4 detail = noiseAt(uv*1.63);
        float dirt = saturate(.6*weather.g+.46*drip.g+.45*detail.b-.3);
        float rust = smoothstep(.57,.74,drip.g*.43+weather.g*.41+detail.r*.16);
        col *= (.34+1.14*dirt);
        col = lerp(col,float3(.28,.084,.03),rust*.73);
        float rough = clamp(material.a + .31*(weather.g-.5) + .31*(detail.r-.5),.23,.94);
        // A sub-centimetre rolled edge picks up a highlight even on narrow trim.
        // Reconstruct the two tangent vectors from the face metric.
        float3 dpdx = ddx(p);
        float3 dpdy = ddy(p);
        float2 dx = ddx(data.xy);
        float2 dy = ddy(data.xy);
        if (data.z<-.001)
        {
            float2 halfSize = float2(-data.z,data.w);
            float2 gap = halfSize-abs(data.xy);
            float radius = min(.012,min(halfSize.x,halfSize.y)*.28);
            float2 edge = saturate(1-gap/max(.001,radius));
            float orient = sign(dx.x*dy.y-dy.x*dx.y);
            float3 U = SafeNormalize((dpdx*dy.y-dpdy*dx.y)*orient*5000);
            float3 V = SafeNormalize((dpdy*dx.x-dpdx*dy.x)*orient*5000);
            float2 tilt = sign(data.xy)*edge*edge;
            n = SafeNormalize(n+(tilt.x*U+tilt.y*V)*1.13);
            float worn = saturate((edge.x+edge.y)*(.6+detail.g)-.14);
            rough = lerp(rough,.26,worn);
            col = lerp(col,float3(.32,.285,.24),worn*.58);
        }
        float3 grit = float3(weather.rb,detail.b)-.5;
        n = normalize(n + grit * .14);
        col = streetLight(p,n,v,col,rough);
    }
    return float4(fogged(col,p,eye),1);
}
ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Street"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertStreet
            #pragma fragment FragStreet
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertStreet
            #pragma fragment FragDepth
            ENDHLSL
        }
    }
}
