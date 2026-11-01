# Ghi nhận dữ liệu phiên — quy trình kỹ thuật

1. **Nguồn:** công cụ ghi cần nhận sự kiện thật từ ChatGPT export, Codex host hoặc người dùng. Không có nguồn thì không ghi giả.
2. **Quyền:** kiểm tra repo hiện tại, nhánh, người cấp quyền, dữ liệu của các thành viên. Không đưa export toàn tài khoản lên repo chung.
3. **Thu thập:** ghi `message.*`, `tool.*`, `ui.*`, `file.*`, `artifact.*`, `git.*` và event khác khi có. Giữ input và output cấu trúc, thời gian, ID quan hệ, mã lỗi, mã commit, tên file gốc, checksum.
4. **Thiếu dữ liệu:** ghi `capture.gap` và `session.capture_gaps`, không tự bổ sung suy đoán.
5. **Bảo toàn:** JSONL append-only; hash chain; binary chia khối theo SHA-256; phiên dài phân đoạn tự động.
6. **Chia sẻ:** duyệt dữ liệu nhạy cảm, chạy `record_cli.py verify`, `validate_memory.py`, kiểm tra diff/nhánh rồi mới commit/push được cho phép.
7. **Truy xuất:** từ `indexes/sessions.json` tìm session, `replay` các event nguyên gốc theo loại hoặc toàn bộ, lấy binary từ object refs. Có thể nạp nhiều lượt nếu vượt giới hạn ngữ cảnh.
8. **Không thay nguồn thiết kế:** mọi GDD/Context/Rules/roadmap ở `ai-context`; nhật ký chỉ lưu liên kết của thao tác thực tế. Không tự sync/edit `ai-context` hoặc `main`.
9. **Xử lý đồng thời:** các bộ ghi cùng phiên dùng khóa file cục bộ; nhiều clone Git phải dùng nhánh/PR hoặc giải quyết merge, không force-push. Nếu cơ chế khóa không được hỗ trợ thì recorder từ chối ghi.
10. **Không tự động nền:** công cụ này chưa có tác vụ quan sát mọi ChatGPT/Codex; cần adapter nguồn hoặc export thủ công.

Đặc tả: `ARCHIVE_FORMAT.md`. Giới hạn: `CAPTURE_LIMITS.md`.
