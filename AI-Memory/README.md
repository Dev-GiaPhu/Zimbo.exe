# Zimbo.exe — Bộ nhớ AI dùng chung (thử nghiệm)

**Đang dùng:** `Dev-GiaPhu/Zimbo.exe`, nhánh `feature/ai-project-memory`, thư mục `AI-Memory/`.
**KHÔNG phải:** nhánh `main`, bản sao GDD chính thức, một MCP server đang chạy hay một hệ thống tự ghi toàn bộ cuộc chat.

## Dùng ngay
- **Bắt đầu chat mới:** gửi **[handoffs/ZIMBO_NEW_CHAT_PROMPT.md](handoffs/ZIMBO_NEW_CHAT_PROMPT.md)** vào ChatGPT/Codex và yêu cầu tiếp tục công việc.
- **Cấp quyền làm việc nhóm:** mời thành viên vào repository private này theo quyền GitHub; gửi **[handoffs/TEAM_HANDOFF.md](handoffs/TEAM_HANDOFF.md)**.
- **Khi có quyền GitHub:** đọc `MEMORY_INDEX.md`, tài liệu nguồn trên nhánh `ai-context`, rồi bộ nhớ tại nhánh này; không lấy `main` làm GDD.
- **Khi không có kết nối GitHub:** yêu cầu người dùng gửi file nguồn; không khẳng định đã đọc.

## Hai nhánh có vai trò khác nhau
| Nhánh | Mục đích | Quy tắc |
|---|---|---|
| `ai-context` | GDD sống, Context kỹ thuật, luật chung đang có hiệu lực | **Nguồn chính thức; chỉ đọc trong lượt triển khai bộ nhớ này.** |
| `feature/ai-project-memory` | Thử nghiệm bộ nhớ, mẫu phiên, file bàn giao và công cụ hỗ trợ | Chỉ ghi file xây bộ nhớ với sự cho phép cụ thể. |
| `main` | Mã nguồn và asset Unity đã được push | **Chỉ đọc trong lượt này.** |

**Chưa có cơ chế đồng bộ tự động hai chiều** giữa `ai-context` và nhánh bộ nhớ; nếu một quyết định mới chưa được đưa vào GDD chính thức, không được coi là đã cập nhật GDD.

## Cấu trúc thực tế
- `MEMORY_INDEX.md`: chỉ mục và thứ tự đọc.
- `SOURCE_OF_TRUTH.md`: địa chỉ từng nguồn, xử lý xung đột phiên bản.
- `project.json`: nhận diện dự án / nhánh / chính sách.
- `memory/`: trạng thái, quyết định tóm tắt, việc cần làm và câu hỏi mở.
- `conversations/YYYY/MM/DD/<session-id>/`: mỗi phiên có summary/metadata, transcript tùy chọn.
- `artifacts/`: file hoặc tham chiếu code/ảnh/tài liệu có quyền chia sẻ.
- `templates/`: mẫu tạo phiên, quyết định, manifest tài nguyên.
- `docs/`: hướng dẫn dùng, quy trình đồng bộ, cách tạo dự án mới.
- `tools/`: CLI tạo phiên và kiểm tra cấu trúc (Python standard library).
- `handoffs/`: file gửi cho ChatGPT, Codex và thành viên.

Git không lưu thư mục rỗng. Các thư mục tạo sẵn có `.gitkeep` để chúng xuất hiện trên GitHub.

## Chạy nhanh trên máy có Git
```bash
git fetch origin
git switch feature/ai-project-memory
python3 AI-Memory/tools/memory_session.py new --source codex --title "Tóm tắt công việc"
python3 AI-Memory/tools/validate_memory.py
```
Tạo phiên là thao tác **local**. Muốn thành viên thấy dữ liệu cần **commit/push** đúng nhánh, trong phạm vi được phép. Xem [docs/QUICK_START.md](docs/QUICK_START.md).

## Bảo mật
Không lưu token, mật khẩu, dữ liệu riêng tư của người khác, nhật ký chưa được người tham gia đồng ý chia sẻ. Người có quyền đọc repo có thể đọc toàn bộ nội dung repo, không chỉ `AI-Memory/`.
