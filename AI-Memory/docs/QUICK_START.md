# Hướng dẫn sử dụng nhanh — Zimbo.exe

## A. Chủ dự án / thành viên dùng ChatGPT
1. Được chủ repo mời vào `Dev-GiaPhu/Zimbo.exe` (private).
2. Bật/kết nối GitHub trong ChatGPT nếu tài khoản hỗ trợ, cho phép truy cập repo.
3. Gửi nội dung **`AI-Memory/handoffs/ZIMBO_NEW_CHAT_PROMPT.md`** vào chat mới.
4. ChatGPT phải đọc lần lượt **GDD/Context/Rules trên `ai-context`** và **`AI-Memory/MEMORY_INDEX.md` trên `feature/ai-project-memory`**.
5. Nếu ChatGPT không có quyền GitHub, gửi các file liên quan trực tiếp. **File bàn giao tự nó không mở kết nối**, không có auto-write chỉ nhờ prompt.
6. Sau phiên, nhờ AI xuất `summary.md`, `metadata.json` hoặc nội dung cần đồng bộ; người có quyền ghi mới commit lên nhánh được phép.

## B. Codex
1. Clone repo với quyền hợp lệ; `git fetch origin`.
2. Đọc `AGENTS.md`, ba tài liệu trên `ai-context` và kho `AI-Memory/` trên `feature/ai-project-memory`.
3. Làm việc code Unity theo nhánh/điều kiện được chủ dự án cho phép. **Không tự commit gameplay** chỉ vì có bộ nhớ.
4. Khi được phép ghi phiên: switch `feature/ai-project-memory`, dùng `python3 AI-Memory/tools/memory_session.py new --source codex --title "..."`, điền summary rồi commit/push nhánh đó. Kiểm tra không có thay đổi code Unity kèm theo.

## C. Lưu một phiên mà không cần tool tự động
Sao chép `AI-Memory/templates/SESSION_SUMMARY.md` và `SESSION_METADATA.json` vào `AI-Memory/conversations/YYYY/MM/DD/<session-id>/`, điền thông tin thật; `messages.jsonl` và attachments chỉ khi được phép.

## D. Xác minh
Chạy `python3 AI-Memory/tools/validate_memory.py` trước commit. Nếu repo/branch không có, trả lỗi rõ, không tự đổi nhánh chính.

## Quan trọng
**ChatGPT và Codex không tự nhớ mọi thứ chỉ nhờ GitHub.** Đọc được hay ghi được phụ thuộc công cụ, tài khoản và quyền. `ai-context` vẫn là nơi GDD/Context chính thức, không được coi bản tóm tắt ở nhánh bộ nhớ là thay thế.
