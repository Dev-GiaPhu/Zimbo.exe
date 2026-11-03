# Phản hồi AI chuẩn bị — sau Q283

Nguồn: nội dung do AI soạn trong cuộc trò chuyện hiện tại.
Ngày ghi nhận: 2026-11-03 (Asia/Ho_Chi_Minh).
Trạng thái: message.prepared; CHƯA có nguồn xác nhận message.completed sau khi phát hành. Nội dung hình thức điều khiển tương tác do giao diện hiển thị có thể khác bản văn mô tả dưới đây.

## Nội dung chuẩn bị

**GDD — Q283: ĐÃ CHỐT B.** Mỗi vật XP tồn tại riêng biệt, không tự gộp, kể cả khi rơi gần nhau. Mỗi vật hút dần khi nằm trong phạm vi của Player và chỉ cộng XP lúc chạm Player. XP chưa nhặt được giữ qua Chunk unload và Save/Load của World đó.

Đã cập nhật `ZIMBO_GAME_DESIGN_DOCUMENT.md` trên `ai-context` (commit `b045913efd3e668439968adbeb45eebce16dbf25`) và `ZIMBO_PROJECT_CONTEXT.md` (commit `83311b6d8a0be0bc89c3389f0ce2192d573064a8`). Tin nhắn người dùng đã được lưu riêng ở nhánh bộ nhớ (commit `1b35c5d9547b0cde2f74e6817323f2f41566c7b0`), trạng thái pending; `main` không thay đổi. Chưa có code hoặc kiểm thử Unity cho cơ chế này.

**GDD — Câu 284 — Thời gian tồn tại của XP chưa nhặt**

Các vật XP rơi xuống đất và chưa được Player nhặt sẽ tồn tại trong bao lâu?

A. Không tự biến mất theo thời gian; tồn tại đến khi được nhặt hoặc World kết thúc.
B. Tự biến mất sau một thời gian; thời gian chỉnh được trong Unity Inspector.
C. Có thể bật/tắt cơ chế tự biến mất và chỉnh thời gian trong Unity Inspector.
D. Khác / Chưa quyết định.

Ghi chú thêm (không bắt buộc).
