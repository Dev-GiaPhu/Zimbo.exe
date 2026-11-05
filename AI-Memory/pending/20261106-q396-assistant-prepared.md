# Phản hồi AI chuẩn bị — Q396

- Ngày ghi: 2026-11-06; không có timestamp final do nền tảng cung cấp.
- Vai trò: assistant.
- Trạng thái: message.prepared (không giả định message.completed hoặc chụp được nội dung final nguyên văn).
- User Q396: được ghi trong nhánh memory commit a880a78923221995df2f01bfa31a3492831ed2b7.
- User Q395: bổ sung muộn commit f480b1c34948c5ac7b802402a4135b2ef11571e7 sau lần ghi trước bị chặn.
- GDD/Project Context: commit 0a27f7f2eb7bc6b493c0e6cb866cb0ead78eda9e trên ai-context.
- Không thay đổi main.

## Nội dung phản hồi dự kiến

Q396 D + ghi chú đã chốt thành quy tắc tổng quát: các thao tác quản lý Inventory như kéo thả, chia/gộp/chuyển Stack hoặc thả ra World không hủy ăn/uống nếu Player còn ít nhất một vật phẩm **cùng loại** trong túi; khi hoàn tất tiêu hao đúng một item cùng loại còn trong túi và hồi chỉ số. Nếu không còn bất kỳ item cùng loại nào trong túi trước khi hoàn tất, lượt sử dụng hủy ngay, không hồi chỉ số/không tiêu hao thêm. GDD Q394–Q395 được đính chính theo ghi chú Q396; Q393 chọn lại ô Hotbar vẫn hủy. Không hỏi thêm các trường hợp vi mô hoặc tự phát Q397; chờ vấn đề thiết kế có ý nghĩa mới. Đã đồng bộ vào GitHub ai-context, chưa triển khai/test Unity.
