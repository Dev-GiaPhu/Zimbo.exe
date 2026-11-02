# Phản hồi AI chuẩn bị gửi — chốt mô hình tăng cấp thẻ

- Ngày theo ngữ cảnh: 2026-11-02 (không phải timestamp nguồn chính thức)
- Vai trò: assistant; liên kết tin nhắn user đã lưu trong AI-Memory/pending/20261102-gdd-card-scaling-choice-user.md
- Trạng thái: message.prepared, partial; chưa xác nhận final từ host
- Phương pháp: lưu trực tiếp GitHub connector, không dùng host ngoài

## Bản nội dung chuẩn bị

GDD — đã chốt ba nguyên tắc theo ghi chú: Chỉ số phù hợp tăng theo %; các thông số đếm nguyên như thêm tia đạn tăng theo đơn vị cụ thể (ví dụ +1 tia ở mỗi cấp); các thẻ có cơ chế quá mạnh có Max Level=1 nên nhận đúng một lần và không xuất hiện lại. Thẻ cơ chế có nhiều cấp chỉ tăng sức mạnh/thông số cơ chế từ cấp 1, không mở cơ chế khác. Đây là định hướng GDD, chưa chốt danh sách card, tỷ lệ cụ thể hoặc công thức phần trăm. Không có code hoặc kiểm thử Unity mới.

GDD commit: https://github.com/Dev-GiaPhu/Zimbo.exe/commit/20d94426eb5215fa302f18dd24a784bb44bdb9f7
Context commit: https://github.com/Dev-GiaPhu/Zimbo.exe/commit/e2387b1d8a485aff23ae36666ae83eb04bd434b2

**Câu hỏi GDD kế tiếp:** Với loại thẻ tăng chỉ số theo %, phần trăm được tính dựa trên giá trị nào?
A. Dựa trên chỉ số gốc, cộng dồn tuyến tính (100 → 110 → 120 nếu +10% mỗi cấp).
B. Dựa trên giá trị hiện tại, tăng lũy tiến (100 → 110 → 121 nếu +10% mỗi cấp).
C. Tùy từng loại thẻ, có thể dùng gốc hoặc hiện tại.
D. Khác / Chưa quyết định.
Ghi chú thêm: không bắt buộc. Chưa lựa chọn nào được tự áp dụng.

Trạng thái câu trả lời chỉ là message.prepared; không khẳng định ChatGPT đã phát hành bản final hoặc đã ghi sự kiện completed.
