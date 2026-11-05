capture_status: message.prepared
source: assistant draft prepared before final
date_local: 2026-11-06
context: GDD Q412 Knockback interruption

Nội dung phản hồi dự kiến:
- Q412 A đã chốt: bất kỳ Knockback hợp lệ đã áp dụng cho Zimbo đang tấn công thì hủy đòn, không cần ngưỡng lực tối thiểu/riêng Inspector. Hủy cả damage pending; không tự đồng nhất mọi cú trúng đạn với Knockback.
- Q411: damage thông thường không tự ngắt, Stun vẫn ngắt, chết theo trạng thái chết.
- Đã ghi GDD ai-context commit 791de9c1c11ac44151acaf5a89feed152a1942ee; Context ai-context commit 8efdcc7bac5925a74332597c2c7f2b39a2bb793a; tin người dùng Q412 nguyên văn được lưu AI-Memory/pending/20261106-q412-user.md commit b780f83f81a6913f69c4122fa68b9c8403c82894.
- Chưa code/test Unity, không thay đổi main.
- Câu tiếp theo Q413: rìu Zombie_Axe ném gây damage bằng cách nào? A va chạm với Player khi đang bay; B vùng va chạm khi rìu tiếp đất; C cả va chạm trên đường bay và vùng tiếp đất (không mặc định hai lần damage); D khác/chưa quyết định. Có ghi chú tự do.

LƯU Ý: Đây là bản message.prepared trước final, không phải bản message.completed được nền tảng xác nhận.