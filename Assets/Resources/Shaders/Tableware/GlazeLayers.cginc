#include "UnityCG.cginc"

sampler2D _MainTex;
sampler2D _Glints;
sampler2D _Ground;
sampler2D _Leaf;
sampler2D _Decals;
sampler2D _Join;
sampler2D _Inset;
sampler2D _Field;
sampler2D _Resist;

half4 _Ink;
half4 _Second;
half4 _Third;
half4 _Fourth;
half4 _LightInk;
half4 _DarkInk;
float4 _Tile;
float4 _Step;
float4 _State;
float4 _LeafA;
float4 _LeafB;
float4 _Mark[12];
half4 _Pigment[12];

static const half3 clay = half3(0.94h, 0.826h, 0.623h);
static const half3 brass = half3(0.775h, 0.379h, 0.061h);
static const half3 cobalt = half3(0.008h, 0.084h, 0.209h);
static const half3 lagoon = half3(0.017h, 0.213h, 0.185h);
static const half3 snow = half3(1.0h, 0.95h, 0.81h);

float2 GetPoint(float2 uv)
{
    return (uv - 0.5) * float2(2, -2);
}

float2 ReadUV(float2 p)
{
    return p * float2(0.5, -0.5) + 0.5;
}

float2 Turn(float2 p, float angle)
{
    float s;
    float c;
    sincos(angle, s, c);
    return float2(c * p.x - s * p.y, s * p.x + c * p.y);
}

float2 Sector(float2 p, float count)
{
    float wedge = 6.28318530718 / count;
    float angle = atan2(p.x, -p.y + 0.000001);
    return Turn(p, -round(angle / wedge) * wedge);
}

half Inside(float distance, float radius)
{
    return 1.0h - smoothstep(radius - 0.002, radius + 0.002, distance);
}

half Line(float distance, float radius, float width)
{
    return 1.0h - smoothstep(width, width + 0.002, abs(distance - radius));
}

half3 Overlay(half3 base, half4 stamp)
{
    return lerp(base, stamp.rgb, stamp.a);
}

half4 Emblem(float2 p)
{
    float2 uv = _Tile.xy + clamp(ReadUV(p), 0.004, 0.996) * float2(0.125, 0.1);
    half4 decal = tex2D(_Decals, uv);
    decal.a *= Inside(max(abs(p.x), abs(p.y)), 0.991);
    return decal;
}

half4 Finish(half4 surface, float2 uv)
{
    half4 sheen = tex2D(_Glints, uv);
    surface.rgb = Overlay(surface.rgb, sheen);
    float2 p = GetPoint(uv);
    half glimmer = saturate(1.0h - abs((half)p.x + (half)p.y * 0.73h + 0.27h) * 2.71h);
    surface.rgb += glimmer * glimmer * (0.17h * _State.w);
    return surface;
}

half3 Rim(half3 color, float r)
{
    color = lerp(color, _Third.rgb, Line(r, 0.948, 0.018));
    color = lerp(color, brass, Line(r, 0.913, 0.005));
    color = lerp(color, _Second.rgb, Line(r, 0.883, 0.003));
    return color;
}

half4 Leaf(float2 p, float2 start, float4 leaf)
{
    float2 direction = leaf.xy - start;
    float square = max(0.00001, dot(direction, direction));
    float t = dot(p - start, direction) / square;
    float offset = dot(p - start, float2(-direction.y, direction.x)) * rsqrt(square);
    float bend = 2.91 * leaf.z * saturate(t * (1.0 - t));
    float x = 0.01953 + t * 0.96094;
    float y = (offset - bend) / (0.65 * sqrt(square)) + 0.5;
    float2 uv = float2(saturate(x), 1.0 - (saturate(y) + max(leaf.w, 0.0)) / 3.0);
    half4 paint = tex2D(_Leaf, uv);
    paint.a *= step(0, leaf.w) * Inside(max(abs(t - 0.5), abs(y - 0.5)), 0.498);
    return paint;
}

half4 Coat(v2f_img input) : SV_Target
{
    float2 p = GetPoint(input.uv);
    float r = length(p);
    half4 base = tex2D(_MainTex, input.uv);
    half4 wheel = tex2D(_Ground, input.uv);
    half4 pattern = tex2D(_Resist, input.uv);
    half4 paint = tex2D(_Field, p * 0.5 + 0.5);
    half coverage = paint.a;
    half3 tint = paint.r * _Pigment[0].rgb + paint.g * _Pigment[1].rgb + paint.b * _Pigment[2].rgb;
    half3 shade = paint.r * _Pigment[3].rgb + paint.g * _Pigment[4].rgb + paint.b * _Pigment[5].rgb;
    half3 light = paint.r * _Pigment[6].rgb + paint.g * _Pigment[7].rgb + paint.b * _Pigment[8].rgb;
    tint += (1.0h - coverage) * _Ink.rgb;
    shade += (1.0h - coverage) * _DarkInk.rgb;
    light += (1.0h - coverage) * _LightInk.rgb;
    half depth = wheel.r;
    half3 wash = lerp(shade, tint, saturate((depth - 0.19h) * 2.86h));
    wash = lerp(wash, light, saturate((depth - 0.535h) * 2.53h));
    float edge = 0.84 - 1.86 * _Step.y;
    float width = 0.125 + 0.19 * sin(3.141593 * _Step.y);
    half fold = saturate(1.0h + (p.x - edge) / width);
    half3 paper = lerp(half3(0.34h,0.28h,0.18h), snow, smoothstep(0.0h, 0.57h, fold));
    paper = lerp(paper, half3(0.44h,0.327h,0.182h), smoothstep(0.69h,1.0h,fold));
    paper *= 1.0h - step(0.51h, frac((p.y + 0.08) / 0.37)) * Inside(abs(fold - 0.035h),0.023) * 0.24h;
    half isPeeling = Line(_Step.x, 1.0, 0.1);
    half peeled = saturate(step(1.5, _Step.x) + isPeeling * step(edge, p.x));
    wash *= 1.0h - isPeeling * 0.47h * smoothstep(edge - width - 0.089,edge - width,p.x) * step(p.x,edge);
    wash = lerp(wash, paper, isPeeling * step(edge - width,p.x) * step(p.x,edge));
    wash = lerp(wash, pattern.rgb, pattern.a * peeled);
    base.rgb = lerp(base.rgb, wash, max(coverage, step(0.5, _Step.x)) * Inside(r,0.946));
    base.rgb = lerp(base.rgb, brass, Line(r, 0.96, 0.005));
    return Finish(base, input.uv);
}

