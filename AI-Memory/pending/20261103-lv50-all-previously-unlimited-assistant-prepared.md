# Assistant prepared message — GDD Lv50
Ngày ngữ cảnh 2026-11-03. Event: message.prepared; capture_status: partial; không có callback final.
User source: AI-Memory/pending/20261103-lv50-all-previously-unlimited-user.md.

## Nội dung phản hồi dự kiến

Đã chốt GDD phương án A: **mọi loại thẻ từng có cấp vô hạn nay có Max Level 50**. Khi còn dưới 50, chọn lại tăng cấp thẻ đang có; đạt 50 thì bị loại khỏi pool và reroll. Những loại trước đây đã có Max Level hữu hạn riêng vẫn giữ giới hạn ấy, kể cả loại một cấp. Không áp giới hạn mềm hoặc giảm hiệu quả phần trăm theo cấp; cộng phần trăm tuyến tính trên chỉ số nền. Lv50 là cấp thẻ, không phải cấp Player.

GDD commit: 7627a29df1ef1298ab4e66be0e1cacd69669462e trên ai-context.
Context commit: 284034de71b08d67672dbca3ebed3c75315f6915 trên ai-context.

Đề xuất cũ về thẻ hồi máu và thẻ nhận ít tiền khi hết nâng cấp được giữ, nhưng chưa quyết định UI, số thẻ, reroll, cách xử lý pool ít ứng viên và tiền tệ V1. Không sửa main, không code/test Unity.

Câu hỏi mới về trường hợp hết nâng cấp: 
A. Hiển thị đúng 2 thẻ hồi máu/tiền; ngoại lệ không có reroll.
B. Vẫn 3 ô bằng cách cho một loại thưởng lặp lại; ngoại lệ không trùng cần xét lại.
C. Bổ sung ít nhất 2 loại thưởng dự phòng khác để duy trì 3 thẻ khác nhau + 1 loại reroll.
D. Khác / Chưa quyết định.

Ghi chú tự do không bắt buộc. Chưa có quyết định mới cho các phương án này.
