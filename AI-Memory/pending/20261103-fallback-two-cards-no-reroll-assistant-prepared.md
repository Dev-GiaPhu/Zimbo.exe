# Bản phản hồi AI chuẩn bị — hai thẻ dự phòng khi pool đã cạn

- Ngày theo ngữ cảnh: 2026-11-03 (không có timestamp gốc)
- Vai trò: assistant
- Trạng thái: message.prepared, capture_status: partial, chưa có callback final/completed
- Tin nhắn user liên quan: AI-Memory/pending/20261103-fallback-two-cards-no-reroll-user.md

## Nội dung dự kiến

Đã chốt GDD phương án A: khi pool nâng cấp còn 0 loại hợp lệ, chỉ có 2 thẻ dự phòng Hồi máu và Nhận ít tiền game, Player chọn 1, không có reroll và không cần thẻ thứ ba. Đây là ngoại lệ với quy tắc thông thường 3 lựa chọn khác nhau và 1 ứng viên reroll. Chỉ áp dụng khi đã cạn nâng cấp, không tự thay quy tắc khi còn 1–2 loại hợp lệ. Các nâng cấp trước đây vô hạn đã có Max Level 50; các loại hữu hạn khác giữ Max Level riêng.

Thông số HP được hồi, lượng tiền và hệ thống tiền tệ V1 vẫn chưa chốt. Không tự triển khai tiền game hoặc code Unity.

GDD: https://github.com/Dev-GiaPhu/Zimbo.exe/commit/4639e8db606f3614c24fe8a39af70e4419075e4e
Context: https://github.com/Dev-GiaPhu/Zimbo.exe/commit/17f5cceb122be64f8fbba4a92d60545c0fb52822
Không chỉnh main, chưa code/test Unity.

Câu hỏi GDD kế tiếp: Khi vẫn còn 1 hoặc 2 loại nâng cấp hợp lệ thì hiển thị thế nào?
A. Bổ sung thẻ Hồi máu/Nhận tiền vào chỗ trống để đủ 3 loại khác nhau; quy tắc reroll trong trường hợp thiếu pool cần chốt sau.
B. Chỉ hiển thị các thẻ nâng cấp còn hợp lệ (1 hoặc 2), không lấp bằng thẻ thưởng.
C. Chuyển sang 2 thẻ thưởng Hồi máu/Nhận tiền ngay khi pool nâng cấp có ít hơn 3 loại hợp lệ.
D. Khác / Chưa quyết định.
Có ghi chú bổ sung tùy ý, chưa mặc định chọn phương án nào.
