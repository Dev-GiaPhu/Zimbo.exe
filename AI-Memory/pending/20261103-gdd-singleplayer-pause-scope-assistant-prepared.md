# Phản hồi assistant chuẩn bị — Chốt Pause Single-player và câu hỏi GDD tiếp theo

- project_id: `zimbo-exe`
- role: `assistant`
- event_type: `message.prepared` (chưa có callback xác minh final)
- date_observed: `2026-11-03`
- platform_message_id: `unavailable`
- capture_status: `partial`
- relates_to: `AI-Memory/pending/20261103-gdd-singleplayer-pause-scope-user.md`
- gdd_commit: `d063c8bdbc5953ea8e72f0971d2ac0b2a683c3b9`
- context_commit: `185c8b159525eec504e9edef49755112bcdd6cd5`

## Nội dung đã phát hành và chuẩn bị phát hành

**Đã chốt GDD — Phương án A: Pause toàn bộ gameplay trong Single-player.**

Khi Player chủ động mở bảng chọn thẻ nâng cấp:
- Đồng hồ World: Dừng thời gian ngày/đêm.
- Zimbo: Dừng di chuyển và tấn công.
- Đạn đang bay: Tạm dừng chuyển động.
- Crafting: Tạm dừng tiến độ chế tạo, không mất tiến trình.
- UI nâng cấp: Vẫn xem thẻ, chọn thẻ, Reroll và đóng bảng bình thường.

Nếu còn lượt nâng cấp và UI tự chuyển sang bộ ba thẻ tiếp theo, game tiếp tục Pause. Khi bảng đóng, gameplay tiếp tục.

### Đã lưu trên GitHub

Nhánh `ai-context`:
- GDD: `d063c8b`
- Project Context: `185c8b1`

Không sửa `main`, chưa triển khai hoặc kiểm thử trong Unity.

### Câu hỏi GDD tiếp theo — Thẻ Hồi máu khi Player đầy HP

Thẻ Hồi máu và Nhận tiền đều thuộc chung pool bình thường, với những phiên bản hiệu ứng khác nhau theo độ hiếm. **Khi Player đang đầy HP, thẻ chỉ hồi máu nên được xử lý thế nào?**

A. Vẫn có thể xuất hiện và được chọn; phần hồi HP vượt MaxHP không có tác dụng. Nếu phiên bản kèm hiệu ứng khác, hiệu ứng đó vẫn có tác dụng.
B. Ẩn các phiên bản chỉ hồi máu khỏi pool khi HP đầy; phiên bản có hiệu ứng khác ngoài hồi HP vẫn đủ điều kiện theo luật thẻ chung.
C. Khác / Chưa quyết định.

Ghi chú thêm có thể để trống. Chưa có phương án nào cho câu hỏi tiếp theo được chốt.
