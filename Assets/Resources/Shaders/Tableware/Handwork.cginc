half4 TablePlate(float2 uv)
{
    float2 p = GetPoint(uv);
    float r = length(p);
    half4 body = tex2D(_MainTex, uv);
    body.rgb = Rim(body.rgb, r);
    float2 motif = Sector(p, _Tile.w) + float2(0,0.799);
    half4 decal = Emblem(motif * 11.6);
    body.rgb = Overlay(body.rgb, decal);
    body.rgb = lerp(body.rgb, brass, Line(r,0.692,0.003));
    return body;
}

half4 DotWork(v2f_img input) : SV_Target
{
    half4 body = TablePlate(input.uv);
    float2 p = GetPoint(input.uv);
    float r = length(p);
    body.rgb = Overlay(body.rgb, Emblem(p * 3.27));
    body.rgb = lerp(body.rgb, _Third.rgb, Line(r,0.326,0.004));
    float2 local = float2(2,2);
    half nearest = 10.0h;
    half3 pigment = 0.0h;

    [unroll]
    for (int i = 0; i < 9; i++)
    {
        float2 delta = (p - _Mark[i].xy) * _Mark[i].z;
        half dist = dot(delta,delta) + _Mark[i].w;
        half visible = step(dist, nearest);
        nearest = min(nearest,dist);
        pigment = lerp(pigment, _Pigment[i].rgb, visible);
        local = lerp(local, delta, visible);
    }

    half3 bead = pigment * (1.14h - 0.53h * saturate(nearest));
    bead += Inside(length(local + float2(0.31,0.36)),0.139) * 0.47h;
    half4 relief = Emblem(local * 1.08);
    half light = Inside(length(local + float2(0.042,0.037)),0.985);
    half3 glaze = body.rgb * (0.66h + 0.58h * light);
    glaze = lerp(glaze,pigment,0.31h);
    glaze = lerp(glaze, relief.rgb, relief.a * 0.93h);
    glaze = lerp(glaze,clay,Line(sqrt(saturate(nearest)),0.872,0.018));
    body.rgb = lerp(body.rgb,lerp(bead,glaze,_Step.x),1.0h - smoothstep(0.938h,1.015h,nearest));
    return Finish(body,input.uv);
}

half4 Immerse(v2f_img input) : SV_Target
{
    float2 p = GetPoint(input.uv);
    float r = length(p);
    half4 body = TablePlate(input.uv);
    float distance = p.y - _Step.x - p.x * _Step.y;
    half3 pigment = _Ink.rgb * (0.71h + 0.34h * body.r);
    pigment *= 1.0h - 0.32h * Inside(distance,0.043);
    pigment += 0.081h * Line(distance,0.016,0.004);
    body.rgb = lerp(body.rgb, pigment, Inside(r,0.92) * smoothstep(-0.005,0.004,distance));
    body.rgb = lerp(body.rgb,brass,Line(distance,0.067,0.006) * Inside(r,0.921));
    float2 centre = p - float2(0.0,_Step.x - 0.27);
    body.rgb = Overlay(body.rgb,Emblem(Turn(centre,-_Step.y) * 3.91));
    return Finish(body,input.uv);
}

half4 Honey(v2f_img input) : SV_Target
{
    float2 p = GetPoint(input.uv);
    half4 body = TablePlate(input.uv);
    float r = length(p);
    float dist = p.y + 0.491 + 0.026 * sin(15.0 * p.x + _Tile.x * 32.0);
    half3 glaze = _Ink.rgb;

    [unroll]
    for (int i = 0; i < 5; i++)
    {
        float dx = p.x - _Mark[i].x;
        float dy = p.y - _Mark[i].z;
        float d = length(float2(dx, max(dy,0))) - (0.055 + 0.026 * Inside(abs(dy),0.074));
        d += _Mark[i].w;
        float k = saturate(0.5 + 0.5 * (dist - d) / 0.132);
        glaze = lerp(glaze, _Pigment[i].rgb,k);
        dist = lerp(dist,d,k) - k * (1.0 - k) * 0.132;
        half tip = Inside(length(float2(dx + 0.026,dy + 0.004)),0.013);
        glaze += 0.41h * tip * step(_Mark[i].w,0.5);
    }

    glaze *= 0.70h + 0.34h * saturate(-12.0h * dist);
    glaze += Line(dist,-0.032,0.004) * 0.105h;
    body.rgb = lerp(body.rgb, glaze, Inside(dist,0.0) * Inside(r,0.931));
    body.rgb = Overlay(body.rgb, Emblem((p - float2(0,0.573)) * 6.14));
    return Finish(body,input.uv);
}

half4 Sgraffito(v2f_img input) : SV_Target
{
    float2 p = GetPoint(input.uv);
    float r = length(p);
    half4 body = TablePlate(input.uv);
    float2 coord = p * 0.5 + 0.5;
    half4 stroke = tex2D(_Field, coord);
    half mark = stroke.a;
    half bevel = tex2D(_Field, coord + 0.0025).a - mark;
    half3 base = body.rgb * _Ink.rgb * (0.95h + 0.16h * cos(71.0h * r));
    half3 scratched = lerp(base, body.rgb, mark) - 0.111h * bevel;
    half3 glaze = _Ink.rgb * stroke.r + _Second.rgb * stroke.g + _Third.rgb * stroke.b;
    half3 brushed = body.rgb * (1.0h - mark) + glaze;
    body.rgb = lerp(body.rgb, lerp(scratched,brushed,_Step.x), Inside(r,0.889));
    body.rgb = lerp(body.rgb,brass,Line(r,0.892,0.009));
    return Finish(body,input.uv);
}

