# Phản hồi AI chuẩn bị sau quyết định GDD Q304

Ngày ghi nhận: 04/11/2026.
Vai trò: assistant.
Trạng thái: message.prepared — bản dự thảo trước khi phát hành, chưa có xác nhận message.completed hay message ID gốc từ nền tảng.
Nguồn: cuộc trò chuyện Zimbo.exe về GDD.

## Quyết định
Q304 C: HUD không hiển thị thường trực biểu tượng hoặc tên vũ khí đang trang bị; thông tin vũ khí được xem trong Inventory. Chỉ áp dụng cho biểu tượng/tên vũ khí đang trang bị, không suy diễn tự động về tâm ngắm, số đạn, hotbar hoặc các thông báo khác. Giữ §182 HUD tối giản, Q301 Level luôn hiện/thanh XP chỉ hiện tạm, Q302 thanh HP và số HP luôn hiện, Q303 hai thanh đói/khát không số, Q228 biểu tượng lượt nâng cấp đang chờ.

## Kết quả thực hiện
User Q304 đã lưu ở nhánh `feature/ai-project-memory`, commit `e30e0c62f36c9cbcea8ab56e468a58e555cd0025`.
GDD Q304 đã lưu commit `253c409875be7e9626714796db721e4edf47f3c9`.
Project Context Q304 đã lưu commit `9d597735328c35bf727b2e9438cca2003e8c9c58`.
Đã kiểm tra GDD có Q304, tổng 116 mục bổ sung Q189–Q304, câu kế tiếp Q305; Context có mục Q304. `main` vẫn HEAD `d7a6cc427a86f0af32f64de695d58f95f1719730`. Chỉ tài liệu thiết kế, chưa triển khai/compile/test Unity.

## Câu hỏi dự kiến Q305
GDD — Q305 — Thời gian thanh XP tạm hiện trên HUD khi Player nhận XP hoặc lên Level.
A. Hiện trong thời lượng cấu hình Inspector tính từ sự kiện nhận XP/lên Level gần nhất; khi có sự kiện mới thì làm mới thời gian.
B. Hiện trong thời lượng cấu hình Inspector tính từ lần đầu xuất hiện; các lần nhận XP tiếp theo vẫn cập nhật nội dung nhưng không đặt lại thời gian.
C. Chỉ hiện trong lúc cập nhật tăng XP và ẩn ngay sau khi kết thúc hiệu ứng hiển thị.
D. Khác / Chưa quyết định.
Cho phép ghi chú tự do. Chưa có quyết định Q305.

File này là phản hồi chuẩn bị, không chứng minh nội dung UI cuối được nền tảng phát hành đúng toàn bộ.