half4 Leaves(v2f_img input) : SV_Target
{
    half4 color = tex2D(_MainTex, input.uv);
    float2 p = GetPoint(input.uv);
    float r = length(p);
    float2 branch = Sector(p, 6);
    half3 design = Rim(color.rgb,r);
    float stem = branch.x - 0.023 * sin(branch.y * 23.0);
    design = lerp(design, lagoon, Inside(abs(stem),0.01) * step(0.39,r) * step(r,0.754));
    design = lerp(design, brass, Line(r,0.486,0.006));
    design = Overlay(design, Emblem((branch + float2(0.0,0.747)) * 6.27));
    design = lerp(design, _Third.rgb, Inside(length(branch - float2(0.294,-0.619)),0.019));
    color.rgb = lerp(design,color.rgb,_Tile.z);
    color.rgb = Overlay(color.rgb,Leaf(branch,float2(-0.033,-0.65),_LeafA));
    color.rgb = Overlay(color.rgb,Leaf(branch,float2(0.013,-0.582),_LeafB));
    return Finish(color, input.uv);
}

half4 Feather(v2f_img input) : SV_Target
{
    float2 p = GetPoint(input.uv);
    float r = length(p);
    half4 body = tex2D(_MainTex, input.uv);
    half4 colors = tex2D(_Field, p * 0.5 + 0.5);
    half amount = saturate(dot(colors,1.0h));
    half3 swirl = colors.x * _Ink.rgb + colors.y * _Second.rgb + colors.z * _Third.rgb + colors.w * _Fourth.rgb;
    body.rgb = body.rgb * (1.0h - amount) + swirl;
    body.rgb = lerp(body.rgb, _Ink.rgb, Line(r,0.957,0.016));
    body.rgb = lerp(body.rgb, _Second.rgb, Line(r,0.931,0.0035));
    body.rgb = lerp(body.rgb, _Third.rgb, Line(r,0.362,0.005));
    return Finish(body, input.uv);
}

half4 Stamp(v2f_img input) : SV_Target
{
    half4 body = tex2D(_MainTex, input.uv);
    float2 p = Turn(GetPoint(input.uv), -_Step.x) / (1.0 + _State.w * 0.09);
    float r = length(p);
    float2 blade = Sector(p, 8);
    float angle = round(atan2(p.x, -p.y + 0.000001) * 1.27323954);
    half odd = frac(angle * 0.5) * 2.0;
    float4 leaf = lerp(_LeafA,_LeafB,odd);
    half3 mark = lerp(body.rgb,clay,Inside(r,0.283));
    mark = Overlay(mark, Leaf(float2(blade.x * 1.116, blade.y),float2(0,-0.04),leaf));
    mark = lerp(mark, lerp(brass,lagoon,odd), Inside(length(blade - float2(0,-0.284)),0.013));
    mark = lerp(mark,snow,Inside(length((blade + float2(0,0.069)) * float2(1.45,1)),0.039));
    mark = lerp(mark,brass,Inside(r,0.060));
    mark = lerp(mark,half3(1.0h,0.599h,0.068h),Inside(r,0.048));
    mark = lerp(mark,lagoon,Inside(r,0.022));
    body.rgb = lerp(body.rgb,mark,_Step.y);
    return body;
}

half4 Stack(v2f_img input) : SV_Target
{
    half4 body = tex2D(_MainTex, input.uv);
    float2 p = GetPoint(input.uv);
    float2 offset = p - _State.xy;
    float distance = length(offset - float2(0.009,0.019));
    float2 insetUV = ReadUV(Turn(offset / _Step.z, -_Step.x));
    half4 inset = tex2D(_Inset, saturate(insetUV));
    inset.a *= Inside(length(offset),_Step.z);
    body.rgb *= 1.0h - 0.49h * (1.0h - smoothstep(_Step.z - 0.021, _Step.z + 0.056, distance));
    body.rgb = Overlay(body.rgb, inset);
    body.a = max(body.a, inset.a);
    float2 site = Sector(p,6) + float2(0,_Step.z);
    float2 bloom = site / max(0.0001, _Step.y * 0.061);
    half4 flower = tex2D(_Join,saturate(ReadUV(bloom)));
    flower.a *= _Step.y * Inside(length(bloom),1.0);
    body.rgb = Overlay(body.rgb,flower);
    return body;
}
