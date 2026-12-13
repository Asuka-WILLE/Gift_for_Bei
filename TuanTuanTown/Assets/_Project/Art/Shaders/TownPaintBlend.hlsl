#ifndef TTT_PAINT_BLEND
#define TTT_PAINT_BLEND

// Shared by ground fragments and the roots of instanced plants. Never interpolate
// palette indices. Reconstruct coverage of each material before shaping its edge.
int TTCell(int2 cell)
{
    float2 uv = (float2(cell)+.5)/max(1.,_GridOrigin.zw);
    if (any(uv < 0.) || any(uv >= 1.)) return 0;
    return (int)round(255.*SAMPLE_TEXTURE2D_LOD(_GroundMap,sampler_GroundMap,uv,0).r);
}

float4 TTQuadWeights(float2 f)
{
    return float4(1.-f.x,f.x,1.-f.x,f.x)*float4(1.-f.y,1.-f.y,f.y,f.y);
}

void TTPaintBlend(float2 p, out int4 ids, out float4 weights)
{
    float2 uv = (p-_GridOrigin.xy)*.5-.5;
    int2 b = int2(floor(uv));
    ids = 0;
    if (_UseGroundMap > .5)
        ids = int4(TTCell(b),TTCell(b+int2(1,0)),TTCell(b+int2(0,1)),TTCell(b+1));
    weights = float4(1,0,0,0);
    if (all(ids==ids.x)) return;

    float2 f = frac(uv);
    // World-space warp vanishes on the axis through each cell centre. The other
    // axis stays continuous when the four-sample neighbourhood changes.
    float2 u = mul(float2x2(.82,.57,-.57,.82),p);
    float2 bend = float2(TTNoise(u*.64),TTNoise(u*.64+18.))-.5;
    float2 fray = float2(TTNoise(u*3.15),TTNoise(u*3.15-7.))-.5;
    float2 g = f+4.*f*(1.-f)*(.17*bend+.069*fray);
    float4 natural = TTQuadWeights(g);
    // Keep physical paving aligned to the stone edges. Remove its own coverage
    // from the organic blend, leaving adjacent non-paved boundaries untouched.
    float4 slab = 1.-step(.6,abs(float4(ids)-8.5));
    float4 joint = TTQuadWeights(smoothstep(.477,.523,f))*slab;
    // Exposed corners get a rounded, lightly overgrown lip. Keep the straight
    // seam between two paved neighbours, including two different brick types.
    if (any(slab) && !all(slab))
    {
        float4 xs = float4(f.x,1.-f.x,f.x,1.-f.x)-.5;
        float4 zs = float4(f.y,f.y,1.-f.y,1.-f.y)-.5;
        float4 openX = 1.-slab.yxwz;
        float4 openZ = 1.-slab.zwxy;
        float4 x = (xs+.105)*openX-1.2*(1.-openX);
        float4 z = (zs+.105)*openZ-1.2*(1.-openZ);
        float4 outside = sqrt(max(0.,x)*max(0.,x)+max(0.,z)*max(0.,z));
        float4 edgeDistance = outside+min(0.,max(x,z))-.105;
        float4 lip = 1.-smoothstep(-.052,.028,edgeDistance+.035*fray.x);
        joint *= lip;
    }
    natural *= 1.-slab;
    // Accumulate equal IDs *before* applying any contrast. Three equal corners
    // now form a curve; two alternating IDs form a saddle, not four squares.
    if (ids.x==ids.y) { natural.x+=natural.y; natural.y=0.; }
    if (ids.x==ids.z) { natural.x+=natural.z; natural.z=0.; }
    else if (ids.y==ids.z) { natural.y+=natural.z; natural.z=0.; }
    if (ids.x==ids.w) { natural.x+=natural.w; natural.w=0.; }
    else if (ids.y==ids.w) { natural.y+=natural.w; natural.w=0.; }
    else if (ids.z==ids.w) { natural.z+=natural.w; natural.w=0.; }

    // At a diagonal crossing, interpolate distance to the stroke rather than
    // the product of the two axes. This avoids pinched streams and dotted paths.
    // Fade to the original interpolation at all four cell-centre lines.
    if (ids.x==ids.w && ids.y==ids.z && ids.x!=ids.y && !any(slab))
    {
        // Four rotationally symmetric samples outside the saddle distinguish
        // the stroke from the surrounding field, regardless of the base paint.
        int4 surround = int4(TTCell(b+int2(-1,0)),TTCell(b+int2(1,-1)),
                             TTCell(b+int2(2,1)),TTCell(b+int2(0,2)));
        int countX = dot(float4(surround==ids.x),float4(1,1,1,1));
        int countY = dot(float4(surround==ids.y),float4(1,1,1,1));
        bool forward = countX<countY || (countX==countY && (ids.x==11 || ids.y==0));
        bool reverse = countY<countX || (countX==countY && (ids.y==11 || ids.x==0));
        if (forward || reverse)
        {
            float d = abs(g.x-(forward ? g.y : 1.-g.y));
            float path = 1.-smoothstep(.12,.91,d);
            float2 edge = min(f,1.-f);
            float influence = smoothstep(0.,.25,min(edge.x,edge.y));
            natural.xy = lerp(natural.xy,forward ? float2(path,1.-path) : float2(1.-path,path),influence);
        }
    }
    natural /= max(.00001,dot(natural,float4(1,1,1,1)));
    // A gentle curve for vegetation; more definition for soil, shore and snow.
    float crisp = smoothstep(.0,.23,dot(natural,step(4.5,float4(ids))));
    float4 shaped = natural*lerp(.25+natural,natural,crisp);
    shaped *= lerp(1.,.16+natural,crisp);
    weights = joint + shaped*((1.-saturate(dot(joint,float4(1,1,1,1))))/max(.00001,dot(shaped,float4(1,1,1,1))));
}
#endif
