#ifndef TTT_GROUND_PALETTE
#define TTT_GROUND_PALETTE
// RGB is linear pigment. W is small-scale surface relief in metres, added to the mesh.
float4 GardenCover(int id, float2 p, float pixel, float field, float grain)
{
    float3 turf = TTMeadow(p,pixel);
    if (id == 1) turf *= float3(.46,.95,.88);
    if (id == 2) turf = lerp(turf,float3(.94,.39,.55),.27+.46*field);
    if (id == 3) turf = lerp(float3(.55,.20,.042),float3(.91,.58,.085),field)*(.59+turf.g*.68);
    float2 drift = float2(field,TTNoise(p*1.6+9.));
    float2 grid = drift*.95 + mul(float2x2(.96,-.28,.28,.96),p)*(id==1 ? 3.45 : 2.85);
    float2 cell = floor(grid);
    float seed = TTHash(cell), spin = TTHash(cell+58.);
    float2 q = frac(grid)-.5+(float2(seed,spin)-.5)*.33;
    float a = spin*6.283;
    float2 v = float2(q.x*cos(a)+q.y*sin(a),q.y*cos(a)-q.x*sin(a));
    float radius = length(v);
    float angle = atan2(v.y,v.x+.00001);
    float size = .134+.175*frac(seed*8.);
    float edge = size*(.76+.24*cos(angle*5.));
    float3 pigment = lerp(float3(1.,.22,.40),float3(1.,.79,.80),seed);
    float vein = .80+.29*smoothstep(.0,.22,radius);
    if (id == 1)
    {
        edge = size*(.72+.28*cos(angle*3.));
        pigment = lerp(float3(.035,.27,.072),float3(.55,.84,.19),seed);
        vein = .82+.26*smoothstep(.32,.6,radius/size);
    }
    else if (id == 3)
    {
        edge = size*(.78+.16*cos(angle*7.)+.055*cos(angle*14.))*(1.+v.x*.58);
        pigment = lerp(float3(.62,.058,.013),float3(1.,.64,.045),seed);
        vein = .82+.18*step(0.,v.y)+.32*(1.-smoothstep(.005,.023,abs(v.y)));
    }
    float aa = clamp(pixel*2.,.012,.1);
    float density = smoothstep(.17,.39,frac(seed*19.)+.15*(field-.5))*(1.-smoothstep(.028,.085,pixel));
    float leaf = density*(1.-smoothstep(edge-aa,edge+aa,radius));
    float shade = density*(1.-smoothstep(size*.42,size*1.4,length(q+float2(.035,.06))));
    float heart = (id==2 || (id==1 && seed>.85)) ? 1.-smoothstep(.034,.066+aa,radius) : 0.;
    pigment = lerp(pigment*vein,float3(1.,.61,.072),heart);
    float cast = smoothstep(.03,.22,v.y+radius);
    turf = lerp(turf*(1.-shade*.48),pigment*(.91+.16*cast),leaf);
    if (id==2)
    {
        float petal = TTLeafPair((p+drift*.17)*4.5,pixel*4.5);
        turf = lerp(turf,float3(1.,.61,.71),petal);
    }
    return float4(turf,.012*field+.003*grain+.009*leaf);
}

float4 Lagoon(float2 p, float pixel)
{
    float t = _Time.y;
    float2 flow = p+float2(t*.11,-t*.15);
    float swell = TTNoise(flow*1.66);
    float wave = sin(13.*p.y+4.*swell+t*1.45);
    float lace = abs(TTNoise(flow*3.1+.44*wave)-TTNoise(p*2.4-t*.19));
    float glint = (1.-smoothstep(.006,.042+pixel,lace))*smoothstep(.25,.76,swell);
    float ripple = TTStep(p).g;
    float depth = TTNoise(p*.69+2.);
    float bed = TTNoise((p+wave*.026)*8.);
    float3 pool = lerp(float3(.024,.345,.545),float3(.138,.80,.825),swell);
    pool = lerp(pool,float3(.32,.93,.80),depth*.54);
    pool += (.14*bed-.048)*smoothstep(.28,.89,depth);
    pool += float3(.048,.055,.046)*sin(13.*lace)*swell;
    pool += float3(.52,.54,.48)*(glint*lerp(.25,.70,1.-smoothstep(.01,.05,pixel))+.072*smoothstep(.88,1.,wave)+ripple*.94);
    return float4(pool,.021*swell+.006*wave+.016*ripple);
}

float4 Paving(int id, float2 p, float pixel, float field, float grit)
{
    bool mint = id == 9;
    float2 scale = float2(mint ? 1.5 : 1.,1.5);
    float2 uv = p*scale;
    float2 tile = floor(uv);
    float2 q = abs(frac(uv)-.5)/scale;
    float2 corner = q-.5/scale+.067;
    float dist = .067-length(max(corner,0.))-min(0.,max(corner.x,corner.y));
    float seed = TTHash(tile);
    float edge = dist+(grit-.5)*(mint ? .002 : .012);
    float aa = min(.036,pixel*.56);
    float slab = smoothstep(.009-aa,.018+aa,edge);
    float bevel = smoothstep(.012,.052,edge);
    float pores = smoothstep(.68,.91,grit);
    float3 slabColor = lerp(float3(.53,.365,.24),float3(.91,.773,.57),seed);
    float3 seam = float3(.245,.167,.10);
    if (mint)
    {
        float parity = frac((tile.x+tile.y)*.5);
        slabColor = lerp(float3(.125,.634,.55),float3(.94,.874,.708),parity*2.);
        float diamond = 1.-smoothstep(.073-aa,.087+aa,1./1.5-q.x-q.y);
        slabColor = lerp(slabColor,float3(.042,.355,.34),diamond);
        slabColor *= .94+.09*seed;
        seam = float3(.082,.265,.229);
    }
    float marbling = TTNoise(p*float2(6,12)+field*2.);
    slabColor *= 1.+(field-.5)*.22+(marbling-.5)*.14+(grit-.5)*.10-pores*(mint?.036:.19);
    slabColor *= .74+.26*bevel+.11*(1.-smoothstep(.0,.017,abs(edge-.045)));
    return float4(lerp(seam*(.8+.33*grit),slabColor,slab),.004*slab+.003*marbling-(mint?.0005:.0018)*pores);
}

