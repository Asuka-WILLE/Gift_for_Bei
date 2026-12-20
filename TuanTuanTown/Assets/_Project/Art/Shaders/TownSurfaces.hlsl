#ifndef TTT_TOWN_SURFACES
#define TTT_TOWN_SURFACES
// Coordinates are shared across painted terrain, modular paving, grass and the base of each building.
TEXTURE2D(_TTT_Foundations); SAMPLER(sampler_TTT_Foundations);
TEXTURE2D(_TTT_Footfall); SAMPLER(sampler_TTT_Footfall);
float4 _TTT_FoundationRect, _TTT_FootRect;
half _TTT_Rain;
half _TTT_NightGlowFactor;

float TTHash(float2 p)
{
    float3 q = frac(float3(p.xyx) * float3(.1031,.1030,.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y)*q.z);
}

float TTNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f *= f*(3.-2.*f);
    return lerp(lerp(TTHash(i), TTHash(i+float2(1,0)), f.x),
                lerp(TTHash(i+float2(0,1)), TTHash(i+1), f.x), f.y);
}

half3 TTGroundContact(float2 p)
{
    float2 uv = (p-_TTT_FoundationRect.xy)*_TTT_FoundationRect.zw;
    float mask = step(.0001, _TTT_FoundationRect.z)*step(max(abs(uv.x-.5),abs(uv.y-.5)),.5);
    return SAMPLE_TEXTURE2D_LOD(_TTT_Foundations,sampler_TTT_Foundations,uv,0).rgb * mask;
}

half2 TTStep(float2 p)
{
    float2 uv = (p-_TTT_FootRect.xy)*_TTT_FootRect.zw;
    float mask = step(.0001,_TTT_FootRect.z)*saturate((.5-max(abs(uv.x-.5),abs(uv.y-.5)))*20.);
    return SAMPLE_TEXTURE2D_LOD(_TTT_Footfall,sampler_TTT_Footfall,uv,0).rg * mask;
}

half TTFoot(float2 p) { return TTStep(p).r; }

// Two broad, slowly travelling shadow bands soften the sunlight without obscuring the UI grid.
half TTCanopy(float2 p)
{
    float2 sky = p*.073 + _Time.y*float2(.024,.014);
    float cloud = TTNoise(sky) + .32*TTNoise(2.4*sky+13.);
    return smoothstep(.62,1.02,cloud);
}

// A curled pair of tapered strokes. Fade subpixel detail out before it starts to crawl.
float TTLeafPair(float2 p, float pixel)
{
    float2 cell = floor(p);
    float rnd = TTHash(cell);
    float2 q = frac(p) - .5;
    q += (float2(frac(rnd*11.13),frac(rnd*7.75))-.5)*.39;
    float2 axis = normalize(float2(frac(rnd*14.)-.5,.18+frac(rnd*9.1)*.47));
    float2 local = float2(dot(q,axis),dot(q,float2(-axis.y,axis.x)));
    local.y += local.x*local.x*.84;
    float2 shape = local * float2(3.9+2.*rnd,10.7);
    float d = dot(shape,shape);
    return (1.-smoothstep(.16,1.+min(.45,pixel*2.),d)) *
           (1.-smoothstep(.09,.35,pixel)) * smoothstep(.25,.76,rnd);
}

half3 TTMeadow(float2 p, float pixel)
{
    float2 b = float2(p.x*.91+p.y*.42, p.y*.91-p.x*.42);
    float broad = TTNoise(b*.165)*.66 + TTNoise(b*.55+6.)*.34;
    float patch = TTNoise(b*1.43 + broad);
    float brush = TTNoise(b*float2(4.6,7.9)+patch*.85);
    float grain = TTNoise(b*float2(18,28))*(1.-smoothstep(.018,.085,pixel));
    float value = smoothstep(.17,.84, broad + (patch-.5)*.33 + (brush-.5)*.13);
    half3 grass = lerp(half3(.155,.405,.133),half3(.506,.701,.186),value);
    grass *= .91 + .13*brush + .115*grain;
    float2 flow = b + .15*float2(patch,broad);
    float tufts = TTLeafPair(flow*3.6,pixel*3.6);
    float blades = TTLeafPair(float2(-flow.y,flow.x)*5.3+9.,pixel*5.3);
    grass += tufts * half3(.19,.16,.048);
    grass *= 1.-.19*blades;
    // Retire sub-pixel grass strokes at grazing angles, keeping wide meadow washes.
    half distanceFade = smoothstep(.14, .95, pixel);
    half wash = TTNoise(b*.051)*.7 + TTNoise(b*.145)*.3;
    return lerp(grass, lerp(half3(.14,.40,.117),half3(.48,.685,.18),wash),distanceFade*.87);
}

half3 TTVerge(half3 col, float2 p, half3 contact)
{
    float scattered = TTNoise(p*6.7)+.42*TTNoise(p*2.55);
    half scuff = smoothstep(.32,1.08,contact.g + (scattered-.71)*.55);
    return lerp(col,half3(.52,.354,.144)*(.94+.18*scattered), scuff*.38);
}

half3 TTSettle(half3 col, half3 contact, half foot, half night, half ao)
{
    col *= 1. - half3(.50,.43,.36)*contact.r*ao;
    col *= 1. - half3(.55,.52,.40)*foot;
    return col + half3(.285,.132,.035)*contact.b*night;
}

// Rain darkens porous surfaces. Pooled water picks up skylight and local concentric impacts.
half3 TTRainFilm(half3 col, float2 p, half3 sky, half wet)
{
    if (wet < .001) return col;
    float puddle = smoothstep(.52,.69,TTNoise(p*.87)+.14*TTNoise(p*4.));
    float2 g = p*1.32;
    float s = TTHash(floor(g));
    float t = frac(_Time.y*1.6 + s*28.);
    float2 d = frac(g)-.5+(float2(s,frac(s*13.))-.5)*.29;
    float ring = (1.-smoothstep(.006,.029,abs(length(d)-t*.30)))*(1.-t)*smoothstep(.3,.67,s);
    ring += TTStep(p).g*1.85;
    return lerp(col, col*.73 + sky*(.022 + .125*puddle + ring*(.065+.26*puddle)),wet);
}
#endif
