# AI Memory — Kho lưu trữ sự kiện (Archive v2)

**Nhiệm vụ duy nhất của nhánh bộ nhớ:** lưu và truy xuất dữ liệu phiên làm việc AI, không thay GDD, luật làm việc hoặc code Unity.

## Nguồn dữ liệu và tính đầy đủ
- **Nguồn chính:** sự kiện có thật từ các bộ ghi được tích hợp hoặc từ dữ liệu xuất/nhập mà nền tảng cung cấp.
- **Không giả định tự động:** GitHub, ChatGPT và Codex không tự đẩy tất cả hội thoại vào nhánh này. Phải có bộ ghi, adapter hoặc nhập export.
- **Không chứa:** private chain-of-thought, hướng dẫn nội bộ hoặc nội dung mà nền tảng không cho truy xuất; không được tạo giả.
- **Không ghi bí mật:** phải kiểm duyệt và được phép chia sẻ trước khi nhập dữ liệu lên repository nhóm.

## Định dạng gốc (machine-first)
```text
AI-Memory/
  project.json               # Định danh nơi lưu và nhánh
  conversations/YYYY/MM/DD/<session-id>/
    session.json              # Metadata, tính đầy đủ, số sự kiện, checksum cuối
    events.jsonl              # Sự kiện mới nhất theo thứ tự, không thay bằng tóm tắt
    segments/000001.jsonl     # Các phân đoạn đã đầy (khi nhiều sự kiện)
  objects/sha256/ab/<sha256>  # Bytes tệp nhỏ/khối của tệp lớn
  indexes/sessions.json       # Chỉ mục máy đọc được, sinh theo yêu cầu
  schemas/                   # JSON Schema cho event/session
  imports/                   # Nơi tập hợp file export trước khi nhập (tránh commit file cá nhân)
  tools/                     # Bộ ghi, nhập, kiểm tra, truy xuất
  tests/                     # Kiểm thử trên dữ liệu giả
  docs/                      # Đặc tả lưu trữ, không phải luật/GDD dự án
```

**GDD, quy tắc, tiến độ, ngữ cảnh và hồ sơ bàn giao chính thức** vẫn thuộc nhánh `ai-context`. **Code game và assets** thuộc `main`. Bộ nhớ không có quyền tự cập nhật hai nhánh đó.

**Lưu ý di sản:** Một số file tóm tắt/handoff từ phiên bản thử nghiệm trước vẫn còn trong nhánh này, chưa dọn hoặc tách lịch sử khi chủ dự án chưa chốt phương án làm sạch. Chúng **không phải nguồn chính thức**. Archive v2 chỉ dùng `session.json`, `events*.jsonl`, `objects/` và `indexes/` làm dữ liệu nguyên gốc.

## Dùng nhanh (local checkout đã chọn đúng nhánh)
```bash
python3 AI-Memory/tools/record_cli.py new --platform codex --title "Phiên thử" --approved
python3 AI-Memory/tools/record_cli.py append --session conversations/YYYY/MM/DD/SESSION-ID --kind message.created --actor user --text-file message.txt --approved
python3 AI-Memory/tools/record_cli.py verify
python3 AI-Memory/tools/record_cli.py index --approved
```
Xem `docs/QUICK_START.md` để biết cú pháp thật, `docs/ARCHIVE_FORMAT.md` để đọc schema và `docs/CAPTURE_LIMITS.md` để biết phạm vi mà một nền tảng cho phép lưu.

Bản ghi được tạo **trên máy**. Phải kiểm tra quyền, nội dung và commit/push đúng nhánh thì AI khác mới truy xuất được. CLI cố tình từ chối ghi khi HEAD không phải nhánh bộ nhớ được khai báo.
