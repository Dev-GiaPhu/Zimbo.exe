# Phản hồi assistant chuẩn bị gửi — Bắn thủ công trong UI nâng cấp Multiplayer

- project_id: `zimbo-exe`
- role: `assistant`
- event_type: `message.prepared` (chưa có callback xác nhận phát hành cuối)
- date_observed: `2026-11-03`
- platform_message_id: `unavailable`
- capture_status: `partial`
- relates_to: `AI-Memory/pending/20261103-gdd-multiplayer-manual-fire-user.md`
- gdd_commit: `d5c33c4cd3919b845c8d2bf29a4603d174b968ba`
- context_commit: `dff4610a0ef3d545a78f88a030fa2bcb8df38407`

## Nội dung phản hồi dự kiến

**Đã chốt GDD — Phương án A.**

Trong Online Multiplayer, khi Player mở bảng chọn thẻ nâng cấp:
- **Khóa bắn thủ công** để thao tác chọn thẻ hoặc Reroll không kích hoạt vũ khí.
- **Tự động bắn vẫn hoạt động** nếu Player sở hữu nâng cấp tương ứng.
- Player vẫn di chuyển được, World và Zimbo không Pause.

Chế độ Single-player V1 vẫn **Pause game khi mở bảng nâng cấp** để Zimbo không tấn công.

Đã cập nhật và xác minh trên GitHub, nhánh `ai-context`:
- GDD: `d5c33c4`
- Project Context: `dff4610`

Chưa thay đổi code Unity hoặc nhánh `main`.

## GDD — Phạm vi Pause khi chọn thẻ trong Single-player

Khi Player mở bảng chọn nâng cấp và game tạm dừng, những hệ thống như đồng hồ World, tiến độ Crafting và đạn đang bay nên xử lý thế nào?

A. Dừng toàn bộ thời gian gameplay: đồng hồ World, Zimbo, đạn đang bay, tiến độ Crafting; UI chọn thẻ vẫn hoạt động.
B. Dừng chiến đấu (Zimbo và đạn), nhưng đồng hồ World và Crafting vẫn tiếp tục.
C. Chỉ ngăn Zimbo tấn công Player; các hệ thống còn lại tiếp tục theo cơ chế riêng.
D. Khác / Chưa quyết định.

Ô ghi chú thêm không bắt buộc. Đáp án mới chưa chốt cho đến khi người dùng lựa chọn.