half4 Repair(v2f_img input) : SV_Target
{
    float2 p = GetPoint(input.uv);
    float radius = length(p);
    float a = atan2(p.x,-p.y + 0.000001);
    float index = round(a * 0.47746483);
    float turn = lerp(_Mark[0].z,_Mark[1].z,step(0.5,index));
    turn = lerp(turn,_Mark[2].z,step(index,-0.5));
    float2 aligned = Turn(p,-turn);
    half4 body = TablePlate(ReadUV(aligned));
    float2 bud = Sector(aligned,3);
    float2 rim = Sector(p,3);
    body.rgb = Overlay(body.rgb,Emblem(bud * 2.71 + float2(0,1.14)));
    body.rgb = lerp(body.rgb,brass,Line(radius,0.775,0.008));
    body.rgb = lerp(body.rgb,lagoon,Inside(abs(bud.x),0.029) * step(0.592,radius) * step(radius,0.947));
    body.rgb = lerp(body.rgb,brass,Inside(length(bud + float2(0,0.788)),0.071));
    float edge = abs(abs(rim.x) + 1.73205 * rim.y);
    half seam = Inside(edge,0.016) * Inside(radius,0.978);
    body.rgb = lerp(body.rgb, lerp(cobalt,brass,_Step.x),seam);
    body.rgb = lerp(body.rgb,brass,Inside(radius,0.036));
    return Finish(body,input.uv);
}

half4 Overlap(v2f_img input) : SV_Target
{
    float2 p = GetPoint(input.uv);
    half4 body = TablePlate(input.uv);
    half first = Inside(abs(p.y + 0.243),0.353) * Inside(p.x,2.0 * _Step.x - 1.0);
    half second = Inside(abs(p.y - 0.243),0.353) * Inside(p.x,2.0 * _Step.y - 1.0);
    half3 top = lerp(body.rgb,_Ink.rgb, first * 0.86h);
    half3 bottom = lerp(top,_Second.rgb,second * 0.86h);
    half3 mixture = 0.43h * (_Ink.rgb + _Second.rgb);
    bottom = lerp(bottom,mixture,first * second);
    body.rgb = lerp(body.rgb,bottom,Inside(length(p),0.865));
    body.rgb = Overlay(body.rgb, Emblem((p + float2(0.0,0.751)) * 7.59));
    return Finish(body,input.uv);
}

half4 ThrowClay(v2f_img input) : SV_Target
{
    float2 p = GetPoint(input.uv);
    float height = p.y;
    float shoulder = 1.0 - smoothstep(-0.373,0.307,height);
    float width = lerp(_Step.y,_Step.x,shoulder);
    width = lerp(0.269,width,smoothstep(-0.794,-0.374,height));
    width = lerp(width,0.32,smoothstep(0.307,0.821,height));
    float x = p.x / width;
    float top = length(float2(p.x / 0.276,(height + 0.789) / 0.074));
    float base = length(float2(p.x / 0.322,(height - 0.78) / 0.055));
    half silhouette = Inside(abs(x),1.0) * step(-0.79,height) * step(height,0.78);
    half shade = sqrt(saturate(1.0h - x * x));
    half3 body = tex2D(_MainTex,input.uv).rgb;
    body = lerp(body,_Ink.rgb,0.81h * smoothstep(0.41,0.53,height));
    body = lerp(body, _Third.rgb, step(height,-0.56));
    body = lerp(body,brass,max(Line(height,-0.55,0.011),Line(height,0.44,0.009)));
    float2 medallion = float2(x * 1.56, (height + 0.025) * 3.74);
    body = Overlay(body,Emblem(medallion));
    body *= 0.54h + 0.53h * shade - 0.22h * x;
    body += smoothstep(0.79h,1.0h,1.0h - abs(x + 0.62h)) * (0.11h + 0.036h * sin(52.0 * height));
    body = lerp(body, _Ink.rgb * 0.66h, Inside(base,1.0));
    body = lerp(body, clay, Inside(top,1.0));
    body = lerp(body, cobalt * (0.43h + 1.0h * top), Inside(top,0.82));
    return half4(body,max(silhouette,max(Inside(top,1.0),Inside(base,1.0))));
}

half4 Pairs(v2f_img input) : SV_Target
{
    float2 p = GetPoint(input.uv);
    float2 local = float2(abs(p.x) - _Step.x,p.y) / _Step.y;
    half right = step(0.0,p.x);
    float2 uv = ReadUV(float2(local.x * (2 * right - 1),local.y));
    half4 leftPiece = tex2D(_MainTex,saturate(uv));
    half4 rightPiece = tex2D(_Inset,saturate(uv));
    half4 result = lerp(leftPiece,rightPiece,right);
    result.a *= Inside(max(abs(local.x),abs(local.y)),1.0);
    half stroke = tex2D(_Field,p * 0.5 + 0.5).a * _Step.z;
    result.rgb = lerp(result.rgb,brass,stroke);
    half imprint = lerp(_Mark[0].w,_Mark[1].w,right);
    half4 emblem = Emblem((local * float2(2 * right - 1,1)) * 2.57);
    half active = _Step.w * step(imprint,0.1);
    result.rgb = lerp(result.rgb,clay,Inside(length(local),0.41) * active);
    result.rgb = lerp(result.rgb,emblem.rgb,emblem.a * active);
    return result;
}

half4 Medallion(v2f_img input) : SV_Target
{
    half4 body = TablePlate(input.uv);
    float2 p = GetPoint(input.uv);
    body.rgb = Overlay(body.rgb,Emblem(p * 1.67));
    body.rgb = lerp(body.rgb,_Ink.rgb,Line(length(p),0.624,0.004));
    return Finish(body,input.uv);
}
