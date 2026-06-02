// 3D Value Noise - 用于空间扰动
float3 random3(float3 c) {
    float j = 4096.0 * sin(dot(c, float3(17.0, 59.4, 15.0)));
    float3 r;
    r.z = frac(512.0 * j);
    j *= 0.125;
    r.x = frac(512.0 * j);
    j *= 0.125;
    r.y = frac(512.0 * j);
    return r - 0.5;
}

void CustomNoise_float(float3 p,  out float noiseValue) {
    float3 i = floor(p);
    float3 f = frac(p);
    float3 u = f * f * (3.0 - 2.0 * f);
    noiseValue = lerp(
        lerp(
            lerp(
                dot(random3(i + float3(0, 0, 0)), f - float3(0, 0, 0)),
                dot(random3(i + float3(1,0,0)), f - float3(1,0,0)), u.x),
            lerp(dot(random3(i + float3(0,1,0)), f - float3(0,1,0)),
                    dot(random3(i + float3(1,1,0)), f - float3(1,1,0)), u.x), u.y),
            lerp(lerp(dot(random3(i + float3(0,0,1)), f - float3(0,0,1)),
                        dot(random3(i + float3(1,0,1)), f - float3(1,0,1)), u.x),
                    lerp(dot(random3(i + float3(0,1,1)), f - float3(0,1,1)),
                        dot(random3(i + float3(1, 1, 1)), f - float3(1, 1, 1)), u.x
                    ),
            u.y
        ),
        u.z);
}