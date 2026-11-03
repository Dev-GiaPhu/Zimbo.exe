# Phản hồi AI chuẩn bị sau Q292

Nguồn: nội dung phản hồi AI được soạn trong cuộc trò chuyện hiện tại. Ngày: 04/11/2026. Trạng thái: message.prepared; không có xác nhận message.completed sau phát hành, không có ID thông điệp gốc. Giao diện chọn nhanh có thể không tương đương hoàn toàn bản mô tả bằng văn bản.

Q292 đã chốt A: mỗi Zimbo chết rơi đúng một vật XP, vật mang toàn bộ XP đã tính cho loại Zimbo và ngày World lúc chết. Vật XP tồn tại riêng, không gộp, không tự mất theo thời gian, có thể hút qua vật cản, được lưu/khôi phục qua Chunk unload/Save/Load cùng World. Quy tắc cộng XP khi chạm không đổi.

Đã cập nhật GDD commit c5e0087a3ea14945d3a34e388298368501182a3d, Context commit 6a6dc8ce46560072c1231c0f602a1e3fc2660783, bản ghi nguyên văn user Q292 commit f40b0153a35ae8edd095d044dbedff475ceeed1f. Nhánh main không thay đổi. Chưa code/test Unity.

Câu mới được hỏi tiếp dự kiến: GDD Q293 — Xử lý khi một vật XP có lượng XP đủ vượt nhiều ngưỡng Level. A: lên liên tiếp tất cả Level đủ XP, cộng lượt nâng cấp đang chờ tương ứng và giữ phần XP dư. B: chỉ xử lý một Level ngay lúc nhặt, bảo toàn XP dư để giải quyết các Level kế tiếp sau, không mất XP. D: Khác / Chưa quyết định. Có ô ghi chú thêm. Q293 chưa có lựa chọn của user.
