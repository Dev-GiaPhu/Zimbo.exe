capture_status: message.prepared
source: assistant draft prepared before final
date_local: 2026-11-06
context: GDD Q403 Zombie_Axe

Nội dung phản hồi dự kiến:
- Xác nhận Q403 A + ghi chú người dùng: Zombie_Axe bắt đầu cầm rìu, ném khi đủ gần Player, rìu rơi trong World, sang trạng thái No-Axe và đánh thường.
- Inspector có công tắc chủ động quay lại nhặt rìu: bật thì tìm đường đến rìu, tắt thì không chủ động tìm và vẫn tấn công Player; dù tắt nếu vô tình chạm rìu thì nhặt.
- Nhặt lại xong trở về trạng thái có rìu, rút lui đến khoảng cách an toàn rồi chờ trước lần ném kế tiếp.
- Đã cập nhật GDD ai-context commit 8770e33086b275068b7b22c0301baa8a3ede2c1a và Context commit 44e02243a64a987ac644e763951c5f3fda052f84; main không thay đổi; đây mới chỉ là GDD, chưa code/test Unity.
- Câu hỏi tiếp theo Q404: khi bật chủ động nhặt rìu, trong lúc tìm rìu mà Player áp sát, Zombie_Axe nên ưu tiên tấn công thường hay tiếp tục đi nhặt? A. Tạm đánh khi Player vào tầm rồi tiếp tục nhặt; B. Ưu tiên nhặt, không chủ động đánh trong quá trình nhặt; C. Cho chọn giữa A/B trong Inspector; D. Khác/Chưa quyết định. Có Ghi chú thêm tùy chọn.

LƯU Ý: Đây là bản trả lời đã chuẩn bị, không được xem là message.completed hoặc bản transcript cuối do nền tảng xác nhận.