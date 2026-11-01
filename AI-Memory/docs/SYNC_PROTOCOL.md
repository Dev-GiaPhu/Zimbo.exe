# Quy trình lưu và đồng bộ (phạm vi nhánh thử nghiệm)

## Trước phiên
1. Xác định dự án, tài khoản, quyền đọc GitHub và quyền ghi.
2. Xác định HEAD mỗi nhánh, đọc nguồn thiết kế trên `ai-context` và bộ nhớ trên `feature/ai-project-memory`.
3. Trước sửa code, lấy code Unity local mới nhất; không khẳng định GH đã cập nhật.

## Trong phiên
- Phân loại: yêu cầu người dùng, ý tưởng, quyết định đã chốt, code gửi, code đã áp dụng, kiểm thử thành công/thất bại, tài nguyên.
- Chỉ lưu những gì được phép chia sẻ; tránh mật khẩu, token, hội thoại riêng tư của thành viên.
- Không tự lưu chain-of-thought, nội dung nội bộ hay transcript không truy cập được.
- Với tài nguyên lớn, lưu tham chiếu SHA/path thay vì nhân bản vào kho.

## Cuối phiên — khi được yêu cầu/cho phép lưu
1. Tạo `conversations/YYYY/MM/DD/<session-id>/summary.md` theo mẫu.
2. Tạo `metadata.json` với thời điểm ISO-8601, source, author, trạng thái.
3. Transcript `messages.jsonl` chỉ khi nội dung có thật, quyền chia sẻ và được đồng ý; không dựng transcript từ tóm tắt.
4. Cập nhật `memory/STATUS.md`, `DECISIONS.md`, `TASKS.md`, `OPEN_QUESTIONS.md` **chỉ phần bị ảnh hưởng và chỉ khi có nguồn**.
5. Kiểm tra branch đầu/cuối và diff — không sửa GDD/Context trên `ai-context`, `main`, code hoặc asset ngoài phạm vi được giao trong phiên thử nghiệm này.
6. Commit/push nhánh được cấp quyền; xác nhận SHA sau push trước khi báo “đã đồng bộ”.

## Đặc biệt: GDD
- GDD sống và Context chính thức vẫn nằm trên `ai-context`.
- Một quyết định game mới được xác nhận trong chat nhưng **chỉ ghi ở bộ nhớ thử nghiệm** không có nghĩa GDD đã được đồng bộ. Gắn trạng thái **[CHỜ ĐỒNG BỘ GDD]**.
- Muốn sửa `ai-context` ở lượt khác phải tuân quyền và yêu cầu cụ thể của chủ dự án, sau đó đọc HEAD mới trước ghi.
- Nếu không có quyền ghi, trả file/nội dung để chủ dự án tự duyệt.

## Đồng thời nhiều AI
Mỗi phiên là thư mục ID duy nhất; tránh sửa đồng thời cùng một summary. Cập nhật index/decision cần pull/rebase hoặc đề xuất PR, xử lý xung đột theo quyết định chủ dự án; không force-push.

## Bàn giao và thu hồi quyền
Chia sẻ file `handoffs/TEAM_HANDOFF.md` nhưng cấp quyền thật bằng GitHub repository permissions. Thu hồi quyền ở GitHub; file handoff cũ không cấp quyền.
