# Nhân bản bộ nhớ máy đọc được cho dự án mới

Mỗi dự án/nhóm nên có **repository private riêng** nếu không muốn nhóm thấy toàn bộ source repo khác. GitHub không phân quyền đọc theo branch hoặc thư mục.

1. Tạo repository private bộ nhớ mới hoặc một nhánh bộ nhớ riêng nếu các thành viên được phép xem toàn bộ repo game.
2. Sao chép **chỉ** cấu trúc công cụ bộ nhớ của Archive v2: `schemas/`, `tools/`, `tests/`, `docs/ARCHIVE_FORMAT.md`, `docs/CAPTURE_LIMITS.md`, `docs/SYNC_PROTOCOL.md`, `conversations/`, `objects/`, `indexes/`, `project.json`. Không sao chép các bản ghi hội thoại cũ.
3. Chỉnh `project.json`: `project_id`, `memory_repository`, `memory_branch`, `memory_root`, timezone và nguồn `ai-context`. Các script hiện ở bản thử nghiệm có mã dự án `zimbo-exe` cố định; AI phải thay đồng bộ hằng số định danh trong `tools/event_store.py` và kiểm thử trước khi dùng cho dự án khác.
4. Giữ quy tắc/tài liệu AI chính thức ở nhánh `ai-context` của dự án tương ứng, không tạo bản sao nội dung trong kho memory.
5. Thiết lập quyền GitHub, nguồn ghi sự kiện hợp lệ, đường dẫn nhánh, remote `origin` và phương án kiểm duyệt dữ liệu nhạy cảm.
6. Chạy `python3 AI-Memory/tools/validate_memory.py` và `python3 -m unittest discover -s AI-Memory/tests -v`.
7. Tạo phiên thử, ghi user, tool, assistant-final, chạy `commit_turn.py` và xác minh một commit/turn. Thử tài khoản không có quyền đọc bộ nhớ ngoài dự án.
8. Chỉ tuyên bố tự động hoàn chỉnh khi đã nối được adapter nhận sự kiện **sau khi câu trả lời cuối thực sự hoàn tất**.

Định dạng có thể lưu lượng dữ liệu lớn bằng chia file/chunk, nhưng GitHub và gói dịch vụ vẫn có hạn mức thực tế. Bộ ghi không thể lưu được các sự kiện mà nền tảng không xuất.
