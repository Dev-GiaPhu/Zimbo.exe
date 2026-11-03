# Q320 — Phản hồi AI chuẩn bị gửi
- Ngày theo ngữ cảnh: 2026-11-04
- Trạng thái: `message.prepared`, `capture_status=partial`. Không có `message.completed`, ID nguồn và thời điểm gửi chính xác.
- Nguyên văn user được lưu ở `AI-Memory/pending/20261104-gdd-q320-user.md`.
- Commit GDD: `a6e62cf5c68f0cb1cf6d2ec5797453b3cdec050f`.
- Commit Context: `2894fb2c5bf568f280245c984205e156f261e1b6`.

## Nội dung phản hồi chuẩn bị
Q320 A: khi nhiều world pickup trong phạm vi, một lần nhấn tương tác chỉ nhặt một pickup gần Player nhất; không yêu cầu ngắm, không nhặt hàng loạt. XP tự hút theo quy tắc riêng và không tham gia lựa chọn. Khi nhặt chồng item, vẫn lấy số lượng Inventory chứa được trong một thao tác. Chưa triển khai/kiểm thử Unity. Mã câu hỏi kế tiếp Q321 về cách cấu hình phạm vi nhặt item; chưa phải quyết định đã trả lời.
