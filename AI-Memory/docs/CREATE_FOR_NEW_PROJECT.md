# Tạo repo bộ nhớ cho một dự án mới bằng AI

## Mục tiêu
Mỗi nhóm có **repo bộ nhớ riêng** (private), phân quyền bằng GitHub; không cần Gateway/MCP server. **Không mang thông tin Zimbo.exe** sang dự án mới.

## Các bước
1. Chủ dự án tạo repo bộ nhớ private mới (hoặc yêu cầu AI có công cụ GitHub/quyền phù hợp tạo). Không tạo vào `main` game nếu dự án yêu cầu tách tài liệu AI.
2. Sao chép **cấu trúc và mẫu**, không sao chép data của Zimbo: `AGENTS.md`, `AI-Memory/AGENTS.md`, `README.md`, `MEMORY_INDEX.md`, `SOURCE_OF_TRUTH.md`, `project.json`, `docs/`, `templates/`, `tools/`, `handoffs/`, `conversations/README.md`, `artifacts/README.md`.
3. Đổi tất cả `Dev-GiaPhu/Zimbo.exe`, ID `zimbo-exe`, tên branch, `project.json` và links thành repo và chính sách mới; kiểm tra không còn link Zimbo.
4. Tạo bản sạch `memory/PROJECT_CONTEXT.md`, `DECISIONS.md`, `STATUS.md`, `TASKS.md`, `OPEN_QUESTIONS.md`. Không lấy GDD hay kinh nghiệm gameplay của Zimbo làm dữ liệu dự án khác.
5. Chọn quy ước branch chính thức (gợi ý `ai-context` cho AI docs nếu repo game có luật đó); **quyền ghi cụ thể do chủ dự án quyết định**.
6. Tạo file `handoffs/PROJECT_NEW_CHAT_PROMPT.md` gồm nguồn dữ liệu, lộ trình đọc, hiện trạng và giới hạn quyền, đồng thời tạo `TEAM_HANDOFF.md`.
7. Cấp quyền thành viên tại repo private, kiểm tra thành viên chỉ truy cập repo dự án đó.
8. Chạy `tools/validate_memory.py` rồi thử mở chat mới.

## Câu lệnh gợi ý cho AI
> Hãy tạo bộ nhớ cho dự án [tên] theo cấu trúc AI-Memory mẫu. Trước tiên xác định repo, nhánh, nguồn thiết kế, luật làm việc, quyền ghi và trạng thái thật. Tạo các mẫu phiên, chỉ mục, prompt bàn giao, file hướng dẫn, không sao chép dữ liệu riêng Zimbo.exe. Chỉ ghi repo/nhánh được tôi ủy quyền và xác nhận commit khi thành công.

## Thực tế
ChatGPT chỉ có quyền đọc GitHub thì không thể tự tạo/commit repository. Codex cần được cấp quyền. Chưa có auto-capture hội thoại khi chỉ dùng GitHub.
