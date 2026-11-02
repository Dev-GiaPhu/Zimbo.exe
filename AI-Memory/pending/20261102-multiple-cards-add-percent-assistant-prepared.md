# Bản phản hồi AI dự kiến — cộng % từ nhiều thẻ

- Ngày theo ngữ cảnh: 2026-11-02; không có timestamp gốc
- Actor: assistant; event: message.prepared; capture_status: partial
- User message tham chiếu: AI-Memory/pending/20261102-multiple-cards-add-percent-user.md
- Không có callback message.completed.

## Nội dung chuẩn bị

GDD đã chốt phương án A: khi nhiều thẻ khác loại cùng tăng một stat theo %, cộng tất cả tỷ lệ và tính trên một chỉ số nền; không nhân bonus giữa các loại thẻ. Nền 100, thẻ +10% và thẻ +15% → 125, không thành 126,5. Nếu một loại nâng cấp có nhiều cấp thì tỷ lệ của nó cũng cộng theo cấp. Bonus trang bị không trở thành nền tính %. Các loại thẻ tăng số nguyên hoặc Max Level=1 vẫn theo quy tắc riêng.

GDD commit: https://github.com/Dev-GiaPhu/Zimbo.exe/commit/587f35f4ea297fda22ff7861ec25faf343c94d63
Context commit: https://github.com/Dev-GiaPhu/Zimbo.exe/commit/4578cfe7b70e5b667935c00908e2ea2019eb0212

Chưa có bằng chứng đã triển khai hay kiểm thử Unity. Không sửa main.

Câu hỏi GDD kế tiếp: Với các chỉ số có thể tăng rất lâu nhờ nâng cấp vô hạn, có cần giới hạn hiệu lực tối đa cho từng chỉ số không?
A. Có: cho phép thiết lập trần riêng tùy chỉ số (ví dụ xác suất không vượt 100%).
B. Dùng giới hạn mềm: vẫn tăng, nhưng hiệu quả tăng ngày càng ít.
C. Không đặt trần chung; để tăng tuyến tính theo cấp (vẫn tôn trọng giới hạn kỹ thuật bắt buộc).
D. Khác / Chưa quyết định.
Ô ghi chú tự do không bắt buộc. Chưa lựa chọn nào được chốt trong GDD.
