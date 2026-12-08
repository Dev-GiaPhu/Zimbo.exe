#ifndef ZIMBO_OCCLUDER_DITHER_INCLUDED
#define ZIMBO_OCCLUDER_DITHER_INCLUDED

// Khoét lỗ tròn viền nhiễu trên vật che giữa camera và người chơi.
// Toàn cục (ZimboCameraOcclusion đặt mỗi frame):
//   _ZimboOccluderFrom   = vị trí camera (xyz)
//   _ZimboOccluderTo     = ngực người chơi (xyz)
//   _ZimboOccluderParams = x: bán kính (m), y: độ mềm viền (m)
// Riêng từng Renderer (MaterialPropertyBlock):
//   _ZimboOccluderFade   = 0 (không khoét) .. 1 (khoét hết)
// Chỉ ảnh hưởng hình ảnh: Shadow Caster giữ nguyên nên bóng không đổi.

float4 _ZimboOccluderFrom;
float4 _ZimboOccluderTo;
float4 _ZimboOccluderParams;
float _ZimboOccluderFade;

float ZimboIgn(float2 pixel)
{
    return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
}

float ZimboHash(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
}

void ZimboOccluderClip(float4 positionCS)
{
    if (_ZimboOccluderFade <= 0.001)
        return;

    float2 uv = GetNormalizedScreenSpaceUV(positionCS);
    float3 positionWS = ComputeWorldSpacePosition(uv, positionCS.z, UNITY_MATRIX_I_VP);

    float3 a = _ZimboOccluderFrom.xyz;
    float3 ab = _ZimboOccluderTo.xyz - a;
    float t = saturate(dot(positionWS - a, ab) / max(dot(ab, ab), 1e-4));
    float d = distance(positionWS, a + ab * t);

    float radius = _ZimboOccluderParams.x;
    float soft = max(_ZimboOccluderParams.y, 0.01);

    // Viền lởm chởm như vết khoét: nhiễu theo ô 6px.
    d += (ZimboHash(floor(positionCS.xy / 6.0)) - 0.5) * soft;

    float mask = 1.0 - smoothstep(radius - soft, radius, d);

    // Chỉ khoét phần nằm trước người chơi (phía camera).
    mask *= 1.0 - smoothstep(0.92, 1.0, t);

    clip(ZimboIgn(positionCS.xy) - mask * _ZimboOccluderFade * 1.001);
}

#endif
