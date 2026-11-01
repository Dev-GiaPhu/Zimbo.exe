# Tạo bộ nhớ AI cho dự án mới

## Cách tạo bản sao
1. Tạo repository GitHub riêng tư cho nhóm dự án mới; mời đúng thành viên.
2. Sao chép toàn bộ cấu trúc `AI-Memory/` (không sao chép dữ liệu riêng của Zimbo.exe).
3. Thay `project.json`: ID dự án, tên, source repository, memory root.
4. Điền `memory/PROJECT_CONTEXT.md`, `STATUS.md`, `TASKS.md`; đưa `DECISIONS.md` về trạng thái trống.
5. Thay `handoffs/TEAM_HANDOFF.md` bằng thông tin repo/nhánh mới.
6. Thử đọc với tài khoản thành viên có quyền; thử từ chối với tài khoản không có quyền.

## Cấu trúc tối thiểu
```text
AI-Memory/
  README.md
  project.json
  MEMORY_INDEX.md
  memory/{PROJECT_CONTEXT,STATUS,DECISIONS,TASKS}.md
  handoffs/TEAM_HANDOFF.md
  conversations/YYYY/MM/DD/<session-id>/{summary.md,metadata.json,messages.jsonl}
  artifacts/{code,images,documents}/
```

## Quy tắc khi lưu phiên
- Tạo mã phiên duy nhất, thời gian kèm múi giờ, AI/source, tác giả, tóm tắt và liên kết tài nguyên.
- Bản ghi gốc có thể lưu ở `messages.jsonl` nếu có quyền và sự đồng ý.
- Không gọi dữ liệu chưa ghi là đã đồng bộ.
- Không công khai bí mật hoặc thông tin nội bộ cá nhân.