float4 EvalGroundSurface(int id, float2 p, float pixel)
{
    float field = .64*TTNoise(p*1.2)+.36*TTNoise(p*3.77);
    float nearMask = 1.-smoothstep(.014,.055,pixel);
    float grit = lerp(.5,TTNoise(mul(float2x2(25.,14.,-14.,25.),p)),nearMask);
    float4 result = 0;
    if (id==0) result = float4(TTMeadow(p,pixel),field*.015+grit*.002);
    else if (id<=3) result = GardenCover(id,p,pixel,field,grit);
    else if (id==4)
    {
        // Low cushions share the meadow's large light patches. Rotate the fine
        // growth against the slope and filter it out before it aliases at town scale.
        float2 u = mul(float2x2(.77,-.64,.64,.77),p);
        float bed = TTNoise(u*.245+21.);
        float fold = TTNoise(u*1.13+float2(field,bed)*.74);
        float fine = TTNoise((u+float2(fold,field)*.206)*6.2)-.5;
        float light = smoothstep(.10,.93,bed*.51+fold*.28+field*.21);
        float3 moss = lerp(float3(.048,.249,.138),float3(.236,.528,.125),light);
        moss = lerp(moss,TTMeadow(p,pixel),.14);
        float tufts = TTLeafPair(u*4.7,pixel*4.7);
        float shoots = TTLeafPair(p*3.25+fold*.36,pixel*3.25)*smoothstep(.41,.75,bed);
        moss += float3(.31,.234,.029)*shoots;
        moss *= 1.+.23*fine*nearMask+.085*(grit-.5);
        moss += float3(.168,.15,.045)*tufts;
        result = float4(moss,.024*fold+.009*fine*nearMask+.002*grit);
    }
    else if (id<=7)
    {
        float2 cells = p*5.4;
        float r = TTHash(floor(cells));
        float2 q = frac(cells)-.5+(float2(frac(r*8.),frac(r*13.))-.5)*.48;
        float stone = smoothstep(.62,.95,r)*(1.-smoothstep(.055,.215,length(q*float2(.83,1.38))));
        float ridge = .5-.5*cos(p.y*9.42478+.66*(field-.5));
        float dune = sin(22.*p.y+3.*sin(p.x*2.8+field)+field*3.);
        float3 soil = lerp(float3(.33,.143,.054),float3(.73,.404,.164),field);
        float height = field*.025;
        if (id==7)
        {
            float terrace = .5 - .5 * cos((p.x * 1.15 + p.y * 0.85) * 3.14159 + field * 2.2);
            soil = lerp(soil, float3(.82,.53,.24), terrace * .32);
            height += .012 * terrace;
        }
        if (id==5)
        {
            soil = lerp(float3(.69,.426,.166),float3(1.,.821,.475),field)*(.98+.047*dune);
            height += .005*dune;
        }
        if (id==6)
        {
            soil = lerp(float3(.185,.074,.034),float3(.516,.235,.096),ridge)*(.68+.62*field);
            height += .017*ridge;
        }
        soil *= .89+.22*grit;
        soil = lerp(soil,soil*1.23+float3(.191,.142,.095),stone);
        result = float4(soil,height+grit*.004+stone*.012);
    }
    else if (id<=9) result = Paving(id,p,pixel,field,grit);
    else if (id==10)
    {
        float bank = smoothstep(.24,.70,field);
        float3 snow = lerp(float3(.39,.538,.852),float3(.947,.967,1.),bank);
        float star = smoothstep(.87,.996,grit);
        result = float4(snow+star*.48,.036*bank+.003*grit);
    }
    else result = Lagoon(p,pixel);
    return result;
}

#include "TownPaintBlend.hlsl"

float4 SampleBlendedGround(float2 p, float pixel, out float2 finish)
{
    int4 ids;
    float4 weights;
    TTPaintBlend(p,ids,weights);
    float4 result = 0;
    finish = 0;
    [loop] for (int i=0; i<4; i++)
    {
        if (weights[i] > .0001)
        {
            int id = ids[i];
            result += weights[i]*EvalGroundSurface(id,p,pixel);
            finish += weights[i]*float2(id==11 ? 1. : 0.,id==9 ? 1. : 0.);
        }
    }
    if (finish.x>0. && finish.x<1.)
    {
        float tide = .034*sin(_Time.y*1.4+p.x*2.+TTNoise(p)*6.);
        float coast = finish.x+tide;
        float foam = (1.-smoothstep(.015,.155,abs(coast-.54)))*(.42+.57*TTNoise(p*3.7));
        float damp = smoothstep(.0,.25,finish.x)*(1.-smoothstep(.21,.53,finish.x));
        result.rgb *= 1.-damp*float3(.25,.18,.105);
        result.rgb += foam*float3(.36,.37,.32);
    }
    return result;
}

#endif
