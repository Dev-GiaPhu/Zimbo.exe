# Bản trả lời chuẩn bị phát hành (không xác nhận đã gửi hoàn tất)

- Ngày theo ngữ cảnh: 2026-11-02; không có timestamp nguồn chính xác
- Actor: assistant
- Trạng thái: message.prepared; capture_status: partial
- Liên kết tin nhắn nguồn: AI-Memory/pending/20261102-gdd-stat-base-linear-a-user.md

## Nội dung

**GDD — Đã chốt A: tăng phần trăm theo giá trị gốc.** Mỗi cấp thẻ cộng một tỷ lệ tính trên chỉ số gốc, không nhân lũy tiến trên giá trị hiện tại. Ví dụ gốc 100, một thẻ +10% mỗi cấp sẽ cho cấp 1 = 110, cấp 2 = 120, cấp 3 = 130, cấp 5 = 150, cấp 10 = 200. Công thức minh họa: Base × (1 + Level × rate). Ngoại lệ: một số tác dụng tăng theo số đếm; một số thẻ quá mạnh chỉ nhận một lần. Chưa chốt thế nào là giá trị gốc với trang bị và các nguồn thay đổi khác, cũng chưa chốt mọi mức % của từng loại thẻ.

Thông lệ ngành game không có một cách duy nhất: Vampire Survivors Might cộng dồn tuyến tính 5% mỗi cấp (25% ở cấp 5). Risk of Rain 2 có nhiều item cộng tuyến tính, cũng có item nhân lũy tiến hoặc hiệu quả giảm dần. Do đó không có lý do áp dụng công thức lũy tiến mặc định cho mọi thẻ.

GDD được cập nhật tại commit e021efc3137a91fc96c30d64efbb13654134e72e, hồ sơ bàn giao tại f5fe3adb07939afdbd1ebea7091c67a2e481c809, đều thuộc ai-context. Không sửa main và chưa có kiểm thử Unity.

**Câu hỏi GDD tiếp theo**: Khi có trang bị hoặc hiệu ứng khác làm tăng chỉ số, chỉ số gốc để tính phần trăm thẻ là giá trị nào?
A. Chỉ số nền của nhân vật trước mọi trang bị và hiệu ứng.
B. Chỉ số sau trang bị, nhưng trước các thẻ nâng cấp.
C. Tùy từng loại chỉ số, căn cứ vào đối tượng được nâng cấp.
D. Khác / Chưa quyết định.
Có ghi chú thêm tự do không bắt buộc.

Đây là bản nội dung chuẩn bị lưu trước khi phát hành; không có callback message.completed hoặc bằng chứng bản cuối hiển thị 100% như thế này.
