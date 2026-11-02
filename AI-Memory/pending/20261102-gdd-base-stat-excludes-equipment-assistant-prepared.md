# Phản hồi AI chuẩn bị — GDD cơ sở tính phần trăm

- Ngày ngữ cảnh: 2026-11-02, không phải timestamp host
- Actor: assistant; event: message.prepared; capture_status: partial
- Liên kết tin nhắn user: AI-Memory/pending/20261102-gdd-base-stat-excludes-equipment-user.md
- Bản nháp dưới dạng Markdown; không tuyên bố có callback message.completed

## Nội dung trả lời dự kiến

**Đã chốt GDD phương án A: bonus % của thẻ tính trên chỉ số nền, không bao gồm phần bonus trang bị.** Tiếp tục tăng phần trăm tuyến tính trên nền; không lũy tiến qua mỗi cấp. Với ví dụ HP nền 100, đồ giả định +20 HP và thẻ +10% MaxHP mỗi cấp, các mức tổng HP khi thẻ cấp 0/1/2/3 lần lượt là 120/130/140/150. Đồ cộng HP chỉ là ví dụ, không chứng tỏ game có món đó.

GDD được cập nhật tại https://github.com/Dev-GiaPhu/Zimbo.exe/commit/52afe105d82d41dfc84322f9813ad2b6f5d7b4ec ; Context tại https://github.com/Dev-GiaPhu/Zimbo.exe/commit/baa695d73055331b23dbc57d7258aed19daea33c . Không sửa main, chưa có kiểm thử Unity.

**Câu hỏi GDD tiếp theo**: Nếu có hai thẻ nâng cấp khác loại cùng tăng một chỉ số, các phần bonus của chúng kết hợp thế nào?

A. Cộng các phần trăm lên cùng chỉ số nền (ví dụ +10% và +15% trở thành +25% so với nền).
B. Mỗi nguồn tính phần trăm trên chỉ số sau nguồn trước (nhân hiệu quả giữa các thẻ).
C. Chọn một bonus mạnh nhất cho chỉ số đó; các bonus còn lại không cộng thêm.
D. Khác / Chưa quyết định.

Có ô ghi chú tự do. Không tự chốt phương án nào trước khi người dùng trả lời.
