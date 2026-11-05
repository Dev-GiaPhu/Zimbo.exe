# Phản hồi AI chuẩn bị — Q394

- Ngày ghi nhận: 2026-11-06 (không có timestamp phát hành chính xác).
- Vai trò: assistant.
- Trạng thái: message.prepared; KHÔNG xác nhận message.completed hoặc nội dung final chính xác từ host.
- Tin người dùng: "GDD — Q394 — Di chuyển vật phẩm đang ăn/uống trong Inventory: A. Tiếp tục ăn/uống, trừ vật phẩm khi hoàn tất".
- Dữ liệu nguồn: ai-context commit 35cd219110acab3ba692475dca85a53eaf65fcc6, cập nhật GDD và Project Context.
- User message đã ghi: feature/ai-project-memory commit e56a842e9a158e32e97093994d55570686ff7fbf.
- Không sửa main.

## Phản hồi dự kiến

Chốt Q394 A: kéo Stack thức ăn/nước uống đang dùng sang vị trí Inventory khác không hủy lượt; khi thành công tiêu hao đúng một item ở vị trí mới. Thay ô Hotbar đang chọn vẫn hủy theo Q393. Đã đồng bộ GDD và Context, trạng thái design only.

Tiếp tục hỏi GDD Q395 — xử lý nếu thả Stack vật phẩm đang được ăn/uống ra World trước khi hoàn tất:
A. Cho thả và hủy lượt ăn/uống ngay, không tiêu hao thêm.
B. Không cho thả Stack đang sử dụng cho đến khi ăn/uống kết thúc.
C. Cho thả, vẫn tiếp tục lượt sử dụng và tiêu hao item đúng nguồn khi hoàn tất.
D. Khác / Chưa quyết định.
Có ghi chú tùy chọn; chưa có câu trả lời Q395.
