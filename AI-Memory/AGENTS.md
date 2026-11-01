# AGENTS — Phạm vi AI-Memory

Khi tạo hoặc sửa tệp ở `AI-Memory/`:
1. Đọc `MEMORY_INDEX.md`, `SOURCE_OF_TRUTH.md`, `docs/SYNC_PROTOCOL.md`.
2. Đọc GDD, Context và Rules bản mới nhất từ **nhánh `ai-context`**, không lấy ghi nhớ tóm tắt ở đây thay nguồn chính thức.
3. Viết ngắn gọn nhưng kiểm chứng được; mỗi kết luận phải có trạng thái và nguồn (chat người dùng / commit / file Unity / chưa test).
4. Nhật ký phiên phải phân chia theo ngày (múi giờ Asia/Ho_Chi_Minh), ID duy nhất; không tạo transcript giả.
5. **Không tự ghi lên `ai-context` hay `main`**; không coi việc ghi ở nhánh bộ nhớ là đã đồng bộ GDD chính thức.
6. Trước ghi/commit, kiểm tra quyền, file nào thay, nhánh đích và dữ liệu nhạy cảm; không tự merge.
7. Các quy tắc gameplay và tiếng Việt tại `AI_PROJECT_WORKING_RULES.md` trên `ai-context` vẫn là nguồn chính thức.
