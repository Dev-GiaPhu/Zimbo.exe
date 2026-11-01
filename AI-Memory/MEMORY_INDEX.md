# MEMORY INDEX — Sơ đồ truy xuất dữ liệu, không chứa nội dung dự án

| Dữ liệu | Vị trí |
|---|---|
| Cấu hình kho và nhánh | `project.json` |
| Danh mục phiên | `indexes/sessions.json` (sinh sau khi có phiên) |
| Metadata phiên, mức độ đầy đủ | `conversations/**/session.json` |
| Dòng sự kiện nguyên gốc | `conversations/**/segments/*.jsonl`, sau đó `events.jsonl` |
| File gốc/chunk bytes | `objects/sha256/` |
| Hợp đồng cấu trúc | `schemas/` |
| Bộ ghi, tìm và tái phát | `tools/` |

Đọc đúng `turn_id`, `tool_call_id`, `source_event_id`, thời gian và checksum trước khi phục dựng hoạt động. Nếu không có nguồn chat/tool/tệp hoặc quá giới hạn context của AI, báo phần còn thiếu. **GDD, Context, Rules và roadmap chỉ đọc từ `ai-context`; không có bản sao ở đây.**
