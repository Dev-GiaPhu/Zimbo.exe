#ifndef ZIMBO_OCCLUDER_DITHER_INCLUDED
#define ZIMBO_OCCLUDER_DITHER_INCLUDED

// Khoét lỗ tròn trên màn hình (screen-space) quanh người chơi, trên vật che phía trước.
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

    // Vị trí camera của chính frame đang vẽ (không dùng giá trị C# đặt trước khi
    // camera bám theo người chơi, tránh lệch 1 frame làm mặt phẳng cắt rung).
    float3 cameraWS = _WorldSpaceCameraPos.xyz;
    float3 playerWS = _ZimboOccluderTo.xyz;

    // Chỉ khoét phần nằm trước người chơi (gần camera hơn), không khoét nền phía sau.
    float3 forward = normalize(playerWS - cameraWS);
    if (dot(positionWS - cameraWS, forward) > dot(playerWS - cameraWS, forward) - 0.15)
        return;

    // Hình tròn thật trên màn hình: tâm là vị trí người chơi chiếu lên màn hình,
    // bán kính = Params.x mét đo tại độ sâu người chơi (không đổi theo độ sâu vật che).
    float2 center = ComputeNormalizedDeviceCoordinates(playerWS, UNITY_MATRIX_VP);
    float3 cameraUp = UNITY_MATRIX_I_V._m01_m11_m21;
    float2 edge = ComputeNormalizedDeviceCoordinates(playerWS + cameraUp * _ZimboOccluderParams.x, UNITY_MATRIX_VP);

    float aspect = _ScreenParams.x / max(_ScreenParams.y, 1.0);
    float2 delta = (uv - center) * float2(aspect, 1.0);
    float2 edgeDelta = (edge - center) * float2(aspect, 1.0);

    // Bán kính CỐ ĐỊNH, giống nhau trên mọi vật che. Trước đây bán kính nhân với
    // Fade riêng của từng Renderer nên mỗi vật lân cận có lỗ to nhỏ khác nhau và
    // cứ vào/ra vùng dò là lỗ thu phóng (nhấp nháy). Giờ Fade chỉ làm mờ dần
    // (dither) bên trong vòng tròn, kích thước lỗ không đổi.
    float radius = length(edgeDelta);

    // Viền mềm: trong vòng trong khoét hết, ra ngoài thì dày dần qua dither (vật che đục nên dùng dither thay alpha).
    float softness = radius * clamp(_ZimboOccluderParams.y / max(_ZimboOccluderParams.x, 0.001), 0.25, 0.8);
    float visible = smoothstep(radius - softness, radius, length(delta));
    visible = lerp(1.0, visible, saturate(_ZimboOccluderFade));
    clip(visible - ZimboIgn(positionCS.xy) - 0.001);
}

#endif
