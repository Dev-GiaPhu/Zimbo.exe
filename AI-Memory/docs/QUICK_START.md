# Sử dụng kho bộ nhớ theo lượt (CLI local)

**Điều kiện:** Python 3.11+, Git checkout trên đúng nhánh `feature/ai-project-memory`, remote `origin` trỏ chính xác đến `Dev-GiaPhu/Zimbo.exe`, dữ liệu được phép lưu, đã đăng nhập GitHub với quyền ghi nhánh bộ nhớ.

## Tạo một phiên
```bash
python3 AI-Memory/tools/record_cli.py new --platform codex --title "Tên tác vụ" --approved
```
Lệnh in `conversations/YYYY/MM/DD/SESSION-ID`; đặt biến `SESSION` bằng đường dẫn đó. `TURN` là ID **duy nhất trong phiên** do bộ thu thập hoặc người điều khiển cấp.

## Trong một lượt chat
```bash
python3 AI-Memory/tools/record_cli.py append --session "$SESSION" --turn-id "$TURN" --kind message.created --actor user --text-file user.txt --approved
python3 AI-Memory/tools/record_cli.py append --session "$SESSION" --turn-id "$TURN" --kind tool.call --actor assistant --tool-call-id c1 --json-file tool-request.json --approved
python3 AI-Memory/tools/record_cli.py append --session "$SESSION" --turn-id "$TURN" --kind tool.result --actor tool --tool-call-id c1 --json-file tool-result.json --approved
python3 AI-Memory/tools/record_cli.py attach --session "$SESSION" --turn-id "$TURN" --file uploaded.pdf --approved
```
Dữ liệu structured giữ nguyên trong `--json-file`. **Không tự chế lệnh tool hoặc tệp nếu thực tế không có.**

## Sau khi AI phản hồi hoàn tất
```bash
python3 AI-Memory/tools/record_cli.py append --session "$SESSION" --turn-id "$TURN" --kind message.completed --actor assistant --text-file assistant-final.md --approved
python3 AI-Memory/tools/commit_turn.py --session "$SESSION" --turn-id "$TURN" --approved
```
Bước thứ hai **là một commit cho cả lượt**, bao gồm mọi event/tool/tệp được thu thập. Công cụ sẽ tự push non-force lên đúng nhánh bộ nhớ và đối chiếu SHA. Nếu chỉ muốn thử nghiệm local thêm `--no-push`, nhưng lúc đó **chưa đồng bộ GitHub**. Lặp lại lệnh với cùng turn ID không tạo commit thứ hai.

## Tra cứu/khôi phục
```bash
python3 AI-Memory/tools/record_cli.py verify
python3 AI-Memory/tools/record_cli.py search --query "từ khóa"
python3 AI-Memory/tools/record_cli.py replay --session "$SESSION" --all
python3 AI-Memory/tools/record_cli.py restore --session "$SESSION" --sha256 "<SHA256>" --output "/ngoai/repo/ten-tep.pdf"
```

## Nhập lịch sử ChatGPT cũ
```bash
python3 AI-Memory/tools/import_chatgpt.py ChatGPT-export.zip --list
python3 AI-Memory/tools/import_chatgpt.py ChatGPT-export.zip --conversation-id "<ID_THẬT>" --approved
```
Việc nhập lịch sử **khác** bộ ghi lượt trực tiếp: export có thể thiếu dữ liệu tool/file và chưa thể tự chia chính xác từng lượt. Đừng đưa cả ZIP chứa nhiều cuộc trò chuyện riêng tư vào Git. Chỉ nhập các cuộc chat thuộc dự án và có quyền chia sẻ.

**Không có adapter/host có thể ghi sau câu trả lời cuối thì ChatGPT không tự chạy những lệnh trên.** Bản CLI hiện là thành phần của hệ thống, chưa phải kết nối tự động đang hoạt động.
