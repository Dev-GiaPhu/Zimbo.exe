# Phản hồi AI chuẩn bị — rút lại bậc khi không còn ứng viên

- Ngày ghi nhận: 2026-11-02; thời điểm phát hành chính xác chưa được nền tảng cung cấp
- Actor: assistant
- Trạng thái: message.prepared, capture_status=partial; chưa xác nhận message.completed
- Liên hệ: AI-Memory/pending/20261102-rarity-exhaustion-renormalize-user.md
- Vị trí: pending, chưa nhập events.jsonl

## Nội dung phản hồi chuẩn bị

**GDD — ĐÃ CHỐT PHƯƠNG ÁN A.** Khi bậc được rút không còn loại nâng cấp hợp lệ, loại bậc đó khỏi lần rút lại và chuẩn hóa trọng số của những bậc còn ứng viên. Ba thẻ không được trùng loại nâng cấp. Ví dụ hết ứng viên bậc Huyền thoại thì bậc còn lại rút theo 60/97, 25/97, 12/97. Tỷ lệ cơ sở 60/25/12/3 không thay đổi.

Đã xác minh GDD và Context trên ai-context tại commit e744418d39c42286ff92ffca2a461f5bbc92c1cd. Tin nhắn user đã ghi trong pending trên nhánh bộ nhớ qua commit 9ca2ff432300c0fb58b84c9e9653076438fefdbb. Không sửa main. Chưa code/test Unity.

**GDD — Khi reroll một vị trí thẻ, bậc độ hiếm có được thay đổi không?**

- A. Rút lại cả bậc độ hiếm lẫn loại nâng cấp, theo xác suất cố định và chuẩn hóa nếu thiếu ứng viên.
- B. Giữ nguyên bậc độ hiếm hiện tại, chỉ rút loại nâng cấp khác cùng bậc; trường hợp hết ứng viên cùng bậc cần chốt riêng.
- C. Khác / Chưa quyết định (cho phép ghi chú tự do).
