# GDD Q316 — Tin nhắn người dùng đầu tiên (đã bị đính chính)

- Nguồn: nội dung user hiển thị trong cuộc trò chuyện hiện tại
- Bổ sung sau do cuộc hội thoại bị ngắt khi truy xuất dữ liệu; không phải capture thời điểm gửi
- Trạng thái: `message.created`, `capture_status=partial`; không có timestamp/ID gốc
- **KHÔNG CÒN HIỆU LỰC** do lựa chọn B + 60 giây ở tin nhắn Q316 kế tiếp
- Không tự xác minh vai trò owner/member

## Nguyên văn

GDD — Q316 — Thời gian tồn tại của tiền rơi chưa nhặt: A. Không tự mất, tồn tại đến khi nhặt hoặc World kết thúc
