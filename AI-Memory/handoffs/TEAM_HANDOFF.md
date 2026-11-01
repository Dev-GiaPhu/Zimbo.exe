# Zimbo.exe — File bàn giao cho thành viên nhóm

**Dự án:** Zimbo.exe (`zimbo-exe`)
**Repository dự án:** `Dev-GiaPhu/Zimbo.exe` (private)
**Nhánh GDD/Context chính thức:** `ai-context`
**Nhánh bộ nhớ thử nghiệm:** `feature/ai-project-memory`
**Thư mục bộ nhớ:** `AI-Memory/`
**Code Unity đã push:** `main`

## Cách dùng
1. Chủ repo mời bạn vào repository GitHub này; link/file bàn giao **không tự cấp quyền**.
2. Trong ChatGPT/Codex có kết nối GitHub phù hợp, gửi file **`ZIMBO_NEW_CHAT_PROMPT.md`** (nằm cùng thư mục này) hoặc sao chép nội dung vào cuộc chat mới.
3. AI đọc GDD và Context từ `ai-context` trước, sau đó đọc `AI-Memory/MEMORY_INDEX.md` từ `feature/ai-project-memory`. Nếu thiếu kết nối, tải file nguồn và gửi vào chat.
4. Khi hoàn thành một tác vụ, yêu cầu AI tạo bản tóm tắt và chỉ commit nếu được chủ dự án cho phép, đúng branch.
5. Không đẩy transcript cá nhân/secret lên repository nhóm.

## Khởi động nhanh
> Tôi đang làm Zimbo.exe. Hãy đọc `AI-Memory/handoffs/ZIMBO_NEW_CHAT_PROMPT.md` trên nhánh `feature/ai-project-memory`, sau đó các nguồn được hướng dẫn. Nêu rõ file nào đọc được và tiếp tục tác vụ tôi giao.

## Giới hạn
- ChatGPT thường không tự ghi mọi tin nhắn lên GitHub chỉ vì nhận file này.
- Codex có thể đọc/ghi khi được kết nối và cấp quyền, nhưng phải đúng branch/phạm vi.
- Thành viên có quyền repo sẽ thấy toàn bộ repo Zimbo.exe, **không có quyền theo thư mục**; không được chia sẻ repo chứa dữ liệu cá nhân ngoài phạm vi nhóm.
