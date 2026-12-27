#ifndef RECITY_FACADE_INCLUDED
#define RECITY_FACADE_INCLUDED
// Box integral of a periodic strip centred on each integer. Width is in
// cycles per pixel, measured *before* wrapping, staggering or quantisation.
float rcStripe(float cycles, float duty, float width) {
    float w=clamp(width,.001,1);
    float p=frac(cycles+.5*duty);
    float lo=p-.5*w, hi=p+.5*w;
    float area=(floor(hi)-floor(lo))*duty+min(frac(hi),duty)-min(frac(lo),duty);
    return lerp(saturate(area/w),duty,smoothstep(.32,.8,w));
}
float rcDistant(float2 w) { return smoothstep(.22,.82,max(w.x,w.y)); }
float rcJoint(float2 p,float2 w,float duty) {
    float x=rcStripe(p.x,duty,w.x),y=rcStripe(p.y,duty,w.y);
    return x+(1-x)*y;
}
#endif
