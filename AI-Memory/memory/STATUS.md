# Trạng thái — 2026-11-02

## Bộ nhớ AI
- [ĐANG THỬ NGHIỆM] Nhánh riêng `feature/ai-project-memory`; chỉ thư mục `AI-Memory/` và hướng dẫn AI trên nhánh đó được phép sửa trong công việc xây dựng này.
- [CÓ] GDD, Context kỹ thuật và quy tắc AI chính thức tồn tại trên `ai-context` — **chỉ đọc** trong lượt này.
- [CHƯA CÓ] ChatGPT tự lưu toàn bộ tin nhắn; auto-sync giữa nhánh bộ nhớ và `ai-context`; một MCP server có thể truy cập từ mọi chat.
- [CHƯA XÁC NHẬN] Runtime Unity: không được suy đoán qua code đã gửi hoặc GDD đã duyệt.

## Game
- [COMMIT ĐÃ KIỂM TRA] `main` HEAD khi triển khai bộ nhớ: `d7a6cc427a86f0af32f64de695d58f95f1719730`, message `Complete Bat Wave Attack and Grass Interaction`.
- [ĐÃ KIỂM THỬ THEO HỒ SƠ] Player move/aim, Zimbo NavMesh, Zimbo HP/damage; Bat Wave kích hoạt lá bụi. Các chi tiết có thể có trạng thái mới hơn trong Unity local.
- [GDD, CHƯA CODE/TEST] Lịch World/Blood Moon, UI chọn thẻ Level, HouseCell/Crafting mở rộng, các hệ V1 còn lại. Đọc GDD/Context để xác nhận.

## Việc đang mở
Đọc `memory/OPEN_QUESTIONS.md` và `memory/TASKS.md` trước khi hỏi lại hoặc đề xuất công việc.
