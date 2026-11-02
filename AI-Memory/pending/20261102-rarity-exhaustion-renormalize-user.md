# Tin nhắn người dùng — xử lý bậc thẻ hết ứng viên hợp lệ

- Ngày ghi nhận: 2026-11-02; không có thời điểm gửi gốc từ nền tảng
- Actor: user, chưa gán owner/member theo tin nhắn
- Trạng thái: message.created; capture_status=partial; thiếu message_id/conversation_id gốc
- Lưu ở vùng pending cho đến khi hợp nhất Archive v2

## Nguyên văn tin nhắn

GDD — Xử lý bậc độ hiếm hết thẻ hợp lệ: A. Rút lại trong các bậc còn thẻ hợp lệ, theo trọng số xác suất được chuẩn hóa
