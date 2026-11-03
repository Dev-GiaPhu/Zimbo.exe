# Tin nhắn người dùng — Xóa Save World khi hết hạn hồi sinh bằng tiền

- project_id: `zimbo-exe`
- role: `user`
- event_type: `message.created`
- source: `chatgpt-visible-current-conversation`
- author: `unattributed` (chưa xác thực owner/member)
- date_observed: `2026-11-03` (chưa có timestamp gửi gốc)
- platform_message_id: `unavailable`
- capture_status: `partial` (lưu tin nhắn riêng, chưa ghép chuỗi events.jsonl)
- branch: `feature/ai-project-memory`

## Nguyên văn

GDD — Xử lý Save World cũ khi hết 5 giây hồi sinh: A. Xóa Save của World vừa kết thúc, chỉ giữ World mới; không thể tải lại lượt chơi đã kết thúc.
