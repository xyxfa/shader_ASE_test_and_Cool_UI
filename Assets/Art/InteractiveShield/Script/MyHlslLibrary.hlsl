#ifndef MYHLSLLIBRARY_INCLUDED
#define MYHLSLLIBRARY_INCLUDED

//Three color ambient color method
float3 ThreeColorAmbient (float3 normal, float3 upColor, float3 sideColor, float3 downColor)
{
    float upMask = max(0, normal.g);
    float downMask = max(0, -normal.g);
    float sideMask = 1 - upMask - downMask;
    float3 envColor = upColor * upMask + sideColor * sideMask + downColor * downMask;
    return envColor;
}

//Remap method
float Remap(float value, float fromMin, float fromMax, float toMin, float toMax)
{
    return (value - fromMin) / (fromMax - fromMin) * (toMax - toMin) + toMin;
}

//Cartesian coordinates to polar coordinates
float2 RectToPolar(float2 uv, float2 centerUV)
{
    uv = uv - centerUV;
    float theta = atan2(uv.y, uv.x);    // atan()值域[-π/2, π/2]一般不用; atan2()值域[-π, π]
    float r = length(uv);
    return float2(theta, r);
}
#endif
