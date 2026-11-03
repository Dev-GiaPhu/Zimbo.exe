# Phản hồi AI chuẩn bị sau quyết định GDD Q299

Ngày ghi nhận: 04/11/2026.
Vai trò: assistant.
Trạng thái: message.prepared — nội dung đang chuẩn bị, không có xác nhận message.completed hay message_id gốc từ nền tảng.
Nguồn: cuộc trò chuyện GDD Zimbo.exe hiện tại.

## Nội dung dự kiến trả lời
Q299 đã chốt C: vật XP đang được hút sẽ bay càng nhanh khi khoảng cách đến Player càng gần; có các thông số chỉnh trong Unity Inspector, không tự đặt tốc độ hay công thức đường cong khi chưa chốt. Q281: XP chỉ cộng khi chạm Player. Q286: ra ngoài phạm vi thì vật XP dừng tại vị trí hiện tại. Q285: xuyên vật cản. Q282–Q284: dữ liệu XP không mất khi Chunk unload/Save/Load, không gộp, không tự biến mất.

Đã lưu GDD Q299 vào `ai-context` commit `e55f68af63c5697b06afaf4e556fca3476d40406`; Project Context commit `f6f4c264f6177444a0063a6f5b3f4094e7e4b4b9`. Tin nhắn user Q299 được lưu commit `4692bab12194efbb3ee64407791b938f4d6ea4b0`. Đã xác minh GDD đếm đến Q299 và mã mới kế tiếp Q300. `main` vẫn HEAD `d7a6cc427a86f0af32f64de695d58f95f1719730`, chưa code/compile/test Unity.

## Câu hỏi GDD dự kiến — Q300
Thời điểm áp dụng lần tăng XP theo ngày World lần đầu: A. Ngày World đầu tiên dùng XP cơ sở, bắt đầu tăng từ ngày thứ 2; B. Ngày World đầu tiên đã được cộng một lần tăng phần trăm; C. Khác / Chưa quyết định. Đây là vấn đề chưa được duyệt; tùy chọn ghi chú tự do. Không dùng câu trả lời dự kiến làm quyết định.

Lưu ý: File này không phải bằng chứng nội dung giao diện sau khi phát hành hoàn toàn trùng với bản đang chuẩn bị.
