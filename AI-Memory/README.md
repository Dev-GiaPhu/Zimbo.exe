# Zimbo.exe — AI Project Memory

Bộ nhớ chung cho các phiên ChatGPT/Codex liên quan đến Zimbo.exe. Bộ nhớ được lưu trong thư mục `AI-Memory/` của nhánh này; mã Unity không thay đổi.

## Bắt đầu
1. Đọc `MEMORY_INDEX.md`, `project.json`, `memory/PROJECT_CONTEXT.md`, `memory/STATUS.md`, `memory/DECISIONS.md`.
2. Tra cứu `conversations/YYYY/MM/DD/<session-id>/` khi cần thông tin cuộc trò chuyện trước.
3. Với quyền GitHub thích hợp, commit bản ghi mới và cập nhật chỉ mục. Nếu chỉ có quyền đọc, xuất nội dung cần ghi để người có quyền thực hiện.
4. Giữ riêng bản ghi thảo luận và các quyết định đã được xác nhận.

## Bàn giao
Cung cấp `handoffs/TEAM_HANDOFF.md` cho thành viên. Họ phải được cấp quyền GitHub nếu repo private. File bàn giao không tự cấp quyền và không tự động ghi tất cả tin nhắn ChatGPT.

## Nhân bản cho dự án khác
Xem `docs/CREATE_FOR_NEW_PROJECT.md`. Có thể sao chép toàn bộ cấu trúc `AI-Memory/` sang repository bộ nhớ mới và thay đổi `project.json`.

## Bảo mật
Không commit thông tin bí mật, khóa truy cập hoặc hội thoại riêng tư không được phép chia sẻ. Tất cả cộng tác viên có quyền đọc repository đều có thể đọc nội dung ở nhánh mà họ có quyền.
