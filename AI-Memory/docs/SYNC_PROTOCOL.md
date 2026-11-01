# Quy trình ghi sự kiện và commit — bản vận hành

**Nguồn quy tắc chính thức:** `ai-context:AI_PROJECT_WORKING_RULES.md` §§10A–10C. File này chỉ mô tả API/CLI kỹ thuật của kho lưu trữ, không lặp lại GDD/quy tắc chuyên môn.

1. Adapter có quyền và nguồn hợp lệ tạo phiên một lần; gán `session_id`. Mỗi trao đổi user → assistant có `turn_id` duy nhất.
2. Ghi đúng các event do nền tảng xuất: user message, tool call/result/error, file read/write, attachment binary, sự kiện UI và final AI; **mọi event có cùng `turn_id`**. Thiếu sự kiện phải ghi `capture.gap` cùng turn ID khi có thể.
3. Chỉ sau khi host báo kết thúc phản hồi, ghi `message.completed` của assistant cùng turn ID. Không tự tạo final từ draft trước khi AI thực sự gửi xong.
4. Chạy `commit_turn.py --session <...> --turn-id <...> --approved` khi dữ liệu đã được người dùng cho phép chia sẻ. Tool từ chối thiếu final, sai branch/remote, các lượt trộn, checksum hỏng hoặc mẫu credential.
5. Khi commit thành công tại local, đẩy non-force lên remote `origin`; đối chiếu SHA remote. Push lỗi phải được thông báo **CHƯA ĐỒNG BỘ**. Có thể retry cùng turn ID để push mà không tạo commit mới.
6. Không tạo commit thứ hai chỉ để sửa thông tin của lượt cũ. Nếu có dữ liệu đến muộn/correction, ghi event bổ sung theo lượt hiện tại hoặc quy tắc hồi tố có nguồn riêng; không rewrite commit lịch sử.
7. Không thực hiện bất kỳ write nào lên `main` hoặc `ai-context`; mọi thao tác trong tool này chỉ stage `AI-Memory/` của nhánh bộ nhớ.
8. Chat mới đọc nguồn chính thức trên `ai-context` trước, sau đó tra `indexes/sessions.json` → events liên quan → binary SHA-256.

**Giới hạn:** CLI không tự nghe được ChatGPT chính thức; Codex muốn ghi tự động phải có adapter/callback hoạt động sau final. Không có nguồn, quyền hay adapter thì không tạo commit giả.
