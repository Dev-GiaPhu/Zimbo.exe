# Chỉ mục kho dữ liệu — dạng máy

**Không chứa bản sao GDD, Context, luật hay kết luận gameplay.**

- `project.json`: cấu hình nguồn định danh, tên nhánh, phiên bản định dạng.
- `indexes/sessions.json`: index sinh bằng `tools/record_cli.py index --approved`.
- `conversations/**/session.json`: ID, thời gian, nguồn, trạng thái thu thập, khoảng trống dữ liệu.
- `conversations/**/events.jsonl`: sự kiện có thứ tự + hash chain.
- `conversations/**/segments/*.jsonl`: các phần trước của sự kiện khi file được phân đoạn.
- `objects/sha256/`: bytes nhị phân theo checksum, hỗ trợ tệp chia thành nhiều chunks.
- `schemas/`: hợp đồng định dạng máy cho AI và công cụ.
- `tools/`: append/import/search/replay/verify.
- `docs/ARCHIVE_FORMAT.md`: đặc tả chuẩn.
- `docs/CAPTURE_LIMITS.md`: các giới hạn thực tế.

**Truy xuất theo hai lớp:** tìm trong index → tìm event có liên quan → đọc JSONL nguyên gốc, liên kết tool call/result và object hash. Không coi một summary là dữ liệu gốc. Chỉ đọc được phạm vi dữ liệu có quyền và thực sự đã được ghi.
