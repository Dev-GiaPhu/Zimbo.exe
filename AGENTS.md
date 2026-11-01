# AGENTS.md — Zimbo.exe

## Đọc trước khi làm việc
1. **Nguồn thiết kế chính thức:** `ZIMBO_GAME_DESIGN_DOCUMENT.md` trên nhánh **`ai-context`**, đặc biệt §0A, §15, §188 và các cập nhật mới nhất.
2. **Nguồn hồ sơ kỹ thuật:** `ZIMBO_PROJECT_CONTEXT.md` trên nhánh **`ai-context`**; luôn xem phần ghi nhận mới nhất, không dùng những quyết định đã bị đính chính.
3. **Luật phối hợp:** `AI_PROJECT_WORKING_RULES.md` trên nhánh **`ai-context`**.
4. **Kho bộ nhớ thử nghiệm:** `AI-Memory/MEMORY_INDEX.md` trên nhánh **`feature/ai-project-memory`**.
5. **Code Unity:** `main` chỉ phản ánh code đã push; các file Unity cục bộ mới nhất do người dùng cung cấp được ưu tiên khi sửa.

## Giới hạn quyền
- Hệ thống bộ nhớ đang được xây thử **chỉ trên `feature/ai-project-memory`** theo yêu cầu mới nhất. Đây là ngoại lệ có phạm vi cho công việc xây bộ nhớ, **không thay đổi quy định nguồn GDD chính thức nằm trên `ai-context`**.
- Không tự sửa/merge `main`, `ai-context`, gameplay, prefab, scene, asset hoặc các nhánh đang phát triển.
- Mọi tác vụ ghi phải được người dùng cho phép, đúng nhánh và đúng đường dẫn; không suy diễn file này là quyền ghi vĩnh viễn.
- Không push transcript riêng tư, token, secret, hoặc nội dung chưa được phép chia sẻ.
- Với gameplay C#, chỉ gửi **toàn bộ file .cs trực tiếp trong chat** khi được yêu cầu; Tooltips Inspector và chú thích quan trọng bằng tiếng Việt, theo luật chính thức.
- Phân biệt **[ĐÃ CHỐT THIẾT KẾ]**, **[ĐÃ COMMIT]**, **[ĐÃ TEST UNITY]**, **[CHƯA TEST]**, **[ĐỀ XUẤT]**.
- Khi người dùng xác nhận một tính năng đã chạy và chưa commit, nhắc checkpoint commit gameplay ở **đầu** phản hồi; không tự commit gameplay.

## Phiên làm việc
Đọc `AI-Memory/README.md` và `AI-Memory/docs/SYNC_PROTOCOL.md` trước khi ghi bộ nhớ. Chỉ báo đã đồng bộ khi có kết quả commit thành công.
