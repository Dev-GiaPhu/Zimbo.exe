# Phản hồi AI chuẩn bị sau GDD Q300

Ngày ghi nhận: 04/11/2026.
Vai trò: assistant.
Trạng thái: message.prepared — mới là nội dung dự kiến, không có xác nhận message.completed hoặc message_id gốc từ nền tảng.
Nguồn: cuộc trò chuyện GDD Zimbo.exe hiện tại.

Q300 A đã chốt: Ngày World đầu tiên dùng XP cơ sở riêng theo từng loại Zimbo; khi chuyển sang ngày thứ hai mới áp dụng tỷ lệ % tăng XP chung. Các ngày sau tăng lũy tiến trên XP ngày trước, làm tròn lên. Mô tả công thức X_i(1)=B_i; X_i(d+1)=ceil(X_i(d)*(1+r/100)), d>=1. Không chốt giá trị XP cơ sở hoặc tỷ lệ tăng cụ thể.

Đã cập nhật GDD Q300 tại commit 3adcc2793036b95d9bd930f50c5a3521be78e530.
Đã cập nhật Project Context tại commit d356d6c3ae91c551656648182ec230877e4f1eb0.
Đã lưu tin nhắn người dùng Q300 tại commit 41ec0d9d0da19f6206b78ae55db931c3b734fd2f.
Đã đối chiếu Q300 và chỉ mục Q301, main HEAD không thay đổi (d7a6cc427a86f0af32f64de695d58f95f1719730). Chỉ GDD, chưa code/compile/test Unity.

Câu hỏi GDD tiếp theo dự kiến Q301: Cách hiển thị Level và tiến độ XP trên HUD tối giản.
A. Luôn hiển thị Level và thanh tiến độ XP.
B. Luôn hiển thị Level, thanh XP chỉ xuất hiện tạm thời khi nhận XP/lên Level.
C. Không hiển thị thường trực Level/XP; xem trong menu, còn biểu tượng lượt nâng cấp chờ theo Q228 vẫn giữ.
D. Khác / Chưa quyết định.
Có ghi chú tự do tùy chọn. Chưa có quyết định Q301. Định hướng HUD tối giản §182, không xóa các hệ thống XP đã chốt.

Ghi chú: Đây không phải bản sao được xác nhận của phản hồi cuối từ nền tảng.
