# Phản hồi AI chuẩn bị sau quyết định GDD Q306

Ngày ghi nhận: 04/11/2026.
Vai trò: assistant.
Trạng thái: message.prepared — chưa có xác nhận message.completed hay message ID gốc từ nền tảng.
Nguồn: cuộc trò chuyện hiện tại về GDD Zimbo.exe.

## Quyết định Q306
Q306 B: Khi thanh XP tạm trên HUD xuất hiện, hiển thị XP Player đang tích lũy hướng tới Level tiếp theo / ngưỡng XP cần đạt để lên Level tiếp theo; ví dụ minh họa 150 / 300 XP. XP vật rơi không tính khi chưa chạm Player (Q281). Khi XP đủ vượt nhiều Level, cập nhật thanh/số theo Level cuối cùng sau khi lên tất cả các Level đủ điều kiện và dùng XP dư (Q293). Giữ Q301 thanh XP tạm Level thường trực, Q305 làm mới thời gian hiển thị sau mỗi lần nhận XP hoặc lên Level.

## Kết quả kiểm chứng GitHub
Tin nhắn user Q306 đã lưu: `1e3a216c750ef25d1fb5ff159ed9346c20032fe2` ở `feature/ai-project-memory`.
GDD Q306 commit `087ff5e76e892943c4e181535266e69b87b33fc5`.
Project Context Q306 commit `905cb4b6a780f2517842460c0dd48cf54a51aca8`.
Đã xác minh GDD có Q306, chỉ mục Q306, tổng 118 mục Q189–Q306, mã câu mới kế tiếp Q307; Context có mục Q306. `main` HEAD vẫn `d7a6cc427a86f0af32f64de695d58f95f1719730`.
Chỉ thiết kế, chưa code/compile/test Unity.

## Câu hỏi GDD tiếp theo dự kiến Q307
Q307 — Có hiển thị mini-map trên HUD Game V1 hay không?
A. Có mini-map luôn hiển thị trên HUD khi chơi.
B. Không có mini-map thường trực trên HUD; không tự quyết về bản đồ ở menu.
C. Có mini-map trên HUD nhưng Player được bật/tắt riêng mini-map khi cần.
D. Khác / Chưa quyết định.
Ghi chú tùy chọn. GDD §182 đã để việc có mini-map trên HUD là chưa chốt. Không giả định World đã có hệ thống bản đồ, và câu hỏi mới chưa có đáp án.

File này là bản chuẩn bị, không phải xác nhận nội dung UI cuối được phát hành hoàn toàn giống dự thảo.
