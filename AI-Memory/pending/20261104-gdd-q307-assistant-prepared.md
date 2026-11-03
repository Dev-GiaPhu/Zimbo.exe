# GDD Q307 — Phản hồi AI chuẩn bị gửi (04/11/2026)

- Nguồn: nội dung phản hồi AI được chuẩn bị trong lượt ChatGPT đang xử lý Q307
- Trạng thái: `message.prepared`; `capture_status=partial`
- Chưa có callback của nền tảng xác nhận toàn bộ nội dung assistant cuối cùng đã phát hành; không gán `message.completed`
- Thời gian gửi thực, ID message và turn: không được nền tảng cung cấp
- Tham chiếu tin nhắn user: `AI-Memory/pending/20261104-gdd-q307-user.md`
- Commit chính thức GDD: `ecd1572e400b748519f824c1ce8e261e9ef6ef78`
- Commit hồ sơ Context: `55c5bb994f468410d3e8ebc54e1fbe89ce0585c1`
- Dữ liệu giao diện cuối và các phần phát sinh từ nền tảng không được adapter xác nhận; không coi ghi chú này là transcript hoàn chỉnh.

## Nội dung chuẩn bị trả lời

Đã ghi nhận Q307 — A: Khi Player cầm súng, HUD luôn hiển thị số đạn hiện tại / sức chứa băng, không yêu cầu hiện tên hoặc biểu tượng vũ khí thường trực. GDD và Context trên nhánh ai-context đã được cập nhật, chỉ mục chuyển sang Q308; Unity chưa code/test HUD này. Tin nhắn user Q307 đã được lưu riêng trên nhánh feature/ai-project-memory.

Câu GDD Q308 — Hiển thị giờ World trên HUD: lựa chọn A luôn hiện HH:MM cùng ngày/tháng; B chỉ xem giờ qua giao diện khi mở; C không hiện giờ, chỉ ngày/tháng; D khác/chưa quyết định. Cho phép ghi chú thêm. Đây là câu hỏi chưa được trả lời và chưa phải quyết định chốt.
