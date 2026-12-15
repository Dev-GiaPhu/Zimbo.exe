#ifndef ZIMBO_OCCLUDER_DITHER_INCLUDED
#define ZIMBO_OCCLUDER_DITHER_INCLUDED

// Làm mờ (bán trong suốt) vùng tròn trên màn hình quanh người chơi, trên vật che phía trước.
// Toàn cục (ZimboCameraOcclusion đặt mỗi frame):
//   _ZimboOccluderFrom   = vị trí camera (xyz)
//   _ZimboOccluderTo     = ngực người chơi (xyz)
//   _ZimboOccluderParams = x: bán kính (m), y: độ mềm viền (m), z: độ mở lỗ chung (0..1),
//                          w: độ đục ở tâm vòng tròn (0 = trong suốt hẳn, 1 = đục)
// Không dùng dither: vùng che hiện bán trong suốt, mịn.
// Chỉ ảnh hưởng hình ảnh: Shadow Caster giữ nguyên nên bóng không đổi.

float4 _ZimboOccluderFrom;
float4 _ZimboOccluderTo;
float4 _ZimboOccluderParams;
float _ZimboOccluderFade;

// Chế độ của bản sao Material (đặt trên Material, không phải toàn cục):
//   0 = vật 3D: khoét bỏ phần trong vòng tròn (lớp mờ vẽ riêng ở chế độ 1)
//   1 = lớp mờ của vật 3D: chỉ vẽ phần trong vòng tròn, bán trong suốt
//   2 = sprite (cây 2.5D): vẽ cả sprite, phần trong vòng tròn bán trong suốt
//   3 = lượt độ sâu của lớp mờ: chỉ ghi độ sâu phần trong vòng (ColorMask 0), vẽ
//       TRƯỚC lớp mờ để chỉ mặt gần camera nhất hiện ra, các mặt / lớp phía sau
//       không chồng mờ lên nhau.
float _ZimboOccluderGhost;

// Đánh giá một điểm ảnh: có nằm trong vùng che (trước người chơi, trong vòng tròn)
// hay không, và độ đục mong muốn ở đó (Params.w ở tâm, tăng dần lên 1 ở viền).
bool ZimboOccluderEval(float4 positionCS, out float opacity)
{
    opacity = 1.0;

    // Params.z = độ mở lỗ CHUNG (0..1), giống nhau cho mọi vật che.
    if (_ZimboOccluderParams.z <= 0.001)
        return false;

    float2 uv = GetNormalizedScreenSpaceUV(positionCS);
    float3 positionWS = ComputeWorldSpacePosition(uv, positionCS.z, UNITY_MATRIX_I_VP);

    // Vị trí camera của chính frame đang vẽ.
    float3 cameraWS = _WorldSpaceCameraPos.xyz;
    float3 playerWS = _ZimboOccluderTo.xyz;

    // Chỉ tác động phần nằm trước người chơi (gần camera hơn), không đụng nền phía sau.
    float3 forward = normalize(playerWS - cameraWS);
    if (dot(positionWS - cameraWS, forward) > dot(playerWS - cameraWS, forward) - 0.15)
        return false;

    // Hình tròn thật trên màn hình: tâm là vị trí người chơi chiếu lên màn hình,
    // bán kính = Params.x mét đo tại độ sâu người chơi.
    float2 center = ComputeNormalizedDeviceCoordinates(playerWS, UNITY_MATRIX_VP);
    float3 cameraUp = UNITY_MATRIX_I_V._m01_m11_m21;
    float2 edge = ComputeNormalizedDeviceCoordinates(playerWS + cameraUp * _ZimboOccluderParams.x, UNITY_MATRIX_VP);

    float aspect = _ScreenParams.x / max(_ScreenParams.y, 1.0);
    float dist = length((uv - center) * float2(aspect, 1.0));
    float radius = length((edge - center) * float2(aspect, 1.0)) * _ZimboOccluderParams.z;

    if (dist >= radius)
        return false;

    // Viền mềm: đục dần từ Params.w (tâm) lên 1 (viền), liền mạch với phần đục bên ngoài.
    float softness = radius * clamp(_ZimboOccluderParams.y / max(_ZimboOccluderParams.x, 0.001), 0.25, 0.8);
    float t = smoothstep(radius - softness, radius, dist);
    opacity = lerp(saturate(_ZimboOccluderParams.w), 1.0, t);
    return true;
}

// Gọi đầu mọi pass vẽ màu / độ sâu.
void ZimboOccluderClip(float4 positionCS)
{
    float opacity;
    bool inside = ZimboOccluderEval(positionCS, opacity);

    if (_ZimboOccluderGhost < 0.5)
    {
        // Vật 3D: bỏ phần trong vòng (lớp mờ chế độ 1 vẽ thay vào đó).
        if (inside)
            clip(-1.0);
    }
    else if (_ZimboOccluderGhost < 1.5 || _ZimboOccluderGhost > 2.5)
    {
        // Lớp mờ và lượt độ sâu của nó: chỉ giữ phần trong vòng.
        if (!inside)
            clip(-1.0);
    }
}

// Độ đục nhân vào alpha đầu ra (chỉ có tác dụng ở chế độ 1, 2: Material hòa trộn alpha).
half ZimboOccluderAlpha(float4 positionCS)
{
    if (_ZimboOccluderGhost < 0.5)
        return 1.0;

    float opacity;
    ZimboOccluderEval(positionCS, opacity);
    return opacity;
}

#endif
