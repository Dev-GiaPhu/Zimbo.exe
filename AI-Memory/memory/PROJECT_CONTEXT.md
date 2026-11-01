# Ngữ cảnh dự án — Zimbo.exe (bản nạp nhanh, không thay hồ sơ gốc)

**Nguồn đầy đủ:** `ai-context:ZIMBO_PROJECT_CONTEXT.md`, đọc các phần A0, B, C, F và các mục cập nhật mới nhất. **Nguồn định hướng:** `ai-context:ZIMBO_GAME_DESIGN_DOCUMENT.md`.

## Tầm nhìn [GDD đã duyệt ở mức khung]
Zimbo.exe là game sinh tồn Sandbox thế giới mở, người chơi tự ngắm bắn chống Zimbo, nhận XP/chọn thẻ nâng cấp, khám phá, Loot, Crafting, xây HouseCell và sống sót càng lâu càng tốt trước mối nguy tăng theo ngày và Blood Moon. V1 ưu tiên chơi đơn/PC, multiplayer sau V1. Không coi các hệ thống V1 đã code/test chỉ vì được đưa vào GDD.

## Unity/kiến trúc đã có bằng chứng trong hồ sơ
- Unity 6000.0.70f1, URP 17.0.4; game sprite 2.5D trên mặt XZ, Y là cao độ.
- Player WASD, ngắm chuột; Camera Face có min/max pitch X, không phá yaw theo chuột.
- Zimbo NavMeshAgent tìm đường, CharacterController di chuyển; visual billboard.
- AK/Pistol/Shotgun/Bat; projectile, damage Zimbo, Particle impact theo prefab, Bat Wave; cần kiểm file cục bộ mới nhất khi sửa.
- Người dùng đã xác nhận Bat Wave kích hoạt lá bụi; milestone `Complete Bat Wave Attack and Grass Interaction` đã được push lên `main` tại mốc 2026-11-02.
- Không đồng nhất các bản script đã gửi trong chat với file đã commit. Unity runtime/compile chỉ xác nhận khi người dùng thử.

## Thiết kế World mới nhất (đã chốt GDD, chưa xác nhận code)
- World mới: **01/01/2050 lúc 06:00** (thời gian game), lịch ngày/tháng/năm Gregory và năm nhuận thực tế.
- 1 ngày World **15 phút thực**; phân mốc sáng **05:00**, tối **19:00** theo hồ sơ bàn giao (không tự giả định ánh sáng chi tiết đã code).
- Mỗi tháng **một đêm trăng tròn đồng thời Blood Moon**, ngẫu nhiên ngày **14/15/16**, không phải hai sự kiện.
- Kéo dài từ tối đến sáng; cảnh báo môi trường rồi tab nhỏ; tăng spawn liên tục kèm đợt mạnh và buff mọi Zimbo; bình minh giữ Zimbo còn sống, mất buff; đổi MaxHP thì giữ % HP.
- Save/Load và độ ngẫu nhiên chi tiết phải đối chiếu GDD vì một phần chưa chốt.

## Nâng cấp Level (quy tắc thiết kế gần nhất, chưa code/test)
- UI chọn thẻ mở **chủ động**, World **không Pause**; các lượt chưa chọn được tích lũy.
- Mỗi lượt **ba thẻ**, chọn một. Mỗi thẻ có một reroll; kết quả không trùng thẻ cũ hoặc hai thẻ còn lại.
- Bộ thẻ/reroll giữ nguyên qua đóng/mở khi chưa chọn; sau khi chọn, lượt kế tiếp tạo bộ ba mới và reroll mới.
- Trong giao diện đang mở, nếu còn lượt tích lũy thì tự hiện bộ ba lượt tiếp theo; người chơi được đóng bất cứ lúc nào.
- Thẻ hữu hạn đạt MaxLevel bị loại, thẻ vô hạn có thể được nâng tiếp; pool cần đủ lựa chọn/reroll dự phòng.
- **Chưa chốt:** chọn thẻ cuối cùng hết lượt sẽ tự đóng giao diện hay hiện trạng thái hoàn tất, cùng chi tiết UI/Save.

## Quy tắc code
Mọi file C# đổi phải gửi **nguyên file trong chat**, Tooltip Inspector tiếng Việt đầy đủ, chú thích từng khối logic quan trọng; kiểm script liên quan, prefab, Editor, ScriptableObject; không tự ghi gameplay lên GitHub.
