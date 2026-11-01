# Lưu nhật ký AI thật — thao tác cục bộ

Cần Python 3.11+ và một Git checkout **đang ở đúng nhánh bộ nhớ**. Các lệnh ghi bị khóa trên nhánh khác.

## 1. Tạo phiên
```bash
git switch feature/ai-project-memory
python3 AI-Memory/tools/record_cli.py new --platform codex --title "Tác vụ của nhóm" --approved
```
CLI in ra đường dẫn `conversations/YYYY/MM/DD/SESSION_ID`. Thay biến `SESSION` dưới đây bằng đường dẫn đó.

## 2. Ghi từng sự kiện
```bash
python3 AI-Memory/tools/record_cli.py append --session "$SESSION" --kind message.created --actor user --text-file user-message.txt --approved
python3 AI-Memory/tools/record_cli.py append --session "$SESSION" --kind tool.call --actor assistant --tool-call-id call-001 --json-file tool-request.json --approved
python3 AI-Memory/tools/record_cli.py append --session "$SESSION" --kind tool.result --actor tool --tool-call-id call-001 --json-file tool-result.json --approved
python3 AI-Memory/tools/record_cli.py append --session "$SESSION" --kind message.created --actor assistant --text-file assistant-response.md --approved
```
`--json-file -` đọc JSON trực tiếp từ stdin. Có thể ghi các loại event khác theo `docs/ARCHIVE_FORMAT.md`. Đây là thao tác **do nguồn ghi chủ động cung cấp**, không phải ChatGPT tự động chạy CLI.

## 3. Lưu ảnh, PDF, ZIP, file AI tạo (chỉ sau khi kiểm duyệt)
```bash
python3 AI-Memory/tools/record_cli.py attach --session "$SESSION" --file example.pdf --approved
```
Tệp lớn được chia thành các object 8 MiB; binary nguyên vẹn được bảo đảm bằng checksum và danh sách chunks.

## 4. Nhập hội thoại ChatGPT đã export (chọn đúng một cuộc chat)
```bash
python3 AI-Memory/tools/import_chatgpt.py ChatGPT-export.zip --list
python3 AI-Memory/tools/import_chatgpt.py ChatGPT-export.zip --conversation-id "<ID_THỰC>" --approved
```
Có thể dùng `conversations.json` thay ZIP. Đừng commit cả ZIP export vì có thể chứa dữ liệu riêng không thuộc dự án. Import giữ nhánh/nodes và dữ liệu message trong export, đồng thời đánh dấu phần tool/attachment còn thiếu.

## 5. Tìm, phát lại, kiểm tra
```bash
python3 AI-Memory/tools/record_cli.py verify
python3 AI-Memory/tools/record_cli.py index --approved
python3 AI-Memory/tools/record_cli.py search --query "từ khóa"
python3 AI-Memory/tools/record_cli.py replay --session "$SESSION" --all
python3 AI-Memory/tools/validate_memory.py
```
Chỉ sau khi kiểm tra, commit/push **đúng nhánh bộ nhớ**. Lệnh không tự commit/push, không chạm `main` hoặc `ai-context`.
