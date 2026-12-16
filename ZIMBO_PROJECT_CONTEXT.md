# ZIMBO.EXE — HỒ SƠ BÀN GIAO / NGỮ CẢNH DỰ ÁN DÙNG CHO CÁC CUỘC TRÒ CHUYỆN MỚI

## QUY TẮC BẮT BUỘC: PREFAB-FIRST (chủ dự án yêu cầu 16/12/2026)

> Áp dụng cho **mọi phiên AI** làm việc với Zimbo.exe, đọc trước mọi mục khác. Chủ dự án yêu cầu không phải nhắc lại.

- Mọi vật thể, item, công trình, máy móc, cây, động vật, quái, súng, VFX mới hoặc khi sửa đều phải dựng theo prefab: phần hình (model/sprite/material) nằm trong prefab, code chỉ tham chiếu prefab (qua ScriptableObject/Database/Resources), không tự dựng mesh/sprite/texture bằng code.
- Mỗi prefab tách 2 lớp: gốc chứa logic/collider/NetworkObject, con tên 'Visual' chứa model. Đổi asset = thay model trong 'Visual' hoặc gán prefab khác vào config, không sửa code.
- Nếu tạm thời chưa có model: tạo prefab placeholder dùng asset/material có sẵn trong asset pack (M_Pixel, màu theo asset pack), không vẽ hình bằng code.
- Hình dựng bằng code cũ chỉ được giữ làm dự phòng (fallback) khi prefab chưa gán; khi chạm vào hệ nào thì chuyển hệ đó sang prefab.
- Đồng bộ asset và bảng màu của asset pack game.
- Mỗi việc xong phải tự cập nhật context lên nhánh ai-context, không chờ chủ dự án nhắc.

### Bảng Visual Catalog (tra cứu nhanh, cập nhật 16/12/2026 sau bước 4)

**Cách code tìm hình (ưu tiên từ trên xuống):**
1. Ô riêng trên dữ liệu/Inspector nếu có: `ZimboItemDefinition.worldPrefab/heldPrefab`, ô Sprite override trong HUD (`arrowSpriteOverride`, `edgeSpriteOverride`, `vignetteSpriteOverride`, `fxSolidSpriteOverride`, `healSweepSpriteOverride`).
   - Ngoại lệ: **động vật và mỏ quặng** tra danh mục TRƯỚC, rồi mới đến ô `AnimalSpecies.prefab` / `OreKind.prefab` trong `ZimboWildConfig`.
2. `ZimboVisualCatalog` (`Assets/_Project/Resources/ZimboVisualCatalog.asset`):
   - Bảng **entries** (prefab) cho vật thể: sinh làm con tên `Visual` dưới gốc vật thể.
   - Bảng **assets** (Material/Texture2D/Sprite/Mesh) cho VFX, thời tiết, UI.
3. Không có gì: code dựng như cũ (dự phòng). Thiếu con có tên bắt buộc thì hiệu ứng đó bị bỏ qua, không lỗi.

**Menu:** `Tools/Zimbo/Prefabs/Bake visual prefabs from code` (không ghi đè cái đã có), `Rebake visual prefabs (overwrite)` (hỏi xác nhận), `Validate visual catalog` (báo id thiếu, con thiếu).

**Đổi hình:**
- Mở prefab `PF_VIS_*` và thay model bên trong, giữ đúng tên các con bắt buộc.
- Hoặc kéo prefab/asset khác vào ô của id trong danh mục; baker không thay thứ đã gán tay.
- Gốc prefab = nút `Visual` (vị trí/xoay/scale của gốc prefab được giữ).
- Collider trong prefab bị tắt lúc chạy vì gốc vật thể đã có Collider. Layer lấy theo gốc.
- Không cần sửa code.

**Prefab (bảng entries):**

| Id | Thư mục (`Assets/_Project/Prefabs/Visuals/…`) | Con bắt buộc |
|---|---|---|
| build.turret, build.rapid_turret, build.heavy_turret | Build | Head, Muzzle, MuzzleFlash |
| build.spike_trap | Build | Spikes |
| build.bear_trap | Build | JawLeft, JawRight |
| build.marker_flag | Build | FlagCloth |
| build.bed | Build | (không) |
| machine.cooking_stove, machine.furnace | Machines | FireOn, FireOff, Glow, Chimney |
| machine.windmill | Machines | Rotor |
| machine.fridge | Machines | LedOn, LedOff |
| machine.electric_lamp | Machines | BulbOn, BulbOff, Glow |
| machine.electric_stove | Machines | FireOn, LedOn, LedOff, Glow |
| machine.power_pole | Machines | (không) |
| station.workbench | Stations | (không) |
| vending.style0..2 (dự phòng vending.default) | Stations | ScreenOn, ScreenOff, Display |
| animal.deer, animal.rabbit, animal.boar | Animals | Body, Leg0..Leg3 |
| ore.copper_ore, ore.iron_ore, ore.coal_deposit, ore.gold_ore (slug theo displayName) | Ores | (không) |
| wire.segment, wire.preview | Wires | prefab có LineRenderer (không có thì code tự thêm) |
| wire.node | Wires | Idle, Powered, Selected, Hover (thiếu thì tô màu bằng MaterialPropertyBlock) |
| item.world.\<itemId\> | tự tạo (baker không bake) | (không) — hiện dùng Icon |
| item.held.\<itemId\>, item.held.shape.can/bottle/bandage/medkit_white/medkit_red/medical/food | Items/Held | (không) — gốc = lòng bàn tay, +Z ra trước |
| projectile.axe | tự tạo (baker không bake) | (không) — +Z theo hướng bay |
| vfx.debris, vfx.dust, vfx.sparkle, vfx.glow, vfx.sparks | Vfx | ParticleSystem ở GỐC prefab; debris cần con `Ground Plane` (mặt phẳng va chạm) |

**Asset (bảng assets):**

| Id | Loại | Nơi lưu khi bake | Ghi chú |
|---|---|---|---|
| vfx.tex.soft, vfx.tex.star | Texture2D | Prefabs/Visuals/Vfx/Textures | ảnh hạt ZimboVfx |
| vfx.mat.glow, vfx.mat.star | Material | Prefabs/Visuals/Vfx/Materials | cộng màu (chớp sáng, sao, tia lửa, XP) |
| vfx.mat.ground_shockwave | Material | Vfx/Materials | boss đập đất; code dùng bản sao |
| vfx.mat.hit_flash | Material | Vfx/Materials | nháy trắng quái/vật thể (ZimboSpriteWhiteFlash) |
| vfx.mat.player_hit_flash | Material | Vfx/Materials | nháy trắng Player; bản sao |
| vfx.mat.dash_ghost | Material | Vfx/Materials | bóng mờ khi lướt |
| env.tex.soft, env.tex.ring, env.tex.dot | Texture2D | Prefabs/Visuals/Environment/Textures | chấm mềm mưa/Blood Moon, vòng gợn, chấm bụi |
| env.cloud_shadow | Texture2D | Environment/Textures | ảnh nhiễu xám lặp liền mạch, PHẢI bật Read/Write; độ che phủ vẫn tính lúc chạy |
| env.rain.drop, env.rain.splash, env.rain.ripple | Material | Environment/Materials | bản sao lúc chạy |
| env.puddle.material, env.puddle.mesh | Material, Mesh | Environment/Materials, Environment/Meshes | shader Zimbo/Puddle giữ nguyên; code đặt renderQueue và thuộc tính |
| env.atmosphere.material | Material | Environment/Materials | bụi lơ lửng/đom đóm |
| env.blood_moon.mist, env.blood_moon.embers | Material | Environment/Materials | bản sao; embers được tô màu lúc chạy |
| ui.teammate_arrow, ui.damage_edge, ui.survival_vignette | Sprite (PNG) | Assets/_Project/Art/UI/Generated | ô Sprite trong Inspector HUD được ưu tiên hơn |
| ui.health_fx_solid, ui.health_heal_sweep | Sprite | (tuỳ chọn, baker không tạo) | dùng ảnh thì ô Độ mềm vệt hồi máu hết tác dụng |

**Vật liệu theo màu và mesh** của khối dựng sẵn: `Prefabs/Visuals/Materials/M_VIS_*.mat`, `Prefabs/Visuals/Meshes/MESH_VIS_*.asset` (dùng chung theo tên).

**Còn dựng bằng code (có lý do):**
- Cấu hình module hạt của mưa, Blood Moon, atmosphere, shockwave (số hạt, tốc độ, màu theo cường độ thời tiết/thời gian) và vòng sóng LineRenderer: thông số đổi liên tục lúc chạy. Chỉ vật liệu và ảnh của chúng đi qua danh mục.
- Texture phản chiếu vũng nước (RenderTexture theo màn hình) và các bóng mờ khi lướt: tạo theo khung hình, chỉ vật liệu đi qua danh mục.
- Ảnh vệt hồi máu: tính theo ô Độ mềm trong Inspector; có ô Sprite override nếu muốn ảnh cố định.

## HỘP THƯ QUYẾT ĐỊNH DÀNH RIÊNG CHO CHỦ DỰ ÁN — KIỂM TRA NGAY KHI TIẾP NHẬN CHAT MỚI (02/11/2026)

**Hành động khi tiếp nhận:** Sau khi nhận diện người chat là chủ dự án bằng nguồn định danh đáng tin cậy, đọc mục này và **chủ động thông báo các mục CHỜ CHỦ DỰ ÁN** dù người dùng không nhắc lại. Nếu là member hoặc chưa xác định được vai trò, KHÔNG xin member phê duyệt thay owner. Việc đọc được file không đồng nghĩa ChatGPT có khả năng tự nhắn sang cuộc trò chuyện khác hoặc tự giám sát các chat chưa mở. Quy tắc chi tiết chỉ nằm ở `AI_PROJECT_WORKING_RULES.md` §10D.

- **OWNER-20261102-01 — CHỜ CHỦ DỰ ÁN:** Chốt mô hình nhận diện owner/member và phân vùng dữ liệu, nhiệm vụ, tiến độ theo thành viên. Archive đang có phiên `author=unspecified`; không tự gán dữ liệu cũ cho người mới. Các thay đổi schema/đường dẫn/công cụ cần duyệt riêng trước khi triển khai.
- **OWNER-20261102-02 — ĐÃ ĐỔI HƯỚNG THEO CHỈ ĐẠO OWNER 02/11/2026:** Không dùng host/server/webhook hoặc dịch vụ trung gian bổ sung. AI sử dụng công cụ GitHub connector sẵn có **ngay trong lượt ChatGPT được xử lý** để ghi nguyên văn user message, sau đó ghi bản assistant trả lời đã chuẩn bị với trạng thái `message.prepared` cho đến khi có xác nhận final. Bằng chứng ghi user message ở lượt chỉnh quy tắc: `AI-Memory/pending/20261102-direct-chat-no-external-host-user.md` (commit `3ff623b`). Quy trình này không tự chạy nền hay bảo đảm bắt mọi chat nếu không có connector.
- **OWNER-20261102-03 — ĐÃ THỐNG NHẤT CHÍNH SÁCH:** Template Rules đã chuyển sang chính sách mỗi tin nhắn một commit; bổ sung ưu tiên ghi trực tiếp trong chat, không buộc cài host. Không xóa dữ liệu archive cũ. Điều kiện triển khai từ chat đầu vẫn phụ thuộc quyền truy cập connector thực sự.

**Quy tắc trạng thái:** Chỉ đánh dấu `ĐÃ DUYỆT` khi chủ dự án được xác minh đã xác nhận; chỉ đánh dấu `ĐÃ TRIỂN KHAI/TEST` khi có bằng chứng thực tế. Các mục vẫn mở phải được nhắc lại ở phiên owner kế tiếp sau khi nạp file bàn giao. Không hỏi dồn member và không tự thực thi thay đổi lớn.


## 0. TỰ ĐỘNG TIẾP NHẬN KHI NGƯỜI DÙNG CHỈ GỬI FILE NÀY (02/11/2026)

> **CHỈ DẪN DÀNH CHO AI Ở CHAT MỚI:** Khi người dùng tải lên, dán hoặc gửi riêng file `ZIMBO_PROJECT_CONTEXT.md`, **đây đã là lời yêu cầu tiếp nhận dự án Zimbo.exe**. Hãy tự đọc và làm các bước dưới đây; **không yêu cầu người dùng soạn thêm prompt, gửi thêm một câu lệnh khởi động hoặc tải lại chính file này**. Nếu họ có câu hỏi/tác vụ mới, ưu tiên thực hiện tác vụ đó sau khi nạp các nguồn cần thiết.

**Nhận diện dự án và nhánh:**
- Repository: `Dev-GiaPhu/Zimbo.exe` (private, cần GitHub connector/quyền truy cập).
- `main`: **chỉ** dự án Unity thật, code, scene, prefab, asset và build. **Tuyệt đối không đẩy file chuyên dụng AI lên main**, không tự merge/cherry-pick/rebase nhánh tài liệu hay bộ nhớ vào đó.
- `ai-context`: GDD, quy tắc làm việc, Context kỹ thuật, tiến độ, roadmap và tài liệu bàn giao **chính thức**.
- `feature/ai-project-memory`: kho **sự kiện hội thoại và các thao tác AI quan sát được** tại `AI-Memory/`; không lưu bản sao GDD/Context/Rules hay coi tóm tắt là transcript nguyên gốc.

**Quy trình tự thực hiện, theo thứ tự:**
1. Truy cập [GDD chính thức](https://github.com/Dev-GiaPhu/Zimbo.exe/blob/ai-context/ZIMBO_GAME_DESIGN_DOCUMENT.md), đọc bản mới nhất trên `ai-context` (đặc biệt §0A, §15, §188 và các bổ sung cuối). GDD nói **game muốn trở thành gì**, không chứng minh đã code hoặc test Unity.
2. Truy cập [Quy tắc AI chính thức](https://github.com/Dev-GiaPhu/Zimbo.exe/blob/ai-context/AI_PROJECT_WORKING_RULES.md); áp dụng toàn bộ, nhất là §§10–10C về bảo vệ `main`, phân chia ba nhánh, quyền ghi và quy trình một lượt chat/một commit bộ nhớ. **Không tìm bản quy tắc thứ hai ở nhánh memory**.
3. Đọc hồ sơ này về hiện trạng game, code, tiến độ và các quyết định; ưu tiên bổ sung mới nhất thay cho đoạn lịch sử đã bị đính chính. Với code, ưu tiên bản Unity local mới nhất do người dùng cung cấp khi khác với GitHub.
4. Truy cập [chỉ mục bộ nhớ](https://github.com/Dev-GiaPhu/Zimbo.exe/blob/feature/ai-project-memory/AI-Memory/MEMORY_INDEX.md), `project.json`, `indexes/sessions.json` nếu tồn tại, rồi các `conversations/**/session.json`, `events.jsonl`, `segments/*.jsonl`, và `objects/sha256/` thực sự có liên quan. Giữ đúng `session_id`, `turn_id`, thứ tự, thời gian, sự kiện công cụ và tệp. **Nếu không có dữ liệu phiên đã ghi, phải nói rõ chưa có để truy xuất; không bịa lịch sử**.
5. Nếu không có kết nối/quyền đọc GitHub, sử dụng trung thực nội dung của file bàn giao này; nêu nguồn nào chưa được đọc. **Chỉ khi thiếu tài liệu thiết yếu cho tác vụ** mới đề nghị người dùng gửi đúng file đó. Không tự tuyên bố đã đọc tài liệu trên GitHub hay đồng bộ bộ nhớ.
6. Phân biệt **[ĐÃ CHỐT GDD]**, **[ĐÃ GỬI CODE]**, **[ĐÃ COMMIT]**, **[ĐÃ TEST UNITY]**, **[CHƯA TEST]** và **[CHƯA CHỐT]**; không hỏi lại điều đã chốt, không tự thay đổi gameplay/asset hoặc nhánh ngoài quyền được cấp.
7. **Khi có bộ ghi tích hợp và quyền lưu hợp lệ**, lưu nguyên văn thông điệp user, câu trả lời AI sau khi hoàn tất, tool calls/results, file và metadata có thể thu thập, thành **đúng một commit trên nhánh bộ nhớ cho mỗi lượt hoàn chỉnh** theo §§10A–10C. Một prompt hoặc GitHub connector **không tự thu thập được mọi tin nhắn và kết quả tool của ChatGPT chính thức**; không được báo đã tự động lưu nếu chưa có adapter ghi sau final và xác minh SHA commit/push.
8. Sau khi nạp nguồn, **tiếp tục trực tiếp công việc người dùng giao**; không yêu cầu họ viết thêm lời bàn giao. Nếu phù hợp, báo ngắn file/nhánh nào thật sự đọc được và phần lịch sử còn thiếu.

**Quy tắc tối cao:** `main` không chứa các file chỉ phục vụ AI; các yêu cầu về việc ghi lên `main` phải qua xác nhận riêng, chặt chẽ về repository, branch, file, diff và rủi ro; không thể hợp thức hóa việc đưa tài liệu/bộ nhớ AI vào `main`. Hướng dẫn này chỉ là quy trình tiếp nhận, **không tự cấp quyền GitHub**.

> **MỤC ĐÍCH:** Đây là hồ sơ bàn giao **KỸ THUẬT** và trạng thái kiểm thử cho mọi chat về Zimbo.exe. Khi chuyển chat hoặc đề xuất hệ thống mới, **PHẢI đọc cả `ZIMBO_GAME_DESIGN_DOCUMENT.md` trên nhánh `ai-context` để hiểu game ĐANG HƯỚNG TỚI GÌ**; sau đó đọc hồ sơ này để biết dự án ĐANG CÓ GÌ, và đọc roadmap để biết CÒN LÀM GÌ. GDD là nguồn thiết kế, không được lấy code hiện có thay thế ý định game của người dùng. Đọc đúng code/asset mới nhất; GitHub có thể lạc hậu so với Unity cục bộ.
>
> **PHẠM VI QUYỀN GHI GITHUB (CỰC KỲ QUAN TRỌNG):** Người dùng đã cho phép AI cập nhật GDD sống **ZIMBO_GAME_DESIGN_DOCUMENT.md**, hồ sơ **ZIMBO_PROJECT_CONTEXT.md** và, khi được yêu cầu cập nhật luật chung, **AI_PROJECT_WORKING_RULES.md** — tất cả **CHỈ trên nhánh `ai-context`**. Mọi **tài liệu điều hành AI** (quy tắc, hồ sơ, tiến độ, bàn giao, changelog ngữ cảnh, checklist AI) nếu được cho phép tạo/cập nhật cũng **chỉ được commit trên `ai-context`**; còn **sự kiện hội thoại, tệp gốc và nhật ký công cụ** chỉ thuộc nhánh bộ nhớ được chỉ định theo §§10A–10C của Rules, **KHÔNG BAO GIỜ** trên `main` hoặc bất kỳ nhánh gameplay/feature đang làm. Việc này không mở rộng quyền ghi tùy ý lên file khác. Không sửa gameplay/Editor/code/asset trên GitHub; gửi **nguyên file trực tiếp trong chat** để người dùng tự áp dụng.
>
> **CẬP NHẬT HỒ SƠ TRONG PHẠM VI ĐƯỢC PHÉP:** Với lựa chọn/đính chính GDD, đọc bản mới nhất và cập nhật **ZIMBO_GAME_DESIGN_DOCUMENT.md** cùng bản tóm tắt trong **ZIMBO_PROJECT_CONTEXT.md** trên `ai-context`. Với tình trạng code/kiểm thử hoặc thay đổi kỹ thuật, cập nhật **ZIMBO_PROJECT_CONTEXT.md**. Nếu người dùng yêu cầu sửa luật dùng chung, cập nhật **AI_PROJECT_WORKING_RULES.md trên `ai-context`**. Không ghi bất kỳ tài liệu AI nào vào `main`/nhánh người dùng đang làm; không cập nhật file khác nếu chưa được ủy quyền. Không có khả năng tự cập nhật ngoài phiên làm việc hoặc thiếu công cụ; nếu không cập nhật được, báo rõ và đưa nội dung cần đồng bộ.

> **CẬP NHẬT 13/12/2026:** Hiện trạng thực tế mới nhất của dự án (v1.0.0 đã phát hành) nằm ở mục cuối **“13/12/2026 — ĐỐI CHIẾU MAIN v1.0.0”**. Danh mục **toàn bộ tính năng đang có** nằm ngay sau đó ở mục **“13/12/2026 — DANH MỤC TÍNH NĂNG ĐẦY ĐỦ”**. Các thay đổi của **v1.1.0 và v1.2.0** (kiểm tra phiên bản khi kết nối, PvP, chế độ Admin...) nằm ở mục **“14/12/2026 — CẬP NHẬT TỪ `main`: PHIÊN BẢN 1.1.0 VÀ 1.2.0”**. Đọc các mục này trước khi tin các ảnh chụp hiện trạng cũ ở §A, §D, §F. Lộ trình sau v1.2.0 (phát hành itch.io/Steam, các bản 1.3.0 trở đi) nằm ở mục **“LỘ TRÌNH SAU v1.2.0”** cuối `ZIMBO_UNITY_IMPLEMENTATION_ROADMAP_V1.md`.

## A0. GDD v1.0 KHUNG ĐÃ CHỐT — ĐIỂM KHỞI ĐỘNG CHAT MỚI (01/11/2026)

**[LỊCH WORLD CHÍNH THỨC — CẬP NHẬT ƯU TIÊN 02/11/2026]** Người dùng đã chốt **“GDD — Độ dài tháng trong lịch World: A. Lịch dương thực tế, tháng 28/29/30/31 ngày và năm nhuận”**. Phần **ngày/tháng/năm dùng lịch dương Gregory thật**: tháng 1,3,5,7,8,10,12 có 31 ngày; tháng 4,6,9,11 có 30 ngày; tháng 2 có 28 hoặc 29 ngày nếu nhuận; năm chia hết cho 4 thì nhuận, trừ chia hết 100, nhưng chia hết 400 vẫn nhuận. **Chỉ quy luật trăng tròn/Blood Moon là cách điệu**: đúng một đêm chung mỗi tháng, chọn ngẫu nhiên ngày 14,15,16. UI World đã chốt hiện ngày và tháng. **Chưa chốt** năm và ngày bắt đầu World, có hiển thị năm không, cách gắn ngày chọn 14–16 với Save/Load. GDD đã cập nhật, chưa code/test Unity.

**[QUY TẮC LỊCH TRĂNG MỚI NHẤT — ƯU TIÊN 02/11/2026]** Người dùng đã **đính chính dứt khoát**: **“chỉ 1 ngày trăng tròn và đó cũng là trăng máu chứ không chia khái niệm như thế”**. Mỗi tháng World theo **lịch dương cách điệu** chỉ có **một đêm trăng tròn và chính đêm đó là Blood Moon**, rơi vào **một trong các ngày 14, 15, 16** theo ghi chú mới nhất. **KHÔNG TÁCH** ngày trăng tròn 13–17 và ngày Blood Moon 14–16, **KHÔNG CÓ** độ lệch giữa hai sự kiện, **KHÔNG** có trăng tròn bình thường riêng trong tháng. Những câu lịch sử dưới đây còn nhắc “Blood Moon sớm/muộn so với trăng tròn”, hai mốc ngày hoặc 13–17 **đều đã bị ghi đè và không được coi là yêu cầu hiện hành**. Giữ cơ chế Blood Moon một đêm từ tối đến sáng, dấu hiệu môi trường + tab nhỏ, spawn liên tục + các đợt tăng, buff HP/sát thương/tốc độ cho toàn bộ Zimbo, đến sáng mất buff nhưng Zimbo còn sống ở lại, HP giữ tỷ lệ khi thay MaxHP. **ĐÃ CHỐT BỔ SUNG:** ngày 14, 15 hoặc 16 được **chọn ngẫu nhiên riêng từng tháng World**, không tách trăng tròn và Blood Moon; thuật toán/ngẫu nhiên có trọng số, seed/Save-Load và số ngày/năm chưa chốt. **Không có code/test Unity mới; không sửa main.**



**Trạng thái thật (sau Q188 A):** **GDD v1.0 đã chốt khung thiết kế** trên nhánh ai-context, bao gồm cả HouseCell/Crafting và ba trụ cột (§§111,123,175,180,187–188). **Backlog §188.4 chưa chốt chi tiết**; **Game V1 chưa có bằng chứng đã hoàn thành hoặc test đầy đủ Unity**. Các hội thoại về Unity/gameplay cần theo phần kỹ thuật của hồ sơ, không trộn trạng thái đã duyệt GDD với tình trạng code.

**Quy trình sau khi chốt khung GDD v1.0:** (1) đọc bản GDD v1.0 ở ai-context, đặc biệt §§0A,15,188, rồi đọc hồ sơ kỹ thuật này; (2) ưu tiên yêu cầu thực tế của người dùng (code, kiểm thử, thiết kế, rà soát backlog), **không tự phát Q189 hay chuỗi trắc nghiệm**; (3) chủ động nhận diện và hỏi một câu thiết kế quan trọng khi nó giúp hoàn thiện GDD, **không chỉ khi thiếu quyết định đang cản code**, cho phép Khác/Chưa quyết định/Ghi chú và ưu tiên lời sửa của người dùng, tránh hỏi dồn hoặc hỏi lặp; (4) đồng bộ thay đổi được duyệt vào GDD và Context với commit thật trên ai-context; (5) không tự áp đặt thông số cân bằng, asset/prefab, NPC, quest hoặc thay gameplay đã chốt.

**ĐÍNH CHÍNH QUY TRÌNH GDD NGÀY 01/11/2026 — XÁC NHẬN TRỰC TIẾP:** Người dùng nói: “không, nếu cần thiết thì cứ hỏi để củng cố GDD hoàn thiện nhất chứ”. **Q188 A chỉ chốt khung GDD v1.0, không đóng quyền chủ động hỏi để làm thiết kế hoàn chỉnh hơn.** AI cần tự nhận ra các khoảng trống thiết kế quan trọng, hỏi từng vấn đề có giá trị (kể cả chưa trực tiếp cản triển khai), với lựa chọn nhanh, Khác/Chưa quyết định và Ghi chú; không hỏi lặp, không bịa quyết định, không biến thành chuỗi Q189 bắt buộc. Khi người dùng yêu cầu làm code/tác vụ rõ ràng, ưu tiên thực hiện và chỉ hỏi nếu đáng giá, không làm gián đoạn vô ích. Đây là thay đổi cách phối hợp, **không đổi cơ chế gameplay đã chốt và không chứng minh có code mới**.

**BỔ SUNG THIẾT KẾ SAU Q188 — BLOOD MOON VÀ TRĂNG TRÒN (01/11/2026):** Người dùng đã chọn **C — Chu kỳ có dao động ngẫu nhiên** và ghi chú **“như ngày rằm vậy á theo trăng tròn”**, rồi **làm rõ chọn B: “Có thể sớm hoặc muộn vài đêm quanh trăng tròn”**. **ĐÃ CHỐT:** lịch trăng tròn là mốc chu kỳ; **Blood Moon có thể lệch sớm hoặc muộn vài đêm**, không bắt buộc đúng đêm trăng tròn, và dao động là ở thời điểm Blood Moon quanh mốc trăng tròn (không tự gán cho độ dài chu kỳ trăng). Phụ lục A của GDD v1.0 đã cập nhật. **ĐÃ CHỐT BỔ SUNG Ở CÁC GHI CHÚ TIẾP THEO:** mỗi kỳ trăng tròn chắc chắn có một Blood Moon; cảnh báo bằng dấu hiệu môi trường rồi tab thông báo nhỏ khi trời bắt đầu tối; mỗi đợt kéo dài trọn đêm từ tối đến sáng. **VẪN CHƯA CHỐT:** số ngày mỗi chu kỳ, giới hạn lệch, hiệu ứng môi trường cụ thể, Save/Load; nhịp spawn đã được chốt sau đó: liên tục kết hợp các đợt tăng mạnh. Giữ §176 nguy hiểm tăng dần theo ngày, Blood Moon là đỉnh. Đây chỉ là quyết định GDD; **không chứng minh đã có code/test**, không sửa gameplay/main.

**CẢNH BÁO BLOOD MOON — ĐÃ CHỐT C + GHI CHÚ NGÀY 01/11/2026:** Người dùng chọn **“C. Dấu hiệu môi trường rồi cảnh báo rõ ràng”** và ghi chú **“Hiện thông báo chỉ là 1 tab nhỏ không ảnh hưởng người chơi khi trời bắt đầu tối”**. **ĐÃ CHỐT:** dấu hiệu môi trường trước; khi trời bắt đầu tối của dịp Blood Moon có **tab thông báo nhỏ, không gián đoạn hoặc cản điều khiển gameplay**, nhất quán HUD tối giản (§182). Không tự hiển thị tab mỗi đêm thường. **CHƯA CHỐT:** dấu hiệu nào, báo sớm bao lâu, vị trí/thời lượng/tab animation, thời điểm chính xác và xử lý trong nhà. **THỜI LƯỢNG ĐÃ CHỐT:** Blood Moon diễn ra trọn một đêm, từ tối đến sáng (phương án A). **TẦN SUẤT ĐÃ CHỐT:** Mỗi kỳ trăng tròn có chính xác một Blood Moon; ngày xảy ra có thể dao động. Đây chỉ là cập nhật design trong Phụ lục A, **không có code/test Unity mới**.

**THỜI LƯỢNG BLOOD MOON — ĐÃ CHỐT A NGÀY 01/11/2026:** Người dùng trả lời **“GDD — Thời lượng Blood Moon: A. Trọn một đêm, từ tối đến sáng”**. Thiết kế mới tại **Phụ lục A GDD v1.0**: một đợt Blood Moon **kéo dài toàn bộ một đêm**, bắt đầu khi trời tối, kết thúc khi trời sáng; không ngắn một phần đêm hay kéo dài liên tục nhiều đêm. Dấu hiệu môi trường trước, **tab cảnh báo nhỏ không cản gameplay** khi trời bắt đầu tối vẫn giữ nguyên. **CHƯA CHỐT:** độ dài ngày/đêm, giờ cụ thể và cách thoát trạng thái Blood Moon. **ĐÃ CHỐT:** mỗi kỳ trăng tròn có đúng một Blood Moon; nhịp spawn đã chốt C: liên tục kết hợp các đợt tăng mạnh. Không suy ra đã code/test hoặc sửa bất kỳ gameplay/scene/asset nào. Chỉ cập nhật `ai-context`.

**BỔ SUNG GDD BLOOD MOON — ĐÃ CHỐT TẦN SUẤT VÀ ĐỘ NGUY HIỂM:** Người dùng chọn **A: Mỗi kỳ trăng tròn có đúng một Blood Moon**, đêm sự kiện lệch sớm/muộn vài đêm, kéo dài từ tối tới sáng, thông báo môi trường rồi tab nhỏ không ngắt gameplay. Sau đó người dùng chọn **E/Khác nhưng ghi chú rõ chọn kết hợp A và B** về độ khó: (A) **chủ yếu tăng số lượng và tần suất xuất hiện của Zimbo**; (B) **chủ yếu tăng sức mạnh của Zimbo hiện có (HP, sát thương, tốc độ)**. **Không mặc định thêm biến thể đặc biệt chỉ trong Blood Moon**; vẫn giữ V1 có nhiều biến thể Zimbo theo §117. Chưa chốt trị số cân bằng, số ngày chu kỳ trăng, biên độ lệch, giới hạn spawn, nhịp spawn, seed và Save/Load. **Câu hỏi nhịp spawn đã chốt C:** liên tục kết hợp các đợt tăng mạnh; xem ghi nhận mới ngay dưới. **Câu hỏi kế tiếp:** khi bình minh đến, Zimbo còn sống từ Blood Moon sẽ ở lại/mất buff, ở lại/giữ buff, hay biến mất? Quyết định thiết kế, **chưa code/test Unity**. Nhánh `main` không thay đổi.

**NHỊP SINH ZIMBO TRONG BLOOD MOON — ĐÃ CHỐT C (01/11/2026):** Người dùng chọn trực tiếp **“C. Liên tục kết hợp các đợt tăng mạnh”**. **ĐÃ CHỐT:** suốt Blood Moon có nhịp sinh Zimbo nền **liên tục, tần suất/mật độ cao hơn thường**, đồng thời **xen kẽ các đợt tăng mạnh số lượng**; các đợt tăng không thay thế dòng sinh nền. Kết hợp quyết định A+B trước đó: Zimbo đông/xuất hiện thường xuyên hơn và tăng HP, sát thương, tốc độ; không mặc định thêm biến thể riêng cho Blood Moon. **CHƯA CHỐT:** giới hạn số Zimbo, khoảng cách giữa đợt, lượng quái mỗi đợt, hệ số buff, khoảng cách spawn/điều kiện, và cách chuyển chỉ số HP khi kết thúc buff. **ĐÃ CHỐT CÂU HỎI TRỜI SÁNG — A:** Zimbo còn sống vẫn tồn tại nhưng mất buff Blood Moon, trở lại chỉ số bình thường có tính độ khó theo ngày. Đây là quyết định thiết kế GDD v1.0 Phụ lục A, chưa triển khai/test Unity. Không sửa main/gameplay.

**SAU BLOOD MOON: ZIMBO TỒN TẠI NHƯNG MẤT BUFF — ĐÃ CHỐT A (01/11/2026):** Người dùng chọn trực tiếp **“GDD — Xử lý Zimbo sau Blood Moon: A. Tồn tại nhưng trở lại sức mạnh bình thường”**. Đã ghi vào **Phụ lục A GDD v1.0**: khi trời sáng, dừng nhịp spawn và các đợt tăng mạnh riêng Blood Moon; **Zimbo còn sống từ sự kiện không bị xóa**, trở về các chỉ số bình thường theo loại Zimbo và **độ nguy hiểm đã tăng theo ngày** (§176), không giữ buff tăng HP/sát thương/tốc độ Blood Moon. **Chưa chốt** cách chuyển HP hiện tại khi MaxHP thay đổi; không mặc định chữa đầy HP, reset về chỉ số ngày đầu hay loại bỏ Zimbo. **CÂU HỎI NÀY ĐÃ CHỐT A SAU ĐÓ:** buff Blood Moon áp dụng cho toàn bộ Zimbo đang sống, kể cả Zimbo xuất hiện trước đêm; xem bản ghi mới ngay dưới. Chưa có bằng chứng code/test Unity; không sửa `main`.

**PHẠM VI BUFF BLOOD MOON — ĐÃ CHỐT A (01/11/2026):** Người dùng xác nhận **“GDD — Phạm vi tăng sức mạnh Zimbo khi Blood Moon bắt đầu: A. Tất cả Zimbo đang sống đều được tăng sức mạnh”**. Phụ lục A GDD v1.0 cập nhật: buff Blood Moon (HP tối đa, sát thương, tốc độ) áp dụng cho **tất cả Zimbo đang sống khi bắt đầu sự kiện**, không phân biệt sinh trước Blood Moon hay mới sinh trong sự kiện. Đến sáng mọi Zimbo còn sống **tiếp tục tồn tại nhưng trở về chỉ số thường theo độ khó theo ngày**, không tự xóa hay tự chữa đầy HP. **ĐÃ CHỐT Ở GHI CHÚ TIẾP THEO:** giữ nguyên tỷ lệ phần trăm HP khi MaxHP tăng/giảm do Blood Moon. **CHƯA CHỐT:** xử lý Zimbo trong Chunk unload/Save-Load, hệ số buff và quy tắc làm tròn. Đây là thiết kế chưa code/test; chỉ cập nhật docs trên `ai-context`, không thay đổi gameplay/`main`.

**HP ZIMBO KHI BUFF BLOOD MOON THAY ĐỔI — ĐÃ CHỐT A (01/11/2026):** Người dùng trả lời **“GDD — HP Zimbo khi buff Blood Moon thay đổi: A. Giữ tỷ lệ phần trăm HP”**. **ĐÃ CHỐT:** mỗi lần buff Blood Moon tăng MaxHP và khi bình minh gỡ buff làm MaxHP trở lại mức bình thường theo loại Zimbo/độ khó theo ngày, **giữ nguyên tỷ lệ HP hiện tại/MaxHP** (ví dụ tỷ lệ 50% vẫn là 50% sau chuyển đổi), **không tự hồi đầy máu**. Quan hệ HP mới = (HP cũ / MaxHP cũ) × MaxHP mới khi MaxHP hợp lệ; Zimbo đã hết HP không được hồi sinh do chuyển buff. **CHƯA CHỐT:** hệ số buff, số nguyên/làm tròn HP và xử lý trường hợp biên Unity. Ghi tại **Phụ lục A GDD v1.0**; chưa có code/test. **CÂU HỎI HIỂN THỊ TRĂNG ĐÃ CÓ GHI CHÚ MỚI:** UI phải hiện ngày/tháng World, trăng tròn liên hệ mốc 15 và 30 có thể lệch 1–2 ngày; chưa rõ lịch hai kỳ hay một kỳ trăng tròn trong tháng. Xem ghi chú bổ sung tiếp theo. Không sửa gameplay/`main`.

**HIỂN THỊ LỊCH WORLD / TRĂNG TRÒN — LỰA CHỌN D + GHI CHÚ 01/11/2026:** Người dùng chọn “GDD — Hiển thị chu kỳ trăng: D. Khác / Chưa quyết định” và ghi chú **“UI game sẽ hiện ngày tháng thế giới trong game và trăng tròn tương ứng với ngày 15 và 30 có thể lệch 1-2 ngày”**. **ĐÃ XÁC NHẬN:** giao diện hiện **ngày/tháng của World trong game**; người dùng nêu hai mốc **15 và 30**, với mốc trăng tròn có thể lệch **1–2 ngày**. **CHƯA LÀM RÕ:** hai mốc là hai kỳ trăng tròn trong một tháng hay ý nghĩa lịch khác; không tự định nghĩa tháng 30 ngày hoặc cho rằng hai lần trăng tròn mỗi tháng. Điều này ảnh hưởng trực tiếp quyết định **mỗi kỳ trăng tròn có một Blood Moon**. Phân biệt lệch 1–2 ngày quanh mốc 15/30 của trăng tròn với việc Blood Moon có thể đến sớm/muộn vài đêm so với trăng tròn, đã chốt từ trước. Chưa xác nhận vẽ các pha trăng ngoài World, hiển thị ở HUD hay menu, lịch dài bao nhiêu ngày/tháng, hay quy tắc Save/Load. **ĐÃ CHỐT SAU ĐÓ:** chỉ một kỳ trăng tròn mỗi tháng World (phương án B), ngày cụ thể cần xác nhận vì người dùng chưa chắc trăng tròn ngoài đời vào ngày nào. Xem ghi chú bổ sung kế tiếp. Đây là GDD, chưa code/test Unity; chỉ cập nhật `ai-context`, không sửa `main`.

**LỊCH TRĂNG / WORLD — ĐÃ CHỐT MỘT KỲ TRĂNG TRÒN MỖI THÁNG, NGÀY CHƯA CHỐT (01/11/2026):** Người dùng trả lời **“GDD — Ý nghĩa ngày 15 và 30 trong lịch trăng: B. Một kỳ trăng tròn mỗi tháng, quanh ngày 15 hoặc 30. Ghi chú: tôi không chắc nhưng ngày trăng tròn thật thì nó ngày nào”**. **ĐÃ CHỐT:** UI hiện ngày/tháng World; mỗi tháng World chỉ có **một kỳ trăng tròn**, không hai, và theo cơ chế đã duyệt có **một Blood Moon mỗi kỳ trăng tròn**, có thể lệch vài đêm. **THÔNG TIN THIÊN VĂN GIẢI THÍCH CHO NGƯỜI DÙNG, KHÔNG ÉP THIẾT KẾ:** pha trăng quay vòng khoảng 29,5 ngày; ngày trăng tròn gần ngày 15–16 **âm lịch**, ngày 29–30 âm lịch gần **trăng mới**, còn trăng tròn có thể rơi bất kỳ ngày dương lịch. Nguồn: NASA Moon Phases và USNO Moon Phases. **CHƯA CHỐT:** lịch World mô phỏng tháng âm 29/30 ngày và trăng tròn 15–16, hay dùng lịch World riêng với ngày trăng tròn thay đổi; chưa tự quyết quy tắc 1–2 ngày lệch mốc trăng. **ĐÃ CHỐT LỊCH DƯƠNG Ở LỰA CHỌN SAU:** ghi chú “lịch dương” được ưu tiên hơn nhãn C/Khác; xem bản ghi mới bên dưới. **CẦN LÀM RÕ:** lịch trăng mô phỏng thiên văn hay giữ một trăng tròn mỗi tháng game. GDD v1.0 Phụ lục A đã cập nhật; đây không phải code/test, chỉ ghi `ai-context`, không thay đổi `main`.

**LỊCH WORLD — ĐÃ CHỐT LỊCH DƯƠNG (01/11/2026):** Người dùng chọn **“GDD — Cách tính lịch World: C. Khác / Chưa quyết định. Ghi chú: lịch dương”**. **Ghi chú tự do ưu tiên hơn chữ C**: ngày/tháng trong UI của World dùng **lịch dương**, không chọn lịch âm làm hệ lịch chính. **GIỮ NGUYÊN CHO TỚI KHI ĐƯỢC SỬA RÕ:** mỗi tháng World có một kỳ trăng tròn; mỗi kỳ trăng tròn có một Blood Moon, đêm có thể lệch quanh mốc trăng tròn. **LƯU Ý THIẾT KẾ:** trăng tròn thực tế lặp khoảng 29,53 ngày, nên khi chạy độc lập trên lịch dương có thể có tháng 0 hoặc 2 lần trăng tròn; không được tự áp đặt điều này lên game hay âm thầm bỏ quy tắc một kỳ/tháng. **ĐÃ CHỐT TIẾP THEO (02/11/2026):** chọn **lịch dương cách điệu, bảo đảm đúng một trăng tròn mỗi tháng World**, không dùng chu kỳ thiên văn độc lập có tháng 0/2 trăng tròn; xem ghi chú mới phía dưới. **CHƯA CHỐT:** lịch Gregorian đầy đủ / năm nhuận, ngày trăng tròn trong tháng, độ dao động 1–2 ngày và seed/Save-Load. Chỉ cập nhật GDD và Project Context trên `ai-context`; chưa code/test Unity, không sửa `main`.

**LỊCH DƯƠNG CÁCH ĐIỆU — ĐÃ CHỐT B (02/11/2026):** Người dùng trả lời **“GDD — Chu kỳ trăng trên lịch dương: B. Lịch dương cách điệu, đúng một trăng tròn mỗi tháng World”**. **ĐÃ CHỐT:** UI ngày/tháng theo lịch dương của World, **mỗi tháng World chính xác một kỳ trăng tròn** bất kể độ dài tháng; không theo cơ chế thiên văn tạo tháng 0 hay 2 kỳ. Mỗi kỳ trăng tròn có một Blood Moon, ngày Blood Moon vẫn có thể lệch sớm/muộn vài đêm so với trăng tròn; diễn ra trọn một đêm; mọi quyết định về cảnh báo, spawn, buff và HP giữ nguyên. **ĐÃ CHỐT SAU ĐÓ:** trăng tròn có mốc ngày 15 với dao động sớm/muộn tối đa 2 ngày (ngày 13–17) trong mỗi tháng World; xem ghi chú mới ngay dưới. **CHƯA CHỐT:** cách chọn ngày/phân phối, độ lệch riêng của đêm Blood Moon, seed/Save-Load, tháng/năm/năm nhuận. Đây chỉ là GDD, chưa có code/test; không sửa `main`.

**NGÀY TRĂNG TRÒN — ĐÃ CHỐT A, QUANH NGÀY 15 ± 1–2 NGÀY (02/11/2026):** Người dùng trả lời **“GDD — Ngày trăng tròn trong tháng World: A. Quanh ngày 15, lệch 1–2 ngày”**. **ĐÃ CHỐT:** lịch dương cách điệu, UI World hiển thị ngày/tháng; **mỗi tháng đúng một trăng tròn trong khoảng ngày 13–17**, lấy ngày 15 làm mốc (có thể rơi ngay ngày 15). **Không còn coi ngày 30 là mốc trăng tròn thứ hai.** Mỗi kỳ trăng tròn có đúng một Blood Moon nhưng **đêm Blood Moon được phép lệch sớm/muộn quanh trăng tròn theo quy tắc riêng**, chưa có biên độ cụ thể; không nhập nhằng ±2 ngày của trăng tròn với độ lệch sự kiện. **CHƯA CHỐT:** phương pháp chọn ngày 13–17, seed/Save-Load, số ngày/năm và năm nhuận, biểu diễn trăng trên trời, độ lệch tối đa của đêm Blood Moon. **ĐÃ NHẬN ĐÍNH CHÍNH C + GHI CHÚ SAU ĐÓ:** Blood Moon rơi vào một đêm ngày 14–16 mỗi tháng World; không áp dụng mặc định ±2 đêm, xem ghi chú mới ở dưới. Đây là quyết định thiết kế GDD Phụ lục A, chưa code/test; chỉ cập nhật `ai-context`, không sửa `main`.

**[LỊCH SỬ/ĐÍNH CHÍNH — CHỈ MỘT ĐÊM TRĂNG TRÒN CHÍNH LÀ BLOOD MOON, 02/11/2026]** Người dùng lần đầu nói **“14-16”** cho Blood Moon sau lựa chọn A/±2 đêm, rồi đổi sang C/“14-16”; sau đó **sửa rõ hơn**: **“chỉ 1 ngày trăng tròn và đó cũng là trăng máu chứ không chia khái niệm như thế”**. Do đó mỗi tháng World có **chính xác một đêm trăng tròn/Blood Moon**, rơi vào **ngày 14, 15 hoặc 16** (không phải 3 đêm, không phải hai lịch). Các đoạn cũ nói ngày trăng tròn 13–17, đêm Blood Moon 14–16 và khoảng lệch của chúng đã **hết hiệu lực**; không hỏi lại về cách ghép hai ngày. Giữ ngày/tháng World theo lịch dương cách điệu; mọi cơ chế Blood Moon gameplay đã chốt không đổi. **CÂU HỎI ĐÃ TRẢ LỜI A:** chọn ngẫu nhiên một đêm 14/15/16 mỗi tháng; câu hỏi kế tiếp về độ dài các tháng theo lịch dương. Quyết định GDD; chưa code/test Unity; chỉ ghi `ai-context`.

**BLOOD MOON — ĐÃ CHỐT NGẪU NHIÊN NGÀY 14–16 MỖI THÁNG (02/11/2026):** Người dùng trả lời **“GDD — Cách chọn ngày trăng tròn/Blood Moon: A. Ngẫu nhiên một ngày trong 14–16 mỗi tháng”**. Quy tắc hiện hành: **mỗi tháng World theo lịch dương cách điệu có một đêm trăng tròn cũng chính là Blood Moon**, ngẫu nhiên rơi vào **ngày 14, 15 hoặc 16**. Không tách thành 2 sự kiện, không lệch ngày trăng tròn so với Blood Moon, không có 3 đêm liên tục. Ngày chọn phải ổn định cho tháng và World khi lưu/tải, không tự roll lại; chi tiết thuật toán seed/RNG/phân phối xác suất chưa chốt. Giữ nguyên thời lượng từ tối đến sáng, cảnh báo môi trường + tab nhỏ, nhịp spawn và toàn bộ buff/HP đã chốt. **ĐÃ CHỐT SAU ĐÓ:** lịch dương Gregory có tháng dài 28/29/30/31 ngày và năm nhuận thực tế; chỉ lịch trăng/Blood Moon là cách điệu. Câu hỏi tiếp theo là ngày khởi đầu World. Chưa code/test Unity, chỉ cập nhật hai tài liệu trên nhánh `ai-context`, không sửa `main`.

**ĐỘ DÀI THÁNG VÀ NĂM NHUẬN — ĐÃ CHỐT A (02/11/2026):** Người dùng chọn **“GDD — Độ dài tháng trong lịch World: A. Lịch dương thực tế, tháng 28/29/30/31 ngày và năm nhuận”**. Trong GDD Phụ lục A, **ngày/tháng/năm của World theo lịch dương Gregory đầy đủ**, tháng có đúng số ngày như thật, tháng 2 có 29 ngày trong năm nhuận và năm nhuận theo quy tắc chia hết cho 4/100/400. **Chỉ cơ chế trăng tròn/Blood Moon là cách điệu** — mỗi tháng một đêm trăng tròn đồng thời Blood Moon ngẫu nhiên ngày 14/15/16, không tách hai sự kiện, không mô phỏng chu kỳ trăng độc lập 29,5 ngày. UI phải hiển thị ngày/tháng World; chưa chốt có hiển thị năm. **ĐÃ CHỐT BỔ SUNG:** mọi World mới bắt đầu đúng ngày/tháng 01/01; **năm khởi đầu chưa chốt**, xem phần cập nhật mới bên dưới. **Chưa chốt:** thời lượng 1 ngày game, phân bố xác suất chọn 14–16 và Seed/Save/Load. **CÂU HỎI TIẾP:** năm khởi đầu của World mới. Đây là GDD đã duyệt, chưa có code/test Unity; không thay đổi `main`.

**WORLD MỚI BẮT ĐẦU 01/01 — ĐÃ CHỐT A (02/11/2026):** Người dùng chọn **“GDD — Ngày bắt đầu World mới: A. Cố định ngày 1/1, năm khởi đầu chốt riêng”**. **QUY TẮC NGÀY/THÁNG:** Tất cả World mới có ngày/tháng ban đầu **01/01**, không chọn ngẫu nhiên hoặc để Player chọn ngày/tháng; **năm đầu đã được chốt ở quyết định mới nhất là 2050, nên ngày bắt đầu đầy đủ là 01/01/2050**. Thời gian World theo lịch dương Gregory với số ngày tháng 28/29/30/31 và năm nhuận; ngày tháng không phụ thuộc thời gian máy tính. Tháng 1 và mỗi tháng tiếp theo đều có một đêm trăng tròn chính là Blood Moon, chọn ngẫu nhiên **14, 15 hoặc 16**, giữ ổn định sau Save/Load; không khởi phát Blood Moon do chỉ riêng ngày đầu 01/01. Khi vào lại World đã lưu thì tiếp tục lịch đã lưu, **không reset về 01/01**. **ĐÃ CHỐT BỔ SUNG:** năm đầu World **2050**, sửa lựa chọn 2026 trước đó; xem ghi chú mới ở dưới. **CHƯA CHỐT:** giờ khởi đầu trong ngày, có hiển thị năm trong UI không, phân phối xác suất 14–16, Save/Load và độ dài ngày đêm. **CÂU HỎI TIẾP:** giờ khởi đầu World vào 01/01/2050. Chưa triển khai/test Unity; chỉ cập nhật GDD/Context nhánh `ai-context`, không sửa `main`.

**WORLD MỚI BẮT ĐẦU 01/01/2050 — ĐÍNH CHÍNH MỚI NHẤT, ĐÃ CHỐT D + GHI CHÚ (02/11/2026):** Người dùng lần đầu chọn **“B. Năm 2026, bắt đầu 01/01/2026”** và nói **“năm hiện tại của trò chơi”**, sau đó **đổi lại** bằng câu mới nhất **“GDD — Năm bắt đầu World mới: D. Khác / Chưa quyết định. Ghi chú: tôi muốn đổi lại là năm 2050”**. **CHỈ DÙNG QUY TẮC MỚI NHẤT: tất cả World mới khởi đầu vào 01/01/2050**, với **2050 là năm hiện tại ban đầu trong bối cảnh World**, **không phải năm thật của máy hoặc ngày tạo World**. Năm 2026 trước đó là lựa chọn **đã bị thay thế**, không phải năm khởi đầu game hiện hành. Thời gian World tiến theo lịch dương Gregory, tháng 2 năm 2050 có 28 ngày và năm nhuận kế tiếp là 2052; World đã lưu tiếp tục lịch đã lưu, không reset về 2050. Một kỳ trăng tròn chính là Blood Moon mỗi tháng vào ngẫu nhiên ngày 14–16, giữ quy tắc thời lượng, cảnh báo, AI/spawn và buff trước đó. **ĐÃ CHỐT NGAY SAU:** giờ khởi đầu **06:00 sáng ngày 01/01/2050**; xem ghi chú tiếp theo. **CHƯA CHỐT:** hiển thị năm/giờ trên UI, thời lượng một ngày World, trọng số chọn 14–16 và Seed/Save-Load. **CÂU HỎI TIẾP:** một ngày World kéo dài bao nhiêu phút thực? Chỉ thay GDD/Project Context nhánh `ai-context`, chưa code/test Unity, không sửa `main`.

**GIỜ BẮT ĐẦU WORLD MỚI — ĐÃ CHỐT A, 06:00 NGÀY 01/01/2050 (02/11/2026):** Người dùng trả lời **“GDD — Giờ bắt đầu World mới: A. 06:00 sáng”**. Mọi World mới bắt đầu **06:00 sáng ngày 01/01/2050** theo thời gian nội bộ World, không phụ thuộc giờ/ngày máy. Ngày tháng/năm theo lịch Gregorian với quy tắc năm nhuận thật; **chỉ lịch trăng cách điệu**, mỗi tháng một đêm trăng tròn chính là Blood Moon vào ngẫu nhiên ngày 14/15/16. World đã lưu tiếp tục ngày và **giờ** đã lưu khi Load, không reset về 06:00 hoặc 01/01/2050. **Không tự đồng nhất 06:00 với thời điểm bình minh**; giờ mặt trời mọc/lặn và ánh sáng ban đầu chưa chốt. **CHƯA CHỐT:** bao nhiêu phút thực tạo thành 24 giờ World; tỷ lệ ngày/đêm, UI hiển thị năm/giờ, phương pháp RNG/Seed/Save-Load. **CÂU HỎI TIẾP:** 1 ngày World dài 24, 48, 60 phút thực hay khác? Đây là GDD chưa có bằng chứng triển khai Unity; chỉ ghi trên nhánh `ai-context`, không sửa `main`.

**Điểm dừng cập nhật gần nhất:** **GDD v1.0 §188 — Q188 A ĐÃ CHỐT KHUNG, KHÔNG CÓ Q189 BẮT BUỘC** Q145 giữ Khác, Q149 chọn B, Q150 chọn A, Q151 chọn B, Q152 chọn Khác, Q153 chọn B, Q154 chọn B, Q155 chọn A, Q156 chọn A, Q157 chọn B, Q158 chọn A, Q159 chọn B, Q160 chọn Khác (tháo dỡ trước khi đặt lại), Q161 chọn A, Q162 chọn A, Q163 chọn C, Q164 chọn C + ghi chú (icon vật phẩm và thanh tiến độ trên khối Crafting), Q165 chọn A, Q166 chọn A, Q167 chọn B, Q168 chọn Khác (không có độ bền sử dụng), Q169 chọn B + ghi chú (độ bền sử dụng khác độ bền phá hủy), Q170 chọn B (HP trừ theo sát thương thực tế), Q171 chọn C (Player chủ động sửa, không tự hồi), Q172 chọn A (tốn nguyên liệu Crafting thông thường), Q173 chọn A (cùng loại nguyên liệu xây trạm), Q174 chọn A + ghi chú (chi phí sửa tỉ lệ HP thiếu × lượng từng nguyên liệu chế tạo trạm; làm tròn gần nhất), Q175 chọn B + ghi chú (trọng tâm chiến đấu với Zimbo, XP, nâng cấp, kèm sinh tồn sống sót càng lâu càng tốt), Q176 chọn D (độ nguy hiểm Zimbo tăng theo ngày/thời gian sống và có đỉnh Blood Moon), Q177 chọn Khác + ghi chú (giữ nâng cấp nhận từ level, đồ và vũ khí rơi ở chỗ chết, hồi sinh ngẫu nhiên xa chỗ chết), Q178 chọn A (World và các công trình đã đặt giữ nguyên ở mọi mức khó khi Player chết), Q179 chọn A (Player chết giữ nguyên level hiện tại và XP đang tích lũy), Q180 chọn D (cả ba đặc trưng chiến đấu/nâng cấp, sinh tồn lâu dài và khám phá/Loot/Crafting/HouseCell đều quan trọng), Q181 chọn A (Game V1 không có NPC), Q182 chọn A (HUD tối giản, chỉ thông tin thiết yếu thường trực; xem chi tiết qua menu), Q183 chọn Khác + ghi chú (môi trường do asset và Chunk prefab người dùng làm quyết định, không ép chọn nhãn địa hình), Q184 chọn B (Game V1 cần gameplay ổn định, đủ nội dung/đa dạng, cân bằng và trải nghiệm hoàn thiện), Q185 chọn A + ghi chú và bổ sung (âm thanh môi trường chủ đạo, nhạc nền nhẹ nhỏ tùy chọn; HP thấp và vừa nhận sát thương thì nhạc hồi hộp, sau thời gian không nhận thêm sát thương sẽ chuyển mượt về bình thường dù HP vẫn thấp), Q186 chọn A (lên level: hiện vài thẻ nâng cấp ngẫu nhiên cho Player chọn một), Q187 chọn A (duyệt nguyên văn elevator pitch cho Zimbo.exe), Q188 chọn A (chốt GDD v1.0 khung định hướng, các chi tiết chưa duyệt chuyển backlog §188.4, Game V1 chưa hoàn thành) — Người dùng chốt **“V1 có hệ thống Crafting rộng gồm HouseCell, đồ sinh tồn, công cụ, vũ khí, trang bị và nâng cấp”**. Hệ Crafting rộng thuộc **PHẠM VI THIẾT KẾ V1**, không phải tính năng đã code/test; chưa quyết định công thức, danh sách item, nguyên liệu, trạm chế tạo hoặc loại nâng cấp cụ thể. Không tự cho rằng mọi thẻ nâng cấp đều craftable; §107 vẫn có Zimbo rơi XP → lên cấp nhận thẻ và thẻ hiếm nhặt trên map. **YÊU CẦU BẮT BUỘC NGÔN NGỮ:** Người dùng phản ánh hồ sơ trên `ai-context` bị AI chuyển nhiều đoạn sang tiếng Anh và yêu cầu **sửa về tiếng Việt có dấu, KHÔNG làm sai lệch nội dung**, cập nhật luật chung. `AI_PROJECT_WORKING_RULES.md` §2A đã bổ sung quy tắc; GDD + Project Context phải ghi tiếng Việt, chỉ giữ nguyên tên code/API/asset/file/path/log, trích dẫn và thuật ngữ cần chính xác, phải giữ mọi dữ kiện/bằng chứng/đã duyệt/chưa chốt/chưa test. Đang đối chiếu và Việt hóa các phần hồ sơ cũ có tiếng Anh, không tự xóa dữ liệu. Các lựa chọn đã chốt §§107–122 giữ nguyên; Q121 đã hủy vì môi trường do prefab/asset user tự tạo. **Q124 ĐÃ TRẢ LỜI (KHÁC):** cây sau khai thác cần trồng lại mầm; đá và nguồn kim loại (thùng/vật kim loại khai thác được) xuất hiện ngẫu nhiên trên bản đồ và phục hồi tại vị trí ngẫu nhiên gần chỗ cũ. Không áp dụng cho decor không khai thác hoặc mọi Loot. Thời gian, khoảng cách, điều kiện và cách lưu trạng thái tái sinh còn chưa chốt; World/Chunk seed và Save phải bảo toàn thay đổi. **Q125 ĐÃ TRẢ LỜI (C):** mầm cây có thể nhận từ khai thác/thu hoạch cây **và** từ Loot; tỉ lệ, số lượng, loại cây/nguồn Loot chưa chốt. **Q126 ĐÃ CHỐT (C):** cây trồng từ mầm tự lớn theo thời gian; tưới nước/chăm sóc giúp lớn nhanh hơn nhưng không bắt buộc mới lớn. Thời gian, mức tăng tốc, giai đoạn, tác động thời tiết chưa chốt. **Q127 ĐÃ TRẢ LỜI (C + GHI CHÚ ƯU TIÊN):** khi đói HOẶC khát cạn, Player bắt đầu **mất HP dần ngay** (không phải đợi kéo dài), **đi chậm** và **màn hình tối dần** đồng thời. Ghi chú người dùng dùng từ “tồi dần”, được hiểu là “tối dần” theo ngữ cảnh. Mức mất HP/tốc độ/độ tối, hiệu ứng khi cả hai cạn và hồi HP chưa chốt. **Q128 ĐÃ TRẢ LỜI (C + GHI CHÚ):** ăn/uống chỉ hồi HP ít, lượng HP hồi từ **ăn/uống có trần khoảng 50% MaxHP**, muốn hồi thêm cao hơn phải dùng **băng gạc** (nguyên văn user “băng gạt”); mốc 50% cân bằng chỉnh Inspector, không phải MaxHP thật. Không tự xác định hồi ngay/hồi theo thời gian. **Q129 ĐÃ TRẢ LỜI (A):** dùng băng gạc **hồi một lượng HP ngay lập tức**, không có phần hồi HP dần theo thời gian do cùng lần dùng. Băng gạc có thể hồi vượt trần ~50% Max HP của riêng việc ăn/uống (§128), nhưng chưa chốt lượng hồi mỗi lần, cách sử dụng, nguồn nhận, nguyên liệu. **Q130 ĐÃ TRẢ LỜI (C):** Băng gạc có thể **chế tạo bằng Crafting** (§123) **và** tìm thấy qua **Loot** (§122); recipe, nguyên liệu, trạm, loot table/tỉ lệ vẫn chưa quyết định. Giữ băng gạc hồi HP **ngay khi dùng thành công** (§129), khác với khả năng có thao tác dùng trước đó (chưa quyết). **Q131 ĐÃ TRẢ LỜI (A):** băng gạc **dùng ngay, HP hồi tức thì, không cần đứng yên hay thời gian thao tác băng bó** (§131). Không tự quyết cooldown, điều kiện dùng, tiêu hao item hay lượng HP hồi. **Q132 ĐÃ TRẢ LỜI (C):** V1 Crafting **hai tầng vị trí**: **recipe cơ bản chế tạo trực tiếp trong Inventory ở bất kỳ đâu** không cần trạm; **recipe nâng cao cần bàn/trạm chế tạo phù hợp**. Không tự gán băng gạc, HouseCell hoặc bất kỳ vũ khí nào thuộc nhóm nào; chưa chốt loại trạm, danh sách recipe, nguyên liệu hoặc unlock. **Q133 ĐÃ TRẢ LỜI (C):** recipe cơ bản được Player **biết sẵn từ đầu**; recipe nâng cao cần **khám phá và học để mở khóa** mới được chế tạo. Giữ §132: cơ bản craft trong Inventory bất cứ đâu, nâng cao phải dùng bàn/trạm phù hợp, kể cả đã học recipe. Chưa chốt nguồn học recipe, loại recipe, công thức, yêu cầu nguyên liệu/trạm. **Q134 ĐÃ TRẢ LỜI (KHÁC):** người chơi **chế tạo thành công một vật phẩm có liên hệ đến các công thức nâng cao hơn thì mở khóa công thức cao hơn liên quan**; không mặc định học từ bản vẽ/nhặt nguyên liệu/XP. Chưa chốt nhánh công thức, số recipe mở, quan hệ tiền nhiệm và UI. Recipe cơ bản vẫn biết sẵn (§133), recipe nâng cao sau mở khóa vẫn cần trạm (§132). **Q135 ĐÃ TRẢ LỜI (A):** Danh sách recipe nâng cao đã mở lưu **riêng từng World Save**, không chia sẻ/không tự kế thừa World khác. World mới cần mở lại bằng chế tạo vật phẩm liên quan (§134); recipe cơ bản vẫn có sẵn (§133). Load World cũ phải giữ công thức đã học đúng World đó; hỗ trợ autosave/manual save (§§114–115), chưa chốt định dạng kỹ thuật. **Q136 ĐÃ TRẢ LỜI (A):** Recipe nâng cao chưa mở **ẩn hoàn toàn khỏi danh sách Crafting**; chỉ xuất hiện khi mở khóa nhờ Crafting vật phẩm liên quan (§134). Trạng thái mở recipe vẫn lưu riêng từng World Save (§135). **Q137 ĐÃ TRẢ LỜI (A):** Khi mở khóa recipe mới, **hiển thị thông báo nhỏ kèm tên recipe trên màn hình, không gián đoạn hoặc tạm dừng gameplay, không cần đóng hộp thoại** (§137). Recipe chưa học vẫn ẩn hoàn toàn (§136); recipe đã học lưu riêng từng World (§135). Chưa chốt vị trí, thời gian, âm thanh, animation của thông báo. **Q138 ĐÃ TRẢ LỜI (C):** **Crafting cơ bản hoàn thành tức thì** nếu đủ nguyên liệu và điều kiện, ngay trong Inventory ở bất kỳ đâu (§132); **Crafting nâng cao cần thời gian hoàn thành tại bàn/trạm chế tạo phù hợp** (§138). Mọi thời gian cân bằng sẽ chỉnh được trong Unity Inspector (§77), chưa chốt giá trị. Giữ cơ chế unlock recipe từ vật phẩm liên quan (§134), Save từng World (§135), ẩn recipe chưa học (§136). **Q139 ĐÃ TRẢ LỜI (B):** Khi đã bắt đầu Crafting nâng cao ở trạm, **Player được rời trạm, tiến trình chế tạo vẫn tiếp tục dù không ở gần** (§139). Chưa chốt Crafting khi Chunk unload, World thoát hoặc Save/Load. **Q140 ĐÃ TRẢ LỜI (B):** Thành phẩm Crafting nâng cao **được lưu tại trạm, Player phải quay lại trạm để nhận**, không tự vào Inventory (§140). Player vẫn có thể rời trạm trong quá trình Crafting (§139); chưa chốt sức chứa trạm, trường hợp Inventory đầy lúc nhận, cách lưu thành phẩm qua Chunk unload và Save/Load. **Q141 ĐÃ TRẢ LỜI (A):** Trạm Crafting nâng cao chỉ **xử lý một công việc tại một thời điểm**, **không có hàng đợi hoặc chế tạo song song** (§141). Player chờ công việc hiện tại hoàn tất mới bắt đầu việc khác. Giữ §139: Player được rời trạm trong lúc chế tạo; §140: thành phẩm giữ ở trạm, quay lại lấy. Chưa xác định có phải lấy thành phẩm rồi mới bắt đầu lượt tiếp theo. **Q142 ĐÃ TRẢ LỜI (A):** Thành phẩm trạm nâng cao đã chế tạo xong phải được Player **quay lại nhận trước** khi bắt đầu chế tạo công việc mới ở trạm đó (§142). Giữ §139 Player có thể rời trạm khi đang Crafting; §140 thành phẩm lưu tại trạm; §141 một công việc mỗi lần không queue. **Q143 ĐÃ TRẢ LỜI (B):** Khi trạm Crafting nâng cao hoàn tất lúc Player ở xa, **không có thông báo hoàn tất từ xa**, Player phải quay lại trạm kiểm tra và nhận thành phẩm (§143). Đừng đồng nhất với §137: **mở khóa công thức mới** vẫn có notification nhỏ không dừng gameplay. Giữ §139–142: rời trạm được, thành phẩm ở trạm, một công việc và phải nhận thành phẩm cũ trước khi làm việc mới. **Q144 ĐÃ TRẢ LỜI (A):** Trạm Crafting nâng cao **không cần giữ Chunk loaded**: Chunk được unload khi Player đi xa, **tiến độ Crafting vẫn tiếp tục trong World đang chơi** và phải khôi phục đúng tiến độ/thành phẩm khi load lại (§144). Không tự mặc định Crafting chạy khi thoát World hoặc game tắt. Giữ §139–143: Player rời trạm, thành phẩm ở trạm để lấy, mỗi trạm một công việc, lấy sản phẩm rồi mới bắt đầu mới, không notification hoàn tất từ xa. **Q145 ĐÃ ĐƯỢC ĐÍNH CHÍNH (KHÁC + GHI CHÚ, THAY THẾ A CŨ):** **Chơi đơn**: thoát World/tắt game thì lưu và tạm dừng tiến độ Crafting, load World cũ thì chạy tiếp từ tiến độ lưu; **chơi nhiều người**: **nếu vẫn còn người chơi ở World thì Crafting tiếp tục**, kể cả khi một người thoát (§145). **V1 vẫn chỉ chơi đơn, multiplayer phát triển sau V1 (§110)**. Chưa chốt khi người cuối cùng rời World, host/server dừng; không mặc định chạy offline. Giữ §144: Chunk unload khi World đang chạy vẫn tính tiến độ, và §§139–143 về thành phẩm/trạm/không báo hoàn tất từ xa. **Q146 ĐÃ TRẢ LỜI (A):** Player được **hủy công việc Crafting nâng cao đang thực hiện và nhận lại 100% nguyên liệu đã sử dụng** (§146), không mất nguyên liệu theo tiến độ. Sau hủy công việc dừng, trạm có thể nhận công việc mới nếu đủ điều kiện; Q140 về **thành phẩm đã hoàn tất** vẫn lưu ở trạm. Chưa chốt nơi hoàn nguyên liệu và trường hợp Inventory đầy. **Q147 ĐÃ TRẢ LỜI (KHÁC):** Hoàn nguyên liệu sau hủy Crafting nâng cao **vào Inventory nếu đủ chỗ; nếu thiếu chỗ, nguyên liệu không thể chứa rơi xuống đất**, **không giữ ở trạm** (§147). Giữ Q146 hoàn 100% nguyên liệu. Chưa chốt khi Inventory đủ một phần, vị trí vật liệu rơi, Save/Load, Chunk unload và pickup. **Q148 ĐÃ TRẢ LỜI (A):** Inventory chỉ có chỗ cho một phần nguyên liệu hoàn lại thì **nhận tối đa phần chứa được, phần không thể chứa rơi xuống đất** (§148); không cho rơi cả lô nếu còn chỗ, không giữ phần dư tại trạm. Giữ Q146 hoàn 100% nguyên liệu, Q147 ưu tiên Inventory rồi rơi đất. **Q149 ĐÃ TRẢ LỜI (B):** nguyên liệu dư không chứa được trong Inventory **rơi trên đất gần trạm Crafting liên quan**, không mặc định rơi gần Player hay nơi bắt đầu chế tạo. Vị trí trống cụ thể và Save/Load chưa chốt. **Q150 ĐÃ TRẢ LỜI (A):** Player **phải quay lại gần trạm Crafting mới được hủy công việc nâng cao đang chạy**, không hủy từ xa; cự ly, UI/phím chưa chốt. **Q151 ĐÃ CHỐT (B):** nhận tối đa thành phẩm Inventory chứa được, phần dư tiếp tục giữ tại trạm để lấy sau; không cho bắt đầu công việc mới đến khi nhận hết theo §142. **Q152 ĐÃ CHỐT (KHÁC):** nguyên liệu chuyển từ Inventory vào các ô Crafting; không đồng nhất với trừ ngay, khóa trong Inventory hoặc tiêu hao dần. **Q153 ĐÃ CHỐT (B):** khi chọn công thức và xác nhận Crafting, hệ thống tự chuyển nguyên liệu từ Inventory vào các ô Crafting theo công thức; không cần kéo thả thủ công. **Q154 ĐÃ CHỐT (B):** nguyên liệu vẫn nằm trong ô Crafting suốt tiến trình và chỉ tiêu hao lúc công việc hoàn tất; hủy trước lúc hoàn thành vẫn hoàn 100% nguyên liệu theo quy tắc cũ. **Q155 ĐÃ CHỐT (A):** các ô nguyên liệu bị khóa trong lúc Crafting nâng cao đang chạy; Player muốn lấy nguyên liệu phải về gần trạm và hủy toàn bộ công việc. **Q156 ĐÃ CHỐT (A):** khi xác nhận Crafting nâng cao mà Inventory thiếu nguyên liệu, không bắt đầu công việc, không chuyển bất kỳ nguyên liệu nào sang các ô Crafting và hiển thị phần còn thiếu. **Q157 ĐÃ CHỐT (B):** cho phép tháo dỡ/di chuyển với loại trạm hỗ trợ, kể cả khi có công việc đang chạy hoặc thành phẩm chưa lấy; cách xử lý công việc, nguyên liệu, thành phẩm khi thao tác chưa chốt, không tự coi là giữ nguyên tiến trình. **Q158 ĐÃ CHỐT (A):** tháo dỡ trạm đang chạy Crafting nâng cao tự hủy công việc, mất tiến trình, hoàn 100% nguyên liệu theo §§146–149: Inventory nhận tối đa, phần dư rơi gần trạm. **Q159 ĐÃ CHỐT (B):** tháo dỡ trạm khi còn thành phẩm đã hoàn tất nhưng chưa nhận thì **toàn bộ thành phẩm còn lại rơi xuống đất gần vị trí trạm**, không tự chuyển vào Inventory và không giữ kèm trạm tháo dỡ. **Q160 ĐÃ CHỐT (KHÁC):** không di chuyển trực tiếp trạm Crafting; muốn đổi vị trí phải tháo dỡ rồi đặt lại. Đính chính các cách diễn đạt “tháo dỡ/di chuyển” trong Q157–159. **Q161 ĐÃ CHỐT (A):** khi tháo dỡ trạm Crafting được phép tháo dỡ, Player nhận lại **vật phẩm trạm nguyên vẹn** để đặt lại nơi khác; không hoàn thành nguyên liệu tạo trạm. Phân biệt vật phẩm trạm với nguyên liệu công việc hoàn do hủy (§158) và thành phẩm đã xong rơi đất (§159). **Q162 ĐÃ CHỐT (A):** khi Inventory không đủ chỗ chứa vật phẩm trạm Crafting được hoàn nguyên vẹn, Player vẫn được tháo dỡ và vật phẩm trạm rơi xuống đất gần vị trí vừa tháo dỡ, không mất trạm. **Q163 ĐÃ CHỐT (C):** khi Player tháo dỡ trạm Crafting hợp lệ, **không hiện cảnh báo/xác nhận**, xử lý tháo dỡ ngay cả khi trạm đang chạy công việc hoặc có thành phẩm chưa nhận. Giữ luật hoàn nguyên liệu, thành phẩm rơi và hoàn vật phẩm trạm (§§158–162). **Q164 ĐÃ CHỐT (C + GHI CHÚ):** trạm Crafting có thể bị tấn công và phá hủy bởi **cả Zimbo và Player**; **trên khối Crafting khi đang chế tạo sẽ hiện icon vật phẩm đang chế tạo và thanh thời gian/tiến độ**. **Q165 ĐÃ CHỐT (A):** khi trạm bị Zimbo hoặc Player tấn công phá hủy trong lúc chế tạo, toàn bộ nguyên liệu còn trong các ô Crafting **rơi xuống đất gần vị trí trạm**, không tự vào Inventory hay bị mất. **Q166 ĐÃ CHỐT (A):** trạm Crafting bị Zimbo hoặc Player tấn công phá hủy khi công việc đã hoàn tất nhưng vẫn còn thành phẩm chưa nhận thì **toàn bộ thành phẩm chưa nhận rơi xuống đất gần vị trí trạm**, không tự vào Inventory hoặc bị mất. **Q167 ĐÃ CHỐT (B):** khi trạm Crafting bị Zimbo hoặc Player tấn công phá hủy, **vật phẩm trạm nguyên vẹn rơi trên đất gần vị trí bị phá hủy**, Player có thể nhặt và đặt lại. Đây là vật phẩm trạm, khác nguyên liệu Crafting (§165) và thành phẩm chưa nhận (§166). **Q168 ĐÃ CHỐT (KHÁC + GHI CHÚ):** trạm Crafting **không có độ bền**; không có cơ chế hao mòn/khôi phục độ bền hay phải sửa chữa vật phẩm trạm trước khi đặt lại. Giữ §164: trạm vẫn có thể bị Zimbo và Player tấn công phá hủy; §167: rơi nguyên vẹn vật phẩm trạm để nhặt và đặt lại. **Q169 ĐÃ CHỐT (B + GHI CHÚ):** trạm cần nhiều đòn hợp lệ mới bị phá; người dùng nhấn mạnh độ bền sử dụng khác độ bền chịu sát thương. Q168 chỉ loại độ bền hao mòn sử dụng. **§170 ĐÃ CHỐT (B):** trạm có HP riêng trừ theo sát thương thực tế, HP về 0 thì bị phá; không đếm hit cố định. **§171 ĐÃ CHỐT (C):** Player phải chủ động sửa để hồi HP, không tự hồi. **§172 ĐÃ CHỐT (A):** sửa bằng nguyên liệu Crafting thông thường, chưa chốt loại và lượng. **§173 ĐÃ CHỐT (A):** dùng cùng các loại nguyên liệu trong công thức chế tạo chính trạm đó để sửa HP; chưa chốt lượng nguyên liệu và số HP hồi. **§174 ĐÃ CHỐT (A + GHI CHÚ):** lượng sửa cho mỗi nguyên liệu = làm tròn gần nhất [lượng nguyên liệu recipe chế tạo trạm × (MaxHP − CurrentHP) / MaxHP]; quy tắc đúng n+0,5 riêng cho sửa chữa chưa chốt. **§175 ĐÃ CHỐT (B + GHI CHÚ):** mỗi phiên World trọng tâm chiến đấu với Zimbo, thu XP, lên cấp và nhận nâng cấp, **đồng thời sinh tồn để sống sót càng lâu càng tốt**. Khám phá, Loot, Crafting, HouseCell hỗ trợ vòng lặp chứ không bị loại khỏi V1. Sandbox không có kết thúc bắt buộc; chưa tự chốt permadeath hay kỷ lục thời gian. **§176 ĐÃ CHỐT (D):** độ nguy hiểm Zimbo **tăng dần theo ngày/thời gian sống**; **Blood Moon là những đỉnh khó hơn**. Chưa chốt cụ thể tăng số lượng, chỉ số hay biến thể; không tự định tốc độ/tần suất hoặc coi đã code. **§177 ĐÃ CHỐT (KHÁC + GHI CHÚ):** Player chết **giữ các nâng cấp nhận được nhờ lên level**, **đồ và vũ khí rơi tại nơi chết**, rồi **hồi sinh tại địa điểm ngẫu nhiên cách xa nơi chết**. Chưa suy ra level/XP hiện tại được giữ, cách nhặt lại đồ hoặc cự ly cụ thể. **§178 ĐÃ CHỐT (A):** Player chết vẫn **giữ nguyên World, HouseCell, trạm Crafting và các công trình/vật thể đã đặt tại vị trí cũ ở mọi mức độ khó**, không mất/reset World do chết. Điều này độc lập với đồ/vũ khí rơi tại nơi chết và hồi sinh ở xa (§177), và không cấm phá công trình qua sát thương/tháo dỡ. **§179 ĐÃ CHỐT (A):** Khi Player chết, **giữ nguyên level hiện tại và phần XP đang tích lũy tới level tiếp theo**, không reset/trừ phần XP vì chết. Q177–178 vẫn giữ nâng cấp từ level, thả đồ/vũ khí ở chỗ chết, hồi sinh ngẫu nhiên xa và giữ World/công trình mọi mức khó. **§180 ĐÃ CHỐT (D):** Zimbo.exe có ba nhóm đặc trưng cùng quan trọng cho bản sắc: (1) chiến đấu/ngắm bắn thủ công, XP và nâng cấp; (2) sinh tồn lâu dài trước nguy hiểm tăng theo ngày/Blood Moon; (3) khám phá thế giới mở, Loot, Crafting và xây HouseCell. Không chọn một đặc trưng độc tôn. **§175 vẫn giữ trọng tâm phiên chơi chiến đấu + XP/nâng cấp kèm sinh tồn**. **§181 ĐÃ CHỐT (A):** Game V1 **không có NPC**, kể cả loại trang trí, thương nhân, trao đổi hoặc hỗ trợ sinh tồn; §113 vẫn loại hệ nhiệm vụ khỏi V1. Zimbo là kẻ địch, không tính vào NPC. Không cấm NPC ở phiên bản sau V1. **§182 ĐÃ CHỐT (A):** HUD khi chơi V1 **tối giản**, chỉ thông tin thiết yếu thường trực; thông tin khác xem qua menu. Không coi đã chọn các chỉ số phải hiện, layout, mini-map hoặc chế độ chuyển đổi HUD. **§183 ĐÃ CHỐT (KHÁC + GHI CHÚ):** không yêu cầu chọn một nhãn bối cảnh đô thị/thiên nhiên/ven đô theo suy đoán. **Môi trường V1 dựa trên asset và Chunk prefab do người dùng tạo/chọn**; phải kiểm tra nguồn tài nguyên thực tế trước khi khẳng định bối cảnh. Vẫn giữ §118 Chunk prefab nguyên khối thủ công + seed và §120 giới hạn phạm vi V1, không ép chốt chủ đề bằng trắc nghiệm. **§184 ĐÃ CHỐT (B):** Game V1 hoàn thành **không chỉ cần các hệ gameplay hoạt động ổn định** mà còn phải có **nội dung/đa dạng tình huống, cân bằng và mức hoàn thiện trải nghiệm đáp ứng mong muốn người dùng**. Phân biệt mốc hoàn thiện sản phẩm Game V1 với việc duyệt tài liệu GDD v1.0; không tự buộc phải phát hành công khai ngay. **§185 ĐÃ CHỐT (A + GHI CHÚ + BỔ SUNG SAU Q185):** âm thanh môi trường ưu tiên, có thể có nhạc nền nhẹ/nhỏ; **HP Player thấp và vừa nhận sát thương → nhạc hồi hộp chuyển mượt**, nhưng **sau một khoảng thời gian không nhận thêm damage → nhạc trở lại bình thường dù HP vẫn thấp**. Chưa chốt ngưỡng HP, thời gian không chịu sát thương, fade và file âm thanh. Không tự thêm trigger nhạc riêng theo combat/Blood Moon. **§186 ĐÃ CHỐT (A):** khi Player lên level, game đưa ra **một số thẻ nâng cấp ngẫu nhiên** để Player **chủ động chọn một**. Không tự trao thẻ hoặc cho tự chọn mọi thẻ trong danh sách. Thẻ hiếm nhặt trong World là nguồn độc lập (§107), chưa chốt số thẻ, xác suất, UI, pause. **§187 ĐÃ CHỐT (A):** duyệt nguyên văn elevator pitch “Zimbo.exe là game sinh tồn Sandbox thế giới mở, nơi người chơi ngắm bắn thủ công chống lại Zimbo, nhận XP và chọn thẻ nâng cấp, khám phá, Loot, Crafting và xây dựng để sống sót càng lâu càng tốt trước nguy hiểm tăng theo ngày và các kỳ Blood Moon.” Đã đặt làm câu giới thiệu chính thức trong §2 GDD, **không thay đổi cơ chế**. **RÀ SOÁT §15:** khung gameplay, ba trụ cột, vòng lặp, chết/sinh tồn, phạm vi V1, Zimbo, World, UI/audio, Save/Load và tiêu chí Game V1 đã có quyết định. Còn mở thông số cân bằng, danh mục asset/nội dung, đối tượng người chơi và chi tiết phát hành. **§188 ĐÃ CHỐT (A):** GDD v1.0 được **duyệt ở mức khung thiết kế**; tầm nhìn, ba trụ cột, vòng lặp, scope V1, UI/audio, Save/Load, hậu quả chết và tiêu chí Game V1 đã có nguồn. Các thông số cân bằng, asset/prefab và nội dung cụ thể, đối tượng người chơi, FPS/cấu hình, điều kiện phát hành cùng chi tiết kỹ thuật vẫn **[CHƯA CHỐT] trong backlog §188.4**, không tự bịa. **Không có Q189 bắt buộc. GDD v1.0 đã chốt khung; Game V1 chưa có bằng chứng hoàn thành.** Chỉ ghi ba docs được phép lên `ai-context`, không sửa `main`, code gameplay, asset, prefab hoặc roadmap.

**Điểm quan trọng để không mất ngữ cảnh:** Ba tài liệu `ZIMBO_GAME_DESIGN_DOCUMENT.md`, `ZIMBO_PROJECT_CONTEXT.md`, `AI_PROJECT_WORKING_RULES.md` đều phải được đọc **trực tiếp từ nhánh `ai-context`** của `Dev-GiaPhu/Zimbo.exe`; **không đọc bản `main` làm nguồn GDD**. ChatGPT mới **không mặc nhiên đã đọc repo**; nhắc AI truy cập các tài liệu. Không merge tài liệu AI sang nhánh gameplay.

## A. Ảnh chụp hiện trạng & mức tin cậy

- Repository: **Dev-GiaPhu/Zimbo.exe** (private), branch **main**.
- URL repo: https://github.com/Dev-GiaPhu/Zimbo.exe
- Lần đối chiếu: **2026-10-30**. HEAD trước khi tạo hồ sơ: **513ec24c001cdf5994a7fa3123298f45afa7a953**, thông điệp **Enemy Movement And Camera Face**. Việc tạo/cập nhật chính hồ sơ này sẽ làm HEAD thay đổi; **đừng nhầm đó là thay đổi gameplay**.
- Unity: **6000.0.70f1** (ProjectSettings/ProjectVersion.txt); URP **17.0.4**; Input System **1.19.0**; AI Navigation **2.0.16**, Cinemachine **3.1.7** (Packages/manifest.json).
- Thống kê cây GitHub tại thời điểm quét: **10.193 blob** gồm **5.162 .meta**, **3.550 .asset**, **1.117 PNG**, **273 GIF**, **24 C#**, **18 prefab**, **17 .anim**, **2 .controller**, **1 .unity**. Số này là **kiểm kê đường dẫn**, KHÔNG phải tuyên bố đã đọc nội dung của hơn 10.000 asset.
- **ĐÃ đọc thật**: các script Gameplay quan trọng; các script Enemy, Weapon/Player, Editor liên quan; dữ liệu ZV_ZimboSmall.asset, prefab Player/Zimbo/Projectile, scene và manifest ở mức phục vụ cấu trúc; metadata Death Sprite Sheet. **CHƯA chứng minh** đã đọc toàn văn mọi file asset/binary và chưa chạy Unity từ công cụ. Bất cứ chi tiết chưa xác minh phải đánh dấu là suy luận/kế hoạch.
- Thông tin từ chat cũ có thể chỉ là tóm tắt ngữ cảnh, **không đồng nghĩa có toàn bộ transcript cũ**. Đừng nói đã đọc hết những cuộc chat không có quyền truy cập.

### Nguồn sự thật và xung đột phiên bản

1. **Yêu cầu/xác nhận mới nhất trực tiếp của người dùng** là nguồn quyết định về ý định và trạng thái đã kiểm thử.
2. **File Unity/C# cục bộ mới nhất người dùng cung cấp trong chat** là nguồn code để sửa, đặc biệt với những file chưa push.
3. **GitHub main** là nguồn để đọc cấu trúc và code đã lưu, nhưng thường LẠC HẬU SO VỚI UNITY CỤC BỘ.
4. File handoff này là **bản ghi định hướng**, không chứng minh code đã được import/compile/kiểm thử.
5. Khi hai nguồn mâu thuẫn, phải nêu rõ và không tự ý ghi đè phần người dùng xác nhận đang chạy ổn.

## B. Quy tắc phối hợp BẮT BUỘC của người dùng

- Ngôn ngữ trao đổi: **tiếng Việt**; tập trung thực hiện, hạn chế diễn giải lặp lại kế hoạch khi người dùng muốn code.
- **Khi gửi code: gửi TOÀN BỘ nội dung của MỖI file .cs cần thay**, từ using đến dấu đóng cuối. Không bao giờ chỉ yêu cầu "tìm dòng X, chèn đoạn Y". Gửi code **trực tiếp trong chat**, **không chỉ gửi file tải xuống**.
- **BẮT BUỘC — TOOLTIP & CHÚ THÍCH CHI TIẾT CHO MỌI CODE C# (YÊU CẦU ĐÃ NÊU TỪ 2026-10-30, NHẮC LẠI 2026-10-31):** Mọi trường cấu hình hiển thị trong Unity Inspector (`[SerializeField]`, public field cấu hình, cấu trúc settings lồng nhau) **PHẢI có Tooltip tiếng Việt rõ ràng**: công dụng, đơn vị (nếu có), ý nghĩa từng lựa chọn/trục, ví dụ giá trị, tác động khi tăng/giảm, điều kiện sử dụng và lưu ý/phụ thuộc quan trọng. Đối với EditorWindow/Custom Inspector, sử dụng mô tả hoặc `GUIContent` tooltip tương đương cho **từng mục người dùng chỉnh**. Trong **toàn bộ file C#**, chú thích tiếng Việt chi tiết cho mỗi khối logic quan trọng (luồng dữ liệu, thời gian, animation, damage, physics, pooling, mesh, pixel rendering, cleanup, tương tác với script khác), giải thích nguyên nhân và cách hoạt động, không chỉ đặt Header hay comment sơ sài. **Giữ mức diễn giải kỹ như các milestone trước; tuyệt đối không tự rút gọn/bỏ Tooltip hoặc comment khi sửa, tái cấu trúc hay gửi lại nguyên file.** Khi thêm trường hoặc đổi ý nghĩa trường cũ, cập nhật Tooltip phù hợp; bảo toàn Tooltip/chú thích đã có trừ phần thật sự lỗi thời. Với biến nội bộ không hiện Inspector, ưu tiên chú thích logic tại nơi cần thiết, không bắt buộc `[Tooltip]`. Quy tắc này áp dụng **cho mọi script gameplay VÀ Editor về sau**, không chỉ các script Bat Wave, và có độ ưu tiên như yêu cầu gửi nguyên file trực tiếp trong chat.
- **BẮT BUỘC HỎI THUẬN TIỆN:** Khi cần người dùng lựa chọn hoặc xác nhận GDD/giải pháp, ưu tiên giao diện trả lời nhanh **radio/checkbox/segmented** hoặc danh sách gọn phù hợp; **luôn có “Khác / Không phù hợp” và ô “Ghi chú thêm” tùy chọn**, chấp nhận trả lời tự do. Có “Chưa quyết định” khi hợp lý. Không tạo form lớn cho một câu hỏi đơn giản; chỉ hỏi một vấn đề thiết kế quan trọng mỗi lượt. Không suy đoán rằng chọn phương án gợi ý là GDD đã chốt trước khi người dùng gửi và xác nhận.
- **BẮT BUỘC GDD SỐNG:** Mỗi lần người dùng mô tả ý tưởng, mục tiêu, trải nghiệm, thể loại, câu chuyện, thế giới, cơ chế, độ khó, UI, nội dung, điều muốn/tránh, phải ghi nhận lại trong `ZIMBO_GAME_DESIGN_DOCUMENT.md` trên `ai-context` (đã được người dùng cho phép). Phân biệt chốt/đang cân nhắc/đang có code/đề xuất/chưa chốt; không tự biến giả định thành thiết kế chính thức. Nếu GDD thiếu thông tin cốt lõi, hỏi **một câu thiết kế quan trọng mỗi lượt** đến khi đủ tiêu chí v1.0; không hỏi lặp, không chặn code đã rõ. Mọi bước tính năng và roadmap phải bám GDD; khi scope GDD đổi, tính lại tiến độ trung thực.
- **BẮT BUỘC TÁCH NHÁNH TÀI LIỆU AI:** Mọi quy tắc, tiến độ, nhật ký, hồ sơ, checklist và tài liệu phục vụ riêng AI phải ở nhánh **`ai-context`** trong repository này; **không commit vào `main`, bất kỳ nhánh feature hay nhánh người dùng đang làm**. Quyền cập nhật tài liệu AI đã được người dùng xác nhận riêng cho **`ZIMBO_GAME_DESIGN_DOCUMENT.md`** (GDD sống), **`ZIMBO_PROJECT_CONTEXT.md`** và, khi người dùng yêu cầu cập nhật luật chung, **`AI_PROJECT_WORKING_RULES.md`** — **chỉ trên `ai-context`**. File khác cần chỉ thị riêng; GitHub gameplay chỉ đọc.
- Trước mỗi thay đổi hãy đọc: script chính + script tương tác + prefab liên quan + ScriptableObject liên quan + công cụ Editor liên quan + asset sẵn có. Nếu code GitHub không phản ánh code Unity cục bộ đã thay, phải tránh vô tình làm mất những tính năng chưa push.
- Giữ nguyên các hệ thống người dùng đã kiểm thử: di chuyển/aim/Camera Face 2.5D, Zimbo AI/NavMesh, logic đạn/weapon/muzzle, ánh sáng No Shadows, v.v. Không tái cấu trúc khi không cần.
- **Tận dụng công cụ/asset đã có**, không tạo hệ thống trùng chức năng. Cụ thể Death Zimbo phải ở **ZV_ZimboSmall** và phối hợp với **ZimboEnemyVisual**, không gán danh sách Sprite chết riêng trên Health.
- Khi sửa code, giải thích ngắn các file thay và Inspector cần thiết; bước nào chưa được người dùng xác nhận chạy trong Unity thì **KHÔNG được đánh dấu xong**.
- **BẮT BUỘC — NHẮC COMMIT NGAY KHI NGƯỜI DÙNG XÁC NHẬN TÍNH NĂNG HOẠT ĐỘNG (2026-10-31):** Ngay khi người dùng nói “oke đã hoạt động”, “ổn rồi”, “xong rồi”, “đã sửa được” hoặc xác nhận hoàn tất/kiểm thử thành công một chức năng, **PHẢI nhắc người dùng tự commit/push checkpoint lên GitHub trước khi chuyển sang phần việc tiếp theo**; đặt lời nhắc **ở đầu câu trả lời, nổi bật, không giấu trong đoạn cuối**, ghi rõ tính năng vừa hoàn thành và gợi ý commit message cụ thể. Có thể gộp các thay đổi cùng milestone vào một commit. **Không đòi commit hoàn thành khi còn lỗi/chưa test**; không nhắc trùng nếu user vừa xác nhận commit milestone đó. Tuyệt đối **không tự commit gameplay/main**; việc cập nhật tài liệu AI trên ai-context không thay thế commit gameplay của người dùng.
- Người dùng muốn trình tự phát triển logic: hoàn thiện HP/Death/Hit/Knockback/Shooting Slowdown rồi mới chuyển Bullet Impact và những hệ thống lớn hơn.

## C. Game & kiến trúc cốt lõi

- Zimbo.exe là game **Unity 2.5D**, sprite quay hướng camera, di chuyển thế giới trên mặt phẳng **XZ** (trục Y cao độ); ưu tiên **PC trước, Android/iOS sau**.
- Player: keyboard WASD/mũi tên; mouse screen ray -> ground plane XZ, aim về chuột; body sprite 4 hướng, yaw 2.5D; Camera Face có giới hạn **min/max pitch X**, **KHÔNG phá xử lý xoay ngang theo chuột**. Player chuyển animation Body qua Animator state; code không gọi Animator.Play lại mỗi frame.
- Enemy: Zimbo có **CharacterController + NavMeshAgent**; **NavMeshAgent dùng tìm đường** (updatePosition=false, updateRotation=false, updateUpAxis=false); **CharacterController thực hiện di chuyển**. AI phát hiện Player, đuổi, tính lại đường theo interval, dừng ở stoppingDistance. Visual sprite billboard camera, yaw theo hướng di chuyển, pitch X giới hạn. Trước khi sửa knockback/death phải lưu ý đồng bộ agent.nextPosition và không can thiệp NavMesh logic đã kiểm thử.
- Vũ khí: PlayerEquipmentVisual quản lý trang bị; WeaponData, WeaponVisualData, WeaponVisualDirection lo visual/animation/FPS/pose/muzzle; ZimboWeaponCombat tiếp nhận bắn, áp dụng Fire Rate qua TryPlayAttackAnimation, spawn projectile của Rifle/AK, Pistol, Shotgun; Bat/Melee dùng animation, chưa có damage melee được xác nhận.
- Projectile hiện tại trên GitHub: dùng Physics.SphereCastAll/LayerMask, loại bỏ collider của chủ bắn, chọn va chạm gần nhất; Visual của đạn billboard, bám hướng bay; LightAnchor là con riêng, không xoay cùng Visual. Mỗi loại AK/Pistol/Shotgun có projectile prefab riêng. **Trên GH phiên bản cũ vẫn có TODO Damage**, không phải bản cục bộ đã xác nhận.
- Shotgun: pelletCount và spread ngẫu nhiên quanh XZ, tầm riêng; AK/Pistol tầm thường; weapon/muzzle flash có prefab theo 4 hướng.
- Scene build hiện tại: Assets/_Project/Scenes/SampleScene.unity. Scene có Main Camera, ZimboNavigation, Chunk, Global Volume, Base/Objects/Grass, Directional Light, Ground (và prefab instances). Project cũng có tilemap -> mesh 3D collider.

## D. Danh mục CODE thật trên GitHub (main tại mốc quét)

### Enemy
- Assets/_Project/Scripts/Enemies/ZimboEnemyMovement.cs — AI/NavMesh/CharacterController.
- Assets/_Project/Scripts/Enemies/ZimboEnemyVisual.cs — Idle/Walk sprite, hướng Left/Right/Up/Down, Camera Face, giới hạn Pitch X/Yaw.
- Assets/_Project/Scripts/Enemies/ZimboEnemyVisualData.cs — ScriptableObject lưu nhóm Idle/Walk cho từng hướng. **Bản GH gốc chưa chứa Death**.
- Assets/_Project/Data/Enemies/ZV_ZimboSmall.asset — asset Visual Data đang chứa Idle/Walk, được prefab tham chiếu.
- Assets/_Project/Prefabs/Enemies/PF_ZimboSmall.prefab — root Enemy có Visual con và tham chiếu ZimboEnemyMovement/VisualData.

### Player & vũ khí
- Assets/_Project/Scripts/Player/ZimboPlayerMovement.cs — chạy/aim/Animator Body/yaw.
- Assets/_Project/Scripts/Player/ZimboPlayerBodyFaceCamera.cs — Camera Face Body và giới hạn Pitch X.
- Assets/_Project/Scripts/Player/PlayerVisualAim.cs — helper player visual aim.
- Assets/_Project/Scripts/Player/PlayerEquipmentVisual.cs — equip/unequip/switch slot.
- Assets/_Project/Scripts/Player/WeaponData.cs — weapon type & settings.
- Assets/_Project/Scripts/Player/WeaponVisualData.cs — animation/pose data từng hướng, WeaponAnimationType bao gồm **Death** (visual weapon).
- Assets/_Project/Scripts/Player/WeaponVisualDirection.cs — sprite vũ khí, FPS bắn, attack animation, sorting, hướng theo chuột, MuzzlePoint/F7 pose tool.
- Assets/_Project/Scripts/Player/ZimboWeaponCombat.cs — nhận input bắn, spawn bullet/muzzle.
- Assets/_Project/Scripts/Player/ZimboProjectile.cs — projectile/spherecast/hit.
- Assets/_Project/Scripts/Player/ZimboMuzzleFlash.cs — animation fire/sorting/rotation.
- Assets/_Project/Scripts/WeaponMuzzleDatabase.cs — vị trí muzzle và góc fire các hướng.

### Editor tools (KHÔNG BỎ QUA khi thiết kế Inspector)
- Assets/_Project/Editor/ZimboEnemySetupEditor.cs — Tools/Zimbo/Enemies/Create Zombie Small Setup: tìm 8 sheet Idle/Walk, **yêu cầu mỗi sheet slice 6 frame**, tạo VisualData + prefab MỚI. **Nếu ZV_ZimboSmall hoặc PF_ZimboSmall đã tồn tại thì GIỮ NGUYÊN, KHÔNG GHI ĐÈ/KHÔNG AUTO CẬP NHẬT asset cũ**.
- Assets/_Project/Editor/WeaponVisualDataEditor.cs — Custom Inspector kéo thả Sprite Sheet, tự fill Sprite đã slice, xem/chỉnh frame, apply FPS. Logic **Death chỉ thêm vào Left/Right**, không phải Up/Down. Là mẫu UX để tạo Enemy Visual Data Editor nếu cần.
- Assets/_Project/Editor/WeaponVisualDirectionEditor.cs — tool chỉnh pose, muzzle position & Fire rotation; F7 context/preview.
- Assets/_Project/Editor/ZimboWeaponCombatEditor.cs — tạo/cập nhật prefab Projectile/MuzzleFlash.
- Assets/_Project/Editor/ZimboPivotBatch_FIXED.cs — chỉnh Sprite Pivot theo batch.
- Assets/_Project/Editor/ZimboSpriteShadows.cs — helper shadows.
- Assets/_Project/Editor/ZimboTilemapGridGuideMenu.cs — thêm lưới trực quan Tilemap.

### Các script khác
- Assets/_Project/Scripts/Debug/ZimboAimDebug.cs — debug/gỡ lỗi aim và góc quay.
- Assets/_Project/Scripts/EditorHelpers/ZimboTilemapGridGuide.cs — Scene View grid guide.
- Assets/_Project/Scripts/TilemapToMeshCollider/TilemapToMeshCollider.cs — tạo 3D mesh collider từ Tilemap.

### Prefab & asset quan trọng
- Assets/_Project/Prefabs/Player.prefab — Player, Visual, Body, Weapon, shadow, Light.
- Assets/_Project/Prefabs/Combat/PF_AK_Projectile.prefab
- Assets/_Project/Prefabs/Combat/PF_Pistol_Projectile.prefab
- Assets/_Project/Prefabs/Combat/PF_Shotgun_Projectile.prefab
- Assets/_Project/Prefabs/Combat/PF_MuzzleFlash_Down.prefab, PF_MuzzleFlash_Up.prefab, PF_MuzzleFlash_Left.prefab, PF_MuzzleFlash_Right.prefab.
- Assets/_Project/Art/Animation/Body.controller + Idle_*/Run_* clip và _NoHands. **GitHub controller hiện chỉ quan sát thấy Idle/Run**, không được tự giả định Death body đã được dựng.

## E. Asset pack — kết quả quét cây đường dẫn & metadata

Root: Assets/_Project/Art/PostApocalypse_AssetPack_v1.1.2/

- **Character**: Main (Idle, Run, Death tùy hướng, NoHands, các nhóm animation); Guns (AK/Gun, Pistol, Shotgun...), Bat, Helmet. 
- **Enemies**: Zombie_Small, Zombie_Big, Zombie_Axe, Shot. Các zombie có Idle/Walk, Attack, Death tùy loại/hướng trong PNG/GIF.
- **Objects**: Nature (cây, bụi, thân cây...), Vehicles, Buildings, Buildable, Container, Windows, Pickable (đồ nhặt...), đồ trang trí.
- **Tiles**: grass/background, buildings, fences, walls, roof, garbage, wire-fence... Có số lượng lớn tile palette .asset trong Assets/_Project/Art/Tile Palette/ (đừng nhầm chúng với các asset animation).
- **UI**: Inventory, Menu, Crafting, Bullet Indicators, HP, Hunger.
- Asset đã có KHÔNG đồng nghĩa chức năng gameplay đã được triển khai.

### Zombie_Small — DANH SÁCH THẬT

Trong thư mục Assets/_Project/Art/PostApocalypse_AssetPack_v1.1.2/Enemies/Zombie_Small/ có 20 PNG Sprite Sheet + 20 GIF:
- Down: Idle-Sheet6, walk-Sheet6, First-Attack-Sheet4, Second-Attack-Sheet11.
- Up: Idle-Sheet6, Walk-Sheet6, First-Attack-Sheet4, Second-Attack-Sheet11.
- Side-left (Left): Idle-Sheet6, Walk-Sheet6, First-Attack-Sheet4, Second-Attack-Sheet11, **First-Death-Sheet6**, **Second-Death-Sheet7**.
- Side (Right): Idle-Sheet6, Walk-Sheet6, First-Attack-Sheet4, Second-Attack-Sheet11, **First-Death-Sheet6**, **Second-Death-Sheet7**.
- Các tệp Death chính xác:
  - Zombie_Small_Side-left_First-Death-Sheet6.png
  - Zombie_Small_Side-left_Second-Death-Sheet7.png
  - Zombie_Small_Side_First-Death-Sheet6.png
  - Zombie_Small_Side_Second-Death-Sheet7.png
- Đã kiểm tra .png.meta: bốn sheet trên **Sprite Mode Multiple** và lần lượt được slice thành **6, 7, 6, 7** sprite.
- **KHÔNG có Death Up/Down** trong Zombie_Small. KHÔNG thêm Death Up/Down vào data hoặc Inspector.
- First Death và Second Death là **hai animation thay thế**, không tự động ghép thành một chuỗi. Có thể chọn First/Second/Random trong Inspector **đây là phương án do assistant đề xuất, CHƯA được người dùng xác nhận thực tế**.
- Nếu hướng hiện tại là Up/Down, chọn một bên Left/Right dựa vào horizontal aim hoặc lastSide theo thuật toán đã thống nhất trong phiên làm việc; không giả vờ có clip Up/Down.
- Các sheet Attack chưa được tích hợp vào logic Zimbo Attack, nhưng có thể tận dụng khi thực hiện bước đó.

## F. Trạng thái thực tế — cần phân biệt nghiêm ngặt

### ĐÃ được người dùng xác nhận trong Unity
- Player movement, mouse aim và 2.5D Player Camera Face hoạt động đúng.
- Zimbo AI/NavMesh movement và Zimbo Camera Face hoạt động đúng.
- Bullet light đã chọn **No Shadows** (không phá thiết lập này).
- **Zimbo HP & Bullet Damage hoạt động đúng**: người dùng trực tiếp nói **"oke nó hoạt động"** sau khi nhận ZimboEnemyHealth.cs và bản ZimboProjectile.cs tích hợp damage trong chat.

### ĐÃ GỬI CODE trong chat nhưng CHƯA được xác nhận hoạt động
- Knockback Zimbo khi trúng Projectile, chỉnh lực riêng từng prefab.
- Player giảm nhẹ tốc độ khi bắn (Shooting Speed Multiplier và Duration).
- Death Animation Zimbo, Scale/Blink, thời gian giữ frame, hủy object sau animation.
- Các bản chat sau đã gửi code cho **ZimboEnemyVisualData.cs, ZimboEnemyVisual.cs, ZimboEnemyHealth.cs**, và một **ZimboEnemyVisualDataEditor.cs** mới (auto-find sheet, chỉ Death Left/Right, 2 variants). **Chưa có bằng chứng người dùng đã copy/compile/test thành công**. Không gắn nhãn hoàn tất.
- Phần code trong chat **KHÔNG tự động nằm trên GitHub**. Bản GH tại thời điểm quét không có ZimboEnemyHealth.cs và ZimboEnemyVisualDataEditor.cs. Không được dựa vào code GH cũ để ghi đè bộ local đã nâng cấp.
- Trong các lượt trước assistant từng đưa sai cấu trúc Death 4 hướng và DeathFrames ở Health; **các bản thiết kế đó đã bị bác bỏ, KHÔNG DÙNG LẠI**.

### CHƯA triển khai/CHƯA xác nhận
- Zimbo Attack gây sát thương và Player HP/Damage.
- Hit reaction/surface impact đúng từng bề mặt: Zimbo, gỗ, kim loại, đất, đá; VFX Particle System, surface identifier/database và pooling dự kiến.
- Zimbo spawn waves/progression.
- Infinite Map/Chunks/Seed.
- Game Loop, UI hoàn thiện, save, optimization PC/mobile.

### BƯỚC ĐANG LÀM / ƯU TIÊN TỨC THỜI
**Hoàn thiện và kiểm thử Death Animation/Death Disappear, Knockback Zimbo và Player Shooting Slowdown**. Death đúng **Left/Right, First/Second**, nguồn frame trong **ZV_ZimboSmall**, tool gán spritesheet trong Inspector theo phong cách tool vũ khí, không tách data sang Health. Không nhảy sang Bullet Impact cho đến khi người dùng xác nhận phần này ổn.

## G. Luồng tích hợp mong đợi (chưa xác nhận runtime)

1. ZimboWeaponCombat tạo projectile prefab theo súng; ZimboProjectile dùng SphereCast hit vào collider enemy; tìm ZimboEnemyHealth trên parent và gọi TakeDamage với damage + hướng bay + lực knockback.
2. Nếu HP còn: knockback qua CharacterController; AI vẫn chạy theo NavMesh nhưng phải tránh giật/đè vận tốc; test với nhiều Zimbo.
3. Nếu HP=0: Health đánh dấu dead, dừng EnemyMovement/agent và vô hiệu collider; **EnemyVisual vẫn BẬT** để tự phát animation Death side đúng hướng (First hoặc Second).
4. EnemyVisual không được tiếp tục thay Sprite bằng Idle/Walk khi chết; Camera Face còn hoạt động; khi cuối clip kết thúc, Health đợi, giữ frame, Scale/Blink tùy mode và Destroy.
5. Player shooting slowdown: chỉ khi bắn hợp lệ thành công theo fire-rate/weapon visual, giảm nhẹ tốc độ trong thời gian ngắn, không sửa hướng input hay aim.
6. Inspector Enemy Visual Data: gán Sprite Sheet bằng drag/drop và auto-fill frame theo thứ tự rect (trên xuống dưới, trái sang phải), preview, nút cập nhật, auto-find sheet **không ghi đè dữ liệu đã có**.
7. Đặc biệt: script ZimboEnemySetupEditor gốc **không cập nhật ZV_ZimboSmall khi đã tồn tại**; muốn làm chức năng gán sheet phải mở rộng Editor VisualData riêng, không dùng lại menu Create Setup để mong nó cập nhật asset.

## H. Roadmap đã thống nhất ở các chat trước (định hướng, không phải % tiến độ đo chính xác)

1. Movement, camera/weapon base, Zimbo AI + camera face — confirmed.
2. Zimbo Health & projectile damage — confirmed.
3. Zimbo Death Animation/Disappear + knockback + shooting slowdown — đang triển khai/chờ test.
4. Surface bullet impact (Particle System Shuriken cho PC và mobile, pooled; wood/metal/soil/stone/Zimbo).
5. Zimbo Attack, Player HP/damage, death/player reactions.
6. Enemy spawning.
7. Infinite Map gồm **các chunk prefab ĐƯỢC THIẾT KẾ SẴN nguyên khối** (đã có vật cản + decor), tải/unload chunk vô hạn theo **seed**; **Unity Editor trực quan** chỉnh luật adjacency/chunk nào kề chunk nào; KHÔNG procedural spawn từng món decor.
8. Game loop, UI, performance/optimization; PC first, Android/iOS later.

## I. Quy trình khởi động cho CHAT MỚI — hành động bắt buộc

Khi người dùng gửi link hoặc nội dung file handoff này, hãy:
1. **ĐỌC GDD MỚI NHẤT TRÊN NHÁNH `ai-context` TRƯỚC**, nhất là mục **0A** (quy trình thiết kế GDD và điểm dừng) cùng các mục mới nhất; sau đó đọc toàn bộ hồ sơ này và bộ luật AI. Xác nhận rõ các vấn đề đang thiết kế, các phần đang triển khai & chưa xác minh; **không hỏi lại những gì đã ghi rõ**.
2. Kết nối và **chỉ đọc** GitHub repo trên main; kiểm tra HEAD, tree, script, asset, prefab và Editor liên quan. Nếu không có quyền đọc repo private, nói rõ; không giả vờ đã đọc.
3. Với các script đã được sửa CHỈ Ở UNITY/CHAT mà GH còn cũ, phải đối chiếu bản mới nhất có trong chat, hoặc lấy bản local khi việc sửa đòi hỏi độ chính xác. **Không viết lại từ bản GH cũ làm mất tính năng.**
4. Lập danh sách phụ thuộc trước khi đổi code (Player/EnemyVisual/EnemyHealth/Projectile/Editor/Prefab/Data).
5. Gửi **nguyên file C#** cho TẤT CẢ file được thay; code trực tiếp trong chat; hướng dẫn Inspector ngắn, chính xác. Không tạo download artifact thay cho code.
6. Khi người dùng **chọn hoặc đính chính thiết kế**, cập nhật **GDD** chi tiết và **Project Context** bản tóm tắt/bàn giao trên `ai-context` (đọc SHA mới trước khi ghi). Khi người dùng **test xong hoặc báo thay đổi code**, cập nhật **Project Context** với ngày, kết quả, thay đổi và phần chưa kiểm thử; chỉ sửa **AI_PROJECT_WORKING_RULES** khi có yêu cầu đổi luật. Không tự viết code/gameplay hay tài liệu khác trên GitHub.
7. Cập nhật khi cần **ngay trong phiên làm việc**, không tuyên bố có thể tự chạy nền nếu chưa thiết lập automation thực sự.
8. Nếu người dùng yêu cầu không được động GitHub trong một lượt, ưu tiên yêu cầu mới nhất; không tự ý sync file lúc đó.

## J. Changelog của hồ sơ

- **2026-10-30 — Tạo file handoff lần đầu:** Đưa bối cảnh từ chat Zimbo.exe, kiểm kê repo/asset hiện tại, phân biệt code GH với local đã xác nhận; ghi quy tắc **chỉ file này được ghi trên GitHub**; ưu tiên Death Editor/Left-Right First-Second + Knockback/Shooting Slowdown chờ test.

## K. Chỗ để bổ sung sau mỗi milestone

Mỗi cập nhật mới, ghi ngắn theo khuôn:
- Ngày:
- Commit HEAD GitHub mã gameplay đã đối chiếu (không nhầm commit hồ sơ):
- Yêu cầu mới:
- Những file gửi trong chat / những file người dùng đã áp dụng:
- Kết quả test Unity: **CONFIRMED / UNCONFIRMED / FAILED**:
- Rủi ro/hạn chế và phụ thuộc:
- Bước tiếp theo:
- Quy tắc/quyết định mới của người dùng:

**Chốt:** Chat mới đọc file này để tiếp tục dự án, nhưng vẫn phải kiểm tra code mới nhất và không được khẳng định "đã hiểu/quét toàn bộ dự án" nếu thực tế mới chỉ xem tên file hoặc metadata.

## L. Kiểm toán WD / Combat (2026-10-30, đang sửa — CHƯA xác nhận runtime)

- Người dùng báo: chỉnh `WD_*` trong Inspector không ảnh hưởng Play, đặc biệt `WD_Shotgun.spreadAngle`. Người dùng xác nhận các chức năng đang làm trước đó hoạt động; tránh lùi code local đã test.
- **Đã đối chiếu mã GitHub:** `Assets/_Project/Weapon Data/WD_AK.asset`, `WD_Pistol.asset`, `WD_Shotgun.asset`, `WD_Bat.asset` thật sự có trong repo (đừng chỉ tìm `Assets/_Project/Data/`).
- Giá trị WD tại GitHub: AK fireRate=8, magazine=30, reload=2, perShot=1, spread=4°, range=18; Pistol 4,12,1.5,1,2°,14; Shotgun 100,6,3,3,90°,8; Bat fireRate=1.5, magazine=0, reload=0, meleeDamage=15, meleeRange=1.2.
- Bug đã xác nhận bởi code: `WeaponVisualDirection.GetAttacksPerSecond()` dùng `rifleAttacksPerSecond=8`, `pistolAttacksPerSecond=3`, `shotgunAttacksPerSecond=1`, `meleeAttacksPerSecond=2` thay vì `WeaponData.fireRate`; `ZimboWeaponCombat` dùng `shotgunPelletCount`, `shotgunSpreadAngle`, `shotgunProjectileRange`, `projectileRange` trong component thay vì WD.projectilesPerShot/spreadAngle/projectileRange; với AK/Pistol không có WD.spreadAngle. `WD.magazineSize/reloadTime` lưu nhưng chưa có gameplay; `WD.meleeDamage/meleeRange` thuộc melee combat chưa tích hợp.
- Scene lưu shotgunPelletCount=4, shotgunSpreadAngle=20, shotgunProjectileRange=3, trong khi WD_Shotgun=3/90/8; dẫn đến thay đổi WD không có tác dụng.
- **Chính sách sửa:** WeaponData là nguồn thống nhất cho fireRate/projectilesPerShot/spreadAngle/projectileRange/magazineSize/reloadTime (một phát Shotgun tiêu hao 1 ammo nhưng bắn nhiều pellet, mỗi pellet spread random). Combat vẫn giữ projectileSpeed, spherecast radius/layer mask và flash prefab, projectile prefabs giữ Damage/Knockback local; muzzle database/F7 và Player CameraFace không thay. Shotgun vẫn semi-auto một lần mỗi click dù WD.fireRate cao.
- Thay đổi đề xuất gửi nguyên file trong chat: `WeaponVisualDirection.cs` và `ZimboWeaponCombat.cs` (bảo toàn `ApplyShootingSlowdown()` ở bản local); KHÔNG sửa các gameplay script trên GitHub. Trạng thái CHƯA TEST; chờ người dùng thử WD trong Unity, báo kết quả rồi **NHẮC COMMIT** khi hoàn thành.
- Nhắc người dùng kiểm tra `PlayerEquipmentVisual` đang chọn đúng WD slot và chọn lại súng, và lưu các sửa Inspector ở ngoài Play Mode. File `ZimboEnemyHealth`, Editor/Visual Death và Projectile có thể mới hơn GitHub.


## M. Thiết kế WD knockback / Death First-Second / manual reload (2026-10-30, CHƯA KIỂM THỬ)

- Yêu cầu mới: Damage/Knockback của vũ khí được điều khiển trong WD thay vì chỉnh force trên từng projectile prefab. Khi viên đạn gây sát thương chí mạng, chọn Death First/Second từ chính WD của vũ khí đã bắn. First là animation cơ bản, Second là hiệu ứng mạnh hơn; WD Shotgun/Bat mặc định Second; WD Rifle/AK/Pistol mặc định First. Giữ tuỳ chọn Auto/First/Second để người dùng override trong từng WD. Đừng mô tả chi tiết hình ảnh bạo lực. Death chỉ có Left/Right, First/Second KHÔNG ghép vào nhau.
- WD fields mới trong code đề xuất: `projectileDamage` (mặc định 20 cho mỗi viên/pellet), `knockbackForce` (mặc định 4), `ZimboDeathVariant deathVariant=Auto`, `ResolveDeathVariant()`. Các WD asset hiện có không tự có giá trị knockback riêng 3/4/7/6 khi chưa chỉnh trong Unity; đó là GIÁ TRỊ ĐỀ XUẤT cân chỉnh, không phải asset đã được thay.
- Combat copy impact WD vào mỗi Projectile qua `ConfigureWeaponImpact(WeaponData)` trước `Initialize`. Projectile dùng SphereCast hiện tại, gọi overload `ZimboEnemyHealth.TakeDamage(amount, direction, force, variant)`; Health dừng AI khi chết rồi gọi Visual `PlayDeath(variant)`, đợi clip hoàn thành rồi Scale/Blink/Destroy.
- `ZimboEnemyVisual.PlayDeath()` overload cũ vẫn giữ để tương thích; khi có WD thì override DeathSelection trong Inspector, khi không có WD thì Inspector là fallback. Data/Editor ZV dùng các sheet Left/Right First/Second cũ, không viết lại.
- WD damage trước đó chỉnh trong Projectile prefab có thể đã được người dùng tuỳ biến: PHẢI nhắc chuyển giá trị prefab sang WD vì bản code mới ưu tiên WD cho projectile do Player bắn. Fallback prefab damage chỉ dùng nếu projectile không có WD.
- Manual reload: code Combat đã đề xuất phím R, magazine/reloadTime từ WD, auto reload khi rỗng tuỳ chọn, giữ ammo riêng mỗi WD khi đổi vũ khí. Chưa có ammo reserve, UI, reload animation. `WeaponVisualDirection` phải để `playShootOnLeftClick=false` khi Combat xử lý click để tránh fire-rate bị gọi 2 lần. Reload là đề xuất/chưa test.
- Bat/Melee: cần nhớ `ZimboWeaponCombat` trước đây chỉ để Bat phát animation, KHÔNG tạo hit; để WD_Bat.Second thực sự kích hoạt, cần tích hợp melee hit trong Combat bằng WD.meleeDamage/meleeRange/knockbackForce/deathVariant. Phải giữ nguyên attack animation, không vô tình bỏ Bat khi sửa Combat. Thời điểm áp dụng hit có thể khởi đầu mỗi lần attack thành công, nên kiểm thử cảm giác/timing sau.
- KHI GỬI CODE: nguyên toàn bộ file `WeaponData.cs`, `ZimboWeaponCombat.cs`, `ZimboProjectile.cs`, `ZimboEnemyHealth.cs`, `ZimboEnemyVisual.cs`. `WeaponVisualDirection.cs` theo bản chat trước đã dùng `equippedWeapon.fireRate`; chỉ sửa tiếp nếu cần nhưng không làm mất F7/muzzle/camera. Chưa có bất kỳ xác nhận chạy được sau lần sửa này.
- Người dùng muốn QUY TẮC NHẮC COMMIT sau khi hoàn thành chức năng và xác nhận test; chỉ được GitHub-write file handoff; người dùng tự commit các gameplay files. Không được đòi commit trước khi test thành công.


## N. Manual Reload animation / Ammo debug / Enemy Hit Flash (2026-10-30 — CODE ĐÃ GỬI, CHƯA TEST)

- Người dùng phản hồi: code trước đó dường như **tự nạp đạn**, khó test phím R và ammo nhớ theo WD khi đổi súng; reload chưa hiện animation; Zombie Small nhận damage chưa có hit feedback.
- **Đã đối chiếu asset pack và Weapon VisualData trên GitHub**: không có Sprite Sheet Hit/Hurt riêng trong thư mục `Enemies/Zombie_Small/` (20 PNG + 20 GIF, chỉ Idle/Walk/First/Second Attack và First/Second Death); các sheet **Reload đã tồn tại** và **WV_AK, WV_Pistol, WV_Shotgun đã gán frame**:
  - AK: Reload 8 frame theo 4 hướng.
  - Pistol: Reload 11 frame theo 4 hướng.
  - Shotgun: Reload First Part 4 frame + Second Part 3 + Third Part 2 (có Racking/khác), các hướng đã gán trong WV_Shotgun.
  - Body.controller hiện chỉ ghi nhận Idle/Run; ở bước này chỉ phát Reload **sprite vũ khí**, không giả nhận Body reload animation.
- **Nguyên nhân tự nạp**: bản Combat trước có `autoReloadOnEmpty = true` (có thể còn lưu serialized trên Scene); giải pháp **loại bỏ hẳn tự reload**, chỉ `R` gọi `StartReload`, tôn trọng `WD.reloadTime` và `WD.magazineSize`, lock firing trong lúc reload. Không phải cứ hết đạn là tự nạp.
- 3 FILE ĐẦY ĐỦ đã gửi trong chat để người dùng copy vào Unity (KHÔNG ghi gameplay lên GitHub):
  1. `Assets/_Project/Scripts/Player/ZimboWeaponCombat.cs`: manual R-only reload, ammo Dictionary<WeaponData,int> giữ ammo giữa equip swap; khi đổi súng đang reload sẽ hủy reload mà không reset ammo; có `showAmmoDebugHUD=true` hiển thị Weapon/AMMO/RELOADING thời gian ở Game View trong Unity Editor để test, console log begin/complete; tiếp tục WD damage, knockback, Death First/Second, Bat melee; giữ speed slow.
  2. `Assets/_Project/Scripts/Player/WeaponVisualDirection.cs`: `BeginReloadAnimation(duration)` và `StopReloadAnimation()`, sprite Reload theo progress suốt `WD.reloadTime`, AK/Pistol dùng `WeaponAnimationType.Reload`, Shotgun ghép **ba giai đoạn reload** FirstPart->SecondPart->ThirdPart theo đúng sprite đã có trong WV; không chỉnh asset, tiếp tục F7, muzzle, aim/camera, sorting, FireRate từ WD; `playShootOnLeftClick` phải TẮT nếu Combat điều khiển.
  3. `Assets/_Project/Scripts/Enemies/ZimboEnemyHealth.cs`: `enableHitFlash`, `Hit Color` (mặc định đỏ), `Hit Color Time` [0..2s] (mặc định 0.15s), đổi SpriteRenderer.color tức thì khi damage không chí mạng, lerp về originalColor, mỗi hit reset timer, trước Death reset màu rồi phát Death từ WD; giữ Knockback, HP, Scale/Blink, Destroy.
- `WeaponData.cs`, `ZimboProjectile.cs`, `ZimboEnemyVisual.cs` phải giữ từ bản chat trước gồm `ZimboDeathVariant`, `ConfigureWeaponImpact`, `PlayDeath(ZimboDeathVariant)`. Những file này trên GitHub main vẫn có thể LẠC HẬU với Unity local.
- **Cách test**: play, kiểm tra HUD ammo, bắn giảm từng viên, chờ hết đạn KHÔNG tự nạp, nhấn R mới hiện RELOADING và sprite Reload rồi đầy băng; bắn một phần, đổi phím 1-4 rồi quay lại -> ammo cũ; đánh/bắn Zimbo chưa chết -> sprite đỏ nháy rồi trở về, Death/Camera Face và Knockback vẫn đúng.
- **Chưa được người dùng test xác nhận**, KHÔNG tự đánh dấu hoàn tất, KHÔNG thúc commit milestone cho đến khi đã test. Sau khi hoạt động hãy nhắc người dùng commit thủ công, ví dụ: `Implement Manual Reload Animations and Zimbo Hit Flash`.


## O. Shotgun reload shell-by-shell — kiểm tra WV và sửa hiểu nhầm (2026-10-30)

- Người dùng lưu ý reload Shotgun KHÁC các súng khác và đã có animation trong WV. Phải kiểm tra nguyên cấu trúc WV trước khi viết tiếp. Đã đọc `WeaponVisualData.cs`, `WeaponVisualDataEditor.cs`, `WV_Shotgun.asset` trên GitHub.
- `WeaponAnimationType`: Shoot=0, Reload=1, Reload1..4=2..5 (legacy), ReloadFirstPart=6, ReloadSecondPart=7, ReloadThirdPart=8, Racking=9, Attack=10, Death=11. `WeaponVisualDataEditor` cấu hình Shotgun bắt buộc `Shoot, Racking, ReloadFirstPart, ReloadSecondPart, ReloadThirdPart`; editor còn có logic loại bỏ `Reload1..4` đối với Shotgun. Tránh sử dụng các Reload1..4 cũ trong code mới.
- Đã đọc trực tiếp `WV_Shotgun.asset`: mỗi hướng Down/Up/Left/Right đã có Shoot=3 frame, Racking=2, ReloadFirstPart=4, ReloadSecondPart=3, ReloadThirdPart=2; Left/Right còn có WeaponAnimationType.Death=6 thuộc WV (đừng nhầm Death enemy).
- **LỖI của code assistant gần nhất**: ghép ba phase First->Second->Third rồi nạp đầy băng; không hỗ trợ kiểu nạp shotgun từng viên, và bỏ qua Racking. Người dùng nhắc riêng vấn đề này; sửa trước khi coi reload hoàn thành.
- **Thiết kế đề xuất, CHƯA xác nhận chính sách gameplay của người dùng và CHƯA CODE/TEST:** FirstPart mở đầu, SecondPart lặp cho MỖI viên + tăng ammo mỗi chu kỳ, ThirdPart kết thúc, Racking là thao tác riêng khi thích hợp; ngắt reload hợp lệ khi còn đạn. WD.reloadTime phải được định nghĩa rõ là mỗi viên hay toàn bộ quá trình (cần chọn nhất quán); animation visual theo timeline nội bộ không nạp đầy ngay. Không khẳng định ý nghĩa phase được nhà sản xuất định nghĩa từ filename: đây là đề xuất game logic.
- Trạng thái sau câu hỏi này: mới phân tích/giải thích, **CHƯA gửi code sửa**; khi sửa gửi toàn bộ mọi .cs thay trong chat, không ghi gameplay trên GitHub. Khi Unity test thành công nhắc người dùng tự commit.


## P. Shotgun reload / Racking — yêu cầu ĐÃ XÁC NHẬN trực tiếp (2026-10-30)

- Người dùng xác nhận Shotgun **nạp từng viên**: `Reload First Part` bắt đầu, `Reload Second Part` lặp từng viên và tăng ammo +1 chỉ khi hoàn tất animation chu kỳ, `Reload Third Part` kết thúc. `WD_Shotgun.reloadTime` được hiểu là **thời gian nạp mỗi viên**, First/Third duration theo animation FPS của `WV_Shotgun`.
- **QUY TẮC BỔ SUNG VỪA XÁC NHẬN:** Khi Shotgun bắn **một phát** (một trigger, không phải mỗi pellet), phải chạy `Shoot` rồi `Racking`. Khi hoàn thành reload (Third Part) phải phát thêm `Racking`. Racking dùng animation `WeaponAnimationType.Racking` (2 frames/12 fps trong WV_Shotgun các hướng).
- **INTERRUPT:** Trong First/Second/Third của quá trình nạp, nếu hiện có ít nhất **1 viên** trong băng, nhấn chuột trái phải **hủy ngay reload (giữ lại ammo đã nạp, không cộng viên đang dở)**, bắn 1 phát, rồi Shoot->Racking. Nếu còn 0 viên, click không bắn và reload tiếp. Racking sau bắn và sau reload không được lặp hoặc đồng thời. Shotgun vẫn semi-auto một click một shot.
- Chỉ nhấn R mới khởi động reload; KHÔNG auto-reload hết băng. Ammo giữ riêng theo từng WD khi đổi súng; đổi súng khi đang nạp hủy tiến trình và giữ các viên đã nạp xong.
- Giải pháp kiến trúc: Combat state machine authoritative ammo & timing (shot rack pending, reload first/insert/third/final rack), WeaponVisualDirection chỉ render đúng clip WV theo từng phase và expose duration theo frame count/FPS; lưu ý WD_Shotgun.fireRate=100 trên GitHub => không ép Shotgun Shoot clip chạy ở FPS quá cao chỉ để khớp fire rate, Racking quyết định thời điểm được bắn phát tiếp theo. Rifle/Pistol reload whole-mag giữ nguyên.
- **Trạng thái:** Người dùng vừa bổ sung đặc tả, **chưa xác nhận bản sửa state machine chạy thành công**. Mọi file gameplay gửi nguyên file trong chat; chỉ cập nhật GitHub file handoff này. Sau khi user xác nhận test nhắc họ tự commit gameplay.


## Q. Quyết định về FPS Reload vs WD Reload Time và bước tiếp theo (2026-10-30)

- Người dùng nhận thấy thời gian phát frame reload trong WV và thông số WD.reloadTime có thể không đồng nhất, **chủ động yêu cầu GIỮ NGUYÊN hiện trạng**, không sửa đồng bộ FPS/Reload Time ở thời điểm này. Đừng tự ý "fix" phần reload Shotgun hiện hành; chỉ đổi khi người dùng yêu cầu.
- Reload Shotgun đã được mô tả: First/Third/Racking dựa trên frames/FPS của WV, Second Part mỗi viên theo WD.reloadTime, có thể hủy nạp để bắn khi còn >=1 viên; người dùng chưa xác nhận kiểm thử tất cả các case, nên tránh tuyên bố toàn bộ hoàn tất.
- Người dùng hỏi bước tiếp theo; ưu tiên: (1) nếu gameplay reload/knockback/death/hit flash đã chạy ổn, **nhắc người dùng commit thủ công** checkpoint `Complete Weapon Combat, Reload and Enemy Hit Feedback`; (2) triển khai **Bullet Impact System** theo bề mặt Zimbo, ground/grass, wood, metal, stone/concrete dùng Particle System và dữ liệu vật liệu phù hợp; (3) sau đó **Zimbo Attack / Player HP / Player damage / Player Death**; sau đó Enemy Spawning. Không cần viết code Bullet Impact cho đến khi người dùng yêu cầu bắt đầu chức năng.
- Quy tắc chỉ file context này được sửa trên GitHub giữ nguyên. Nếu người dùng nói đã hoàn tất và kiểm thử, ghi xác nhận cụ thể và nhắc commit.



## R. Quy tắc nhánh lưu Context và hệ Bullet Impact V1 (30/10/2026)

- Người dùng không muốn commit tài liệu AI riêng trên **main**. Sửa file được GitHub ghi bằng commit; nhánh **ai-context** được tách từ main. Từ mốc này, hồ sơ chỉ cập nhật trên **ai-context**, chat mới đọc với ref: ai-context, không mặc định bản trên main là mới nhất. Commit tài liệu cũ trên main vẫn là lịch sử, không tự xóa. Quyền tài liệu về sau mở rộng GDD/Rules nhưng vẫn giới hạn theo user cho phép.
- User commit **Complete Weapon Combat, Reload and Enemy Hit Feedback** ngày 30/10/2026 (commit 54159d1fd2c6, được merge tại 170b8b44f84a). GitHub main lúc đó có **ZimboProjectile.ConfigureWeaponImpact()** và **ZimboEnemyHealth**, chưa có Impact manager/prefab.
- User yêu cầu Bullet Impact System: dùng RaycastHit từ SphereCast đạn trước khi Destroy; Enemy qua **ZimboEnemyHealth** ở collider parent; mặt vật liệu qua marker tùy chọn **ZimboImpactSurface** trên collider/parent. Các loại đề xuất: Zimbo, Soil/Grass, Wood, Metal, Stone, Default.
- **Thiết kế V1 đã gửi, chưa tự ghi GitHub gameplay**: script **ZimboImpactSurface.cs** chứa enum/marker; **ZimboImpactEffects.cs** Scene manager với prefab ParticleSystem từng loại, pool active/inactive, tự trả pool khi IsAlive(true)==false, trục phát local +Y căn theo hit.normal. Bản **ZimboProjectile.cs** nguyên file thêm gọi manager lúc trúng nhưng giữ damage/WD/death/light/sprite physics. Không sửa Combat/WeaponVisualDirection/Health trên GitHub.
- Pool tái sử dụng ParticleSystem, tránh Instantiate tại mỗi hit sau warm-up, giới hạn maxActive; FX chỉ hình ảnh, không thay damage hay tạo light/shadows. Đạn bay ngang XZ có thể không chạm sàn ngang nếu không cắt collider; dùng marker Soil hoặc fallback Default theo bề mặt thật.
- **CHƯA TEST UNITY** tại mốc này. Khi user xác nhận hoạt động, nhắc tự commit gameplay với gợi ý **Add Pooled Surface Bullet Impacts**. Chỉ ghi tài liệu lên ai-context.


## S. Tiếp tục Bullet Impact sau khi dọn lại Git (30/10/2026)

- User đồng bộ local main trở về gameplay commit **54159d1** sau thao tác force-with-lease trên remote ref, nhắn “oke xong rồi tiếp tục đi”. AI chưa tự thấy git log local; GitHub main lúc đó xác nhận commit trên. Không chỉnh lại lịch sử main hay tự ghi file vào main.
- Đã đọc **Assets/_Project/Scripts/Player/ZimboProjectile.cs** tại SHA 54159d1: chứa ConfigureWeaponImpact(WeaponData), Initialize(direction,speed,range,radius,mask,owner,camera,sortingLayer,sortingOrder,log), SphereCastAll, ZimboEnemyHealth.TakeDamage(...), sprite billboard; chưa có Particle manager.
- Gửi lại bản thay thế **NGUYÊN FILE ZimboProjectile.cs**, giữ code cũ, thêm spawnImpactEffect=true và ZimboImpactEffects.PlayImpact(hit, health != null) trước damage. Gửi thêm ZimboImpactSurface.cs (Default/Ground/Wood/Metal/Stone) và ZimboImpactEffects.cs (ParticleSystem theo bề mặt, prefab Zimbo riêng, Default fallback, prewarm/pooling, thu hồi khi IsAlive(false), hướng hit/normal, debug).
- User cần tạo thư mục **Assets/_Project/Scripts/Combat/**, prefab **PF_Impact_Test** (Looping Off, PlayOnAwake Off, Burst, URP Particle material); đặt manager ZimboImpactEffects trong Scene, gán Default/Zimbo/Ground, Surface marker vào collider Wood/Metal/Stone. Test bằng **Cube 3D dựng đứng ngang độ cao nòng**, không bắn sàn ngang vì đạn bay XZ; kiểm tra hit layer.
- GameObject Scene **ZimboImpactManager** có Log Impacts tùy chọn; Particle prefab cần Looping Off, Play On Awake Off, Stop Action None, Simulation Space World. Không dùng light để tránh warning shadow atlas; FX chỉ sinh khi hit thật.
- **CHƯA TEST/CHƯA ĐƯỢC USER XÁC NHẬN**. Khi đạt test, nhắc tự commit **Add Pooled Surface Bullet Impacts**. Chỉ sửa Context trên ai-context, giữ main sạch.


## T. Công cụ Unity Editor tạo prefab Particle một lần nhấn (30/10/2026)

- User yêu cầu sinh prefab Particle test bằng script thay vì thao tác Inspector thủ công. AI gửi đầy đủ file Editor-only **Assets/_Project/Scripts/Editor/ZimboImpactSetupEditor.cs**, menu **Tools > Zimbo > Generate Impact Effects**; chưa ghi code repo.
- Generator đòi ZimboImpactEffects.cs đã compile; tạo **Assets/_Project/Prefabs/Combat/Impacts/**, material **M_ImpactParticle.mat** dùng **Universal Render Pipeline/Particles/Unlit**, 6 prefab **PF_Impact_{Default,Zimbo,Ground,Wood,Metal,Stone}** có shape/màu/Burst/count/lifetime/material riêng. Tạo/tái sử dụng Scene manager ZimboImpactManager và tự gán cả 6 trường prefab đã serialize.
- **Lưu ý hướng:** Cone Particle phát theo local +Z; generator đặt shape.rotation=(-90,0,0) để phát local +Y, khớp prefabEmissionAxis=Vector3.up và Quaternion.FromToRotation của runtime căn theo hit.normal. Không thêm light.
- Chạy lại không ghi đè prefab/material hiện hữu, nhưng có thể gán lại refs manager. User cần Save Scene, gắn ZimboImpactSurface vào Cube để test. **Chưa xác nhận cài đặt/kiểm thử/commit**.
- Cấm AI tự tạo/commit asset gameplay trên main; user tự copy/test và commit khi đã xác nhận. Tài liệu trên ai-context.


## U. Yêu cầu nâng chất lượng hiệu ứng Bullet Impact V2 (30/10/2026)

- User **đã test hình ảnh V1** và phản hồi hạt chỉ là **chấm vuông đục rất nhỏ, không có vệt bắn ra rõ**, chưa đạt chất lượng. Generator V1 cỡ 0.045–0.09 world unit, tốc độ chậm, generic material và một layer; **không ghi là V1 đạt yêu cầu**.
- AI gửi file Editor thay thế **ZimboImpactSetupEditor.cs** nhằm tạo V2, trước đây có sandbox .cs của chat cũ nhưng **đường dẫn không được tái sử dụng**, không sửa Combat/Projectile. Tạo folder **Assets/_Project/Prefabs/Combat/Impacts/V2/** và 6 prefab **PF_ImpactV2_{Default,Zimbo,Ground,Wood,Metal,Stone}** tách V1, không overwrite V2 đã có.
- Sinh hai Texture2D alpha mềm hình tròn và vệt thuôn, lưu .asset; hai URP/Particles/Unlit material Transparent gắn Base Map. Mỗi prefab parent flash/core và 3 child **Fast_Streaks, Flying_Debris, Soft_Dust**. Sparks/debris dùng ParticleSystemRenderMode.Stretch, lengthScale/velocityScale, speed **2.6–5.5 unit/s**, life **0.17–0.31s**; dust billboard lớn/sống lâu hơn; OverallScale=2.0f. Cone shape X=-90° để phát local +Y, manager căn theo normal.
- ZimboImpactEffects manager dùng Play(true)/Stop(true)/IsAlive(true) để quản lý cả ParticleSystem con. Menu **Tools > Zimbo > Generate Better Impact Effects (V2)** tự gán 6 refs Scene manager. Phải **THAY file Editor cũ, không tạo class trùng**, Save Scene; không thay ZimboProjectile.cs/ZimboImpactEffects.cs/ZimboImpactSurface.cs.
- Rerun không overwrite V2 prefab/material cũ; chỉnh trực tiếp Inspector hoặc chủ động xóa V2 asset nếu muốn regenerate. Có thể chỉnh OverallScale/tốc độ/kích thước, chọn V2 prefabs.
- **AI CHƯA COMPILE/TEST V2** trong Unity; user cần test trên collider đứng ở độ cao nòng. Không có lights/shadows mới. Chỉ docs ai-context, gameplay commit sau khi user xác nhận.


## V. Đạn xuyên bụi trang trí làm lá bay mà không chặn đạn (30/10/2026)

- User muốn **đạn xuyên bụi cây/cỏ trang trí, lá xanh bay ra mà đạn không dừng**. Phải phân biệt bụi trang trí với **Grass terrain Tilemap/MeshCollider mặt đất XZ** dùng NavMesh; **không gắn trigger lá toàn sàn**.
- Đã gửi **3 file C# đầy đủ TRỰC TIẾP TRONG CHAT, không download**:
  1. **Assets/_Project/Scripts/Combat/ZimboGrassBulletPassThrough.cs**: component leafBurstPrefab, OnBulletPassed(position,direction), class ZimboGrassLeafPool dùng ParticleSystem chung, giới hạn **96 active / 32 idle**, Play/Stop/IsAlive recursive, lá bay lên/hơi xuôi hướng viên đạn.
  2. Bản thay thế **Assets/_Project/Scripts/Player/ZimboProjectile.cs** giữ ConfigureWeaponImpact/Initialize, damage/knockback/death, ZimboImpactEffects.PlayImpact, billboard và WeaponData. TryFindHit dùng SphereCastAll + QueryTriggerInteraction.Collide **2 lượt**: tìm solid collider gần nhất nhưng bỏ qua grass trigger có marker; phát leaf event cho grass trigger trước solid đầu tiên, **HashSet<int> chống lặp mỗi projectile**. Nếu RaycastHit.point==Vector3.zero, hit.distance=0 do đã overlap, dùng vị trí đạn. Không bỏ qua hit rắn bình thường.
  3. **Assets/_Project/Scripts/Editor/ZimboGrassLeafSetupEditor.cs**: tạo texture alpha hình lá và bụi, 2 URP/Particles/Unlit material, prefab 2-layer **PF_GrassLeafPassThrough.prefab** ở **Assets/_Project/Prefabs/Combat/Impacts/Grass/**; menu **Tools/Zimbo/Grass/01 Generate Leaf FX**. Menu **02 Add Trigger To Selected Bushes** bản đầu tạo/reuse child **BulletGrassTrigger**, BoxCollider trigger (center Y **0.55**, size **1.2,1.3,1.2**) có marker/prefab, layer kế thừa parent; **Q/W sau đó yêu cầu thay mô hình child bằng marker trực tiếp root**.
- Setup: collider isTrigger=true, marker trên collider hoặc parent, trigger Layer nằm trong **ZimboWeaponCombat.Projectile Hit Layers**. Nếu bush có collider rắn riêng chắn đường đạn thì nó vẫn chặn; chỉ điều chỉnh collider **riêng bụi đó** khi muốn xuyên. BoxCollider center/size phải hợp sprite và chiều cao nòng XZ. Projectile **không cần Rigidbody** vì Physics.SphereCastAll; chọn nhiều bush trong Hierarchy, chạy menu 02 và Save Scene; không gắn vào tilemap sàn.
- User yêu cầu **mọi .cs nguyên file INLINE**, không link tải. Lúc ghi **CHƯA COMPILE/TEST UNITY**; cần kiểm tra trigger, hướng/tỉ lệ lá, không double-burst, đạn vẫn trúng Zimbo sau bụi. Không ghi main, docs chỉ ai-context.


## W. Sửa cấu trúc trigger bụi cây trong Hierarchy (30/10/2026)

- User bác bỏ child GameObject **BulletGrassTrigger** phát sinh không cần thiết ở phiên bản setup đầu. Với bụi cho đạn xuyên, phải gắn **BoxCollider (isTrigger=true)** và **ZimboGrassBulletPassThrough** trực tiếp lên **GameObject bụi cây sẵn có**, gán leafBurstPrefab; không tăng số object trong Hierarchy. **ZimboProjectile.GetPassThroughGrass** hỗ trợ vì dùng collider.GetComponentInParent<ZimboGrassBulletPassThrough>() và kiểm tra isTrigger.
- Nếu bush đã có collider chắn vật lý, **không tự đổi collider rắn thành trigger**; thêm BoxCollider trigger ngay trên GameObject đó, chỉ dùng child ở tình huống đặc biệt thực sự cần tách. Solid collider vẫn chặn đạn nếu chưa chỉnh theo ý user.
- **YÊU CẦU CẦN SỬA, CHƯA XÁC NHẬN TEST** tại mốc W: menu 02 của ZimboGrassLeafSetupEditor.cs phải gắn marker/BoxCollider thẳng root, không tạo child. Không tuyên bố script ban đầu đã làm đúng. User yêu cầu full C# trong chat, không dùng download.


## X. Impact V3 theo vật liệu và màu lá phù hợp SpriteRenderer bụi (30/10/2026)

- Ảnh user **Screen Shot 2026-10-30 at 20.09.42.png**: cây có màu tối, xanh oliu trầm/pixel art; lá cũ xanh chanh neon quá sáng. User nhận thấy V2 dùng Fast_Streaks cho **cả Zimbo, gỗ/cây và các mặt không phải kim loại**, khiến FX các mặt giống nhau; muốn tách riêng từng mặt.
- Nguyên nhân V2: cả **6 prefab** đều có Fast_Streaks, chỉ khác tint/count. AI gửi **ZimboImpactSetupEditor.cs toàn file** với menu **Tools/Zimbo/Generate Material Impacts V3**, tạo prefab riêng thư mục **Assets/_Project/Prefabs/Combat/Impacts/V3/**, không overwrite V1/V2. Sinh texture alpha mềm/vụn/vệt/giọt + URP/Particles/Unlit material. Hiệu ứng theo vật liệu: **Metal** chỉ có spark/vệt vàng nhanh và mảnh kim loại; **Zimbo** giọt đỏ trầm + flash đỏ mềm, **không streak**; **Wood** dăm nâu/bụi; **Stone** vụn xám/bụi; **Ground** đất/bụi; **Default** vụn/bụi trung tính. Tự gán 6 prefab cho ZimboImpactEffects Scene manager. User chạy Editor menu, Save Scene. ZimboImpactSurface marker chọn Wood/Stone/Metal; không marker dùng fallback unmarkedSurface.
- Lá: gửi **ZimboGrassBulletPassThrough.cs thay thế**: mỗi bush có leafTint mặc định **(0.29, 0.36, 0.19)** xanh oliu trầm và applyLeafTint; pool thiết lập lại ParticleSystem root.startColor theo bush mỗi emission, dust child alpha thấp; không giữ tint bush trước khi reuse.
- Gửi **ZimboGrassLeafSetupEditor.cs thay thế**: menu 01 sinh FX; menu 02 trực tiếp gắn trigger lên root bush, auto gán prefab và **lấy màu pixel từ SpriteRenderer** bằng Graphics.Blit textureRect vào RenderTexture nhỏ, ReadPixels, tính trung bình ưu tiên xanh, HSV clamp value tối đa **0.52** để tránh neon, **không cần importer Read/Write**; dọn child BulletGrassTrigger cũ nếu an toàn. Menu mới **Tools/Zimbo/Grass/03 Match Leaf Colors On Selected Bushes** chỉnh lại màu bush đã cấu hình mà không gắn trigger lại. User có thể chỉnh leafTint thủ công trong Inspector.
- Đã gửi đầy đủ cả 3 file qua CodeBlock inline, **không có source tải**. Không đổi ZimboProjectile/ImpactEffects/Combat/Reload. **CHƯA TEST UNITY**; user phải paste, compile, chạy V3 và menu 03, gán marker đúng, Save Scene. Chỉ docs ai-context.


## Y. Impact V4: physics, profile chỉnh được, màu/texture của đối tượng tùy chọn (30/10/2026)

- User muốn V3 nhỏ hơn chút, **toggle + tham số theo từng Impact**, giọt đỏ Zimbo không nhìn xoay góc cố định mà ngẫu nhiên xoay/spin/có trọng lực, nảy trên sàn, mảnh nhỏ dần về 0, tùy chọn màu hoặc texture sprite của object.
- Đã gửi **nguyên file C# trong chat**:
  1. **Assets/_Project/Scripts/Combat/ZimboImpactSurface.cs**: giữ enum Default/Ground/Wood/Metal/Stone và surfaceType; thêm overrideImpactColor, impactColor, useSourceSpriteTexture, sourceSpriteRenderer, ResolveSpriteRenderer(). Component cũ vẫn giữ surface type.
  2. **Assets/_Project/Scripts/Combat/ZimboImpactEffects.cs**: giữ tên 6 prefab field và API PlayImpact(RaycastHit,bool) (Projectile không đổi); thêm overallSize=0.7f, per-surface ImpactSettings (enabled, các multiplier amount/size/speed/lifetime, physics/gravity/bounce/dampen, randomRotation/spin, shrinkOverLifetime, matchObjectColor, sourceSpriteTexture). ParticleSystem world collision 3D, particleCollisionLayers phải là **layer ground/collider rắn 3D**, tránh Player/bush trigger. Hạt vật lý xoay/tương tác sàn, sizeOverLifetime giảm 0; pool reset theo prefab khi reuse.
- Nguồn màu: ưu tiên marker override, nếu matchObjectColor thì sample **6×6 pixel** của Sprite, cache theo Sprite; cần **Texture Importer Read/Write** để đọc trực tiếp; nếu không, dùng SpriteRenderer.tint khác trắng. Chỉ đổi màu physical debris, dust/core giữ prefab. Tùy chọn useSourceSpriteTexture dùng ParticleSystemRenderer.SetPropertyBlock cho layer Fragment/Splinter/Debris/Soil, gán _BaseMap/_MainTex và texture ST từ Sprite.textureRect; mặc định **OFF**, crop atlas/URP shader chưa chắc chính xác, **không** tạo mesh từ sprite object.
- Tích hợp: prefab V3 giữ nguyên, không chỉnh generator V3, Projectile, WeaponCombat, Reload hay leaf scripts. ParticleSystem World physics **không phải Rigidbody cho từng particle**; phải có 3D collider trên mặt đất XZ. Billboard vẫn có thể quay theo camera nhưng random startRotation/rotationOverLifetime giúp cảm giác tumbling. Giá trị mặc định: Zimbo size **0.7**, lifetime **1.6**, gravity **1.5**, bounce **0.06**, dampen **0.72**, spin **6**; global overallSize **0.7**; Metal bounce **0.35**, gravity **1.25**; Wood bounce **0.16**, gravity **0.95**.
- **CHƯA TEST/COMPILE UNITY**; cấu hình Serialized Scene cũ có thể override code defaults. Physics World Collision Quality.High với nhiều pellet tốn tài nguyên, giảm amount/maxActive hoặc tắt physics riêng bề mặt. Nếu gặp compile error thì gửi nguyên file sửa inline. Không AI commit gameplay/main; docs ai-context.


## Z. AK xuyên bụi, Impact physics và Tooltip tiếng Việt đầy đủ (30/10/2026)

- User báo **3 vấn đề hiện hữu**: (1) Metal spark dài so với V2; (2) mảnh/giọt Zimbo không rơi, chạm mặt đất collider XZ 3D, nằm lại; (3) AK không kích hoạt lá khi đi xuyên bụi. Ngoài ra **UnityException CreateImpl is not allowed ... MonoBehaviour constructor / instance field initializer** tại **ZimboImpactEffects.cs:230**, do new MaterialPropertyBlock() được tạo trong field initializer.
- AI gửi full replacement **ZimboImpactEffects.cs** và **ZimboProjectile.cs**, sau đó user yêu cầu **Tooltip tiếng Việt chi tiết trên mọi trường Inspector và chú thích code đầy đủ**; AI gửi lại cả hai file nguyên văn trong chat. Không tự ghi code GitHub.
- Manager: MaterialPropertyBlock field chỉ khai báo, tạo trong **Awake()**; giữ per-surface ImpactSettings/prefabs, overallSize, min lifetime của mảnh, ParticleSystem World 3D Collision, gravity/bounce/dampen, random spin, shrinkOverLifetime, màu/texture tùy chọn, spark Metal về tỉ lệ V2, pooling. Cần sàn XZ **MeshCollider 3D** và Particle Collision Layers đúng layer mặt đất; ParticleSystem không phải Rigidbody. Scene serialized fields từ trước có thể override code defaults, phải kiểm tra Inspector.
- Projectile: giữ Weapon damage, knockback, death variant, billboard/Muzzle/LightAnchor, SphereCast solid và FX bề mặt. Dò bụi riêng với **Physics.OverlapCapsuleNonAlloc**, không phụ thuộc solid hit mask; grassTriggerLayers mặc định all, grassDetectionRadius **0.28**, HashSet<int> chống lặp, chỉ dò trước vật chắn thật đầu tiên; GetGrassMarker yêu cầu isTrigger và marker ZimboGrassBulletPassThrough trên collider/parent.
- Scene setup: **ZimboImpactManager > Particle Collision Layers** phải trỏ layer Ground 3D collider, không phải trigger Grass; bật World Collisions và usePhysics nếu muốn. MetalSparkLength **2.6**, metalSparkSpeedMultiplier **0.7** lúc đầu, V3 prefab đang gán. Mỗi projectile prefab súng AK bật Enable Grass Interaction=true, Grass Trigger Layers gồm layer bush, chỉnh Grass Detection Radius; marker+BoxCollider trigger đúng GO bụi. 3 loại projectile prefab súng có serialized setting riêng. Chỉ bụi có marker mới không chặn đạn. Test mà không sửa Combat/Reload.
- **CHƯA XÁC NHẬN compile/chạy Unity với patch mới**. GitHub main lúc đó vẫn ở **54159d1**. Chỉ ghi docs ai-context; khi user xác nhận ổn mới nhắc tự commit.


## AA. Particle URP Lit, sửa che khuất vật thể trong 2.5D (30/10/2026)

- User thấy **Particle Bullet Impact/Grass Leaf luôn bị vẽ đè lên cả vật thể phía trước** dù hạt ở sau; object môi trường có lighting nhưng Particle material đang **URP/Particles/Unlit**. Yêu cầu hạt chịu ánh sáng và depth occlusion hợp lý.
- Đã kiểm tra Renderer assets: **Assets/Settings/PC_Renderer.asset** là URP **3D Universal Renderer**, không phải 2D; **Assets/Settings/PC_RPAsset.asset** có depth texture và Forward. **M_Pixel.mat/M_Pixel_Emission.mat** tại Assets/_Project/Art/Material/ dùng alpha clipping opaque, **_ZWrite=1**, RenderQueue **2450**, có khả năng ghi depth cho sprite. Generator V3 gán ParticleRenderer sortingOrder **90**, grass **100/90**, material Unlit.
- Gửi đầy đủ script Editor **Assets/_Project/Scripts/Editor/ZimboParticleRenderSetupEditor.cs**, menu **Tools > Zimbo > Particles > Configure Lit and Occlusion**. EditorWindow GUI có Tooltip Việt: chọn Simple Lit (mặc định) hoặc Lit, Sorting Layer, Sorting Order **0** thay 90/100, Receive Shadows, tùy chọn convert custom materials mặc định OFF, thư mục V3/Grass/V2. Script dùng PrefabUtility.LoadPrefabContents/SaveAsPrefabAsset, giữ sorting tương đối giữa layer (lá trước dust), gán sortingLayerName/sortingOrder, shadowCastingMode Off và receiveShadows có cấu hình. Clone material Unlit cũ thành material mới tại **Assets/_Project/Prefabs/Combat/Impacts/LitMaterials/**, giữ alpha texture, shader **Universal Render Pipeline/Particles/Simple Lit** (hoặc Lit), Transparent alpha blend, RenderQueue Transparent, ZWrite Off, ZTest LEqual khi có, không cast shadow, smoothness thấp, colorMode Multiply. Gán prefab mới mà không sửa Unlit cũ; không regenerate prefabs hoặc sửa combat/reload/physics.
- Unity: Simple Lit nhận real-time light nhưng rẻ hơn PBR Lit. Sorting Layer/Order ảnh hưởng xếp lớp 2D; depth test chỉ che hạt sau vật **có ghi depth buffer**. **Không thể đảm bảo occlusion đúng từng pixel với SpriteRenderer Transparent không ghi depth**, có thể cần sorting hoặc custom depth prepass/shader. Vị trí Particle phải thực sự nằm sau sprite trong 3D; manager không đổi sorting runtime nên sửa prefab tồn tại trong pool. Generator V3 không ghi đè asset cũ, đổi material không bảo đảm hoàn toàn đúng cho mọi scene; phải test Unity, **chưa xác nhận đã sửa triệt để**.


## AB. Sửa vật lý Impact, mảnh rắn sắc nét, tia lửa nhỏ không physics (30/10/2026)

- User phản hồi V3/V4: **tia lửa Metal dài như hình chữ nhật và có physics không thực tế**, dăm gỗ/mảnh bị mờ trong suốt như khói, hạt tiếp tục quay dù đã rơi và nằm lại. Yêu cầu hành vi riêng theo vật liệu, Inspector Tooltip Việt đầy đủ, script thay thế nguyên file trong chat.
- Đã gửi **ZimboImpactEffects.cs NGUYÊN FILE**: giữ 6 trường prefab, chữ ký PlayImpact(RaycastHit,bool), các setting per-surface nếu có. ImpactSettings thêm enableCoreFlash, enableFragments, enableDust, enableSparks và các tham số cũ về amount/size/speed/lifetime/gravity/bounce/dampen. Phân lớp theo tên. **Chỉ mảnh rắn** (splinter/fragment/debris/soil/droplet/chip hoặc child không phải core/spark/dust) có gravity + 3D World Collision + minimumPhysicalLifetime, alpha **1** xuyên suốt life rồi thu nhỏ gần cuối. **Spark/streak KHÔNG gravity, KHÔNG collision, KHÔNG kéo dài lifetime vật lý, KHÔNG RotationOverLifetime**, size/life ngắn. Metal shortMetalSparks=true đổi renderer thành Billboard thay Stretch; metalSparkSizeMultiplier **0.55**, metalSparkSpeedMultiplier **0.7**, metalSparkLifetimeMultiplier **0.65**, tùy chọn metalSparkLength **0.35** / metalSparkVelocityScale **0.02**, tắt Spark Trails. Flash và dust không physics, dust giữ alpha mềm. Mảnh tắt RotationOverLifetime, RotationBySpeed gần 0 khi speed dưới stopSpinBelowSpeed **0.45**, tăng đến spinSpeed khi fullSpinAtSpeed **3**, để giảm quay lúc chậm/nằm lại. Random rotation ban đầu vẫn có. Giữ tùy chọn match màu/texture source sprite. MaterialPropertyBlock chỉ tạo tại Awake để tránh Unity constructor error. Pool/hướng/damage không đổi. Scene serialized có thể override mặc định code; Particle World physics không phải Rigidbody, vẫn có chút chuyển động tồn dư.
- Đã gửi **Editor script MỚI ZimboImpactMaterialFixEditor.cs** tại **Assets/_Project/Scripts/Editor/**, menu **Tools/Zimbo/Particles/Fix Solid Impact Fragments**. Giao diện tiếng Việt: Simple Lit mặc định hoặc Lit, alpha cutoff khoảng **0.38**, Receive Shadows, Update Existing Materials. Chỉ xử lý prefab V3 và layer fragment/splinter/debris/soil/droplet/chip; **không chạm dust/spark/streak/grass**. Clone material vào **Assets/_Project/Prefabs/Combat/Impacts/LitMaterials/SolidFragments/**, giữ alpha texture/màu, dùng URP Particles Simple Lit hoặc Lit, **Opaque + AlphaClip ON + cutoff + ZWrite On + ZTest LEqual + RenderQueue AlphaTest**, two-sided, không cast shadow và có thể nhận shadow. Renderer mảnh Billboard; nếu bật có thể cập nhật derivative material hiện có, dùng PrefabUtility.LoadPrefabContents/SaveAsPrefabAsset. Mục tiêu mảnh rắn rõ nét, không khói mờ; texture gốc quá mềm có thể cần giảm cutoff. Unity URP có alpha clipping.
- Không commit main, chỉ Context ai-context. **CHƯA COMPILE/TEST UNITY**: user tự paste đầy đủ scripts, chạy menu và Play, kiểm tra layer sàn XZ Collider 3D rồi chỉnh profile.


## AC. Sửa dăm gỗ/kim loại dài bằng atlas đa giác đa dạng (30/10/2026)

- User thấy mảnh **Wood và Metal vẫn dài như vệt giống hệt nhau** dù đã alpha-clipped + Lit: nguồn gốc V3 generator tạo đúng **một texture TextureKind.Shard dài** cho mọi debris mặt rắn; đổi material không đổi hình texture.
- Gửi toàn file thay thế **Assets/_Project/Scripts/Editor/ZimboImpactMaterialFixEditor.cs**, giữ class/menu **Tools/Zimbo/Particles/Fix Solid Impact Fragments**, **THAY** bản Editor cũ, không thêm class trùng. Bản này chỉ nhắm **PF_ImpactV3_Wood.prefab > Wood_Splinters** và **PF_ImpactV3_Metal.prefab > Metal_Fragments**; **không đụng Metal_Fast_Sparks, dust hoặc mặt khác**.
- Tạo atlas texture alpha xám đa giác **4×4 = 16 hình** khác nhau, lọc Point, mảnh **3–6 góc, gần tỉ lệ 1:1**, tránh que dài. Tạo **T_Wood_VariedFragments.asset**, **T_Metal_VariedFragments.asset** trong **Assets/_Project/Prefabs/Combat/Impacts/LitMaterials/VariedFragments/**; material riêng URP/Particles/Simple Lit hoặc Lit, AlphaClip, ghi depth. Editor GUI chọn Wood/Metal, min/max size độc lập (Wood **0.13–0.23**, Metal **0.075–0.14**, trước overallSize/profile), alpha cutoff **0.45**, shader, receive shadows.
- Mảnh render **Billboard**, không Stretch, velocityScale=0, cameraVelocityScale=0, không trails. TextureSheetAnimation grid 4×4, frameOverTime=0 và startFrame=RandomBetweenTwoConstants(0,15.9999), để **mỗi particle dùng tĩnh một trong 16 hình ngẫu nhiên**, không chạy animation. Size theo khoảng, rotation 2D ngẫu nhiên ban đầu; giữ gravity, world collision, RotationBySpeed, lifetime/pool của runtime ZimboImpactEffects.
- Cần user paste nguyên file, mở menu Apply rồi Play. **TẮT Use Source Sprite Texture** ở Wood/Metal ImpactSettings và ZimboImpactSurface tương ứng, nếu không property block runtime sẽ thay atlas bằng sprite object. Nếu chạy Editor Configure Lit and Occlusion cũ với Convert Custom Materials ON **sau đó**, có thể thay material cutout mới; để OFF. Asset local Editor-generated có thể chưa lên main. **Chưa test Unity**, không AI commit main; C# inline và Tooltip Việt.


## AD. Khôi phục tia lửa Metal sau khi thay mảnh (30/10/2026)

- User báo sau tool atlas mới tạo được **Metal_Fragments**, lớp **Metal_Fast_Sparks** không thấy tia lửa. Khả năng do runtime V4 chuyển vệt Stretch mỏng sang **Billboard**, texture streak alpha quá hẹp và metalSparkSizeMultiplier **0.55**, khiến tia gần vô hình; hoặc Scene serialized metalSettings.enableSparks đang OFF.
- Đã gửi **Editor file MỚI ZimboMetalSparksRepairEditor.cs**, class trùng tên file, menu **Tools/Zimbo/Particles/Restore Metal Sparks**. **KHÔNG** regenerate V3/đụng Metal_Fragments/atlas 16 hình/physics/damage. EditorWindow Tooltip Việt cho số tia mặc định **16**, size **0.12–0.20**, lifetime **0.12–0.23 giây**, speed **1.7–3.7**, cone spread, Simple Lit/Lit và sửa Scene Manager tùy chọn.
- Tool LoadPrefabContents prefab hiện hữu **Assets/_Project/Prefabs/Combat/Impacts/V3/PF_ImpactV3_Metal.prefab**, tìm/tạo child **Metal_Fast_Sparks**; cấu hình một Burst ngắn, tia vàng, không gravity, không 3D collision, không trail/texture sheet/spin, Billboard velocityScale 0, giữ sorting theo Metal_Fragments tránh thứ tự 90–100 trước đó. Tạo texture chấm oval ngắn dày nền trong suốt **T_MetalShortSpark.asset** và URP Lit Transparent **M_MetalShortSpark_<shader>.mat** ở **Assets/_Project/Prefabs/Combat/Impacts/LitMaterials/MetalSparkRepair/**; giữ nguyên mảnh/material cũ.
- Tùy chọn sửa Scene manager qua SerializedObject của ZimboImpactEffects: đặt **metalSettings.enableSparks=true**, **shortMetalSparks=true**, **metalSparkSizeMultiplier=1.2**, **metalSparkSpeedMultiplier=0.75**, **metalSparkLifetimeMultiplier=1**, không đổi mặt khác hoặc prefab refs. Lưu prefab và Mark Scene Dirty; user tự Save Scene.
- **CHƯA TEST TOOL TRỰC TIẾP TRONG UNITY**. Nếu lỗi, sửa và gửi full script inline, không link tải. AI không ghi main/gameplay. ParticleSystem Billboard và Stretch khác cách render theo tài liệu Unity.


## AE. Kiến trúc PREFAB FIRST: Prefab Particle là nguồn thiết lập cuối (30/10/2026)

- User phản đối việc tool đổi prefab nhưng ZimboImpactEffects.cs lại **override size/gravity/lifetime/rotation/emission/render mode lúc runtime**, khiến Prefab Mode không phản ánh đúng hiệu ứng trong game: **“sao không áp dụng ngay vào prefab? để prefab làm gì?”**.
- Đã thay kiến trúc thành **PREFAB LÀ NGUỒN CHUẨN DUY NHẤT** cho các module particle, material/texture/sorting. Runtime manager **chỉ chọn prefab theo Zimbo/ZimboImpactSurfaceType, đặt tại RaycastHit, Play gồm child và quản lý pool**, không chỉnh module/material/gradient khi phát. Gửi nguyên file **Assets/_Project/Scripts/Combat/ZimboImpactEffects.cs**; giữ 6 serialized prefab refs, unmarkedSurface, surfaceOffset, prefabEmissionAxis, pool settings và static PlayImpact(RaycastHit,bool), nên Projectile không cần sửa. Thêm enable bool đơn giản từng bề mặt; **loại bỏ profile multiplier/physics runtime cũ có chủ ý**, nghệ sĩ sửa prefab hoặc bake. Xóa MaterialPropertyBlock; sửa triệt nguồn constructor error, không còn tint/texture object theo mỗi hit. Các field cũ overrideImpactColor/useSourceSpriteTexture trong marker ZimboImpactSurface **không còn được runtime Prefab First sử dụng** vì trái nguyên tắc prefab là nguồn duy nhất. Không đụng damage/Projectile/Reload.
- Đã gửi Editor file **Assets/_Project/Scripts/Editor/ZimboImpactPrefabBakeEditor.cs**, class **ZimboImpactPrefabBakeEditor**, menu **Tools/Zimbo/Particles/Bake Settings Into Prefabs**, Tooltip Việt cho tất cả profile/setting. Dùng PrefabUtility.LoadPrefabContents/SaveAsPrefabAsset chỉnh **prefab thật**, không instance Scene/clone runtime, trong 6 prefab **PF_ImpactV3_{Default,Zimbo,Ground,Wood,Metal,Stone}.prefab**. EditorWindow chọn prefab và bật/tắt enableFlash/enableFragments/enableDust/enableSparks, min/max lifetime vật lý riêng, gravity/bounce/dampen, RotationBySpeed thresholds, thu nhỏ gần cuối, collision layers/radius/max shapes chung. Root flash, dust/soft **không world collision**, spark/streak **không gravity/collision, Billboard, không trails**, các child fragment khác **World Collision 3D + gravity, không RotationOverLifetime, RotationBySpeed theo speed, cuối life thu nhỏ, alpha rắn**. Bảo toàn ParticleSystemRenderer.sharedMaterial/texture, atlas gỗ/kim loại **4×4**, startSize/startSpeed, emission count và sorting. Bật/tắt GameObject child theo profile để thấy đúng trong prefab Hierarchy. **Không nhân size/lifetime khi bake**, rerun không tích lũy sai; manager Scene cũ không còn runtime multiplier, cần kiểm tra lại kích thước trong prefab sau bake.
- **Trình tự tích hợp:** (1) thay manager, (2) thêm Bake Editor script, (3) compile, (4) menu Apply Directly to V3 Prefabs với layer collider đất 3D, (5) mở prefab thật, xem Metal_Fast_Sparks/Metal_Fragments bằng Unity Particle Preview Play vì PlayOnAwake tắt, sửa prefab trực tiếp, (6) Save Scene/Assets và Play test. Nếu Metal_Fast_Sparks thiếu thì chạy **Restore Metal Sparks trước** khi Bake; không chạy lại generator/tool cũ sau đó vì có thể ghi đè cấu hình.
- **Lưu ý Prefab Mode:** Preview không y hệt ánh sáng/occlusion/collision sàn 3D trong Scene vì prefab được mở cô lập; nhưng thông số serialized của prefab sẽ giữ và không bị runtime ghi đè. Preview bằng nút ParticleSystem Play trong Scene/Prefab, **không phải main.playOnAwake**.
- AI chỉ viết tài liệu ai-context; **CHƯA COMPILE/TEST C# TRONG UNITY**; nếu cần sửa tiếp phải gửi file đầy đủ inline với Tooltip/comment Việt, không tự commit main.


## AF. Particle FX cho đòn đánh Bat theo Prefab First (30/10/2026)

- User nói **“đòn đánh của bat hiện đang không có particle”**. GitHub main khi đó: **ZimboWeaponCombat.cs** có HandleMeleeInput gọi animation weaponVisual.TryPlayAttackAnimation() và pendingMelee; LateUpdate gọi PerformMeleeHit (OverlapSphere + ZimboEnemyHealth.TakeDamage) nhưng **không spawn Particle**. Súng có projectile/muzzle flash. **WeaponVisualDirection.cs** có IsShootAnimationPlaying, CurrentShootFrame, NextAttackTime, EquippedWeapon, animation Melee Attack từ WV_Bat.asset mọi hướng. **WD_Bat.asset**: weaponType **3** (Melee), meleeRange **1.2**, meleeDamage **15**; Player.prefab có Visual/Weapon.
- Đã gửi **hai C# nguyên file inline**, không .cs tải, không sửa WeaponCombat/Reload:
  1. **Assets/_Project/Scripts/Player/ZimboBatAttackParticles.cs**, đề xuất gắn Player/Visual/Weapon, DefaultExecutionOrder(1200), theo dõi attack animation qua IsShootAnimationPlaying và NextAttackTime token, CurrentShootFrame >= effectFrame (mặc định **0**). Phát một lần PF_BatSwing theo hướng aim XZ, offset khoảng cách/độ cao, xoay theo gameplay Camera. Tùy chọn PF_BatHit bằng OverlapSphereNonAlloc và cone dot quanh Player, bán kính theo WD_Bat.meleeRange, góc mặc định **110°**, chống lặp/giới hạn target; **chỉ FX**, không đổi sát thương. Dò FX có thể lệch Combat damage thực khi mục tiêu di chuyển/chết; muốn hit chính xác phải tích hợp Combat event sau. Tooltip Inspector Việt; Prefab Particle giữ cấu hình FX thật.
  2. **Assets/_Project/Scripts/Editor/ZimboBatParticleSetupEditor.cs**, EditorWindow menu **Tools/Zimbo/Particles/Generate Bat Attack FX**. Sinh **Assets/_Project/Prefabs/Combat/Bat/PF_BatSwing.prefab**, **PF_BatHit.prefab**, texture T_BatSwingArc.asset/T_BatHitMote.asset và material URP Particles/Simple Lit (hoặc Lit) Transparent. Swing một hạt hình trăng lưỡi liềm cong ~**0.18s**, không gravity/collision; Hit khoảng **8** hạt mềm nhỏ, thời gian ngắn, không gravity/collision, không stretch dài/trail. **Rebuild Existing Prefabs** mặc định OFF để giữ asset. Có thể auto gắn ZimboBatAttackParticles vào **Player.prefab Visual/Weapon** qua LoadPrefabContents/SaveAsPrefabAsset; Scene instance thừa hưởng nếu không override/unpack. Tooltip Việt và lưu thiết lập trong prefab; runtime chỉ spawn, không đổi module.
- Cách thử: paste 2 file, Unity compile, chạy **Generate & Install Bat Particles**, kiểm Player.prefab/Visual/Weapon đã gán component/prefab, nhấn **4** cầm Bat và **LMB** đánh; Player scene là prefab instance, Camera MainCamera tag hoặc gán Inspector. Chỉnh prefab FX trực tiếp trong Prefab Mode, offset/sorting ở component.
- **CHƯA COMPILE/TEST UNITY**; AI không ghi main, chỉ Context ai-context.


## AG. Bat chuyển từ sát thương cầu tức thời sang sóng cung Pixel quét ra ngoài (31/10/2026)

- User gửi ảnh tham khảo cung sáng pixel răng cưa và yêu cầu Bat có **Impact giống đạn**, vùng đánh hình **quạt/vành khăn XZ** với bán kính trong/ngoài và góc mở chỉnh được, **sóng vòng cung pixel lan từ Player là nguồn sát thương thực**. Bản Bat FX trước chỉ hình ảnh, còn Combat PerformMeleeHit làm damage ngay; yêu cầu mới thay nguyên tắc đó.
- Đã kiểm tra main: **ZimboWeaponCombat.HandleMeleeInput** khởi animation/pendingMelee; LateUpdate PerformMeleeHit chỉ xảy ra nếu **enableMeleeHits=true**; WeaponVisualDirection có IsShootAnimationPlaying, **NextAttackTime** token mỗi attack hợp lệ, EquippedWeapon, IsPoseEditing, animation Bat; WeaponData có meleeDamage, meleeRange, knockbackForce, ResolveDeathVariant. Manager Prefab First dùng static ZimboImpactEffects.PlayImpact(RaycastHit,bool).
- Gửi **BA script C# đầy đủ inline**, Tooltip Việt:
  1. **Assets/_Project/Scripts/Player/ZimboBatWaveAttack.cs** gắn Player/Visual/Weapon, DefaultExecutionOrder(1300), nhận animation Bat qua NextAttackTime. Inspector: minRange **0.25**, maxRange **1.6**, arcAngle **110°**, waveWidth **0.18**, travelTime **0.22**, waveHeight **0.52**, pixelStep **0.045**, arcSegments **64**, hitLayers, hitDetectionHeight **0.5**, enableWaveDamage, impactOnMarkedSurfaces, fallbackHitPrefab, Gizmo/Log. Khi attack hợp lệ, spawn độc lập ZimboBatArcWaveVisual prefab tại Player theo hướng aim XZ. Sóng tăng bán kính từ min đến max; mỗi frame Physics.OverlapSphereNonAlloc tìm mục tiêu, xét bán kính và góc qua dot; kiểm tra dải quét giữa bán kính trước và hiện tại chống bỏ lỡ khi FPS thấp; HashSet<int> chỉ hit 1 lần/mục tiêu/đòn, loại Player collider. Khi tới Zimbo, dùng collider.Raycast để lấy RaycastHit phát Impact qua manager hiện hữu, **health.TakeDamage(weapon.meleeDamage,direction,weapon.knockbackForce,weapon.ResolveDeathVariant())**. Collider bề mặt Wood/Metal/Stone có thể phát FX nhưng không damage nếu không health; bỏ Ground marker mặc định để tránh spam; fallback Particle nếu Raycast thất bại. Không sửa Gun/Reload. **BẮT BUỘC tắt Combat.enableMeleeHits cũ** để tránh sát thương tức thời/double damage; tắt/xóa Bat cosmetic cũ để không trùng FX.
  2. **Assets/_Project/Scripts/Player/ZimboBatArcWaveVisual.cs** cần MeshFilter/MeshRenderer, tạo **mesh vành quạt trên XZ** runtime, local +Z là hướng trước; BuildArcMesh(mesh,radius,width,angle,pixelStep,segments) tạo tam giác và snap pixel XZ thành cung bậc thang; Awake tạo mesh riêng, SetArc cập nhật theo frame, OnDestroy hủy. Material URP/Simple Lit, không dùng Unlit.
  3. **Assets/_Project/Scripts/Editor/ZimboBatWaveSetupEditor.cs** menu **Tools > Zimbo > Particles > Generate Bat Pixel Arc Wave**; tạo **PF_BatArcWave.prefab**, **M_BatArcWave.mat** (URP Simple Lit opaque có ZWrite/depth), **MESH_BatArcPreview.asset** lưu bền với BuildArcMesh để thấy Prefab Mode; Rebuild Wave Assets mặc định OFF để giữ chỉnh tay. Có thể auto cài ZimboBatWaveAttack lên Player.prefab/Visual/Weapon và Scene Player, gán wavePrefab/PF_BatHit, xóa ZimboBatAttackParticles cũ, đặt **ZimboWeaponCombat.enableMeleeHits=false** trên prefab và Scene instances. Tooltip Việt.
- Cài: paste 3 file, compile, chạy **Generate & Install Bat Wave** với Disable Old Melee Hits=true và Update Scene Players=true; kiểm Player/Visual/Weapon có wave prefab và Combat meleeHits=false, chỉnh min/max/angle/timing/hitLayers, Save Scene, cầm Bat (4), đánh. Cần ZimboImpactManager cho FX. Hạn chế: collider.Raycast có thể fail target phức tạp, surface multi-collider có thể phát FX nhiều lần dù health dedup; Wave Mesh ở mặt XZ cao waveHeight, xét tâm collider nên damage gần đúng. Mesh là hình ảnh, damage là **logic dải quét hình quạt**, không phải body vật lý. **CHƯA COMPILE/TEST UNITY**; nếu lỗi cung cấp nguyên file inline. Không sửa main.


## AH. Đồng bộ Bat Wave với animation, Gradient màu, lưới pixel và offset vũ khí (31/10/2026)

- User muốn **trễ trước khi gây damage phù hợp animation Attack**, **Gradient Color Over Lifetime** chỉnh Inspector, bước pixel hợp Pixel Art trong game và **offset bám vũ khí đang di chuyển**. Đã gửi bản C# thay thế nguyên file, Tooltip tiếng Việt cho toàn bộ serialized settings.
- Đối chiếu GitHub main sprite importer: **Bat_down_attack-Sheet4.png.meta**, **Bat_up_attack-Sheet4.png.meta** và Gun Idle meta có spritePixelsToUnits **16 (16 PPU)**, filterMode **0 (Point)**. 1 world pixel = **1/16 = 0.0625 Unity unit**. Camera 3D nghiêng nên snap world XZ có thể khác kích thước pixel hiển thị trên màn hình; có chế độ snap theo screen-space đưa đỉnh Mesh qua Camera, lượng tử hóa màn hình X/Y, rồi chiếu lại độ sâu cũ (chỉ xấp xỉ theo phối cảnh).
- Đã gửi **3 file**:
  1. **ZimboBatWaveAttack.cs thay thế** giữ tên các serialized fields: minRange, maxRange, arcAngle, waveWidth, travelTime, waveHeight, pixelStep, arcSegments, hitLayers, hitDetectionHeight, enableWaveDamage, impactOnMarkedSurfaces, fallbackHitPrefab, maxTargetsToProcess, showAttackGizmos, logWaveHits, weaponVisual, playerMovement, wavePrefab. Thêm **attackStartDelay=0.08 giây** từ animation được chấp nhận: cả sóng hình và quét damage bắt đầu sau thời gian windup; **additionalDamageDelay=0** mặc định để damage khớp sóng, tăng dương nếu muốn damage theo sau sóng.
  - Enum **WaveOriginMode: Player / Weapon / CustomTransform**, customOrigin, wavePositionOffset **X = phải theo hướng aim XZ, Y = cao, Z = trước aim**, áp dụng cả wave và vùng damage; waveHeight thêm cao độ hình ảnh, hitDetectionHeight thêm cao độ dò physics. **PixelSnapMode** nằm class visual, serialized pixelSnapMode=MatchSpritePPU; pixelReferenceRenderer tùy chọn, auto lấy Weapon SpriteRenderer; fallbackPixelsPerUnit=**16**, spritePixelsPerStep=**1** → bước **0.0625**; pixelStep=0.0625 dùng cho ManualWorldStep; screenPixelsPerStep=**2**, tùy chọn ước lượng bước screen theo Pixel-to-World qua Camera. CameraScreenPixels snap đỉnh mesh trong screen pixel blocks giữ độ sâu cũ; None tắt snap.
  - Hệ giữ **List<WaveState>** theo token attack NextAttackTime; chờ delay rồi mới chốt vị trí/hướng gốc theo vũ khí đang di chuyển; cho phép nhiều wave chồng thời gian thay vì hủy wave cũ. Visual SetArc + SetNormalizedLifetime chạy theo tiến trình; damage quét riêng có delay, cùng hình quạt/cung và OverlapSphereNonAlloc, mỗi target 1 hit, Impact từ ZimboImpactEffects, damage/knockback/death theo WD; **không** sửa Combat/Reload, phải tắt Combat.enableMeleeHits.
  - Gizmos xem trước với offset và min/max/arc.
  2. **ZimboBatArcWaveVisual.cs thay thế** giữ static BuildArcMesh(Mesh,float,float,float,float,int) để Editor cũ chạy, thêm SetArc(... PixelSnapMode, Camera, int screenPixelBlock); enum PixelSnapMode: None / ManualWorldStep / MatchSpritePPU / CameraScreenPixels. Snap XZ world hoặc qua Camera.WorldToScreenPoint → lượng tử hóa theo pixelRect → ScreenToWorldPoint rồi InverseTransformPoint. Dùng bản mesh runtime tạo tại Awake, hủy khi OnDestroy; không sửa preview mesh asset gốc.
  - Component prefab **PF_BatArcWave** có enableColorOverLifetime=true và Gradient colorOverLifetime điều khiển RGB/alpha, mặc định trong Reset() và menu **Reset Color Over Lifetime to Default** (vàng nhạt, alpha fade in/out). SetNormalizedLifetime đánh giá gradient nhân base material color, MaterialPropertyBlock khởi trong **Awake** (không field initializer) để set _BaseColor từng instance, tránh lỗi UnityException cũ. Gradient trên prefab là nguồn chuẩn; runtime chỉ đọc/evaluate. **Material Transparent Lit/SimpleLit BẮT BUỘC**, Opaque bỏ qua alpha fade.
  3. Editor mới **Assets/_Project/Scripts/Editor/ZimboBatWaveMaterialUpgradeEditor.cs**, menu **Tools/Zimbo/Particles/Enable Bat Wave Gradient**: nâng **M_BatArcWave.mat hiện hữu tại Assets/_Project/Prefabs/Combat/Bat/** sang Transparent Alpha Blend ngay trên material, giữ shader Simple Lit/Lit, texture/base color; SrcBlend SrcAlpha/DstBlend OneMinusSrcAlpha, ZWrite Off, ZTest LEqual, renderQueue Transparent; không regenerate Particle/mesh/Combat. Không chạy generator cũ với Rebuild Wave Assets ON vì sẽ làm material trở lại Opaque. Nếu gradient prefab cũ toàn trắng, mở PF_BatArcWave và gọi Reset Color Over Lifetime to Default rồi chỉnh.
- Setup: thay 2 script Player, thêm Editor material upgrade, compile, chạy **Enable Bat Wave Gradient**, chỉnh gradient prefab; Player/Visual/Weapon > ZimboBatWaveAttack đặt attackStartDelay, additionalDamageDelay=0, OriginMode Weapon, wavePositionOffset=(x,y,z), MatchSpritePPU (tự đọc Bat Sprite 16 PPU), spritePixelsPerStep=1 hoặc CameraScreenPixels cho camera nghiêng. Combat.enableMeleeHits=false; không bật BatAttackParticles cũ đồng thời. **CHƯA TEST UNITY**, code user paste local, GitHub main chưa được AI sửa. Nếu sửa lỗi, gửi nguyên C# + Tooltip Việt; chỉ docs ai-context.


## AI. Commit gameplay Bat Wave và cảnh báo component Combat bị gắn trùng trong Scene (31/10/2026)

- User xác nhận đã **commit/push Unity local**. GitHub main xác minh commit **42cd6e33f1ff55d07115f3325cd811a4b6ae1ac8**, message **Bat Wave Attack**, thời điểm UTC **30/10/2026 18:31:59**, hơn gameplay commit trước **54159d1fd2c6** một commit. Giữ main không có tài liệu AI.
- Commit có **ZimboBatWaveAttack.cs**, **ZimboBatArcWaveVisual.cs**, **ZimboBatWaveSetupEditor.cs**, **ZimboBatWaveMaterialUpgradeEditor.cs**, **PF_BatArcWave.prefab** cùng mesh/material; có Impact V3/Prefab First, assets lá khi đạn xuyên bụi, **ZimboImpactEffects.cs**, **ZimboImpactSurface.cs**, Projectile sửa, Player prefab/Scene và WD settings. Đây là **file thật có trên main ở mốc này**, khác các ghi chú mã local-only trước đó.
- **XUNG ĐỘT SERIALIZED SCENE/PREFAB CẦN KIỂM TRA:** **Assets/_Project/Prefabs/Player.prefab** root có ZimboWeaponCombat **enableMeleeHits: 0**, child Visual/Weapon có ZimboBatWaveAttack trỏ BatArcWave. Nhưng **Assets/_Project/Scenes/SampleScene.unity** có Player prefab instance **1904896912159588771**, bị thêm một **component ZimboWeaponCombat scene-only đang active ID 2129328829**, **enableMeleeHits: 1**; m_RemovedComponents: [] nên component kế thừa vẫn tồn tại. Có nguy cơ Combat/input bị xử lý **2 lần**, melee damage cũ diễn ra ngay cùng Wave. **ZimboWeaponCombat.cs chưa có guard chống trùng**. Đề xuất user mở Player Inspector, **Revert Added Component** với component scene-only, giữ combat gốc của prefab và tham chiếu, giữ enableMeleeHits=false. Đây chỉ là đề xuất sửa Unity phía user, **CHƯA ĐƯỢC SỬA** và AI không đổi main.
- **M_BatArcWave.mat** trên main Transparent (_Surface:1, _SrcBlend:5, _DstBlend:10, _ZWrite:0); **ZimboBatArcWaveVisual.cs** có colorOverLifetime/SetNormalizedLifetime; **ZimboBatWaveAttack.cs** có attackStartDelay/additionalDamageDelay/MatchSpritePPU/weapon offset. GitHub xác minh mã và serialized asset, **không chứng minh đã compile hoặc visual/test Unity**.
- Chưa có user xác nhận tất cả Bat Wave/Impact runtime thành công ở lượt này; cần theo latest main SHA và Unity local. Nếu sửa code, gửi C# **nguyên file trực tiếp** có Tooltip Việt. AI chỉ ghi handoff ai-context, không sửa gameplay main.


## AJ. Bat Wave góc cung 360° và nhập số Inspector không hạn chế Slider tùy tiện (31/10/2026)

- User muốn **ZimboBatWaveAttack.Arc Angle đạt 360°** để tạo vòng tròn, và các thông số số trong Inspector **không bị giới hạn bằng [Range]/[Min] slider tùy tiện**; muốn nhập số trực tiếp cho range/time/pixel/segment, giữ các tính năng Bat Wave đã có.
- Đã đọc main **42cd6e33f1ff55d07115f3325cd811a4b6ae1ac8**: ZimboBatWaveAttack.cs có [Range(5,180)] arcAngle, nhiều [Range]/[Min], OnValidate() tự clamp range, PPU, travelTime, arcSegments/maxTargets. ZimboBatArcWaveVisual.BuildArcMeshInternal clamp góc **5–180** và segments **12–128**. Damage dùng **cos(arcAngle/2)**; ở 360° phải cho **mọi hướng XZ hợp lệ**. Editor preview còn slider riêng, độc lập runtime.
- Yêu cầu: gửi C# thay thế **đầy đủ, tương thích bản main mới nhất, INLINE không tải**; giữ serialized references, public methods, token animation/timing, origin/offset, PPU snap, gradient, mesh damage sweep, Impact FX. Bỏ Inspector [Range]/[Min] tùy tiện và OnValidate tự viết lại số; chỉ kiểm tra giá trị không hợp lệ khi runtime (bán kính không âm, chia không bằng 0, segments ít nhất 3 và trần thực tế để tránh quá tải). Visual/damage dùng cùng góc hiệu lực trong **[0,360]**; **360 là full circle**, **0 không vùng**. Giữ sprite 16 PPU, material gradient Transparent; không sửa Combat/Reload/WD/Projectile/main. Segment/collider có thể tốn hiệu năng, chỉ đặt giới hạn an toàn tài nguyên khi chạy, không dựng slider cứng không cần.
- **CHƯA COMPILE/TEST UNITY** với bản sửa mới; Scene Player đang có component ZimboWeaponCombat trùng và melee cũ bật theo mục AI, cần chỉnh trong Unity để tránh damage hai lần. Nếu lỗi gửi lại full script inline. Tài liệu chỉ ở ai-context.

## AK. Nhắc lại yêu cầu Tooltip/comment (2026-10-31)

- Người dùng xác nhận yêu cầu Tooltip tiếng Việt đầy đủ cho **mọi trường Inspector** và chú thích giải thích chi tiết **mọi khối logic đáng kể** đã được ghi trước đây ở mục Z/AC/AH. Assistant từng gửi bản sửa Arc Angle 360 với Tooltip và comment bị rút gọn, trái yêu cầu.
- **Đã nâng yêu cầu lên mục B — QUY TẮC BẮT BUỘC** để áp dụng cho TẤT CẢ gameplay scripts, Editor scripts, Custom Inspector và những lần sửa code về sau, không chỉ Bat Wave. Không được tự rút gọn khi code dài; gửi nguyên .cs inline, bảo toàn tất cả tính năng đang có và Tooltip/comment đã có.
- Việc cập nhật này chỉ đổi file hồ sơ trên nhánh `ai-context`; `main` và gameplay không bị ghi hay kiểm thử trong lượt này.



## AL. Bỏ Arc Segments dư thừa khỏi Inspector Bat Wave (31/10/2026 — chưa test runtime)

- User phát hiện khi Bat Wave chuyển sang **mesh Pixel Cell thật**, Arc Segments trong Inspector **không còn quyết định hình ảnh pixel**, yêu cầu xóa trường thừa, không giữ setting cũ chỉ vì fallback khác.
- Sửa tối thiểu: xóa serialized **arcSegments**, Tooltip và slider khỏi **ZimboBatWaveAttack.cs**. **Giữ API** ZimboBatArcWaveVisual.SetArc(..., int segments, ...) và BuildArcMesh(..., int segments) để Editor generator cũ còn hoạt động. Tính segment fallback **tự động theo góc thực tế** khi PixelSnapMode None hoặc CameraScreenPixels (polygon fallback); các chế độ **MatchSpritePPU / ManualWorldStep** dùng Pixel Step, PPU, Max Pixel Cells và **không dựa vào segments**. Không tự tạo tham số Inspector mới thay trường vừa bỏ.
- Phải dùng **bản ZimboBatWaveAttack.cs đầy đủ mới nhất trong cuộc chat** (đã hỗ trợ **360°**, Tooltip/comment Việt, mọi serialized field/tính năng cũ); GitHub main có thể lạc hậu, không lấy main ghi đè local. Gửi toàn file .cs trong chat, không patch ngắn hoặc link tải; Visual/SetupEditor/prefabs/gameplay khác giữ nguyên, không ghi main. **CHƯA XÁC NHẬN COMPILE/TEST**.


## AM. Tinh gọn chọn lọc và Live Preview Bat Wave khi Play (31/10/2026)

- User muốn loại script/setting **thực sự vô dụng**, nhưng giữ API, component, tham số còn phục vụ mode khác hoặc có giá trị tái sử dụng; đối chiếu callers, serialization, prefab, Scene và Editor tools trước khi xóa. Đã ghi vào luật chung.
- Bat Wave cần **Preview ON mặc định khi Play**, **Loop** để xem liên tục, **Hold** tại mức tiến độ **0..1**. Inspector chỉnh trực tiếp khi Play, hình phải cập nhật ngay; Preview chỉ hình ảnh, **không gây damage, impact hoặc attack trigger**, theo Weapon/Player/offset, tắt preview thì dọn instance.
- Giữ API Visual dùng cho fallback nếu cần, nhưng không lộ Arc Segments trong Inspector. C# phải gửi nguyên file inline, không sửa main; **chưa xác nhận compile/test**.


## AN. Nút lưu cấu hình Bat Wave chỉnh trong Play Mode (31/10/2026 — chưa test)

- User yêu cầu **lưu các tham số chỉnh khi Unity Play**, không mất sau thoát Play. Giải pháp **một Custom Inspector Editor-only mới** cho ZimboBatWaveAttack, giữ runtime Attack/Visual, không dựng gameplay Save hoặc EditorWindow dư.
- Nút Inspector trong Play chụp các setting số/bool/enum/Vector3/LayerMask đang dùng; nếu preview tồn tại thì lấy cả **Gradient Color Over Lifetime** và Real Pixel Cells settings của Visual. Lưu snapshot vào **EditorPrefs theo project**. Khi Unity phát **EnteredEditMode**, tự áp dụng cho **đúng Player instance** trong Scene theo GlobalObjectId và hierarchy fallback, ghi prefab-instance overrides và SaveScene. Đối với Visual prefab source độc lập, dùng **LoadPrefabContents/SaveAsPrefabAsset**; có nút Restore ở Edit Mode nếu còn snapshot chưa áp dụng.
- Không tự ghi những **UnityEngine.Object refs** bị đổi tạm trong Play, giữ refs của Edit Mode. Chỉ chụp cấu hình khi bấm nút; nếu chỉnh thêm cần bấm lại; thiếu Visual preview thì chỉ lưu Attack settings.
- Gửi nguyên Editor script inline với Tooltip/chú thích Việt, không đổi gameplay main, **chưa compile/test Unity**.


## AO. Tắt Preview khiến Bat Wave đánh thật không hiện: kiểm tra và sửa (31/10/2026)

- User báo **tắt Live Preview thì khi Play không thấy Bat Wave**. Preview OFF chỉ nên ẩn hình xem liên tục; một cú LMB Bat hợp lệ vẫn phải sinh sóng gameplay thật.
- Kiểm: WeaponVisualDirection.TryPlayAttackAnimation cần Bat hợp lệ và Attack animation; ZimboWeaponCombat đọc LMB; BatWaveAttack xem IsShootAnimationPlaying, NextAttackTime. Tạm bật **Log Wave Hits**: log **[Bat Wave] START** xác nhận wave đã được tạo. Nếu không có log, xem animation, Bat được trang bị, input, prefab refs, Scene có Combat trùng. Nếu START có mà không thấy hình, xem Mesh/Material, travelTime ngắn và Gradient.
- Phát hiện lỗi hình học có thể có ở source Visual Pixel Cell đã gửi: AddPixelCell tạo 4 điểm x0z0→x1z0→x1z1→x0z1, triangle **0-1-2/0-2-3** cho normal **-Y**; mặt XZ cần normal **+Y**, đổi winding thành **0-2-1/0-3-2**. Trên main material có **_Cull=0**, nên winding sai không nhất thiết bị cull nhưng có thể làm ánh sáng URP Lit tối.
- Sóng thật mặc định **travelTime=0.22 giây**, ngắn hơn Preview chạy liên tục; Gradient fade đầu/cuối khiến khó thấy, có thể thử **0.5 giây**. Không tuyên bố nguyên nhân chắc chắn trước khi runtime test. Giữ script nguyên file, Tooltip/chú thích Việt và prefab/API cũ; main không đổi.


## AP. Ảnh Bat Wave chỉ hiện một phần cung Pixel (31/10/2026 — đang điều tra)

- Ảnh user **456×378** cho thấy cung sáng vàng Bat Wave chỉ chiếm một phần vòng cung quanh Player; hỏi vì sao mất nửa và cách kiểm tra. Chỉ ảnh không chứng minh setting Inspector thật.
- Nghi vấn code Pixel Cell Visual: vòng lặp duyệt các hàng Z từ âm đến dương, thêm quad pixel đến **cellCount >= maxCells**, rồi ngắt sớm. Nếu chạm Max Pixel Cells chỉ phần đầu được dựng, vòng 360° trông như mất nửa. Default maxCells **4096**. Số ô ước lượng ~**2π × radius × waveWidth / pixelStep²**. Ví dụ radius **5**, width **1**, step **0.0625** → **~8042 >4096**; radius **1.6**, width **0.18**, step **0.0625** → **~463 <4096**.
- Cách kiểm Unity: bật **Log Pixel Mesh Warnings** ở preview instance đang chạy (đổi prefab không nhất thiết cập nhật instance); đặt **HoldAtProgress 0.5**, **Arc Angle 360°**; so Max Pixel Cells **4096** với **16384/32768**; đổi PixelSnapMode None để thử polygon fallback. Nếu tăng ngân sách thấy đủ vòng, xác nhận cap; nếu vẫn thiếu kiểm góc thực **110/180** (chỉ là quạt), Origin, WaveHeight, occlusion/material.
- Nếu đúng nguyên nhân, sửa triệt để không được ngắt dựng giữa vòng gây mất một nửa; tự giảm độ phân giải hợp lý hoặc gộp các ô cạnh nhau giữ viền pixel và an toàn tài nguyên. Gửi full Visual script inline, Tooltip Việt, không sửa main. Lúc ghi **chưa runtime-test bản sửa**.


## AQ. Đã xác nhận Max Pixel Cells làm Bat Wave bị thiếu cung (31/10/2026)

- User trực tiếp xác nhận tăng **Max Pixel Cells trên prefab PF_BatArcWave** thì cung thiếu trước đó **đã xuất hiện đầy đủ**. Đây là bằng chứng cap Pixel Cell bị chạm ở cấu hình đang test, vòng lặp scanline dừng sớm; không cần mặc định lỗi depth hoặc normal gây hiện tượng đó.
- Gợi ý ban đầu **8192**, tăng đến **16384** cho vòng rộng/360° nếu cần, **32768** chỉ nếu test hiệu suất. Mỗi ô tạo **4 mesh vertices và 2 triangles**; dựng lại mỗi frame và quá nhiều ô tốn CPU/bộ nhớ. Công thức ước lượng vòng vành khăn 360°: **2π×radius×waveWidth/(pixelStep²)**. Bán kính/width/step thật user đang đặt chưa biết.
- Tăng Max Pixel Cells là **giải pháp tạm**, không sửa lỗi ngắt nửa vòng. Về sau cần điều chỉnh độ phân giải thích ứng hoặc gộp ô mà vẫn giữ biên pixel; không sinh một nửa sóng. User đã test thành công phần quan sát ở Unity, phải nhắc user tự commit milestone gameplay thích hợp, AI không commit main.


## AR. Bat Wave kích hoạt lá bụi đã được người dùng test thành công (31/10/2026)

- User đã trực tiếp xác nhận **Bat Wave mới kích hoạt đúng hiệu ứng lá của bụi cây trong Unity**, tái sử dụng **ZimboGrassBulletPassThrough** và pool Particle lá; **Live Preview chỉ xem hình KHÔNG phát lá**. User nói **“oke đã hoạt động tiếp theo làm gì”**.
- Đây là milestone **đã được user kiểm thử tại local**, **chưa có xác nhận commit/push main lúc đó**. Code local trong chat có Arc Angle 360°, Pixel Cells thật, Gradient, Live Preview, Save Settings in Play và Grass interaction; GitHub main có thể lạc hậu, không dùng nó ghi đè code Unity local mới.
- AI nhắc user tự commit checkpoint **Complete Bat Wave Attack and Grass Interaction**; không tự commit gameplay/main.
- Thứ tự gợi ý kế tiếp: Player HP + nhận damage → Zimbo Attack animation/sát thương đúng frame/range → Player Death/Game Over/Respawn → Enemy Spawner. Phải đọc script repo/local mới nhất trước khi sửa code, giữ nguyên cơ chế Zimbo NavMeshAgent tìm đường + CharacterController di chuyển.

## AS. Người dùng yêu cầu nâng quy tắc nhắc commit thành BẮT BUỘC (2026-10-31)

- User phản ánh lần xác nhận Bat Wave + Grass Interaction hoạt động, AI không đặt lời nhắc commit đủ nổi bật trước lộ trình bước tiếp theo.
- Quy tắc gốc tại mục B đã được sửa từ "nhắc" thành **PHẢI nhắc ngay ở đầu phản hồi khi user xác nhận một chức năng đã kiểm thử thành công**, trước khi đề xuất tính năng tiếp; gợi ý tên commit cụ thể và không lặp khi người dùng đã commit.
- Đã cập nhật cả bộ quy tắc mang sang dự án khác tại AI_PROJECT_WORKING_RULES.md với cùng nguyên tắc.
- Milestone **Bat Wave + Grass Interaction** đã được người dùng xác nhận hoạt động; gameplay commit mới nhất chưa được người dùng báo đã push. Gợi ý: `Complete Bat Wave Attack and Grass Interaction`.
- Các thay đổi tài liệu nằm trên branch `ai-context`, không viết gameplay/main.

## AT. Tất cả tài liệu AI ở nhánh ai-context, không động nhánh đang phát triển (2026-10-31)

- User yêu cầu một **quy tắc áp dụng cho mọi dự án**: các file luật/quy tắc AI, tiến độ, nhật ký công việc, hồ sơ bàn giao, các ghi chú/checklist phục vụ AI **luôn thuộc nhánh tên chính xác `ai-context` trong từng repository**; không bao giờ commit những nội dung đó vào `main` hoặc **bất kỳ nhánh nào người dùng đang làm**.
- Đã nâng lên mục 10A và checklist của **`AI_PROJECT_WORKING_RULES.md`**, phân biệt tài liệu AI nội bộ với README/API docs sản phẩm và yêu cầu quyền ghi riêng. Nếu repo mới chưa có nhánh `ai-context`, tạo nhánh riêng khi được ủy quyền mà không tạo commit tài liệu tạm trên main; kiểm tra nhánh trước/sau; không merge tài liệu AI vào nhánh gameplay. Không tự rewrite lịch sử cũ nếu main từng chứa tài liệu AI.
- Các bản cập nhật ở lượt này **chỉ áp dụng trên `ai-context`**; `main` và nhánh gameplay không chỉnh sửa. Phạm vi quyền ghi vẫn chỉ gồm những tài liệu cụ thể mà người dùng đã cho phép.


## AU. Dashboard Roadmap V1 — 15 hệ thống, 59 đầu việc, ước tính ban đầu 47.775% (31/10/2026)

- User yêu cầu dashboard tiến độ trực quan, theo dõi từ hiện trạng đến 100% Game V1. AI tạo file Excel **Zimbo_Game_Progress_Roadmap_V1.xlsx** là artifact của cuộc trò chuyện, **CHƯA commit repo**. Các sheet: Dashboard có công thức và biểu đồ pha; Cong viec có **59 dòng** task và cột G điều chỉnh % hoàn thành; Lo trinh có các milestone và điều kiện hoàn thành.
- Đã kiểm tra main HEAD **d7a6cc427a86f0af32f64de695d58f95f1719730**, commit message **Complete Bat Wave Attack and Grass Interaction**, lúc **2026-10-30 21:14:10Z**. User **đã commit milestone Bat/Grass**, không nhắc lại. Commit chứa Wave Attack/Visual, prefab và Scene; **script Editor Play Mode Save không thấy trong thư mục Editor của main**, không khẳng định đã commit nó.
- **47.775% CHỈ LÀ ƯỚC TÍNH theo phạm vi V1 tạm trước khi chốt GDD**, không phải độ sẵn sàng phát hành đã đo. Trọng số→mức hoàn thành tại mốc: **A Foundation 7%→80%; B Player/Aim/Camera 7%→85%; C Weapons/Reload 9%→90%; D Projectile/Impact/Grass 6%→92.5%; E Bat Wave 6%→77.5%; F Zimbo AI 8%→85%; G Zimbo HP/Death 6%→92.5%; H Zimbo Attack + Player HP 9%→0%; I Enemy Spawner 7%→0%; J Gameplay loop/objectives 8%→0%; K UI/HUD/Menu 5%→10%; L Audio 4%→0%; M Gameplay Save/Load 4%→0%; N Level/World content 7%→60%; O Optimization/QA/Release 7%→12.5%.** Tổng trọng số **100%**, tiến độ quy đổi **~47.8%**.
- Các phần việc trong mỗi module tổng trọng số 100%; tiến độ toàn game = tổng (trọng số module × % hoàn thành). **100%** chỉ khi các đầu việc đã test và PC V1 có thể chơi xuyên suốt với Zimbo tấn công, Player HP/chết, Spawner, mục tiêu gameplay, UI, audio, Save/Continue, content, QA/tối ưu và PC build. Roadmap **tạm**, cần tính lại khi user chốt GDD; tính năng mới đổi mẫu số/trọng số.
- Ưu tiên đề xuất lúc đó: **M1 Player HP + Zimbo Attack** → Death/Game Over → Enemy Spawner/waves → gameplay loop → HUD/Menu/Audio → Content → Save/Load gameplay thật → QA/PC build. Main có Zimbo movement/health, chưa thấy PlayerHealth hoặc EnemyAttack code; có code không đồng nghĩa Unity test thành công.
- Khi milestone mới được user xác nhận, nhắc gameplay commit nếu chưa commit; cập nhật hồ sơ tiến độ **chỉ trên ai-context khi được phép**, không commit tài liệu AI lên main. Nếu cần sửa workbook Excel, user có thể tải lại file hoặc tạo lại trong chat. Không giám sát tiến độ tự động ngoài phiên.


## AV. Bắt đầu GDD sống v0.1 và duy trì xuyên các cuộc trò chuyện (31/10/2026)

- User muốn **Game Design Document được duy trì lâu dài, hoàn thiện dần**, lưu mọi mô tả game mới, hỏi điều quan trọng còn thiếu và tiếp tục giữa các chat.
- Đã tạo file **ZIMBO_GAME_DESIGN_DOCUMENT.md** trên **ai-context**, GDD v0.1 ban đầu **DRAFT/CHƯA ĐỦ**, tách tính năng đã được user chốt, hiện trạng code và giả định; có câu hỏi mở và tiêu chí đạt GDD v1.0. Đây là **nguồn định hướng game muốn trở thành gì**, không phải bảng liệt kê code đã viết.
- Đã thêm mục **11A** vào **AI_PROJECT_WORKING_RULES.md** dùng cho mọi game: đọc/duy trì GDD, phân biệt user-confirmed và ý tưởng/triển khai/AI đề xuất/chưa chốt, hỏi mỗi lượt một câu lớn có ý nghĩa, theo dõi quyết định và đối chiếu roadmap; chat mới đọc GDD. Tài liệu AI chỉ ở nhánh **ai-context** mỗi repo, trong quyền ghi.
- Hiện trạng được biết tại mốc AV: Unity 2.5D XZ pixel art; WASD và ngắm chuột; AK/Pistol/Shotgun/Bat; ZimboSmall AI/hit/death; material Impact và lá bụi; ưu tiên PC. **LÚC ĐÓ CHƯA CHỐT** genre/high concept, core/session/meta loop, thắng/thua, sinh tồn, crafting/inventory, narrative, map structure và V1 scope; các quyết định **Q107–123 về sau đã lần lượt chốt nhiều mục** nên không lấy trạng thái cũ để phủ quyết.
- Câu hỏi mở đầu từng đặt: **mục tiêu/trải nghiệm/vòng lặp gameplay trung tâm của Zimbo.exe là gì?** Dashboard ~47.8% là baseline tạm, phải tính lại theo GDD được chốt; không sửa main gameplay.


## AW. Khôi phục ý định GDD từ các file Project (31/10/2026)

- User hỏi AI có thể đọc các cuộc chat khác trong cùng Project để khôi phục câu GDD trước đó không. AI **không thể tự mở toàn bộ nội dung mọi chat**; chỉ thấy phần Project conversation context được cung cấp ở phiên, file Project/Library đọc được và hồ sơ GitHub.
- Từ Project/Library tìm thấy **Zimbo_Project_Audit_2026-10-29.md** ghi rằng chat cũ mô tả **Zimbo.exe là game 2.5D top-down pixel-art, sinh tồn trước nhiều Zimbo, có nét giống Vampire Survivors**. Đây là **bằng chứng gián tiếp về ý định trước đây**, không phải bản GDD gốc hay lựa chọn thiết kế user mới xác nhận lúc đọc.
- Audit còn ghi yêu cầu Zimbo có va chạm vật lý thật, tìm đường tránh vật cản, giảm chồng nhau khi thành đàn, tối ưu số lượng địch lớn. Tuy nhiên chưa có mục tiêu FPS/số lượng địch/spawn cụ thể.
- File báo cáo ngày cũ của Project nhắc nhóm từng viết GDD về core loop, thắng/thua, input, scoring, nhưng **không truy cập được nội dung GDD gốc và chưa đủ căn cứ gắn báo cáo chắc chắn với Zimbo.exe**. Không tự sao chép chi tiết hoặc nói đã đọc tài liệu không truy cập được.
- Đã ghi nguồn/bằng chứng và trạng thái vào GDD §17, chỉnh Q1 làm rõ hướng survival-horde. User có thể cung cấp GDD gốc nếu muốn. Main gameplay không đổi.


## AX. Quy tắc hỏi bằng lựa chọn nhanh và ghi chú tự do (31/10/2026)

- User muốn AI hỏi GDD bằng **chọn nhanh/radio/checkbox**, tránh gõ dài; luôn có **Khác / Không có ý phù hợp** và **Ghi chú thêm** không bắt buộc, đồng thời chấp nhận phản hồi tự do.
- Chỉ **một câu hỏi có giá trị mỗi lượt**, có **Chưa quyết định** khi hợp lý; radio cho lựa chọn duy nhất, checkbox cho đa lựa chọn; không lạm dụng form. Ghi nhận cả đáp án và ghi chú, ghi chú trực tiếp của user ưu tiên và chỉ chốt sau khi user xác nhận.
- Đã thêm quy tắc vào **AI_PROJECT_WORKING_RULES.md §11B** + checklist, dùng cho mọi dự án; tài liệu chỉ commit ai-context, không main.


## AY. Định hướng tương tự nhưng khác Vampire Survivors (31/10/2026)

- User chọn **“Tương tự nhưng có nhiều điểm khác biệt”** cho câu hỏi Zimbo.exe có còn hướng horde-survival tương tự *Vampire Survivors* không. Chỉ xác nhận **giống ở mức khái quát và có khác biệt lớn**, **không** tự xác nhận auto-attack, lựa chọn thẻ, reset run hoặc bất kỳ cơ chế cụ thể của game tham khảo.
- Thời điểm này chi tiết khác biệt, cách đánh tay/tự động, progression, map và thắng/thua còn mở; **Q107–120 sau đó đã làm rõ phần đáng kể**. Đã cập nhật bảng genre, vision một câu, Q1 và changelog GDD trên ai-context, không ảnh hưởng gameplay/nhánh người dùng.
- Câu hỏi theo sau lúc đó là chọn nhiều điểm khác biệt (ví dụ bắn ngắm chuột, khám phá Chunk, inventory/crafting/survival, quest/story, AI vật lý và progression), có Khác/Ghi chú; **ví dụ không phải quyết định đã duyệt** nếu chưa chọn.


## AZ. Định hướng GDD về thế giới và sinh tồn (31/10/2026)

- User xác nhận ngắm chuột tự do, khám phá thế giới rộng nhiều Chunk, Zimbo biết tìm đường, có va chạm vật lý/tầm nhìn, có progression nhân vật/trang bị/kỹ năng. Zimbo thường **rải rác trong thế giới**, không wave liên tục; **Blood Moon** là sự kiện đặc biệt đông địch, còn ngày/đêm và thời tiết là định hướng thế giới. Thùng/vật thể phá được có thể cho đạn, tiếp tế, đồ hồi phục, vũ khí, upgrade.
- Lúc đó **multiplayer qua join code/password/public** và ăn/uống mới đang cân nhắc, **chưa chốt**; về sau §110 duyệt Single-player V1/multiplayer sau, §112 duyệt đói/khát. GDD §18 được cập nhật trên ai-context. Các đề xuất AI A sandbox, B trú ẩn làm trung tâm thám hiểm, C kết hợp **lúc đó chưa chọn**; §107 về sau đã chốt Sandbox. Baseline roadmap 47.8% cần điều chỉnh theo scope sau khi duyệt. Không sửa main.


## BA. Thế giới mở, hệ trú ẩn chưa chốt và giới hạn năng lực tạo asset lúc đó (31/10/2026)

- User **KHÔNG chọn** các mô hình A/B/C được đề xuất lúc đó; **đã chốt mong muốn thế giới mở/khám phá**, chưa quyết kiểu hub thám hiểm hay căn cứ cố định.
- User gặp khó khi làm model nhà hoàn chỉnh, chỉ tạo được số lượng hạn chế vật dụng ngoài trời, thiết bị, công cụ, hàng rào gai. Đồ ngoài trời thuần túy không có mái trú mưa; mái vật lý có thể che Player dưới camera 2.5D nghiêng; hệ Crafting toàn diện cần recipe, resource gathering và code placement 3D.
- **TẠI THỜI ĐIỂM BA**, hệ trú ẩn/xây nhà/Crafting chưa chốt hoặc loại bỏ; không được ép nội thất nhà phức tạp làm tiền đề milestone. **Đã được thay thế về phạm vi sau này** bởi Q111 (HouseCell thuộc V1) và Q123 (Crafting rộng V1), không dùng cảnh báo lịch sử này để giảm scope.
- GDD §19 v0.3 ghi nhận giới hạn sản xuất và các đề xuất AI: trú ẩn có sẵn không xây, điểm cắm trại nhỏ có mái, kết hợp nơi sẵn+đồ đặt, hoặc không có yêu cầu trú mưa/penalty bắt buộc. Đây **chỉ là phương án AI lúc đó**, không được tự coi đã chọn.
- Đề xuất kỹ thuật tối giản lúc đó: chỉ ẩn/fade **visual mái** khi che Player, nhưng **ShelterZone trigger bảo vệ thời tiết** vẫn tồn tại; đặt object theo XZ raycast, preview/validation, prefab/collider, tính đến NavMesh Zimbo khi đặt vật cản động. Đây là **đề xuất lịch sử**, không chứng minh đã code hay user duyệt đầy đủ. Lúc đó câu hỏi tiếp theo gợi ý vai trò trú ẩn V1 bằng lựa chọn; GDD §111 đã làm rõ HouseCell về sau. Không dùng baseline roadmap 47.8% như tiến độ đo sau khi scope đổi.

## BB. Ý tưởng nhà trọn bộ và ba loại vị trí đặt (31/10/2026)

Người dùng đưa ý tưởng CHƯA CHỐT: chế tạo và đặt một căn nhà nhỏ nguyên khối gồm cửa, vách, sàn và mái thay vì ghép từng mảnh. Người chơi về sau chọn mở rộng nhà khi khu vực kế bên không bị cản. Đồ vật có ba loại vị trí hợp lệ: chỉ ngoài trời, chỉ trong nhà, cả hai. Bản đồ có một số ít kiểu nhà khác nhau về kích thước và hình dáng. Chi tiết nhà có sẵn trên bản đồ, quy tắc nâng cấp, crafting và tiến độ V1 còn mở. Đã ghi nhận toàn bộ ở mục 20 của ZIMBO_GAME_DESIGN_DOCUMENT.md trên ai-context. Đề xuất AI: thử prefab nhà hoàn chỉnh, renderer mái riêng và kiểm tra footprint trước khi đặt/mở rộng. Câu hỏi tiếp theo: mở rộng bằng thay toàn bộ nhà lớn hơn, ghép module phòng mẫu, kết hợp, hoặc chưa quyết định. Không sửa main.



## BD. Quy tắc cửa và HouseCell ban đầu (31/10/2026)

Lưới HouseCell liên thông theo **bốn cạnh**, các prefab ô che vách chung khi hai ô kề nhau. User đề xuất nhà khởi tạo có **một cửa chính**; Player có thể thay vách bằng prefab vách-cửa hoặc vách-cửa sổ. **Tại mốc này chưa chọn** chỉ cho thay vách biên ngoài hay không; §§101–104 về sau đã xác định rõ. Nhà luôn cần ít nhất một cửa chính. Đây là ghi nhận lúc hệ nhà mới nghiên cứu, **Q111 sau đó phê duyệt HouseCell thuộc V1**. Xem GDD §24. Câu hỏi lúc đó: mở rộng đúng phía cửa chính thì cửa đi đâu. Không sửa gameplay/main.


## BE. Sân trong ngoài trời và cửa chính dịch ra biên khi mở rộng (31/10/2026)

**[Ý TƯỞNG THỜI ĐIỂM NÀY, CHƯA DUYỆT V1 LÚC GHI]** Nhà hoàn chỉnh phải có ít nhất một cửa chính. Khi mở rộng, cửa chính **tự di chuyển thẳng theo hướng đang quay ra** đến vách ngoài cùng, kể cả nhà có bố cục hình donut. Phần rỗng nằm giữa vòng HouseCell là **sân trong ngoài trời không mái**, chịu mưa/thời tiết, **không phải phòng trong nhà**. Quy tắc cửa và đặt đồ trong/ngoài lúc đó còn thảo luận, kể cả lối vào sân từ phần nhà bao quanh. GDD §25 trên ai-context, không sửa main. Câu hỏi tiếp theo lúc đó là cửa phụ sân trong do user lắp, tự tạo hoặc cách khác. **Q111 về sau đã chốt V1**.


## BF. Cửa phụ ở sân trong do Player tự đặt (31/10/2026)

User chọn **tự lắp cửa phụ quay vào sân trong ngoài trời** trong thiết kế HouseCell. Player **thay một prefab vách quay về sân bằng prefab vách-cửa**; cửa **không tự xuất hiện** khi vòng sân được khép kín. Vẫn bắt buộc cửa chính ở biên ngoài, giữ luật tự dời thẳng ra ngoài khi mở rộng theo §25. Sân trong không mái, chịu thời tiết. GDD §26 v0.12. Lúc đó còn mở liệu có được khép vòng HouseCell khi sân chưa có cửa phụ hay phải chặn (Q27 giải đáp). **Tại thời điểm ghi là ý tưởng tạm, về sau Q111 đã duyệt HouseCell V1**; chưa khẳng định triển khai Unity, main không đổi.


## BG. Cho khép kín sân trong trước, thêm cửa phụ sau (31/10/2026)

User chọn **cho xây khép vòng, đặt cửa sau**. Nhà hình donut được tạo sân trong ngoài trời **kín xung quanh và chưa có cửa phụ** mà vẫn hợp lệ; **không tự thêm cửa**, không chặn đặt HouseCell cuối chỉ vì thiếu lối vào sân. Về sau Player có thể thay vách hướng sân bằng vách-cửa phụ. Nhà vẫn có tối thiểu một cửa chính hợp lệ ở biên ngoài; sân trong không mái và chịu mưa. GDD v0.13 §27, tại thời điểm này scope V1 HouseCell chưa được duyệt, **Q111 về sau đã thay đổi**. Câu hỏi tiếp theo khi đó: mái phải ẩn toàn nhà, từng ô hay fade khi camera 2.5D che Player. Không chỉnh main, roadmap ~47.8% chỉ ước tính tạm.


## BH. Khi Player ở trong nhà, ẩn mái toàn nhà (31/10/2026)

User chọn **khi Player trong nhà thì ẩn TOÀN BỘ hình mái của căn nhà**, không chỉ các ô sát Player; khi ra ngoài mái xuất hiện lại. Đây là **ẩn renderer/visual**, không mặc định xóa mái/collider/che mưa. AI đề xuất tính năng trú thời tiết vẫn hoạt động độc lập, lúc đó chưa duyệt kỹ thuật. Sân donut vẫn ngoài trời, không mái; lúc này chưa xác định bước vào sân có hiện lại mái không, **§29 về sau giải đáp**. GDD v0.14 §28. Đây là ghi chú lịch sử trước Q111, không phải đã code; main không đổi.


## BI. Phân loại trong/ngoài và cách hiển thị mái/vách HouseCell (31/10/2026)

User xác định **chỉ có hai trạng thái vùng**: **trong nhà khi Player đứng trên một HouseCell**, còn lại **ngoài trời** kể cả khe/sân rỗng trong vòng HouseCell, không có trạng thái sân riêng. Khi trong nhà **ẩn toàn bộ mái nhà đang ở**; ngoài nhà không ẩn toàn mái. Ở **cả hai trạng thái**, các vách quanh Player trong một bán kính tròn **được xem xét làm trong suốt** để tránh che Player; có giá trị bán kính/alpha chỉnh được. GDD v0.15 §29; ghi chú “mọi vách gần đều trong suốt” được **§30 sửa thêm điều kiện phải thực sự che tầm nhìn**. Lúc này thiết kế còn tạm, Q111 sau đã duyệt V1; không xác nhận có code.


## BJ. Chỉ làm trong suốt khi vật vừa gần Player vừa che tầm nhìn (31/10/2026)

User làm rõ **đồng thời 2 điều kiện**: vật trong **vòng bán kính quanh Player có thể chỉnh** VÀ thực sự **che Player qua camera**. Vật gần nhưng không che Player **giữ nguyên opaque**, sửa phát biểu khái quát ở §29. Inspector có **2 chế độ opacity**: alpha cố định đồng đều hoặc alpha giảm theo khoảng cách; bán kính và alpha chỉnh được. Mặc định vật hợp lệ cho phép mờ, từng object có thể opt-out (danh sách cụ thể chưa chọn). Áp dụng trong/ngoài; quy tắc mái độc lập: Player đứng trên HouseCell ẩn mái toàn nhà, ra ngoài hiện lại. GDD v0.16 §30; lúc đó chưa duyệt V1/code. Câu hỏi khi đó: phát hiện occlusion bằng camera ray, màn hình chồng phủ hay kết hợp; §31 đã chọn ray.


## BK. Phát hiện vật che bằng đường ngắm Camera đến Player (31/10/2026)

User chọn **Camera-to-Player line-of-sight**, không dùng chỉ screen overlap hay giải pháp lai. Vật chỉ mờ nếu nằm trong vòng bán kính quanh Player **VÀ thực sự cắt đường nhìn Camera–Player**; vật gần không chắn nhìn giữ opaque. Inspector vẫn có alpha đều hoặc falloff theo khoảng cách; từng object có thể opt-out, mặc định cho phép. **[CHƯA CHỐT LÚC ĐÓ]** số ray/điểm lấy mẫu, Raycast hay ShapeCast và che một phần; §32 sau đã chọn cả Single/Multiple Rays. GDD v0.17 §31. Chưa có bằng chứng code/V1 tại thời điểm đó, không sửa main.


## BL. Inspector cho chọn Single Ray hoặc Multiple Rays (31/10/2026)

User chọn **CẢ HAI chế độ Single Ray và Multiple Rays**, chuyển được trong Unity Inspector khi phát hiện vật chắn Camera–Player. Single Ray xem một điểm Player; Multiple Rays xem nhiều điểm trên Player để phát hiện che một phần. **Chưa chọn** số/vị trí các điểm mẫu hoặc mode mặc định. Đây là thiết lập **độc lập** với alpha đều/alpha theo khoảng cách. Giữ điều kiện nằm trong bán kính và che tầm nhìn, gần không che giữ opaque; object mặc định có thể mờ và opt-out từng object. GDD v0.18 §32. Ý tưởng tạm lúc đó, chưa chứng minh code/V1; sau §33 chọn có thể mờ toàn renderer hoặc chỉ vùng trong vòng.


## BM. Có thể làm mờ cả object hoặc chỉ phần trong vòng Player (31/10/2026)

User chọn **CẢ HAI mode Inspector**: (1) cả renderer của vật che trở nên trong suốt, hoặc (2) chỉ vùng của vật **nằm trong vòng tròn tâm Player**, bên ngoài giữ nguyên opaque. Độc lập với Single/Multiple Rays và alpha đều/alpha theo khoảng cách. Vật chỉ mờ nếu trong bán kính VÀ che Camera-to-Player, mặc định eligible có opt-out. Mờ một phần object có thể cần Shader/Mask, **mới là gợi ý kỹ thuật AI, không phải đã duyệt code**. GDD v0.19 §33. Câu hỏi tiếp theo khi đó: trả opacity ngay hay smooth; §34–35 giải đáp. Không sửa main.


## BN. Chế độ khôi phục opacity khi hết che Player (31/10/2026)

User chọn **cả hai lựa chọn Inspector cho lúc VẬT KHÔNG CÒN CHE Player**: (1) lập tức opaque hoặc (2) fade dần về opaque, chỉnh tốc độ/thời lượng. Lúc đó **chưa chọn cách bắt đầu mờ**, §35 sau đã giải đáp. Giữ hai điều kiện cự ly + occlusion, Single/Multi Ray, alpha đều/khác theo distance, toàn vật/vùng tròn, opt-out per object. GDD v0.20 §34, thời điểm đó là thiết kế tạm/chưa code/V1. Câu tiếp theo: lúc bắt đầu chắn nhìn có mờ ngay hay smooth và tốc độ riêng.


## BO. Chế độ mờ đi và hiện lại được cấu hình độc lập (31/10/2026)

User chọn **CẢ Instant và Smooth khi vật BẮT ĐẦU che Player**, bổ sung lựa chọn Instant/Smooth lúc **KẾT THÚC che** đã có (§34). Tốc độ/thời gian fade-in hướng tới trong suốt và fade-out trở lại opaque **cấu hình RIÊNG** trong Inspector; mode mỗi chiều chọn độc lập. Chưa chốt tốc độ/mặc định số. Giữ: vừa trong bán kính Player vừa chắn Camera–Player; có Single/Multiple Rays, alpha đều/falloff theo khoảng cách, toàn renderer/vòng tròn, opt-out từng object. GDD v0.21 §35. Chưa code/duyệt V1 ở thời điểm đó. Câu hỏi kế: vòng mờ tính theo không gian World XZ hay Screen Space; §36 đã chốt màn hình.


## BP. Vòng tròn mờ quanh Player tính theo Screen Space (31/10/2026)

User chọn **Screen Space**, KHÔNG chọn World Space XZ cho mask tròn tâm Player. Căn vòng trên **vị trí hình ảnh Player trên màn hình**, giữ hình tròn dù camera 2.5D nghiêng. Bán kính chỉnh Inspector; lúc đó chưa chốt bán kính pixel cố định hay theo kích thước Player/zoom/resolution; Q37 về sau sửa giả định camera có zoom. Mode chỉ mờ vùng trong vòng là độc lập với mode mờ cả renderer. Việc xác định vật chắn vẫn theo **ray Camera–Player**, KHÔNG qua screen overlap hoặc chỉ vật gần trên màn hình. Giữ Single/Multi ray, alpha đều/falloff, Instant/Smooth độc lập 2 chiều. GDD v0.22 §36; lúc đó thiết kế chưa code/duyệt V1.


## BQ. Đính chính: game không có Camera Zoom (31/10/2026)

User sửa câu hỏi GDD không đúng về bán kính vòng mờ khi zoom: **Zimbo.exe không có chức năng zoom camera trong gameplay đang mô tả**. **KHÔNG tự giả định có camera zoom hoặc ép bán kính mờ đổi theo zoom**. Vòng mờ Screen Space vẫn tâm Player, radius chỉnh Inspector; lựa chọn theo resolution/pixel scale chưa chốt và chưa cần hỏi nếu không thiết yếu. Các luật Camera-to-Player occlusion, alpha, trạng thái HouseCell/mái vẫn giữ. GDD v0.23 §37, tại thời điểm này chưa code/duyệt V1. Câu hỏi tiếp theo lúc đó về opt-out theo object/prefab, Layer hoặc cả hai; §38 đã chọn per-object.


## BR. Checkbox không cho mờ từng object/prefab (31/10/2026)

User chọn checkbox Inspector **Allow Transparency** (tên ý tưởng) **mặc định bật** trên mỗi object/prefab; tắt thì vật **không mờ**, ngay cả khi nằm trong vòng Screen Space và che Camera-to-Player. Có thể cấu hình trên asset prefab hoặc scene instance, không bắt buộc lọc Layer. Khi bật vẫn tuân điều kiện bán kính + che tầm nhìn và mọi mode đã chọn. Chưa chốt kiến trúc component xử lý nested renderers. GDD v0.24 §38. Lúc đó là scope thiết kế tạm/chưa triển khai, không chỉnh main. Câu hỏi tiếp: có cho tháo ô HouseCell đã xây hay không; §39 đã trả lời.


## BS. Cho phép tháo HouseCell nhưng phải giữ nhà hợp lệ (31/10/2026)

User chọn **ĐƯỢC THÁO các HouseCell đã xây**, với **2 điều kiện**: tất cả các ô nhà còn lại vẫn liên thông **theo 4 cạnh**, **VÀ** còn **ít nhất một cửa chính hợp lệ**. Nếu tháo làm nhà đứt hoặc mất cửa chính cuối thì thao tác không hợp lệ. Có thể cần cập nhật vách ngoài/mái; kiểm tra graph là **gợi ý kỹ thuật AI**, chưa duyệt code. Lúc này **chưa chọn** tự dời cửa chính khi THÁO (không mặc định theo luật khi MỞ RỘNG); §42 sau đã chọn dời sang ô kế. Cách xử lý furniture, hoàn vật tư, mức nhà nhỏ nhất, ô đang có đồ lúc đó còn mở; đã quyết dần các mục sau. GDD v0.25 §39. **Trạng thái tạm chỉ của thời điểm ghi; Q111 về sau duyệt HouseCell vào V1**. Không chỉnh Unity/main.


## BT. Xử lý đồ trong ô khi tháo HouseCell (31/10/2026)

User chọn nhãn “phải dọn furniture trước” nhưng ghi chú **chi tiết hơn và có ưu tiên cao hơn**: khi tháo HouseCell, item **IndoorOnly** phải **tự thu hồi vào Inventory của Player**, item **dùng được cả trong nhà và ngoài trời** thì **giữ nguyên tọa độ thế giới** sau khi ô mất. **KHÔNG hiểu nhãn radio thành bắt buộc mọi món đều dọn thủ công**. Việc tháo vẫn phải giữ liên thông 4 cạnh và một cửa chính (§39). Lúc này chưa quyết khi Inventory thiếu chỗ, đồ gắn vách, OutdoorOnly, quyền sở hữu multiplayer; **không mặc định túi vô hạn**. §41 về sau đã chọn đồ tràn rơi đất. GDD v0.26 §40, thời điểm đó còn tạm/chưa code; Q111 về sau duyệt V1.


## BU. Đồ IndoorOnly tràn túi khi tháo HouseCell rơi xuống đất (31/10/2026)

User chọn **đồ tràn Inventory rơi xuống đất** khi tháo ô HouseCell, dành cho các vật **IndoorOnly** không đủ chỗ chứa. Thu về túi tới sức chứa còn lại; phần dư thành **world pickups để nhặt sau**, **không** biến IndoorOnly thành furniture được đặt ngoài trời. Không chặn tháo chỉ vì túi đầy. Vật dùng được **cả trong/ngoài** giữ nguyên vị trí (§40). Thao tác tháo vẫn phải giữ liên thông 4 cạnh và cửa chính (§39). Vị trí drop, tránh collider, gộp stack và logic Inventory lúc đó chưa chốt; các § sau xử lý tiếp. GDD v0.27 §41. Thời điểm này HouseCell chưa duyệt V1/code; Q111 về sau đã duyệt.


## BV. Tháo HouseCell có cửa chính: cửa tự dời sang ô kề (31/10/2026)

User chốt khi tháo **ô HouseCell đang có cửa chính**, hệ thống **tự dời cửa sang một ô HouseCell CÒN LẠI KỀ CẠNH**, ghi chú nguyên văn **“cửa sẽ di chuyển về ô kế đó”**. Kề cạnh là **4 hướng chung cạnh**, không tính chéo/ô xa. Cửa phải gắn vào **vách biên ngoài hợp lệ** của ô kề; nếu không có vị trí biên ngoài phù hợp thì **CHẶN THÁO**. Phần nhà còn lại phải liên thông và có cửa chính (§39). Không tự áp luật khi mở rộng (giữ hướng cửa cũ) cho thao tác tháo: lúc Q42 chưa chốt có xoay cửa hay ưu tiên hướng nào; §43 sau đã chọn. GDD v0.28 §42, lúc đó thiết kế tạm, Q111 về sau duyệt V1; không sửa main.


## BW. Dời cửa chính khi tháo: ưu tiên giữ hướng cũ (31/10/2026)

User chọn **ưu tiên giữ hướng cửa chính ban đầu** khi dời sang ô kề sau tháo HouseCell; nếu không có vách ngoài hợp lệ ở ô kề theo hướng đó thì **cho phép xoay sang hướng khác hợp lệ**. Chỉ tìm ô còn tồn tại **kề cạnh trực tiếp** ô bị tháo, không ô chéo/xa. Không có vị trí vách ngoài hợp lệ ở các ô đó thì **chặn tháo**. Nhà còn lại vẫn liên thông theo 4 cạnh và còn cửa chính. **Không thay luật mở rộng nhà**: khi mở rộng cửa tiếp tục dời thẳng theo hướng ban đầu; xoay dự phòng chỉ áp dụng tháo. Trường hợp nhiều vị trí có cùng ưu tiên lúc Q43 còn mở, §44 sau đã chọn thứ tự tự động. GDD v0.29 §43, thời điểm đó thiết kế tạm/chưa code, Q111 về sau duyệt HouseCell.


## BX. Tự chọn vị trí dời cửa chính theo thứ tự ưu tiên cố định (31/10/2026)

User chọn **hệ thống tự chọn theo thứ tự ưu tiên cố định** khi có hai hoặc nhiều vị trí vách biên ngoài hợp lệ ở ô HouseCell còn lại kề cạnh ô vừa tháo. Player không phải chọn tay. Ưu tiên cấp cao vẫn là **giữ hướng cửa cũ nếu hợp lệ; nếu không, cho xoay sang hướng vách ngoài hợp lệ khác**; không có chỗ kề cạnh hợp lệ thì chặn tháo. **THỨ TỰ PHÂN ĐỊNH KHI BẰNG NHAU CHƯA CHỌN**, không tự giả định Trên/Phải/Dưới/Trái, gần nhất hay tọa độ. Các HouseCell còn lại phải liên thông bốn cạnh và có cửa chính hợp lệ. GDD v0.30 §44 lúc đó còn thiết kế tạm, Q111 về sau duyệt V1; chưa triển khai, không đổi main/gameplay. Câu kế lúc đó hỏi cho tháo ô HouseCell cuối cùng không.


## BY. Tháo ô HouseCell cuối làm biến mất toàn nhà (31/10/2026)

User **cho phép tháo HouseCell cuối cùng bằng thao tác tháo ô bình thường để phá cả nhà**, **không** cần lệnh phá toàn nhà riêng. Đây là **ngoại lệ có chủ ý** của luật nhà còn ô thì phải liên thông bốn cạnh và có cửa chính: luật đó **chỉ áp dụng khi còn ít nhất một HouseCell**. Khi tháo ô cuối, toàn nhà và cửa chính biến mất, **không có cửa để dời sang ô kề**. Nếu còn ô sau tháo thì mọi luật liên thông/cửa hợp lệ/dời cửa kế cận vẫn áp dụng. Xử lý đồ: IndoorOnly tự thu Inventory tới sức chứa, phần tràn rơi pickup; item dùng được cả trong/ngoài giữ vị trí World. Lúc này chưa chốt xác nhận hộp thoại, hoàn vật liệu, dọn save; §46 về sau chọn không cần hộp thoại. GDD v0.31 §45. Lúc ghi là ý tưởng tạm, Q111 về sau duyệt V1; không sửa main.


## BZ. Tháo HouseCell cuối không cần hộp thoại xác nhận (31/10/2026)

User chọn **KHÔNG hiện hộp thoại xác nhận** trước khi tháo HouseCell cuối. Hành động tháo ô bình thường hợp lệ sẽ **phá toàn nhà ngay**, không có bước xác nhận/lệnh phá nhà riêng. Khi về 0 HouseCell, nhà và cửa chính không còn; ràng buộc liên thông/cửa chỉ áp dụng khi còn ô. Luật item vẫn giữ: IndoorOnly vào Inventory, tràn rơi đất; item Both vẫn ở vị trí World. Tại thời điểm này chưa quyết đồ gắn mái/vách, refunds, dọn trạng thái lưu; các mục sau đã quyết dần. GDD v0.32 §46, chưa triển khai/mở scope V1 lúc đó; Q111 về sau duyệt.


## CA. Thu hồi đồ gắn vách/mái khi tháo HouseCell (31/10/2026)

User chọn **tự động thu các vật gắn vào vách/mái bị mất khi tháo HouseCell về Inventory; tràn sức chứa thì rơi pickup trên đất**. Không bắt Player tháo đồ thủ công trước, không chặn tháo chỉ vì Inventory đầy. Quy tắc áp dụng cho **support bị mất**: ngay cả đồ thuộc nhóm Both dùng trong/ngoài cũng phải thu lại nếu vách/mái đỡ biến mất; **đồ Both đứng độc lập có vị trí đặt vẫn hợp lệ thì giữ nguyên tọa độ** (§§40–41). Các ràng buộc tháo hợp lệ không đổi. Không đồng nghĩa quy tắc khi **MỞ RỘNG** khiến vách chung bị ẩn, đó là câu khác §48. GDD v0.34 §47, checkpoint §0A ai-context; câu sau lúc đó hỏi xử lý đồ gắn vách chung khi mở rộng, Q48 sau đã chọn tự thu. Không sửa code/roadmap/main; Q111 về sau duyệt HouseCell V1.


## CB. Tự thu hồi đồ gắn vách chung bị ẩn khi mở rộng nhà (31/10/2026)

User chọn: thêm HouseCell làm vách cũ trở thành **vách chung/nội bộ bị ẩn**, mọi đồ gắn vách đó **tự thu Inventory tới sức chứa; phần dư thành pickup trên đất**. **Không cần dọn tay**, không chặn mở rộng chỉ vì Inventory đầy. Áp dụng mọi đồ mất chỗ đỡ, kể cả loại Both, **không** ảnh hưởng đồ đứng độc lập. Chỉ xử lý khi việc mở rộng **đã được xác thực hợp lệ**; nếu đặt không hợp lệ, không thu đồ và không ẩn vách. Đây là lựa chọn riêng với việc **THÁO** vách/mái nhưng cách thu giống §47. Lúc này chưa chọn vị trí drop, nhiều vách cùng ảnh hưởng và cách triển khai; mục sau đã bổ sung. GDD v0.35 §48, checkpoint §0A trên ai-context; câu kế lúc đó là hoàn vật liệu khi tháo. Chưa code; Q111 về sau duyệt V1.


## CC. Hoàn trả một phần nguyên liệu khi tháo HouseCell (31/10/2026)

User chọn **trả lại một phần, không trả hết nguyên liệu xây dựng** khi tháo HouseCell đã xây; **TẠI THỜI ĐIỂM NÀY CHƯA CHỌN TỈ LỆ** (sau Q51 chốt 50%). Quy tắc cũng áp dụng ô cuối phá cả nhà nếu không có ghi chú ngược; user không ghi chú ngoại lệ. Không tự đặt tỉ lệ, công thức, kiểu làm tròn, hay hoàn hết/không hoàn. Chỉ thao tác tháo hợp lệ mới trả nguyên liệu; liên thông/cửa chính không đổi. **Vật liệu xây trả lại khác với đồ đặt/gắn được thu hồi**; quy tắc item tràn rơi đất **lúc đó chưa quyết** số vật liệu hoàn trả dư chỗ xử lý ra sao, §53 về sau giải đáp. GDD v0.36 §49 ai-context, câu tiếp hỏi một tỉ lệ chung hay theo vật liệu/prefab. Chưa code, HouseCell lúc đó chưa duyệt V1, Q111 sau đã duyệt.


## CD. Một tỉ lệ hoàn nguyên liệu chung điều chỉnh được cho mọi HouseCell (31/10/2026)

User chọn **MỘT TỈ LỆ PHẦN TRĂM HOÀN VẬT LIỆU DÙNG CHUNG** khi tháo mọi HouseCell, có thể điều chỉnh để cân bằng. **TẠI THỜI ĐIỂM Q50 CHƯA CHỌN SỐ MẶC ĐỊNH**, Q51 sau chọn **50%**. Không tự đặt tỉ lệ riêng cho từng loại vật tư hoặc prefab/cell; ô cuối cũng dùng cùng tỉ lệ theo §49. Cách làm tròn số nguyên, vị trí setting và tràn túi vật liệu khi đó còn mở. Không tự lấy luật drop đồ furniture để quyết tài nguyên; Q53 sẽ chốt. GDD v0.37 §50 ai-context. Q111 về sau đã duyệt V1, chưa chứng minh code.


## CE. Mặc định hoàn 50% vật liệu cho HouseCell bị tháo (31/10/2026)

User trực tiếp chọn **50% là tỉ lệ hoàn vật liệu xây dựng mặc định** khi tháo HouseCell. Đây là **MỘT tỉ lệ chung chỉnh được** cho tất cả HouseCell, không có per-material/per-prefab override. Tháo ô cuối và phá toàn nhà cũng dùng 50%. Có thể điều chỉnh số khi cân bằng, lúc này chưa xác định vị trí setting trong Unity. **Cách làm tròn vật liệu nguyên lúc Q51 chưa chọn** (ví dụ chi phí 5 → hoàn 2.5), Q52 sau chọn làm tròn xuống; khi Inventory đầy cách xử lý vật liệu hoàn trả lúc đó chưa chọn, không lấy luật đồ nội thất thay thế. GDD v0.38 §51, tại thời điểm ghi HouseCell còn tạm (Q111 duyệt V1 sau). Không code/main; câu tiếp lúc đó là cách làm tròn.


## CF. Làm tròn xuống lượng vật liệu được hoàn khi tháo HouseCell (31/10/2026)

User chọn **LÀM TRÒN XUỐNG** phần nguyên liệu trả về khi tháo HouseCell. Với tỉ lệ mặc định **50% dùng chung**: nếu ô tốn **10 gỗ thì trả 5**, tốn **5 gỗ trả 2** (floor 2.5), tốn **1 gỗ trả 0** (floor 0.5). **KHÔNG** tự đặt tối thiểu 1, làm tròn lên hoặc gần nhất. Áp dụng khi tháo hợp lệ, kể cả ô cuối xóa cả nhà. Tỉ lệ chung chỉnh được, không per-prefab/per-material. **Vật liệu hoàn tràn Inventory tại Q52 chưa chốt**, đừng lấy luật đồ gắn thay; Q53 sau đã chọn tràn rơi. GDD v0.39 §52, checkpoint §0A/§A0 ai-context. Chưa code, Q111 sau duyệt V1.


## CG. Vật liệu xây hoàn trả tràn Inventory thì rơi đất (31/10/2026)

User chọn **vật liệu hoàn khi tháo HouseCell vào Inventory đến khi đầy, mọi phần dư rơi thành pickup world có thể nhặt**. Không chặn tháo vì túi đầy. Đây là lựa chọn riêng nhưng tương thích các luật tràn đồ IndoorOnly và đồ gắn tường/mái. Tỉ lệ hoàn chung mặc định **50%**, chỉnh được, **làm tròn xuống** từng loại vật liệu rời (§§49–53). Áp dụng ô cuối và chỉ khi tháo hợp lệ. **Tại Q53 chưa chốt** tọa độ drop, tránh collider, gộp stack và triển khai; §§54–60 sẽ chốt. GDD v0.40 §53, checkpoint §0A/§A0 ai-context; không code/main, Q111 sau duyệt V1.


## CH. Đặt pickup tràn tại vị trí trống hợp lệ gần HouseCell liên quan (31/10/2026)

User chọn spawn pickup tràn **gần HouseCell đang thao tác, ở vị trí TRỐNG HỢP LỆ KHÔNG BỊ CHIẾM CHỖ**, **không mặc định đặt tại Player hoặc tâm ô**. Áp dụng nhất quán cho IndoorOnly khi tháo, đồ gắn vách/mái khi tháo, đồ gắn vách chung ẩn khi mở rộng và vật liệu xây được hoàn khi tháo. Vị trí được chọn phải không bị vật cản và Player nhặt lại được. **Tại Q54 chưa chốt** kiểm khoảng trống, collision layer, bán kính tìm, nhiều drop và fallback nếu không có chỗ gần HouseCell; §55 về sau chọn tìm gần Player. Chỉ thu đồ khi thao tác HouseCell hợp lệ; không mất đồ vì túi đầy. GDD v0.41 §54 ai-context, checkpoint §0A/§A0. Q111 về sau duyệt V1, chưa code.


## CI. Khi gần HouseCell không có chỗ drop, thử khu trống gần Player (31/10/2026)

User chọn **nếu không tìm thấy chỗ trống hợp lệ gần HouseCell liên quan, tìm chỗ TRỐNG HỢP LỆ gần Player** làm ưu tiên thứ hai. Ghi chú nguyên văn: **“nhà phá dở thì chắc chắn có chỗ trống chỗ vừa tháo dở chứ”**. Phải ưu tiên xem diện tích ô vừa tháo là **ứng viên hợp lý có thể trống**, nhưng **KHÔNG đảm bảo vô điều kiện** vì đồ Both đứng tại chỗ, vật thể khác hoặc collider có thể chiếm. Mở rộng khác tháo, không tự giải phóng diện tích ô. Tại Q55 chưa chốt bán kính tìm, thứ tự gần nhất, gộp stack, fallback khi **cả khu HouseCell và Player đều không có chỗ**; về sau Q60 chọn tìm mở rộng. **Không bao giờ tự làm mất item drop**. GDD v0.42 §55 ai-context, lúc này còn tạm, Q111 về sau duyệt.


## CJ. Một pickup mỗi loại vật phẩm với nhãn xN (31/10/2026)

User chọn **GỘP TẤT CẢ ITEM CÙNG LOẠI TRÀN TỪ MỘT THAO TÁC THÁO/MỞ RỘNG HOUSECELL THÀNH MỘT PICKUP WORLD**, ghi chú nguyên văn **“hiện 1 item với text x số lượng ví dụ x10”**. Tạo **một hình item kèm số lượng x10**, không spawn 10 GameObject gỗ cho 10 gỗ; loại khác nhau có pickup riêng. Đây là **gộp WORLD DROP**, không phải giới hạn stack trong Inventory. **Tại Q56 chưa chốt** giới hạn Stack trong túi, gộp với đống world có sẵn, nhặt từng phần, style text hoặc chỗ drop khi hai khu đều không hợp lệ. Vị trí drop hợp lệ gần HouseCell trước, nếu không thì gần Player (§§54–55); vùng ô tháo là ứng viên nếu thật sự trống. GDD v0.43 §56 và checkpoint §0A/§A0; Q111 sau duyệt V1.


## CK. Nhặt một phần chồng vật phẩm, cập nhật nhãn xN còn lại (31/10/2026)

User chọn **tự nhặt tối đa số vật phẩm Inventory đang chứa được từ một pickup world stack**, số còn lại giữ trên đất **cùng pickup, cập nhật nhãn xN**. Ví dụ đống **gỗ x10**, túi còn chỗ **3 gỗ** → nhặt 3, để lại **x7** tại vị trí cũ. Không yêu cầu đủ chỗ nhặt cả chồng; không hủy đồ dư hoặc tách thành nhiều pickup, không bắt chọn số lượng thủ công. Nếu chứa hết, pickup biến mất; không chứa được gì thì giữ nguyên chồng. **CHƯA CHỌN cách kích hoạt nhặt** (bấm phím hay tự nhặt khi tới gần); quyết định chỉ nói về **số lượng sau khi Player khởi động hành động nhặt**. Quy tắc gộp xN world theo §56; giới hạn stack Inventory lúc đó chưa chọn, §§58–59 về sau chốt. GDD v0.44 §57 ai-context, Q111 sau duyệt V1.


## CL. Inventory dùng Max Stack chung, ngoại lệ công cụ/vũ khí bằng 1 (31/10/2026)

User chọn nhãn phương án per-item/ItemData nhưng ghi chú **cụ thể hơn, phải được ưu tiên:** **“các vật phẩm đều có max stack giống nhau nhưng công cụ thì chỉ 1 như súng ,bat,...”**. Hiểu đúng là **MỘT MAX STACK CHUNG cho item bình thường có thể cộng chồng** (gỗ/đá...), còn **công cụ/vũ khí như súng, Bat có Max Stack = 1**. **TẠI Q58 chưa chọn số Max Stack chung**, §59 sau chọn 25. **Không** dựa trên nhãn radio để gán từng ItemData một số Max Stack riêng; ghi chú user sửa ý đó. Cách phân loại ItemData flag/category là quyết định kỹ thuật sau, chưa xác nhận có hệ Inventory đã code. Đây là **stack trong INVENTORY**, không áp dụng giới hạn cho **pickup WORLD**: cùng loại từ hành động HouseCell vẫn gom thành một pickup xN, nhặt từng phần theo chỗ trống và cập nhật nhãn (§§56–57). GDD v0.45 §58, thời điểm Q58 HouseCell còn tạm, Q111 về sau đã duyệt V1.


## CM. Max Stack Inventory chung là 25 với item thường (31/10/2026)

User chọn **“Giá trị riêng theo ghi chú”**, ghi rõ **“25”** cho Max Stack chung của item cộng chồng. **Vật phẩm thường (gỗ, đá, nguyên liệu Crafting): tối đa 25 đơn vị trên mỗi stack/slot trong INVENTORY**. Ngoại lệ trước đó giữ nguyên: **công cụ/vũ khí như súng và Bat có Max Stack = 1**. Không gán 25 riêng theo từng ItemData. **Không áp giới hạn 25 cho WORLD pickup**: số vật cùng loại tràn HouseCell vẫn gộp thành **một pickup xN**, kể cả N >25; khi nhặt, Inventory chỉ lấy lượng vừa chỗ và giữ đống xN còn lại (§§56–57). Không tự chốt số slot túi, thuật toán phân chỗ hoặc kích hoạt nhặt. GDD v0.46 §59 và checkpoint §0A/§A0 trên ai-context; tại thời điểm đó còn đề xuất, Q111 về sau đã duyệt HouseCell V1. Câu sau lúc đó: khi không tìm được điểm drop hợp lệ gần HouseCell lẫn Player; Q60 đã giải quyết.


## CN. Mở rộng bán kính tìm chỗ rơi hợp lệ khi cần (31/10/2026)

User chọn **tiếp tục mở rộng phạm vi tìm** nếu không có chỗ rơi pickup trống, hợp lệ gần HouseCell hoặc Player. Ghi chú trực tiếp: **“nhưng sao lại không có chỗ? m phá nhà thì chỗ đó trống rồi, player đứng được thì chỗ đó trống chứ”**. Giữ ý định thực tế: **ưu tiên diện tích ô tháo và đất trống kế bên**, rồi vùng gần Player, cuối cùng mới tìm xa. Không khẳng định vật rơi được phép **chồng trực tiếp collider Player hoặc vật cản**; cần chỗ nhặt được. Đây là fallback hiếm, **không phải lỗi phổ biến cần liên tục đào sâu**; User không muốn hỏi thêm giả định “không có đất trống”. Giữ một pickup mỗi loại xN, nhặt từng phần, Inventory Max Stack thường **25**, công cụ/vũ khí **1** (§§56–59). GDD v0.47 §60 và checkpoint §0A/§A0, Q111 sau duyệt HouseCell V1. Câu tiếp lúc đó về sửa nhà có sẵn, §61 đã chọn.


## CO. Nhà đã có sẵn trên map cho phép sửa và mở rộng bằng HouseCell (31/10/2026)

User cho phép **Player sửa và mở rộng nhà prefab đã có trên bản đồ theo CÙNG LUẬT HOUSECELL** như nhà tự xây. Không chỉ làm nơi trú ẩn/thám hiểm, **KHÔNG** bắt nhận quyền sở hữu/claim trước. Liên thông bốn cạnh, cửa biên ngoài, vị trí đặt kề và luật tháo ô cuối vẫn áp dụng. **[CHƯA CHỐT LÚC Q61]** nhà prefab có sẵn vốn đã gồm HouseCell hay phải chuyển sang mô hình chỉnh sửa thống nhất; hoàn vật liệu cho HouseCell map người chơi **chưa trả tiền xây** (tỉ lệ chung 50% trước đó dựa giá đã xây); các nhà đặc biệt và save/quyền sở hữu. Về sau §§74–75 đã chốt hoàn 50% giá bậc 1 Inspector hiện tại cho ô map chưa trả tiền. Không hỏi những giả định hiếm về drop nữa. GDD v0.48 §61 + checkpoint trên ai-context. Tại mốc này HouseCell mới tạm, Q111 về sau đã duyệt; không sửa main/gameplay.


## CP. Chi phí mở rộng HouseCell tăng theo tổng ô của chính căn nhà (31/10/2026)

User chọn **vật liệu cho mỗi HouseCell MỚI thêm vào khi mở rộng TĂNG theo TỔNG Ô HOUSECELL ĐÃ CÓ TRONG CHÍNH NHÀ ĐÓ**. Không giá cố định bất kể nhà lớn nhỏ và **không gộp ô toàn bản đồ/mọi nhà**. Áp dụng cho nhà Player xây và nhà prefab có sẵn được phép sửa (§61), xét số ô của từng nhà. **[CHƯA CHỐT LÚC Q62]** tăng từng ô hay theo bậc, %/công thức, giá đầu, recipe, làm tròn, trần giá và giá xây nhà từ đầu; §§63–70 sau đã quyết phần lớn. Hoàn vật liệu tháo 50% và floor vẫn giữ (§§49–53); **không định giá lại ô đã xây theo quy mô hiện tại**. Lưu lịch sử số vật liệu thực trả từng ô là **gợi ý kỹ thuật**, chưa duyệt. Hoàn vật liệu cho ô map chưa trả tiền lúc đó còn mở, §§74–75 sau giải quyết. GDD v0.49 §62; Q111 về sau duyệt V1, chưa code.


## CQ. Chi phí tăng theo mốc bậc tổng số HouseCell (31/10/2026)

User chọn **chỉ tăng chi phí khi tổng số ô trong nhà đạt ngưỡng/bậc**, làm rõ §62: thêm các ô trong cùng bậc có **cùng giá theo bậc**, không tăng sau mỗi ô. Đếm **HouseCell của TỪNG NHÀ**, kể cả nhà có sẵn trên map cho sửa; tính số ô **TRƯỚC KHI** thêm ô mới. **TẠI Q63 CHƯA CHỌN** độ rộng bậc, ví dụ 1–5/6–10/11–15 mới minh họa; Q64 sau chọn **5 ô/bậc**. Chưa chốt nguyên liệu, recipe gốc, % tăng, làm tròn/trần, giá khởi tạo. Hoàn khi tháo 50% floor, không định giá lại ô cũ; nguồn hoàn cho nhà chưa từng trả tiền lúc đó còn mở. GDD v0.50 §63 và checkpoint ai-context, HouseCell lúc đó tạm, Q111 sau duyệt.


## CR. Mỗi 5 HouseCell tăng một bậc chi phí (31/10/2026)

User chọn **MỖI 5 HOUSECELL TRONG CHÍNH CĂN NHÀ THÌ CHUYỂN SANG BẬC GIÁ CAO HƠN**. Với số ô **hiện có TRƯỚC khi xây**: **1–5 ô = bậc 1; 6–10 = bậc 2; 11–15 = bậc 3; 16–20 = bậc 4...**. Xây từ 5 lên 6 ô vẫn **trả giá bậc 1**, lần sau 6 lên 7 trả **bậc 2**. Áp dụng độc lập nhà Player dựng và nhà map được sửa; **không tính chung mọi nhà**. Không định giá lại ô cũ; hoàn tháo chung mặc định **50%**, floor. Tại thời điểm Q64 chưa chọn công thức tăng từng bậc, giá nguyên liệu, làm tròn khi thanh toán, trần chi phí/Inspector; §§65–77 về sau đã quyết các nội dung tương ứng. GDD v0.51 §64, checkpoint ai-context, lúc đó tạm, Q111 về sau duyệt V1.


## CS. Chi phí mở rộng HouseCell tăng theo phần trăm từng bậc (31/10/2026)

User chọn **“Tăng theo phần trăm mỗi bậc”** và không có ghi chú bổ sung. GDD v0.52 §65 chốt **cách tính tăng theo phần trăm** khi nhà chuyển bậc giá, **CHƯA chọn con số %, tăng trên giá bậc trước hay bậc 1, làm tròn, recipe hoặc trần**. Giữ bậc theo mỗi **5 HouseCell có sẵn trong từng nhà TRƯỚC khi thêm**: 1–5 bậc 1, 6–10 bậc 2, 11–15 bậc 3, áp dụng nhà Player và nhà map có thể chỉnh (§64). Hoàn vật liệu tháo mặc định 50% và floor, không định giá lại ô cũ. Câu kế lúc đó chọn tăng lũy tiến từ bậc trước hay từ giá cơ sở; §66 sau giải đáp. Chỉ GDD+Context ai-context, lúc đó HouseCell tạm, chưa code/main.


## CT. Giá HouseCell tăng lũy tiến theo giá bậc trước (31/10/2026)

User trực tiếp chọn **“Tính phần trăm theo giá bậc trước (lũy tiến)”**: mỗi bậc có chi phí tăng **theo giá lý thuyết ngay bậc trước**, **không** tăng tuyến tính cùng phần trăm so với bậc 1. GDD v0.53 §66 dựa §§64–65. Bậc mỗi 5 ô hiện có của **từng nhà**, xét số ô trước khi thêm; áp dụng nhà Player và nhà map có thể sửa. Ví dụ 10 gỗ và **20%** lúc đó **chỉ minh họa, KHÔNG CHỐT 20%**; Q67 sau chọn 10%. Tại Q66 chưa chốt % thật, vật liệu cơ bản, làm tròn chi phí xây/trần, hoàn ô map chưa trả; hoàn tháo vẫn chung 50% và floor, khác quy tắc làm tròn khi xây. Câu sau chọn % mỗi bậc; chưa code, không main.


## CU. Tăng 10% lũy tiến mỗi bậc chi phí HouseCell (31/10/2026)

User chọn **10%** là mức tăng chi phí nguyên liệu **mỗi bậc** so với bậc lý thuyết ngay trước, không ghi chú. GDD v0.54 §67. Chi phí lý thuyết bậc n **trước làm tròn**: **tier1Cost × (1.10)^(n−1)**. Xét số HouseCell của **chính nhà** TRƯỚC khi thêm: 1–5 bậc 1, 6–10 bậc 2, 11–15 bậc 3; áp dụng nhà tự xây và nhà map có thể sửa. Các số giả định tier1=10 gỗ, tier2=11, tier3=12.1 **chỉ là ví dụ, không phải recipe**; giá cơ bản thực được chọn §§72–73 về sau. **TẠI Q67 chưa chốt cách làm tròn xây** lên/xuống/gần nhất hay làm tròn mỗi bậc/trả tiền; §§68–70 sau chọn gần nhất, chỉ khi thanh toán, đúng .5 về số chẵn. Hoàn khi tháo mặc định chung **50%**, floor, **không định giá lại ô cũ**. Khi đó các điểm mở: nguyên liệu/giá gốc, giá ô đầu, giới hạn giá, Inspector và hoàn ô map chưa trả. Không sửa main/roadmap, HouseCell lúc đó tạm, Q111 sau duyệt V1.


## CV. Làm tròn gần nhất khi tính nguyên liệu XÂY HouseCell (31/10/2026)

User chọn **“Làm tròn gần nhất”** cho lượng vật liệu phải trả khi **xây thêm HouseCell** (GDD v0.55 §68): **12.1→12; 12.7→13**. **KHÁC hoàn vật liệu khi THÁO:** hoàn mặc định **50% và luôn FLOOR** (§§49–53), không dùng làm tròn gần nhất khi hoàn. Giữ +**10% lũy tiến mỗi bậc 5 ô có sẵn** của từng nhà, xét trước xây, áp dụng nhà tự xây và nhà map sửa được; không định giá lại ô cũ. **TẠI Q68 CHƯA CHỐT** làm tròn từng bậc hay giữ lẻ đến lúc trả, trường hợp đúng n.5, recipe giá gốc, ô đầu và hoàn ô map chưa mua; §§69–75 sau đã làm rõ. Câu kế lúc đó về thời điểm làm tròn. HouseCell tạm trước Q111, chưa code.


## CW. Chỉ làm tròn chi phí xây khi thanh toán (31/10/2026)

User chọn **“Chỉ làm tròn khi thanh toán”**, GDD v0.56 §69. Giá nguyên liệu HouseCell tăng **lũy tiến 10% trên giá lý thuyết CHƯA LÀM TRÒN của bậc trước**, **giữ số lẻ xuyên các bậc** rồi mới **làm tròn gần nhất theo từng vật liệu lúc Player thực sự thanh toán** (§§65–68). **KHÔNG** làm tròn bậc trước rồi nhân 10% tiếp. Ví dụ minh họa: bậc 1 **12 gỗ** → bậc 2 lý thuyết **13.2**, trả **13**; bậc 3 lý thuyết **14.52**, trả **15**, không phải giá **14** do tính từ 13 đã làm tròn. Bậc theo số ô đã có của riêng nhà trước khi thêm: 1–5 bậc 1, 6–10 bậc 2, 11–15 bậc 3. Không đổi hoàn tháo **50% FLOOR**, không định giá lại ô cũ. **TẠI Q69 CHƯA CHỐT** điểm đúng .5 (lên/hạ về chẵn) — §70 sau chọn half-to-even, cùng recipe cơ bản, giá ô đầu, cấu hình và hoàn ô map; không main/code. Lúc đó HouseCell mới là ý tưởng tạm.


## CX. Chi phí xây đúng .5 thì làm tròn về số chẵn gần nhất (31/10/2026)

User chọn **“Làm tròn về số chẵn gần nhất khi đúng 0,5”** (GDD v0.57 §70): quy tắc **half-to-even / banker's rounding** cho **NGUYÊN LIỆU PHẢI TRẢ KHI XÂY**. Ví dụ **12.5→12; 13.5→14; 14.5→14; 15.5→16**. Các phần lẻ khác vẫn làm tròn số nguyên gần nhất (§68); **chỉ làm tròn lúc thanh toán** (§69), không làm tròn ở từng bậc; tăng **10% lũy tiến** theo bậc giá lý thuyết trước (§§65–67). Bậc mỗi 5 ô của riêng nhà đã có TRƯỚC xây, 1–5 bậc 1, 6–10 bậc 2... áp dụng nhà map và nhà tự xây. **Hoàn khi THÁO** khác hẳn: 50% mặc định và **LUÔN FLOOR** (§§49–53), không dùng half-to-even. Không định giá lại ô đã có. Câu sau lúc đó là giá **ô đầu tiên khi trước đó 0 ô**, §71 sau đã chốt bậc 1. HouseCell lúc đó còn đề xuất, Q111 về sau đã duyệt V1; không code/main.


## CY. Ô HouseCell đầu tiên của nhà mới cũng tốn vật liệu giá bậc 1 (31/10/2026)

User chọn **“Giá bậc 1”** cho HouseCell đầu tiên bắt đầu một căn nhà khi số ô cũ là **0** (GDD v0.58 §71), **không miễn phí** và không có công thức riêng. Lúc đó **chưa chốt vật liệu/số lượng recipe bậc 1**, §§72–73 sau xác định. Quy tắc đặc biệt 0 ô không thay đổi giá bậc theo số ô **TRƯỚC khi thêm**: 1–5 ô cũ bậc 1, 6–10 bậc 2, 11–15 bậc 3... Vì thế ô đầu và mở rộng nhà từ 1 ô đều tính giá bậc 1. Giữ +10% lũy tiến từ giá lý thuyết bậc trước, giữ phần lẻ, làm tròn gần nhất lúc trả, đúng .5 về số chẵn (§§65–70); hoàn vật liệu khi tháo 50% và floor, không tự định giá lại ô đã xây. Chưa chốt hoàn cho HouseCell sẵn trên map chưa trả. Lúc ghi HouseCell còn ý tưởng, Q111 về sau đã duyệt V1; chưa code.


## CZ. Vật liệu giá bậc 1 gồm GỖ, ĐÁ, KIM LOẠI (31/10/2026)

User trực tiếp chọn **“Gỗ, đá và kim loại”** làm **BA LOẠI NGUYÊN LIỆU BẮT BUỘC cho recipe HouseCell bậc 1** (GDD v0.59 §72). Đây là **loại** vật liệu, **chưa chọn số lượng tại mốc Q72**, §73 sau đã chốt **8 gỗ, 4 đá, 2 kim loại**. Không bịa số lượng trong lịch sử hoặc tuyên bố ItemData đã tạo/test. Ô đầu của nhà mới với 0 ô dùng bậc 1 (§71); 1–5 ô có sẵn bậc 1, 6–10 bậc 2, 11–15 bậc 3, xét trước khi thêm (§64), áp dụng nhà tự xây và nhà sẵn trên map được sửa (§61). Giá lý thuyết từng nguyên liệu tăng **10% mỗi bậc theo lũy tiến**, giữ số lẻ rồi làm tròn gần nhất **lúc thanh toán**, đúng .5 về số chẵn. Hoàn tháo mặc định 50% floor; ô cũ không định giá lại; nguồn hoàn ô map chưa trả lúc Q72 chưa chọn, §§74–75 sau đã giải quyết. Chỉ Context/GDD ai-context, không code/main.


## DA. Recipe bậc 1: 8 gỗ, 4 đá, 2 kim loại, chỉnh được Inspector (31/10/2026)

User chọn **8 gỗ, 4 đá, 2 kim loại** để tạo **một HouseCell ở bậc giá 1**, sau đó nhấn mạnh **“tôi muốn có thể chỉnh ở inspector”**. Đây là các **GIÁ TRỊ MẶC ĐỊNH**, mỗi loại **chỉnh độc lập trong Unity Inspector**, không hardcode (GDD v0.60 §73); ghi chú cuối ghi đè câu “Không có” trước đó. Lúc đó chưa xác nhận code Unity hoặc ItemData, chọn MonoBehaviour/ScriptableObject còn mở. User **chưa nói riêng** rằng % tăng 10% hay ngưỡng 5 ô được chỉnh Inspector; §76–77 sau đã quy định **tất cả số cân bằng đều chỉnh được**.
- Ô đầu nhà 0 ô theo bậc 1 (§71); 1–5 ô có sẵn bậc 1, 6–10 bậc 2, 11–15 bậc 3 (§64). Giá lý thuyết mỗi vật liệu tăng lũy tiến 10%, giữ số lẻ qua bậc, làm tròn gần nhất **chỉ lúc trả**, đúng .5 về chẵn (§§65–70). Hoàn tháo mặc định 50% và floor, không định giá lại ô cũ. Câu sau Q74 hỏi hoàn cho ô map sẵn chưa trả tiền; chưa tự suy ra đã có lịch sử trả.


## DB. Tháo HouseCell có sẵn không trả tiền: hoàn 50% giá bậc 1 (31/10/2026)

User chọn **“Hoàn 50% giá bậc 1”** khi tháo hợp lệ một HouseCell **CÓ SẴN TRÊN MAP, PLAYER KHÔNG XÂY/KHÔNG TRẢ VẬT LIỆU** (GDD v0.61 §74). Cơ sở hoàn là **giá bậc 1 quy ước**, **không** bịa rằng người chơi đã chi trả vật tư. Với recipe bậc 1 mặc định **8 gỗ+4 đá+2 kim loại**, hoàn mặc định **4 gỗ+2 đá+1 kim loại** mỗi HouseCell sẵn như vậy. Tỉ lệ hoàn chung 50% và **FLOOR theo từng loại vật liệu**, độc lập quy tắc làm tròn gần nhất cho xây. **Không** hoàn theo giá bậc cao hơn dựa quy mô nhà hiện tại đối với ô chưa trả; các ô Player đã tự xây vẫn theo chi phí đã trả, không định giá lại. Số recipe bậc 1 chỉnh riêng Inspector (§73). Tại Q74 chưa chốt recipe thay đổi trong Inspector thì lấy giá hiện tại hay giá 8/4/2 gốc; §75 sau đã chọn hiện tại. Cũng chưa chọn tỉ lệ hoàn chung chỉnh theo % mới có áp dụng cho ô map không; không tự đặt tham số riêng. Lúc ghi HouseCell chưa duyệt V1, Q111 sau chốt, chưa code.


## DC. Hoàn HouseCell sẵn chưa trả dựa theo recipe bậc 1 HIỆN TẠI trong Inspector (31/10/2026)

User chọn **“Theo giá Inspector hiện tại”** (GDD v0.62 §75) cho HouseCell **map đặt sẵn nhưng Player chưa từng trả nguyên liệu xây**. Khi tháo hợp lệ, tính **50%** trên **recipe bậc 1 đang cấu hình trong Unity Inspector tại thời điểm THÁO**, **FLOOR từng vật liệu** (§§49–53,74). **KHÔNG** khóa giá gốc 8/4/2 hoặc snapshot khi đặt HouseCell sẵn. Mặc định **8 gỗ, 4 đá, 2 kim loại → hoàn 4, 2, 1**; ví dụ user đổi Inspector **10 gỗ, 6 đá, 4 kim loại → hoàn 5, 3, 2** (**ví dụ, không phải mặc định mới**). Chỉ áp cho ô sẵn chưa trả. **Ô Player tự xây vẫn hoàn theo chi phí đã thực trả, KHÔNG định giá lại**. Các luật giá xây khác không đổi: bậc từng nhà mỗi 5 ô cũ, +10% lũy tiến theo bậc, làm tròn gần nhất lúc trả, đúng .5 về số chẵn, ô đầu bậc 1. Nguyên liệu cơ bản chỉnh riêng Inspector; tại Q75 chưa chốt 10% và ngưỡng 5 ô có chỉnh Inspector, §§76–77 sau đã xác nhận. Không sửa Unity/main.


## DD. Tỉ lệ tăng chi phí 10% mỗi bậc được chỉnh trong Inspector (31/10/2026)

User chọn **“Cho chỉnh trong Inspector”** cho tỉ lệ tăng giá HouseCell theo bậc (GDD v0.63 §76). Mặc định **10% lũy tiến mỗi bậc**, nhưng **PHẢI có thể đổi bằng Unity Inspector**, không hardcode. Với r là rate đang cấu hình mặc định **0.10**, giá lý thuyết vật liệu bậc n: **currentInspectorTier1Amount × (1+r)^(n−1)**; **chỉ làm tròn khi trả**, gần nhất, đúng .5 về chẵn (§§65–70). Recipe mặc định **8/4/2** cũng chỉnh riêng (§73), ô đầu bậc 1 (§71), các bậc **5 ô cũ trong chính nhà trước khi thêm** (§64). Tại Q76 còn chưa chốt ngưỡng 5 ô có chỉnh Inspector, vị trí code, trần tỉ lệ/giá, trường hợp thay % giữa game; §77 về sau đã đặt nguyên tắc số cân bằng đều chỉnh. Hoàn khi tháo 50% floor từng vật liệu, ô map chưa trả dùng **recipe Inspector HIỆN TẠI**, không giá bậc cao. Không code/main.


## DE. Mọi số cân bằng gameplay là mặc định chỉnh được qua Inspector; ngừng hỏi lặp (31/10/2026)

User chọn **“Cho chỉnh trong Inspector”** cho khoảng bậc giá **5 HouseCell hiện có** và nhắc thẳng nguyên văn: **“sao cứ hỏi việc này vậy? các thông số phải được chỉnh sửa ở inspector chứ các số tôi đưa ra chỉ là mặc định ban đầu và tôi có thể điều chỉnh nó cho phù hợp khi test game.”** Đây là **NGUYÊN TẮC TOÀN PROJECT**: **MỌI SỐ CÂN BẰNG GAMEPLAY DO USER ĐƯA LÀ MẶC ĐỊNH BAN ĐẦU, PHẢI CHỈNH ĐƯỢC TRONG UNITY INSPECTOR**, không hardcode.
- Với HouseCell gồm: recipe bậc 1 **8 gỗ/4 đá/2 kim loại** (§73), tăng lũy tiến **10%** mỗi bậc (§76), khoảng **5 ô đã có/bậc** (§77), hoàn tháo mặc định **50%** (§§49–53) và các số cân bằng khác. Mặc định bậc theo số ô của **chính căn nhà** trước khi thêm: **1–5 bậc 1, 6–10 bậc 2, 11–15 bậc 3**; nếu chỉnh khoảng bậc trong Inspector thì tính theo số mới. Ô đầu khi có 0 ô trả bậc 1 (§71). Giá tăng lũy tiến trên giá lý thuyết chưa tròn của bậc trước, chỉ làm tròn gần nhất lúc trả, đúng .5 về chẵn (§§65–70). Hoàn tháo floor từng nguyên liệu; ô map sẵn chưa trả dùng recipe Inspector hiện hành lúc tháo (§§49–53,74–75); ô đã trả theo giá lịch sử, không định giá lại.
- **TUYỆT ĐỐI KHÔNG HỎI LẠI** “thông số này có cho chỉnh Inspector không?”; quy tắc chung GDD **v0.64 §77**, §0A mục 8. Chỉ hỏi lựa chọn gameplay/UX chưa chốt có ý nghĩa. Lúc đó câu kế là hiển thị giá/thiếu nguyên liệu ở preview hay bảng xây dựng hay cả hai, §78 đã chọn. HouseCell tại thời điểm này còn tạm, Q111 sau đã duyệt V1; không sửa main/code/roadmap.


## DF. Giá xây hiện cả bảng và preview, đặt nhiều ô liên tục và hiện chữ chi phí bay lên (31/10/2026)

User chọn **“Hiển thị cả hai”** và ghi chú ưu tiên **“hiện trong bảng xây dựng và khi chọn ngời chơi có thể mở rộng liên tục mà không cần mỗi lần đặt lại phải chọn trong bảng, khi đặt 1 ô mới hiện text bay nhẹ lên với số tiền.”** (GDD v0.65 §78). **ĐÃ CHỐT:** (1) trước khi đặt, **giá nguyên liệu phải trả theo bậc hiện tại và số lượng còn THIẾU** hiển thị **ĐỒNG THỜI trong bảng xây dựng VÀ gần preview/vị trí đặt**; (2) chọn chức năng HouseCell **MỘT LẦN**, rồi có thể **đặt tiếp nhiều ô nối tiếp** mà không chọn lại trong bảng sau mỗi lần thành công, miễn còn trong chế độ; cập nhật giá ô tiếp theo theo số HouseCell đang có của nhà TRƯỚC khi đặt và Inspector hiện tại (**lúc §78 tính theo từng nhà, §87 về sau đổi thành tổng HouseCell toàn map**); vẫn phải hợp lệ và có đủ vật liệu; (3) sau **MỖI Ô ĐẶT THÀNH CÔNG** hiển thị chữ chi phí nhỏ **bay nhẹ lên** gần ô. Ghi chú “số tiền” là **giá/chi phí nguyên liệu**, **KHÔNG** tạo hệ tiền tệ mới vì recipe là gỗ/đá/kim loại. Tại §78 chưa chốt dạng chữ hiển thị (số trừ từng nguyên liệu hay tổng), §79 sau chọn trừ từng loại. Thời lượng FX, thoát chế độ, thiếu nguyên liệu lúc đó còn mở. Giữ mặc định Inspector 8 gỗ/4 đá/2 kim loại, +10% lũy tiến, 5 ô/bậc, hoàn tháo 50%; không làm tròn khi tăng bậc, khi trả làm tròn gần nhất đúng .5 về chẵn, hoàn floor; nhà có sẵn chưa trả hoàn theo recipe Inspector HIỆN TẠI. **Không hỏi lại số liệu có chỉnh Inspector hay không** (§77). Lúc ghi HouseCell còn tạm, Q111 sau đã duyệt V1. Chỉ tài liệu ai-context, không main/code.


## DG. Chữ chi phí nổi hiện số từng nguyên liệu thực bị trừ (31/10/2026)

User chọn **“Hiển thị số lượng từng nguyên liệu đã trừ”**, không ghi chú thêm (GDD v0.66 §79). Sau khi đặt HouseCell thành công, chữ nhỏ **bay nhẹ lên** ở gần ô và ghi **SỐ LƯỢNG ĐÃ TRỪ THẬT RIÊNG TỪNG NGUYÊN LIỆU**: ví dụ giá bậc 1 mặc định **-8 Gỗ, -4 Đá, -2 Kim loại**, **KHÔNG** một số tiền chung hay giá lý thuyết chưa làm tròn. Dùng lượng vật liệu thực thanh toán sau làm tròn theo giá bậc và Inspector (§§64–70,73,76–77). **Chỉ phát chữ sau đặt thành công có trả nguyên liệu**; không hiện như đã trả khi thao tác thất bại. Kiểu font/icon/màu/thời lượng chuyển động chưa chọn, xử lý khi code. Giữ §78: chọn HouseCell trong bảng một lần, đặt tiếp liên tục mà không chọn lại; **giá và thiếu vật liệu ô tiếp theo phải hiện trong bảng và gần preview**, cập nhật sau khi xây thành công. Luật kề/va chạm/vật liệu giữ nguyên. **Mọi số gameplay là mặc định chỉnh Inspector (§77)**. Câu sau lúc đó hỏi thiếu vật liệu khi đang đặt liên tục thì giữ mode hay tự thoát; §80 đã chọn giữ.


## DH. Thiếu vật liệu vẫn giữ chế độ đặt HouseCell và báo số thiếu (31/10/2026)

User chọn **“Giữ chế độ xây và báo thiếu nguyên liệu”**, không ghi chú (GDD v0.67 §80). Trong mode đặt HouseCell liên tục (§78), nếu **không đủ vật liệu** cho ô tiếp: **KHÔNG xây, KHÔNG trừ nguyên liệu, KHÔNG thoát/bỏ chọn mode HouseCell**; không phải vào bảng chọn lại sau thất bại. Phải tiếp tục hiển thị **giá theo bậc và số thiếu từng loại gỗ/đá/kim loại ở CẢ bảng xây lẫn cạnh preview**, theo §78. Chữ chi phí bay ghi lượng thực trừ (§79) **chỉ hiện sau khi đã đặt thành công và thanh toán**, không hiện khi thiếu. Luật giá/kề ô, làm tròn gần nhất lúc thanh toán đúng .5 về chẵn, hoàn tháo floor, hoàn map chưa trả theo giá Inspector hiện tại đều không đổi. Số cân bằng phải chỉnh trong Unity Inspector (§77), **không hỏi lặp**. Lúc Q80 chưa chốt phím tự thoát, xử lý vị trí không hợp lệ và có đủ nguyên liệu sau đó có tự đặt không; §§81–83 đã quyết. Lúc đó thiết kế còn tạm, Q111 về sau duyệt V1; không code.


## DI. Esc hủy mode đặt HouseCell liên tục (31/10/2026)

User chọn **“Nhấn Esc”**, ghi chú **“Không có”** (GDD v0.68 §81). Khi đang đặt HouseCell liên tục, nhấn **Esc** sẽ **tự nguyện hủy mode đặt**, quay lại điều khiển gameplay thường, **không xây ô/không trừ nguyên liệu**. Không tự gán thêm chuột phải để hủy, cũng **không** suy ra Esc mở Pause Menu trên toàn game. Nếu Pause/Menu cũng dùng Esc thì ưu tiên xử lý chưa được chọn lúc đó; **§84 sau chốt Esc đóng luôn bảng xây**. Giữ §78–80: chọn một lần đặt nhiều ô theo lượt, không đủ vật liệu giữ mode, giá/thiếu hiển thị cả hai nơi, khi thành công chữ nổi ghi lượng vật liệu trừ thực tế và giá ô sau cập nhật. Mọi thông số cân bằng chỉnh Inspector (§77), không hỏi lại. Câu sau tại Q81 về báo vị trí đặt không hợp lệ, §82 đã chọn đổi màu kèm lý do. HouseCell lúc đó còn tạm, Q111 sau đã duyệt V1.


## DJ. Đặt sai vị trí: vừa đổi màu preview vừa nêu lý do (31/10/2026)

User chọn **“Cả đổi màu và hiện lý do”** cho khi preview HouseCell nằm ở **vị trí không hợp lệ**, không ghi chú (GDD v0.69 §82). **PHẢI CÓ CẢ HAI:** (a) preview đổi màu báo không thể đặt, (b) hiện chữ ngắn mô tả **đúng lý do kiểm tra thất bại**, ví dụ vật cản, không chung cạnh với cụm đang nối. **Không** thay luật hợp lệ đã chốt: đất, vật cản, ô đã chiếm, kề bốn cạnh và cấu trúc; đặt sai **không tạo ô, không trừ vật liệu, không hiện chữ đã trả**. Chưa chốt màu cảnh báo cụ thể, animation hoặc thứ tự ưu tiên nhiều lỗi; §85 sau chọn hiện cả lỗi vị trí và thiếu vật liệu khi đồng thời. Giữ mode liên tục, giá/thiếu ở bảng và preview, thiếu nguyên liệu không thoát, chữ nổi chi phí thực sau đặt thành công, Esc hủy, luật giá/hoàn/Inspector. Câu kế lúc đó hỏi khi sau thất bại người chơi có đủ nguyên liệu thì tự xây không; §83 đã chọn bấm lại. Không code/test Unity ở mốc này; Q111 sau duyệt V1.


## DK. Khi có đủ nguyên liệu sau thất bại phải bấm đặt lại (31/10/2026)

User chọn **“Phải bấm đặt lại”**, không ghi chú (GDD v0.70 §83). Trong mode HouseCell liên tục, sau một lần không đủ vật liệu, Player nhận đủ đồ chỉ **cập nhật trạng thái đủ/thiếu**; **KHÔNG tự xây, không tự trừ tiền, không tái phát input đặt thất bại**. Player phải **chủ động nhấn đặt một lần nữa**, game kiểm lại tọa độ, luật hợp lệ, giá bậc và Inventory ở đúng thời điểm đó. Không phải chọn lại HouseCell trong bảng, mode vẫn tồn tại. Giữ §§78–82: hai nơi hiện giá/thiếu; chữ nổi số thực đã trừ chỉ khi thành công; vị trí sai vừa đổi màu vừa hiện lý do; Esc hủy. Số cân bằng Inspector chỉnh được (§77), không hỏi lặp. Lúc Q83 chưa chốt Esc sẽ đóng bảng hay chỉ hủy mode, §84 sau chọn đóng bảng. Chưa code, Q111 về sau phê duyệt V1.


## DL. Esc hủy mode đặt và đóng luôn bảng xây; mỗi click đặt tối đa một ô (31/10/2026)

User chọn **“Đóng bảng xây dựng luôn”** cho Q84 (GDD v0.71 §84), không ghi chú. Nhấn **Esc khi đang đặt HouseCell liên tục vừa HỦY chế độ đặt vừa ĐÓNG CẢ BẢNG XÂY**, trở về gameplay, không xây/trừ/undo ô đã đặt. Không tự suy ra chuột phải hủy hoặc can thiệp Pause Menu toàn game.
- User xác nhận rõ mô hình **ĐẶT LIÊN TỤC**: chọn HouseCell trong bảng **MỘT LẦN**, sau đó **mỗi cú click riêng đặt TỐI ĐA MỘT HouseCell hợp lệ và đủ nguyên liệu**; đặt xong giữ mode để di chuột/click tiếp, không phải chọn lại. **Giữ chuột KHÔNG tự sinh nhiều ô**, kéo chuột quét/drag-to-paint không được duyệt.
- Thiếu vật liệu không đặt/trừ, giữ mode và hiện thiếu riêng từng loại ở bảng và preview (§§78,80); đủ vật liệu trở lại vẫn phải click mới (§83). Vị trí sai đổi màu kèm lý do (§82); thành công hiện chữ chi phí thực từng loại bay nhẹ lên (§79). Giá cân bằng Inspector mặc định 8/4/2, +10%, 5 ô/bậc, hoàn 50% theo §77, không hỏi lại. Câu sau lúc đó hỏi đồng thời sai vị trí và thiếu vật liệu nên báo thế nào; §85 đã chọn cả hai.


## DM. Hiển thị đồng thời lỗi vị trí và thiếu nguyên liệu khi đặt HouseCell (31/10/2026)

User chọn **“Hiển thị cả hai lỗi”**, không ghi chú (GDD v0.72 §85). Nếu điểm đặt **vừa vi phạm vị trí/kề ô/vật cản VỪA không đủ vật liệu**, UI phải **HIỂN THỊ CẢ HAI NHÓM LỖI CÙNG LÚC**: (a) lý do vị trí sai, (b) số thiếu **từng loại gỗ/đá/kim loại**. Không ẩn một lỗi để ưu tiên lỗi kia. Preview sai đổi màu **VÀ hiện lý do** (§82), thông tin thiếu tiền ở **bảng xây và cạnh preview** (§§78,80). Khi sai/thiếu: **không đặt, không trừ, không hiện chữ nổi đã trả**. Giữ chọn một lần mỗi click tối đa một ô, giữ chuột không tự vẽ; thiếu tiền không thoát, đủ tiền phải click lại; Esc hủy mode và đóng bảng; khi thành công hiện chữ nổi số đã trừ. Luật giá/hoàn/Inspector không thay. Câu sau lúc đó hỏi chuyển qua các nhà A/B hay không; §86 về sau làm rõ không có nhãn/chọn nhà A/B. HouseCell lúc đó tạm, Q111 về sau đã phê duyệt V1.


## DN. Không có chọn nhà A/B; vấn đề bậc giá khi có nhiều cụm HouseCell (31/10/2026)

**[Q87 VỀ SAU ĐÃ GIẢI ĐÁP VÀ THAY THẾ ĐIỂM CHƯA RÕ]** Q87 chọn **đếm TẤT CẢ HouseCell trên toàn bản đồ** khi bật tăng giá xây trong Inspector, không đếm riêng cụm kề đang mở rộng. Bổ sung **công tắc Inspector BẬT/TẮT tăng chi phí xây**; OFF vẫn tốn recipe bậc 1, không miễn phí. Xem GDD §87 / Context §DO. **Không có bộ chọn nhà A/B**.
- Q86 user chọn nhãn **“Cho phép chuyển nhà tự do”** nhưng ghi chú ưu tiên hơn **“thật ra không chia nhà A hay nhà B đâu chỉ là các ô được xây dựng lên thoi.”** GDD v0.73 §86 xác nhận **không chọn/chuyển/đặt tên/khóa một nhà A hoặc nhà B**; game chỉ đặt từng **HouseCell**. Khi chọn HouseCell một lần, user click từng vị trí **hợp lệ**, không bị khóa vào một nhà đã chọn. **Không xóa bỏ** kiểm tra kề, mái/vách/cửa, trong/ngoài và các điều kiện đã chốt.
- **Tại Q86 có mâu thuẫn lịch sử**: §§62–77 dùng bậc giá theo số ô **của từng nhà**, không phải tổng map; ghi chú “không có nhà A/B” không tự giải quyết việc đếm theo cụm liên thông hay toàn map. Vì thế khi đó cần hỏi theo **cụm HouseCell liên thông** thay vì giả định có tên nhà; **Q87 sau đã chọn tổng map**, giải quyết mâu thuẫn. Mọi giá mặc định Inspector: 8/4/2, +10% lũy tiến, 5 ô/bậc, hoàn 50%, làm tròn như §§49–77. Giữ đặt 1 ô mỗi click, không giữ chuột tự sinh; thiếu nguyên liệu hiện lỗi và không thoát; vị trí sai đổi màu+giải thích, đồng thời hai lỗi thì hiện cả hai, Esc đóng bảng. Lúc đó HouseCell còn tạm trước Q111; chưa code.


## DO. Đếm giá bậc HouseCell toàn map, có công tắc tăng giá ở Inspector (31/10/2026)

**[Q88 VỀ SAU LÀM RÕ]** User **cho phép bắt đầu cụm HouseCell rời ở nơi khác** nếu vị trí hợp lệ, **mọi ô vẫn snap cùng một lưới XZ** để có thể nối thẳng cạnh về sau. Giải đáp câu hỏi Q88 lịch sử; xem GDD §88 / Context §DP. Đếm bậc giá toàn map và công tắc Inspector giữ nguyên.
- Q87 user chọn **“Tính tổng tất cả HouseCell trên bản đồ”**, ghi chú **“tôi muốn bổ sung tính năng bật tắt tăng tiền xây dựng ở inspector.”** Đây là công tắc gameplay mới, không chỉ thông số số liệu chỉnh được (GDD v0.74 §87).
- **QUY TẮC MỚI THAY THẾ §§62–77 VỀ PHẠM VI ĐẾM:** khi tính giá HouseCell tiếp theo, đếm **TỔNG SỐ HOUSECELL ĐANG TỒN TẠI TRÊN TOÀN MAP TRƯỚC LÚC ĐẶT**, cả các cụm liên thông và rời, các HouseCell có sẵn trên map và Player xây. Ô đã bị tháo không còn góp vào tổng. Không tạo nhãn/selector nhà A/B. Với số ô mỗi bậc **mặc định 5** và cho chỉnh Inspector: **0–5 ô có sẵn → bậc 1; 6–10 → bậc 2; 11–15 → bậc 3**, v.v. **Cụm nhà mới rời không tự được giá bậc 1** nếu map có nhiều ô ở nơi khác.
- **CÔNG TẮC BOOL TĂNG GIÁ XÂY TRONG INSPECTOR:** **ON** dùng bậc theo tổng ô toàn map và tỉ lệ tăng hiện tại; **OFF** mỗi ô vẫn tốn **recipe bậc 1 HIỆN HÀNH**, **không** miễn phí. **CHƯA CHỐT** mặc định công tắc bật hay tắt; không tự đặt. Đổi công tắc không định giá lại ô cũ hay hoàn vật liệu đã trả. Recipe bậc 1 mặc định 8 gỗ/4 đá/2 kim loại, tăng lũy tiến mặc định +10% khi bật; mọi số chỉnh được Inspector (§77). Thanh toán làm tròn gần nhất, đúng .5 về chẵn, không làm tròn bậc trung gian. Hoàn tháo ô Player trả vật liệu mặc định 50% dựa vào chi phí đã trả và floor từng nguyên liệu; ô có sẵn chưa trả dùng **recipe bậc 1 đang cấu hình lúc tháo**, không giá bậc cao. UI luôn hiện chi phí phải trả thực của ô sắp đặt, chữ nổi hiện số thực trừ.
- Giữ một click tối đa một HouseCell, giữ chuột không tự xây, thiếu vật liệu giữ chế độ+hiện thiếu, đủ trở lại cần click mới, preview sai đổi màu+chữ, sai vị trí và thiếu cùng lúc báo cả hai, Esc đóng mode và bảng. **Q88 lịch sử** đã được §DP giải quyết. Chưa code/test Unity, Q111 về sau duyệt HouseCell vào V1, không sửa main.


## DP. Được xây cụm HouseCell rời nhưng mọi ô dùng cùng lưới XZ (31/10/2026)

**[Q89 ĐÍNH CHÍNH VỀ SAU]** User nói game có **một mặt đất phẳng duy nhất, không có dốc/chênh cao**; câu về đặt trên dốc **không còn áp dụng**, xem GDD §89 / Context §DQ.
- Q88 user chọn **“Cho phép xây HouseCell tách rời”**, ghi chú **“nhưng vẫn theo lưới ô nhé đề khi nối lại thì các ô đó vẫn ngay hàng.”** (GDD v0.75 §88). Player có thể đặt **HouseCell đơn lẻ** tại một ô hợp lệ dù nơi khác trên map đã có HouseCell, bắt đầu cụm **KHÔNG LIÊN THÔNG**; không có nhà A/B selector. Tuy nhiên **TẤT CẢ ô HouseCell trên map phải bám cùng MỘT LƯỚI XZ TOÀN WORLD**: cùng hàng/cột và các cạnh theo 4 hướng, không cho mỗi cụm riêng gốc tọa độ/offset/rotation làm lệch khi nối. Lưới HouseCell **RIÊNG, KHÁC MapChunk**, kích thước ô/gốc lưới cụ thể chưa chốt. Các ô khi đã liên thông phải chung **TOÀN BỘ MỘT CẠNH**, không nối chéo góc.
- Luật cũ §22 “ô mới bắt buộc kề ô đang có” bị **thay thế CHỈ với ô đầu tiên của cụm rời**, các luật đất, vật cản, va chạm, mái/vách/cửa chính, indoor/outdoor, tháo hợp lệ, inventory vẫn giữ. Không hiểu luật tháo §39 thành mọi HouseCell **toàn map phải liên thông**; chỉ mỗi cụm cần hợp lệ khi thao tác. Chưa chốt cửa/mái khi nối hai cụm rời, các §90–93 sau làm rõ.
- Giữ giá đếm **tất cả HouseCell toàn map** và công tắc tăng chi phí ON/OFF (§87): ON dùng giá theo tổng ô trước xây; OFF vẫn giá bậc 1; mặc định 8/4/2, +10%/bậc, 5 ô/bậc, mọi số Inspector-editable; hoàn tháo mặc định 50% floor, xây làm tròn gần nhất đúng .5 về chẵn. Luật một ô/click, không giữ chuột tự xây, thiếu vật liệu vẫn giữ mode, cả lỗi vị trí và thiếu nguyên liệu, chữ nổi số đã trừ, Esc đóng bảng vẫn có. Tại Q88 HouseCell còn tạm, Q111 sau duyệt V1; chưa code.
- **Câu Q89 cũ hỏi xử lý dốc**, nhưng user đã bác giả định địa hình dốc; không hỏi lại.


## DQ. Địa hình gameplay chỉ là một mặt đất phẳng, không có dốc (31/10/2026)

**[Q90 VỀ SAU GIẢI ĐÁP]** Khi nối hai cụm trước đó rời nhau, **giữ cả hai cửa chính nếu cùng còn ở vách ngoài hợp lệ** (§90/Context §DR); câu hỏi lịch sử ở cuối §DQ không còn mở.
- User đính chính nguyên văn Q89: **“game tôi ko có dóc chỉ có 1 bề mặt bằng nhau”**. GDD v0.76 §89 và bảng tổng quan §1: thế giới gameplay có **MỘT MẶT ĐẤT BẰNG PHẲNG CÙNG CAO ĐỘ**, không có dốc địa hình hoặc chênh cao địa hình. Câu hỏi cho HouseCell trên dốc hay sàn nâng đỡ **ĐÃ HỦY vì KHÔNG ÁP DỤNG**, không tự tạo dốc, nền nâng, cọc chống, tolerance góc hoặc cơ chế san đất; không hỏi lại khi user chưa đổi chủ ý.
- Điều này chỉ nói về địa hình, **không xóa trục Y** cho Player, Camera và object. Giữ lưới HouseCell XZ chung cho cụm rời/nối, kề bốn cạnh, không selector nhà A/B, giá bậc đếm toàn map và Inspector ON/OFF, mặc định 8/4/2, +10% lũy tiến/5 ô toàn map, OFF dùng giá bậc 1, hoàn 50% floor, xây nearest half-even, mọi số balance chỉnh Inspector, toàn bộ UI/đặt liên tục §§78–85. Lúc Q89 HouseCell còn đề xuất, Q111 sau đã duyệt V1; chưa code/main.


## DR. Khi nối hai cụm HouseCell giữ cả hai cửa chính còn hợp lệ (31/10/2026)

**[Q91 VỀ SAU ĐÃ CHỌN]** Khi Player vào ô bất kỳ của cụm liên thông sau khi nối, ẩn mái của **toàn cụm liên thông**; nhóm còn rời giữ mái, xem GDD §91 / Context §DS. Câu Q91 lịch sử được giải đáp.
- User chọn **“Giữ cả hai cửa chính”**, ghi chú **“Không có”** (GDD v0.77 §90). Khi dùng HouseCell nối hai cụm vốn rời nhau, **GIỮ CẢ HAI CỬA CHÍNH SẴN CÓ** nếu cả hai còn gắn ở **vách biên ngoài hợp lệ**, làm hai lối vào riêng. **Không** xóa tự động một cửa, không ép chỉ một cửa, không tạo nhà A/B selector. Luật tối thiểu một cửa chính vẫn có, **không cấm nhiều cửa ngoài hợp lệ**.
- **Ngoại lệ cần xét:** nếu nối làm vách có cửa thành vách chung phải ẩn, **không** để cửa lơ lửng; áp dụng luật mất vách chung (§23), cửa tự dời thẳng ra ngoài theo hướng hiện hữu khi mở rộng (§25), thu hồi đồ gắn vách bị ẩn (§48). Tại Q90, cửa không giữ/dời được thì chưa chốt tự xóa hay chặn, §§92–94 sau đã quyết. Giữ lưới XZ chung, cụm tách rời nối được, địa hình phẳng, đếm giá toàn map & công tắc, mọi số mặc định Inspector như §§77,87–89, giá 8/4/2 +10%/5 ô, hoàn 50%, làm tròn trả half-even/hoàn floor. Các quy tắc một click/ô, thiếu giữ mode và hiện thiếu, vị trí sai đổi màu + giải thích, đồng thời hai lỗi hiện cả hai, chữ chi phí thực, Esc đóng bảng giữ nguyên. Q111 sau duyệt V1, chưa code.


## DS. Ẩn mái tất cả HouseCell thuộc cụm liên thông vừa nối (31/10/2026)

**[Q92 VỀ SAU ĐÃ GIẢI ĐÁP]** Khi nối cụm làm cửa chính không thể dời hợp lệ thì chỉ được phép mất cửa đó **NẾU vẫn còn một cửa chính hợp lệ ở vách ngoài**; nếu không, chặn đặt HouseCell, không trừ hay đổi World. Cửa ngoài hợp lệ khác giữ nguyên (§92 / Context §DT).
- User chọn **“Ẩn toàn bộ mái của cụm đã nối”**, ghi chú **“Không có”** (GDD v0.78 §91). Khi kết nối hai hoặc nhiều cụm HouseCell rời thành **MỘT CỤM LIÊN THÔNG**, Player đứng trên **bất kỳ HouseCell nào** trong cụm sẽ **ẨN TẤT CẢ MÁI** của cả cụm, không chỉ mái nhóm từng tách rời mà Player đang ở. Các cụm HouseCell khác **CHƯA NỐI** vẫn giữ mái hiển thị. Khi ra khỏi cụm đã nối (Player không trên HouseCell thuộc cụm), mái trở lại. **Chỉ ẩn hình mái, không bỏ collider/chống thời tiết**, không thay quy tắc sân trong ngoài trời. Lưới XZ, cửa, giá, UI và mọi điều kiện khác vẫn giữ. Câu kế lúc đó về cửa chính không dời được khi nối, §92 sau đã quyết. Chưa code/test; Q111 sau duyệt V1.


## DT. Khi nối cụm HouseCell có thể bỏ cửa không dời được nếu còn cửa ngoài hợp lệ (31/10/2026)

**[Q93 VỀ SAU ĐÃ GIẢI ĐÁP]** User chọn đặt hợp lệ bằng một click, tự xóa cửa không dời được, **không hộp thoại xác nhận hoặc thông báo riêng về cửa bị bỏ**, tiếp tục feedback giá và lỗi thường; xem GDD §93 / Context §DU.
- Q92 user chọn **“Cho nối và bỏ cửa không thể di chuyển”**, ghi chú **“Không có”** (GDD v0.79 §92, thời điểm đó HouseCell còn tạm). Khi xây HouseCell nối hai cụm khiến vách có cửa chính trở thành vách chung phải bị bỏ (§23), **TRƯỚC HẾT giữ mọi cửa chính hợp lệ ở vách ngoài (§90) hoặc dời cửa bị ảnh hưởng thẳng ra biên theo §25**. Nếu dời không có vị trí ngoài hợp lệ, **CHO PHÉP NỐI VÀ CHỈ BỎ CỬA KHÔNG DỜI ĐƯỢC, VỚI ĐIỀU KIỆN cụm sau nối còn ÍT NHẤT MỘT cửa chính khác hợp lệ ngoài biên**. Không ép hai cửa còn hợp lệ chỉ còn một. Nếu sẽ mất **cửa chính hợp lệ cuối cùng**, **CHẶN ĐẶT Ô NỐI**, không tạo HouseCell, không trừ vật liệu, không đổi vách/cửa; preview báo vị trí sai (§82), nếu thiếu nguyên liệu thì báo cả hai (§85), giữ mode đặt (§80).
- Đồ gắn vách mất do nối cụm tự thu Inventory, dư rơi đất (§48). **Tại Q92 chưa quyết** riêng xử lý item của module cửa bị bỏ, **Q94 về sau chọn cửa trả về túi/đồ tràn rơi đất**. Giữ mái khi Player vào cụm nối thì ẩn **mọi mái của cụm liên thông**, ra ngoài hiện lại, cụm rời khác không đổi (§91); lưới XZ chung có cụm rời (§88), mặt đất bằng (§89), không nhãn nhà A/B (§86), bậc chi phí theo tổng ô toàn map và Inspector bật/tắt (§87). Mặc định bậc 1 **8 gỗ/4 đá/2 kim loại**, khoảng **5 ô/bậc**, lũy tiến **10%** khi bật, hoàn tháo **50% floor**, thanh toán làm tròn gần nhất đúng .5 về chẵn; tất cả số chỉnh Inspector (§77). Giữ mỗi click tối đa 1 ô, không giữ chuột tự đặt, giá/thiếu ở bảng và preview, lỗi vị trí đổi màu+chữ, hai lỗi hiện cả hai, chữ nổi chi phí thực khi thành công, Esc đóng bảng (§§78–85). Lúc này chưa code; Q111 sau duyệt V1.


## DU. Nối cụm hợp lệ tự bỏ cửa không dời được, không thông báo thêm (31/10/2026)

**[Q94 VỀ SAU GIẢI ĐÁP]** User đáp **“cửa về túi đề”** nghĩa là module cửa bị bỏ **tự trở về Inventory dưới dạng item cửa**, đầy túi thì rơi pickup, không mất (§94/Context §DV); luật không có thông báo riêng vẫn giữ.
- Q93 user chọn **“Tự xây không cần thông báo thêm”**, ghi chú **“Không có”** (GDD v0.80 §93). Một click đặt HouseCell nối hai cụm **NẾU hợp lệ** thì **XÂY NGAY VÀ TỰ XÓA CỬA CHÍNH KHÔNG DỜI ĐƯỢC**, **KHÔNG hỏi xác nhận, KHÔNG hiện toast/thông báo riêng việc bỏ cửa**. **Chỉ áp dụng nếu SAU NỐI còn ít nhất một cửa chính khác hợp lệ ngoài biên** (§92); giữ cửa ngoài nào vẫn hợp lệ, thử dời cửa theo §25, nếu mất cửa cuối phải **CHẶN XÂY**. “Không thông báo thêm” **KHÔNG xóa phản hồi bình thường**: trừ vật liệu thành công có chữ bay lên (§79), giá/thiếu ở bảng/preview (§78), vị trí sai đổi màu+lý do (§82), cùng lúc sai/thiếu hiện cả hai (§85), thất bại không trừ. Không giữ chuột tự xây, một click một ô, thiếu vật liệu giữ mode, đủ lại cần click mới, Esc đóng bảng (§§80–84). Đồ gắn vách bị ẩn tự thu theo §48. Cửa bị bỏ cũng được hoàn thành item như Q94 sau đó, không tạo khoản hoàn nguyên liệu HouseCell riêng.
- Luật giá đếm toàn map/công tắc (§87), mặc định 8/4/2, 5 ô/bậc, +10%, hoàn 50% floor, thanh toán half-even, Inspector chỉnh số (§77), lưới chung XZ, đất bằng, không nhà A/B, mái cụm nối ẩn khi Player trong nhà vẫn giữ. Q111 về sau duyệt V1, chưa code/test; không main/roadmap.


## DV. Thu module cửa chính không dời được về Inventory khi nối cụm (31/10/2026)

**[Q95 VỀ SAU ĐÃ CHỌN]** Lắp lại item cửa đã thu lên vách ngoài hợp lệ **chỉ tiêu hao item cửa có sẵn trong túi, không tốn thêm nguyên liệu**, xem GDD §95 / Context §DW.
- Q94 user nói trực tiếp **“cửa về túi đề”**, trong ngữ cảnh chọn **cửa chính bị bỏ khi nối cụm được hoàn thành item trong INVENTORY** (GDD v0.81 §94). Khi nối hai cụm, ưu tiên giữ các cửa ngoài hợp lệ, thử dời cửa bị che theo §§23,25,90. Chỉ khi không thể dời **và** còn ít nhất một cửa chính ngoài hợp lệ khác, cho xây và tự bỏ cửa đó (§92). **MODULE/PREFAB CỬA BỊ BỎ PHẢI THÀNH ITEM CỬA TRẢ VỀ TÚI**; túi đầy thì **DROP trên đất hợp lệ** để nhặt sau (§§47–60), **không hủy item, không chặn xây vì túi đầy**. Đồ khác gắn vách mất vẫn thu theo §48. Không hoàn thêm gỗ/đá/kim loại HouseCell, không thu phí trả cửa.
- Theo §93, không hộp xác nhận/toast riêng về mất cửa khi nối, vẫn phản hồi giá xây/đặt sai/thừa thiếu như §§78–85. Nếu bỏ cửa làm **không còn cửa chính hợp lệ**, chặn đặt và không tạo item hoặc biến đổi World. **Tại Q94 chưa chốt** phí để lắp lại item cửa, Q95 sau đã chọn miễn phí nguyên liệu thêm. Luật tổng ô map/giá, lưới XZ, phẳng, mái và các mức Inspector giữ. Q111 sau duyệt V1, chưa code.


## DW. Lắp lại cửa chính đã thu chỉ tốn item cửa, không tốn thêm vật liệu (31/10/2026)

**[Q96 VỀ SAU ĐÃ GIẢI ĐÁP]** Cho phép Player **tháo thủ công cửa chính đang lắp** và thu item về túi nếu sau đó **cùng cụm HouseCell liên thông** còn cửa chính hợp lệ khác. Túi đầy thì rơi đất. Xem GDD §96 / Context §DX; trạng thái lối đi còn mở lúc đó, §97 sau chọn lối trống.
- Q95 user chọn **“Chỉ dùng cửa trong túi, không tốn nguyên liệu thêm”** (GDD v0.82 §95). Khi có **item CỬA CHÍNH đã thu hồi** (§94), Player có thể dùng để lắp lên **vách HouseCell NGOÀI BIÊN hợp lệ** theo luật thay module (§24). **LẮP HỢP LỆ CHỈ TIÊU HAO ITEM CỬA**, **KHÔNG TRỪ THÊM GỖ/ĐÁ/KIM LOẠI hay phí nguyên liệu lắp đặt khác**. Nếu vị trí không hợp lệ hoặc không có item, không đổi vách/cửa và không trừ item. **Không đồng nghĩa xây ô HouseCell miễn phí**, cũng **không** chốt giá/công thức **chế tạo một cửa mới hoàn toàn**. Inventory và stack giữ luật cũ.
- Giữ: cửa mất khi nối hợp lệ trả về túi, dư rơi đất (§94), không thông báo thêm khi tự xóa (§93), chỉ cho bỏ nếu vẫn có cửa chính ngoài hợp lệ (§92), giữ nhiều cửa hợp lệ (§90); lưới XZ chung, cụm rời, phẳng, không nhà A/B, ẩn mái toàn cụm khi Player trong, giá toàn map ON/OFF và quy tắc UI/Inspector §§77–89. Lúc Q95 HouseCell còn tạm, Q111 sau duyệt V1; không code.


## DX. Cho tháo cửa chính thủ công nếu cụm vẫn còn cửa hợp lệ khác (31/10/2026)

**[Q97 VỀ SAU GIẢI ĐÁP]** Tháo thủ công cửa chính để lại **LỐI ĐI TRỐNG, không tự hồi vách kín**. Cửa tháo thành item trong Inventory; lối trống **không được tính là cửa chính hợp lệ**, xem §97/Context §DY.
- Q96 user chọn **“Cho phép tháo cửa thủ công”**, ghi chú **“Không có”** (GDD v0.83 §96): Player **có thể cố ý tháo MODULE CỬA CHÍNH đang đặt ở vách ngoài hợp lệ và thu item về Inventory**, **CHỈ KHI** trong **CHÍNH CỤM HOUSECELL LIÊN THÔNG sau tháo** vẫn có **ít nhất một cửa chính ngoài biên hợp lệ khác**. Không được tháo cửa chính cuối; nếu vi phạm thì chặn không đổi World/không sinh item. Cửa ở **cụm rời khác** không được tính là thay thế.
- Đây **KHÔNG** phải tháo cả HouseCell: không xóa ô, không đổi tổng ô tính bậc chi phí, không hoàn nguyên liệu xây nhà, không nhầm với phá ô (§§39,42–45). Túi đầy thì item cửa rơi pickup trên đất hợp lệ theo §§47–60,94, không chặn thao tác. Lắp lại item cửa chỉ tốn item, không thêm phí nguyên liệu (§95) nếu vị trí vách ngoài hợp lệ. Luật cửa tự dời/bỏ điều kiện khi nối cụm vẫn giữ (§§25,90,92–94). **Không hộp/toast khi cửa tự bỏ ở nối cụm (§93) không tự quy định UX cho việc THÁO THỦ CÔNG**. Tại Q96 chưa chốt vách/lối đi sau tháo, Q97 sau chọn lối trống. Giá xây toàn map và Inspector như §87 giữ. Lúc đó chưa code, Q111 sau duyệt V1.


## DY. Tháo cửa chính thủ công để lại lối đi trống, không tự tạo vách kín (31/10/2026)

**[Q98 VỀ SAU ĐÃ GIẢI ĐÁP]** Player được phép **chủ động lắp vách kín để bịt lối trống này**, đây là **THAO TÁC SỬA RIÊNG**, không xảy ra tự động khi tháo cửa (§98/Context §DZ).
- Q97 user chọn **“Giữ lối đi trống”**. Khi Player cố ý tháo một module cửa chính hợp lệ (§96), **vị trí trên vách ngoài trở thành LỐI ĐI TRỐNG**, **không có cánh cửa**, và **không tự sinh prefab vách kín**. Module cửa được thu item trong túi, dư rơi đất. Lối trống **KHÔNG tính là cửa chính hợp lệ**; chỉ được tháo khi cùng cụm còn cửa chính ngoài hợp lệ khác. Không sửa quy tắc vách chung biến mất khi nối hai cụm.
- Q97 chỉ chọn trạng thái sau tháo, **không quyết** lắp vách kín có được hay không; §98 đã chốt được lắp bằng thao tác riêng. Không tự tạo lỗ có cửa, vách kín hay tốn phí ngoài thao tác đã chọn. GDD §97, lúc đó thiết kế tạm trước Q111, không code.

## DZ. Player can deliberately seal an empty exterior doorway with a solid wall using a separate edit action (2026-10-31)

**[Q99 ANSWERED — supersedes historical undecided cost question below]** The user chose **"Tốn nguyên liệu xây vách"**: the Player-initiated action to seal an empty exterior doorway with a solid wall now **REQUIRES SPENDING CONSTRUCTION MATERIALS**, not a free module exchange. Exact recipe and payment mechanism remain undecided. See GDD §99 / Context §EA.

For GDD Q98 user selected **"Cho phép chủ động xây lại vách kín"**, note **"Không có"**. Record as **tentative GDD v0.85 §98**: after Player MANUALLY removes a valid main door (§96), its item returns to Player Inventory (overflow dropped) and the passage REMAINS OPEN at that moment (§97). In a distinct **PLAYER-INITIATED WALL-EDIT action**, the Player MAY **replace that empty passage on an otherwise valid exterior HouseCell boundary with a SOLID WALL**, sealing the opening. This is NOT automatically done when removing the door and does NOT consume the removed door item, re-install a door, add/delete a HouseCell or refund HouseCell construction material. The exact resource cost or recipe for sealing with a solid wall is **NOT YET DECIDED** (Q99); do not infer either free installation or paid materials. Invalid replacement should not change world state or consume materials. Do not place an exterior wall in an edge which has become a hidden internal shared edge between HouseCells (§23). The empty doorway is NOT counted as a valid main door: removing the main door was permitted only if another valid exterior main door remained in the SAME currently connected HouseCell group (§§24,96). Other valid main doors survive (§90). Distinguish from automatic main-door relocation, conditional removal and inventory return when connecting two groups (§§25,92–94), with no extra confirmation/toast for that automatic merge removal (§93). Reinstalling an item door on a valid exterior wall consumes ONLY that door item and no added installation materials (§95). Preserve roof visibility as the entire connected group's roofs hidden while inside any cell, restored outside (§91), a single global XZ HouseCell grid allowing disconnected builds (§88), entirely flat ground (§89), no House A/B selector (§86). HouseCell building cost tiers use the TOTAL of ALL existing HouseCells on the map before the click, with an Inspector ON/OFF price-escalation toggle (§87): ON defaults 5 HouseCells per tier and +10% compounded, OFF still pays the tier-one default recipe 8 wood/4 stone/2 metal; all numeric balance defaults Inspector-adjustable (§77), not to be asked repeatedly. Preserve nearest-integer payment rounding with x.5 ties-to-even, 50% default demolition refund floored per type and existing successful-build/failed-preview/one-cell-per-click/Esc UX (§§78–85). This is a TENTATIVE GDD concept, NOT V1-approved and NOT implemented/tested in Unity.

**NEXT SINGLE OPEN GAMEPLAY QUESTION Q99:** Should manually replacing an empty exterior doorway with a solid wall (a separate §98 wall-edit action) (1) **cost no additional resources**, (2) **consume resources to build the solid wall**, or (3) Other/Undecided? Specific recipe intentionally unchosen. Do not conflate with HouseCell construction tiers or ask Inspector tuning again. Update ONLY GDD + Project Context on `ai-context`; never `main`, gameplay/scripts/prefabs/assets or roadmap.


## EA. Rebuilding a solid wall in an empty doorway requires construction materials (2026-10-31)

**[Q100 ANSWERED — supersedes old next question below]** User chose **CRAFT A SOLID-WALL ITEM FIRST**, then install that item from Inventory to seal a valid empty doorway. Materials are paid in the crafting step (§99); on installation consume the item and DO NOT re-charge raw materials. Material recipe and broader item placement scope remain undecided. See GDD §100 and Context §EB.

The user selected GDD Q99 **"Tốn nguyên liệu xây vách"**, note **"Không có"**. Record as **tentative GDD v0.86 §99**: after manually removing a valid main door (§96), the recovered DOOR ITEM goes into Player Inventory (full bag => world drop) and its former HouseCell exterior-wall opening **REMAINS OPEN** (§97). Player may subsequently **CHOOSE A SEPARATE WALL-EDIT ACTION** to turn that empty opening into a **SOLID WALL** (§98), and this action **MUST COST CONSTRUCTION MATERIALS**, **NOT FREE** (§99). Do NOT infer the cost types, quantities, crafting recipe or payment mechanism (direct inventory deduction vs pre-crafted solid-wall item): those remain open and all numeric balancing defaults, once established, are Inspector-adjustable (§77). Invalid or unaffordable edit does not change the world or consume materials. The wall edit does NOT consume the returned door item, automatically reinstall a door, add/remove a HouseCell or alter the all-map HouseCell tier counter. Reinstallation of a recovered door item on a valid exterior wall consumes ONLY the item, no extra installation material (§95), as a distinct action. The empty opening does NOT count as a valid main door, so manual door removal requires at least one OTHER valid exterior main door in that SAME connected HouseCell cluster (§§24,96–97); other valid doors remain (§90). Shared internal walls still disappear when HouseCells connect (§23); conditional door relocation and automatic recovery (§§25,92–94) plus no extra toast on automatic merge (§93) remain. Roof of the whole currently connected HouseCell cluster hides whenever Player occupies any member cell, returns outside (§91). Independent HouseCell clusters share ONE global XZ grid (§88) on a SINGLE FLAT LEVEL ground (§89), with no house A/B selector (§86). NEW HouseCell build pricing is independent: tier based on ALL existing HouseCells across the map BEFORE each click, with Inspector price-escalation ON/OFF (§87); ON default 5 cells/tier and +10% compounded, OFF still charges the current Inspector tier-one recipe default 8 wood/4 stone/2 metal. All numeric gameplay balance settings editable in Inspector (§77), do not ask again. Continue HouseCell build rounding nearest ties-to-even upon payment, demolition refund default 50% floor, active single-cell-per-click placement, never hold-to-auto-build, shortage/presentation of simultaneous invalid+insufficient feedback, successful-only actual deducted cost rising text and Esc leaving mode/closing panel (§§78–85). HouseCell remains TENTATIVE, NOT V1 approved, NOT implemented/tested in Unity.

**NEXT SINGLE OPEN GAMEPLAY QUESTION Q100:** For material-costly rebuilding of a solid wall into an empty exterior opening, should the action **DEDUCT MATERIALS DIRECTLY FROM PLAYER INVENTORY at successful wall placement**, or should Player **CRAFT A SOLID-WALL ITEM FIRST and then install that item**? Do not presuppose material recipe. Include Undecided, Other and optional notes. Edit ONLY GDD + Project Context on `ai-context`, never main/gameplay/scripts/prefabs/assets/roadmap.


## EB. Chế tạo item vách kín trước khi lắp vào ô cạnh ngoài HouseCell đang trống (31/10/2026)

**[LỊCH SỬ Q101 — CHƯA PHẢI MỘT LỰA CHỌN THIẾT KẾ]** Người dùng chọn “Khác” nhưng ghi **“tôi chưa rõ câu hỏi”**; không được coi đó là lựa chọn phạm vi đặt item. Q101 cần được giải thích; **đính chính kiến trúc tại §ED/ GDD §101 về sau thay thế giả định A/B cũ**.

**[Q100 ĐÃ CHỌN — GDD v0.87 §100]** Người dùng chọn **“Chế tạo item vách trước”**, ghi chú **“Không có”**. Sau khi người chơi chủ động tháo vách-cửa chính tạo một ô cạnh NGOÀI đang TRỐNG (§§96–98), muốn lắp vách kín phải **tốn nguyên liệu chế tạo item vách kín vào Inventory TRƯỚC** (§99), sau đó dùng **item đã chế tạo** để lắp tại ô cạnh ngoài hợp lệ. Khi lắp thành công chỉ **tiêu hao item vách kín**, không tính thêm gỗ/đá/kim loại và không tự sinh vách miễn phí. Thao tác thất bại hoặc thiếu item phải giữ nguyên thế giới và Inventory. **[CHƯA CHỐT]** Recipe riêng của vách kín, lượng nguyên liệu, trạm/UI chế tạo, xử lý tràn khi craft. **KHÔNG** tự gán recipe HouseCell bậc 1 cho item vách. Việc craft/lắp vách không tạo hoặc xóa HouseCell, không đổi bậc giá HouseCell.

Phân biệt rõ **tháo vách-cửa chính thủ công** (§96: phải còn một cửa chính hợp lệ khác trên biên ngoài **CÙNG CỤM HouseCell liên thông**, item vách-cửa trả Inventory hoặc rơi đất nếu đầy), **lối đi thực sự trống ngay sau tháo** (§97), **hành động riêng của Player lắp vách kín** (§98), và **trả nguyên liệu thông qua chế tạo item trước** (§100). Item cửa đã thu hồi không tự bị tiêu hao khi lấp chỗ trống bằng vách kín; lắp lại item cửa tại ô cạnh ngoài hợp lệ chỉ dùng item đó, không trừ nguyên liệu thô (§95). Vách chung giữa các HouseCell liên thông phải ẩn (§23), quy tắc nối cụm/dời cửa/ẩn mái §§25,90–94 giữ nguyên.

Giữ **một lưới XZ toàn thế giới** cho cả các cụm HouseCell rời (§88), một mặt phẳng địa hình (§89), không có chọn “nhà A/B” (§86), giá xây **HouseCell MỚI tính theo tổng HouseCell toàn bản đồ trước mỗi lần xây**, có công tắc tăng giá ON/OFF ở Inspector (§87). Recipe bậc 1 mặc định **8 gỗ/4 đá/2 kim loại**, mỗi **5 ô** tăng một bậc, tăng **10% lũy tiến** khi ON; OFF vẫn trả giá bậc 1. Mọi con số cân bằng đều chỉnh được trong Inspector (§77), không hỏi lại. Khi trả vật liệu xây làm tròn gần nhất, trường hợp đúng **0,5 làm tròn số chẵn**; hoàn tháo mặc định **50%, làm tròn xuống**. Mỗi lần bấm chuột riêng chỉ xây tối đa một ô, giữ chuột không tự xây hàng loạt; thiếu nguyên liệu/lỗi vị trí hiển thị cùng lúc, chế độ xây vẫn hoạt động sau thất bại, text bay chỉ khi xây thành công, Esc thoát chế độ và đóng bảng (§§78–85).

**GHI CHÚ LỊCH SỬ:** Ở thời điểm Q100–101, HouseCell còn là ý tưởng chưa duyệt V1 và chưa có chứng cứ code/test. **Q111 VỀ SAU ĐÃ DUYỆT HouseCell thuộc V1**, nhưng không chứng minh triển khai Unity. Chỉ cập nhật tài liệu được cho phép trên `ai-context`, không sửa `main`/gameplay/roadmap.

**[CÂU HỎI Q101 CŨ]** Ban đầu AI hỏi item vách kín được phép lắp tại **mọi ô cạnh ngoài hợp lệ đang cần vách** hay **chỉ ở lối đi trống sau tháo cửa chính**; có Chưa quyết định/Khác/ghi chú. **Cách phân biệt hai loại lối trống này đã bị đính chính tại §ED**, không hỏi lại theo khung cũ.

## EC. Q101: người dùng yêu cầu giải thích; giả định A/B cũ về lối trống bị đính chính (31/10/2026)

**[ĐÍNH CHÍNH VỀ SAU THAY THẾ PHƯƠNG ÁN A/B CŨ — XEM GDD §101 / CONTEXT §ED]** Người dùng giải thích mô hình thật: **mỗi HouseCell có BỐN vị trí cạnh/vách prefab**, mỗi vách có cửa là **MỘT prefab vách-cửa nguyên khối**; tháo prefab này thì **cả vị trí cạnh trống hoàn toàn**. Chỉ có vách tại các cạnh **ngoài cùng** của cụm nhà, **không được ngăn vách trong nhà hoặc trên cạnh chung**. Vì vậy giả định AI nêu về loại “lối mở B” tách biệt là không đúng; không hỏi lại.

**Phản hồi Q101:** Người dùng chọn UI **“Khác / Ý tưởng riêng”** và ghi **“tôi chưa rõ câu hỏi”**. Đây là **cần giải thích**, không phải chấp thuận đặt vách kín mọi nơi, chỉ đặt ở lối cửa cũ hoặc một phương án tự do mới. Tại thời điểm đó Q101 **CHƯA GIẢI QUYẾT** và cần hỏi lại bằng ví dụ, chưa chuyển Q102. AI từng thử diễn giải: **A** = vị trí cạnh ngoài trống sau Player tháo cửa chính; **B** = một vị trí mở hợp lệ khác ở cạnh ngoài không phải do tháo cửa chính. Hỏi có dùng cùng item vách kín cho cả A+B hay chỉ A; thêm Chưa quyết định/Khác/ghi chú. **B chỉ là ví dụ giải thích, không chấp thuận công cụ tạo lối mở mới**, không cho vách trên cạnh chung (§23). **Đính chính thật của người dùng sau đó tại §ED đã hủy khung A/B**.

Bảo toàn: tháo vách-cửa chính thủ công chỉ khi cụm liên thông còn cửa chính hợp lệ khác; item trả Inventory hoặc rơi đất nếu đầy (§96); tháo xong vị trí cạnh trống (§97); Player chủ động lắp vách kín riêng (§98) bằng **item vách kín chế tạo trước** từ nguyên liệu (§§99–100), khi lắp hợp lệ không trừ nguyên liệu lần hai. Lắp lại item vách-cửa đã thu hồi chỉ tốn item đó (§95). Khi nối cụm, cửa còn hợp lệ thì giữ (§90), cửa không hợp lệ thì thử dời (§25), chỉ thu hồi nếu còn cửa chính hợp lệ khác (§§92–94), thu hồi tự động không hiện thông báo thêm (§93). Khi Player đứng trong cụm, ẩn mái **toàn cụm liên thông** (§91). Một lưới XZ cho các cụm rời (§88), mặt đất phẳng (§89), không chọn nhà A/B (§86). Giá xây ô mới dựa trên **tổng HouseCell cả bản đồ** trước click, Inspector bật/tắt tăng giá (§87); bậc đầu mặc định 8 gỗ/4 đá/2 kim loại, mỗi 5 ô một bậc và +10% lũy tiến khi ON, OFF vẫn giá bậc đầu. Toàn bộ số chỉnh Inspector (§77). Thanh toán làm tròn gần nhất và 0,5 về số chẵn, tháo hoàn 50% làm tròn xuống, một ô cho mỗi click, không giữ chuột xây liên tục; hiện đồng thời lỗi vật tư/vị trí, text tiền chỉ khi thành công, Esc đóng bảng (§§78–85). Recipe item vách, UI crafting và tràn Inventory lúc chế tạo chưa chốt.

**Trạng thái tại thời điểm Q101:** HouseCell vẫn là ý tưởng GDD chưa duyệt V1/chưa triển khai. **Sau Q111 đã duyệt V1**, vẫn chưa chứng minh code/test. Chỉ sửa tài liệu `ai-context`, không sửa code/roadmap.

## ED. Bốn vị trí vách prefab đầy đủ cho mỗi HouseCell; chỉ vách biên ngoài (31/10/2026)

Người dùng **đính chính trực tiếp** việc AI hiểu sai câu Q101: *“1 ô có 4 vách thì 4 vách đó mỗi vách là 1 prefab tính cả cửa và vách nếu đó là cửa khi tháo ra thì vách đó trống ... vách chỉ gắn trong nhà thoi và chỉ có thể dùng cho các vách ngoài cùng ngôi nhà không thể chia vách trông nhà”*. Xem **GDD v0.89 §101**. Một HouseCell có **BỐN SLOT CẠNH** trên lưới XZ chung; mỗi slot hợp lệ có thể chứa **MỘT prefab vách/module HOÀN CHỈNH**. Vách-cửa là **MỘT prefab gồm cả vách và cửa**, không phải cánh cửa tháo rời trong một khung vách cố định.

Khi Player tháo vách-cửa chính hợp lệ (§96), thu hồi **toàn bộ item vách-cửa** vào Inventory (đầy thì rơi đất); **CẢ SLOT BIÊN NGOÀI TRỐNG** (§97), không tự giữ khung bao, không tự lắp vách kín. Slot trống không phải cửa chính; cấm tháo cửa chính cuối của cụm liên thông (§§24,96). **CHỈ gắn prefab vách ở các vị trí biên NGOÀI CÙNG HỢP LỆ của cụm HouseCell**; cạnh chung và cạnh trong giữa các HouseCell không có vách hiển thị (§23). **KHÔNG có vách ngăn nội thất do Player xây**, không có vách đứng tự do ngoài lưới cạnh HouseCell. Người dùng phủ nhận giả định của AI về hai loại “lối mở” độc lập; đối tượng thật là slot vách biên ngoài, không phải kiểu opening mới.

Muốn lắp vách kín vào **slot cạnh ngoài đang trống và hợp lệ**, phải chế tạo item vách kín bằng nguyên liệu TRƯỚC (§§99–100), khi lắp chỉ trừ **item Inventory**, không thu nguyên liệu thô thêm (§98). Item vách-cửa tháo ra lắp lại trên cạnh ngoài hợp lệ không thu thêm vật tư (§95). Recipe, UI crafting và stack item chi tiết chưa chốt.

Giữ quy tắc giữ cửa ngoài hợp lệ/di dời cửa/thu hồi cửa có điều kiện, không hiện toast khi tự dời/thu cửa do nối cụm (§§90–94), và thu hồi đồ gắn trên vách theo §48; **prefab vách được tháo khác với các đồ gắn trên chính vách đó**. Mái **toàn bộ cụm liên thông** ẩn khi Player đứng trong một ô thuộc cụm (§91). Một lưới XZ thế giới cho các cụm rời (§88), một mặt phẳng đất (§89), không chọn nhà A/B (§86). Giá ô HouseCell mới theo tổng số ô **TOÀN BẢN ĐỒ** trước mỗi lần xây; Inspector bật/tắt tăng giá (§87). Bậc đầu 8 gỗ/4 đá/2 kim loại, mỗi 5 ô một bậc, tăng 10% lũy tiến nếu ON; OFF vẫn giá bậc đầu; mọi số chỉnh Inspector (§77). Làm tròn giá gần nhất, 0,5 về số chẵn; hoàn tháo mặc định 50% làm tròn xuống; mỗi click đặt tối đa một ô, không giữ chuột auto-build, lỗi vật tư và vị trí hiển thị cùng lúc, text chi phí chỉ hiện khi thành công, Esc thoát và đóng bảng (§§78–85).

**Trạng thái tại thời điểm ghi Q101:** Ý tưởng HouseCell chưa duyệt V1 và chưa triển khai/test Unity; **Q111 về sau đã duyệt scope V1**. Chỉ sửa tài liệu `ai-context`, không sửa main/gameplay/assets/prefabs/roadmap.

**[Q102 ĐÃ GIẢI QUYẾT — GDD §102 / CONTEXT §EE]** Chọn **thu hồi prefab vách kín cũ vào Inventory** khi thay bằng prefab vách-cửa; đầy túi thì rơi đất, không tự hủy vách. Đây là quy tắc khác với thu hồi vật gắn trên vách; xử lý đồ gắn khi chủ động thay prefab được chốt tiếp ở Q103 (§EF).

## EE. Thu hồi prefab vách kín cũ khi thay bằng prefab vách-cửa hoàn chỉnh (31/10/2026)

**[Q103 ĐÃ GIẢI QUYẾT — XEM §EF]** Người dùng chọn **tự động thu hồi đồ gắn vách** và nói việc này đã hỏi trước đó. Áp dụng quy tắc đồ mất điểm gắn §§47–48 khi chủ động thay prefab vách ngoài (§103); **không hỏi lại**. Đoạn câu hỏi Q103 dưới đây chỉ là lịch sử và đã được thay thế bằng Q104 về một click trực tiếp hay hai thao tác.

**[Q102 ĐÃ CHỌN — GDD v0.90 §102]** Người dùng trả lời **“Vách kín cũ về túi”**, ghi chú **“Không có”**. Khi Player thay **prefab vách kín** trên slot biên ngoài HouseCell bằng **prefab vách-cửa** (một module nguyên khối gồm vách+cửa, §101) và thao tác **HỢP LỆ/THÀNH CÔNG**, thu hồi **CHÍNH PREFAB VÁCH KÍN CŨ** thành item vách kín vào Inventory. Nếu túi đầy, **thả item vách kín đã thu hồi xuống đất**, không được hủy vách cũ, cũng không được ngăn thay hợp lệ chỉ vì túi đầy. Nếu thay thất bại (slot sai, không có item vách-cửa hoặc điều kiện hợp lệ khác), **giữ nguyên vách cũ, không tạo/trừ/thu hồi bất kỳ item nào**.

Phân biệt **prefab vách cũ** với **phụ kiện đang gắn trên vách**: §48 đã quyết định thu hồi vật gắn lên vách chung bị ẩn khi mở rộng, §47 thu hồi lúc tháo dỡ; ở thời điểm Q102, phụ kiện gắn trên prefab được chủ động thay **CHƯA ĐƯỢC CHỌN**. **Câu hỏi Q103 lịch sử** từng hỏi: khi vách đang gắn đèn/tranh và Player thay bằng vách-cửa, (1) tự thu hồi phụ kiện về Inventory/rơi đất nếu tràn hay (2) bắt tháo đồ trước; có Chưa quyết định/Khác/ghi chú. **Q103 về sau đã chọn (1)**, không còn mở.

Bảo toàn bốn cạnh của mỗi HouseCell, một prefab hoàn chỉnh trên slot cạnh ngoài hợp lệ; **chỉ vách biên ngoài cụm liên thông**, không vách ngăn trong hoặc cạnh chung (§§23,101). Vách-cửa là một module hoàn chỉnh. Tháo cửa chính thủ công chỉ khi **cùng cụm liên thông còn một cửa chính biên ngoài hợp lệ khác** (§96); item cửa trả túi hoặc rơi đất, slot trở thành trống (§97). Lắp lại item cửa chỉ tiêu hao item, không thu nguyên liệu thêm (§95). Item vách kín phải craft trước từ nguyên liệu (§§99–100), lắp vào slot ngoài trống hợp lệ chỉ tiêu hao item, không thu nguyên liệu lần hai (§98). Thay prefab không làm tăng số ô HouseCell.

Giữ cửa ngoài hợp lệ (§90), thử dời cửa bị mất hiệu lực khi nối cụm (§25), nếu không dời được chỉ trả cửa vào túi khi còn cửa khác (§§92–94), không thêm popup/toast cho tự thu cửa (§93). Đồ gắn trên vách chung bị ẩn thu hồi theo §48. Mái **toàn cụm liên thông** chỉ ẩn về mặt hình ảnh khi Player vào một ô của cụm và hiện lại khi ra (§91). Các cụm rời cùng dùng một lưới XZ (§88), đất phẳng (§89), không chọn nhà A/B (§86). Giá xây tính theo tổng HouseCell **TOÀN BẢN ĐỒ**, bật/tắt tăng bậc ở Inspector (§87), bậc 1 mặc định 8 gỗ/4 đá/2 kim loại, 5 ô một bậc, +10% lũy tiến khi bật; tắt vẫn trả recipe bậc 1. Tất cả số cân bằng chỉnh trong Inspector (§77). Tiền xây làm tròn gần nhất/0,5 về số chẵn, hoàn tháo mặc định 50% làm tròn xuống, mỗi click tối đa một ô/không giữ chuột auto-build, hiển thị đồng thời thiếu vật tư và vị trí sai, text chi phí chỉ khi thành công, Esc đóng bảng (§§78–85).

**LỊCH SỬ:** Thời điểm Q102 HouseCell còn là ý tưởng chưa duyệt V1/chưa code-test. **Q111 sau đó đã duyệt scope V1**, không tự chứng minh Unity đã hoạt động. Chỉ sửa hai docs trên `ai-context`, không main/gameplay/roadmap.

## EF. Tự thu hồi phụ kiện gắn vách khi chủ động thay prefab — quy tắc cũ được xác nhận lại (31/10/2026)

Người dùng chọn Q103 **“Tự thu hồi đồ gắn vách”**, ghi chú **“cái này m từng hỏi r mà”**. AI phải tôn trọng việc đây là câu hỏi lặp: §§47–48 đã xác nhận **tự thu hồi vật mất điểm gắn khi vách/mái bị tháo hoặc ẩn**; Q103 chỉ mở rộng áp dụng cho **Player CHỦ ĐỘNG thay prefab vách biên ngoài**, không phải cơ chế đồ mới. Ghi tại **GDD v0.91 §103**: khi Player thay hợp lệ vách kín bằng vách-cửa trên slot cạnh ngoài, **TỰ ĐỘNG THU HỒI TOÀN BỘ ĐỒ GẮN TRÊN VÁCH CŨ VÀO INVENTORY**, phần tràn **rơi xuống đất** cho nhặt. **Không** bắt Player tháo thủ công phụ kiện trước. Đồng thời, **chính prefab vách kín cũ** cũng hoàn về túi theo §102, tràn thì rơi đất; phân biệt hai nhóm item. Nếu thay thất bại thì giữ vách, mọi phụ kiện và mọi item như cũ, không trừ/thu hồi gì. Túi đầy **không chặn** thao tác thay hợp lệ khi item có thể thả ra đất. **KHÔNG HỎI LẠI** có cần thu hồi đồ gắn vách khi bị tháo, ẩn hoặc thay thế; đã chốt. Không tự suy ra loại entity hay recipe khác.

Giữ mọi tiền đề HouseCell: mỗi ô có **BỐN slot cạnh XZ**, mỗi slot biên ngoài hợp lệ chứa **MỘT prefab vách hoàn chỉnh** (vách-cửa là cùng một prefab), chỉ vách **biên ngoài cụm liên thông**, KHÔNG vách chia phòng/cạnh chung (§§23,101). Tháo cửa chính cần còn một cửa chính ngoài hợp lệ **CÙNG CỤM** (§96); item vách-cửa trả túi hoặc rơi đất, slot hoàn toàn trống (§97); lắp lại cửa chỉ tốn item (§95). Lắp vách kín vào slot trống phải dùng item chế tạo từ nguyên liệu trước (§§98–100), không thu thêm nguyên liệu lúc lắp. Khi nối cụm giữ cửa còn hợp lệ (§90), thử dời cửa mất hiệu lực (§25), thu hồi có điều kiện nếu còn cửa chính khác (§§92–94), không thông báo mất cửa riêng (§93). Mái toàn cụm ẩn về mặt hình ảnh khi Player ở trong (§91). Các cụm rời vẫn dùng lưới XZ toàn thế giới (§88) trên một mặt đất phẳng (§89), không chọn nhà A/B (§86). Bậc giá xây theo tổng HouseCell toàn bản đồ trước mỗi lần xây, công tắc tăng giá ON/OFF ở Inspector (§87); khi ON: bậc 1 = 8 gỗ/4 đá/2 kim loại, 5 ô một bậc, +10% lũy tiến; OFF vẫn giá bậc 1. Tất cả số cân bằng chỉnh Inspector (§77). Thanh toán làm tròn gần nhất với 0,5 về số chẵn; tháo hoàn 50% mặc định làm tròn xuống; mỗi click rõ ràng đặt một ô, giữ chuột không auto-build, chế độ xây giữ sau đặt lỗi/thiếu vật tư, báo đồng thời lỗi thiếu vật tư+sai vị trí, text chi phí thực tế chỉ lúc thành công, Esc thoát chế độ và đóng bảng (§§78–85). Lúc ghi Q103, HouseCell còn là GDD chưa duyệt V1/chưa code/test; **Q111 về sau đã duyệt Game V1**. Chỉ docs `ai-context`, không main/gameplay/assets/roadmap.

**[Q104 ĐÃ TRẢ LỜI — GDD §104 / CONTEXT §EG]** Player chọn thay vách kín thành vách-cửa trực tiếp bằng **một click**, không tháo trước. Câu hỏi cũ không được hỏi lại.

## EG. Thay trực tiếp vách kín bằng vách-cửa bằng một click — Q104 đã xác nhận (31/10/2026)

Người dùng chọn Q104: **“Thay vách kín bằng vách có cửa trực tiếp bằng 1 click.”** Ghi nhận **GDD v0.92 §104** là quyết định thiết kế HouseCell (lúc đó **chưa duyệt V1/chưa chứng minh đã code**, sau Q111 mới duyệt scope). Khi Player có sẵn **item vách-cửa hoàn chỉnh trong Inventory**, chọn item, sau đó **CHỈ MỘT CLICK lên prefab vách kín hiện tại trên slot cạnh ngoài hợp lệ của HouseCell** là thay trực tiếp thành **prefab vách+cửa hoàn chỉnh**, **không cần tháo vách cũ trước, không cần click thứ hai**.

Nếu thành công: trừ item vách-cửa mới, **hoàn chính item prefab vách kín cũ về Inventory** (§102), **tự thu hồi riêng toàn bộ phụ kiện gắn trên vách cũ** (§103, áp dụng quy tắc đồ mất điểm tựa §§47–48); khi đầy túi, các item tràn thành **world drops** có thể nhặt. Nếu thay không hợp lệ (slot ngoài sai, thiếu item hoặc điều kiện cũ khác), giữ nguyên vách và các phụ kiện, **không tiêu hao, tạo hay thu hồi item nào**. Thay vách không tạo HouseCell và không thu nguyên liệu thô xây ô HouseCell. **Không suy ra** lựa chọn UX một click áp dụng cho mọi cặp loại vách khác chưa xác nhận.

Giữ mô hình **bốn slot cạnh** (§101), chỉ vách biên ngoài, không vách ngăn trong; quy tắc tháo cửa/thu hồi item (§§95–100), lưới XZ chung, nối cụm, mái, bậc giá/Inspector và UI đặt xây đã có. **KHÔNG hỏi lại Q103 hoặc Q104.**

**[Q105 ĐÃ TRẢ LỜI — GDD §105 / CONTEXT §EH]** Nhà có sẵn trong thế giới đã cấu thành từ nhiều HouseCell ngay từ đầu, không hỏi lại cách chuyển prefab nguyên khối. Q106 từng còn hỏi về nguồn item vách-cửa mới; lịch sử tiếp theo đã ghi tại §EI.

## EH. Q105: Nhà có sẵn trên map được dựng sẵn từ nhiều HouseCell (2026-10-31)

**[ĐÃ XÁC NHẬN TRONG Ý TƯỞNG HOUSECELL ĐANG CÂN NHẮC]** User chọn **“Nhà có sẵn được dựng từ HouseCell ngay từ đầu”**. Nhà được đặt sẵn trên map là các **cụm HouseCell thực sự ngay từ lúc bắt đầu**, cùng grid XZ toàn bản đồ và cùng luật sửa/mở rộng/tháo dỡ như nhà Player tự xây (§§61,88,101); **không cần một bước chuyển đổi prefab nhà nguyên khối thành HouseCell khi bắt đầu chỉnh sửa**. Không thêm điều kiện claim/ownership, cũng không tự ấn định việc tác giả phải dùng prefab nhóm, Scene instance hay custom Editor tool. Chi phí xây thêm HouseCell mới vẫn dựa trên tổng HouseCell toàn map trước click (§87), các con số đều là Inspector-editable defaults (§77). Nhà tiền đặt chưa do Player thanh toán khi tháo hợp lệ được hoàn theo recipe HouseCell bậc 1 đang cài ở Inspector với tỷ lệ mặc định 50%, floor từng nguyên liệu (§§49–53,74–75); ô Player xây dùng chi phí thực trả. Giữ vách chỉ ở slot biên ngoài, cửa-vách là 1 prefab, thay trực tiếp vách kín bằng cửa-vách chỉ 1 click, tự hồi vách cũ + đồ gắn theo §§101–104. Không được coi đây là code đã triển khai hay tính năng đã duyệt V1.

**[Q106 ĐÃ TRẢ LỜI — GDD §106 / CONTEXT §EI]** Player có thể craft hoặc nhặt/loot item cửa-vách mới. Sau đó người dùng hỏi số câu còn lại để xong GDD; ưu tiên hoàn thiện các quyết định GDD cấp hệ thống, không tự hỏi tiếp HouseCell.


## EI. Q106 dual crafting/loot source for new door-wall modules; GDD completion focus (2026-10-31)

**[USER CONFIRMED GAMEPLAY IDEA]** Q106: **“Item vách-cửa mới vừa có thể chế tạo vừa có thể tìm thấy trong thế giới.”** New complete wall+door inventory modules can come from **crafting with resources** and **world exploration/loot**. The user did NOT provide a crafting recipe, loot table/drop rate, station/UI flow, or inventory implementation. Do not invent or claim these systems run in Unity. Existing item return, overflow drops, installation and one-click solid-to-door-wall swap (§§95,100–104) remain as decided. Pre-placed houses are HouseCell aggregates from the outset (§105), with no conversion on edit. HouseCell is TENTATIVE / NOT V1-approved or implemented.

**[USER ASKED ABOUT QUESTION COUNT, NOT A GAMEPLAY CHOICE]** User also wrote **“Tôi muốn hỏi là hỏi bao nhiêu câu nữa mới hoàn thành GDD”**. Response: there is **no exact predetermined number**; **an approximate 10–15 major design decisions/questions** could be sufficient for a **V1.0 design-direction-level document**, depending on how much remains unanswered. This is the AI's **conditional process estimate**, NOT a promise, approval, release ETA or user-confirmed design scope. Most of 106 prompts so far focused on low-level HouseCell rules, while GDD §§1–15 still have major gaps in game goal, core/session/meta loops, win/loss, progression, survival priorities, world/content and V1 scope. **STOP treating every craft amount, edge-case or Inspector tuning choice as a prerequisite for GDD v1.0.** Preserve accepted HouseCell design, defer those specifics to implementation/backlog, and prioritize a bounded set of high-level GDD decisions. Do not ask the next Q107/HouseCell micro-question in the response to this status question. If user chooses to continue GDD, ask ONE essential core-game decision using quick choices plus undecided/other/free note. Keep main / gameplay / roadmap untouched.

**DOCUMENTS:** GDD v0.94 §106 and this context section EI belong on ai-context only.



## EJ. Q107 — Sandbox tự do, XP lên cấp và thẻ nâng cấp hiếm (31/10/2026)

**[Ý ĐỊNH GAME DO NGƯỜI DÙNG CHỐT]** Câu 107 chọn **“Sinh tồn tự do (Sandbox), không có mục tiêu kết thúc bắt buộc.”** Ghi chú trực tiếp (ưu tiên hơn nhãn đáp án): **“có cơ chế nhận các tẻ nâng cấp như vamper survival nữa, có thể nhặt nhưng hiếm hoặc giết zimbo rơi kinh nghiệm và lên cấp nhận nâng cấp”**. “Tẻ nâng cấp” được hiểu là **thẻ nâng cấp**. Cơ chế XP/thẻ có tham khảo *Vampire Survivors*, **KHÔNG tự mang sang** auto-attack, chọn ngẫu nhiên, reset lượt chơi, số thẻ khi lên cấp hoặc cơ chế khác của game tham khảo.

**[VÒNG CHƠI ĐÃ XÁC NHẬN MỘT PHẦN]** Sandbox thế giới mở **không bắt buộc có chiến thắng/kết thúc**; hạ Zimbo → Zimbo **rơi XP** → tích lũy XP → **lên cấp nhận nâng cấp/thẻ**. Nguồn khác là **thẻ nâng cấp hiếm** có thể tìm/nhặt/loot trong thế giới; “hiếm” chưa có tỉ lệ cụ thể. **[CHƯA CHỐT]** cách thu XP, công dụng/cộng dồn thẻ, đường cong lên cấp, hiệu lực lâu dài, giao diện chọn thẻ, độ sẵn có, hậu quả chết. Sandbox không tự loại bỏ nhiệm vụ tùy chọn, Blood Moon, cốt truyện hoặc trạng thái thất bại; **sau đó Q113 đã quyết định V1 không có hệ nhiệm vụ**. Lúc Q107 HouseCell còn đang cân nhắc; **Q111 đã duyệt HouseCell vào V1**. Chưa có bằng chứng script XP/thẻ đã code/test Unity. Các thông số số cân bằng cần chỉnh qua Inspector (§77).

**[CẬP NHẬT Q108–Q109]** Hậu quả chết tùy preset độ khó (§108), Player chọn các preset có sẵn (§109), không tự chốt nhãn Easy/Hard hoặc số lượng preset.


## EK. Q108 — Hậu quả khi Player chết phụ thuộc độ khó (31/10/2026)

**[QUYẾT ĐỊNH NGƯỜI DÙNG]** Câu 108 chọn **“Ý tưởng riêng”**, ghi rõ **“tuỳ theo độ khó, mà sẽ có thiết lập phù hợp”**. Ghi chú mới là căn cứ chính. Nguyên tắc **DUY NHẤT ĐÃ CHỐT**: giữ/mất tiến trình và hình phạt khi chết **phụ thuộc độ khó**, không có một chính sách chung cho mọi mức. **KHÔNG chọn** bất kỳ phương án áp dụng toàn cục nào: luôn giữ cấp/thẻ/world, reset cấp/thẻ nhưng giữ world, hoặc reset hết. **[CHƯA CHỐT]** tên/số chế độ, permadeath, chi phí hồi sinh, mất XP/thẻ/Inventory, phá nhà, checkpoint, đổi preset giữa phiên. §107 Sandbox, XP và thẻ giữ nguyên; chưa xác nhận code/test.

**[CẬP NHẬT Q109]** Player chọn độ khó định sẵn, không có bảng tự chỉnh từng luật; nội dung các preset còn mở.


## EL. Q109 — Preset độ khó có sẵn, không có bảng tùy chỉnh luật cho Player (31/10/2026)

**[LỰA CHỌN TRỰC TIẾP]** User trả lời **“GDD câu 109: Chọn các mức độ khó có sẵn”**. Player chọn một **preset** với luật/thông số do game định nghĩa. **KHÔNG chọn** bảng tự tùy chỉnh luật hoặc chế độ kết hợp preset và tùy chỉnh tự do. **[CHƯA CHỐT]** số/tên preset, hình phạt chết theo từng preset, Hardcore/permadeath, giữ/mất XP/thẻ/Inventory/world, khả năng đổi khó giữa phiên. Theo §108, hậu quả chết phụ thuộc preset. **PHÂN BIỆT:** Developer vẫn có quyền chỉnh giá trị cân bằng trong **Unity Inspector (§77)**, không phải Player có UI chỉnh luật tự do. §107 Sandbox, XP Zimbo và thẻ hiếm giữ nguyên. Đây là quyết định GDD, chưa xác nhận đã code/test Unity. Ghi chú “HouseCell vẫn tạm” chỉ đúng **tại thời điểm Q109**; **Q111 về sau đã duyệt HouseCell V1**.

**[CẬP NHẬT Q110]** V1 chơi đơn, multiplayer sau; từ đầu phải thiết kế kiến trúc để tránh viết lại toàn bộ khi bổ sung.


## EM. Q110 — V1 chỉ chơi đơn, nhưng kiến trúc chuẩn bị multiplayer từ đầu (31/10/2026)

**[LỰA CHỌN V1 VÀ RÀNG BUỘC KIẾN TRÚC QUAN TRỌNG]** User chọn **“V1 chỉ chơi đơn, multiplayer phát triển ở phiên bản sau.”** Ghi chú **“cần có hệ thống từ trước để khi làm chơi đơnthêm multiplayer vào không phải sửa lại toàn bộ”** là **yêu cầu thực**, không được bỏ qua.

**[ĐÃ CHỐT]** (1) Bản **GAME V1 CHỈ CHƠI ĐƠN**; multiplayer online/co-op phát triển ở phiên bản sau chứ không bị loại bỏ. (2) Ngay khi xây/sửa hệ thống gameplay V1, phải **dự trù ranh giới kiến trúc để mở rộng multiplayer mà không viết lại toàn bộ**. Cần xem xét phân chia quyền sở hữu state, trách nhiệm component, tránh hardcode chỉ Player cục bộ và gắn chặt input với thay đổi state. Các phần liên quan: Player, súng, HP/damage; Zimbo, spawner; XP/thẻ; Inventory/Loot; xây HouseCell; world persistence/Save. Đây là **hệ quả kỹ thuật để xem xét dựa trên script Unity thực tế**, **KHÔNG** phải duyệt framework mạng, RPC, server/host authoritative hoặc đồng bộ mạng V1. Chuẩn bị kiến trúc không bảo đảm không phải refactor một phần sau này.

**[GIỚI HẠN]** **KHÔNG** tự code networking, lobby, server/host/client hoặc chọn thư viện mạng chỉ vì Q110. Game V1 khác GDD v1.0. *Tại thời điểm Q110*, HouseCell §§20–106 là đề xuất, nhưng **Q111 đã duyệt cho V1 và thay thế cảnh báo lịch sử đó**. §107 XP/thẻ; §§108–109 preset khó; §77 Inspector giữ nguyên. Không sửa code trên `main`, chỉ GDD + Context ở `ai-context`.

**[CẬP NHẬT Q111]** HouseCell đầy đủ thuộc Game V1, chưa code/test; không hỏi lại quyết định scope HouseCell.


## EN. Q111 — Đã duyệt HouseCell vào Game V1 (31/10/2026)

**[LỰA CHỌN MỚI NHẤT THAY THẾ TRẠNG THÁI TẠM]** User trả lời **“GDD câu 111: Đưa hệ thống HouseCell vào phạm vi V1”**, không ghi chú. Đây là quyết định phê duyệt chính thức sau chuỗi thiết kế §§20–106. **HOUSECELL THUỘC PHẠM VI GAME V1**. Những đoạn lịch sử viết “HouseCell chưa duyệt V1” chỉ phản ánh trạng thái **trước Q111**, không được dùng phủ nhận lựa chọn mới. Không hỏi lại.

**[PHẠM VI HOUSECELL]** V1 có hệ xây/mở rộng/tháo nhà bằng HouseCell; luật vách/cửa chính ở biên ngoài và ẩn mái; thay module bằng item Inventory; thu hồi vật thể/đồ tràn; chế tạo/loot item vách-cửa; nhà sẵn trên map làm từ HouseCell; bậc chi phí và các thông số chỉnh Inspector theo §§20–106. Đây là phạm vi **đầy đủ** user chọn, không phải “bản xây tối giản V1, thao tác nâng cao để sau”. **KHÔNG** tự suy ra vách ngăn bên trong, nhà nhiều tầng hoặc khả năng chưa duyệt. Recipe, nguồn loot và quy trình triển khai cụ thể còn mở, có thể quyết khi code thay vì kéo dài GDD.

**[TRẠNG THÁI THỰC TẾ]** Chọn tính năng vào V1 **KHÔNG chứng minh nó đã tồn tại, compile hay playtest**. HouseCell chưa xác nhận hoạt động trong Unity; không có gameplay code/assets/roadmap nào được sửa qua lượt ghi GDD. §110: V1 chơi đơn, thiết kế world state/Inventory/combat/save để mở multiplayer về sau mà không viết lại toàn bộ; **không phải triển khai mạng ngay**. Phân biệt GAME V1 và GDD v0.99 thời điểm đó đang viết.

**[CẬP NHẬT Q112]** User chốt đói và khát bắt buộc Game V1; chưa quyết định penalty hoặc chứng minh code.


## EO. Q112 — Cả đói và khát đều bắt buộc trong Game V1 (31/10/2026)

**[SCOPE NGƯỜI DÙNG CHỐT]** User nói **“GDD câu 112: V1 có cả chỉ số đói và khát bắt buộc”**. **ĐÓI (Hunger)** và **KHÁT (Thirst)** là **hai chỉ số sinh tồn riêng biệt và bắt buộc** trong V1; thay thế mọi ghi chú cũ “ăn uống tùy chọn/chưa quyết”. Player phải quản lý đồ ăn và nước uống, **không** biến chúng thành loại item chỉ để hồi máu hoặc buff. **[CHƯA CHỐT]** tốc độ tụt, ngưỡng thấp/cạn, các phạt/cơ chế chết, nguồn thực phẩm/nước, nấu ăn, HUD, tác động thời tiết và preset độ khó. **Không tự quyết định cạn chỉ số sẽ mất HP hoặc chết**. Số cân bằng phải cấu hình được trong Unity Inspector theo §77. Đây là **SCOPE THIẾT KẾ**, không phải đã code, compile, test Unity.

**[GIỮ CÁC QUYẾT ĐỊNH]** HouseCell đã duyệt V1 ở Q111 dù chưa code/test; các dòng lịch sử “chưa duyệt” bị thay thế. V1 chơi đơn nhưng kiến trúc chuẩn bị multiplayer sau (§110), không code networking bây giờ. §107 Sandbox không ending, XP Zimbo → lên cấp/thẻ, thẻ hiếm trên map; Q108–109 chết tùy preset khó. GDD v0.100 lúc đó **chưa phải v1.0 hoàn tất**.

**[CẬP NHẬT Q113]** V1 không có hệ Quest; không suy ra cấm NPC hoặc sự kiện Blood Moon. Q114 chuyển sang lưu tiến trình và thay đổi World.


## EP. Q113 — V1 không Quest, Sandbox sinh tồn tự do (31/10/2026)

**[LỰA CHỌN SCOPE GAME V1]** User trả lời **“GDD câu 113: V1 không có hệ thống nhiệm vụ, tập trung Sandbox sinh tồn tự do”**, không có ghi chú. **GAME V1 KHÔNG CÓ QUEST SYSTEM**: không có hệ NPC giao nhiệm vụ hoặc hệ nhật ký/ghi chú/khám phá đóng vai trò giao quest. Người chơi tự khám phá, chiến đấu Zimbo, thu XP/thẻ, loot tài nguyên, xây HouseCell, sinh tồn.

**[GIỚI HẠN]** Không có nhiệm vụ **KHÔNG** đồng nghĩa V1 tuyệt đối không có NPC, cấm Blood Moon hoặc không thể kể chuyện qua môi trường. Không có ending bắt buộc (§107), chưa chọn lore, tương tác NPC hoặc nội dung bản sau. Không tự thêm quest UI/quest log, không định nghĩa hoạt động sinh tồn thông thường thành quest. Sau V1 vẫn có thể thêm hệ nhiệm vụ.

**[GIỮ SCOPE V1]** HouseCell (§111), Hunger+Thirst (§112), V1 chơi đơn kiến trúc multiplayer sau (§110), preset khó/chết theo độ khó (§§108–109), XP/thẻ hiếm (§107) vẫn giữ. Quyết định thiết kế **không** chứng minh đã code/test Unity; không sửa gameplay/roadmap.

**[CẬP NHẬT Q114]** User chốt nhiều World Saves độc lập, mỗi World giữ Player + map; tạo World mới bắt đầu riêng mà không xóa các World cũ.


## EQ. Q114 — Nhiều thế giới được lưu độc lập, tiến trình Player riêng từng World (31/10/2026)

**[QUYẾT ĐỊNH SAVE/LOAD]** User chọn **“Khi thoát và tải lại, giữ tiến trình Player cùng mọi thay đổi của thế giới và HouseCell.”** và ghi chú nguyên văn **“lưu như 1 thế giới á người chơi có thể tạo nhiều thế giới chơi. các thiế giới tách biệt và chơi lại từ đầu khi chơi mới”**. Thiết kế là **NHIỀU WORLD SAVE ĐỘC LẬP**, không phải một nhân vật chung cho mọi bản đồ.

**[ĐÃ CHỐT]** Player tạo nhiều thế giới. Mỗi thế giới lưu **world state riêng** (HouseCell đã xây/sửa/tháo, cửa/vách, đồ đặt và thay đổi map) và **Player state riêng** (XP/cấp, thẻ nâng cấp, Inventory/trang bị, chỉ số sinh tồn, tiến trình). Khi thoát rồi chọn chơi tiếp **CHÍNH WORLD ĐÓ**, game khôi phục cả hai trạng thái. **TẠO WORLD MỚI** là bắt đầu từ đầu trong World mới, **không xóa hoặc ghi đè World cũ**; không chuyển tự động XP/trang bị/inventory giữa các World. Không tự duyệt địa hình procedural hoặc một kiểu seed nào chỉ vì có nhiều World.

**[CHƯA CHỐT Ở THỜI ĐIỂM Q114]** autosave/manual, trigger, giới hạn World, tên/xóa, quy tắc seed, định dạng save/backup/cloud, checkpoint; **Q115 sau đó đã chọn cả AutoSave+Manual Save**. **Thoát/tải khác chết/hồi sinh**: phạt chết vẫn theo các preset §§108–109, chưa chốt chi tiết. Hệ Save chưa có bằng chứng đã chạy Unity.

**[HỆ QUẢ KIẾN TRÚC]** V1 Single-player, nhưng state World/gameplay phải tách hợp lý để thêm Multiplayer sau mà không viết lại toàn bộ (§110). Save phải bao quát HouseCell (§111), Hunger+Thirst (§112), XP/thẻ (§107), V1 không quest (§113). Không tự thêm networking, cloud, server hoặc sửa code/roadmap.


## ER. Q115 — Có cả lưu tự động và lưu thủ công trong từng World (31/10/2026)

**[NGƯỜI DÙNG XÁC NHẬN]** **“GDD câu 115: Mỗi thế giới có cả tự động lưu và lưu thủ công”**. Cả **AUTO-SAVE VÀ MANUAL SAVE** thuộc Game V1, áp dụng riêng từng World đã duyệt ở §114.

**[LƯU TỰ ĐỘNG]** Game tự lưu World đang chơi, không cần Player chủ động mọi lần. **[CHƯA CHỐT]** tần suất/chu kỳ, lưu khi thoát, khi thay đổi state/sự kiện, khi chết, số bản lưu, backup/checkpoint hoặc chỉ báo UI. Không tự bịa trigger.

**[LƯU THỦ CÔNG]** Player cũng có thể chủ động lưu World đang chơi. **[CHƯA CHỐT]** nút/menu/hotkey, địa điểm/hạn chế lưu, snapshot riêng hay chung autosave, rollback. Cả hai cơ chế phải giữ **Player state và world changes đúng World đó** (XP, level, thẻ, Inventory, Hunger/Thirst, HouseCell và props), không chuyển/ghi đè save World khác. World mới vẫn khởi đầu riêng.

**[LUẬT CHẾT RIÊNG BIỆT]** Q108–109: hậu quả chết tùy preset khó; Q115 **không** chốt quyền load để né phạt chết, không xác nhận permadeath/Hardcore hay tắt save ở mode nào. Chưa code/test hệ Save.

**[GIỮ V1]** Sandbox XP/thẻ hiếm; HouseCell; đói/khát; không Quest; single-player code hướng multiplayer sau. Không sửa gameplay/roadmap.

**[CẬP NHẬT Q116]** Tone pha sinh tồn căng thẳng và chiến đấu hành động, Blood Moon tăng nguy hiểm; chưa chốt lịch/âm thanh/wave.


## ES. Q116 — Sinh tồn căng thẳng kết hợp hành động, Blood Moon tăng nguy hiểm (31/10/2026)

**[TONE GAME V1 ĐÃ CHỐT]** User chọn **“GDD câu 116: Kết hợp sinh tồn căng thẳng với chiến đấu hành động, Blood Moon tăng độ nguy hiểm”**. Trải nghiệm chủ đạo **sinh tồn có áp lực kết hợp chiến đấu hấp dẫn**, không phải chỉ kinh dị thuần hoặc chỉ arcade. Khám phá, nhu yếu phẩm, đói/khát, xây HouseCell tạo thử thách sinh tồn; Zimbo, vũ khí ngắm chuột, XP/cấp/thẻ tạo vòng chiến đấu. **Blood Moon là sự kiện lớn tăng rõ mức nguy hiểm**.

**[NHỊP THẾ GIỚI ĐÃ CÓ]** Zimbo thường phân bố rải rác, không phải wave liên tục toàn bản đồ; Blood Moon có nhiều/đáng sợ hơn (§18). Q116 **không** chốt lịch sự kiện, hệ số độ khó, công thức spawn/wave, ánh sáng đỏ, âm thanh, encounter dựng sẵn, Boss hoặc mức jumpscare. Không tự biến tone thành thiết kế chi tiết.

**[GIỮ SCOPE]** Sandbox không ending (§107); khó/chết theo preset (§§108–109); chơi đơn nhưng code hướng multiplayer (§110); HouseCell (§111); Hunger/Thirst (§112); không Quest (§113); nhiều World save auto+manual (§§114–115). Đây là phạm vi dự kiến, chưa xác nhận đã code/test; GDD v0.104 lúc đó vẫn chưa phải v1.0.

**[CẬP NHẬT Q117]** Nhiều biến thể Zimbo khác hành vi combat, V1 chưa cần Boss/Miniboss; số loại/tấn công/spawn còn mở.


## ET. Q117 — V1 có nhiều biến thể Zimbo khác hành vi, chưa cần Boss (31/10/2026)

**[SCOPE KẺ ĐỊCH DO USER CHỐT]** **“GDD câu 117: V1 có nhiều biến thể Zimbo với hành vi chiến đấu khác nhau, chưa cần boss”**. V1 **có nhiều biến thể với lối chiến đấu thực sự khác nhau**, không chỉ đổi sprite/HP cùng kiểu AI. **Boss/Miniboss chưa phải điều kiện V1** dù có asset hoặc Blood Moon; vẫn có thể xem xét sau.

**[CHƯA CHỐT]** số/tên, AI và kỹ năng di chuyển/tấn công, chỉ số, tỉ lệ/điều kiện spawn, phân bố trong Blood Moon, phần thưởng. Asset `Zombie_Big`/`Zombie_Axe` hiện có **không phải loại đã duyệt cụ thể và không chứng minh đã code/test**. ZimboSmall có các mốc kiểm thử riêng trong Context, cần giữ không làm hỏng.

**[GIỮ THIẾT KẾ]** Zimbo thường rải rác, Blood Moon nguy hiểm/đông hơn không mặc định Boss; Sandbox XP/thẻ (§107), preset khó/chết theo mode (§§108–109), V1 single-player hướng multiplayer (§110), HouseCell (§111), Hunger/Thirst (§112), không Quest (§113), world save độc lập auto+manual (§§114–115), tone survival-action (§116).

**[CẬP NHẬT Q118]** World vô hạn ghép Chunk prefab thủ công theo seed, load/unload theo Player, không procedural rải từng món decor.


## EU. Q118 — World vô hạn từ Chunk prefab thủ công, bố trí theo seed và stream theo Player (31/10/2026)

**[NGƯỜI DÙNG XÁC NHẬN CẤU TRÚC GAME V1]** Q118: **“GDD câu 118: Thế giới mở rộng vô hạn từ các Chunk prefab được thiết kế thủ công, sắp xếp theo seed và tải/dỡ theo vị trí Player”**. Đây là **GDD scope đã duyệt**, không chỉ một ý tưởng roadmap cũ.

**[ĐÃ CHỐT]** Thế giới vô hạn được ghép từ **CHUNK PREFAB NGUYÊN KHỐI THIẾT KẾ THỦ CÔNG**, gồm địa hình, decor, vật cản và công trình đặt sẵn; **không** sinh procedural từng vật thể/địa hình riêng lẻ. **Seed dùng chọn/sắp xếp Chunk**, **load/unload Chunk theo vị trí Player**. Procedural sắp xếp Chunk khác với procedural rải từng món decor. Không đổi sang map hữu hạn thủ công. Chưa chứng minh generator/streaming/adja­cency/editor code hoạt động trong Unity.

**[TƯƠNG THÍCH SAVE/HOUSECELL]** §114 nhiều World Save riêng giữ Player và biến đổi World; §115 auto+manual. Khi trở lại World hoặc khi Chunk được stream lại, phải tái tạo bố cục nền theo seed và các thay đổi lưu (HouseCell xây/sửa/tháo, object đặt/dỡ). HouseCell dùng lưới XZ riêng khác lưới Chunk (§§20–106,111), không mất nhà khi Chunk unload. Đây là ràng buộc thiết kế, không phải chọn serialization/save schema.

**[CHƯA CHỐT]** kích thước Chunk, cách chọn/nhập seed, UI World, adjacency/editor tool, Biome, POI/landmark, trọng số chọn Chunk, ngưỡng streaming/cache, NavMesh bake/stream, floating origin và giới hạn performance. Roadmap cũ nêu yêu cầu **Unity Editor trực quan chỉnh Chunk nào kề Chunk nào**; giữ ghi nhận, **không tuyên bố tool đã viết/test**. Không sửa main/roadmap.

**[GIỮ QUYẾT ĐỊNH V1]** Sandbox XP/thẻ (§107), preset khó/chết theo mode (§§108–109), chơi đơn mở multiplayer sau (§110), HouseCell (§111), Hunger/Thirst (§112), không Quest (§113), nhiều World Save auto+manual (§§114–115), Blood Moon nguy hiểm (§116), Zimbo nhiều biến thể chưa cần Boss (§117). Đây là quyết định thiết kế.

**[CẬP NHẬT Q119]** V1 có cả ngày/đêm và thời tiết động; chi tiết thời lượng/hiệu ứng/tương tác chưa chốt.


## EV. Q119 — V1 có ngày/đêm và thời tiết thay đổi (31/10/2026)

**[USER PHÊ DUYỆT SCOPE V1]** **“GDD câu 119: V1 có cả chu kỳ ngày đêm và thời tiết thay đổi”**. Cả **chu kỳ ngày/đêm động** và **thời tiết thay đổi** đều thuộc Game V1. Ghi chú cũ §§7,18 “chưa chốt” về scope này đã được thay thế; không hoãn weather sang bản sau hoặc chỉ dùng ánh sáng cố định.

**[CHƯA CHỐT]** độ dài/pha ngày-đêm, loại thời tiết (**không mặc định mưa, sương hoặc bão**), xác suất/chuyển trạng thái, ánh sáng/VFX/SFX, tác động Player/Zimbo, phạt/trạng thái bất lợi/mất HP, quan hệ đói/khát, thời tiết toàn world hay theo Biome, lưu/khôi phục thời gian/thời tiết. **Không tự tạo hệ sát thương thời tiết, bắt trú mưa hoặc chết vì thời tiết**. HouseCell đã có quy tắc trong nhà/ngoài trời/che mái; mái ẩn chỉ là render, không mất che chắn; sân trong không mái ngoài trời. Có thể kết nối sau nhưng chưa chốt phạt.

**[TƯƠNG THÍCH THẾ GIỚI/SAVE]** §118 world vô hạn theo seed, stream prefab Chunk thủ công; ngày/đêm và thời tiết nên nhất quán toàn World khi chuyển Chunk. §§114–115 nhiều World saves, cả auto+manual; phải xét khôi phục thời gian/thời tiết nhưng chưa chọn chính sách. §110 chỉ chơi đơn V1, kiến trúc không viết lại toàn bộ khi thêm multiplayer. Không có code hay roadmap nào được sửa, chưa chứng minh weather đã test.

**[GIỮ QUYẾT ĐỊNH]** Sandbox XP/thẻ (§107), chết tùy preset (§§108–109), HouseCell (§111), Hunger/Thirst (§112), không Quest (§113), tone survival-action và Blood Moon (§116), Zimbo nhiều biến thể/boss chưa cần (§117).

**[CẬP NHẬT Q120]** User chọn một môi trường chính V1, Biome khác phát triển sau; không giới hạn một prefab.


## EW. Q120 — V1 một môi trường chính, Biome khác ở phiên bản sau (31/10/2026)

**[SCOPE NỘI DUNG NGƯỜI DÙNG CHỐT]** **“GDD câu 120: Game V1 tập trung một môi trường chính, các Biome khác phát triển ở phiên bản sau”**. **Một môi trường/chủ đề chính trong V1**, các Biome khác **dành cho các bản sau**, không có nghĩa cấm mọi Biome mới về sau. Chủ đề cụ thể chưa được chọn; Q121 sau đó đã bị hủy vì phụ thuộc asset/prefab người dùng làm.

**[KHÔNG ÉP MỘT CHUNK]** Một môi trường chính vẫn có thể gồm **nhiều Chunk prefab thủ công** với công trình, cây cối, địa điểm, vật thể tương tác khác nhau phù hợp chủ đề. Không tự đặt số địa điểm, Chunk/weight, ranh giới Biome hay thuật toán seed. §118 là World vô hạn ghép các **CHUNK PREFAB THỦ CÔNG THEO SEED**, load/unload theo Player; không procedural rải decor riêng. Thêm Biome sau này có thể thêm nhóm Chunk, nhưng chưa xác nhận hệ này đã code.

**[GIỮ SCOPE V1]** Dù một môi trường, V1 vẫn có ngày/đêm và weather (§119). Nhiều World Saved (§114) và auto/manual (§115) là việc khác với nhiều Biome trên một World. HouseCell (§111), đói/khát (§112), XP/thẻ (§107), V1 không Quest (§113), preset khó/chết theo mode (§§108–109), single-player mở multiplayer (§110), sinh tồn+hành động/Blood Moon (§116), Zimbo nhiều biến thể chưa cần Boss (§117). Không tự cho rằng các hệ đã code/test. Không sửa gameplay/roadmap.

**[CẬP NHẬT Q121]** User phản đối ép chọn chủ đề thị trấn/thành phố/nông thôn, câu hỏi Q121 bị hủy; không chờ đáp án A/B/C.


## EX. Q121 — Hủy yêu cầu chọn trước môi trường; tùy asset/Chunk prefab người dùng (31/10/2026)

**[NGƯỜI DÙNG SỬA CÁCH HỎI]** AI từng hỏi chọn thị trấn/ngoại ô hậu tận thế, thành phố bỏ hoang hay nông thôn làm chủ đề chính. User nói **“cái này do asset tôi tạo prefab liên quan gì mà hỏi?”**. **Q121 ĐÃ HỦY**, không phải đáp án thiết kế, không tự chốt bất cứ môi trường nào và không hỏi lại.

**[RANH GIỚI NỘI DUNG]** Hình thức môi trường, object và landmark do **asset và Chunk prefab user tạo/chọn trong Unity** quyết định. Chọn nhãn địa điểm trước khi có prefab là không cần thiết và cản sáng tạo, không giúp kiến trúc gameplay. §118 World vô hạn Chunk thủ công theo seed/load theo Player không rải decor; §120 V1 một môi trường chính, Biome khác sau. Không áp đặt tên/chủ đề phong cảnh.

**[ƯU TIÊN GDD]** Chỉ hỏi **quyết định gameplay cốt lõi, sinh tồn, tiến triển, luật chết/độ khó, Save/Load, thế giới/sự kiện và kiến trúc** khi còn thực sự mở; không hỏi về asset/prefab, chỉnh Inspector, tiểu tiết HouseCell. Lúc User phản hồi Q121, không ép thay bằng câu khác cùng lượt, chỉ hỏi lại khi user tiếp tục GDD.

**[GIỮ CÁC QUYẾT ĐỊNH]** Sandbox (§107), preset khó (§§108–109), V1 Single-player kiến trúc multiplayer sau (§110), HouseCell (§111), Hunger/Thirst (§112), không Quest (§113), World saves auto+manual (§§114–115), survival-action/Blood Moon (§116), biến thể Zimbo chưa cần Boss (§117), Chunk vô hạn theo seed (§118), ngày/đêm+thời tiết (§119), một môi trường V1/Biome thêm sau (§120). Chỉ là thiết kế, không code/test. GDD v0.109 lúc đó chưa phải v1.0.

**[CẬP NHẬT Q122]** V1 loot và khai thác chọn lọc, decor không thể phá; HouseCell tháo/dỡ theo luật riêng.


## EY. Q122 — Loot và khai thác có chọn lọc, decor không thể phá hủy (31/10/2026)

**[USER CHỐT GAME V1]** **“GDD câu 122: V1 kết hợp tìm loot và khai thác có chọn lọc, các vật thể trang trí khác không phá hủy được”**. V1 vừa có **tìm/nhặt Loot**, vừa có **khai thác những object được chỉ định**, còn các object thuần decor **KHÔNG THỂ PHÁ HỦY** bằng cơ chế khai thác. Không phải toàn bộ map phá được và cũng không chỉ loot-only.

**[CHƯA CHỐT CÁC VẬT THỂ]** Không mặc định mọi cây/đá/xe/tường/props Chunk đều có HP, có thể phá/khai thác hoặc biến thành item; tính tương tác phải cấu hình theo gameplay object. **[CHƯA CHỐT]** loot table, nguyên liệu Crafting, input, công cụ, thời gian/HP khai thác, phản hồi damage, respawn/refill, lượng/tỉ lệ rơi. Không ép chọn tên asset/biome do Q121 đã hủy.

**[HOUSECELL LÀ HỆ RIÊNG]** HouseCell đã duyệt V1 (§111), luật tháo/sửa/thu hồi vật liệu theo §§20–106 vẫn có hiệu lực dù công trình trông như map prop. Decor không phá **không cấm** tháo dỡ HouseCell hợp lệ; ngược lại luật HouseCell không cấp quyền phá mọi vật trang trí. Tách hệ tương tác khi code.

**[PERSISTENCE VÀ CHUNK]** §118 world vô hạn ghép Chunk prefab thủ công theo seed và stream theo Player; §§114–115 nhiều World Save auto+manual. Trạng thái khai thác/Loot phải tránh bị **nhân đôi, reset hoặc xóa sai** chỉ vì Chunk unload/load. **[CHƯA CHỐT]** nguồn tài nguyên/loot có tái sinh hay cạn, tần suất/seed phân bố. §110 V1 chơi đơn kiến trúc mở multiplayer, không phải đã code mạng.

**[GIỮ GAME V1]** Sandbox XP/thẻ (§107), khó/chết theo preset (§§108–109), HouseCell (§111), Hunger/Thirst (§112), không Quest (§113), survival-action/Blood Moon (§116), nhiều Zimbo hành vi khác nhau (§117), ngày/đêm+weather (§119), một môi trường chính/Biome sau (§120). Scope chưa phải hệ thống đã code/test Unity; không sửa main/gameplay/roadmap.

**[CẬP NHẬT Q123]** Người dùng chốt Crafting rộng HouseCell/sinh tồn/công cụ/vũ khí/trang bị/nâng cấp, không tự coi thẻ hiếm cũng craft được. Xem Context §EZ và GDD §123.

## EZ. Q123 — Crafting rộng trong V1; yêu cầu chuyển hồ sơ AI về tiếng Việt (31/10/2026)

**[PHẠM VI V1 ĐÃ CHỐT]** Người dùng nói **“GDD câu 123: V1 có hệ thống Crafting rộng gồm HouseCell, đồ sinh tồn, công cụ, vũ khí, trang bị và nâng cấp.”** Đây là quyết định cấp hệ thống, **không** giới hạn chế tạo vào riêng HouseCell. Các nhóm gồm cấu kiện HouseCell, vật phẩm sinh tồn, công cụ, vũ khí, trang bị và nâng cấp, có thể dùng tài nguyên từ Loot và khai thác chọn lọc (§122). **[CHƯA CHỐT]** danh sách item, recipe, loại nguyên liệu, trạm chế tạo, cấp bậc, thời gian chế tạo, loại nâng cấp cụ thể, cân bằng. §107 vẫn xác nhận thẻ nâng cấp từ XP lên cấp hoặc thẻ hiếm tìm trên thế giới, **không tự suy ra mọi thẻ được chế tạo**. Chưa có bằng chứng hệ Crafting rộng đã code/test.

**[YÊU CẦU NGÔN NGỮ TRỰC TIẾP]** Người dùng ghi chú **“sao các file ở ai context của tôi khi nào mà lại chuyển sáng tiếng anh vậy? sửa ngay và cập nhật vào quy tắt mà không làm sai lệch nội dung”**. Nguyên nhân: những đoạn bàn giao trước do AI tự ghi tiếng Anh trong Project Context; GitHub không tự dịch. Đã cập nhật `AI_PROJECT_WORKING_RULES.md` §2A: **mọi văn xuôi/tiêu đề/bàn giao trong tài liệu AI phải dùng tiếng Việt có dấu**, ngoại trừ những tên kỹ thuật, đường dẫn, mã, log, trích dẫn cần giữ nguyên; khi chuyển các phần cũ phải bảo toàn thông số, quyết định, điều chưa chốt và trạng thái kiểm thử. **Không được tự rút mất thông tin để đổi ngôn ngữ**. Khi chưa dịch hết phải nói rõ.

**[CÂU HỎI TIẾP THEO — Q124 CHƯA TRẢ LỜI]** Sau khi khai thác hoặc Loot, các nguồn tài nguyên **A. Tái sinh theo thời gian**, **B. Cạn tại điểm đã lấy**, **C. Kết hợp nguồn tái sinh và nguồn không tái sinh**, hoặc **Chưa quyết định / Khác / ghi chú**? Không hỏi từng prefab, tỉ lệ hay thời gian. Giữ §118 Chunk stream vô hạn cùng §114 nhiều World Save độc lập khi thiết kế trạng thái nguồn.

**Trạng thái:** GDD v0.111, chưa phải GDD v1.0. Đây là thiết kế, không phải code/test. Chỉ cập nhật GDD, Context và Working Rules trên `ai-context`, không đụng `main`/code/roadmap.

## FA. Q124 — Cây trồng lại bằng mầm, đá/kim loại tái tạo ngẫu nhiên gần nguồn cũ (31/10/2026)

**[GDD V0.112 §124 — NGƯỜI DÙNG ĐÃ CHỐT]** Chọn **Khác**, ghi chú nguyên văn: **“với cây thì sẽ cần trồng lại mầm cây, đá và kim loại thì xuất hiện ngẫu nhiên trên bản đồ và sẽ phục hồi ở 1 vị trí ngẫu nhiên gần chỗ cũ. tương ứng với các cây, đá, các thùng kim loại, vật kim loại,...”**. Ưu tiên ý này hơn ba đáp án tái sinh/cạn/hỗn hợp của Q124.

- **Cây**: Sau khai thác, muốn có cây mới thì **trồng lại mầm cây**; không gán cơ chế tự phục hồi cây tại đúng nguồn cũ như đá/kim loại. Nguồn mầm, cách trồng, tốc độ lớn **chưa quyết**.
- **Đá và nguồn kim loại** (thùng kim loại/vật kim loại khai thác được): xuất hiện ngẫu nhiên trên map; sau khi lấy, có thể tái tạo **ở vị trí ngẫu nhiên GẦN vị trí cũ**, không mặc định cùng tọa độ hoặc vùng bất kỳ rất xa. Chưa có thời gian/bán kính/điều kiện va chạm/tỉ lệ/nơi cụ thể.
- **Ranh giới**: §122 chỉ Loot và khai thác **có chọn lọc**; decor khác không phá. Không hiểu mọi thùng/vật kim loại đều là tài nguyên, không suy ra mọi loại Loot khác tự tái sinh. World §118 dùng Chunk prefab thủ công theo seed và stream, chỉ nguồn tài nguyên động có luật ngẫu nhiên riêng. Save/Load §§114–115 phải ngăn nhân đôi/reset khi unload/reload Chunk, giữ trạng thái theo từng World; chưa chốt kỹ thuật và **chưa code/test Unity**.
- **Quy tắc cân bằng**: số/thời gian khi triển khai phải Inspector-editable (§77), không tự chốt giá trị.
- **Q125 ĐÃ TRẢ LỜI, XEM §FB**: mầm cây đến từ cả khai thác/thu hoạch cây và Loot. Ở thời điểm Q124 trước đó câu hỏi này còn mở; nay đã được giải đáp.

**Phạm vi commit:** chỉ GDD và hồ sơ này trên `ai-context`; không đổi `AI_PROJECT_WORKING_RULES.md` vì không có yêu cầu đổi luật mới, không sửa `main`, code, prefab hoặc roadmap.

## FB. Q125 — Mầm cây thu từ cây và tìm trong Loot (31/10/2026)

**[GDD v0.113 §125 — ĐÃ CHỐT]** Người dùng trả lời **“GDD câu 125: C”**. Trong bộ lựa chọn của câu 125, **C = Cả hai nguồn**: mầm cây **có thể được nhận khi khai thác/thu hoạch cây**, và **cũng có thể tìm thấy trong Loot** của thế giới.

- **Bảo toàn Q124**: người chơi cần **trồng mầm** để có cây mới; đá và nguồn kim loại khai thác được **tái tạo ở vị trí ngẫu nhiên gần nơi cũ**. Decor không khai thác tiếp tục không phá được (§122). Không hiểu câu 125 là cơ chế cây tự mọc lại.
- **Chưa chốt**: tỉ lệ/số mầm, kiểu cây hoặc nơi Loot có mầm, loại mầm, thời gian lớn và việc cây cần chăm sóc; không tự gán giá trị. Số cân bằng sau này phải chỉnh Unity Inspector (§77). Save/Load trạng thái tài nguyên theo World và Chunk cần nhất quán (§§114–115,118).
- **Tình trạng thực tế**: mới chốt thiết kế GDD V1, **chưa xác nhận đã code/compile/test trong Unity**.
- **Q126 đã trả lời — xem §FC**: chọn C, cây tự lớn theo thời gian; tưới nước/chăm sóc chỉ giúp tăng tốc, không bắt buộc.

**Đã được phép cập nhật**: chỉ GDD + Project Context trên `ai-context`; không thay đổi `AI_PROJECT_WORKING_RULES.md` nếu không có yêu cầu đổi luật, không ghi `main` hoặc bất kỳ nhánh gameplay nào.

## FC. Q126 — Cây tự lớn; tưới/chăm sóc giúp tăng tốc (31/10/2026)

**[GDD v0.114 §126 — ĐÃ CHỐT]** User trả lời **“GDD câu 126: C”**. Đáp án C của câu 126 là **cây tự phát triển theo thời gian sau khi trồng mầm**, và **tưới nước/chăm sóc sẽ giúp cây phát triển nhanh hơn**. Không yêu cầu chăm sóc mới có thể lớn; không suy ra hệ thống cây bị chết hoặc ngừng lớn nếu thiếu chăm sóc.

- **Giữ các quyết định trước**: §124 cây khai thác phải **trồng lại mầm**, đá và kim loại xuất hiện lại **ngẫu nhiên gần nguồn cũ**; §125 mầm cây đến từ **khai thác/thu hoạch cây và Loot**. Decor không tương tác không phải nguồn khai thác (§122).
- **Chưa chốt**: thời gian/các giai đoạn cây phát triển, cách tưới/chăm sóc, hiệu quả tăng tốc, nguồn nước, điều kiện trồng, tương tác thời tiết và nguy cơ cây hỏng. Không tự đưa ra thông số hoặc cơ chế; nếu code số cân bằng phải chỉnh Inspector theo §77.
- **Phụ thuộc Save/Chunk**: §118 Chunk prefab theo seed được load/unload và §§114–115 nhiều World autosave/manual, trạng thái cây cần được lưu riêng theo World; chưa có thiết kế kỹ thuật chính thức hoặc test Unity.
- **Q127 đã trả lời — xem §FD**: HP mất dần bắt đầu khi đói/khát cạn cùng lúc Player đi chậm và màn hình tối dần; ghi chú người dùng ưu tiên hơn lựa chọn C gốc (không áp dụng trì hoãn HP mất).

**Phạm vi**: Chỉ sửa GDD và Project Context trên `ai-context`. Không sửa `AI_PROJECT_WORKING_RULES.md` khi user chưa yêu cầu cập nhật luật, không đụng `main`/gameplay/prefab/roadmap. Chưa code/test hệ cây.

## FD. Q127 — Đói hoặc khát cạn gây mất HP, đi chậm, màn hình tối dần (31/10/2026)

**[GDD v0.115 §127 — ĐÃ CHỐT]** Người dùng trả lời nguyên văn: **“GDD câu 127: C. Ghi chú: Mất HP dần — Player bắt đầu mất máu theo thời gian khi đói hoặc khát cạn. và có thêm hiệu ứng đi chậm và màn hình tồi dần”**. Cần **ưu tiên ghi chú hơn nội dung C gốc**: **ngay khi Hunger HOẶC Thirst cạn**, Player **mất HP dần theo thời gian**, **di chuyển chậm** và **màn hình tối dần**, diễn ra đồng thời; **KHÔNG** ép có giai đoạn debuff trước rồi mới bắt đầu mất HP nếu kéo dài. “Tồi dần” tạm hiểu “tối dần” theo ngữ cảnh; không tự chọn loại post-processing hoặc hiệu ứng camera cụ thể.

- **Đã chốt**: cả ba hiệu ứng trên thuộc hành vi sinh tồn của Player khi đói/khát cạn (§112); chỉ một chỉ số cạn cũng kích hoạt.
- **Chưa chốt**: mức mất HP theo thời gian, tỉ lệ đi chậm, cường độ và tiến triển tối màn hình, cộng dồn nếu cả hai cạn, cách hủy debuff, tự hồi HP hay yêu cầu điều trị khác, mọi con số cân bằng (Inspector-editable theo §77). Không mặc định có bất kỳ khoảng thời gian chờ nào trước khi mất HP.
- **Tình trạng triển khai**: GDD V1 đang được thiết kế; chưa xác nhận code, compile, chạy hoặc test hệ thống Hunger/Thirst và suy yếu trên Unity. Giữ nguyên các quy tắc GDD khác và phân biệt trạng thái hiện tại với mục tiêu.
- **Q128 đã trả lời — xem §FE**: người dùng chọn C và xác định ăn/uống chỉ hồi ít HP, giới hạn khoảng 50% Max HP; băng gạc dùng để hồi thêm. Không gán lựa chọn hồi tự động đầy HP.

**Phạm vi ghi**: chỉ GDD và Project Context trên nhánh `ai-context`; không đổi quy tắc `AI_PROJECT_WORKING_RULES.md`, `main`, code gameplay, asset, prefab hoặc roadmap.

## FE. Q128 — Ăn uống chỉ hồi HP ít đến khoảng 50% MaxHP; băng gạc để hồi thêm (31/10/2026)

**[GDD v0.116 §128 — NGƯỜI DÙNG ĐÃ CHỐT C + GHI CHÚ]** Nguyên văn: **“GDD câu 128: C. Ghi chú: nếu chỉ ăn uống lại thì chỉ hồi máu ít và khoảng tối đa 50% chỉ khi dùng băng gạt thì mới hồi máu thêm”**. Đây là quyết định về việc Player **hồi một ít HP thông qua ăn/uống**, **giới hạn hồi HP theo cách đó ở khoảng 50% MaxHP**, và **cần băng gạc để hồi tiếp vượt giới hạn từ ăn/uống**. Đọc “băng gạt” là băng gạc, nhưng giữ trích dẫn nguyên văn. Không suy ra ăn/uống hồi HP đầy hoặc giảm Max HP xuống 50%.

- **Trần hồi từ ăn/uống**: khoảng **50% Max HP** làm giá trị cân bằng mặc định, phải chỉnh được trong Unity Inspector (§77). Đây là giới hạn của **nguồn hồi HP từ ăn/uống**, không phải giới hạn HP tối đa của Player hoặc của tác dụng băng gạc.
- **Băng gạc**: có tác dụng hồi HP **thêm** bên ngoài mức chỉ ăn/uống có thể hồi; cách hồi (ngay/dần/kết hợp), lượng HP, recipe, cách có item, điều kiện và thao tác sử dụng **chưa quyết định**. Không khẳng định một băng gạc hồi đầy.
- **Giữ §127**: lúc đói **hoặc** khát cạn thì **mất HP dần ngay**, **đi chậm**, **màn hình tối dần**; khi người chơi ăn/uống, thời điểm hiệu ứng chấm dứt và việc hồi máu chi tiết chưa được chốt.
- **Trạng thái**: thiết kế V1, **chưa có xác nhận đã code, compile, chạy hoặc test**. Không suy ra mọi loại thực phẩm đều hồi HP bằng nhau, HP hồi tức thì, hoặc tác dụng từ băng gạc thay thế việc giải quyết Hunger/Thirst.
- **Q129 đã trả lời — xem §FF**: chọn A, băng gạc tăng HP ngay khi sử dụng; không phải hồi dần theo thời gian. Chưa quyết lượng HP hồi.

**Phạm vi ghi**: chỉ GDD và Project Context trên `ai-context`. Không sửa `AI_PROJECT_WORKING_RULES.md` vì user không yêu cầu đổi quy tắc chung, không sửa `main`, code Unity, asset, prefab hoặc roadmap.

## FF. Q129 — Băng gạc hồi một lượng HP ngay khi dùng (31/10/2026)

**[GDD v0.117 §129 — ĐÃ CHỐT]** User trả lời **“GDD câu 129: A”**. Lựa chọn A của Q129 tương ứng với **HP được hồi ngay lập tức khi Player sử dụng băng gạc thành công**, không có đợt hồi HP kéo dài theo thời gian từ lần sử dụng ấy.

- **Quan hệ với Q127–Q128:** Đói hoặc khát cạn gây mất HP dần, đi chậm, màn hình tối dần; chỉ ăn/uống giúp hồi ít HP và bị giới hạn **khoảng 50% Max HP**; băng gạc có thể hồi thêm HP **vượt giới hạn của ăn/uống**, nhưng không mặc định hồi đầy HP bằng một lần dùng. Trần khoảng 50% là giá trị cân bằng chỉnh được trong Unity Inspector (§77), không phải giảm Max HP thật.
- **Chưa quyết định:** Mỗi băng gạc hồi bao nhiêu HP, item có phải tiêu hao ngay khi dùng, cooldown và hoạt ảnh, có thể dùng lúc di chuyển/bị tấn công/đói khát hay không, nguồn nhận băng gạc, công thức Crafting/Loot, giao diện và các giới hạn cân bằng khác. Không áp đặt cơ chế băng gạc sửa được chỉ số đói/khát.
- **Trạng thái:** Quyết định thiết kế V1; chưa có bằng chứng code, compile hoặc test trong Unity.
- **Q130 đã trả lời — xem §FG**: User chọn C, băng gạc có cả hai nguồn Crafting và Loot; chưa có recipe hoặc loot table cụ thể.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên `ai-context`; không sửa `AI_PROJECT_WORKING_RULES.md` khi chưa được yêu cầu, không cập nhật code/asset/prefab/roadmap hoặc `main`.

## FG. Q130 — Băng gạc từ Crafting và Loot (31/10/2026)

**[GDD v0.118 §130 — ĐÃ CHỐT]** Người dùng trả lời **“GDD câu 130: C”**. Phương án C trong Q130: **băng gạc có thể được chế tạo từ nguyên liệu qua hệ Crafting** và **có thể tìm thấy từ Loot trong thế giới**. Đây là hai nguồn cùng tồn tại trong V1, không chỉ một.

- **Crafting:** Thuộc hệ chế tạo rộng §123 đã chốt. **Chưa quyết định** recipe, nguyên liệu, trạm chế tạo, cấp/điều kiện và thời gian chế tạo.
- **Loot:** Băng gạc có thể xuất hiện từ các nguồn Loot phù hợp. **Chưa quyết định** địa điểm, nhóm container, số lượng, tỉ lệ rơi/tìm được hoặc độ hiếm. Không mặc định nguồn Loot tự tái tạo hoặc mọi container đều có.
- **Giữ Q127–129:** khi đói hoặc khát cạn, HP mất dần, đi chậm, màn hình tối dần; ăn/uống chỉ hồi ít tới **khoảng 50% Max HP** (mốc mặc định điều chỉnh Unity Inspector §77); băng gạc dùng thành công **hồi HP ngay**, có thể vượt mốc hồi từ ăn/uống. Chưa chốt thao tác cần thời gian/đứng yên trước khi áp dụng HP tức thì.
- **Chưa quyết định:** lượng HP mỗi băng, cách tiêu hao, thời gian/animation dùng, khả năng dùng lúc di chuyển hoặc đang bị tấn công, gián đoạn, cooldown và giới hạn.
- **Trạng thái:** quyết định **thiết kế gameplay V1**, không có xác nhận code/compile/test Unity hoặc prefab/asset đã tồn tại.
- **Q131 ĐÃ TRẢ LỜI — XEM §FH**: chọn A, dùng băng gạc và hồi HP ngay không cần đứng yên hay chờ thao tác băng bó; không tự suy ra các điều kiện dùng chưa duyệt.

**Phạm vi commit:** chỉ cập nhật `ZIMBO_GAME_DESIGN_DOCUMENT.md` và `ZIMBO_PROJECT_CONTEXT.md` trên `ai-context`, không sửa `AI_PROJECT_WORKING_RULES.md`, `main`, gameplay, assets/prefabs hoặc roadmap.

## FH. Q131 — Băng gạc dùng và hồi HP tức thì, không cần chờ băng bó (31/10/2026)

**[GDD v0.119 §131 — NGƯỜI DÙNG ĐÃ CHỐT]** User trả lời **“GDD câu 131: A”**, tức **dùng băng gạc ngay lập tức**, **không phải đứng yên** và **không phải chờ một giai đoạn thao tác băng bó** mới nhận HP. Kết hợp §129, **HP được hồi ngay** khi sử dụng băng gạc hợp lệ, không hồi theo thời gian sau lần dùng.

- **Giữ các quyết định đã duyệt:** §128 ăn/uống chỉ hồi ít HP tối đa **khoảng 50% MaxHP** từ nguồn này, mức % cân bằng chỉnh Inspector (§77); §130 băng gạc có hai nguồn **Crafting và Loot**; §127 đói hoặc khát cạn gây mất HP theo thời gian, đi chậm và màn hình tối dần.
- **Không suy ra thêm:** cooldown, số băng gạc tiêu hao, lượng HP hồi, có thể dùng ở mọi trạng thái hay đang bị tấn công, UI, keybind, recipe, điều kiện chế tạo hoặc mức loot; tất cả còn chưa quyết hoặc cần thiết kế. Băng gạc hồi HP không tự sửa chỉ số Hunger/Thirst.
- **Tình trạng thực tế:** quyết định thiết kế cho V1, **chưa được xác nhận đã code/test Unity**.
- **Q132 đã trả lời — xem §FI**: User chọn C, recipe cơ bản craft trong Inventory ở mọi nơi, nâng cao cần bàn/trạm phù hợp. Điều kiện học công thức chưa chốt.

**Phạm vi đồng bộ:** chỉ hai tài liệu GDD và Project Context trên `ai-context`; không thay đổi `AI_PROJECT_WORKING_RULES.md`, `main`, code/asset/prefab hay roadmap.

## FI. Q132 — Crafting cơ bản ở mọi nơi, nâng cao cần bàn/trạm (31/10/2026)

**[GDD v0.120 §132 — NGƯỜI DÙNG ĐÃ CHỐT]** Người dùng trả lời **“GDD câu 132: C”**. Phương án C của Q132 khẳng định **hệ chế tạo kết hợp**: **recipe cơ bản** có thể **chế tạo trực tiếp từ Inventory ở bất kỳ đâu**, không cần bàn chế tạo; **recipe nâng cao** chỉ chế tạo được ở **bàn hoặc trạm phù hợp**.

- **Phân biệt phạm vi:** Đây là luật về **nơi và yêu cầu trạm để craft**, không phải chốt **recipe nào** là cơ bản/nâng cao hay **cách mở khóa recipe**. Hệ V1 đã chốt rộng: HouseCell, sinh tồn, công cụ, vũ khí, trang bị và nâng cấp (§123); không mặc định tất cả item thuộc một nhóm đều cùng cấp. **Băng gạc** (§§128–131) đã có nguồn Crafting + Loot và hồi HP tức thì khi dùng, nhưng **chưa chốt** phải dùng trạm hay không.
- **Chưa chốt:** danh sách recipe, loại trạm chế tạo/cấp trạm, vật liệu, thời gian, phạm vi đặt trạm HouseCell, unlock, UI/UX; không mặc định công thức được mở bằng XP/thẻ (§107).
- **Trạng thái triển khai:** Đây là **thiết kế V1**, chưa xác nhận code, compile, test Unity. Các số cân bằng về sau chỉnh Inspector theo §77; giữ World/Chunk/Save (§§114–115,118) nếu triển khai trạm là đồ đặt trong thế giới.
- **Q133 đã trả lời — xem §FJ**: User chọn C, recipe cơ bản biết sẵn, recipe nâng cao phải khám phá và học trước khi chế tạo; không tự suy ra cách học cụ thể.

**Phạm vi ghi:** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không thay đổi `AI_PROJECT_WORKING_RULES.md`, `main`, code Unity, asset, prefab hoặc roadmap.

## FJ. Q133 — Công thức cơ bản biết sẵn; nâng cao cần khám phá và học (31/10/2026)

**[GDD v0.121 §133 — ĐÃ CHỐT]** User trả lời nguyên văn **“GDD câu 133: C”**. Phương án C: **công thức Crafting cơ bản được biết sẵn từ lúc bắt đầu**, trong khi **công thức nâng cao chỉ có thể chế tạo sau khi người chơi khám phá và học để mở khóa**.

- **Kết hợp Q132**: recipe cơ bản (đã biết) được chế tạo qua Inventory ở bất kỳ đâu không cần bàn/trạm; recipe nâng cao **vừa phải học**, **vừa phải dùng trạm/bàn tương ứng**. Chốt luật hai điều kiện riêng, không áp dụng quy tắc cấp độ/XP tự động mở khóa (§107) vì người dùng chưa nói.
- **Phạm vi**: §123 Crafting rộng HouseCell/sinh tồn/công cụ/vũ khí/trang bị/nâng cấp; chưa chốt recipe nào thuộc loại nào, băng gạc (§§129–131) cơ bản hay nâng cao hoặc các recipe cụ thể. Không tự coi thẻ nâng cấp hiếm là đồ craft được.
- **Chưa quyết định**: công thức nâng cao khám phá/học từ đâu, có cần tài liệu trong Loot, thu thập vật liệu, hoạt động khác, recipe có lưu theo từng World hay không, UI và điều kiện unlock. Cần lưu trạng thái học công thức phù hợp quy tắc World Save (§§114–115), nhưng thiết kế lưu cụ thể chưa quyết.
- **Tình trạng thực tế**: mới chốt **thiết kế V1**, chưa có xác nhận đã code, compile, chạy hoặc test Crafting Unity. Những số cân bằng khi triển khai theo §77 phải chỉnh Inspector.
- **Q134 đã trả lời — xem §FK**: User chọn Khác và xác nhận recipe cấp cao hơn được mở khi chế tạo thành công vật phẩm có liên quan; không mặc định tài liệu Loot hoặc nhặt vật liệu mới là nguồn mở khóa.

**Phạm vi ghi:** Chỉ GDD và Project Context trên `ai-context`; không thay đổi `AI_PROJECT_WORKING_RULES.md`, `main`, code Unity, prefab, asset hoặc roadmap.

## FK. Q134 — Mở khóa recipe nâng cao nhờ chế tạo vật phẩm liên quan (31/10/2026)

**[GDD v0.122 §134 — ĐÃ CHỐT PHƯƠNG ÁN KHÁC]** User trả lời **“GDD câu 134: Khác. Ghi chú: khi chế tạo ra một thứ gì đó liên quan tới các công thức cao hơn thì mở khoá nó.”** Đây là **cơ chế khám phá recipe cao hơn thông qua việc chế tạo thành công vật phẩm có liên quan**, KHÔNG phải lựa chọn tìm sách/bản vẽ qua Loot, nhận công thức chỉ từ nhặt nguyên liệu, hay mặc định kết hợp hai cách ấy.

- **Giữ Q132–133:** recipe **cơ bản đã biết sẵn**, chế tạo ở bất kỳ đâu qua Inventory; recipe **nâng cao** cần **mở khóa qua Crafting liên quan** rồi vẫn phải dùng **bàn/trạm chế tạo phù hợp**. Đây là hai điều kiện khác nhau; chỉ sở hữu nguyên liệu hoặc tới trạm không được tự động coi là đã mở recipe.
- **Chưa chốt:** cụ thể vật phẩm nào mở những recipe nào, quan hệ chuỗi/nhánh, số lượng điều kiện Crafting, màn hình thông báo, xử lý recipe không có tiền nhiệm; kiến thức đã mở có dùng chung qua các World Save không. Không bịa recipe, tên nguyên liệu hay nguồn unlock khác.
- **Trạng thái:** chỉ quyết định gameplay thiết kế V1; **chưa có xác nhận đã code/compile/test Unity**. Khi triển khai phải bảo toàn trạng thái unlock theo Save/Load (§§114–115), cấu hình các số cân bằng qua Inspector (§77).
- **Q135 đã trả lời — xem §FL**: User chọn A, mỗi World Save có tiến trình học công thức nâng cao riêng. World mới mở lại, World cũ giữ nguyên kiến thức đã học.

**Phạm vi cập nhật:** chỉ GDD và Project Context trên `ai-context`; không chỉnh sửa `AI_PROJECT_WORKING_RULES.md`, `main`, gameplay, assets, prefab hoặc roadmap.

## FL. Q135 — Recipe nâng cao đã mở khóa lưu riêng từng World Save (31/10/2026)

**[GDD v0.123 §135 — NGƯỜI DÙNG ĐÃ CHỐT]** User trả lời **“GDD câu 135: A”**. Đây là phương án **công thức nâng cao đã học/mở khóa chỉ được lưu trong đúng World Save của nó**, không dùng chung giữa tất cả World và không tự chọn kế thừa khi tạo World mới.

- **World mới**: chỉ biết sẵn các recipe cơ bản (§133); công thức nâng cao **phải chế tạo vật phẩm liên quan để mở khóa lại** (§134). Giữ §132: dù đã mở vẫn phải tới đúng bàn/trạm mới craft recipe nâng cao.
- **World cũ**: khi Load lại World đã chơi, các recipe nâng cao từng mở ở World đó **phải được giữ lại**, tương thích nhiều World và auto/manual save (§§114–115). Không reset khi đổi World và không tự nhân bản kiến thức sang World khác. Chưa xác nhận giải pháp kỹ thuật về Save hoặc trạng thái thực thi.
- **Chưa chốt**: cấu trúc lưu danh sách recipe, chính sách với bản sao slot Save, UI recipe chưa mở, hiển thị cây tiến trình, mapping vật phẩm–recipe; không tự áp dụng những cơ chế chưa được duyệt.
- **Trạng thái**: thiết kế GDD V1, **chưa code/compile/test Unity**. Không sửa code gameplay.
- **Q136 ĐÃ TRẢ LỜI — XEM §FM**: User chọn A, recipe nâng cao chưa mở hoàn toàn không hiện trong danh sách Crafting; công thức chỉ xuất hiện sau khi mở khóa.

**Phạm vi cập nhật**: chỉ hai tài liệu GDD + Project Context trên `ai-context`; không sửa `AI_PROJECT_WORKING_RULES.md`, `main`, code, prefab, asset hoặc roadmap.


## FM. Q136 — Ẩn hoàn toàn recipe nâng cao chưa mở khóa (31/10/2026)

**[GDD v0.124 §136 — ĐÃ CHỐT]** User trả lời **“GDD câu 136: A”**: danh sách Crafting **không hiển thị công thức nâng cao chưa học**, kể cả ô khóa hoặc hình bóng. Sau khi chế tạo thành công vật phẩm liên quan để mở khóa (§134), công thức mới xuất hiện. Công thức đã học lưu riêng theo World (§135); recipe nâng cao cần trạm phù hợp (§132), recipe cơ bản biết sẵn (§133).

**[CHƯA CHỐT]** Cách thông báo recipe vừa mở, UI sau khi unlock, tên/nhánh recipe cụ thể. Đây chỉ là thiết kế V1, chưa có code/compile/test Unity.

**Q137 ĐÃ TRẢ LỜI — XEM §FN:** Chọn A, hiện thông báo nhỏ với tên công thức vừa mở, không tạm dừng gameplay, không cần đóng hộp thoại.

**Phạm vi cập nhật:** Chỉ GDD + Project Context trên `ai-context`; không sửa `AI_PROJECT_WORKING_RULES.md`, `main`, code, prefab, asset hoặc roadmap.

## FN. Q137 — Thông báo nhỏ không gián đoạn gameplay khi mở recipe mới (31/10/2026)

**[GDD v0.125 §137 — ĐÃ CHỐT]** User trả lời **“GDD câu 137: A”**. Khi người chơi **mở khóa thành công một công thức Crafting mới**, game **hiện thông báo nhỏ trên màn hình cùng tên recipe vừa mở**, **không tạm dừng hoặc gián đoạn gameplay** và không yêu cầu bấm đóng modal.

- **Giữ các quyết định trước:** recipe nâng cao mở từ Crafting thành công vật phẩm có liên quan (§134); recipe chưa mở ẩn hoàn toàn khỏi danh sách (§136), sau khi mở mới hiện; trạng thái mở lưu riêng mỗi World (§135); recipe nâng cao còn cần trạm (§132). Không tự hiển thị bản vẽ/recipe bí mật trước khi mở.
- **Chưa chốt:** vị trí hiện notification, thời gian, âm thanh/animation, xử lý khi mở nhiều recipe một lúc, có badge mới trong UI Crafting hay không. Không chốt giao diện chi tiết và giá trị số.
- **Trạng thái:** quyết định thiết kế V1, chưa có xác nhận code/compile/test Unity. Mọi số cân bằng về sau chỉnh Unity Inspector (§77).
- **Q138 đã trả lời — xem §FO**: User chọn C; recipe cơ bản hoàn thành tức thì, recipe nâng cao cần thời gian Crafting. Thời gian sử dụng băng gạc vẫn tức thì theo §131.

**Phạm vi cập nhật:** chỉ GDD và Project Context trên `ai-context`, không sửa `AI_PROJECT_WORKING_RULES.md`, `main`, code, gameplay asset, prefab hoặc roadmap.

## FO. Q138 — Chế tạo cơ bản tức thì, chế tạo nâng cao cần thời gian (31/10/2026)

**[GDD v0.126 §138 — ĐÃ CHỐT]** Người dùng trả lời nguyên văn **“GDD câu 138: C”**. Đây là luật **hai cơ chế thời gian cho Crafting V1**: **recipe cơ bản hoàn thành ngay**, còn **recipe nâng cao mất thời gian chế tạo** khi đủ nguyên liệu và điều kiện.

- **Recipe cơ bản:** biết sẵn từ đầu (§133), chế tạo ngay trong Inventory ở bất kỳ đâu, không cần trạm (§132), **không cần chờ thời gian sản xuất** sau khi Craft thành công.
- **Recipe nâng cao:** phải được mở bằng chế tạo vật phẩm liên quan (§134), sau đó dùng **bàn/trạm phù hợp** (§132) và **cần thời gian để hoàn thành**; chưa chốt thời gian cụ thể hoặc cách đo tiến độ, có phải chờ bên trạm hay không.
- **Giữ các luật liên quan:** công thức nâng cao đã mở lưu riêng từng World (§135), chưa mở ẩn hoàn toàn (§136), lúc mở công thức mới có thông báo nhỏ không dừng gameplay (§137). Không nhầm thời gian chế tạo với **thời gian sử dụng băng gạc**, vốn đã chốt tức thì (§131).
- **Chưa chốt:** thời gian theo recipe, hàng đợi, nhiều sản phẩm, hủy Craft/hoàn nguyên nguyên liệu, lấy thành phẩm, cách tiến độ khi Player rời trạm, khi Chunk bị unload, hoặc Save/Load, cũng như recipe cụ thể thuộc mỗi nhóm. Các giá trị cân bằng phải **có thể chỉnh Unity Inspector** (§77), nhưng không gán số mặc định.
- **Tình trạng triển khai:** Đây là quyết định thiết kế V1; **chưa có xác nhận code, compile, chạy hoặc test Unity**. Thiết kế cần nhất quán với World Save và Chunk streaming (§§114–115,118) trong tương lai.
- **Q139 đã trả lời — xem §FP**: chọn B, Player có thể rời trạm, Crafting nâng cao vẫn tiếp tục.

**Phạm vi commit:** chỉ cập nhật GDD và Project Context trên `ai-context`; không sửa `AI_PROJECT_WORKING_RULES.md`, `main`, code gameplay, prefab, asset hoặc roadmap.


## FP. Q139 — Trạm tiếp tục Crafting khi Player rời đi (31/10/2026)

**[GDD v0.127 §139 — NGƯỜI DÙNG ĐÃ CHỐT B]** Nguyên văn: **“GDD câu 139: B”**. Player **có thể rời xa trạm chế tạo sau khi bắt đầu Crafting nâng cao**, quá trình **vẫn tiếp tục** mà không cần Player đứng gần. Giữ §138: công thức cơ bản tức thì, nâng cao cần thời gian; §132: nâng cao cần đúng trạm.

**[CHƯA CHỐT]** Cách tiến độ tồn tại khi Chunk chứa trạm unload, khi Save/Load hoặc thoát World/game; hoạt động offline, hàng đợi, hủy, cách nhận thành phẩm; không suy ra trạm tiếp tục chế tạo khi tắt game. Cần tương thích World Save/Chunk streaming (§§114–115,118), thông số cân bằng điều chỉnh Inspector (§77). Đây là quyết định thiết kế, chưa có code/test Unity.

**Q140 ĐÃ TRẢ LỜI — XEM §FQ**: chọn B; thành phẩm giữ tại trạm và Player quay lại nhận; không tự chuyển vào Inventory.

**Phạm vi:** Chỉ GDD và Project Context trên `ai-context`, không sửa `main`, code, prefab, asset hoặc roadmap.

## FQ. Q140 — Thành phẩm Crafting nâng cao ở trạm chờ Player nhận (31/10/2026)

**[GDD v0.128 §140 — NGƯỜI DÙNG ĐÃ CHỐT B]** Người dùng trả lời **“GDD câu 140: B”**. Sau khi trạm hoàn tất Crafting nâng cao, **thành phẩm được lưu tại trạm để Player quay lại lấy**, không tự động gửi vào Inventory khi hoàn thành.

- **Giữ §§138–139**: Crafting cơ bản tức thì trong Inventory; nâng cao cần thời gian ở trạm. Player được rời trạm trong khi Crafting vẫn tiếp tục, nhưng **sản phẩm hoàn thành phải được nhận tại trạm**. Chưa chốt số ô lưu sản phẩm.
- **Chưa quyết định**: sức chứa đầu ra của trạm, Inventory đầy khi đến lấy, nhiều công việc đang chờ/đang làm, thông báo hoàn tất, trạm bị phá hủy, Chunk unload, Save/Load, cách trạm giữ thành phẩm lâu dài. Không mặc định nhận từ xa hay rơi thành phẩm ra đất.
- **Tình trạng**: thiết kế gameplay V1; chưa xác nhận đã lập trình, biên dịch hay kiểm thử Unity. Cần tính đến World Save và Chunk stream (§§114–115,118).
- **Q141 đã trả lời — xem §FR:** User chọn A; một trạm chỉ làm một công việc đang chạy, không có hàng đợi hoặc chế tạo song song; chưa chốt quy tắc lấy thành phẩm trước khi bắt đầu công việc mới.

**Phạm vi:** chỉ GDD và Project Context trên `ai-context`; không cập nhật `AI_PROJECT_WORKING_RULES.md`, `main`, code, prefab, asset hoặc roadmap.

## FR. Q141 — Mỗi trạm Crafting nâng cao chỉ xử lý một công việc tại một thời điểm (31/10/2026)

**[GDD v0.129 §141 — ĐÃ CHỐT]** User trả lời **“GDD câu 141: A”**. Mỗi trạm Crafting nâng cao **chỉ được thực hiện một công việc tại một thời điểm**, **không hỗ trợ hàng đợi công việc hoặc xử lý song song**. Khi công việc hiện tại còn đang thực hiện, không bắt đầu công việc tiếp theo trên cùng trạm.

- **Giữ §§138–140:** Crafting cơ bản hoàn tất tức thì; Crafting nâng cao cần thời gian, Player **có thể rời trạm** mà tiến trình vẫn tiếp tục; khi hoàn thành, **thành phẩm nằm tại trạm**, Player phải quay lại lấy.
- **Chưa chốt:** Thành phẩm chưa lấy có chặn công việc mới hay không, dung lượng thành phẩm, hủy công việc, xử lý Chunk unload/Save Load, lúc Inventory đầy. **Một công việc đang chạy** không tự đồng nghĩa **một ô thành phẩm**.
- **Tình trạng:** Quyết định thiết kế V1, chưa có xác nhận đã code/compile/test Unity; khi triển khai tham số cân bằng phải điều chỉnh qua Inspector (§77).
- **Q142 đã chốt — xem §FS:** phải lấy thành phẩm trước khi bắt đầu công việc Crafting mới tại trạm.

**Phạm vi:** chỉ GDD và Project Context trên `ai-context`, không sửa `main`, code, asset, prefab hoặc roadmap.

## FS. Q142 — Phải lấy thành phẩm trước khi Crafting tiếp (31/10/2026)

**[GDD v0.130 §142 — A]** User: **“GDD câu 142: A”**. Trạm Crafting nâng cao đã hoàn tất một công việc nhưng chưa được nhận thành phẩm thì **không thể bắt đầu công việc mới**. Player **phải quay lại trạm lấy thành phẩm cũ trước**. Giữ §139: được rời trạm trong lúc Crafting; §140: thành phẩm ở trạm; §141: một công việc mỗi lần, không hàng đợi hoặc song song.

**[CHƯA CHỐT]** Cách nhận khi Inventory đầy, sức chứa trạm, thông báo hoàn tất, lưu trạng thái khi Chunk unload hoặc Save/Load, trạm bị phá hủy. Chỉ thiết kế V1, chưa xác nhận triển khai/test Unity.

**[Q143 ĐÃ TRẢ LỜI — XEM §FT]** User chọn B: không thông báo hoàn tất Crafting từ xa; Player quay lại trạm kiểm tra. Quy tắc thông báo mở khóa recipe (§137) không đổi.

**Phạm vi:** chỉ hai tài liệu AI trên `ai-context`, không sửa `main` hoặc code/asset/roadmap.

## FT. Q143 — Không thông báo hoàn tất Crafting nâng cao từ xa (31/10/2026)

**[GDD v0.131 §143 — ĐÃ CHỐT PHƯƠNG ÁN B]** User trả lời **“GDD câu 143: B”**. Khi Crafting nâng cao hoàn tất lúc Player đang ở xa, **không hiện notification hoàn tất trên màn hình từ xa**. Player **phải quay lại trạm để kiểm tra và nhận thành phẩm**, không tự nhận vào Inventory.

- **Giữ Q139–142:** Player rời trạm sau khi bắt đầu chế tạo, tiến trình vẫn chạy; thành phẩm giữ tại trạm; chỉ một công việc đang chạy cho mỗi trạm, không queue/song song; phải lấy thành phẩm trước khi bắt đầu công việc tiếp theo.
- **Giữ Q137:** Sự kiện **mở khóa công thức mới** vẫn có notification nhỏ trên màn hình không dừng game. **Không đồng nhất** nó với thông báo **hoàn tất quá trình Crafting**.
- **Chưa chốt:** trạm hiển thị trạng thái hoàn tất như thế nào khi Player quay lại, tiến trình khi Chunk unload, Save/Load và tắt World/game, tình huống Player đứng cạnh trạm khi việc hoàn tất. Không phát minh icon/hiệu ứng UI hay cách lưu mới.
- **Tình trạng triển khai:** chỉ quy tắc thiết kế V1, chưa xác nhận đã code/test Unity.
- **Q144 đã trả lời — xem §FU:** chọn A; Chunk vẫn unload bình thường nhưng Crafting đang chạy tiếp tục tính tiến độ trong World đang chơi; chuyện thoát World/tắt game chưa chốt.

**Phạm vi ghi:** chỉ GDD và Project Context trên `ai-context`; không chỉnh `AI_PROJECT_WORKING_RULES.md`, `main`, gameplay, code, prefab, asset hoặc roadmap.

## FU. Q144 — Trạm Crafting tiếp tục tiến độ khi Chunk unload (01/11/2026)

**[GDD v0.132 §144 — ĐÃ CHỐT A]** User trả lời **“GDD câu 144: A”**. Khi Player đi xa khỏi trạm Crafting nâng cao, **Chunk chứa trạm vẫn có thể unload bình thường**, nhưng **tiến độ chế tạo tiếp tục trong World đang chơi**, không buộc giữ GameObject/Chunk loaded chỉ vì đang có công việc.

- **Yêu cầu hành vi:** Lúc Chunk được load trở lại, tiến độ hoặc trạng thái hoàn thành và thành phẩm cần được khôi phục đúng tại trạm; không được mất công việc/thành phẩm chỉ do Chunk streaming. **Chưa chốt** cách lưu thông tin hoặc thuật toán đếm giờ.
- **Giữ §§139–143:** Player có thể rời trạm; thành phẩm hoàn thành giữ tại trạm chờ nhận; trạm một công việc, phải lấy thành phẩm trước khi Craft tiếp; **không hiện thông báo hoàn tất từ xa**. Recipe được mở khóa mới vẫn có thông báo nhỏ riêng (§137).
- **Giới hạn quyết định:** Q144 chỉ xác nhận tiến trình khi **World đang chơi**, không quyết định việc chạy Crafting khi thoát World, đóng game hoặc offline. Chưa chốt xử lý Save/Load, trạm bị phá hủy, UI tiến độ. Khi triển khai phải tương thích World/Chunk/Save (§§114–115,118) và Inspector (§77).
- **Trạng thái:** Thiết kế GDD V1, chưa được xác nhận đã code/compile/test Unity.
- **Q145 đã trả lời — xem §FV:** chọn A, lưu và tạm dừng Crafting khi thoát World/tắt game, tiếp tục từ tiến độ đã lưu khi vào lại.

**Phạm vi:** Chỉ GDD và Project Context trên `ai-context`; không sửa `AI_PROJECT_WORKING_RULES.md`, `main`, gameplay, code, prefab, asset hoặc roadmap.

## FV. Q145 — Quy tắc Crafting theo chế độ chơi: chơi đơn pause, multiplayer vẫn chạy nếu còn Player (01/11/2026)

**[GDD v0.134 §145 — ĐÍNH CHÍNH TỪ A SANG KHÁC + GHI CHÚ]** Lần đầu User chọn **“GDD câu 145: A”**. Sau đó User **sửa chính câu 145** bằng câu trả lời mới: **“GDD câu 145: Khác. Ghi chú: tuỳ theo chơi đơn hay nhiều người nếu chơi đơn thì pause và lưu tiến độ còn nhiều người thì nếu còn người chơi thì vãn tiếp tục chạy”**. **Chỉ dẫn mới có ưu tiên**, không được ghi thành A áp dụng cho toàn bộ World, cũng không được tính là câu 146.

- **[ĐÃ CHỐT — CHƠI ĐƠN]** Player thoát World/tắt game thì **lưu và tạm dừng** tiến độ Crafting nâng cao, khi vào lại **cùng World Save** tiếp tục từ tiến độ đã lưu. Không tính thời gian thực offline cho World chơi đơn.
- **[ĐÃ CHỐT — NHIỀU NGƯỜI]** Nếu World multiplayer **vẫn còn ít nhất một người đang chơi**, công việc Crafting **tiếp tục chạy**, ngay cả khi Player khởi động Crafting đã rời World. Không đóng băng Crafting của cả World vì một người thoát.
- **[GIỮ PHẠM VI §110]** **V1 chơi đơn**, multiplayer/co-op chỉ là **bản phát triển sau V1**; không suy ra multiplayer, server/host hay network sync đã được triển khai. Khi thiết kế V1 nên không gắn timer/tiến độ Crafting vào riêng vòng đời của một Player để tránh xung đột khi mở rộng multiplayer.
- **[GIỮ §§139–144]** World còn chạy thì tiến độ Crafting vẫn tính dù Chunk trạm unload (§144); Player có thể rời trạm; thành phẩm nằm tại trạm chờ lấy trước khi tiếp tục Crafting; một công việc mỗi trạm và không thông báo hoàn tất Crafting từ xa. Không nhầm với notification mở khóa recipe (§137).
- **[CHƯA CHỐT]** Chế tạo khi **người cuối cùng rời World nhiều người**, host hoặc server tắt, World không còn hoạt động; lưu tiến độ/đồng bộ trạng thái multiplayer, chủ sở hữu trạm, khi trạm phá hủy, hủy Craft và nguyên liệu, Inventory đầy. **Không tự mặc định vẫn chạy offline khi không ai trong World**. Các trường hợp này chưa được duyệt.
- **[TRẠNG THÁI]** Quyết định thiết kế, chưa xác nhận code/compile/test Crafting hoặc multiplayer Unity. Save/Load nhiều World (§§114–115), Inspector-configurable gameplay balance (§77) vẫn áp dụng.
- **Q146 đã trả lời — xem §FW:** User chọn A: có thể chủ động hủy Crafting nâng cao đang thực hiện và hoàn lại toàn bộ nguyên liệu; chưa chốt vật phẩm hoàn lại vào Inventory hay ở trạm.

**Phạm vi:** chỉ GDD và Project Context trên nhánh `ai-context`, không sửa `AI_PROJECT_WORKING_RULES.md`, `main`, code, gameplay, prefab, asset hoặc roadmap.

## FW. Q146 — Hủy Crafting nâng cao và hoàn lại toàn bộ nguyên liệu (01/11/2026)

**[GDD v0.135 §146 — ĐÃ CHỐT PHƯƠNG ÁN A]** Người dùng trả lời **“GDD câu 146: A”**. Khi Player **chủ động hủy công việc Crafting nâng cao đang chạy**, công việc dừng và **100% nguyên liệu đã tiêu hao cho công việc được hoàn trả**, không khấu trừ theo tiến độ.

- **Giữ §§138–145:** Một trạm tối đa một công việc đang chạy (§141), không queue/song song; công việc hủy không giữ trạng thái đang sản xuất. Crafting nâng cao vẫn cần đúng trạm/recipe; các quy tắc thành phẩm hoàn tất tại trạm và phải nhận thành phẩm trước khi Craft tiếp (§§140,142) không bị thay đổi. Chunk unload không làm dừng tiến độ trong World đang chơi (§144); **Q145 đã sửa: chơi đơn tạm dừng và lưu khi thoát, multiplayer tương lai tiếp tục nếu còn người đang chơi**.
- **Chưa chốt:** nguyên liệu hoàn trả chuyển về Inventory, giữ tại trạm hay phương án khác; Inventory đầy, quyền và khoảng cách hủy trong multiplayer tương lai, xử lý khi trạm bị phá hủy, Save/Load khi hoàn nguyên liệu. **Không suy ra nguồn hoàn nguyên liệu hoặc xử lý đầy Inventory** từ luật thành phẩm §140.
- **Tình trạng:** Thiết kế gameplay V1, chưa xác nhận đã code/compile/test Unity.
- **Q147 đã trả lời — xem §FX:** Chọn Khác; nếu Inventory còn đủ chỗ thì nhận nguyên liệu hoàn trả, nếu không đủ thì rơi ra đất; không giữ tại trạm như phương án C cũ.

**Phạm vi:** Chỉ GDD và Project Context trên nhánh `ai-context`; không sửa `AI_PROJECT_WORKING_RULES.md`, `main`, gameplay, code, prefab, asset hoặc roadmap.

## FX. Q147 — Hoàn nguyên liệu vào Inventory nếu đủ chỗ, nếu thiếu thì rơi xuống đất (01/11/2026)

**[GDD v0.136 §147 — ĐÃ CHỐT KHÁC + GHI CHÚ]** User trả lời nguyên văn **“GDD câu 147: Khác. Ghi chú: Nguyên liệu được trả vào Inventory nếu đủ chỗ; nếu không đủ thì rơi ra đất”**. Vì phương án C ban đầu nói **giữ lại tại trạm**, nên **không được coi đây là C**.

- **Đã chốt:** Sau khi hủy Crafting nâng cao, hoàn **100% nguyên liệu** theo Q146. Nếu Inventory đủ chỗ, hoàn vào Inventory Player; nếu không đủ chỗ, nguyên liệu không thể chứa **rơi ra đất trong World, không giữ tại trạm**. Đây là nguyên liệu hoàn trả do hủy, khác luật thành phẩm chế tạo xong giữ ở trạm (§140).
- **Chưa chốt:** Khi Inventory chứa được một phần thì ưu tiên xử lý thế nào; vị trí rơi cạnh Player hay trạm; nhặt lại, stack, mất/không mất khi Chunk unload, Save/Load, quyền hủy/nhặt multiplayer sau V1. Không tự suy ra cách triển khai hoặc đã test.
- **Q148 đã trả lời — xem §FY:** User chọn A, đưa lượng có thể chứa vào Inventory, phần dư rơi đất; cần hỏi vị trí rơi ở Q149.

**Phạm vi:** Chỉ GDD và Project Context trên `ai-context`, không sửa `main`, gameplay hoặc asset.

## FY. Q148 — Inventory nhận nguyên liệu tối đa, phần dư rơi đất (01/11/2026)

**[GDD v0.137 §148 — ĐÃ CHỐT A]** User trả lời **“GDD câu 148: A”**. Khi Player hủy Crafting nâng cao, **Inventory được nhận tối đa số nguyên liệu có thể chứa**, kể cả khi chỉ có chỗ cho một phần stack; **lượng dư không thể chứa rơi xuống đất**. Không làm rơi toàn bộ nếu Inventory vẫn còn chỗ; không lưu dư tại trạm. Giữ §146 hoàn 100% nguyên liệu, §147 nơi hoàn trả Inventory hoặc rơi đất.

- **Chưa chốt:** Vị trí nguyên liệu rơi cụ thể, cách ưu tiên nguyên liệu khi tranh chỗ, cách tách stack, lưu vật phẩm rơi qua World Save/Chunk unload, quyền nhặt trong multiplayer tương lai. Đây chỉ là thiết kế, chưa xác nhận code/test Unity.
- **Q149 đã trả lời — xem §FZ:** User chọn B, nguyên liệu dư rơi trên đất gần trạm Crafting liên quan. Q150 hỏi có thể hủy Crafting từ xa hay phải ở gần trạm.

**Phạm vi:** Chỉ GDD và Project Context trên `ai-context`; không sửa `main`, gameplay, asset, code hoặc roadmap.


## FZ. Q149 — Nguyên liệu dư rơi gần trạm Crafting khi hủy công việc (01/11/2026)

**[GDD v0.138 §149 — ĐÃ CHỐT B]** Người dùng trả lời **“GDD câu 149: B”**. Khi Player hủy Crafting nâng cao, toàn bộ nguyên liệu được hoàn lại (§146), ưu tiên đưa tối đa vào Inventory (§§147–148), **phần còn lại không chứa được rơi xuống đất gần trạm Crafting đã thực hiện công việc**. Không mặc định rơi tại vị trí Player khi hủy hoặc khi bắt đầu chế tạo. Nguyên liệu rơi **không lưu trong trạm**; thành phẩm Crafting đã hoàn thành vẫn được lưu tại trạm (§140), không nhầm hai trường hợp.

- **Chưa chốt:** vị trí trống/bán kính rơi cụ thể, thứ tự hoàn nguyên liệu, gộp stack/pickup, Save/Load và Chunk unload, quyền hủy trong multiplayer sau V1; **theo Q150 đã chốt, hủy bắt buộc quay lại gần trạm; chưa quyết định bán kính và cách tương tác**. Không tự đưa ra thuật toán khi chưa được yêu cầu.
- **Trạng thái:** thiết kế V1, **chưa code/compile/test Unity**.
- **Q150 đã trả lời — xem §GA:** User chọn A; Player phải quay lại gần trạm mới được hủy Crafting nâng cao. Q151 hỏi Inventory không đủ chỗ khi nhận thành phẩm hoàn tất.

**Phạm vi cập nhật:** Chỉ GDD và Project Context trên `ai-context`. Không sửa `AI_PROJECT_WORKING_RULES.md`, `main`, gameplay, asset, prefab hoặc roadmap.


## GA. Q150 — Hủy Crafting nâng cao chỉ khi Player quay lại gần trạm (01/11/2026)

**[GDD v0.139 §150 — ĐÃ CHỐT A]** Người dùng trả lời **“GDD câu 150: A”**. Player **phải quay lại gần chính trạm Crafting đã bắt đầu công việc mới có thể hủy công việc Crafting nâng cao đang chạy**; **không có khả năng hủy từ xa**. Điều này không đổi Q139: trong lúc chế tạo Player được đi xa và tiến trình vẫn chạy; Q144: Chunk có thể unload mà tiến độ vẫn chạy trong World đang hoạt động.

- **Giữ Q146–149:** khi hủy hợp lệ hoàn 100% nguyên liệu, Inventory nhận tối đa khả năng chứa, phần dư **rơi xuống đất gần trạm**, không giữ lại tại trạm. Không đồng nhất hủy công việc đang chạy với nhận thành phẩm đã hoàn tất (§§140–142).
- **Chưa chốt:** cự ly/điều kiện tương tác, UI hoặc phím hủy, nếu trạm không tiếp cận được, xử lý các loại pickup và Save/Load, quyền hủy trong multiplayer tương lai; không tự gán giải pháp khi chưa có quyết định. Mọi số cân bằng của Unity phải chỉnh được Inspector theo §77.
- **Trạng thái:** quyết định thiết kế V1, **chưa code, compile hay test Unity**.
- **Q151 đã trả lời — xem §GB:** chọn B, nhận tối đa thành phẩm còn chỗ trong Inventory, dư giữ ở trạm; không được chế tạo việc mới cho đến khi nhận hết. Q152 hỏi khi bắt đầu Crafting nâng cao thì nguyên liệu được xử lý lúc nào.

**Phạm vi cập nhật:** Chỉ hai tài liệu GDD và Project Context trên nhánh `ai-context`; không sửa `AI_PROJECT_WORKING_RULES.md`, `main`, gameplay, asset, prefab hoặc roadmap.


## GB. Q151 — Inventory nhận tối đa, thành phẩm dư giữ tại trạm (01/11/2026)

**[GDD v0.140 §151 — ĐÃ CHỐT B]** Người dùng xác nhận “GDD câu 151: B”. Khi nhận thành phẩm Crafting nâng cao nhưng Inventory không đủ sức chứa, Player **lấy tối đa số có thể chứa**, **phần dư được lưu tại trạm để quay lại nhận sau**, không làm rơi đất. Inventory hết chỗ hoàn toàn thì sản phẩm vẫn ở trạm.

- **Giữ §§140–143:** Player phải quay lại trạm nhận; trạm chỉ một công việc và **chỉ được nhận công việc mới sau khi lấy hết thành phẩm của công việc trước** (§142). Nhận một phần không mở khóa chế tạo mới.
- **Phân biệt §§146–150:** nguyên liệu hoàn do hủy đang chạy có thể rơi gần trạm khi Inventory đầy, nhưng thành phẩm đã hoàn thành thì được giữ trong trạm.
- **Chưa chốt:** UI nhận, trạm bị phá hủy, chi tiết Save/Load/Chunk và multiplayer tương lai; chưa code hoặc kiểm thử Unity.
- **Q152 đã trả lời — xem §GC:** user chọn Khác, nguyên liệu chuyển vào các ô Crafting. Q153 hỏi cách chuyển thủ công hay tự động.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main` hay gameplay.


## GC. Q152 — Chuyển nguyên liệu vào các ô Crafting (01/11/2026)

**[GDD v0.141 §152 — ĐÃ CHỐT KHÁC + GHI CHÚ]** Người dùng trả lời nguyên văn: “GDD câu 152: Khác. Ghi chú: sẽ chuyển vào ô trong Crafting”. Nguyên liệu từ Inventory **được chuyển vào các ô trong Crafting**. Không gán nhầm thành A (trừ ngay), B (khóa trong Inventory) hoặc C (tiêu hao dần).

- **Giữ Q146–151:** Hủy khi ở gần trạm hoàn 100% nguyên liệu; Inventory nhận tối đa, phần dư rơi gần trạm. Thành phẩm hoàn tất lưu ở trạm, cho nhận từng phần; trạm phải được nhận hết thành phẩm mới chế tạo tiếp.
- **Chưa chốt:** tự tay chuyển vào ô hay tự động theo công thức, thời điểm bắt đầu và tiêu hao, bố cục ô, Save/Load/Chunk và multiplayer. Thiết kế chưa được code/test Unity.
- **Q153 đã trả lời — xem §GD:** chọn B, tự chuyển nguyên liệu từ Inventory vào ô Crafting theo công thức khi xác nhận; Q154 hỏi khi nào tiêu hao nguyên liệu.

**Phạm vi:** Chỉ GDD và Project Context trên nhánh `ai-context`, không sửa `main` hay gameplay.


## GD. Q153 — Tự chuyển nguyên liệu theo công thức (01/11/2026)

**[GDD v0.142 §153 — ĐÃ CHỐT B]** Người dùng trả lời “GDD câu 153: B”. Khi Player chọn công thức và xác nhận chế tạo, hệ thống **tự chuyển đúng nguyên liệu cần thiết từ Inventory vào các ô Crafting**. Không cần kéo thả thủ công. Tiếp nối Q152 đã chốt: nguyên liệu nằm trong các ô Crafting, không chỉ bị khóa trong Inventory.

- **Giữ §§139–151:** tiến trình Crafting nâng cao, hủy gần trạm và hoàn nguyên liệu 100%, Inventory nhận tối đa và dư rơi gần trạm, thành phẩm đã hoàn tất giữ tại trạm, có thể lấy từng phần và trạm chỉ rảnh khi đã nhận hết.
- **Chưa chốt:** thời điểm tiêu hao nguyên liệu trong ô, xử lý thiếu nguyên liệu, UI, Save/Load, Chunk và multiplayer tương lai. Đây là quyết định thiết kế, chưa code/test Unity.
- **Q154 đã trả lời — xem §GE:** chọn B, nguyên liệu ở ô Crafting trong suốt tiến trình và chỉ tiêu hao khi hoàn tất; Q155 hỏi có thể lấy ra riêng lẻ trước khi hoàn tất không.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`, không sửa `main` hoặc gameplay.


## GE. Q154 — Chỉ tiêu hao nguyên liệu khi công việc Crafting hoàn tất (01/11/2026)

**[GDD v0.143 §154 — ĐÃ CHỐT B]** Người dùng chọn “GDD câu 154: B”. Sau khi hệ thống tự chuyển nguyên liệu từ Inventory vào các ô Crafting theo công thức (§§152–153), **nguyên liệu giữ nguyên tại các ô trong toàn bộ quá trình chế tạo** và **chỉ tiêu hao khi công việc hoàn tất**. Không tiêu hao ngay lúc bắt đầu hoặc giảm dần theo tiến trình.

- **Giữ Q139–151:** có thể đi xa khi chế tạo; hủy đang chạy phải về gần trạm và được hoàn 100% nguyên liệu, ưu tiên trả tối đa vào Inventory, phần dư rơi gần trạm. Khi hoàn thành, thành phẩm ở trạm; Player được lấy từng phần nếu thiếu chỗ và trạm chỉ nhận việc mới khi đã lấy hết.
- **Chưa chốt:** có cho rút từng nguyên liệu khỏi ô đang chế tạo không; UI, Save/Load, Chunk và tình huống trạm bị phá hủy. Đây là thiết kế chưa code/test Unity.
- **Q155 đã trả lời — xem §GF:** chọn A, ô nguyên liệu bị khóa trong lúc công việc chạy; muốn lấy lại phải hủy toàn bộ tại trạm. Q156 hỏi trường hợp Inventory thiếu nguyên liệu khi xác nhận Crafting.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`, không sửa `main`, gameplay, asset hay prefab.


## GF. Q155 — Các ô nguyên liệu bị khóa trong lúc Crafting nâng cao đang chạy (01/11/2026)

**[GDD v0.144 §155 — ĐÃ CHỐT A]** Người dùng trả lời “GDD câu 155: A”. Khi một công việc Crafting nâng cao đang chạy, **không thể rút riêng nguyên liệu khỏi các ô Crafting**; muốn lấy lại phải **quay lại gần trạm và hủy toàn bộ công việc**. Không cho rút một phần để tiếp tục hoặc tự tạm dừng tiến trình.

- **Giữ §§146–150:** Hủy công việc đang chạy hoàn 100% nguyên liệu; Inventory nhận tối đa, phần dư rơi trên đất gần trạm. **Giữ §§152–154:** tự chuyển nguyên liệu theo công thức vào ô Crafting khi xác nhận; nguyên liệu nằm trong ô đến khi hoàn tất mới tiêu hao. Thành phẩm sau khi hoàn tất vẫn lưu tại trạm và được nhận từng phần theo §151.
- **Chưa chốt:** UI báo ô bị khóa, cách xử lý Inventory thiếu nguyên liệu trước khi bắt đầu, Save/Load/Chunk và xử lý khi trạm mất hoặc bị phá hủy. Đây là thiết kế, chưa code hoặc test Unity.
- **Q156 đã trả lời — xem §GG:** chọn A; Inventory thiếu nguyên liệu thì không bắt đầu Crafting, không chuyển bất kỳ vật liệu nào, hiển thị nguyên liệu còn thiếu. Q157 hỏi điều kiện tháo dỡ/di chuyển trạm nếu đang có công việc hoặc thành phẩm chờ nhận.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên `ai-context`; không sửa `main`, code gameplay, asset hoặc prefab.


## GG. Q156 — Thiếu nguyên liệu thì không bắt đầu Crafting và không chuyển vật liệu (01/11/2026)

**[GDD v0.145 §156 — ĐÃ CHỐT A]** Người dùng trả lời “GDD câu 156: A”. Khi Player chọn công thức và xác nhận Crafting nâng cao mà Inventory **không đủ nguyên liệu**, hệ thống **không khởi động công việc, không chuyển bất kỳ nguyên liệu nào vào các ô Crafting và hiển thị phần nguyên liệu còn thiếu**. Không chuyển một phần vật liệu sang trạm để chờ thêm, không coi đây là công việc đang chạy.

- **Giữ §§139–155:** Chỉ khi Inventory đủ nguyên liệu mới tự chuyển đúng phần yêu cầu vào các ô Crafting theo công thức; nguyên liệu trong ô bị khóa lúc chế tạo, chỉ tiêu hao khi hoàn tất; hủy công việc đang chạy phải đứng gần trạm, hoàn 100% nguyên liệu và đưa tối đa vào Inventory, phần dư rơi gần trạm. Thành phẩm xong giữ tại trạm để lấy; có thể nhận từng phần, chỉ nhận việc mới khi lấy hết.
- **Chưa chốt:** cách hiển thị số lượng thiếu trên UI, trạng thái chọn công thức khi bổ sung vật liệu, tháo dỡ/di chuyển trạm đang hoạt động, Save/Load và Chunk. Đây là thiết kế, chưa code/test Unity.
- **Q157 đã trả lời — xem §GH:** chọn B, cho phép tháo dỡ/di chuyển loại trạm hỗ trợ thao tác ngay cả khi đang Crafting hoặc có thành phẩm. Cách xử lý công việc và nguyên liệu chưa chốt; Q158 hỏi riêng khi tháo dỡ trạm đang có công việc chạy.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`. Không chỉnh `main`, code Unity, prefab, asset hoặc roadmap.


## GH. Q157 — Có thể tháo dỡ/di chuyển trạm đang Crafting hoặc có thành phẩm (01/11/2026)

**[GDD v0.146 §157 — ĐÃ CHỐT B]** Người dùng chọn “GDD câu 157: B”. Với **loại trạm Crafting cho phép tháo dỡ hoặc di chuyển**, vẫn **cho phép thao tác khi có công việc Crafting nâng cao đang chạy hoặc thành phẩm đang chờ nhận**. Không mặc định mọi loại trạm đều có thể tháo dỡ/di chuyển. Phương án B nói rõ **cách xử lý công việc, nguyên liệu và thành phẩm sẽ chốt tiếp**, không được tự chuyển thành phương án C (giữ nguyên tiến trình/thành phẩm khi di chuyển).

- **Giữ §§139–156:** nguyên liệu chuyển vào ô Crafting khi bắt đầu, bị khóa trong tiến trình và chỉ tiêu hao khi hoàn tất; thao tác hủy riêng đang chạy ở gần trạm hoàn 100% nguyên liệu, ưu tiên vào Inventory rồi phần dư rơi gần trạm. Thành phẩm hoàn tất lưu ở trạm cho đến khi Player nhận hết. **Chưa quyết định tháo dỡ có tương đương hủy công việc hay không**.
- **Chưa chốt:** cách xử lý trạm khi tháo dỡ, di chuyển, công việc đang chạy và thành phẩm đã hoàn tất; chi tiết Save/Load/Chunk và multiplayer. Thiết kế V1, chưa code/test Unity.
- **Q158 đã trả lời — xem §GI:** User chọn A, tháo dỡ trạm khi công việc Crafting đang chạy tự động hủy, mất tiến trình và hoàn 100% nguyên liệu theo luật đã chốt. Q159 hỏi xử lý thành phẩm đã hoàn tất chưa nhận khi tháo dỡ trạm.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`, không sửa `main`/code/asset/roadmap.


## GI. Q158 — Tháo dỡ trạm khi đang Crafting tự hủy công việc, hoàn 100% nguyên liệu (01/11/2026)

**[GDD v0.147 §158 — ĐÃ CHỐT A]** Người dùng trả lời “GDD câu 158: A”. Với trạm Crafting **được phép tháo dỡ**, khi tháo dỡ trong lúc công việc Crafting nâng cao chưa hoàn thành, **công việc tự động bị hủy, mất tiến trình**; **không giữ tiến trình để tiếp tục sau khi đặt trạm trở lại**.

- **Nguyên liệu:** Giữ §§146–149: hoàn **100%**; chuyển tối đa số chứa được vào Inventory, phần dư rơi đất **gần vị trí trạm liên quan khi tháo dỡ**. Chưa chốt tọa độ/vị trí rơi chi tiết. Q150 vẫn quy định hủy thủ công tại gần trạm; Q158 không tự đặt khoảng cách thao tác tháo dỡ.
- **Phạm vi:** Quyết định này chỉ áp dụng khi **tháo dỡ trạm có công việc đang chạy**, chưa xác định hành vi **di chuyển không tháo dỡ** hoặc khi trạm **đã chế tạo xong và còn thành phẩm chưa nhận**. §157 cho phép thao tác ở loại trạm hỗ trợ, nhưng không tự coi mọi trạm đều tháo dỡ/di chuyển được.
- **Trạng thái:** Thiết kế V1, chưa code hoặc test trong Unity. Chưa chốt Save/Load/Chunk, xử lý các tình huống đặc biệt.
- **Q159 đã trả lời — xem §GJ:** Chọn B: khi tháo dỡ trạm, toàn bộ thành phẩm chưa nhận rơi gần vị trí trạm, không tự chuyển vào Inventory. Q160 hỏi xử lý công việc đang chạy khi trạm được di chuyển nhưng không tháo dỡ.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không sửa `main`, code Unity, prefab hoặc asset.


## GJ. Q159 — Tháo dỡ trạm làm toàn bộ thành phẩm chưa nhận rơi gần trạm (01/11/2026)

**[GDD v0.148 §159 — ĐÃ CHỐT B]** Người dùng trả lời “GDD câu 159: B”. Khi tháo dỡ trạm Crafting thuộc loại cho phép thao tác, nếu công việc đã hoàn tất nhưng còn thành phẩm chưa lấy, **toàn bộ thành phẩm chưa nhận rơi xuống đất gần vị trí trạm khi tháo dỡ**, **không tự thêm vào Inventory**, kể cả khi Inventory có chỗ; **không giữ kèm trạm** sau tháo dỡ. Nếu Player đã lấy một phần thành phẩm trước đó thì chỉ phần còn lại chưa nhận rơi.

- **Phân biệt các trường hợp:** Khi trạm còn tồn tại và Player nhận sản phẩm bình thường, lấy tối đa Inventory chứa được, dư ở trạm (§151). Khi tháo dỡ với thành phẩm chưa nhận, áp dụng Q159: toàn bộ dư rơi gần trạm. Khi tháo dỡ lúc công việc đang chạy, áp dụng Q158: tự hủy công việc, mất tiến trình, hoàn 100% nguyên liệu theo §§146–149; không nhầm nguyên liệu với thành phẩm.
- **Chưa chốt:** vị trí rơi cụ thể, xử lý stack/pickup, quyền nhặt, World Save/Load và Chunk unload; quy tắc riêng cho **di chuyển trạm mà không tháo dỡ** hoặc trạm bị phá hủy. Đây chỉ là thiết kế V1, chưa code/test Unity.
- **Q160 đã trả lời — xem §GK:** User chọn Khác: phải tháo dỡ, không thể di chuyển trạm trực tiếp. Q161 hỏi vật phẩm nhận khi tháo dỡ.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không sửa `main`, code Unity, prefab, asset hoặc roadmap.


## GK. Q160 — Muốn đổi vị trí trạm phải tháo dỡ trước (01/11/2026)

**[GDD v0.149 §160 — ĐÃ CHỐT KHÁC]** Nguyên văn: “GDD câu 160: Khác. Ghi chú: phải tháo dỡ chứ không di chuyển được”. Trạm Crafting **không di chuyển trực tiếp**; đổi vị trí cần **tháo dỡ rồi đặt lại**. Các phương án A/B/C của câu hỏi về di chuyển trạm mà không tháo dỡ không áp dụng.

**Đính chính Q157–159:** Cách ghi “tháo dỡ/di chuyển” là lịch sử câu hỏi, không phải hai thao tác độc lập. Khi tháo dỡ lúc Crafting đang chạy, tự hủy và hoàn 100% nguyên liệu theo Q158. Khi còn thành phẩm chưa nhận, toàn bộ phần dư rơi gần vị trí trạm theo Q159. Chưa xác nhận mọi loại trạm đều có thể tháo dỡ.

**Chưa chốt:** tháo dỡ trạm trả lại vật phẩm trạm hay nguyên liệu; quy trình đặt lại, Inventory, Save/Load và Chunk. Đây là thiết kế V1, chưa code/test Unity.

**[Q161 ĐÃ TRẢ LỜI — XEM §GL]** Chọn A: tháo dỡ nhận lại vật phẩm trạm nguyên vẹn để đặt lại, không phân rã thành nguyên liệu. Q162 hỏi khi Inventory không có chỗ nhận trạm.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main` hoặc gameplay.


## GL. Q161 — Tháo dỡ trạm Crafting nhận lại nguyên vẹn vật phẩm trạm (01/11/2026)

**[GDD v0.150 §161 — ĐÃ CHỐT A]** Người dùng trả lời “GDD câu 161: A”. Khi tháo dỡ trạm Crafting **thuộc loại có thể tháo dỡ**, Player **nhận lại nguyên vẹn vật phẩm trạm**, có thể đặt lại ở chỗ khác; **không** phân rã thành nguyên liệu chế tạo trạm.

- **Giữ Q157–160:** Không có di chuyển trực tiếp mà phải tháo dỡ trước. Nếu còn công việc đang chạy, tháo dỡ tự hủy tiến trình và hoàn 100% nguyên liệu đang chế tạo, ưu tiên Inventory rồi rơi đất gần trạm nếu thừa (§158). Nếu thành phẩm đã hoàn tất còn tại trạm, khi tháo dỡ toàn bộ thành phẩm chưa nhận rơi gần trạm (§159). Vật phẩm trạm nguyên vẹn (§161) **khác** nguyên liệu hoàn do hủy công việc (§158) và khác thành phẩm (§159).
- **Chưa chốt:** vật phẩm trạm được đưa vào đâu nếu Inventory thiếu chỗ, cách chọn/đặt lại trạm, Save/Load và Chunk, loại trạm có thể tháo dỡ. Đây là thiết kế V1, chưa code hoặc test Unity.
- **Q162 đã trả lời — xem §GM:** chọn A, vẫn tháo dỡ khi Inventory đầy, vật phẩm trạm nguyên vẹn rơi gần nơi tháo dỡ. Q163 hỏi có cần cảnh báo/xác nhận trước khi tháo dỡ trạm còn công việc hoặc thành phẩm.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không sửa `main`, gameplay, prefab hoặc asset.


## GM. Q162 — Inventory đầy vẫn tháo dỡ trạm và làm rơi vật phẩm trạm gần đó (01/11/2026)

**[GDD v0.151 §162 — ĐÃ CHỐT A]** Người dùng trả lời “GDD câu 162: A”. Khi tháo dỡ trạm Crafting thuộc loại cho phép tháo dỡ, nếu **Inventory không có đủ chỗ nhận vật phẩm trạm nguyên vẹn**, vẫn **cho phép tháo dỡ**; vật phẩm trạm được hoàn nguyên vẹn và **rơi xuống đất gần chỗ trạm vừa tháo dỡ** để Player nhặt sau. Không mất vật phẩm trạm và không buộc Player dọn Inventory trước.

- **Phân biệt §§158–161:** Công việc chưa hoàn tất tự hủy khi tháo dỡ, hoàn 100% nguyên liệu, Inventory nhận tối đa và dư rơi gần trạm (§158); thành phẩm chưa nhận rơi toàn bộ gần trạm (§159); trạm không di chuyển trực tiếp mà phải tháo dỡ rồi đặt lại (§160); bản thân trạm hoàn lại nguyên vẹn (§161), nếu thiếu chỗ thì rơi đất (§162).
- **Chưa chốt:** vị trí rơi chính xác, pickup/Save/Load/Chunk và UI cảnh báo xác nhận tháo dỡ. Thiết kế V1, chưa code/test Unity.
- **Q163 đã trả lời — xem §GN:** chọn C, tháo dỡ ngay không có hộp thoại cảnh báo/xác nhận, kể cả khi đang Crafting hoặc còn thành phẩm. Q164 hỏi trạm có thể bị phá hủy do tấn công ngoài tháo dỡ không.

**Phạm vi:** Chỉ GDD và Project Context trên `ai-context`; không sửa `main`, code Unity, prefab, asset hoặc roadmap.


## GN. Q163 — Tháo dỡ trạm ngay, không hiện cảnh báo hoặc xác nhận (01/11/2026)

**[GDD v0.152 §163 — ĐÃ CHỐT C]** Người dùng trả lời “GDD câu 163: C”. Khi Player thực hiện thao tác tháo dỡ trạm Crafting hợp lệ, **game tháo dỡ ngay, không yêu cầu xác nhận, không hiện hộp cảnh báo**, kể cả khi trạm có công việc đang chạy hoặc thành phẩm chưa nhận.

- **Giữ Q158–162:** Tháo dỡ lúc đang Crafting tự hủy công việc, mất tiến trình, hoàn 100% nguyên liệu, trả tối đa vào Inventory và dư rơi gần trạm; thành phẩm chưa nhận rơi toàn bộ gần trạm. Hoàn lại nguyên vẹn vật phẩm trạm; Inventory thiếu chỗ thì vật phẩm trạm rơi gần nơi tháo dỡ. Không có di chuyển trực tiếp, phải tháo dỡ rồi đặt lại. Không được bỏ qua các xử lý tài nguyên vì không có hộp thoại xác nhận.
- **Chưa chốt:** thao tác/phím tháo dỡ, loại trạm cho phép tháo dỡ, có thể bị phá hủy do chiến đấu hoặc sự kiện khác không, chi tiết Save/Load/Chunk và tọa độ vật phẩm rơi. Đây là thiết kế V1, chưa code/test Unity.
- **Q164 đã trả lời — xem §GO:** chọn C và thêm ghi chú: cả Zimbo và Player có thể tấn công phá hủy trạm Crafting; trên khối Crafting khi chế tạo hiển thị icon vật phẩm và thanh tiến độ. Q165 hỏi nguyên liệu xử lý thế nào nếu trạm bị phá hủy do tấn công.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên `ai-context`, không sửa `main`, gameplay, prefab hoặc asset.


## GO. Q164 — Trạm Crafting có thể bị Zimbo và Player phá hủy; hiển thị tiến độ trên khối (01/11/2026)

**[GDD v0.153 §164 — ĐÃ CHỐT C + GHI CHÚ]** Người dùng trước tiên trả lời “GDD câu 164: C” và ngay sau đó bổ sung “GDD câu 164: C. Ghi chú: trên khối crafting lúc chế tạo sẽ hiện icon vật phẩm và thanh thời gian tiến độ nữa nha.” Đây là một lựa chọn C với ghi chú bổ sung.

- **Phá hủy trạm:** Cả **Zimbo và Player** đều có thể dùng đòn tấn công gây phá hủy trạm Crafting. Đây là cơ chế **khác tháo dỡ chủ động**. Chưa chốt HP trạm, loại sát thương, cách hoàn/phân bổ nguyên liệu, thành phẩm và vật phẩm trạm nếu bị phá hủy do tấn công; không tự áp quy tắc tháo dỡ §§158–163 cho việc trạm bị phá hủy do sát thương.
- **Hiển thị tiến độ:** **Trực tiếp trên khối/trạm Crafting trong World, khi đang chế tạo, phải hiển thị icon vật phẩm đang được làm và thanh thể hiện thời gian/tiến độ chế tạo.** Không chỉ là chi tiết ở menu. Chưa chốt kiểu UI, vị trí trên khối, khoảng cách hiển thị hoặc cách biểu diễn giây/phần trăm. Một trạm chỉ có một công việc (§141).
- **Trạng thái:** Đây là quyết định thiết kế V1, chưa triển khai hoặc kiểm thử Unity.
- **Q165 đã trả lời — xem §GP:** chọn A, tất cả nguyên liệu ở các ô Crafting rơi gần vị trí trạm khi trạm bị tấn công phá hủy. Q166 hỏi thành phẩm chưa nhận khi trạm bị phá hủy sẽ thế nào; chưa xác định chính vật phẩm trạm có rơi hay mất.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`, không sửa `main`, code, prefab, asset hoặc roadmap.


## GP. Q165 — Nguyên liệu trong ô Crafting rơi toàn bộ khi trạm bị phá hủy bởi tấn công (01/11/2026)

**[GDD v0.154 §165 — ĐÃ CHỐT A]** Người dùng trả lời “GDD câu 165: A”. Nếu trạm Crafting bị **Zimbo hoặc Player dùng đòn tấn công phá hủy trong khi đang chế tạo**, **toàn bộ nguyên liệu đang nằm trong các ô Crafting rơi xuống đất gần vị trí trạm bị phá hủy**. Không tự trả nguyên liệu vào Inventory, không làm mất số nguyên liệu trong các ô đó. Công việc đang chạy không còn trạm để tiếp tục.

- **Không nhầm với tháo dỡ:** Tháo dỡ chủ động (§158) tự hủy việc và hoàn 100% nguyên liệu vào Inventory tối đa rồi phần dư mới rơi gần trạm. **Phá hủy do tấn công (§165)**: toàn bộ nguyên liệu đang trong ô Crafting rơi gần trạm. Giữ Q164: khi đang chế tạo, icon vật phẩm cùng thanh tiến độ hiển thị trên khối Crafting trong World.
- **Chưa chốt:** vị trí rơi chính xác, stack/pickup và lưu World/Chunk; vật phẩm trạm sau khi phá hủy; thành phẩm đã hoàn tất chờ nhận nếu trạm bị phá hủy. Chưa code hoặc kiểm thử trong Unity.
- **Q166 đã trả lời — xem §GQ:** chọn A, tất cả thành phẩm đã hoàn tất nhưng chưa nhận rơi gần vị trí trạm khi bị phá hủy do tấn công. Q167 hỏi về bản thân vật phẩm trạm khi bị phá hủy.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`, không sửa `main`, code Unity, prefab, asset hoặc roadmap.


## GQ. Q166 — Trạm bị phá hủy do tấn công: toàn bộ thành phẩm chưa nhận rơi gần trạm (01/11/2026)

**[GDD v0.155 §166 — ĐÃ CHỐT A]** Người dùng trả lời “GDD câu 166: A”. Nếu trạm Crafting bị đòn tấn công của **Zimbo hoặc Player** phá hủy khi công việc **đã hoàn tất nhưng vẫn còn thành phẩm chưa nhận**, **toàn bộ thành phẩm chưa nhận rơi xuống đất gần vị trí trạm bị phá hủy**, **không tự vào Inventory và không mất**. Nếu Player đã nhận một phần thì chỉ phần còn lại rơi.

- **Phân biệt:** Trạm bị phá hủy **khi công việc đang chạy** làm tất cả nguyên liệu đang ở các ô Crafting rơi gần trạm theo Q165; trạm bị phá hủy **sau khi công việc hoàn tất** làm tất cả thành phẩm chưa nhận rơi gần trạm theo Q166. Tháo dỡ chủ động khi còn thành phẩm cũng làm thành phẩm chưa nhận rơi gần trạm (Q159), nhưng **hoàn vật phẩm trạm nguyên vẹn do tháo dỡ (Q161) không mặc định áp dụng cho phá hủy do tấn công**.
- **Chưa chốt:** Chính trạm có rơi nguyên vẹn, hoàn nguyên liệu hay bị mất khi bị phá hủy; vị trí rơi chính xác, stack/pickup, Save/Load/Chunk và HP/loại sát thương. Hiển thị icon vật phẩm và thanh tiến độ trên khối khi đang Crafting vẫn thuộc Q164. Thiết kế V1, chưa code/test Unity.
- **Q167 đã trả lời — xem §GR:** chọn B, bản thân trạm Crafting bị phá hủy do tấn công sẽ rơi dưới dạng vật phẩm trạm nguyên vẹn gần nơi bị phá hủy để nhặt và đặt lại. Q168 hỏi HP/độ bền của trạm sau khi đặt lại.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không sửa `main`, code Unity, asset hoặc roadmap.


## GR. Q167 — Trạm Crafting bị phá hủy do tấn công rơi vật phẩm trạm nguyên vẹn (01/11/2026)

**[GDD v0.156 §167 — ĐÃ CHỐT B]** Người dùng trả lời “GDD câu 167: B”. Khi trạm Crafting **bị Zimbo hoặc Player tấn công phá hủy**, chính **vật phẩm trạm Crafting nguyên vẹn rơi xuống đất gần vị trí bị phá hủy**, Player **có thể nhặt và đặt lại**. Không mất luôn vật phẩm trạm và không phân rã thành một phần nguyên liệu tạo trạm.

- **Phân biệt:** Phá hủy do tấn công: vật phẩm trạm rơi đất ngay tại khu vực trạm (§167), không tự chuyển vào Inventory. Nếu công việc đang chạy, toàn bộ nguyên liệu trong các ô Crafting rơi gần đó (§165). Nếu còn thành phẩm hoàn tất chưa nhận, số thành phẩm còn lại rơi gần đó (§166). Tháo dỡ chủ động theo §§158–163 lại có cơ chế hoàn trả vật phẩm trạm nguyên vẹn, đưa vào Inventory khi có chỗ, nếu đầy thì rơi đất; nguyên liệu từ công việc hủy được ưu tiên Inventory. Không nhập nhằng các trường hợp.
- **Chưa chốt:** HP/độ bền trạm khi được đặt lại sau phá hủy, vị trí rơi cụ thể, cách nhặt, stack, Save/Load/Chunk, cách xử lý loại trạm không tháo dỡ được, công thức sửa chữa. Thiết kế V1, chưa code/test Unity. Cách nói nguyên vẹn ở Q167 chỉ xác định **thu hồi đủ vật phẩm trạm**, chưa tự chốt HP sau khi đặt lại.
- **Q168 đã trả lời — xem §GS:** chọn Khác: trạm Crafting không có hệ thống độ bền; các phương án HP/độ bền và sửa chữa không áp dụng. Q169 hỏi số đòn hoặc điều kiện tấn công để phá trạm dù không có độ bền.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`, không sửa `main`, code gameplay, prefab, asset hoặc roadmap.


## GS. Q168 — Không có độ bền sử dụng của trạm; Q169 làm rõ độ bền phá hủy (01/11/2026)

**[GDD v0.157 §168 — ĐÃ CHỐT KHÁC + GHI CHÚ]** Nguyên văn người dùng: **“GDD câu 168: Khác. Ghi chú: ko có độ bền”**. Trạm Crafting **không có độ bền sử dụng**, không hao mòn qua Crafting hoặc lưu trạng thái hỏng cần sửa trước khi đặt lại. **Độ bền chịu sát thương để bị phá hủy là khái niệm riêng theo Q169**, không bị Q168 loại bỏ. Đây **không phải** lựa chọn A tự động đầy HP hay lựa chọn B/C về sửa chữa.

- **Giữ Q164–167:** Zimbo và Player vẫn có thể tấn công phá hủy trạm; nguyên liệu trong ô Crafting rơi gần trạm nếu đang chế tạo (§165), thành phẩm chưa nhận rơi gần trạm nếu đã xong (§166), và vật phẩm trạm nguyên vẹn rơi đất gần vị trí bị phá hủy để Player nhặt đặt lại (§167). Không tự gán hệ thống HP/thanh độ bền hoặc yêu cầu sửa chữa dựa trên lựa chọn này.
- **Hiển thị:** Icon vật phẩm và thanh tiến độ trực tiếp trên khối Crafting khi đang chế tạo (§164) là **tiến độ chế tạo**, không phải thanh HP/độ bền.
- **Chưa chốt:** số đòn hoặc điều kiện tấn công để phá trạm khi không có độ bền, loại đòn hợp lệ, chi tiết Save/Load/Chunk và pickup. Chỉ là thiết kế V1, chưa code/test Unity.
- **Q169 đã trả lời — xem §GT:** chọn B và đính chính: cần nhiều đòn phá trạm; độ bền sử dụng khác độ bền phá hủy. Q170 sẽ chốt cách tính.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không sửa `main`, code Unity, prefab hoặc asset.


## GT. Q169 — Nhiều đòn để phá trạm; phân biệt độ bền sử dụng và độ bền phá hủy (01/11/2026)

**[GDD v0.158 §169 — ĐÃ CHỐT B + GHI CHÚ]** Người dùng trả lời “GDD câu 169: B. Ghi chú: độ bền sử dụng khác với độ bền lúc phá huỷ chứ.” Trạm Crafting cần **nhiều đòn tấn công hợp lệ** mới bị phá; thông số cân bằng chỉnh được trong Unity Inspector (§77). Chưa chốt số đòn cụ thể.

**Đính chính Q168:** Trạm **không có hao mòn độ bền sử dụng**, nhưng **độ bền chịu sát thương** khi bị tấn công là khái niệm khác và không bị loại bỏ. Không tự buộc phương án B của Q169 chỉ có bộ đếm hit mà cấm chỉ số HP chịu sát thương. Cách tính sẽ quyết định tại Q170.

**Giữ Q164–167:** Zimbo và Player đều phá được trạm; nguyên liệu đang chế tạo và thành phẩm chưa nhận rơi gần trạm theo Q165–166; bản thân vật phẩm trạm rơi nguyên vẹn gần chỗ bị phá theo Q167. Giữ icon vật phẩm và thanh tiến độ Crafting trên khối theo Q164. Chưa code/test Unity.

**[Q170 CHƯA TRẢ LỜI]** Độ bền chịu sát thương của trạm tính như thế nào? A. mỗi đòn hợp lệ tính một hit, đủ hit mới phá; B. có HP chịu sát thương riêng, giảm theo damage thực tế; C. tùy loại đòn; hoặc Chưa quyết định/Khác/Ghi chú.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên `ai-context`; không sửa `main` hay code Unity.


## GU–GW. Quyết định Q170–172: HP, sửa chữa và nguyên liệu trạm Crafting (01/11/2026)

**[GDD v0.159 §170 — ĐÃ CHỐT B]** Trạm Crafting có HP riêng; đòn hợp lệ của Zimbo/Player trừ theo sát thương thực tế và HP về 0 thì trạm bị phá. Không dùng số hit cố định. **[GDD v0.160 §171 — ĐÃ CHỐT C]** Trạm còn đứng không tự hồi HP; Player phải chủ động sửa chữa. **[GDD v0.161 §172 — ĐÃ CHỐT A]** Sửa trạm tốn nguyên liệu Crafting thông thường, không mặc định yêu cầu vật phẩm sửa chuyên dụng. Chưa chốt loại, lượng, thời gian sửa, HP hồi, trạng thái HP khi đặt lại và cách lưu.

Giữ **§168 không hao mòn khi sử dụng**, **§§164–167** về nguyên liệu/thành phẩm/vật phẩm trạm nguyên vẹn rơi đất nếu bị phá và icon/thanh tiến độ Crafting. Các số cân bằng phải chỉnh được qua Unity Inspector (§77). Đây là **thiết kế V1, chưa lập trình/test Unity**. **Q173 đang chờ:** nguyên liệu sửa theo loại vật liệu chế tạo trạm, loại nguyên liệu chung, hay recipe sửa riêng từng loại trạm. Chỉ cập nhật tài liệu AI trên `ai-context`, không sửa `main`/gameplay.


## GX. Q173 — Nguyên liệu sửa trạm cùng loại với nguyên liệu chế tạo trạm (01/11/2026)

**[GDD v0.162 §173 — ĐÃ CHỐT A]** Người dùng trả lời: “GDD câu 173: A”. Player sửa HP trạm Crafting bằng **các loại nguyên liệu trùng với công thức chế tạo chính loại trạm đó**. Không có bộ nguyên liệu sửa cố định cho mọi trạm, cũng không mặc định một recipe sửa độc lập về loại nguyên liệu. **Chưa xác định lượng tiêu hao**, mức hồi HP, cách tính dựa trên phần HP thiếu, làm tròn chi phí hay thời gian sửa.

Giữ các quyết định **Q168–172**: trạm không hao mòn do sử dụng; có HP trừ theo sát thương thực tế; không tự hồi, Player chủ động sửa bằng nguyên liệu thường. Khi bị phá vẫn theo §§165–167 về nguyên liệu/thành phẩm/vật phẩm trạm nguyên vẹn rơi đất. Thông số số cân bằng về sau chỉnh được Inspector (§77). **Chỉ thiết kế V1, chưa code/test Unity.**

**[Q174 CHƯA TRẢ LỜI]** Lượng nguyên liệu sửa trạm tính tỷ lệ với HP thiếu, cố định cho mỗi lần sửa, hay theo mức hồi HP do Player lựa chọn; có Chưa quyết định và Khác/Ghi chú.

**Phạm vi:** Chỉ cập nhật hồ sơ AI trên nhánh `ai-context`; không sửa `main`, gameplay, prefab hoặc asset Unity.


## GY. Q174 — Chi phí sửa trạm tỉ lệ phần trăm HP thiếu và làm tròn gần nhất (01/11/2026)

**[GDD v0.163 §174 — ĐÃ CHỐT A + GHI CHÚ]** Người dùng: “GDD câu 174: A. Ghi chú: theo phần trăm HP tương ứng với nguyên liệu chế tạo và làm tròn gần”. Player sửa trạm Crafting bằng **các loại nguyên liệu đã dùng để chế tạo trạm (§173)**; lượng cần trả theo từng nguyên liệu = **làm tròn gần nhất (số lượng nguyên liệu chế tạo trạm × tỉ lệ HP đang thiếu)**, tỉ lệ HP thiếu = (MaxHP − CurrentHP) / MaxHP. Không mặc định hệ số chi phí sửa bổ sung, không dùng chi phí cố định mỗi lần sửa. Ví dụ giả định trạm 100 HP còn 60, recipe 10 gỗ/6 đá/3 kim loại → trả 4 gỗ/2 đá/1 kim loại. Không coi ví dụ là recipe thật.

**Chưa chốt:** trường hợp đúng n+0,5 khi làm tròn sửa chữa (không mặc định lấy half-to-even dành riêng việc xây HouseCell), thời gian và thao tác sửa, sửa một phần/toàn phần, chi phí bằng 0 do làm tròn, HP sau đặt lại và lưu World. Giữ §§168–173 và nguyên tắc số cân bằng chỉnh qua Unity Inspector (§77). Đây chỉ là thiết kế, chưa code/test Unity.

**[Q175 — ĐỔI ƯU TIÊN SANG CHỐT GDD v1.0]** Không tiếp tục hỏi những edge case nhỏ về Crafting/HouseCell tại thời điểm này. Câu tiếp theo cần làm rõ **vòng lặp/hoạt động trọng tâm trong mỗi phiên chơi World**: khám phá/loot, chiến đấu/XP, thu thập/crafting/xây dựng, hay sandbox tự do chọn không có hoạt động bắt buộc. Không thay đổi các quyết định trước về thế giới mở, sandbox và Blood Moon; lựa chọn của người dùng mới quyết định trọng tâm. Q175 còn mở.

**Phạm vi:** Chỉ cập nhật hồ sơ AI trên `ai-context`, không sửa `main`, gameplay, prefab hoặc asset Unity.


## GZ. Q175 — Trọng tâm phiên chơi là chiến đấu, XP, nâng cấp và sống sót càng lâu càng tốt (01/11/2026)

**[GDD v0.164 §175 — ĐÃ CHỐT B + GHI CHÚ]** Người dùng trả lời nguyên văn: **“GDD câu 175: B. Ghi chú: kèm sinh tồn sống sót càng lâu càng tốt”**. Mỗi phiên World ưu tiên **chiến đấu với Zimbo → nhận XP → lên cấp và nhận nâng cấp → tiếp tục chiến đấu và sinh tồn lâu nhất có thể**. Phần **sinh tồn** là yêu cầu trực tiếp, không được hiểu lựa chọn B là game chỉ chiến đấu/XP. Player vẫn phải quản lý đói, khát, HP; khám phá/loot, kiếm vật tư, Crafting, HouseCell và chuẩn bị ứng phó Blood Moon vẫn đóng vai trò hỗ trợ sống lâu (§§107,111–123,127–138). Các hoạt động không có thứ tự bắt buộc.

**Không tự thay đổi quyết định:** Zimbo.exe vẫn là Sandbox thế giới mở, không bắt buộc kết thúc/nhiệm vụ (§§107,113). “Sống lâu nhất có thể” chưa mặc định có bảng kỷ lục, xóa World khi chết, permadeath, hay thang độ khó tăng vô hạn. Hậu quả chết tùy preset độ khó, chi tiết chưa chốt (§§108–109). Chưa xác nhận đã code/test Unity. Mục tiêu là tiếp tục chốt thiết kế v1.0 cấp cao thay vì đào sâu chi tiết nhỏ Crafting.

**[Q176 CHƯA TRẢ LỜI]** Điều gì tạo thử thách khi Player sống trong World qua nhiều ngày? A. Nguy hiểm từ Zimbo tăng dần theo ngày/thời gian; B. Chủ yếu tăng mạnh trong các kỳ Blood Moon; C. Tăng theo sức mạnh/cấp Player; D. Tăng theo ngày kết hợp đỉnh Blood Moon; hoặc Chưa quyết định/Khác/Ghi chú. Chưa xác định thông số tăng.

**Phạm vi:** Chỉ cập nhật GDD và hồ sơ AI trên `ai-context`; không sửa `main`, code, prefab hay asset Unity.


## HA. Q176 — Zimbo tăng nguy hiểm theo ngày, Blood Moon tạo đỉnh thử thách (01/11/2026)

**[GDD v0.165 §176 — ĐÃ CHỐT D]** Người dùng trả lời “GDD câu 176: D”. Trong World, **độ nguy hiểm của Zimbo tăng dần khi Player sống qua nhiều ngày/thời gian dài hơn**, và **các kỳ Blood Moon tạo ra những đỉnh nguy hiểm cao hơn** so với ngày thường. Không giới hạn việc tăng khó chỉ ở Blood Moon, cũng không coi cấp Player là yếu tố duy nhất/chủ yếu điều khiển độ khó. Quyết định này hỗ trợ trọng tâm §175: chiến đấu kiếm XP, lên cấp nhận nâng cấp đồng thời cố sống sót lâu nhất có thể.

**Chưa chốt:** cơ chế nào làm Zimbo nguy hiểm hơn (tăng số lượng, HP/damage/tốc độ, biến thể, AI v.v.), cách đếm thời gian sau chết/hồi sinh, lịch/tần suất Blood Moon, độ dốc, mức trần và từng preset khó. Các số cân bằng khi có phải chỉnh được trong Unity Inspector (§77). Không tự xem đây là tính năng đã code/test. Giữ Sandbox không có kết thúc bắt buộc (§107), HouseCell/Crafting và sinh tồn V1.

**[Q177 CHƯA TRẢ LỜI — ƯU TIÊN GDD v1.0]** Khi Player chết, World và công trình xây có còn được giữ không, và điều này có thay đổi theo preset độ khó? Chưa tự áp luật reset World/permadeath. Chỉ chốt nguyên tắc cấp cao trước, item/XP/respawn để sau.

**Phạm vi:** Chỉ cập nhật tài liệu AI trên nhánh `ai-context`; không sửa `main`, prefab, asset hoặc code Unity.


## HB. Q177 — Giữ nâng cấp từ level, rơi đồ/vũ khí và hồi sinh xa ngẫu nhiên (01/11/2026)

**[GDD v0.166 §177 — ĐÃ CHỐT KHÁC + GHI CHÚ ƯU TIÊN]** Người dùng: “GDD câu 177: Khác. Ghi chú: khi player chết các nâng cấp do level sẽ giữ nguyên nhưng đồ và vũ khí sẽ rơi ở chỗ chết và sẽ hồi sinh ở 1 nơi ngẫu nhiên cách xa chỗ cũ”. **Quy tắc:** nâng cấp nhận từ lên level **được giữ** khi chết; **đồ và vũ khí rơi tại nơi Player chết**; Player **hồi sinh ở vị trí ngẫu nhiên cách xa nơi chết**. Không mặc định giữ XP/level hiện tại hay thẻ hiếm không phải từ level; chưa chốt slot ngoại lệ, thời gian tồn tại/vị trí nhặt đồ, cự ly và điều kiện hồi sinh, Save/Load/Chunk. Đây là **thiết kế**, chưa triển khai/test Unity.

**[PHÂN BIỆT Q177 VỚI §§108–109]** Các preset độ khó định sẵn đã chốt và từng preset có thể có hậu quả chết khác nhau, nhưng chưa xác định Q177 có ngoại lệ theo preset hay không. Câu hỏi Q177 ban đầu về **World và công trình đã xây có được giữ sau khi chết** chưa được trả lời tại thời điểm đó; **Q178 sau đó chốt A: giữ nguyên mọi World và công trình ở mọi preset độ khó**. Không suy luận từ hành vi rơi đồ/hồi sinh. Giữ nguyên các quyết định Q175–176 về sinh tồn lâu nhất có thể, Zimbo nguy hiểm theo ngày và đỉnh Blood Moon.

**[Q178 ĐÃ CHỐT — A, XEM GDD §178]** Mọi preset đều giữ World, HouseCell, trạm Crafting và các công trình đã đặt khi Player chết. **Q179 còn mở:** giữ level và phần XP tích lũy sau chết hay không; không hỏi lại Q177–178.

**Phạm vi:** Chỉ cập nhật tài liệu AI trên nhánh `ai-context`; không sửa `main`, gameplay, prefab hoặc asset Unity.


## HC. Q178 — Giữ World và tất cả công trình khi Player chết, ở mọi mức khó (01/11/2026)

**[GDD v0.167 §178 — ĐÃ CHỐT A]** Người dùng trả lời nguyên văn “GDD câu 178: A”. Khi Player chết, **World không bị xóa/reset, nhà HouseCell, trạm Crafting và công trình/vật thể đã đặt trong World tiếp tục tồn tại ở đúng vị trí cũ**, ở **mọi preset độ khó**. Không có trường hợp mất World/công trình chỉ vì chết ngay cả ở preset khó nhất. Vẫn phân biệt công trình có thể bị phá/hủy/tháo dỡ do cơ chế khác; lựa chọn này chỉ nói hậu quả của Player chết.

**Giữ Q177:** Các nâng cấp từ level được giữ; đồ/vũ khí rơi tại chỗ chết; Player hồi sinh ngẫu nhiên cách xa. **Chưa chốt** cấp hiện tại/XP đang tích lũy, thẻ hiếm không phải từ level, điều kiện spawn xa, cách nhặt đồ, preset chết khác nhau như thế nào; không tự xác nhận đã code hoặc test Unity. Giữ V1 sandbox, ngày/đêm, Blood Moon và hệ HouseCell/Crafting.

**[Q179 ĐÃ CHỐT — A, XEM GDD §179]** Khi chết Player vẫn giữ **cả level và XP đang tích lũy**. **Q180** chuyển sang câu hỏi về bản sắc game và điểm nổi bật để hoàn thiện GDD v1.0; không hỏi lại Q177–179.

**Phạm vi:** Chỉ ghi GDD và Project Context trên `ai-context`, không sửa `main`, code gameplay hay prefab/asset.


## HD. Q179 — Player chết giữ nguyên level hiện tại và toàn bộ XP đang tích lũy (01/11/2026)

**[GDD v0.168 §179 — ĐÃ CHỐT A]** Người dùng trả lời: **“GDD câu 179: A”**. Khi Player chết và hồi sinh, **level hiện tại cùng phần XP đã tích lũy tới level tiếp theo vẫn giữ nguyên**, không reset hoặc làm mất XP vì chết. Phân biệt rõ **nâng cấp nhận từ việc lên level** đã được §177 chốt giữ nguyên, với **chính level và thanh tiến độ XP** được §179 mới chốt giữ. Không tự mặc định những thẻ hiếm kiếm từ ngoài World có cùng cách lưu khi chết nếu chưa quyết định.

**Giữ §§177–178:** đồ và vũ khí đang mang rơi ở vị trí chết; hồi sinh tại nơi ngẫu nhiên cách xa; World, HouseCell, Crafting station và công trình/vật thể đã đặt giữ nguyên ở mọi mức độ khó. Các preset độ khó có thể khác nhau ở những hậu quả **khác**; không tạo ngoại lệ mất level/XP hoặc mất World trái lựa chọn mới. Những giới hạn như cự ly hồi sinh, trạng thái thẻ hiếm, nhặt lại đồ, số preset và Save/Load vẫn để mở. **Chỉ thiết kế V1, chưa triển khai/test Unity.**

**[Q180 ĐÃ CHỐT — D, XEM GDD §180]** Cả ba nhóm đặc trưng đều quan trọng, không chọn một điểm trội độc tôn: chiến đấu/ngắm thủ công + XP/nâng cấp; sinh tồn lâu dài; thế giới mở/khám phá/Loot/Crafting/HouseCell. Q181 hỏi phạm vi NPC V1, không thêm hệ nhiệm vụ.

**Phạm vi:** Cập nhật tài liệu AI trên nhánh `ai-context`, không sửa `main`, gameplay, prefab hoặc asset Unity.


## HE. Q180 — Bản sắc Zimbo.exe có cả ba nhóm đặc trưng quan trọng (01/11/2026)

**[GDD v0.169 §180 — ĐÃ CHỐT D]** Người dùng trả lời: **“GDD câu 180: D”**. Game muốn được nhớ đến vì **sự kết hợp cả ba nhóm đặc trưng**, không chọn một nhóm làm điểm trội độc tôn: **(1) chiến đấu/ngắm bắn thủ công, tiêu diệt Zimbo nhận XP và nâng cấp; (2) sinh tồn lâu dài trước áp lực tăng theo ngày và Blood Moon; (3) khám phá thế giới mở, Loot, Crafting và xây nhà HouseCell**. Đây là **ba nhóm trụ cột nhận diện**, có thể diễn đạt thành trụ cột thiết kế trong GDD v1.0, không mặc định đã code/test hết. Giữ §175: trong mỗi phiên, hoạt động trọng tâm vẫn chiến đấu/XP/nâng cấp kèm sinh tồn; §180 là nói về **bản sắc toàn game**, không buộc chia đều thời gian chơi.

**Giữ các giới hạn:** Game V1 thế giới mở Sandbox không có kết thúc bắt buộc, không có hệ nhiệm vụ (§§107,113); V1 chơi đơn, multiplayer sau V1 (§110); HouseCell và Crafting rộng thuộc phạm vi thiết kế V1 (§§111,123). Chưa chốt elevator pitch quảng bá, UI/âm thanh và đối tượng người chơi. Chỉ là quyết định thiết kế, chưa lập trình/test Unity.

**[Q181 ĐÃ CHỐT — A, XEM GDD §181]** Game V1 **không có NPC** và vẫn **không có hệ nhiệm vụ** (§113). **Q182** hỏi hướng hiển thị HUD/UI cho V1; không tự bổ sung NPC hoặc thương nhân.

**Phạm vi:** Chỉ đồng bộ GDD và Project Context trên nhánh `ai-context`; không sửa `main`, gameplay, prefab hoặc asset Unity.


## HF. Q181 — Game V1 không có NPC (01/11/2026)

**[GDD v0.170 §181 — ĐÃ CHỐT A]** Người dùng trả lời nguyên văn: “GDD câu 181: A”. Trong Game V1, **không có NPC** (không có NPC trang trí/bối cảnh, trao đổi, thương nhân, tương tác hỗ trợ sinh tồn hoặc giao nhiệm vụ). Giữ §113: **V1 không có hệ thống nhiệm vụ**. Zimbo là kẻ địch và vẫn tồn tại như quyết định trước; “không NPC” không có nghĩa bỏ Zimbo. Không tự cấm NPC ở phiên bản sau V1, cũng không thêm tiền tệ/thương mại từ các phương án chưa chọn. Chỉ là **quyết định thiết kế V1, chưa code/test Unity**.

**Giữ bản sắc Q180:** chiến đấu/ngắm bắn thủ công + XP và nâng cấp, sinh tồn lâu dài, khám phá World mở và Loot/Crafting/HouseCell đều quan trọng. Không đổi luật Save/Load, Blood Moon hoặc độ khó đã chốt.

**[Q182 ĐÃ CHỐT — A, XEM GDD §182]** HUD V1 tối giản, thông tin thiết yếu thường trực; chi tiết xem trong menu. **Q183** chuyển sang môi trường/chủ đề chính của V1; không tự chọn một khu vực khi người dùng chưa xác nhận.

**Phạm vi:** Chỉ đồng bộ tài liệu AI trên `ai-context`, không sửa `main`, code gameplay, prefab hoặc asset Unity.


## HG. Q182 — HUD Game V1 tối giản, thông tin chi tiết trong menu (01/11/2026)

**[GDD v0.171 §182 — ĐÃ CHỐT A]** Người dùng trả lời nguyên văn: “GDD câu 182: A”. **HUD khi chơi Game V1 theo hướng tối giản**, chỉ hiển thị những thông tin thiết yếu thường trực, còn thông tin chi tiết khác xem trong **menu** khi Player cần. Đây là quyết định về **mật độ hiển thị**, **không** xóa hay loại bỏ các cơ chế đã chốt như HP, đói/khát, XP, vũ khí, Crafting. **Chưa chốt** chỉ số nào phải hiện liên tục, cách cảnh báo tạm thời, mini-map, bố cục, style, nút và cách mở menu. Không mặc định có chức năng chuyển giữa hai kiểu HUD gọn/đầy đủ. Những icon/thanh tiến độ đặt trên trạm Crafting (§164) vẫn giữ nguyên, không mặc định chuyển vào HUD màn hình.

**Giữ bản sắc §180:** chiến đấu + XP/nâng cấp, sinh tồn lâu dài, khám phá/Loot/Crafting/HouseCell đều là trụ cột. HUD gọn để Player quan sát hành động và World. Đây là **thiết kế chưa code/test Unity**.

**[Q183 ĐÃ CHỐT — KHÁC, XEM GDD §183]** Bối cảnh/môi trường V1 phụ thuộc vào **asset và Chunk prefab thực tế do người dùng làm**, không ép chọn A/B/C hoặc tự tưởng tượng một biome. **Q184** chuyển sang tiêu chí hoàn thiện Game V1; không tiếp tục hỏi loại môi trường.

**Phạm vi:** Chỉ cập nhật hai tài liệu AI trên nhánh `ai-context`; không sửa `main`, code gameplay, prefab hoặc asset Unity.


## HH. Q183 — Môi trường do asset và Chunk prefab của người dùng quyết định (01/11/2026)

**[GDD v0.172 §183 — ĐÃ CHỐT KHÁC + GHI CHÚ]** Người dùng trả lời nguyên văn: “GDD câu 183: Khác. Ghi chú: cái đó do asset với prefab tôi làm hỏi làm gì?”. **Không ép người dùng chọn nhãn đô thị, nông thôn hoặc ven đô trên giấy**, vì bối cảnh và bố cục World V1 **phụ thuộc vào những asset và Chunk prefab mà chính người dùng đã tạo/chọn và có thể triển khai**. Không tự mô tả asset/prefab chưa được xem hoặc chưa có chứng cứ. Khi làm việc với map/visual, cần đọc asset/prefab/screenshot đã có trước khi kết luận; không hỏi đi hỏi lại những chi tiết có thể suy ra đúng từ tài nguyên thực tế.

**Giữ quyết định trước:** §118 World vô hạn ghép các Chunk prefab do người dùng dựng thủ công, theo seed và tải/dỡ theo Player; §120 V1 tập trung phạm vi môi trường chính, không hạn chế chỉ một prefab và **không buộc người dùng tự chọn chủ đề bằng A/B/C**. Không tự gán phong cách, biome hoặc loại địa hình có sẵn trong kho asset. Quyết định này là **quy trình thiết kế theo tài nguyên** chứ không xác nhận đã thực hiện/kiểm thử Unity.

**[Q184 ĐÃ TRẢ LỜI — XEM GDD §184]** Người dùng chọn B: gameplay V1 ổn định **và** nội dung đa dạng, cân bằng, trải nghiệm đạt mức hoàn thiện mong muốn mới được coi là hoàn thành sản phẩm; khác với GDD v1.0. Q185 hỏi hướng âm thanh theo trạng thái chơi, không hỏi chi tiết thuộc asset/prefab.

**Phạm vi:** Chỉ cập nhật tài liệu AI trên `ai-context`, không sửa `main`, gameplay, prefab hoặc asset Unity.


## HI. Q184 — Game V1 chỉ hoàn thành khi gameplay, nội dung, cân bằng và trải nghiệm đều đạt yêu cầu (01/11/2026)

**[GDD v0.173 §184 — ĐÃ CHỐT B]** Người dùng trả lời nguyên văn “GDD câu 184: B”. Mốc **Game V1 hoàn thành** đòi hỏi **cả hệ thống gameplay V1 chạy ổn định** lẫn **nội dung/đa dạng tình huống, cân bằng gameplay và chất lượng trải nghiệm đạt mức hoàn thiện mà người dùng mong muốn**. Không coi “các hệ thống nối được, chạy được” là đủ hoàn thành V1 theo A. Không tự thêm điều kiện bắt buộc đã phát hành công khai, đóng gói bán hàng theo C.

**[PHÂN BIỆT GDD VÀ GAME]** **GDD v1.0** là tài liệu thiết kế được chốt đủ cho phát triển, còn **Game V1 hoàn thành** là mốc triển khai và kiểm thử thực tế có nội dung và polish đạt yêu cầu. Duyệt GDD không chứng minh game chạy trong Unity, và chọn tiêu chí B không có nghĩa game đã hoàn thành. Phải đánh giá cả ba trụ cột §180: chiến đấu/XP/nâng cấp, sinh tồn lâu dài/Blood Moon, khám phá/Loot/Crafting/HouseCell. Nội dung môi trường do asset/prefab người dùng làm (§183). Các chỉ tiêu chi tiết chỉ định khi có cơ sở, không tự gán số.

**[Q185 ĐÃ CHỐT — A + GHI CHÚ, ĐÃ BỔ SUNG, XEM GDD §185]** Âm thanh môi trường là chính, có thể nhạc nền nhẹ/nhỏ; nhạc hồi hộp lúc HP thấp và vừa nhận sát thương, nhưng sau thời gian không chịu thêm damage thì chuyển mượt về bình thường **dù còn ít HP**. Q186 vẫn chờ trả lời, không hỏi thêm chi tiết âm thanh.

**Phạm vi:** Chỉ cập nhật GDD và Project Context trên `ai-context`; không sửa `main`, gameplay, prefab hoặc asset Unity.


## HJ. Q185 — Âm thanh môi trường chủ đạo, nhạc hồi hộp tạm thời khi HP thấp và vừa nhận sát thương (01/11/2026)

**[GDD v0.174 §185 — ĐÃ CHỐT A + GHI CHÚ ƯU TIÊN]** Người dùng: “GDD câu 185: A. Ghi chú: có thể nhạc nền nhẹ nhỏ ở nền thoi và có chuyển mượt sang hồi hộp khi thấp máu”. Hướng âm thanh V1: **ưu tiên âm thanh môi trường**, không dùng nhạc hành động luôn thường trực; **có thể có nhạc nền nhẹ, nhỏ tiếng**, làm lớp phụ phía sau. **Khi Player còn ít HP và vừa nhận sát thương**, âm thanh/nhạc **chuyển mượt sang không khí hồi hộp**, không cắt gắt; **nếu một khoảng thời gian không chịu thêm sát thương thì nhạc chuyển mượt lại bình thường dù HP vẫn thấp**. “Có thể” không đồng nghĩa nhạc nền bắt buộc chạy thường xuyên. Không tự đặt ngưỡng HP, **thời gian chờ không nhận sát thương**, thời gian fade, loại nhạc cụ thể, quy tắc khi hồi HP, hay nhạc bắt buộc theo combat/Blood Moon. Thông số cân bằng phải chỉnh được trong Unity Inspector (§77) khi triển khai. Chỉ thiết kế, chưa code/test.

**Giữ định hướng:** §116 phối hợp sinh tồn căng thẳng và chiến đấu hành động; §182 HUD tối giản. Không suy diễn rằng người dùng đã có file nhạc/asset âm thanh. Vẫn cần xem asset thực tế khi triển khai.

**[BỔ SUNG SAU Q185, 01/11/2026]** Người dùng nói: “sau khi nhận damage 1 thời gian và vẫn trạng thái ít máu không nhận sát thương nữa thì chuyển nhạc lại bình thường”. Đây là yêu cầu **kết thúc trạng thái hồi hộp theo thời gian không bị damage**, chứ không bắt buộc hồi máu trước. Nếu tiếp tục chịu sát thương thì chưa đủ khoảng chờ. Các thông số thời gian/ngưỡng/fade phải chỉnh được Unity Inspector (§77) khi triển khai; chưa code/test.

**[Q186 ĐÃ CHỐT — A, XEM GDD §186]** Lên level: game trình ra **một số thẻ ngẫu nhiên**, Player **chọn một**; chưa chốt số lượng, xác suất, tạm dừng khi chọn. Thẻ hiếm nhặt trong World vẫn là nguồn riêng (§107). **Q187** xác nhận elevator pitch dự thảo, sau đó rà soát tiêu chí GDD v1.0.

**Phạm vi:** Chỉ cập nhật hồ sơ AI trên nhánh `ai-context`; không sửa `main`, gameplay, prefab hay asset Unity.


## HK. Q186 — Khi lên level chọn một trong các thẻ nâng cấp ngẫu nhiên (01/11/2026)

**[GDD v0.176 §186 — ĐÃ CHỐT A]** Người dùng trả lời: “GDD câu 186: A”. Khi Player lên level qua XP từ Zimbo, **game đưa ra một số thẻ nâng cấp ngẫu nhiên trong tập hợp hợp lệ và Player chủ động chọn một thẻ**. Không phải chọn tự do bất kỳ thẻ nào (B) hay game tự trao một thẻ không cần quyết định (C). Giữ §107: thẻ hiếm có thể nhặt trong World ngoài nguồn lên level. Giữ §§177–179: nâng cấp nhận từ level, level hiện tại và XP vẫn được giữ khi chết; World/công trình được giữ, đồ/vũ khí rơi tại chỗ chết, hồi sinh ngẫu nhiên ở xa.

**[CHƯA CHỐT]** Số thẻ mỗi lần, độ hiếm và xác suất, giới hạn lặp, UI chọn, pause/time scale khi lựa chọn, cách xử lý lên nhiều level, điều kiện của từng thẻ. Không tự suy ra từ game lấy cảm hứng hoặc đặt mặc định Unity. Chỉ là quyết định GDD, chưa xác nhận đã lập trình/test.

**[Q187 ĐÃ CHỐT — A, XEM GDD §187]** Người dùng duyệt **nguyên văn** elevator pitch, đưa vào GDD §2 như bản chính thức. **Q188** là lựa chọn về cách chốt khung GDD v1.0 và đưa chi tiết chưa chốt vào backlog, không hỏi thêm câu nhỏ trước khi cần.

**Phạm vi:** Chỉ cập nhật tài liệu AI trên `ai-context`, không sửa `main`, code Unity, prefab hoặc asset.


## HL. Q187 — Phê duyệt nguyên văn elevator pitch và rà soát điều kiện GDD v1.0 (01/11/2026)

**[GDD v0.177 §187 — ĐÃ CHỐT A]** Người dùng trả lời nguyên văn: “GDD câu 187: A”. Câu giới thiệu chính thức đã được người dùng phê duyệt nguyên văn:

> Zimbo.exe là game sinh tồn Sandbox thế giới mở, nơi người chơi ngắm bắn thủ công chống lại Zimbo, nhận XP và chọn thẻ nâng cấp, khám phá, Loot, Crafting và xây dựng để sống sót càng lâu càng tốt trước nguy hiểm tăng theo ngày và các kỳ Blood Moon.

**[TÁC ĐỘNG]** GDD §2 chuyển từ bản nháp sang **elevator pitch đã chốt**, thể loại chính được mô tả bằng khung game sinh tồn Sandbox thế giới mở, ngắm bắn thủ công, XP/thẻ nâng cấp, sinh tồn lâu và Loot/Crafting/HouseCell. **Không suy ra** auto-attack, vòng chơi Vampire Survivors hoặc tính năng ngoài phạm vi. Đây là phê duyệt câu chữ, không xác nhận gameplay đã lập trình/test hay Game V1 đã hoàn thành.

**[RÀ SOÁT GDD §15 SAU Q187]** Cơ sở để hoàn thiện GDD khung v1.0 đã có: thể loại và pitch (§187); ba nhóm trụ cột (§180); core/session/meta và sandbox không cần kết thúc (§§107,175); hậu quả chết và tiến trình (§§177–179); phạm vi V1 (chơi đơn, không NPC/quest, HouseCell/Crafting, đói/khát) (§§110–113,123,181); Zimbo/Blood Moon (§§117,176); World Chunk prefab làm tay/seed và asset-driven (§§118,183); HUD tối giản và âm thanh theo HP/sát thương (§§182,185); nhiều World, Auto/Manual Save (§§114–115); tiêu chí hoàn thiện Game V1 (§184). **Chưa chốt** các con số cân bằng, loại asset/prefab cụ thể, đối tượng người chơi, ngưỡng hiệu năng và điều kiện phát hành công khai. Không tự điền khoảng trống và không nhầm **GDD v1.0** với **Game V1 hoàn thành**.

**[Q188 ĐÃ CHỐT — A, XEM GDD §188]** Chốt **khung GDD v1.0 từ quyết định đã duyệt** và lập backlog minh bạch, không tự đặt thông số; không kéo dài chuỗi hỏi thiết kế. **Không có Q189 tự động**.

**Phạm vi:** Chỉ đồng bộ GDD và Project Context trên nhánh `ai-context`, không sửa `main`, code Unity, prefab hoặc asset.


## HM. Q188 — Chốt GDD v1.0 khung định hướng; backlog vẫn chưa quyết định (01/11/2026)

**[GDD v1.0 §188 — ĐÃ CHỐT A]** Người dùng trả lời nguyên văn: “GDD câu 188: A”. Theo lựa chọn này, **GDD v1.0 đã được chốt ở MỨC KHUNG THIẾT KẾ**, từ các quy tắc, trụ cột và scope đã được duyệt; tất cả phần thiếu **được ghi minh bạch ở backlog GDD §188.4**, không tự điền thông số hoặc cơ chế chưa xác nhận. Tài liệu vẫn là GDD sống có thể bổ sung khi người dùng quyết định thêm; **không có Q189 bắt buộc**. Điều này **không** xác nhận Game V1 đã hoàn tất, code/test toàn bộ hoặc phát hành.

**[NỘI DUNG ĐÃ CÓ NGUỒN CHỐT — TÓM TẮT, ĐỌC GDD §188 VÀ CHI TIẾT LIÊN QUAN]** Elevator pitch chính thức §187; ba trụ cột chiến đấu + XP/thẻ, sinh tồn dài hạn/Blood Moon và khám phá/Loot/Crafting/HouseCell (§180); các vòng lặp gameplay (§§3,107,175); chết giữ level/XP/nâng cấp level, thả đồ/vũ khí nơi chết, respawn ngẫu nhiên ở xa, giữ World/công trình mọi preset (§§177–179); V1 chơi đơn, PC trước, không NPC/quest, có nhiều Zimbo nhưng chưa cần boss (§§110,113,117,181); World vô hạn ghép Chunk prefab dựng tay, seed, streaming và bối cảnh dựa asset thực (§§118,183); HUD tối giản (§182); âm thanh môi trường, nhạc nhẹ và hồi hộp khi HP thấp/vừa chịu damage rồi trở lại bình thường sau thời gian không nhận damage (§185); nhiều World và Auto/Manual Save (§§114–115); tiêu chí Game V1 hoàn thiện ổn định, có nội dung, cân bằng và polish (§184).

**[BACKLOG CHƯA DUYỆT — QUẢN LÝ TẠI GDD §188.4]** P1: chi tiết/balance Zimbo, thẻ, vũ khí, preset độ khó và bảo toàn save/streaming/Crafting; P2: HUD/UI, audio, hiện trạng asset/prefab/Chunk/loot/recipe và chất lượng playtest; P3: đối tượng người chơi, cấu hình/hiệu năng, kế hoạch/kênh phát hành và các trường hợp biên. **Không tự thêm luật, con số, tên asset/biome, mục tiêu FPS hoặc thời hạn như thể đã được người dùng xác nhận.** Mọi giá trị cân bằng đã chọn cần chỉnh được trong Unity Inspector theo §77.

**[QUY TRÌNH CHAT SAU Q188]** Hỗ trợ trực tiếp yêu cầu tiếp theo của người dùng. Nếu làm Unity/code phải đọc hiện trạng thực tế và đối chiếu GDD; nếu thêm quyết định mới, lưu đúng hai tài liệu GDD và Context trên ai-context. Không tiếp tục trắc nghiệm chỉ để tăng số Q và không hỏi lại lựa chọn đã xác nhận. Không thay đổi main, code Unity, prefab, asset, roadmap hoặc dashboard khi chỉ đang chốt tài liệu thiết kế.

**Trạng thái:** GDD v1.0 — **KHUNG THIẾT KẾ ĐÃ CHỐT**; Game V1 **CHƯA ĐƯỢC XÁC NHẬN HOÀN THÀNH**.

## HN. Bàn giao GDD — Thời lượng 1 ngày World = 15 phút thực (02/11/2026)

**[ĐÃ CHỐT — D + GHI CHÚ 15 PHÚT]** Người dùng trả lời “GDD — Thời lượng một ngày World: D. Khác / Chưa quyết định; Ghi chú: 15 phút”. **Ghi chú là quyết định rõ ràng:** 24 giờ World = **15 phút thực khi World đang chạy bình thường, không Pause**, tốc độ đồng hồ = 96×; 1 giờ World = 37,5 giây thực. Không dùng nhãn D để ghi thành chưa quyết định. Chi tiết đầy đủ được lưu ở cuối Phụ lục A GDD.

**[GIỮ NGUYÊN]** World mới bắt đầu 06:00 ngày 01/01/2050, lịch dương Gregorian có năm nhuận; mỗi tháng đúng một trăng tròn là Blood Moon, ngày được chọn ngẫu nhiên thuộc 14–16 và phải ổn định qua Save/Load. Không tự ấn định giờ sáng/tối hoặc đồng hồ có chạy khi mở các menu và khi Pause hay không.

**[KHOẢNG TRỐNG GDD ƯU TIÊN TIẾP THEO]** Giờ bắt đầu/kết thúc ban đêm theo giờ World để xác định khoảng Blood Moon từ tối tới sáng; các cách thay đổi giờ sáng/tối vẫn chưa chốt. Không tự xem 06:00 World start là giờ mặt trời mọc. Đây là quyết định tài liệu, chưa chứng minh đã code/test.

**[PHẠM VI THAO TÁC]** Chỉ cập nhật GDD và Project Context trên nhánh ai-context; không sửa main, Unity, gameplay hay roadmap.

## HO. Bàn giao GDD — Giờ sáng 05:00, tối 19:00 cố định (02/11/2026)

**[ĐÃ CHỐT — B]** Người dùng chọn “GDD — Chu kỳ sáng/tối World: B. Cố định sáng 05:00 tối 19:00.” Theo giờ World: ngày **05:00–19:00 (14 giờ)**, đêm **19:00–05:00 hôm sau (10 giờ)**, không đổi theo mùa. Với 24 giờ World = 15 phút thực không Pause: ban ngày **8 phút 45 giây**, ban đêm **6 phút 15 giây**. Ngày mới World vẫn bắt đầu **06:00 ngày 01/01/2050**, không đổi thành 05:00.

**[BLOOD MOON]** Đêm trăng tròn duy nhất mỗi tháng đã chốt diễn ra vào ngày ngẫu nhiên 14/15/16: cửa sổ Blood Moon từ **19:00 ngày sự kiện đến 05:00 sáng ngày kế tiếp**. Giữ luật spawn/buff/cảnh báo cũ; không tự gán giá trị cân bằng.

**[CHƯA CHỐT]** Chuyển cảnh ánh sáng/fade, hiệu ứng thời tiết, cách hiện giờ trên HUD; ưu tiên tiếp theo là **World Time/gameplay có Pause khi người chơi mở Inventory/Crafting/Build UI/chọn thẻ nâng cấp hay không**. Đây là tài liệu thiết kế, chưa kiểm chứng code/test Unity.

**[PHẠM VI]** Chỉ GDD và Project Context trên ai-context, không sửa main, code, prefab, asset hay roadmap.

## HP. Bàn giao GDD — UI không Pause; chủ động mở chọn thẻ nâng cấp (02/11/2026)

**[ĐÃ CHỐT — C + GHI CHÚ]** Người dùng chọn **“Không giao diện nào Pause World”**, đồng thời nêu rõ khi lên cấp **màn chọn thẻ không hiện tự động**, chỉ mở khi Player chủ động **nhấn icon hoặc phần level**. Inventory, Crafting, Build UI và giao diện chọn thẻ nâng cấp không tự tạm dừng World Time, Zimbo hay các diễn biến gameplay khi mở.

**[GIỮ §186]** Lúc vào lựa chọn thẻ, Player được đề xuất một số thẻ nâng cấp ngẫu nhiên và chọn một. Không tự trao thẻ, không tự bật UI khi level tăng; tránh gián đoạn combat. Không suy rộng việc không tự Pause sang hủy quyền Pause chủ động hoặc quy tắc thoát World §145.

**[CHƯA CHỐT — ƯU TIÊN KẾ TIẾP]** Nếu Player lên nhiều level mà chưa bấm icon/level, số lượt nâng cấp đang chờ được lưu/truy xuất/chọn như thế nào? Cách hiển thị icon có lượt chưa dùng, đóng UI chưa chọn, số thẻ xuất hiện và trạng thái Input khi UI mở cũng chưa chốt. Đây là quyết định GDD, **chưa code/test Unity**.

**[PHẠM VI]** Chỉ hai file tài liệu trên `ai-context`; không sửa `main`, code, prefab, asset hoặc roadmap.

## HQ. Bàn giao GDD — Tích lũy lượt chọn thẻ nâng cấp, không ép chọn hết (02/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận: “GDD — Xử lý lượt chọn thẻ chưa sử dụng: B. Tích lũy toàn bộ, có thể chọn một lượt rồi đóng giao diện và để lượt còn lại sau.” Tích lũy **đầy đủ mọi lượt chọn nâng cấp chưa dùng** từ các lần lên level; không mất lượt khi lên nhiều level. Player chủ động nhấn icon hoặc phần level để mở lựa chọn, có thể chọn **một thẻ cho một lượt**, đóng UI và dùng các lượt còn lại sau. Không bắt buộc chọn liên tục đến hết; UI vẫn **không Pause World** và không tự bật lúc lên cấp.

**[GIỮ §186]** Mỗi lượt đề xuất một số thẻ ngẫu nhiên để Player chọn một; chưa chốt số lựa chọn. Những lượt chưa dùng cần được bảo toàn khi Save/Load theo định hướng lưu tiến trình Player/World, nhưng chi tiết lưu chưa duyệt.

**[CHƯA CHỐT — ƯU TIÊN TIẾP THEO]** Player mở bộ thẻ nhưng đóng UI **chưa chọn**, lần mở sau giữ nguyên bộ thẻ hay sinh lại? Cũng chưa quyết định cách hiển thị số lượt chưa dùng, cơ chế chọn khi UI đang mở, và cấu trúc lưu dữ liệu. Không tự giả định.

**[PHẠM VI]** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không sửa main, code, prefab, asset hay roadmap.

## HR. Bàn giao GDD — Giữ bộ thẻ qua đóng/mở, mỗi thẻ được roll lại một lần (02/11/2026)

**[ĐÃ CHỐT — A + GHI CHÚ]** Người dùng chọn “A. Giữ nguyên bộ thẻ đến khi chọn một thẻ” và ghi chú rõ: “các thẻ giữ nguyên dù tắt mở lại. và mỗi thẻ đều có 1 lần roll lại.” **Giữ nguyên bộ thẻ đang chờ khi Player đóng/mở giao diện mà chưa chọn**, không tạo ngẫu nhiên bộ mới chỉ vì đóng/mở. **Mỗi thẻ đang hiển thị có một lượt roll lại riêng**, không phải một lần roll chung toàn bộ bộ thẻ. Mọi lượt nâng cấp chưa dùng vẫn tích lũy, có thể dùng từng lượt rồi đóng UI; giao diện chỉ mở thủ công và không Pause World.

**[CẦN BẢO TOÀN DỮ LIỆU]** Nội dung/ID bộ thẻ đang chờ và lượt roll đã dùng theo từng thẻ phải được bảo toàn qua việc đóng/mở và phù hợp yêu cầu Save/Load tiến trình Player/World. Chưa duyệt schema hay cách lưu cụ thể; chưa xác nhận tính năng đã code/test Unity.

**[CHƯA CHỐT — ƯU TIÊN KẾ TIẾP]** Khi roll lại một thẻ, có cho trùng thẻ cũ hoặc trùng thẻ khác trong bộ không? Quy tắc lọc trùng, số thẻ mỗi lượt, chuyển/không chuyển quyền roll còn dư sang lượt tiếp theo, cách hiển thị trạng thái roll là các vấn đề riêng chưa chốt.

**[PHẠM VI]** Chỉ GDD và Project Context trên `ai-context`; không sửa `main`, code Unity, prefab, asset hoặc roadmap.

## HS. Bàn giao GDD — Roll lại không trùng thẻ cũ hay thẻ đang hiển thị (02/11/2026)

**[ĐÃ CHỐT — B]** Người dùng trả lời: “GDD — Quy tắc trùng thẻ khi roll lại: B. Không trùng thẻ cũ và bất kỳ thẻ đang hiển thị.” Khi roll lại một thẻ, kết quả **phải khác thẻ trước khi roll ở vị trí đó và tất cả các thẻ khác đang hiển thị trong bộ hiện tại**. Mỗi thẻ vẫn có một lượt roll lại riêng; đóng/mở UI không làm mới bộ thẻ, mọi lượt nâng cấp chưa dùng được tích lũy, màn thẻ chỉ mở thủ công và không Pause World.

**[CHƯA CHỐT — ƯU TIÊN TIẾP THEO]** Khi không còn thẻ hợp lệ trong pool sau lọc trùng, xử lý nút roll/lượt roll như thế nào? Chưa có quy tắc về pool đủ điều kiện, rarity, số thẻ mỗi lượt và lượt roll còn lại khi hoàn thành một lượt chọn. Không tự cho phép trùng hoặc tự trừ lượt roll vô ích; cần hỏi người dùng để chốt tình huống này.

**[SAVE/LOAD]** Cần bảo toàn bộ thẻ và trạng thái roll theo vị trí khi đóng/mở và phù hợp Save/Load; đây là yêu cầu thiết kế, chưa xác nhận đã code/test Unity.

**[PHẠM VI]** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`, không thay main, code Unity, prefab, asset hoặc roadmap.

## HT. Bàn giao GDD — Mở rộng ứng viên roll và thẻ đã sở hữu tăng cấp khi chọn lại (02/11/2026)

**[ĐÃ CHỐT — C + GHI CHÚ ƯU TIÊN]** Người dùng chọn **mở rộng danh sách thẻ hợp lệ khi không còn ứng viên roll**, nhưng **vẫn không cho kết quả trùng thẻ đang roll hoặc các thẻ khác đang hiển thị**. Ghi chú đính chính giới hạn chống trùng: **không cần khác tất cả nâng cấp Player đang sở hữu**. Thẻ của nâng cấp đã có vẫn được đưa vào ứng viên nếu không trùng bộ thẻ trên màn hình; **chọn lại thẻ đã sở hữu sẽ tăng cấp nâng cấp đó**.

**[GIỮ NGUYÊN]** Mỗi thẻ có một lượt roll riêng; đóng/mở UI chưa chọn giữ nguyên thẻ và lượt roll; các lượt chọn thẻ chưa dùng tích lũy; màn thẻ mở khi Player nhấn icon/level và không Pause World. Không tự tạo bản sao nâng cấp đã sở hữu khi chọn lại.

**[CHƯA CHỐT]** Cấp tối đa của nâng cấp, mức tăng khi lên cấp, pool/điều kiện mở rộng, xử lý nếu ngay cả pool mở rộng vẫn không có ứng viên không trùng, tỷ lệ rarity và cách lưu trạng thái. **Ưu tiên tiếp theo hỏi giới hạn cấp nâng cấp**, không tự gán max level hay coi luôn có ứng viên mới. Chưa có bằng chứng code/test Unity.

**[PHẠM VI]** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`, không chỉnh `main`, code Unity, prefab, asset hoặc roadmap.

## HU. Bàn giao GDD — Giới hạn cấp riêng theo loại nâng cấp (02/11/2026)

**[ĐÃ CHỐT — B + GHI CHÚ]** Người dùng chọn **“Mỗi nâng cấp có giới hạn riêng cấu hình Inspector”**, làm rõ rằng tùy **tính thực dụng, đặc điểm và sức mạnh** từng nâng cấp, một thẻ có thể **chỉ một cấp, hữu hạn nhiều cấp hoặc vô hạn cấp**. Không tự đặt giới hạn chung, không tự gán giới hạn cho từng thẻ cụ thể hoặc công thức sức mạnh. Các giới hạn hữu hạn phải chỉnh được riêng qua Unity Inspector.

**[GIỮ NGUYÊN]** Chọn lại nâng cấp đang sở hữu để tăng cấp nếu còn khả năng lên cấp; không tạo bản sao. Chống trùng lúc roll chỉ dựa vào thẻ bị roll và các thẻ đang hiển thị, không loại tất cả thẻ Player đang sở hữu. Các lượt chọn chưa dùng tích lũy; mỗi thẻ có một reroll; UI không Pause và chỉ mở thủ công.

**[CHƯA CHỐT — ƯU TIÊN TIẾP THEO]** **Thẻ đã đạt cấp tối đa hữu hạn** hoặc chỉ một cấp đã được chọn có còn xuất hiện trong bộ thẻ để chọn/roll lại không? Chưa duyệt điều kiện pool, tỷ lệ rarity, mức tăng cấp, xử lý khi pool mở rộng vẫn cạn. Không suy diễn mỗi thẻ đều có MaxLevel hữu hạn. Chỉ ghi tài liệu trên nhánh `ai-context`; chưa kiểm chứng code Unity.

## HV. Bàn giao GDD — Lọc thẻ đã đạt Max Level khỏi lựa chọn và reroll (02/11/2026)

**[ĐÃ CHỐT — A]** Người dùng chọn “GDD — Xử lý thẻ nâng cấp đã đạt Max Level: A. Không xuất hiện trong lựa chọn hoặc roll lại.” Thẻ Player đã sở hữu và đạt **giới hạn cấp hữu hạn** không được xuất hiện trong bộ thẻ ban đầu hoặc kết quả reroll, kể cả pool mở rộng. Thẻ chỉ một cấp cũng bị loại sau khi nhận.

**[GIỮ NGUYÊN]** Thẻ vô hạn không có Max Level nên không bị loại theo quy tắc này. Thẻ đã sở hữu nhưng còn cấp vẫn được phép xuất hiện; chọn lại sẽ tăng cấp. Giới hạn cấu hình riêng Inspector từng nâng cấp. Reroll không trùng thẻ vừa bị thay thế và các thẻ đang hiển thị, mỗi vị trí một lượt; bộ thẻ giữ nguyên khi đóng/mở, UI mở thủ công và không Pause World; lượt nâng cấp chưa dùng tích lũy.

**[CHƯA CHỐT — ƯU TIÊN TIẾP THEO]** Nếu đã loại Max Level, chống trùng và mở rộng pool mà vẫn hết thẻ hợp lệ để roll, nút roll và lượt roll phải xử lý ra sao? Việc thiếu thẻ để lấp số slot cũng chưa chốt. Chưa xác nhận code/test Unity.

**[PHẠM VI]** Chỉ GDD và Project Context trên `ai-context`, không sửa `main`, code Unity, prefab, asset hoặc roadmap.

## HW. Bàn giao GDD — Endgame chỉ còn thẻ nâng cấp vô hạn (02/11/2026)

**[ĐÃ CHỐT MỘT PHẦN — D + GHI CHÚ QUAN TRỌNG]** Người dùng yêu cầu giải thích rõ tình huống hết ứng viên reroll; đồng thời xác nhận: nếu Player chơi lâu, đã chọn tất cả nâng cấp và **mọi nâng cấp hữu hạn đã đạt Max Level**, các thẻ còn được đề xuất **chỉ là nâng cấp không giới hạn cấp**. Không hiện lại thẻ hữu hạn Max Level, không loại thẻ vô hạn chỉ vì Player sở hữu rồi. Chọn lại thẻ vô hạn tiếp tục tăng cấp; mỗi slot vẫn có một reroll không trùng thẻ cũ hoặc thẻ khác đang hiển thị.

**[CHƯA CHỐT — PHÂN BIỆT]** Hết nâng cấp hữu hạn **khác** hết ứng viên hợp lệ để reroll. Ví dụ thuần giả định: pool chỉ còn A/B/C vô hạn, màn đang hiện A/B/C, reroll A không được cho A/B/C vì quy tắc chống trùng. Không rõ nên khóa nút roll, giữ lượt, hay một cơ chế khác; cũng chưa chốt khi pool ít hơn số slot. Không coi ví dụ A/B/C là nội dung thực tế.

**[ƯU TIÊN GDD TIẾP THEO]** Hỏi cách xử lý reroll trong ví dụ A/B/C cụ thể, không hỏi lại quyết định endgame vừa xác nhận. Chưa xác minh code/test Unity. Chỉ cập nhật GDD và Context trên `ai-context`, không sửa `main` hoặc asset/code/roadmap.

## HX. Bàn giao GDD — Danh mục thẻ đa dạng hơn ví dụ ba thẻ (02/11/2026)

**[ĐÃ XÁC NHẬN — D + GHI CHÚ]** Người dùng trả lời: “GDD — Khi mọi thẻ hợp lệ đều đang hiển thị và không còn ứng viên reroll: D. Khác / Chưa quyết định. Ghi chú: thì làm nhiều hơn 3 thẻ là được.” **Không coi ví dụ A/B/C do AI tự đưa ra là thiết kế game chỉ có ba loại thẻ**. Định hướng là tạo **nhiều hơn ba loại nâng cấp/thẻ** nhằm tăng đa dạng lựa chọn và reroll; chưa chốt tổng số, số thẻ vô hạn hay danh mục chi tiết.

**[GIỮ LUẬT CŨ]** Khi tất cả nâng cấp hữu hạn đã Max Level thì chỉ thẻ nâng cấp vô hạn còn đủ điều kiện; reroll không trùng thẻ bị thay thế hoặc những thẻ khác đang hiển thị. Lượt roll riêng từng thẻ, UI không Pause, bộ thẻ giữ nguyên khi đóng/mở chưa chọn.

**[CHƯA CHỐT]** “Nhiều hơn 3 thẻ” không xác định rõ **có bao nhiêu loại thẻ trong game** so với **bao nhiêu thẻ hiển thị trong một lượt**; không tự mặc định hiện bốn ô hoặc chỉ có bốn thẻ vô hạn. Nếu sau lọc Max Level/chống trùng vẫn thực sự hết ứng viên, xử lý nút roll vẫn chưa được chốt. **Ưu tiên tiếp theo: số thẻ hiển thị đồng thời trong mỗi lượt nâng cấp.** Quyết định GDD, chưa code/test Unity.

**[PHẠM VI]** Chỉ đồng bộ GDD và Project Context trên nhánh `ai-context`; không sửa nhánh gameplay, code, asset hoặc roadmap.

## HY. Bàn giao GDD — Mỗi lượt lựa chọn nâng cấp hiển thị 3 thẻ (02/11/2026)

**[ĐÃ CHỐT — A]** Người dùng chọn: “GDD — Số thẻ hiển thị mỗi lượt nâng cấp: A. 3 thẻ.” Mỗi lượt giao diện đưa ra **3 thẻ nâng cấp** để Player **chọn 1**, không phải toàn game chỉ có 3 loại nâng cấp. Định hướng danh mục tổng thể vẫn **nhiều hơn 3 loại**.

**[GIỮ NGUYÊN]** Mỗi thẻ trong bộ có 1 lượt reroll riêng; không trùng thẻ bị thay thế/các thẻ đang hiển thị; giữ bộ thẻ và trạng thái reroll qua đóng/mở UI; tích lũy các lượt chưa chọn, UI mở thủ công và không Pause World. Các thẻ Max Level hữu hạn bị loại, thẻ đã sở hữu còn cấp có thể lên tiếp, endgame chỉ còn thẻ vô hạn hợp lệ.

**[CHƯA CHỐT — ƯU TIÊN TIẾP THEO]** Nếu pool **thẻ hợp lệ chỉ còn 1–2 loại** trong khi giao diện bình thường hiển thị 3 thẻ, cần quy tắc xử lý số ô thẻ và việc trùng thẻ. Nếu không còn ứng viên khác để reroll dù đã mở rộng pool, cách xử lý nút/lượt reroll vẫn chưa chốt. Không mặc định tổng số loại thẻ >3 luôn bảo đảm đủ ứng viên ở cuối game.

**[PHẠM VI]** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không sửa `main`, code Unity, prefab, asset hoặc roadmap. Chưa xác nhận code/test Unity.

## HZ. Bàn giao GDD — Bổ sung thẻ vô hạn để đủ ba lựa chọn hợp lệ (02/11/2026)

**[ĐÃ CHỐT — C]** Người dùng chọn “GDD — Xử lý khi pool chỉ còn 1–2 loại thẻ hợp lệ: C. Bổ sung loại nâng cấp vô hạn mới để luôn đủ ít nhất 3.” Đây là **yêu cầu thiết kế danh mục thẻ**, không phải tự sinh thẻ mới trong runtime khi thiếu. Cần xây dựng đủ **loại nâng cấp không giới hạn cấp** để kể cả sau khi mọi nâng cấp hữu hạn đạt Max Level vẫn còn **ít nhất ba thẻ khác nhau hợp lệ**, duy trì ba ô lựa chọn. Chưa chốt danh mục hoặc giá trị từng thẻ.

**[GIỮ NGUYÊN]** Max Level hữu hạn bị loại, thẻ vô hạn đã sở hữu vẫn có thể tăng cấp; mỗi ô có một reroll, kết quả không trùng thẻ bị thay và các thẻ khác đang hiển thị. UI chỉ mở thủ công và không Pause; các lượt nâng cấp chưa chọn tích lũy.

**[CHƯA CHỐT — ƯU TIÊN KẾ TIẾP]** Có ba thẻ hợp lệ là **đủ để hiển thị**, nhưng nếu cả ba đang hiện thì chưa có **thẻ thứ tư khác** để reroll. Cần hỏi liệu danh mục thẻ vô hạn có phải đủ phong phú để luôn còn ít nhất một ứng viên reroll tại endgame, hay xử lý nút reroll nếu cạn. Không tự chốt con số loại thẻ thực tế hoặc tự phá luật chống trùng. Chưa code/test Unity.

**[PHẠM VI]** Chỉ GDD và Project Context trên `ai-context`, không thay đổi `main`, code Unity, asset, prefab hoặc roadmap.

## IA. Bàn giao GDD — Thẻ dự phòng reroll cuối game (02/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận “GDD — Thẻ dự phòng reroll cuối game: A. Bảo đảm luôn có ít nhất một loại thẻ dự phòng ngoài ba thẻ đang hiển thị.” Cần **thiết kế danh mục nâng cấp vô hạn** để sau khi nâng cấp hữu hạn đã đạt Max Level, màn nâng cấp vẫn có **ba loại thẻ khác nhau đang hiển thị và ít nhất một loại hợp lệ khác để reroll**. Với ba ô không trùng, hệ quả tối thiểu là **bốn loại thẻ hợp lệ tại thời điểm đó**, không đồng nghĩa game chỉ có đúng bốn nâng cấp vô hạn. Đây là yêu cầu danh mục nội dung, **không tự sinh thẻ khi runtime thiếu**.

**[GIỮ NGUYÊN]** Không hiển thị nâng cấp hữu hạn đã Max Level, vẫn cho chọn lại nâng cấp vô hạn để tăng cấp. Một lần reroll riêng trên mỗi vị trí, kết quả không trùng thẻ cũ hoặc thẻ khác đang hiển thị; bộ thẻ và trạng thái reroll giữ qua đóng/mở khi chưa chọn; Player tích lũy lượt chọn, mở UI chủ động, World không Pause.

**[CHƯA CHỐT — ƯU TIÊN TIẾP THEO]** Khi Player chọn một thẻ xong nhưng vẫn còn lượt nâng cấp tích lũy, lượt tiếp theo có sinh **bộ ba thẻ mới và quyền reroll mới cho từng vị trí** không? Chưa tự đặt hành vi reset reroll giữa các lượt. Danh mục cụ thể và tình huống dữ liệu lỗi khiến pool không đủ dự phòng vẫn mở. Chưa code/test Unity.

**[PHẠM VI]** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`; không chỉnh sửa main, Unity code, prefab, asset hay roadmap.

## IB. Bàn giao GDD — Bộ ba thẻ và lượt reroll mới theo mỗi lượt nâng cấp (02/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Làm mới thẻ và quyền reroll giữa các lượt nâng cấp: A. Mỗi lượt sinh bộ 3 thẻ mới, mỗi thẻ một lượt reroll mới.” Sau khi Player **chọn một thẻ hoàn tất một lượt**, lượt nâng cấp **kế tiếp** được tạo **ba thẻ ngẫu nhiên hợp lệ mới**, **mỗi thẻ một lần reroll riêng mới**. Lượt reroll chưa dùng ở lượt trước không gộp/chuyển sang lượt sau; reroll đã dùng lượt trước không ảnh hưởng quyền reroll của bộ mới.

**[KHÔNG MÂU THUẪN]** Trong **cùng một lượt**, đóng/mở giao diện chưa chọn **giữ nguyên** bộ ba thẻ và trạng thái reroll; không reset bằng thao tác đóng/mở. Tích lũy các lượt chọn còn lại; UI chỉ mở khi Player chủ động nhấn icon/level, không Pause World. Thẻ Max Level bị loại; reroll không trùng thẻ cũ hoặc hai thẻ còn lại, và endgame vẫn cần thẻ dự phòng hợp lệ.

**[CHƯA CHỐT — ƯU TIÊN TIẾP THEO]** Sau khi chọn xong một thẻ mà **còn lượt tích lũy**, UI **chuyển ngay sang bộ ba thẻ lượt tiếp theo** hay **đóng để Player chủ động mở lại**? Đây là điều hướng trong UI đã được chủ động mở, khác việc tự bật UI đúng lúc lên level. Chi tiết Save/Load bộ thẻ, pool rarity và nội dung thẻ vẫn cần chốt. Chưa có bằng chứng code/test Unity.

**[PHẠM VI]** Chỉ cập nhật hai tài liệu GDD và Project Context trên nhánh `ai-context`; không sửa `main`, code Unity, prefab, asset hoặc roadmap.

## IC. Bàn giao GDD — Tự chuyển bộ thẻ trong UI, được đóng bất cứ lúc nào (02/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Điều hướng UI giữa các lượt nâng cấp tích lũy: A. Tự hiện bộ ba thẻ mới trong UI đang mở, có thể đóng bất cứ lúc nào.” Sau khi chọn một thẻ mà **còn lượt nâng cấp tích lũy**, UI **tự chuyển ngay sang bộ ba thẻ mới của lượt kế tiếp** trong chính giao diện đang mở, không bắt đóng/mở lại hoặc nhấn “Tiếp tục”. Player **được đóng UI bất cứ lúc nào**, không bắt chọn hết. Khi mở lại trong cùng lượt chưa chọn, giữ nguyên bộ ba thẻ và trạng thái reroll.

**[GIỮ NGUYÊN]** Lên level không tự bật giao diện; chỉ khi Player đã chủ động mở UI thì mới tự chuyển qua các lượt bên trong. Mỗi lượt có ba thẻ mới, mỗi thẻ một reroll mới; reroll không dùng từ lượt trước không chuyển sang lượt sau. World không Pause. Thẻ hữu hạn Max Level bị loại; thẻ vô hạn đã sở hữu vẫn có thể lên cấp; endgame có thẻ dự phòng reroll hợp lệ.

**[CHƯA CHỐT — ƯU TIÊN TIẾP THEO]** Khi Player **chọn thẻ cuối cùng và hết lượt nâng cấp tích lũy**, UI nên tự đóng về gameplay hay hiển thị trạng thái kết thúc? Chưa chốt cách báo số lượt đang chờ, Save/Load trạng thái thẻ và hiệu ứng UI. Chưa xác minh code/test Unity.

**[PHẠM VI]** Chỉ cập nhật GDD và Project Context trên nhánh `ai-context`, không sửa `main`, Unity code, prefab, asset hoặc roadmap.

## ID. Bàn giao GDD — Tự đóng UI sau lượt nâng cấp cuối cùng (02/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Xử lý UI khi hoàn tất lượt nâng cấp cuối cùng: A. Tự động đóng UI.” Sau khi Player chọn thẻ ở lượt cuối và không còn lượt đang chờ, **UI chọn nâng cấp tự động đóng về gameplay**, không cần Player đóng thủ công hay xác nhận thêm. **Nếu vẫn còn lượt**, UI đang mở tự chuyển sang bộ ba thẻ kế tiếp. Player có thể đóng UI thủ công bất cứ lúc nào khi còn lượt; đóng/mở trong cùng lượt chưa chọn không đổi bộ ba thẻ hoặc trạng thái reroll.

**[GIỮ NGUYÊN]** Lên level không tự mở UI, World không Pause; mỗi lượt mới có ba thẻ hợp lệ với một reroll riêng trên từng thẻ. Những chi tiết animation/âm thanh, Save/Load bộ thẻ và số lượt chờ vẫn chưa chốt. Đây là **quyết định GDD, chưa được code/test Unity**.

**[PHẠM VI]** Quyết định chi tiết thuộc GDD chính thức trên nhánh `ai-context`; Context là bản bàn giao. Không sửa `main`/code/prefab/asset.

## IE. Bắt đầu áp dụng lưu lịch sử hội thoại — ghi nhận yêu cầu và giới hạn kỹ thuật (02/11/2026)

**[YÊU CẦU MỚI TỪ NGƯỜI DÙNG]** Đây là **lần đầu** áp dụng hệ thống lưu lịch sử hội thoại; người dùng xác nhận **chưa có lịch sử chat trong kho trước thời điểm này** và yêu cầu **từ bây giờ mỗi tin nhắn/lượt trao đổi đều được lưu**. Không giả tạo các phiên trước đó, không gộp dữ liệu lịch sử tự suy đoán.

**[ĐÃ ĐÍNH CHÍNH 02/11/2026]** Tham chiếu `AI_PROJECT_WORKING_RULES.md` §10B mới: **mỗi tin nhắn cần lưu ngay thành commit riêng**, không chờ phản hồi AI cuối cùng; lưu nguyên văn và mức thiếu dữ liệu thực tế. Quy tắc trước đó “mỗi lượt hoàn chỉnh một commit” đã hết hiệu lực. GDD/Context/Rules vẫn thuộc `ai-context`, không chép transcript vào đây hay `main`.

**[CHƯA KÍCH HOẠT — KHÔNG ĐƯỢC KHẲNG ĐỊNH ĐÃ LƯU TỰ ĐỘNG]** Kiểm tra ngày 02/11/2026: `AI-Memory/project.json` còn `automatic_chat_capture: false`, `per_turn_commit.automatic_capture_available: false`; chưa tìm thấy `AI-Memory/indexes/sessions.json`. Chỉ riêng quyền GitHub/connector hiện có **không cung cấp sự kiện `message.completed` để tự ghi chính xác câu trả lời cuối và các tool events sau mỗi lượt**. Phải có adapter/bộ ghi hợp lệ hoặc quy trình nhập xuất dữ liệu rồi **xác minh SHA commit đã push** trước khi báo “đã đồng bộ”. Nếu thiếu adapter phải báo chưa đồng bộ, không ghi commit giả hoặc hứa lưu ngầm sau khi kết thúc chat.

**[PHẠM VI]** Ghi nhận yêu cầu vận hành ở Context để chat mới biết điểm bắt đầu; không sửa Rules (đã có quy tắc tương ứng), không thay đổi cấu hình bộ nhớ khi chưa có năng lực thu thập và không tự tạo transcript giả.

## IF. Bàn giao — Bắt đầu lưu ngay từng tin nhắn trên GitHub (02/11/2026)

**[YÊU CẦU TRỰC TIẾP]** Người dùng nói: “tôi cần lưu mà không chờ gì cả mỗi tin nhắn chat là lưu”. Từ thời điểm này, ưu tiên **ghi và push mỗi message ngay khi có thể đọc được**; không đợi kết thúc một lượt trao đổi. Đã đổi quy tắc chính thức §10B tại `AI_PROJECT_WORKING_RULES.md` trên nhánh `ai-context`.

**[ĐÃ GHI THẬT, CHƯA PHẢI TỰ ĐỘNG]** Tin nhắn người dùng này đã được ghi nguyên văn thành sự kiện `message.created` trong phiên `20261102T065851-d45dc08f` tại `AI-Memory/conversations/2026/11/02/`, commit bộ nhớ `3774760f2cc6d99e4d31e0fad06501b7e3a1b48a` trên `feature/ai-project-memory`; nhánh remote đã cập nhật. Đây là thao tác ghi **thực hiện trong lượt chat này bằng GitHub connector**.

**[CÒN THIẾU]** Chưa có adapter nhận tự động mọi tin nhắn gửi/nhận của ChatGPT chính thức, sự kiện kết thúc final, tool-trace hoàn chỉnh hoặc nội dung cũ. Vì vậy không được khẳng định mọi message trong các lượt/chat khác sẽ tự được đẩy khi không có lời gọi công cụ/bộ ghi. `automatic_chat_capture` phải giữ `false` cho đến khi có bộ ghi tự động thực sự. Không ghi vào `main`; không đổi luật GDD/gameplay.

## IG. Bàn giao GDD — Save/Load giữ nguyên thẻ nâng cấp đang chờ (02/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận “GDD — Save/Load trạng thái thẻ nâng cấp: A. Giữ nguyên hoàn toàn.” Khi lưu rồi tải lại World, **giữ nguyên số lượt nâng cấp tích lũy**, **bộ ba thẻ đang chờ chọn**, **thẻ đã reroll** và **trạng thái quyền reroll còn/đã dùng trên từng vị trí**. Không làm mới danh sách hay quyền reroll do Save/Load.

**[GIỮ NGUYÊN]** Khi chọn xong một lượt mà còn lượt, UI đang mở tự chuyển bộ ba mới; hết lượt thì UI tự đóng. Đóng/mở UI trong một lượt chưa chọn không thay đổi thẻ/reroll. Chưa chốt định dạng Save và trạng thái mở/đóng UI ngay sau Load; không tự bật UI chỉ vì Load.

**[TRẠNG THÁI]** Đã ghi quyết định trong `ZIMBO_GAME_DESIGN_DOCUMENT.md` trên `ai-context`. Chưa xác nhận code hoặc test Unity; không sửa gameplay/`main`.

## IG. Bàn giao GDD — Save/Load giữ nguyên thẻ nâng cấp và reroll (02/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận “GDD — Save/Load trạng thái thẻ nâng cấp: A. Giữ nguyên hoàn toàn.” Khi lưu/thoát World và tải lại, **giữ nguyên đúng bộ ba thẻ đang chờ chọn (bao gồm thẻ đã reroll và vị trí)**, **trạng thái reroll đã dùng/chưa dùng của từng thẻ**, và **số lượt nâng cấp tích lũy chưa chọn**. Không random lại, reset lượt reroll hoặc xóa lượt tích lũy chỉ vì Save/Load.

**[GIỮ NGUYÊN]** UI chỉ mở khi Player chủ động, không Pause World; còn lượt sau khi chọn thì chuyển bộ ba mới, hết lượt thì tự đóng UI; đóng/mở trong cùng lượt chưa chọn giữ nguyên thẻ/reroll.

**[CHƯA CHỐT]** Khi vào lại World, **nếu lúc lưu UI đang mở** thì có tự mở UI theo trạng thái lưu hay vẫn đóng để Player mở thủ công? Chưa chốt kỹ thuật Save serialization, chỉ báo HUD, thẻ/rarity và animation. **Chưa xác minh đã code hoặc test Unity.**

**[PHẠM VI]** Quyết định nguồn chuẩn ở GDD trên `ai-context`, bàn giao ngắn ở Context; không tác động `main`, nhánh gameplay hay nhánh bộ nhớ.

## IH. Bàn giao — UI nâng cấp sau Load (02/11/2026)

**[ĐÃ CHỐT — A]** UI không tự mở sau Load World, kể cả khi Save đang mở và còn lượt chưa chọn. Player mở thủ công qua icon/phần Level. Dữ liệu số lượt, bộ ba thẻ, kết quả reroll và lượt reroll đã dùng/chưa dùng vẫn được khôi phục đúng. Đã giải quyết câu hỏi trước đây còn ghi [CHƯA CHỐT].

## II. Bàn giao — Hiển thị lượt nâng cấp trên HUD (02/11/2026)

**[ĐÃ CHỐT — A]** Khi Player còn lượt nâng cấp, HUD hiện biểu tượng nâng cấp **kèm số lượt chờ**. Khi hết lượt, ẩn biểu tượng nhắc và số. Player chủ động mở UI; không tự mở khi lên cấp hoặc Load. Vị trí và hình ảnh icon chưa chốt. Hai quyết định đã được ghi ở GDD; chưa triển khai/kiểm thử Unity. Không sửa `main`.

## IJ. Bàn giao GDD — Giữ lượt nâng cấp chưa chọn khi Player chết (02/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Xử lý lượt nâng cấp chưa chọn khi Player chết: A. Giữ nguyên số lượt chờ, ba thẻ và trạng thái reroll.” Player chết/hồi sinh **giữ nguyên số lượt nâng cấp tích lũy chưa chọn, ba thẻ hiện tại đúng vị trí/kết quả reroll và quyền reroll riêng đã dùng/chưa dùng**. Không tạo lại bộ ba, reset reroll, trừ lượt chờ hay tự chọn thẻ vì chết. Giữ các quy tắc §§177–179 về level/XP/nâng cấp đã nhận, đồ rơi và hồi sinh xa; không sửa chính sách Save/Load hoặc HUD đã duyệt.

**[CHƯA CHỐT]** Nếu màn nâng cấp đang mở tại thời điểm chết thì tự đóng hay giữ mở? Không tự suy ra từ quyết định UI sau Load. Các giá trị và UX cụ thể chưa chốt.

**[PHẠM VI]** Quy tắc chi tiết trong GDD trên `ai-context`, Context chỉ lưu bàn giao; chưa xác minh code/test Unity. Không sửa `main`/asset/gameplay.

## IK. Bàn giao GDD — UI nâng cấp khi Player chết (02/11/2026)

**[ĐÃ CHỐT — A]** Nếu UI chọn thẻ đang mở lúc Player chết, **UI tự đóng**; sau hồi sinh, Player chủ động nhấn icon/phần Level để mở lại. Không tự mở UI. Giữ nguyên số lượt chờ, đúng bộ ba thẻ đang có và quyền reroll từng vị trí (đã dùng/chưa dùng). HUD vẫn hiện icon/số lượt khi còn lượt. Quyết định này giải quyết tình trạng **[CHƯA CHỐT]** về UI khi chết ở bàn giao IJ. Chưa có bằng chứng code/test Unity; không sửa `main`.

## IL. Bàn giao GDD — Thẻ nâng cấp hiếm nhặt trong World áp dụng ngay (02/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận “GDD — Xử lý thẻ nâng cấp hiếm nhặt trong World: A. Nhặt là nhận nâng cấp ngay”. Khi Player nhặt thẻ nâng cấp hiếm trong World, **nhận và áp dụng nâng cấp ngay**, không bỏ vào Inventory, không phải chọn dùng ngay hay cất, không cần sử dụng lần hai. Đây là nguồn thẻ từ World (§107), **độc lập với ba thẻ chọn khi lên level**, không tự mở UI chọn ba thẻ hoặc tiêu lượt nâng cấp chờ.

**[CHƯA CHỐT]** Nâng cấp từ thẻ hiếm nhặt trong World có giữ sau chết hay không (§177 đã xác nhận riêng nâng cấp do level); cách xử lý thẻ nhặt trùng/Max Level, thao tác nhặt, tỷ lệ rơi và hiệu ứng. Không tự quyết định thêm.

**[TRẠNG THÁI]** Nguồn thiết kế chính thức là `ZIMBO_GAME_DESIGN_DOCUMENT.md` trên `ai-context`. Chưa triển khai/test Unity; chỉ tài liệu bàn giao, không sửa `main`.

## IM. Bàn giao GDD — Nâng cấp thẻ hiếm nhặt trong World giữ sau chết (02/11/2026)

**[ĐÃ CHỐT — A]** Người dùng chọn “GDD — Nâng cấp từ thẻ hiếm nhặt trong World khi Player chết: A. Giữ vĩnh viễn như nâng cấp từ level.” Nâng cấp **đã kích hoạt ngay khi nhặt thẻ hiếm từ World** được giữ vĩnh viễn, không mất khi Player chết/hồi sinh, cùng nguyên tắc giữ nâng cấp nhận từ level. Nâng cấp đã nhận không biến lại thành vật phẩm, không rơi ở chỗ chết hay vào Inventory. Phân biệt với đồ và vũ khí mang theo vẫn rơi theo §177; số lượt chọn nâng cấp đang chờ, ba thẻ/reroll không đổi.

**[CHƯA CHỐT]** Cách xử lý thẻ nhặt trùng loại đã sở hữu hoặc loại đã Max Level; danh mục, rarity, hiệu ứng, cách spawn. Không đặt thêm luật ngoài quyết định người dùng.

**[PHẠM VI]** GDD chi tiết thuộc `ai-context`; chưa code/test Unity; không thay đổi `main`/asset/prefab. Quyết định này giải quyết câu hỏi còn mở tại bàn giao IL về giữ thẻ hiếm sau chết.

## IN. Đính chính thẻ hiếm — lượt chọn nâng cấp (02/11/2026)

**[MỚI NHẤT]** Nhặt thẻ hiếm trong World cộng **1 lượt chọn 1/3 thẻ**, không tự áp dụng nâng cấp, không tự mở UI khi chiến đấu. Player mở thủ công; HUD hiển thị số lượt. Quyết định A về thẻ trùng chưa Max Level là tăng thêm 1 cấp **sau khi chọn thẻ trong UI**, không tăng cấp lúc nhặt. Quy tắc “nhặt áp dụng ngay” trong các phần IL/IM cũ bị thay thế. Lượt chờ được giữ khi chết/Save/Load; nâng cấp đã chọn được giữ vĩnh viễn. Chưa triển khai Unity.

## IO. Bàn giao GDD — Pool và xác suất ba thẻ nguồn World (02/11/2026)

**[ĐÃ CHỐT — A]** Người dùng chọn “GDD — Độ hiếm của ba thẻ khi sử dụng lượt nhận từ nhặt thẻ hiếm: A. Giống lượt nâng cấp từ level.” Cả lượt chọn cộng do nhặt vật/thẻ hiếm trong World lẫn lượt từ lên level dùng **chung card pool hợp lệ, cùng luật lọc thẻ và xác suất/rarity**. Không có boost xác suất thẻ hiếm hoặc bắt buộc cả ba thẻ hiếm cho lượt từ World.

**[GIỮ NGUYÊN QUY TẮC MỚI]** Khi nhặt vật phẩm thẻ hiếm chỉ cộng 1 lượt chọn đang chờ, không áp dụng buff ngay, không tự bật UI. Player mở thủ công để chọn 1 trong 3. Cùng luật reroll, Save/Load và chết/hồi sinh. Các đoạn IL/IM nói áp dụng ngay đã hết hiệu lực theo mục IN. Chọn thẻ trùng đã sở hữu nhưng chưa Max Level thì +1 cấp khi chọn, không phải khi nhặt.

**[CHƯA CHỐT]** Bảng rarity, tỷ lệ số, danh mục thẻ; không giả định đã triển khai/test Unity. `main` không thay đổi.


## IP. Bàn giao GDD — Bốn bậc độ hiếm thẻ nâng cấp (02/11/2026)

**[ĐÃ CHỐT — B]** Người dùng chọn bốn bậc rarity cho **thẻ lựa chọn nâng cấp**: **Thường, Hiếm, Sử thi, Huyền thoại**. Lượt nâng cấp từ lên level và nhặt vật phẩm thẻ nâng cấp trong World dùng chung pool và xác suất; vật phẩm World chỉ cộng một lượt lựa chọn, không trao buff ngay hoặc tự bật UI. Không thêm bậc Không phổ biến. **[CHƯA CHỐT]** Trọng số/tỷ lệ xuất hiện của mỗi bậc, phân bổ nâng cấp cụ thể theo bậc, ảnh hưởng tới hiệu lực và UI. Quy tắc chi tiết nằm ở GDD cuối file, chưa triển khai/test Unity. Tài liệu chỉ trên `ai-context`; `main` không thay đổi.


## IQ. Bàn giao GDD — Xác suất độ hiếm thẻ cố định (02/11/2026)

**[ĐÃ CHỐT — A]** Xác suất/trọng số cơ sở của bốn bậc **Thường, Hiếm, Sử thi, Huyền thoại** không tự tăng theo level Player hoặc ngày World. Lượt lên level và lượt từ vật phẩm thẻ nhặt trong World cùng dùng pool và phân phối độ hiếm. Luật lọc thẻ đã Max Level, ba lựa chọn hợp lệ khác nhau và ứng viên reroll dự phòng vẫn giữ. **[CHƯA CHỐT]** Tỷ lệ phần trăm cụ thể, cách lấy mẫu khi pool hợp lệ thay đổi và danh mục thẻ. Chưa code/test Unity; không sửa `main`.


## IR. Bàn giao GDD — Tỷ lệ bốn bậc thẻ nâng cấp (02/11/2026)

**[ĐÃ CHỐT — A]** Bốn bậc độ hiếm của thẻ nâng cấp có tỷ lệ cơ sở: **Thường 60% / Hiếm 25% / Sử thi 12% / Huyền thoại 3%** (tổng 100%). Tỷ lệ cố định, không tăng độ hiếm theo level Player hoặc ngày World; lượt do lên level và nhặt vật phẩm World cùng card pool và xác suất. **[GIỮ NGUYÊN]** Ba loại thẻ hiện cùng lúc phải khác nhau; loại hữu hạn đã Max Level bị lọc; còn ứng viên reroll cuối game. **[CHƯA CHỐT]** Cách rút rarity theo từng vị trí hay cả bộ, cách phân phối lại khi bậc không có thẻ hợp lệ, bảng loại thẻ và UI. Không có code hoặc kiểm thử Unity mới; `main` không thay đổi. Chi tiết quyết định ở cuối GDD.


## IS. Bàn giao GDD — Rút độ hiếm riêng cho ba thẻ (02/11/2026)

**[ĐÃ CHỐT — A]** Ba vị trí thẻ trong mỗi lượt nâng cấp **rút bậc độc lập** từ phân phối **Thường 60%, Hiếm 25%, Sử thi 12%, Huyền thoại 3%**; **có thể trùng bậc độ hiếm nhưng không được trùng loại nâng cấp**. Không rút một bậc chung cho cả bộ. Chung pool và tỷ lệ cho nguồn lượt level/nhặt World, không đổi theo level Player/ngày World. **[CHƯA CHỐT]** Xử lý khi bậc đã rút hết loại nâng cấp hợp lệ khác các thẻ đã có; cơ chế rarity khi reroll. Chưa code/test Unity, chi tiết ở cuối GDD; không sửa `main`.


## IT. Bàn giao GDD — Xác suất bậc thẻ khi không còn ứng viên (02/11/2026)

**[ĐÃ CHỐT — A]** Nếu bậc độ hiếm vừa rút không còn nâng cấp hợp lệ khác các thẻ đang hiển thị, rút lại chỉ từ các bậc còn ứng viên. Chuẩn hóa trọng số 60/25/12/3 trên tập bậc còn ứng viên: xác suất mỗi bậc = trọng số của nó chia tổng trọng số còn lại. Ba vị trí vẫn rút độc lập, không trùng loại nâng cấp, lọc Max Level và bảo đảm dự phòng reroll. **[CHƯA CHỐT]** Cách chọn thẻ cùng bậc, reroll có đổi bậc hay không. Chưa code/test Unity, không sửa main.


## IU. Bàn giao GDD — Reroll làm mới rarity và nâng cấp (02/11/2026)

**[ĐÃ CHỐT — A]** Reroll một vị trí rút lại **cả bậc độ hiếm và loại nâng cấp**, dùng trọng số cơ sở Thường 60%, Hiếm 25%, Sử thi 12%, Huyền thoại 3%; có thể tăng/giảm/giữ bậc cũ. Thẻ mới không trùng loại với thẻ cũ hoặc hai thẻ còn lại. Nếu bậc rút được không có loại ứng viên hợp lệ, chỉ rút trong các bậc còn ứng viên với trọng số chuẩn hóa như quyết định IT. Giữ một reroll/vị trí/lượt cùng quy tắc bảo toàn Save/Load và khi chết. **[CHƯA CHỐT]** Cách chọn loại nâng cấp trong cùng bậc và tình huống toàn pool bị lỗi/không có ứng viên. Đây là quyết định thiết kế, chưa code/test Unity; không sửa `main`.


## IV. Bàn giao GDD — Xác suất bằng nhau trong cùng bậc (02/11/2026)

**[ĐÃ CHỐT — A]** Trong một bậc độ hiếm đã rút, tất cả các **loại nâng cấp hợp lệ** có xác suất lựa chọn **bằng nhau**: nếu có N loại thì mỗi loại có xác suất 1/N. Áp dụng cho bộ ba mới và cho reroll, với luật lọc nâng cấp Max Level, không trùng loại, không chọn lại loại vừa reroll. Trọng số bậc giữ 60% / 25% / 12% / 3% và chuẩn hóa khi bậc hết ứng viên. Hai nguồn lượt từ level và World dùng chung. **[CHƯA CHỐT]** Một loại nâng cấp thuộc bậc cố định hay có thể có nhiều bậc, danh mục cụ thể và lỗi pool rỗng. Chưa code/test Unity; không sửa main.


## IW. Bàn giao GDD — Mỗi loại nâng cấp thuộc một bậc cố định (02/11/2026)

**[ĐÃ CHỐT — A]** Một loại nâng cấp **chỉ thuộc đúng một bậc độ hiếm cố định** trong bốn bậc Thường/Hiếm/Sử thi/Huyền thoại; không xuất hiện ở nhiều bậc hay tự đổi bậc theo level, ngày World hoặc reroll. Khi rút được một bậc, chọn đều các loại hợp lệ thuộc bậc đó. Trọng số bậc 60% / 25% / 12% / 3%, ba vị trí rút độc lập; được trùng bậc nhưng không trùng loại. Reroll chọn lại cả bậc và loại mới, không trùng thẻ cũ/hai thẻ còn lại. Giữ lọc Max Level, chuẩn hóa bậc hết ứng viên, cùng pool nguồn level/nhặt World. **[CHƯA CHỐT]** Phân loại cụ thể cho từng nâng cấp và quan hệ giữa bậc với sức mạnh; lỗi pool rỗng. Chỉ quyết định GDD, chưa code/test Unity; không sửa main.


## IX. Bàn giao GDD — Bậc cao thiết kế mạnh hơn (02/11/2026)

**[ĐÃ CHỐT — A]** Độ hiếm định hướng sức mạnh nâng cấp: **Thường < Hiếm < Sử thi < Huyền thoại**, bậc càng cao thì nâng cấp được thiết kế mạnh hơn. Mỗi loại nâng cấp vẫn thuộc một bậc cố định; xác suất bậc vẫn **60% / 25% / 12% / 3%**, chọn đều giữa các loại hợp lệ cùng bậc, rút độc lập ba vị trí và không trùng loại. **[CHƯA CHỐT]** Cách thể hiện sức mạnh mạnh hơn (chỉ số, hiệu ứng, hay cả hai), công thức cân bằng và danh mục thẻ. Chưa code/test Unity, không sửa `main`. GDD cuối file là nguồn quy tắc chi tiết.


## IY. Bàn giao GDD — Kết hợp chỉ số và hiệu ứng theo độ hiếm (02/11/2026)

**[ĐÃ CHỐT — C]** Người dùng chọn tăng sức mạnh nâng cấp qua **kết hợp cả cải thiện chỉ số/tác dụng trực tiếp và hiệu ứng hoặc cơ chế gameplay đặc biệt** khi thiết kế các bậc cao hơn; giữ thứ tự sức mạnh định hướng Thường < Hiếm < Sử thi < Huyền thoại. **[CHƯA CHỐT]** Mỗi thẻ có bắt buộc đồng thời hai yếu tố hay có thể chuyên về một yếu tố; bậc bắt đầu hiệu ứng đặc biệt, danh mục thẻ và công thức cân bằng. Không tự suy ra mỗi thẻ bắt buộc có cả hai. Giữ quy tắc một loại thuộc một bậc cố định, tỉ lệ độ hiếm 60/25/12/3 và chọn đều trong bậc. Đây là quyết định GDD, chưa triển khai/test Unity; không sửa main.


## IZ. Bàn giao GDD — Từng thẻ linh hoạt giữa chỉ số và hiệu ứng (02/11/2026)

**[ĐÃ CHỐT — B]** Các loại nâng cấp có thể chuyên **tăng chỉ số**, chuyên **hiệu ứng/cơ chế đặc biệt**, hoặc **kết hợp cả hai**. Không buộc mọi thẻ đồng thời có tăng chỉ số và hiệu ứng riêng. Ở cấp danh mục, giữ định hướng bậc cao có sức mạnh/giá trị gameplay lớn hơn theo Thường < Hiếm < Sử thi < Huyền thoại; mỗi loại thuộc một bậc cố định. Quy tắc pool và tỉ lệ 60/25/12/3, chọn đều trong bậc, không trùng loại, reroll và lọc Max Level giữ nguyên. **[CHƯA CHỐT]** Danh mục/hiệu lực từng loại nâng cấp và cách hiệu ứng phát triển khi tăng cấp. Chỉ cập nhật GDD/Context trên `ai-context`, chưa code/test Unity, không sửa `main`.


## JA. Bàn giao GDD — Hiệu ứng đặc biệt mạnh lên mỗi cấp (02/11/2026)

**[ĐÃ CHỐT — A]** Đối với loại nâng cấp **có hiệu ứng/cơ chế đặc biệt**, **mỗi lần chọn lại để tăng một cấp hợp lệ thì sức mạnh/hiệu lực hiệu ứng cũng tăng ở cấp đó**; không phải chỉ mạnh thêm ở những mốc cấp cách quãng. Các loại hữu hạn dừng tại Max Level, loại vô hạn có thể tiếp tục tăng cấp khi chọn lại. Quy tắc chỉ áp dụng cho thẻ có hiệu ứng, không ép thẻ thuần chỉ số có hiệu ứng mới. **[CHƯA CHỐT]** Công thức và thông số tăng cụ thể của từng loại hiệu ứng. Giữ hệ thống 4 bậc rarity cố định theo loại, xác suất 60/25/12/3, rút thẻ/reroll/lọc Max Level theo GDD. Chưa code/test Unity, không sửa main.


## JB. GDD — Chưa chốt công thức sức mạnh hiệu ứng (02/11/2026)

Người dùng chọn phương án D: Khác / Chưa quyết định. Chưa có công thức nâng sức mạnh hiệu ứng được duyệt. Giữ nguyên quyết định hiệu ứng mạnh hơn tại mỗi cấp hợp lệ. Chưa code/test Unity.


## JC. GDD — Cơ chế đặc biệt khi chọn lại thẻ (02/11/2026)

**[ĐÃ CHỐT — A]** Với thẻ có cơ chế đặc biệt **cho phép tăng nhiều cấp**, cấp 1 mở cơ chế và mỗi lần chọn lại để lên cấp chỉ **tăng sức mạnh hoặc thông số của cơ chế đó**, **không mở cơ chế mới**. Áp dụng quy tắc hiệu lực tăng theo cấp đã chốt trước; không tự đặt thông số hay công thức. Thẻ Max Level=1 là ngoại lệ không nâng cấp nữa. Bằng chứng chính thức: phụ lục quyết định cuối của `ZIMBO_GAME_DESIGN_DOCUMENT.md` trên `ai-context`; chưa code/test Unity.

## JD. GDD — Quy tắc tăng cấp theo chỉ số, số lượng và thẻ một lần (02/11/2026)

**[ĐÃ CHỐT — D + GHI CHÚ CÓ NỘI DUNG CỤ THỂ]** Người dùng quyết định: chỉ số **khi phù hợp** thì tăng bằng phần trăm; dạng **số lượng nguyên**, ví dụ thêm tia đạn, tăng **+1 tia mỗi lần** theo ví dụ được nêu, không tính tỷ lệ phần trăm; một số loại thẻ có **cơ chế quá mạnh** thì **chỉ xuất hiện để nhận một lần (Max Level=1)**, sau khi chọn không được nâng cấp tiếp hoặc xuất hiện lại. Không áp dụng phần trăm cho mọi thẻ hoặc xem tất cả cơ chế đặc biệt đều một cấp.

**[GIỮ NGUYÊN]** Chọn lại loại đã sở hữu chưa Max Level thì tăng cấp nâng cấp hiện có, không tạo bản sao; nâng cấp hữu hạn đã Max Level bị loại khỏi lựa chọn và reroll; thẻ vô hạn vẫn có thể tăng cấp. Độ hiếm cố định theo loại với tỷ lệ 60/25/12/3, chọn đều trong bậc, ba thẻ không trùng loại và reroll đổi cả bậc/loại không đổi. **[CHƯA CHỐT]** Mỗi thẻ thuộc nhóm nào, số %, tính % trên gốc hay hiện tại, công thức hiệu ứng, giá trị sức mạnh và danh mục nội dung. Chưa triển khai/kiểm thử Unity, `main` không thay đổi.


## JE. GDD — Phần trăm cộng trên giá trị gốc (02/11/2026)

**[ĐÃ CHỐT A]** Với các loại thẻ tăng chỉ số bằng phần trăm, mỗi cấp cộng thêm một tỷ lệ trên giá trị gốc, không nhân lũy tiến trên giá trị hiện tại. Ví dụ minh họa: giá trị gốc 100 và +10% mỗi cấp lần lượt thành 110, 120, 130. Lựa chọn A có hiệu lực dù ghi chú kèm câu hỏi về thông lệ của những game khác. Quy tắc chi tiết ở cuối GDD chính thức trên nhánh ai-context.

**[GIỮ NGUYÊN]** Không áp phần trăm cho mọi thông số: số lượng đếm được tăng theo đơn vị của từng thẻ; thẻ một cấp vẫn dừng tại Max Level; thẻ nhiều cấp chỉ tăng thông số hoặc sức mạnh của tính năng mở lần đầu. Loại đã Max Level bị loại khỏi pool.

**[CHƯA CHỐT]** Giá trị % từng thẻ, cách xác định giá trị gốc với trang bị và các nguồn hiệu chỉnh khác, thứ tự kết hợp nhiều nguồn, giới hạn chỉ số, công thức riêng cho hiệu ứng đặc biệt. Chỉ chốt thiết kế; chưa có code hoặc kiểm thử Unity mới. Không thay đổi main.

## JF. GDD — Thẻ tính phần trăm trên chỉ số nền, không tính bonus trang bị (02/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận “GDD — Cơ sở tính phần trăm từ thẻ: A. Tính trên chỉ số nền, không bao gồm bonus trang bị”. Bonus % của thẻ được tính trên **giá trị nền của đối tượng đang nâng cấp** (Player hoặc vũ khí tương ứng), không tăng cơ sở tính bằng các bonus do trang bị cộng vào. Vẫn tính **tuyến tính trên giá trị nền** ở mỗi cấp thẻ; không dùng phép nhân lũy tiến giữa các cấp. Ví dụ giải thích (không phải nội dung trang bị đã được duyệt): 100 HP nền, một món giả định cộng 20 HP, thẻ +10% sẽ cộng thêm 10 HP, không phải 12 HP. Nguồn GDD chính thức: `ZIMBO_GAME_DESIGN_DOCUMENT.md` trên nhánh `ai-context`, commit `52afe105d82d41dfc84322f9813ad2b6f5d7b4ec`.

**[GIỮ NGUYÊN]** Thông số đếm nguyên cộng đơn vị theo thẻ; cơ chế quá mạnh có thể Max Level=1; thẻ chưa Max được chọn lại để nâng cấp, thẻ Max Level không xuất hiện lại; rarity/pool/reroll giữ nguyên.

**[CHƯA CHỐT]** Các loại trang bị cụ thể (nếu có) và bonus của chúng, cách cộng nhiều loại thẻ cùng tăng một stat, cách phối hợp nhiều nguồn modifier và việc thay đổi chỉ số nền theo gameplay. Chưa có bằng chứng code hoặc test Unity; `main` không thay đổi.

## JG. GDD — Cộng bonus phần trăm nhiều thẻ trên cùng chỉ số nền (02/11/2026)

**[ĐÃ CHỐT — A]** Khi nhiều thẻ khác loại cùng tăng một stat theo %, **cộng các tỷ lệ phần trăm của các thẻ** và tính trên **cùng chỉ số nền** (đã chốt không bao gồm bonus trang bị). Ví dụ minh họa nền 100, +10% và +15% → 125, không nhân lũy tiến thành 126,5. Nếu cùng loại thẻ nhiều cấp, tỷ lệ cộng theo cấp rồi cộng với tỷ lệ từ các loại thẻ khác. Quyết định và phạm vi chi tiết xem cuối `ZIMBO_GAME_DESIGN_DOCUMENT.md` trên nhánh `ai-context`, commit `587f35f4ea297fda22ff7861ec25faf343c94d63`.

**[GIỮ NGUYÊN]** Thông số đếm nguyên và thẻ Max Level=1 tuân theo quy tắc riêng; thẻ Max Level không xuất hiện; rarity, pool ba thẻ và reroll không đổi. **[CHƯA CHỐT]** Mức % từng thẻ, cách kết hợp bonus từ các nguồn ngoài thẻ, trần chỉ số và danh mục thẻ. Chưa triển khai/test Unity; `main` không chỉnh.

## JH. GDD — Hủy giới hạn mềm cho chỉ số nâng cấp (03/11/2026)

**[ĐÃ CHỐT — THAY THẾ QUYẾT ĐỊNH TRƯỚC]** Người dùng đính chính: “GDD — Phạm vi áp dụng giới hạn mềm: D. Khác / Chưa quyết định. Ghi chú: à tôi nghĩa không cần giới hạn đâu sửa lại đi”. Hủy phương án B trước đó về **giảm hiệu quả khi chỉ số quá cao**. Từ nay không áp **giới hạn mềm/diminishing returns** cho tăng chỉ số từ thẻ chỉ vì giá trị tích lũy cao. Mọi thẻ còn hợp lệ tiếp tục đóng góp đúng mức tăng được thiết kế, không bị hệ số làm nhỏ đi.

**[GIỮ NGUYÊN]** Phần trăm từ các loại thẻ cộng tuyến tính trên cùng chỉ số nền, không bao gồm bonus trang bị, không lũy tiến. Thông số đếm nguyên cộng đúng đơn vị của loại thẻ; nâng cấp có Max Level hữu hạn vẫn dừng tại Max Level; thẻ vô hạn tiếp tục hợp lệ. Quyết định không cho phép xóa cơ chế bảo vệ kỹ thuật/giới hạn logic cần thiết.

**[THỨ TỰ ƯU TIÊN]** Quyết định hủy giới hạn mềm mới nhất **ghi đè lịch sử lựa chọn B về diminishing returns**, nếu thấy bản ghi cũ thì không xem đó là yêu cầu hiện hành. Nguồn chính thức: phần cuối `ZIMBO_GAME_DESIGN_DOCUMENT.md` nhánh `ai-context`, commit `118a93ad5b34e3b8ddcb67a54b887b90e38f52fe`.

**[TRẠNG THÁI]** Chỉ cập nhật thiết kế, chưa triển khai hoặc test Unity; nhánh `main` không chỉnh.

## JI. GDD — Chuyển mọi nâng cấp vốn vô hạn thành Max Level 50 (03/11/2026)

**[ĐÃ CHỐT A]** Người dùng chọn “Tất cả nâng cấp trước đây được thiết kế không giới hạn cấp sẽ chuyển sang Max Level 50”. Từ giờ **không còn dựa vào nhóm nâng cấp vô hạn** để duy trì pool thẻ endgame. Mỗi loại vốn vô hạn sẽ có Max Level=50, đến cấp 50 bị loại khỏi chọn/reroll; các loại đã có Max Level hữu hạn riêng (kể cả 1) giữ nguyên. Giữ luật phần trăm cộng tuyến tính theo chỉ số nền, cộng dồn giữa các thẻ; không dùng hệ số giảm hiệu quả. Cấp 50 là cấp của loại nâng cấp, không phải Player Level.

**[Ý TƯỞNG CẦN HOÀN THIỆN TỪ LƯỢT TRƯỚC]** Khi không còn nâng cấp hợp lệ, người dùng đề xuất thẻ hồi máu và thẻ thưởng ít tiền game. Hai loại phần thưởng không tự bảo đảm 3 loại thẻ khác nhau và 1 dự phòng cho reroll theo GDD cũ; chưa chốt số ô, reroll, trường hợp còn 1–2 nâng cấp, giá trị thưởng hoặc hệ tiền tệ chính thức V1. Không tự tạo tiền tệ hay xóa luật chống trùng.

**[ƯU TIÊN QUYẾT ĐỊNH MỚI]** Các mô tả cũ về thẻ vô hạn ở GDD/Context giờ chỉ là lịch sử và đã được thay thế trong phạm vi trên. Tham chiếu cuối GDD trên `ai-context`, commit `7627a29df1ef1298ab4e66be0e1cacd69669462e`. Chưa code/test Unity; không chỉnh `main`.

## JJ. GDD — Hai thẻ thưởng khi pool nâng cấp bằng 0 (03/11/2026)

**[ĐÃ CHỐT — A]** Khi không còn **bất kỳ loại nâng cấp hợp lệ nào** (số ứng viên nâng cấp = 0, ví dụ mọi loại đã Max Level), UI chỉ hiện **hai thẻ phần thưởng**: “Hồi máu” và “Nhận một ít tiền game”. Player chọn **một trong hai** để xử lý lượt. Trong đúng trạng thái pool cạn này **không có reroll**, không yêu cầu hiện 3 lựa chọn hoặc giữ thêm ứng viên reroll. Quyết định GDD: `ZIMBO_GAME_DESIGN_DOCUMENT.md` trên `ai-context`, commit `4639e8db606f3614c24fe8a39af70e4419075e4e`.

**[GIỮ NGUYÊN]** Tất cả các nâng cấp trước đây vô hạn chuyển Max Level 50; các nâng cấp hữu hạn khác giữ giới hạn riêng. Thẻ Max Level bị lọc. Lượt chờ và UI nâng cấp mở thủ công, World không Pause, nhặt thẻ trong World chỉ cấp lượt chọn. Quy tắc 3 loại khác nhau và reroll vẫn áp dụng cho hệ thống thông thường nếu còn đủ ứng viên.

**[CHƯA CHỐT]** Trường hợp còn 1 hoặc 2 loại nâng cấp hợp lệ nhưng không đủ 3 ô; lượng HP, cách xử lý khi HP đầy; giá trị tiền, hệ tiền tệ chính thức V1 và công dụng. Không tự tạo tính năng tiền hoặc item Unity. Chưa triển khai/test Unity, không chỉnh `main`.

## JK. Đính chính GDD — Hai thẻ Hồi máu và Nhận tiền luôn thuộc pool thông thường (03/11/2026)

**[ĐÃ CHỐT — ĐÍNH CHÍNH MỚI NHẤT]** Người dùng nêu: “ý là cái hồi máu với tiền nó cũng tính là 2 thẻ bình thường và 2 thứ này có thể xuất hiện vô hạn chứ không chia ra như thế”. **Hồi máu** và **Nhận tiền** là **hai loại thẻ bình thường trong cùng pool roll nâng cấp** xuyên suốt game, không nằm ở một pool/mode dự phòng riêng khi toàn bộ thẻ nâng cấp Max Level. Có thể xuất hiện và nhận thưởng lặp lại **không giới hạn số lượt**, không bị chuyển Max Level=50 bởi vì chúng là thưởng mỗi lần chọn, không phải nâng cấp tăng cấp. “Bình thường” không đồng nghĩa đã chọn bậc rarity Common.

**[HIỂN THỊ THEO ĐỦ LOẠI THẺ]** Khi còn ≥2 loại nâng cấp khác hợp lệ: tổng ít nhất 4 loại tính cả 2 thẻ thưởng, hiển thị 3 khác loại và có ứng viên dự phòng cho reroll. Khi chỉ còn 1 loại nâng cấp: tổng 3, hiển thị 3; không còn ứng viên hợp lệ để thay thế qua reroll nếu vẫn áp luật không trùng. Khi còn 0 loại nâng cấp: tổng chỉ 2 thẻ thưởng, hiển thị 2, không có ứng viên reroll. **Không có chế độ riêng “hết nâng cấp mới bật thẻ thưởng”**; logic số thẻ là kết quả của một pool thống nhất. Những mô tả trong mục JJ về “chế độ đặc biệt” chỉ là lịch sử đã được đính chính.

**[CẦN CHỐT SAU]** Bậc rarity cố định của 2 thẻ thưởng, giá trị HP/tiền, hệ tiền tệ và cách xử lý khi HP đầy, giao diện reroll khi không có ứng viên. Giữ 4 bậc rarity và trọng số 60/25/12/3, chống trùng, nâng cấp từng vô hạn Max Level 50, và UI thủ công không Pause. Tham chiếu quyết định chính thức ở cuối GDD commit `1d8dfeaab2690c07707110cf6c8dd2b611c68e61`. Chưa code/compile/test Unity; không chỉnh main.

## JL. GDD — Độ hiếm theo phiên bản thông số của thẻ, không cố định theo loại (03/11/2026)

**[ĐÃ CHỐT — GHI ĐÈ QUY TẮC CŨ]** Người dùng đính chính “bậc hiếm hay thường thì phụ thuộc vào thông số chứ không phải thẻ”. Cùng một nhóm/loại thẻ (ví dụ **Hồi máu**) có thể có **nhiều phiên bản ở nhiều bậc rarity** tùy theo **bộ thông số + hiệu ứng**: ví dụ người dùng nêu Thường hồi 20 HP; Hiếm hồi 50% HP và tăng 20% MaxHP. Các giá trị chỉ là ví dụ, **không tự chốt số liệu cân bằng hoặc thiết kế cuối**. Áp dụng cho mọi loại thẻ kể cả thưởng Hồi máu/Nhận tiền; hai loại thưởng vẫn ở chung pool thông thường, tái xuất hiện không giới hạn qua các lượt.

**[ƯU TIÊN QUYẾT ĐỊNH MỚI]** Quyết định cũ “mỗi loại nâng cấp thuộc một bậc cố định” và những đoạn phụ thuộc vào nó **đã hết hiệu lực**. Bậc rarity giờ gắn với **phiên bản cụ thể theo bộ hiệu lực**. Giữ bốn bậc 60/25/12/3, mạnh dần qua các bậc, rút bậc độc lập cho mỗi ô, chuẩn hóa khi thiếu ứng viên, cùng pool giữa lượt level/nhặt World, reroll đổi cả bậc, không trùng loại giữa các ô kể cả khác rarity. Không thay quy tắc Max Level 50 cho những nâng cấp trước đây vô hạn, không giới hạn mềm.

**[CHƯA CHỐT]** Nếu cùng một loại nâng cấp có nhiều rarity, chọn phiên bản khác bậc để nâng cấp loại đã có sẽ cộng sức mạnh/cấp thế nào; trọng số chọn khi một loại có nhiều phiên bản thuộc cùng bậc; nội dung từng phiên bản, lượng thưởng, cách tương tác % HP và MaxHP. Không coi nhiều rarity tự động thành nhiều loại khác nhau để lấp thêm ô; hai thẻ thưởng sau khi toàn bộ nâng cấp khác Max Level vẫn chỉ là hai **loại**.

**[TRẠNG THÁI]** Cập nhật tài liệu GDD tại commit `98e1f36d57d8eb4528990690f3d32f84ffc87a00` trên `ai-context`; chưa code/test Unity hoặc đổi `main`.

## JM. GDD — Từng lần chọn thẻ áp hiệu lực độc lập, không liên kết độ hiếm giữa các lượt (03/11/2026)

**[ĐÃ CHỐT — SỬA CÁCH HIỂU]** Người dùng đính chính “khi chọn 1 nâng cấp bất kể nó là bậc gì thì cộng chỉ số vô rồi lần sau cũng vậy chứ sao liên quan gì nhau mà lần trước với lần sau?”. Mỗi lần chọn áp dụng **độc lập** bộ chỉ số/hiệu ứng của phiên bản thẻ ở lượt đó. Rarity mô tả sức mạnh của lần chọn, **không nâng bậc, thay thế hoặc tính lại sức mạnh từ các lần đã nhận**. Ví dụ minh họa +10% rồi +25% cùng chỉ số thành tổng +35% trên cùng nền, không phải công thức lũy tiến hay nâng cấp lại phiên bản cũ. Những lựa chọn nhiều cấp/rarity riêng trước đây chỉ là giả thuyết từ câu hỏi sai, không phải quyết định.

**[GIỮ NGUYÊN]** Rarity tùy bộ thông số phiên bản, 60/25/12/3, cùng loại không xuất hiện trùng trong bộ ba. Hồi máu và Nhận tiền ở chung pool, được lặp lại vô hạn, mỗi lượt thưởng đúng hiệu lực của phiên bản đó. Các nâng cấp trước đây vô hạn chuyển Max Level 50; không dùng giới hạn mềm. Chưa có quyết định Max Level 50 tính thế nào khi cùng loại có nhiều rarity (đếm số lần chọn cùng loại hay mức đếm khác) — hỏi một lần riêng, **không tự suy ra tính cấp của buff**.

**[TÀI LIỆU NGUỒN]** GDD chính thức trên `ai-context`, commit `d50579aad214805775621747fa757cddf9206a04`. Chưa code/test Unity; không chỉnh `main`.

## JN. GDD — Ngưỡng tổng 50 lần chọn thẻ, sau đó chỉ roll thẻ vô hạn (03/11/2026)

**[ĐÃ CHỐT — THAY THẾ MAX LEVEL 50 TỪNG THẺ]** Người dùng chọn C kèm ghi chú quyết định khác rõ ràng: bỏ quy tắc ép mọi thẻ vốn vô hạn thành Max Level=50. Thay bằng **ngưỡng chung tổng số lần chọn thẻ đã hoàn tất**, mặc định **50**, chỉnh được trong Unity Inspector. **Lượt chọn thành công từ cả lên Level và nhặt vật phẩm thẻ trong World đều cộng +1** vào cùng bộ đếm, không phân biệt thẻ/rarity/loại thưởng. Nhặt vật phẩm hoặc lên level chỉ tạo lượt chờ **chưa tăng bộ đếm**; reroll, mở/đóng UI cũng không tăng. **Sau khi đã hoàn tất 50 lượt chọn**, lượt 51 trở đi **chỉ hiển thị/rút các thẻ được cấu hình vô hạn**. Các loại không được đánh dấu vô hạn bị lọc dù chưa tới Max Level riêng. Không hạn chế Player tiếp tục nhận các lượt chọn sau ngưỡng.

**[YÊU CẦU INSPECTOR — CHƯA TRIỂN KHAI]** Giá trị cấu hình dự kiến **NormalSelectionLimit** (int, mặc định 50; ngưỡng tổng lần chọn bình thường) và cờ **IsUnlimited** trên dữ liệu thẻ để quyết định đủ điều kiện xuất hiện không giới hạn sau ngưỡng. Các tên trường là gợi ý ở cấp GDD, chưa có bằng chứng code. Các loại thẻ khác vẫn có thể có Max Level hữu hạn theo đặc tính; **không còn ép Max Level 50 theo loại**. Hồi máu và Nhận tiền ở chung pool và có thể nhận lặp lại vô hạn theo quyết định trước. Cờ vô hạn đặt theo loại hay phiên bản rarity còn cần làm rõ.

**[GIỮ NGUYÊN]** Mỗi lần chọn áp hiệu lực độc lập của phiên bản vừa chọn; cộng phần trăm tuyến tính trên chỉ số nền; rarity theo sức mạnh phiên bản với xác suất 60/25/12/3; các thẻ trong cùng lượt không trùng loại, reroll theo pool hợp lệ, UI mở thủ công và World không Pause. Khi số thẻ đánh dấu vô hạn quá ít vẫn phải tránh tự tạo thẻ trùng hoặc giả định có đủ ứng viên reroll.

**[ƯU TIÊN QUYẾT ĐỊNH]** Các đoạn cũ về “mọi thẻ từng vô hạn chuyển Max Level 50”, và câu hỏi đếm 50 theo từng loại/rarity, **bị quyết định này thay thế**. GDD chính thức ở commit c202384e09874f1d390a848a29b253ce40061fbc trên nhánh ai-context. Chưa viết code, chưa tạo Inspector fields, chưa kiểm thử Unity; main không thay đổi.

## JO. GDD — Cờ vô hạn theo loại thẻ, kế thừa mọi phiên bản độ hiếm (03/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Phạm vi cấu hình thẻ vô hạn trong Inspector: A. Theo loại thẻ; mọi phiên bản độ hiếm của loại đó đều vô hạn”. Cờ **IsUnlimited** chỉnh trong Inspector **theo loại thẻ**, không phải riêng từng phiên bản rarity. Bật một loại là mọi phiên bản Thường/Hiếm/Sử thi/Huyền thoại **thuộc loại đó** (nếu đã có phiên bản tương ứng) đều được tiếp tục roll và nhận lặp lại sau ngưỡng tổng lượt chọn; không thêm cờ override theo phiên bản. Tắt cờ thì loại đó bị lọc khỏi pool sau ngưỡng dù phiên bản có rarity cao.

**[GIỮ NGUYÊN]** Ngưỡng **NormalSelectionLimit mặc định 50, chỉnh được Inspector**, tính số **lượt đã hoàn tất chọn 1 thẻ** (cộng cả nguồn lên level và nhặt thẻ hiếm trong World, không đếm khi chỉ nhận lượt chờ/reroll). Từ **lượt thứ 51** chỉ có loại IsUnlimited=true; không có Max Level 50 bắt buộc trên từng loại. Mỗi thẻ được chọn áp ngay bonus/hiệu ứng của phiên bản đó, không ảnh hưởng các lần trước; rarity theo hiệu lực từng phiên bản, trọng số 60/25/12/3, một loại chỉ một vị trí trong cùng bộ ba và reroll tránh loại trùng. Hai loại Hồi máu và Nhận tiền ở pool chung, có thể xuất hiện lặp lại; muốn tiếp tục sau ngưỡng thì bật cờ cho hai loại đó.

**[CHÚ Ý TRIỂN KHAI]** Cấu hình IsUnlimited không được mâu thuẫn với Max Level hữu hạn của cùng loại; chưa chốt ưu tiên xử lý nếu dữ liệu cấu hình ngược nhau. Nếu pool thẻ vô hạn còn ít loại, không tự tạo thẻ trùng hoặc kết quả reroll vô hiệu. Chưa có code/prefab/test mới; main không chỉnh.

**[NGUỒN]** GDD trên ai-context, commit 8417ad3d5722b5db1fb79cb81ce9f14133081a3a.

## JP. GDD — Inspector chỉ chọn một chế độ: Vô hạn hoặc Có Max Level (03/11/2026)

**[ĐÃ CHỐT — ĐÍNH CHÍNH]** Người dùng xác nhận “sao lại có chuyện này xảy ra? chỉ có 1 được chọn thôi”. Theo đó **mỗi loại thẻ chỉ có một chế độ giới hạn tại một thời điểm**: **Vô hạn** *hoặc* **Có giới hạn với Max Level hữu hạn**. Không có cấu hình hợp lệ chứa đồng thời IsUnlimited = true và Max Level hữu hạn; không cần quy tắc ưu tiên/cảnh báo hai lựa chọn mâu thuẫn. Cách hỏi xung đột trước là suy diễn sai, bị thay thế.

**[INSPECTOR KHI TRIỂN KHAI]** Dùng một trường chọn chế độ trên **dữ liệu loại thẻ**, ví dụ enum **Vô hạn / Có giới hạn**; khi Có giới hạn mới cho hiện và chỉnh **Max Level**, khi Vô hạn thì Max Level không áp dụng (ẩn hoặc khóa). Tên API/cấu trúc chỉ là gợi ý thiết kế, chưa triển khai. Mọi phiên bản rarity của cùng loại kế thừa một chế độ duy nhất.

**[KHÔNG ĐỔI]** Ngưỡng tổng số lần đã chọn thẻ **NormalSelectionLimit = 50** mặc định (chỉnh Inspector), sau khi đã hoàn tất 50 lượt chọn từ level và World thì chỉ còn các **loại Vô hạn** trong pool. Có giới hạn thì bị lọc sau ngưỡng ngay cả khi chưa hết Max Level; đạt Max Level thì cũng bị lọc trước ngưỡng. Hồi máu và Nhận tiền cùng pool, tái xuất hiện qua nhiều lượt; với loại muốn tiếp tục sau ngưỡng thì chọn Vô hạn. Mỗi phiên bản rarity có hiệu lực riêng; không tính lại sức mạnh từ các lần chọn trước.

**[ĐÃ CẬP NHẬT]** GDD nguồn chính thức commit ea9787ea90d7719e3bcd7c7e39068894ea1a0b15, nhánh ai-context. Chưa code/compile/test Unity hoặc sửa main.

## JQ. GDD — Ẩn nút reroll khi không có ứng viên thay thế hợp lệ (03/11/2026)

**[ĐÃ CHỐT — A]** Người dùng chọn “Ẩn nút reroll nếu không có ứng viên thay thế hợp lệ”. Đánh giá **riêng từng vị trí**: nếu không tìm được bất kỳ loại thẻ khác nào đủ điều kiện (không trùng thẻ vừa thay hoặc các thẻ khác đang hiện, tuân theo lọc Max Level và ngưỡng tổng 50 lần chọn chỉnh Inspector, từ lượt 51 chỉ thẻ loại Vô hạn) thì **ẩn nút reroll vị trí đó**, không hiển thị nút khóa, không cho nhấn thử.

**[GIỮ NGUYÊN]** Khi không reroll vì không có ứng viên thì **không tiêu quyền reroll**; thẻ, lượt chọn chờ, trạng thái đóng/mở UI giữ nguyên. Nếu còn ứng viên, vị trí được xét khả năng hiện nút theo quyền reroll còn lại; 3 vị trí có thể khác nhau. Loại thẻ có nhiều rarity vẫn là cùng một loại khi lọc chống trùng. Khi pool 2–3 loại và tất cả đã hiện thì không tìm được loại mới để reroll, vì thế nút không xuất hiện. Không sinh thẻ thay thế giả, không bỏ luật chống trùng.

**[CÁC LUẬT KHÁC]** Rarity theo phiên bản chỉ số/hiệu ứng, tỉ trọng Thường/Hiếm/Sử thi/Huyền thoại 60/25/12/3, rút lại bậc khi reroll, cùng pool Hồi máu/Nhận tiền, loại thẻ có một chế độ Vô hạn hoặc Có giới hạn, cấu hình cho toàn bộ phiên bản rarity của loại. Không tự sửa mã Unity hoặc nhánh main.

**[THAM CHIẾU]** Canonical GDD commit da1a8567b7917d5796c309fa63f30a33522f58b8 trên ai-context; chưa compile/test Unity.


## JR. GDD — Pause bảng nâng cấp theo chế độ chơi: chơi đơn dừng World, online không dừng (03/11/2026)

**[ĐÃ CHỐT — D + GHI CHÚ ƯU TIÊN]** Người dùng đính chính: chơi **Single-player V1** khi chủ động mở UI chọn thẻ nâng cấp thì **Pause game để Zimbo không tiếp tục tấn công**; chơi **Online Multiplayer sau V1** thì bảng chọn thẻ **không Pause World**, Player **vẫn di chuyển** và nếu có nâng cấp **tự động bắn** thì nó vẫn tự động bắn. Nhãn “D. Khác / Chưa quyết định” đi cùng ghi chú rõ không làm quyết định này trở thành chưa chốt. UI nâng cấp vẫn mở thủ công khi có lượt chờ và không tự bật lúc lên level/nhặt thẻ; mọi luật thẻ đã chốt giữ nguyên. Các giao diện Inventory/Crafting/Build UI chưa có chỉ đạo đổi quy tắc Pause riêng, giữ thiết kế cũ. Quy tắc trước đây “bảng nâng cấp không Pause ở mọi chế độ” **đã bị thay thế** cho Single-player.

**[ĐÃ CHỐT BỔ SUNG — XEM §JS]** Trong Multiplayer khi UI nâng cấp mở **khóa bắn thủ công**, **vẫn cho Player di chuyển**, **tự động bắn vẫn hoạt động nếu có nâng cấp tương ứng**. **[ĐÃ CHỐT BỔ SUNG — XEM §JT]** Khi bảng thẻ trong Single-player mở, **đồng hồ World, Zimbo, đạn đang bay, tiến độ Crafting và toàn bộ thời gian gameplay dừng**; chỉ UI chọn thẻ vẫn tương tác. Chưa chốt cách xử lý âm thanh/FX thuần giao diện và cơ chế kỹ thuật Pause. Không áp đặt cơ chế multiplayer vào V1 vì §110 xác định V1 chơi đơn, multiplayer sau V1. **[TRẠNG THÁI]** Quyết định GDD, chưa triển khai/compile/test Unity; không chỉnh nhánh `main`.


## JS. GDD — Khóa bắn thủ công, giữ tự động bắn khi UI chọn thẻ mở trong Multiplayer (03/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận “Khóa bắn thủ công khi bảng mở; tự động bắn vẫn hoạt động.” Khi **Online Multiplayer** (sau V1) và Player đang mở bảng chọn thẻ: **khóa bắn thủ công**, thao tác click trên thẻ/reroll không gây bắn; **Player vẫn di chuyển**, World và Zimbo không Pause; **tự động bắn từ nâng cấp đã sở hữu tiếp tục hoạt động**. Không mặc định có nâng cấp auto-fire hay biến mọi vũ khí thành tự động bắn. Chơi **Single-player V1** vẫn Pause game lúc mở UI để Zimbo không tấn công theo §JR; UI mở thủ công, các luật thẻ/reroll/lượt chờ không đổi. Quyết định này đã giải quyết câu hỏi bắn thủ công còn mở tại §JR; các UI khác không được tự thay cơ chế Pause.

**[ĐÃ CHỐT — XEM §JT]** Đồng hồ World, Zimbo, đạn đang bay và tiến độ Crafting dừng cùng toàn bộ thời gian gameplay khi bảng nâng cấp mở trong Single-player; UI chọn thẻ vẫn hoạt động. **[CÒN MỞ]** Chỉ chi tiết kỹ thuật input/Pause và âm thanh/FX không ảnh hưởng gameplay. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity, không sửa `main`.


## JT. GDD — Pause toàn bộ thời gian gameplay khi mở bảng nâng cấp Single-player (03/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “Dừng toàn bộ thời gian gameplay: đồng hồ World, Zimbo, đạn đang bay và tiến độ Crafting; UI chọn thẻ vẫn hoạt động.” Khi Player **chủ động mở bảng nâng cấp trong Single-player V1**, **World/ngày đêm, Zimbo, đạn đang bay, Crafting đang chạy và toàn bộ thời gian gameplay đều dừng**, còn giao diện **xem/chọn thẻ/reroll/đóng bảng vẫn tương tác**. Khi UI còn mở để chuyển qua lượt chọn tích lũy kế tiếp thì tiếp tục Pause; khi UI đóng hoặc tự đóng vì hết lượt thì giải phóng Pause do bảng tạo. Lên level hoặc nhặt thẻ chỉ cộng lượt chờ, không tự mở UI hay Pause. Việc tạm dừng Crafting này không thay thế luật xử lý Chunk unload khi World đang chạy (§144) và thoát World (§145). **Multiplayer sau V1** giữ quy tắc không Pause, vẫn di chuyển, khóa bắn thủ công và giữ tự động bắn từ nâng cấp.

**[CÒN MỞ — CHI TIẾT PHỤ]** Cách triển khai kỹ thuật Pause, âm thanh/FX chỉ mang tính giao diện; không hỏi lại việc World Time, Zimbo, đạn, Crafting có dừng hay không. **[TRẠNG THÁI]** Chỉ GDD và Context, chưa code/compile/test Unity, không sửa `main`.


## JV. GDD — Hai công dụng tiền và hồi máu khi đầy HP (03/11/2026)

**[ĐÃ CHỐT]** Dùng tiền **mua thêm duy nhất một lượt reroll sau khi đã hết quyền reroll miễn phí**, và khi chết có **5 giây đếm ngược để dùng tiền hồi sinh với 50% MaxHP, tiếp tục chơi**. Tiền từ thẻ Nhận tiền vẫn theo pool nâng cấp thường. **[ĐÃ CHỐT BỔ SUNG — XEM §JW]** Hồi sinh trả tiền trong 5 giây: **ngay nơi chết, giữ đồ và vũ khí đang mang**. **[CHƯA CHỐT]** Lượt reroll mua tính theo ô hay bộ ba; giá tiền; **đếm ngược 5 giây chạy thời gian thực khi toàn bộ World tạm dừng và UI vẫn thao tác được (xem §JX)**; trường hợp không mua; không tự xóa luật hồi sinh thông thường §§177–179.

**[ĐÃ CHỐT TỪ LƯỢT TRƯỚC, BỔ SUNG BÀN GIAO]** Thẻ Hồi máu vẫn xuất hiện và chọn được khi Player đủ HP; phần hồi không vượt MaxHP; hiệu ứng khác vẫn áp dụng; vẫn tính 1 lượt chọn. Chưa xác định thứ tự cộng MaxHP rồi hồi HP nếu cùng thẻ.

**[TRẠNG THÁI]** GDD thiết kế; chưa code/compile/test Unity, không đổi `main`.


## JW. GDD — Hồi sinh bằng tiền tại vị trí chết và giữ trang bị (03/11/2026)

**[ĐÃ CHỐT — A]** Khi chọn hồi sinh **bằng tiền** trong cửa sổ **5 giây**, Player hồi sinh **ngay tại vị trí chết, với 50% MaxHP, giữ nguyên đồ và vũ khí đang mang**; không rơi đồ theo nhánh hồi sinh thông thường. Hồi sinh **thông thường** vẫn dùng luật §177: đồ/vũ khí rơi ở chỗ chết, Player hồi sinh xa ngẫu nhiên. §178–179 về World và Level/XP giữ nguyên. **[CHƯA CHỐT]** Chi phí hồi sinh, hành vi hết 5 giây/không mua; **World Pause nhưng bộ đếm 5 giây chạy theo thời gian thực, UI vẫn hoạt động (xem §JX)**. **[TRẠNG THÁI]** Chỉ thiết kế, chưa code/test Unity, không sửa `main`.


## JX. GDD — Pause gameplay trong 5 giây chọn hồi sinh trả tiền, đồng hồ vẫn chạy thời gian thực (03/11/2026)

**[ĐÃ CHỐT — A]** Khi Player chết ở chế độ Single-player V1, trong cửa sổ **5 giây** cho phép dùng tiền hồi sinh, **toàn bộ World/gameplay Pause** (đồng hồ World, Zimbo, đạn, Crafting và các tiến trình gameplay khác dừng). **Đồng hồ đếm ngược 5 giây vẫn chạy theo thời gian thực**, độc lập thời gian World, và **UI hồi sinh bằng tiền vẫn thao tác được**. Nếu dùng tiền hồi sinh hợp lệ thì vẫn áp §JW: **hồi sinh tại chỗ với 50% MaxHP, giữ nguyên trang bị**. Chưa chốt giá tiền và **khi đếm ngược kết thúc mà không chọn mua hoặc không đủ tiền sẽ diễn ra bước gì**; không tự gán xử lý.

**[LƯU Ý TRIỂN KHAI]** Cơ chế Pause phải chặn gameplay nhưng không khóa đồng hồ đếm ngược và UI tương tác. Đây chỉ là yêu cầu thiết kế, chưa viết hoặc kiểm thử code Unity. Multiplayer sau V1 không bị tự áp Pause toàn World. Không thay đổi `main`.


## JY. GDD — Hết 5 giây không dùng tiền: reset lượt chơi (03/11/2026)

**[ĐÍNH CHÍNH MỚI NHẤT]** Khi hết 5 giây mà Player không dùng tiền hồi sinh, lượt chơi hiện tại kết thúc và **toàn bộ tiến trình gameplay reset**, Player bắt đầu ở một nơi mới. Không tiếp tục dùng World, nhà/công trình, cấp/XP, nâng cấp, đồ hoặc tiền của lượt chơi trước. Chỉ khi kịp dùng tiền mới hồi sinh tại chỗ với 50% MaxHP, giữ trang bị. Quy tắc cũ ở §§177–179 về giữ World/level/XP khi hồi sinh **bị thay thế cho nhánh hết hạn 5 giây**. **Đã chốt nơi mới là World mới hoàn toàn (xem §JZ)**, không tái sử dụng World cũ chỉ reset sạch; việc xóa hay giữ save cũ và dữ liệu meta ngoài lượt chơi vẫn chưa chốt. GDD quyết định tại cuối file chính thức; chưa code/test Unity, không sửa `main`.


## JZ. GDD — Hết hạn hồi sinh trả tiền thì tạo World mới hoàn toàn (03/11/2026)

**[ĐÃ CHỐT — A]** Người dùng chọn: “Tạo World mới hoàn toàn, reset tiến trình và bắt đầu tại vị trí mới.” Khi hết **5 giây thực** mà Player không dùng tiền hồi sinh, kết thúc lượt chơi, **khởi tạo World mới hoàn toàn** và Player bắt đầu lại từ trạng thái khởi đầu của World mới, không mang tiến trình, đồ, tiền, nâng cấp, XP, công trình/Crafting và thay đổi World của lượt trước. Không phải reset sạch rồi tiếp tục World cũ. World mới theo quy tắc GDD: **06:00 ngày 01/01/2050**, Chunk prefab xếp theo seed (§118), recipe nâng cao mở theo World (§135). Khi kịp dùng tiền trong hạn, tiếp tục **World cũ**, hồi sinh tại chỗ với 50% MaxHP và giữ trang bị.

**[ĐÃ CHỐT BỔ SUNG — XEM §KA]** Save của World vừa kết thúc **bị xóa**, không được tải lại. **[CÒN MỞ]** Cơ chế seed mới, tọa độ spawn, dữ liệu meta ngoài lượt chơi. **[TRẠNG THÁI]** Quy tắc thiết kế, chưa code/compile/test Unity; không chỉnh `main`.


## KA. GDD — Xóa Save của World vừa kết thúc sau khi hết 5 giây (03/11/2026)

**[ĐÃ CHỐT — A]** Khi hết 5 giây mà Player không dùng tiền hồi sinh, **Save của chính World vừa kết thúc bị xóa**, **không thể tải lại lượt chơi đã kết thúc**, và chỉ tiếp tục với **World mới hoàn toàn** cùng tiến trình khởi đầu. World mới lưu riêng. Không mở rộng xóa đến các World khác có Save độc lập, thiết lập game hay dữ liệu meta chưa được người dùng xác nhận. Nếu Player hồi sinh thành công bằng tiền trong thời hạn, giữ Save World hiện tại và tiếp tục tại chỗ với 50% MaxHP và trang bị. Luật cũ về giữ tiến trình khi chết không áp dụng cho nhánh hết hạn.

**[ĐÃ CHỐT — XEM §KB]** Game tự tạo Seed ngẫu nhiên mỗi khi tạo World mới; không yêu cầu Player nhập. **[ĐÃ GIẢI QUYẾT VỊ TRÍ SPAWN — XEM §KK]** Player Spawn ngẫu nhiên tại vị trí hợp lệ trong World mới; tiêu chí hợp lệ chi tiết chưa chốt. **[CÒN MỞ]** **Mức giá tiền cụ thể** cho hồi sinh (giá cố định chỉnh Inspector đã chốt), chiến lược kỹ thuật bảo vệ Save khỏi bị tải lại sau kết thúc lượt chơi. **[TRẠNG THÁI]** Chỉ GDD và Context, chưa code/compile/test Unity; không chỉnh `main`.


## KB. GDD — Tạo Seed ngẫu nhiên cho mỗi World mới, không yêu cầu nhập (03/11/2026)

**[ĐÃ CHỐT — A]** Mỗi khi game **tạo World mới** (kể cả sau khi hết 5 giây không dùng tiền hồi sinh và lượt cũ đã kết thúc), **Seed được tự tạo ngẫu nhiên**, Player không cần nhập. Seed điều khiển **bố cục Chunk prefab làm thủ công** theo §118; không thay quy tắc thiết kế Chunk. Khi Save/Load một World đã tạo, cần giữ **Seed của World ấy**, không sinh lại vì tải Save. World mới vẫn bắt đầu **06:00 ngày 01/01/2050**. Chưa chốt thuật toán Seed, tọa độ spawn, hiển thị Seed hoặc cách xử lý Seed trùng; không tự cam kết Seed tuyệt đối độc nhất. Hết hạn hồi sinh trả tiền vẫn xóa Save của **World vừa kết thúc**, không xóa các World khác. **[TRẠNG THÁI]** Thiết kế, chưa code/test Unity, không đổi `main`.


## KC. GDD — Giá hồi sinh trả tiền cố định, chỉnh Unity Inspector (03/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận “Giá cố định mỗi lần hồi sinh, chỉnh được trong Unity Inspector.” Mỗi lần Player dùng tiền hồi sinh trong cửa sổ 5 giây sẽ áp **một mức giá cố định** được cấu hình Inspector, **không tăng theo Level hay số lần mua**. Chưa quyết định con số tiền mặc định; không tự đưa số giả. Hồi sinh trả tiền thành công tiếp tục World hiện tại tại vị trí chết với 50% MaxHP và giữ trang bị; cửa sổ UI 5 giây chạy thời gian thực khi World Pause. Nếu không dùng tiền thành công trước hạn, xóa Save lượt chơi vừa kết thúc và tạo World mới Seed ngẫu nhiên theo §KA–KB. **Phạm vi Reroll mua thêm đã chốt: theo từng ô, tối đa một lượt trả tiền sau lượt miễn phí (xem §KD)**; quy tắc giá Reroll tăng theo số lần mua trong World đã chốt; công thức và số tiền chưa chốt. **[TRẠNG THÁI]** Chỉ thiết kế GDD, chưa code/compile/test Unity, không sửa `main`.


## KD. GDD — Mỗi ô thẻ được mua thêm một Reroll sau lượt miễn phí (03/11/2026)

**[ĐÃ CHỐT — B]** Mỗi **vị trí thẻ nâng cấp** có **một lượt Reroll miễn phí**, sau khi dùng hết thì được **mua bằng tiền đúng một Reroll bổ sung cho chính vị trí đó**, độc lập ba vị trí, **không cần chờ cả ba ô dùng hết lượt miễn phí**. Không được mua lặp trên cùng ô trong một bộ thẻ. Đóng/mở UI chưa chọn, Save/Load và chết/hồi sinh không reset quyền đã sử dụng của bộ thẻ; lượt chọn tiếp theo có bộ và quyền mới. Cả Reroll mua vẫn tuân chống trùng, lọc loại Max Level/ngưỡng 50, cân bằng rarity, nút ẩn khi hết ứng viên và không trừ tiền nếu không thể Reroll. **[ĐÃ CHỐT BỔ SUNG — XEM §KE]** Giá Reroll trả tiền tăng theo tổng lần mua trong cùng World, thông số chỉnh Inspector; công thức và giá khởi đầu chưa chốt. Chỉ GDD/Context; chưa code/compile/test Unity, không sửa `main`.


## KE. GDD — Giá Reroll trả tiền tăng theo số lần mua trong World (03/11/2026)

**[ĐÃ CHỐT — B]** Người dùng chọn: “Giá tăng theo tổng số lần Player đã mua Reroll trong World hiện tại; các thông số chỉnh trong Inspector.” Tổng số lượt **mua Reroll thành công** được cộng dồn trong cùng World, không tính lượt Reroll miễn phí, không tính thao tác không có thẻ thay thế hoặc giao dịch không hoàn tất. Giá một lượt mua thêm tăng theo bộ đếm chung của World. Mỗi ô vẫn tối đa 1 lượt mua sau khi dùng lượt miễn phí theo §KD; bộ ba mới tạo lại quyền cho ô nhưng không reset bộ đếm giá. Cần giữ bộ đếm khi Save/Load trong World hiện tại; tạo World mới thì bộ đếm bắt đầu lại. **[ĐÃ CHỐT SAU ĐÓ — xem §§KF–KG]** Công thức tăng theo tỷ lệ phần trăm; giá làm tròn lên số nguyên. Giá gốc, mức % tăng, giá trần và hiển thị khi thiếu tiền vẫn chưa chốt. **[PHÂN BIỆT]** Giá hồi sinh cố định cấu hình Inspector (§KC) không liên quan quy tắc tăng giá Reroll. Chỉ GDD, chưa code/test Unity, không sửa `main`.


## KF. GDD — Công thức giá Reroll tăng theo tỷ lệ phần trăm sau mỗi lần mua (03/11/2026)

**[ĐÃ CHỐT — B]** Người dùng chọn “Giá tăng theo tỷ lệ phần trăm sau mỗi lần mua.” Giá Reroll mua thêm tăng theo **% của giá trước đó**; dạng toán học **trước khi làm tròn**: `P(n) = P0 × (1 + r/100)^n`, với `n` là tổng số Reroll **mua thành công** trước đó trong World hiện tại. Giá khởi điểm `P0` và tỷ lệ tăng `r` đều **chỉnh được trong Inspector**; mức giá cụ thể và phần trăm tăng **chưa chốt**, **giá trần đã chốt sau ở §KH là không có**; **làm tròn lên số nguyên đã được chốt tiếp ở §KG**. Bộ đếm chung cộng dồn trong World, giữ qua Save/Load và hồi sinh bằng tiền, reset khi tạo World mới. Mỗi ô thẻ chỉ mua thêm tối đa một Reroll sau lượt miễn phí (§KD); không có ứng viên hợp lệ thì ẩn Reroll, không trừ tiền. **Giá hồi sinh cố định không đổi** (§KC). Xem quyết định chi tiết tại cuối `ZIMBO_GAME_DESIGN_DOCUMENT.md` trên `ai-context`. **[TRẠNG THÁI]** Chỉ chốt GDD; chưa code/compile/test Unity, không sửa `main`.


## KG. GDD — Giá Reroll mua bằng tiền làm tròn lên số nguyên (03/11/2026)

**[ĐÃ CHỐT — A]** Người dùng chọn “Làm tròn lên số nguyên gần nhất” khi tính giá Reroll mua bằng tiền. Theo §KF, giá Reroll tăng theo tỷ lệ % sau các lượt mua thành công trong World; **giá thanh toán cho lượt hiện tại** là `P(n) = ceil[P0 × (1 + r/100)^n]` với `P0` giá khởi điểm, `r` mức tăng %, `n` tổng lần mua thành công trước đó trong World. Trường `P0` và `r` phải chỉnh Inspector; giá lẻ làm tròn lên, giá nguyên giữ nguyên. **[CHƯA CHỐT]** Giá khởi điểm, mức tăng %, cách hiển thị khi thiếu tiền. **Đã chốt tiếp ở §KH: không có giá trần**. Giới hạn một lần Reroll mua thêm mỗi vị trí sau lượt miễn phí (§KD), bộ đếm theo World, điều kiện ứng viên hợp lệ và giá hồi sinh cố định (§KC) giữ nguyên. Chi tiết chuẩn nằm ở cuối GDD chính thức trên `ai-context`. **[TRẠNG THÁI]** Chỉ thiết kế, chưa code/compile/test Unity; `main` không thay đổi.


## KH. GDD — Reroll trả tiền không có giới hạn giá tối đa (03/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “Không giới hạn, giá tiếp tục tăng theo phần trăm.” **Không có giá trần gameplay** cho Reroll mua bằng tiền; giá tiếp tục theo công thức phần trăm và làm tròn lên số nguyên: `P(n) = ceil[P0 × (1 + r/100)^n]`, trong đó `n` là tổng lượt mua thành công trước đó trong World. `P0` và `r` chỉnh Unity Inspector nhưng con số chưa chốt. Quyền mua từng vị trí vẫn tối đa một lần sau Reroll miễn phí (§KD), bộ đếm giữ trong World và reset khi tạo World mới. Không có ứng viên hợp lệ thì ẩn Reroll và không trừ tiền. **[CHƯA CHỐT]** Hành vi UI khi thiếu tiền, giá gốc, tỷ lệ %, giải pháp kỹ thuật khi giá vượt giới hạn biểu diễn số (không tự biến thành giá trần gameplay). Giá hồi sinh cố định (§KC) không đổi. Xem quyết định tại cuối GDD chính thức `ai-context`. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity; không thay đổi `main`.


## KI. GDD — Thiếu tiền mua Reroll thì nút disabled nhưng vẫn hiện giá (03/11/2026)

**[ĐÃ CHỐT — A]** Player không đủ tiền để mua thêm Reroll: **vẫn hiện nút mua nhưng disabled**, kèm **giá hiện tại và trạng thái không đủ tiền**; không trừ tiền, không thay thẻ, không cộng bộ đếm mua. Chỉ áp dụng khi vị trí đã hết lượt miễn phí, còn quyền mua và có ứng viên thay thế hợp lệ. **Nếu hết ứng viên hợp lệ, ẩn nút** theo quyết định GDD trước đó. Giá Reroll tăng theo tỷ lệ %, làm tròn lên, không trần; giá gốc và phần trăm tăng chỉnh trong Inspector. Phạm vi quyết định này không tự áp dụng cho UI hồi sinh. Tham chiếu quyết định mới nhất ở cuối GDD trên `ai-context`. **[CHƯA TEST]** Chưa triển khai Unity, không sửa `main`.


## KJ. GDD — Không đủ tiền hồi sinh thì ẩn nút hồi sinh trả tiền (03/11/2026)

**[ĐÃ CHỐT — B]** Người dùng chọn: “Ẩn nút hồi sinh khi không đủ tiền”. Trong cửa sổ 5 giây hồi sinh trả tiền, nếu Player không đủ mức giá hồi sinh cố định cấu hình Inspector thì **nút hồi sinh bằng tiền bị ẩn**. Không mặc định hiển thị nút disabled hoặc cho bấm để thông báo thiếu tiền. **Phân biệt UI Reroll (§KI):** Reroll mua thêm khi thiếu tiền nhưng vẫn có ứng viên hợp lệ thì nút **hiện nhưng disabled, hiển thị giá và trạng thái không đủ tiền**. Quy tắc ẩn nút hồi sinh không dừng đồng hồ 5 giây thực; gameplay/World vẫn Pause trong cửa sổ. Nếu không hồi sinh thành công trước hạn: xóa Save World đã kết thúc và khởi tạo World mới Seed ngẫu nhiên, reset tiến trình (§§KA–KB). Nếu hồi sinh trả tiền hợp lệ thì ở lại World hiện tại tại vị trí chết, 50% MaxHP, giữ trang bị. **[CHƯA CHỐT]** Giá có hiện ở vị trí độc lập với nút đã ẩn không, lý do hiển thị UI khi thiếu tiền, số dư biến đổi trong lúc 5 giây, xử lý giao dịch sát thời hạn. Xem quyết định chi tiết cuối GDD chính thức trên nhánh `ai-context`. **[TRẠNG THÁI]** Mới chốt thiết kế, chưa code/compile/test Unity; không sửa `main`.


## KK. GDD — Spawn Player ngẫu nhiên hợp lệ trong World mới (03/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “Vị trí ngẫu nhiên hợp lệ trong World đã tạo”. Khi game tạo World mới (bao gồm World mới sau khi không hồi sinh trả tiền trong 5 giây), Player bắt đầu ở **một vị trí ngẫu nhiên có thể đứng/xuất hiện hợp lệ trong World vừa tạo**; không bắt buộc điểm Spawn cố định hoặc chọn trong tập Spawn marker đặt sẵn trên Chunk. Seed World được sinh ngẫu nhiên, hệ sắp xếp Chunk prefab thủ công (§118) không thay đổi. Khi hồi sinh **trả tiền thành công**, Player vẫn hồi sinh tại chỗ chết trong World hiện tại, không chọn Spawn như World mới. Tải Save World hiện hữu không phải tạo mới để rút lại Spawn. **[ĐÍNH CHÍNH TIẾP — §KM]** Spawn chọn chỗ đứng được, không trùng công trình/vật cản và tránh Zimbo. Không có khu vực nguy hiểm riêng. Chưa chốt kỹ thuật kiểm tra và điểm dự phòng. Tham chiếu quyết định chi tiết cuối `ZIMBO_GAME_DESIGN_DOCUMENT.md` trên `ai-context`. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity, không sửa `main`.


## KL. GDD — Quyết định cũ về Spawn đã được đính chính (03/11/2026)

**[ĐÃ CHỐT — C]** Người dùng chọn: “Vị trí hợp lệ, tránh cả Zimbo lẫn những khu vực nguy hiểm khi xuất hiện”. Mỗi khi **tạo World mới**, Player Spawn tại một **vị trí ngẫu nhiên đứng được**, đồng thời **tránh Zimbo và khu vực nguy hiểm**. Bao gồm World mới sau khi hết hạn 5 giây không hồi sinh trả tiền. Không thay hồi sinh trả tiền tại vị trí chết trong World cũ, không chọn Spawn mới khi tải Save. Giữ Seed ngẫu nhiên và các Chunk prefab thủ công (§118). **[CHƯA CHỐT]** Cách xác định vùng nguy hiểm, bán kính an toàn, kiểm tra mối đe dọa và phương án dự phòng khi không tìm được điểm hợp lệ; không đặt thông số mặc định khi chưa duyệt. Xem quyết định chi tiết ở cuối GDD trên `ai-context`. **[TRẠNG THÁI]** Chưa code/compile/test Unity, không sửa `main`.

## KM. Đính chính mới nhất — điều kiện Spawn World mới (03/11/2026)

**[ĐÃ ĐƯỢC NGƯỜI DÙNG ĐÍNH CHÍNH — ƯU TIÊN HƠN §KL]** Game **không có hệ thống khu vực nguy hiểm riêng**. Khi chọn Spawn ngẫu nhiên cho Player ở World mới, cần có vị trí **đứng được, không bị công trình/vật cản chiếm chỗ và tránh vị trí có Zimbo**. Không phát triển cơ chế vùng nguy hiểm từ một giả định do AI đặt ra. Phải đọc GDD §118, §183 và kiểm tra code/prefab liên quan trước khi đặt câu hỏi GDD; chỉ hỏi vấn đề có căn cứ và giá trị thực, không hỏi dồn vi mô. Chưa có code hoặc kiểm thử Unity mới; không thay đổi `main`.


## KN. GDD — XP rơi, hút dần về Player trong phạm vi và chỉ cộng khi chạm (03/11/2026)

**[ĐÃ CHỐT — B + GHI CHÚ]** Zimbo bị tiêu diệt làm **XP rơi trong World**, không tự cộng ngay. Player có **phạm vi hút XP** chỉnh được trong Unity Inspector; khi XP nằm trong phạm vi này, vật XP **di chuyển từ từ về Player**. **Chỉ lúc vật XP chạm Player mới cộng XP**, không cộng lúc bắt đầu bị hút. **Nâng cấp Player có thể tăng phạm vi hút XP**; chưa chốt tên/rarity thẻ, mức cộng và công thức nâng cấp. Chưa chốt tốc độ bay cụ thể và kiểm tra vật cản; **đã chốt sau đó ở §KO: XP chưa nhặt được lưu và khôi phục qua Chunk unload và Save/Load cùng World**. Không tự sinh quyết định khác. Đây là cơ chế của XP từ Zimbo, liên kết GDD §§107,175,186 và quyết định chi tiết ở cuối GDD trên `ai-context`. Chỉ chốt thiết kế, **chưa code/compile/test Unity**, không chỉnh `main`.


## KO. GDD — XP chưa nhặt được lưu qua Chunk unload và Save/Load trong cùng World (03/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “XP được giữ trong World qua Chunk unload và Save/Load”. Vật XP đã rơi từ Zimbo nhưng **chưa chạm Player/chưa được cộng** vẫn là dữ liệu của World hiện tại; khi Chunk unload/reload hoặc Save/Load **World đó**, phải khôi phục XP chưa nhặt, không làm rơi mất hoặc nhân bản. XP đã nhặt và cộng thì không xuất hiện lại chỉ vì reload. Không đem XP chưa nhặt sang World khác. Khi hết 5 giây không mua hồi sinh, Save World vừa kết thúc bị xóa theo quyết định cũ nên XP chưa nhặt trong World đó cũng không mang sang World mới. Cơ chế hút không đổi: phạm vi Inspector chỉnh được, có thể tăng qua nâng cấp; XP bay dần về Player trong phạm vi và chỉ cộng khi chạm (§KN). **[CHƯA CHỐT]** Chi tiết serialization và vị trí/trạng thái bay lúc khôi phục, tuổi thọ XP nếu có, quy tắc gom vật XP, xử lý vật cản. Không suy ra lifetime vô hạn. Tham chiếu quyết định mới nhất cuối GDD chính thức trên `ai-context`. **[TRẠNG THÁI]** Chỉ GDD/Context, chưa code/compile/test Unity, không sửa `main`.


## KP. Khôi phục số câu hỏi GDD và đối chiếu Q189–Q282 (03/11/2026)

**[ĐÃ KIỂM TRA & ĐỒNG BỘ]** GDD chính thức đã có **Q1–Q188** được đánh số. Sau Q188, các lựa chọn và đính chính vẫn được ghi nhận trong phụ lục nhưng phần lớn **bị mất mã câu hỏi khi hỏi qua giao diện chọn nhanh**. Ngày 03/11/2026, đã rà soát và **gán mã hồi tố Q189–Q282 cho 94 câu/mục truy vết bổ sung**, chèn mã trên từng mục và tạo **PHỤ LỤC B — SỔ CÂU HỎI GDD BỔ SUNG SAU Q188** trong `ZIMBO_GAME_DESIGN_DOCUMENT.md`. Số gán hồi tố dùng để tra cứu, **không được nói đã hiển thị trong chat lịch sử**. Các câu bị sửa hoặc hủy giữ bản ghi và được ghi trạng thái, quyết định mới nhất có ưu tiên.

**[QUY TẮC BẮT BUỘC]** Xem `AI_PROJECT_WORKING_RULES.md` §11C: **mọi câu hỏi GDD trong tương lai bắt buộc hiện `GDD — Câu NNN — Chủ đề`**, nút Xác nhận gửi cùng `QNNN`, sau khi người dùng chọn thì GDD cập nhật mã, đáp án, ghi chú và trạng thái; Context dẫn mã, không thay mã bằng tên mục như KN/KO. Câu trả lời đính chính giữ mã câu đã hỏi nếu vẫn cùng câu; câu mới mới cấp số. Không đặt câu hỏi khi chỉ để giữ chuỗi.

**[TRẠNG THÁI GẦN NHẤT]** **Q281**: XP từ Zimbo rơi, hút dần về Player trong phạm vi Inspector và chỉ cộng khi chạm; phạm vi có thể tăng qua nâng cấp. **Q282**: XP chưa nhặt thuộc World, khôi phục qua Chunk unload và Save/Load cùng World; không nhân bản hay chuyển XP sang World khác. **Mã dự kiến cho câu hỏi GDD mới tiếp theo là Q283**, phải kiểm tra sổ trong GDD trước khi dùng. Việc đánh mã này **không tạo thêm yêu cầu thiết kế gameplay hoặc chứng minh đã triển khai Unity**. Chỉ cập nhật `ai-context`, không chỉnh `main`.


## KQ. GDD Q283 — Các vật XP không tự gộp (03/11/2026)

**[ĐÃ CHỐT — Q283 B]** Mỗi vật XP do Zimbo rơi tồn tại **riêng biệt**, kể cả khi nằm gần nhau; **không tự gộp nhiều vật XP**. Vẫn áp dụng Q281: hút từ từ trong phạm vi của Player, chỉ cộng XP khi từng vật chạm Player; và Q282: lưu/khôi phục từng vật XP chưa nhặt qua Chunk unload và Save/Load của cùng World, không tạo bản sao. **Chưa chốt** tuổi thọ XP, giới hạn mô phỏng, hành vi gặp vật cản và chi tiết kỹ thuật; không tự biến tối ưu pooling thành cơ chế gộp gameplay. **Trạng thái:** chỉ chốt GDD, chưa triển khai/compile/test Unity. Nguồn chi tiết: `ZIMBO_GAME_DESIGN_DOCUMENT.md` mục Q283 trên nhánh `ai-context`. **Mã câu hỏi GDD mới tiếp theo: Q284** (phải kiểm tra chỉ mục trước khi hỏi).

## KR. Q284 — XP không tự biến mất (03/11/2026)

**[ĐÃ CHỐT — A]** Vật XP chưa nhặt không tự biến mất vì thời gian. Vật tồn tại cho tới khi Player chạm và nhận XP hoặc World thực sự kết thúc và bị xóa. Chunk unload và Save/Load World hiện tại không xóa XP (Q282). Mỗi vật vẫn riêng (Q283), được hút trong phạm vi và cộng khi chạm (Q281). Đây là quyết định thiết kế, chưa code hay test Unity.

## KS. Q285 — XP được hút xuyên công trình/vật cản (03/11/2026)

**[ĐÃ CHỐT — A]** Khi vật XP trong phạm vi hút, XP bay dần xuyên qua tường, công trình hoặc vật cản để tới Player; không bị chặn và không phải tìm đường vòng. XP chỉ cộng khi chạm Player (Q281). Vật XP còn riêng (Q283), không tự biến mất theo thời gian (Q284), và giữ qua Chunk unload/Save/Load cùng World (Q282). Chưa chốt xử lý khi Player rời phạm vi hút lúc XP đang bay, tốc độ hút và chi tiết khôi phục. **Chỉ GDD, chưa triển khai/test Unity.** Nguồn chi tiết: GDD chính thức Q284–Q285 trên `ai-context`. **Mã câu hỏi mới kế tiếp: Q286**.


## KT. Q286 — XP đang hút ngừng bay khi Player ra ngoài phạm vi (03/11/2026)

**[ĐÃ CHỐT — Q286 B]** Khi Player di chuyển khiến XP đang được hút nằm ngoài phạm vi hút, **vật XP dừng di chuyển và ở lại đúng vị trí hiện tại**, không tiếp tục đuổi theo Player và không quay về vị trí rơi ban đầu. Khi Player tiến gần đủ để vật XP nằm trong phạm vi hút trở lại, XP tiếp tục bay dần đến Player và chỉ được cộng khi chạm (Q281). Các luật XP **tồn tại riêng, không gộp (Q283); lưu/khôi phục qua Chunk unload và Save/Load cùng World (Q282); không tự biến mất theo thời gian (Q284); hút xuyên vật cản (Q285)** giữ nguyên. Chưa chốt tốc độ/gia tốc hút, trạng thái vị trí/vận tốc khi Load, kỹ thuật tối ưu. **[TRẠNG THÁI]** Chỉ GDD, chưa viết code/compile/test Unity. GDD `Q286` trên `ai-context` là nguồn chuẩn; câu mới tiếp theo **Q287**, phải kiểm tra chỉ mục trước khi hỏi.

## KU. Q287 — Ngưỡng XP theo Level (03/11/2026)

**[ĐÃ CHỐT — C]** XP cần để lên Level kế tiếp tăng theo tỷ lệ phần trăm sau mỗi Level, với XP ban đầu và phần trăm tăng chỉnh trong Unity Inspector. Chưa chốt con số, cách làm tròn hoặc xử lý XP dư nhiều Level. Các quyết định Q281–Q286 và quy tắc thẻ nâng cấp không thay đổi. Chưa code/test Unity. Tham chiếu GDD Q287 trên `ai-context`; mã câu hỏi tiếp theo Q288.

## KV. Q288 — XP theo loại Zimbo và ngày World (03/11/2026)

**[ĐÃ CHỐT — C]** XP Zimbo rơi phụ thuộc loại Zimbo và tăng theo số ngày trong World. Các thông số cấu hình ở Unity Inspector; chưa chốt XP cơ sở, công thức tăng theo ngày, cách làm tròn. Khác với Q287 là ngưỡng XP lên Level. Giữ nguyên Q281–Q286. Chỉ GDD, chưa code/test Unity. Xem GDD Q288 trên `ai-context`. Câu hỏi mới tiếp theo Q289.

## KW. Q289 — XP Zimbo tăng theo phần trăm mỗi ngày World (03/11/2026)

**[ĐÃ CHỐT — B]** XP thưởng khi diệt Zimbo tăng theo tỷ lệ phần trăm sau mỗi ngày World, dựa trên giá trị XP riêng của loại Zimbo đó (Q288). XP cơ sở và tỷ lệ % tăng theo ngày chỉnh trong Unity Inspector. Chưa chốt số cụ thể, cách làm tròn và việc cộng dồn % trên giá trị ngày trước hay lấy XP gốc. Quy luật XP thưởng này **độc lập Q287** (ngưỡng XP lên Level tăng % qua các Level). Giữ nguyên Q281–Q286. **Trạng thái:** chỉ GDD, chưa code/test Unity. Xem chi tiết GDD Q289 tại `ai-context`. Mã câu hỏi GDD mới kế tiếp: **Q290**, kiểm tra sổ trước khi hỏi.

## KX. Q290 — XP Zimbo tăng lũy tiến theo ngày World (04/11/2026)

**[ĐÃ CHỐT — A]** Mỗi ngày World, XP thưởng của từng loại Zimbo tăng theo % tính trên XP thưởng của ngày World trước của chính loại đó, **không cộng một lượng % cố định dựa trên XP gốc**. XP cơ sở theo loại và tỷ lệ tăng % cấu hình trong Unity Inspector. Khác với Q287 về ngưỡng XP lên Level. Chưa chốt % cụ thể, cách làm tròn, mốc ngày đầu và giá trị của vật XP rơi trước khi đổi ngày. Giữ nguyên Q281–Q289 và toàn bộ cơ chế nhặt/lưu XP. **[TRẠNG THÁI]** Chỉ quyết định GDD, chưa code/compile/test Unity. Nguồn chuẩn GDD Q290 trên `ai-context`. Mã câu hỏi mới tiếp theo **Q291** sau khi kiểm tra sổ.

## KY. Q291 — XP đã rơi giữ nguyên giá trị theo ngày Zimbo chết (04/11/2026)

**[ĐÃ CHỐT — Q291 A]** Giá trị XP mỗi vật rơi được **cố định khi Zimbo chết**, tính từ loại Zimbo và giá trị XP thưởng theo ngày World tại thời điểm tiêu diệt (Q288–Q290). Vật XP chưa nhặt không tăng giá trị khi ngày World thay đổi; Player nhặt ngày nào vẫn được đúng XP đã chốt. Giá trị này được bảo toàn qua Chunk unload/Save/Load của cùng World (Q282). Vật XP không tự biến mất theo thời gian (Q284), không tự gộp (Q283), chỉ cộng khi chạm Player (Q281), hút xuyên vật cản và ngừng bay ngoài phạm vi hút (Q285–Q286). Chưa chốt XP cơ sở từng loại, tỷ lệ %, mốc ngày đầu, phương pháp làm tròn hoặc số vật XP mỗi Zimbo. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity. Nguồn chuẩn GDD Q291 trên `ai-context`; mã câu mới tiếp theo **Q292**, kiểm tra sổ trước khi hỏi.

## KZ. Q292 — Mỗi Zimbo rơi đúng một vật XP (04/11/2026)

**[ĐÃ CHỐT — Q292 A]** Khi một Zimbo bị tiêu diệt, nó tạo **đúng một vật XP** trên mặt đất chứa toàn bộ giá trị XP thưởng tính cho loại Zimbo đó và ngày World tại thời điểm chết (Q288–Q291). Không chia XP thưởng của một Zimbo ra nhiều vật. Vật XP giữ giá trị đã chốt ngay cả khi World sang ngày mới (Q291), tồn tại riêng không tự gộp (Q283), không tự mất vì thời gian (Q284), lưu/khôi phục qua Chunk unload và Save/Load trong cùng World (Q282), được hút từ từ/xuyên vật cản, chỉ cộng khi chạm Player và dừng tại chỗ nếu rời phạm vi hút (Q281, Q285–Q286). Chưa chốt XP cơ sở, cách làm tròn và việc xử lý XP đủ lên nhiều Level cùng lúc. **[TRẠNG THÁI]** Chỉ GDD, chưa triển khai/compile/test Unity; không sửa `main`. Nguồn chuẩn GDD Q292 trên `ai-context`; câu GDD mới tiếp theo **Q293**, phải kiểm tra chỉ mục.

## LA. Q293 — Lên nhiều Level từ một lần nhận XP, giữ XP dư (04/11/2026)

**[ĐÃ CHỐT — Q293 A]** Khi nhận XP đủ vượt nhiều ngưỡng Level, Player **lên liên tiếp mọi Level đủ XP**, **mỗi Level tạo thêm một lượt chọn nâng cấp đang chờ** và **giữ nguyên phần XP dư** làm tiến trình Level kế tiếp. Các lượt nâng cấp tích lũy, không tự động bật UI giữa chiến đấu; giới hạn chọn thẻ thông thường 50 lần và quy tắc thẻ vô hạn từ Q256–Q258 vẫn áp dụng khi dùng lượt, không xóa Level/XP đã đạt. Ngưỡng XP tăng % theo Level (Q287); mỗi Zimbo rơi một vật XP chứa trọn giá trị (Q292) và chỉ cộng khi chạm Player. Chưa chốt XP ngưỡng đầu, tỷ lệ % cụ thể, làm tròn và có/không giới hạn Level. **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD, chưa code/compile/test Unity; không sửa `main`. Nguồn chính: GDD Q293 trên `ai-context`. Mã câu hỏi GDD kế tiếp: **Q294**, phải đối chiếu sổ trước khi hỏi.

## LB. Q294 — Player không giới hạn Level tối đa (04/11/2026)

**[ĐÃ CHỐT — Q294 A]** Player **không có Level tối đa**; tiếp tục nhận XP và lên Level nếu đủ ngưỡng, không tự dừng ở Level 50. Mốc 50 theo Q256–Q258 là giới hạn lượt chọn thẻ thông thường và quy tắc chuyển sang thẻ được cấu hình vô hạn, **không phải giới hạn Level**. Các quyết định XP Q281–Q293 được giữ nguyên: ngưỡng XP tăng % theo Level (Q287), XP vượt nhiều ngưỡng lên liên tiếp, tích lũy lượt nâng cấp chờ và giữ XP dư (Q293). Chưa chốt cách làm tròn, XP đầu và tỷ lệ %, cách biểu diễn số lớn khi triển khai. **[TRẠNG THÁI]** Chỉ chốt GDD, chưa viết code/compile/test Unity; không sửa `main`. Nguồn GDD Q294 trên `ai-context`; mã câu mới kế tiếp **Q295**, kiểm tra sổ trước khi hỏi.


## LC. Q295 — Làm tròn lên XP của Level và Zimbo (04/11/2026)

**[ĐÃ CHỐT — Q295 A]** Khi công thức tăng XP tạo ra số thập phân, áp dụng **làm tròn lên số nguyên** cho cả (1) ngưỡng XP cần để Player lên Level theo Q287 và (2) XP thưởng từ từng loại Zimbo tăng theo ngày World theo Q288–Q290. Số nguyên giữ nguyên; ví dụ 10,2 → 11 XP. Giữ Q290 tăng lũy tiến theo ngày trước; XP của vật rơi cố định tại lúc Zimbo chết (Q291), mỗi Zimbo rơi một vật (Q292), XP vượt nhiều Level lên liên tiếp và giữ XP dư (Q293), Player không có Level tối đa (Q294). XP gốc, tỷ lệ tăng, các thông số cân bằng và biểu diễn số lớn chưa chốt. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity, không sửa `main`. Xem GDD Q295 trên `ai-context`; mã câu hỏi mới kế tiếp là **Q296**.

## LD. Q296 — Không cộng thưởng XP riêng trong Blood Moon (04/11/2026)

**[ĐÃ CHỐT — Q296 A]** Player **không nhận XP thưởng cộng thêm hoặc hệ số nhân XP chỉ do tiêu diệt Zimbo trong đêm Blood Moon**. XP mỗi Zimbo tiếp tục phụ thuộc vào loại Zimbo và ngày World khi chết (Q288–Q291), tăng % lũy tiến theo ngày World (Q290), làm tròn lên số nguyên (Q295). Mỗi Zimbo rơi một vật XP cố định giá trị lúc chết (Q291–Q292); giữ cơ chế XP rơi/hút/Save/Load Q281–Q286. Blood Moon vẫn đông Zimbo và tăng HP, sát thương, tốc độ như đã chốt; số lượng Zimbo nhiều có thể tạo nhiều XP tổng cộng nhưng **không có bonus XP riêng cho từng Zimbo**. Chưa chốt XP cơ sở và tỷ lệ tăng. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity; `main` không thay đổi. GDD Q296 trên `ai-context` là nguồn chi tiết; câu hỏi mới kế tiếp **Q297**.

## LE. Q297 — Ngưỡng XP lên Level tăng lũy tiến (04/11/2026)

**[ĐÃ CHỐT — Q297 A]** Ngưỡng XP cần lên Level kế tiếp tăng theo tỷ lệ % dựa trên **ngưỡng XP đã tăng của Level trước**, không cộng lượng XP cố định tính từ ngưỡng ban đầu. Công thức `T(n+1) = ceil(T(n) × (1 + r/100))`, lấy ngưỡng đã làm tròn lên làm đầu vào của lần tính tiếp theo (Q295); XP cơ sở `T(1)` và tỷ lệ `r` cấu hình trong Unity Inspector nhưng giá trị cân bằng chưa chốt. Giữ Q293: XP đủ nhiều Level thì lên liên tiếp, cộng lượt chọn nâng cấp chờ theo từng Level và giữ XP dư. Q294: không trần Level. Tách khỏi XP thưởng Zimbo tăng theo ngày World (Q288–Q290) và không có bonus Blood Moon (Q296). **[TRẠNG THÁI]** Chỉ chốt GDD, chưa triển khai/compile/test Unity, không sửa `main`. Xem GDD Q297 trên `ai-context`; câu GDD mới kế tiếp **Q298**.

## LF. Q298 — Mọi loại Zimbo dùng chung tỷ lệ phần trăm tăng XP theo ngày World (04/11/2026)

**[ĐÃ CHỐT — Q298 A]** Một tỷ lệ % tăng XP theo ngày World **chung cho tất cả loại Zimbo**, chỉnh được trong Unity Inspector; **mỗi loại vẫn có XP cơ sở riêng** theo Q288. Không đặt tỷ lệ % riêng hay ghi đè theo loại. Theo Q290, mỗi ngày tăng lũy tiến dựa trên XP đã tăng của ngày trước; theo Q295 làm tròn lên số nguyên từng lần. Công thức tham chiếu `X_i(d+1) = ceil(X_i(d) × (1 + r/100))`, với `r` chung; chưa chốt XP cơ sở, giá trị `r`, hoặc mốc áp dụng lần tăng đầu. XP mỗi vật cố định theo ngày Zimbo chết (Q291), mỗi Zimbo rơi một vật (Q292), Blood Moon không bonus XP (Q296); quy luật XP lên Level là độc lập (Q287/Q297). **[TRẠNG THÁI]** Chỉ chốt GDD, chưa code/compile/test Unity; không sửa `main`. Xem GDD Q298 trên `ai-context`; câu mới kế tiếp là **Q299**.

## LG. Q299 — Vật XP hút nhanh hơn khi đến gần Player (04/11/2026)

**[ĐÃ CHỐT — Q299 C]** Khi vật XP nằm trong phạm vi hút của Player, vật **bay càng nhanh khi khoảng cách tới Player càng ngắn**; ở xa bay chậm hơn. Cần cho phép chỉnh các tham số tốc độ theo khoảng cách trong Unity Inspector, nhưng **chưa chốt** hàm/đường cong, giá trị tốc độ tối thiểu/tối đa và thông số mặc định. Giữ Q281 (chỉ cộng XP khi chạm Player, phạm vi hút có thể tăng nhờ nâng cấp), Q286 (Player ra khỏi phạm vi thì vật dừng tại vị trí đang đứng), Q285 (hút xuyên vật cản) và Q282–Q284 (lưu/khôi phục, không gộp, không tự biến mất). Giá trị XP rơi theo loại/ngày World không đổi. **[TRẠNG THÁI]** Chỉ quyết định GDD, chưa code/compile/test Unity; không sửa `main`. Nguồn chuẩn GDD Q299 trên `ai-context`; mã câu hỏi mới tiếp theo **Q300**.

## LH. Q300 — Ngày World thứ nhất dùng XP cơ sở, tăng từ ngày thứ hai (04/11/2026)

**[ĐÃ CHỐT — Q300 A]** Trong **ngày World đầu tiên**, Zimbo thưởng đúng XP cơ sở riêng của từng loại (Q288), **chưa áp lần tăng %**. Khi World chuyển sang **ngày thứ hai**, bắt đầu tăng XP theo tỷ lệ % **chung cho mọi loại** (Q298), lũy tiến theo ngày trước (Q290) và làm tròn lên (Q295). Tham chiếu `X_i(1) = B_i`, `X_i(d+1) = ceil(X_i(d) × (1 + r/100))` cho `d >= 1`. Giá trị XP cơ sở và tỷ lệ % còn để chỉnh Inspector, chưa chọn mức cân bằng. Vật XP rơi giữ giá trị cố định lúc Zimbo chết (Q291), một vật mỗi Zimbo (Q292); Blood Moon không bonus XP (Q296). Không thay cách lên Level hoặc hút XP. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity, không sửa `main`. GDD Q300 trên `ai-context` là nguồn chuẩn; câu GDD mới kế tiếp **Q301**.

## LI. Q301 — Level hiện thường trực, thanh XP hiện tạm khi nhận XP/lên Level (04/11/2026)

**[ĐÃ CHỐT — Q301 B]** HUD Game V1 theo §182 vẫn tối giản: **Level hiện tại của Player luôn hiển thị**, còn **thanh tiến độ XP chỉ xuất hiện tạm thời khi Player nhận XP hoặc lên Level**, không luôn bật. Nhận XP nghĩa là vật XP chạm Player và được cộng XP theo Q281, không phải lúc vật đang bay đến. Giữ Q228: biểu tượng nâng cấp kèm số lượt đang chờ chỉ hiện khi có lượt; giữ Q293 về lên nhiều Level và tích lũy lượt chờ. **[CHƯA CHỐT]** Thời lượng xuất hiện/ẩn thanh XP, hiệu ứng, vị trí, hiện số XP chi tiết, làm mới khi nhận liên tục. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity; không sửa `main`. Xem GDD Q301 trên `ai-context`; câu mới kế tiếp **Q302**.

## LJ. Q302 — Luôn hiện thanh HP và số HP hiện tại/tối đa trên HUD (04/11/2026)

**[ĐÃ CHỐT — Q302 A]** Trong khi Player đang chơi World, HUD **luôn hiển thị thanh HP kèm số HP hiện tại và HP tối đa**. Cập nhật thanh và số theo HP thực của Player khi HP thay đổi, không ẩn thanh HP lúc bình thường hoặc giấu số chi tiết. Giữ §182 HUD tối giản, Q301 Level luôn hiện/thanh XP chỉ tạm hiện khi nhận XP hoặc lên Level, Q228 biểu tượng lượt nâng cấp chỉ hiện khi có lượt. Vị trí, màu, kích thước, hiệu ứng và cảnh báo HP thấp chưa chốt. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity, không sửa `main`. Xem GDD Q302 trên `ai-context`; câu hỏi mới kế tiếp **Q303**.

## LK. Q303 — Hai thanh đói và khát trên HUD, không hiển thị số chi tiết (04/11/2026)

**[ĐÃ CHỐT THEO GHI CHÚ — Q303 D]** Người dùng chọn D/Khác và ghi chú cụ thể “chỉ hiện 2 thanh mà không có số chi tiết”. HUD khi chơi **hiển thị hai thanh đói và khát, không kèm số đói/khát hiện tại, tối đa hoặc phần trăm bằng chữ**. Không suy ra menu có hay không có số chi tiết; bố cục, màu, kích cỡ, hiệu ứng và cảnh báo còn chưa chốt. Không nhầm với Q302: thanh HP và số HP hiện tại/tối đa **luôn** hiển thị. Giữ §182 HUD tối giản, Q301 Level thường trực/thanh XP tạm, Q228 biểu tượng nâng cấp khi còn lượt. **[TRẠNG THÁI]** Chỉ chốt GDD, chưa code/compile/test Unity; không sửa `main`. Xem GDD Q303 trên `ai-context`; câu hỏi GDD mới kế tiếp **Q304**.

## LL. Q304 — Không hiển thị thông tin vũ khí thường trực trên HUD, xem Inventory (04/11/2026)

**[ĐÃ CHỐT — Q304 C]** HUD khi chơi **không hiển thị thường trực biểu tượng hoặc tên vũ khí Player đang trang bị**; khi muốn xem thông tin vũ khí đang cầm, Player **xem trong Inventory**. Không tự hiểu quyết định này thành ẩn/hiện đạn, tâm ngắm, hotbar hay thông báo đổi trang bị; các chi tiết đó độc lập và chưa được chốt bởi Q304. Giữ §182 HUD tối giản, Q301 Level luôn hiện/thanh XP tạm hiện, Q302 HP luôn có thanh và số, Q303 hai thanh đói/khát không số, Q228 biểu tượng lượt nâng cấp đang chờ. **[TRẠNG THÁI]** Chỉ chốt thiết kế GDD, chưa code/compile/test Unity; không sửa `main`. Chi tiết nguồn chuẩn ở GDD Q304 trên `ai-context`; mã câu hỏi GDD mới tiếp theo **Q305**.

## LM. Q305 — Thanh XP đặt lại thời gian hiện sau mỗi lần nhận XP/lên Level (04/11/2026)

**[ĐÃ CHỐT — Q305 A]** Theo Q301, thanh XP trên HUD chỉ xuất hiện tạm thời khi Player thực sự nhận XP hoặc lên Level. **Mỗi sự kiện nhận XP hoặc lên Level làm mới toàn bộ thời gian hiển thị thanh XP**, kể cả khi thanh vẫn đang hiện; khi hết khoảng thời gian không có sự kiện mới thì ẩn. **Thời lượng hiển thị chỉnh trong Unity Inspector**, giá trị cụ thể chưa chốt. Vật XP bay trong phạm vi hút chưa kích hoạt timer vì chỉ cộng XP khi chạm Player (Q281). Chưa chốt đơn vị thời gian thực/World khi Pause, animation hiện/ẩn, vị trí và số XP chi tiết trên thanh. Giữ HUD Q301–Q304, biểu tượng lượt nâng cấp Q228 và cơ chế lên nhiều Level Q293. **[TRẠNG THÁI]** Chỉ chốt GDD, chưa code/compile/test Unity; không sửa `main`. Nguồn chuẩn GDD Q305 trên `ai-context`; câu mới kế tiếp là **Q306**.

## LN. Q306 — Thanh XP tạm thời hiển thị XP hiện tại / ngưỡng cần lên Level (04/11/2026)

**[ĐÃ CHỐT — Q306 B]** Thanh XP tạm trên HUD **có số `XP hiện tại / XP yêu cầu lên Level tiếp theo`**, ví dụ minh họa `150 / 300 XP`. XP hiện tại là XP **đang tích lũy hướng tới Level kế**, không phải tổng XP cả World hoặc vật XP chưa chạm Player. Mẫu số lấy từ ngưỡng XP lên Level tăng % lũy tiến Q287/Q297 và làm tròn lên Q295. Khi một lần nhận XP vượt nhiều Level, theo Q293 áp toàn bộ lần tăng Level, cộng lượt nâng cấp chờ, giữ XP dư rồi cập nhật số/tiến độ theo **Level sau cùng** và XP dư. Thanh XP chỉ hiện tạm khi nhận XP hoặc lên Level (Q301) và đặt lại thời gian hiện mỗi sự kiện (Q305); các số XP ẩn cùng thanh khi thanh ẩn. Chưa chốt vị trí, font, animation, rút gọn số cực lớn. Giữ HUD §182, Q302–Q304, biểu tượng lượt nâng cấp Q228. **[TRẠNG THÁI]** Chỉ chốt GDD, chưa code/compile/test Unity, không sửa `main`. Xem GDD Q306 trên `ai-context`; mã câu mới kế tiếp **Q307**.

## LO. Q307 — Số đạn trên HUD luôn hiện khi Player cầm súng (04/11/2026)

**[ĐÃ CHỐT — Q307 A]** Người dùng chọn “GDD — Q307 — Hiển thị số lượng đạn trên HUD: A. Luôn hiển thị số đạn khi cầm súng”. Khi Player trang bị súng, HUD thường trực hiển thị **số đạn hiện tại trong băng / sức chứa băng đạn** của khẩu đang cầm; dữ liệu cập nhật theo bắn, nạp và đổi vũ khí. Q304 **không** hiển thị thường trực biểu tượng hoặc tên vũ khí, nhưng không cấm HUD số đạn: đây là thông tin chiến đấu độc lập. Q307 không quyết định có hiện đạn dự trữ, vị trí/bố cục/animation, hay hiển thị số đạn khi cầm Bat. Giữ HUD §182 và Q301–Q306, Q228. **[TRẠNG THÁI]** Chỉ chốt GDD, chưa code/compile/test Unity, không sửa `main`. Nguồn chuẩn GDD Q307 trên `ai-context`; mã câu GDD mới tiếp theo là **Q308**.

## LP. Q308 — Giờ World luôn hiện trên HUD (04/11/2026)

**[ĐÃ CHỐT — Q308 A]** HUD luôn hiển thị **giờ:phút (HH:MM)** theo thời gian World cùng ngày/tháng, không phải đồng hồ máy tính. World mới bắt đầu 06:00 ngày 01/01/2050; World lưu tiếp tục đồng hồ đã lưu. Không đổi quy tắc ngày/đêm, Gregorian hoặc Blood Moon. Q308 chưa tự quyết năm, nhưng Q309 đã chốt năm phải luôn hiện. **[TRẠNG THÁI]** GDD đã duyệt, chưa code/compile/test Unity; không sửa `main`.

## LQ. Q309 — Luôn hiện ngày/tháng/năm và giờ:phút World trên HUD (04/11/2026)

**[ĐÃ CHỐT — Q309 A]** Người dùng chọn luôn hiện **ngày/tháng/năm và giờ:phút** theo World trên HUD; ví dụ minh họa `01/01/2050 — 06:00`. Đây là bổ sung năm vào Q308; không phải thời gian máy tính. Vị trí/font/dấu phân cách cụ thể chưa chốt. Giữ lịch Gregorian, Save/Load và Blood Moon. **[TRẠNG THÁI]** Mới chốt GDD, chưa triển khai/test Unity; không sửa `main`.

## LR. Q310 — Số tiền hiện có luôn hiển thị trên HUD (04/11/2026)

**[ĐÃ CHỐT — Q310 A]** HUD **luôn hiển thị số tiền hiện có của Player** trong World, không chỉ hiện khi giao dịch và không phải mở Inventory. Số liệu cần theo số dư thực tế khi nhận thẻ Nhận tiền, mua Reroll hoặc trả tiền hồi sinh, và những nguồn/giao dịch hợp lệ khác nếu có trong thiết kế sau. Không tự tạo nguồn tiền hoặc thay giá/luật giao dịch. Chưa chốt biểu tượng/đơn vị tiền, vị trí, giao diện thay đổi số dư; giữ HUD tối giản §182, Q301–Q309. **[TRẠNG THÁI]** Quyết định thiết kế; chưa có code/compile/test Unity, không sửa `main`. Sổ câu hỏi GDD đã cập nhật qua Q310; **câu mới kế tiếp Q311**.

## LS. Q311 — Tiền có ba nguồn: thẻ Nhận tiền, Zimbo và Loot (04/11/2026)

**[ĐÃ CHỐT — Q311 D]** Người dùng chọn “GDD — Q311 — Nguồn kiếm tiền trong World: D. Thẻ Nhận tiền, Zimbo và Loot”. Player có thể nhận tiền từ **(1) thẻ Nhận tiền trong pool thẻ nâng cấp; (2) Zimbo; (3) Loot trong World**. Giữ luật thẻ, độ hiếm và vô hạn đã chốt; việc nhận tiền làm cập nhật số dư HUD theo Q310 và dùng tiền mua Reroll/hồi sinh theo Q263–Q277. **[CHƯA CHỐT]** Tiền từ Zimbo có rơi thành vật nhặt hoặc cộng thẳng; tỉ lệ/lượng tiền từ Zimbo và Loot; loại vật chứa Loot có tiền; Save/Load vật tiền chưa nhặt; chính sách tiền khi chết/World kết thúc. Không áp cơ chế hút vật XP cho tiền khi chưa được xác nhận, không mặc định mọi Zimbo đều thả tiền. **[TRẠNG THÁI]** Chỉ là thiết kế GDD; chưa code/compile/test Unity; không sửa `main`. Tham chiếu GDD Q311 trên `ai-context`; mã câu mới tiếp theo **Q312**.

## LT. Q312 — Tiền từ Zimbo rơi trên mặt đất, Player chủ động nhặt (04/11/2026)

**[ĐÃ CHỐT — Q312 B]** Người dùng xác nhận “GDD — Q312 — Cách nhận tiền từ Zimbo: B. Tiền rơi, Player chủ động nhặt”. Khi Zimbo có tiền thưởng theo Q311, tiền **rơi thành vật trên mặt đất**; Player phải **chủ động nhặt** mới cộng vào số dư, lúc đó HUD theo Q310 được cập nhật. **Không có hút tự động đối với vật tiền**, khác với vật XP đã chốt Q281/Q299; Q312 không thay cơ chế XP. **[CHƯA CHỐT]** Cách/phím và phạm vi nhặt, số vật tiền, xác suất/lượng tiền của từng loại Zimbo, xử lý Save/Load hoặc Chunk unload, vật tiền trên World, tương tác Inventory. Không mặc định mọi Zimbo đều rơi tiền; quy trình nhận tiền qua Loot là quyết định riêng. **[TRẠNG THÁI]** Chỉ thiết kế GDD, chưa code/compile/test Unity; không sửa `main`. GDD Q312 trên `ai-context` là nguồn chuẩn; mã câu tiếp theo **Q313**.

## LU. Q313 — Tỷ lệ rơi tiền theo loại Zimbo và số tiền ngẫu nhiên trong khoảng (04/11/2026)

**[ĐÃ CHỐT — Q313 B + GHI CHÚ]** Người dùng chọn “Mỗi loại Zimbo có tỷ lệ rơi tiền riêng, chỉnh Inspector”, ghi chú nguyên văn: “và tiền rơi ra cũng random trong q khoảng”. Theo đó, **mỗi loại Zimbo có xác suất rơi tiền độc lập, chỉnh trong Unity Inspector**; nếu có tiền, **số tiền được chọn ngẫu nhiên trong một khoảng giá trị**. Không tự chốt Min/Max cụ thể, khoảng tiền dùng chung hay riêng theo từng loại, phân phối ngẫu nhiên hoặc cách làm tròn. Nếu có tiền rơi, vật tiền nằm trên mặt đất và Player chủ động nhặt mới cộng tiền theo Q312; không tự hút như XP. Giữ Q310 HUD số dư, Q311 ba nguồn tiền, Q281/Q288–Q300 về XP và cơ chế Loot khác; không áp quy luật tăng XP theo ngày cho tiền. **[TRẠNG THÁI]** Chỉ chốt GDD, chưa triển khai/compile/test Unity và không sửa `main`. GDD Q313 chính thức trên `ai-context`; mã câu tiếp theo **Q314**.

## LV. Q314 — Min/Max tiền rơi dùng chung cho mọi loại Zimbo (04/11/2026)

**[ĐÃ CHỐT — Q314 B]** Người dùng chọn “GDD — Q314 — Khoảng tiền rơi theo từng loại Zimbo: B. Một khoảng Min/Max chung”. Mọi loại Zimbo khi có rơi tiền đều **chọn ngẫu nhiên số tiền từ một khoảng Min/Max chung** có thể chỉnh Inspector. **Xác suất rơi tiền vẫn RIÊNG theo từng loại Zimbo** theo Q313; không nhập nhằng hai tham số này. Giữ Q312: tiền rơi trên mặt đất, Player chủ động nhặt và chỉ lúc đó số dư HUD Q310 mới tăng; giữ ba nguồn Q311. **[CHƯA CHỐT]** Trị số Min/Max, phân phối ngẫu nhiên trong khoảng, làm tròn, thao tác nhặt cụ thể, số vật tiền mỗi lần rơi, lưu trạng thái vật tiền khi Chunk unload/Save/Load. Không tự áp cơ chế tăng XP theo ngày cho tiền. **[TRẠNG THÁI]** Mới chốt GDD, chưa code/compile/test Unity; không sửa `main`. GDD Q314 trên `ai-context` là nguồn chính; câu mới kế tiếp **Q315**.

## LW. Q315 — Giữ tiền rơi chưa nhặt qua Chunk unload và Save/Load (04/11/2026)

**[ĐÃ CHỐT — Q315 A]** Người dùng chọn “GDD — Q315 — Tiền chưa nhặt khi Chunk unload hoặc Save/Load: A. Giữ nguyên qua Chunk unload và Save/Load”. Vật tiền đã rơi trong World nhưng **chưa nhặt** được bảo toàn qua Chunk unload/reload và Save/Load, giữ vị trí và giá trị tiền, không mất hoặc tự cộng vào ví. Tiền chỉ cộng vào HUD khi Player **chủ động nhặt** theo Q312/Q310. Quy tắc này tách với vật XP Q282 (XP tự hút), không làm thay đổi XP. Khi kết thúc World và xóa Save theo Q267–Q268, vật tiền thuộc World cũ không chuyển qua World mới. **[CHƯA CHỐT]** Tiền chưa nhặt có tự mất theo thời gian hay không, phím/cách nhặt cụ thể, số vật tiền rơi mỗi Zimbo. Giữ Q313 xác suất theo loại và Q314 Min/Max tiền chung; Q311 ba nguồn tiền. **[TRẠNG THÁI]** Chỉ thiết kế GDD, chưa code/compile/test Unity, không sửa `main`. GDD Q315 trên `ai-context` là nguồn chuẩn; câu hỏi mới kế tiếp **Q316**.

## LX. Q316 — Tiền chưa nhặt tự biến mất sau 60 giây mặc định, chỉnh Inspector (04/11/2026)

**[ĐÃ CHỐT — Q316 B + GHI CHÚ “60s”, ĐÍNH CHÍNH A]** Người dùng **ban đầu chọn Q316 A** (tiền không tự mất), sau đó **sửa cùng câu Q316 thành B**: “Tự mất sau một khoảng thời gian chỉnh trong Inspector”, ghi chú “60s”. **Quyết định hiện hành: tiền rơi từ Zimbo không nhặt sẽ tự biến mất sau thời lượng mặc định 60 giây, được chỉnh trong Unity Inspector**; A trước đó chỉ giữ như lịch sử, không còn hiệu lực. Tiền hết hạn biến mất mà không cộng ví, tiền nhặt đúng hạn cộng số dư HUD theo Q312/Q310. Giữ Q315: vật tiền còn tồn tại được bảo toàn khi Chunk unload/reload và Save/Load, nhưng **không có nghĩa giữ vĩnh viễn**; cần lưu trạng thái liên quan đến thời gian tồn tại. **[CHƯA CHỐT]** 60 giây có chạy khi Chunk unload, World Pause hoặc game đóng hay không; không tự quyết reset hoặc tiếp tục đếm trong các trường hợp này. Giữ Q313 tỷ lệ riêng theo loại, Q314 Min/Max chung, XP Q284 vẫn không mất theo thời gian. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity, không sửa `main`. Xem nguồn chuẩn GDD Q316; mã câu GDD mới tiếp theo **Q317**.

## LY. Q317 — Tiền rơi vẫn đếm thời gian World khi Chunk unload (04/11/2026)

**[ĐÃ CHỐT — Q317 B]** Người dùng chọn “GDD — Q317 — Bộ đếm 60 giây khi Chunk unload: B. Tiếp tục đếm theo thời gian World khi Chunk unload”. Vật tiền do Zimbo rơi **tiếp tục tính thời gian tồn tại theo thời gian World đang chạy**, dù Chunk của vật tiền đã unload. Khi đến hạn Q316 (**60 giây mặc định, sửa được qua Inspector**), tiền hết hạn không còn khi Chunk load lại, không cộng tiền vào số dư. **Không reset bộ đếm vì unload/reload.** Q315 bảo toàn tiền chưa nhặt nhưng chỉ khi vật tiền còn hạn; Save/Load phải giữ đúng trạng thái thời gian còn lại, không phục hồi vật tiền hết hạn. Chưa chốt việc lấy thời gian thực khi game đã đóng; Q317 không thay quy tắc World Pause. Tiền vẫn phải nhặt chủ động (Q312); Q313 xác suất rơi riêng từng loại, Q314 khoảng tiền Min/Max chung; XP Q282/Q284 không bị thay đổi. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity; không sửa `main`. GDD Q317 ở nhánh `ai-context` là nguồn chính; câu hỏi GDD mới kế tiếp **Q318**.

## LZ. Q318 — Mỗi Zimbo rơi một vật tiền chứa toàn bộ thưởng (04/11/2026)

**[ĐÃ CHỐT — Q318 A]** Người dùng xác nhận “GDD — Q318 — Số vật tiền rơi từ một Zimbo: A. Một vật tiền chứa toàn bộ số tiền”. Khi kiểm tra xác suất riêng của loại Zimbo theo Q313 và kết quả là có rơi tiền, Zimbo tạo **đúng một vật tiền** trên mặt đất, chứa **toàn bộ số tiền ngẫu nhiên** được rút từ khoảng Min/Max chung Q314. Khi Player chủ động nhặt vật tiền theo Q312, nhận toàn bộ giá trị trong một lần và HUD số dư Q310 cập nhật; vật tiền không tự hút như XP. Chưa nhặt thì tuân Q315 bảo toàn qua Chunk unload/Save/Load, Q316 hạn mặc định 60 giây chỉnh Inspector, Q317 tiếp tục đếm theo World khi Chunk unload. Không áp luật một vật tiền cho Loot hay thẻ Nhận tiền. **[TRẠNG THÁI]** Chỉ chốt thiết kế, chưa code/compile/test Unity, không sửa `main`. GDD Q318 đã đồng bộ trên `ai-context` (commit `cd2795ed6acccf15073960ee3dd7a20989ed98a6`). Q319 đã có quyết định mới về việc nhặt vật phẩm.

## MA. Q319 — Nhặt item trong phạm vi bằng phím tương tác, trừ XP (04/11/2026)

**[ĐÃ CHỐT — Q319 A + GHI CHÚ]** Người dùng chọn “Trong phạm vi nhặt, nhấn phím tương tác; không cần ngắm chính xác”; ghi chú nguyên văn: “không chỉ tiền mà các item cũng vật trừ exp”. Quy tắc mới áp dụng cho **mọi world pickup/item có thể nhặt, gồm tiền và các vật phẩm khác**: khi item ở trong phạm vi nhặt của Player, Player **nhấn phím tương tác** để nhặt, **không cần ngắm chính xác**. **Vật XP là ngoại lệ**, tự hút theo Q281–Q299 và cộng khi chạm; không dùng phím nhặt, không làm tiền hay item thường tự hút. Giữ luật sức chứa Inventory và pickup một phần chồng ở §§56–59, giữ Q312/Q318 về tiền và HUD Q310. **[CHƯA CHỐT]** Phím cụ thể, trị số phạm vi nhặt, trường hợp nhiều vật cùng phạm vi, UI nhắc tương tác và các loại tương tác không phải nhặt world pickup. **[TRẠNG THÁI]** Quyết định GDD, chưa triển khai/kiểm thử Unity, không sửa `main`. GDD Q319 đã cập nhật trên `ai-context` (commit `77a48235710970c095da5d2da6566d13c096feef`). Mã câu mới tiếp theo **Q320**.

## MB. Q320 — Mỗi lần nhấn phím chỉ nhặt một world pickup gần nhất (04/11/2026)

**[ĐÃ CHỐT — Q320 A]** Người dùng xác nhận “GDD — Q320 — Nhặt nhiều vật phẩm trong cùng phạm vi: A. Mỗi lần nhấn chỉ nhặt một vật gần nhất”. Khi nhiều **world pickup/item có thể nhặt** cùng nằm trong phạm vi nhặt đã chốt Q319, **mỗi lần Player nhấn phím tương tác chỉ chọn và nhặt một world pickup gần Player nhất**, không yêu cầu ngắm chính xác; không nhặt đồng loạt toàn bộ vật phẩm và không tự suy ra hành vi giữ phím nhặt liên tục. **XP là ngoại lệ**, không thuộc tập pickup xét khoảng cách vì tự hút theo Q281–Q299. Một world pickup có thể chứa nhiều đơn vị item: giữ quy tắc nhặt phần Inventory chứa được, giữ phần còn lại trên đất theo §§56–59; Q318 về một vật tiền chứa toàn bộ khoản thưởng vẫn giữ nguyên. **[CHƯA CHỐT]** Phím/bán kính nhặt cụ thể, hai vật cùng khoảng cách, nếu vật gần nhất không thể nhặt vì Inventory đầy, UI làm nổi bật vật ưu tiên. **[TRẠNG THÁI]** Quyết định GDD, chưa có code/compile/test Unity, không sửa `main`. GDD Q320 trên `ai-context` commit `a6e62cf5c68f0cb1cf6d2ec5797453b3cdec050f`; mã câu GDD tiếp theo **Q321**.

## MC. Q321 — Inventory đầy: chỉ xét vật gần nhất, không chuyển sang vật khác (04/11/2026)

**[ĐÃ CHỐT — Q321 B]** Người dùng chọn “GDD — Q321 — Khi vật gần nhất không thể nhặt vì Inventory đầy: B. Chỉ xét vật gần nhất, thông báo Inventory đầy”. Kế thừa Q319–Q320: mỗi lần nhấn phím tương tác chỉ xét **world pickup gần Player nhất** trong phạm vi nhặt, không cần ngắm. Khi vật đó **không thể nhặt vì Inventory đầy**, game **hiển thị thông báo Inventory đầy**, không nhặt vật đó và **không tự chuyển** sang vật xa hơn dù vật xa hơn có thể nhặt được. Các quy tắc nhặt một phần stack khi còn chỗ (§§56–59) vẫn có hiệu lực; XP vẫn tự hút và tiền khi nhặt cộng số dư, không quy đổi thành ô Inventory. **[CHƯA CHỐT]** Phím/bán kính nhặt cụ thể, xử lý hai vật ngang khoảng cách và hình thức/thời lượng thông báo. **[TRẠNG THÁI]** Chỉ chốt GDD, chưa code/compile/test Unity, không sửa `main`. Xem GDD mục Q321 và Phụ lục B; mã câu GDD tiếp theo **Q322**.

## MD. Q322 — Nhặt vật phẩm bằng F và mong muốn đổi gán phím trong Settings (04/11/2026)

**[ĐÃ CHỐT — Q322 B]** Người dùng chọn “GDD — Q322 — Phím tương tác mặc định để nhặt vật phẩm: B. Phím F” và ghi chú nguyên văn: “nếu có thể thì thêm phần chỉnh gán phím trong setting”. **Phím F là mặc định cho hành động nhặt world pickup trên PC**, theo Q319–Q321 (trong phạm vi, không cần ngắm, mỗi lần nhấn chỉ xét vật gần nhất, thông báo khi vật đó không thể nhặt vì Inventory đầy; XP không cần phím nhặt). **[ĐÃ GHI NHẬN — NGUYỆN VỌNG CÓ ĐIỀU KIỆN]** Ưu tiên có mục **đổi gán phím trong Settings nếu khả thi**. Chưa xác định phạm vi thao tác được đổi phím, xử lý trùng phím, cấu hình lưu và nút khôi phục mặc định; không coi menu Settings/remapping đã triển khai hoặc là cam kết V1 vô điều kiện. Không tự gán F cho mọi tương tác không phải nhặt hay thay đổi phím những hệ hiện có. **[TRẠNG THÁI]** Quyết định GDD, chưa code/compile/test Unity; không sửa `main`. GDD Q322 + Phụ lục B đã ghi nhận trên `ai-context` (commit `7e17b4816aa16ec0b4ef74ca02990df37f2a3e61`); mã câu GDD tiếp theo **Q323**.

## ME. Q323 — Settings cho phép gán lại toàn bộ phím gameplay trên PC (04/11/2026)

**[ĐÃ CHỐT — Q323 A]** Người dùng xác nhận “GDD — Q323 — Phạm vi cho phép đổi phím trong Settings: A. Tất cả phím điều khiển gameplay trên PC”. **Phạm vi thiết kế đã chốt**: menu Settings của bản PC cần cho phép Player đổi lại **tất cả phím điều khiển gameplay**, không chỉ phím nhặt F hoặc nhóm chức năng; không tự tạo hành động gameplay chưa tồn tại. Phím nhặt mặc định **F** giữ theo Q322; Q319–Q321 (nhặt một world pickup gần nhất, thông báo nếu Inventory đầy) và XP tự hút không thay đổi. **[CHƯA CHỐT]** Chính sách khi gán trùng phím, lưu thiết lập, khôi phục mặc định, có hỗ trợ remap nút chuột/gamepad ngoài bàn phím hay không, và chi tiết giao diện. **[TRẠNG THÁI]** Mới chốt thiết kế GDD, chưa có xác nhận code/compile/test Unity, không chỉnh `main`. GDD Q323 cùng Phụ lục B cập nhật trên `ai-context`, commit `5ed17b43b899771a0d44cef28ca2a01a53cd441f`. Câu GDD mới kế tiếp **Q324**.

## MF. Q324 — Chặn gán trùng phím trong Settings và yêu cầu chọn lại (04/11/2026)

**[ĐÃ CHỐT — Q324 A]** Người dùng xác nhận “GDD — Q324 — Xử lý khi gán trùng phím trong Settings: A. Không cho phép trùng phím, cảnh báo và yêu cầu chọn phím khác”. Khi Player chọn gán một phím cho hành động gameplay đã có phím đó được gán cho hành động khác, **không chấp nhận gán trùng**, **hiển thị cảnh báo** và **yêu cầu chọn phím khác**. Không tự hoán đổi hai phím; lần gán bị từ chối giữ các gán phím hợp lệ cũ. Giữ Q322 **F là phím nhặt mặc định** và Q323 **toàn bộ phím gameplay PC có thể gán lại trong Settings**; không tự sửa logic nhặt hay các phím hiện có. **[CHƯA CHỐT]** Lưu tùy chỉnh phím, khôi phục mặc định, tổ hợp phím, trường hợp nhiều binding/ngữ cảnh riêng, phạm vi chuột/gamepad, thiết kế cảnh báo cụ thể. **[TRẠNG THÁI]** Chỉ GDD, chưa code/compile/test Unity, không ghi `main`. Nguồn chính thức: GDD Q324 + Phụ lục B tại `ai-context`, commit `9e0649a66658d2e6e01e16eed278ae7d4ed32c9f`. Mã câu GDD tiếp theo **Q325**.

## MG. Q325 — Lưu gán phím trên thiết bị, dùng chung mọi World (04/11/2026)

**[ĐÃ CHỐT — Q325 A]** Người dùng chọn “GDD — Q325 — Phạm vi lưu cấu hình gán lại phím: A. Lưu trên thiết bị, áp dụng cho mọi World và giữ sau khi mở lại game”. Cấu hình gán lại phím trong Settings **lưu cục bộ trên thiết bị**, có hiệu lực **cho tất cả World** và **tồn tại sau khi thoát/mở lại game**; không lưu riêng theo World Save. Giữ Q322 phím nhặt F mặc định, Q323 cho phép remap mọi phím gameplay PC và Q324 không cho trùng phím. **[CHƯA CHỐT]** Nút khôi phục phím mặc định và các chi tiết triển khai lưu trên thiết bị; không mặc định đồng bộ giữa thiết bị. **[TRẠNG THÁI]** Quyết định GDD, chưa có code/compile/test Unity, không sửa `main`. Mã câu mới tiếp theo **Q326**.

## MH. Q326 — Nút khôi phục toàn bộ phím điều khiển mặc định (04/11/2026)

**[ĐÃ CHỐT — Q326 A]** Người dùng xác nhận: “GDD — Q326 — Khôi phục phím điều khiển mặc định: A. Có nút khôi phục tất cả phím về mặc định”. Menu Settings của bản PC **có nút khôi phục toàn bộ gán phím gameplay về mặc định**, không chỉ khôi phục phím nhặt. Theo Q322, phím nhặt mặc định là **F**; những phím khác theo bộ phím mặc định của game, không tự bổ sung phím mới. Giữ Q323 toàn bộ phím gameplay PC có thể gán lại, Q324 không chấp nhận gán trùng và Q325 cấu hình lưu cục bộ **trên thiết bị**, dùng chung mọi World, giữ qua các lần mở lại game. Khôi phục phím không thay đổi World Save. **[CHƯA CHỐT]** Có cần xác nhận trước khi khôi phục hay không, có hoàn tác hay không, và hiển thị kết quả. **[TRẠNG THÁI]** Chốt GDD; chưa code/compile/test Unity, không sửa `main`. GDD Q325 tồn đọng đã đồng bộ cùng Q326 trong commit `6099fe4fe2cbec7b2ccb92cb898dbe31c6e7142a`; sổ câu hỏi GDD hiện đến Q326, câu tiếp theo **Q327**.

## MI. Q327 — Settings chỉ cho gán lại phím bàn phím, nút chuột giữ mặc định (04/11/2026)

**[ĐÃ CHỐT — Q327 B]** Người dùng xác nhận “GDD — Q327 — Cho phép thay đổi nút chuột trong Settings: B. Chỉ đổi phím bàn phím, nút chuột giữ mặc định”. **Phạm vi gán lại trong Settings là tất cả phím bàn phím dùng cho gameplay PC**, làm rõ Q323 A; **không cho phép remap nút chuột**, các nút chuột gameplay vẫn giữ gán mặc định. Không suy ra bỏ hỗ trợ sử dụng chuột hay thay đổi thao tác bắn/đánh có sẵn. Giữ Q322 phím nhặt mặc định F, Q324 cấm trùng phím bàn phím, Q325 cấu hình được lưu trên thiết bị và dùng chung mọi World, Q326 có nút khôi phục tất cả phím bàn phím về mặc định (không thay nút chuột). **[CHƯA CHỐT]** Phạm vi hỗ trợ/đổi phím cho gamepad hoặc thiết bị nhập khác và UI chi tiết. **[TRẠNG THÁI]** Chỉ thiết kế, chưa code/compile/test Unity, không sửa `main`. GDD Q327 và sổ câu đã cập nhật ở `ai-context` commit `f5cfcdeff0a40c2bcca052f36fdfd26d7ca56e6d`; câu GDD mới tiếp theo **Q328**.

## MJ. Q328 — Xác nhận/Hủy trước khi khôi phục toàn bộ phím mặc định (04/11/2026)

**[ĐÃ CHỐT — Q328 A]** Người dùng chọn: “GDD — Q328 — Xác nhận trước khi khôi phục phím mặc định: A. Hiện hộp thoại Xác nhận/Hủy, chỉ khôi phục khi xác nhận”. Khi Player nhấn nút khôi phục phím mặc định theo Q326 trong Settings thì **hiển thị hộp thoại Xác nhận/Hủy**; không tự khôi phục ngay. Chỉ khi Player chọn **Xác nhận** mới khôi phục toàn bộ phím **bàn phím** gameplay về mặc định (gồm F cho nhặt vật phẩm theo Q322), chọn **Hủy** giữ nguyên gán phím hiện tại. Q325 lưu cấu hình cục bộ trên thiết bị dùng chung mọi World; Q327 giữ nguyên nút chuột, không remap. **[CHƯA CHỐT]** Hoàn tác sau xác nhận và giao diện thông báo hoàn thành chi tiết. **[TRẠNG THÁI]** Mới chốt thiết kế, chưa code/compile/test Unity, không sửa `main`. GDD Q328 và sổ câu đến Q328 đã được cập nhật trên `ai-context` commit `b438783875b8e588712fadece4cf59b3de7a4885`. Mã câu hỏi GDD mới tiếp theo **Q329**.

## MK. Q329 — Phạm vi nhặt thuộc Player, không theo từng vật phẩm (04/11/2026)

**[CHỐT MỘT PHẦN — Q329 D + GHI CHÚ]** Người dùng chọn “GDD — Q329 — Cấu hình phạm vi nhặt vật phẩm trong World: D. Khác / Chưa quyết định” với ghi chú nguyên văn: “phạm vi đó là của player chứ không đặt theo từng vật phẩm”. **Đã chốt nguyên tắc:** phạm vi nhặt world pickup/item thường **thuộc Player**, dùng chung để xác định các item có thể nhặt xung quanh Player, **không đặt phạm vi/bán kính riêng theo từng item hoặc loại item**; giữ Q319–Q321 (nhấn tương tác không cần ngắm, một lần xét một vật gần nhất, Inventory đầy không tự nhặt vật xa hơn). XP vẫn dùng phạm vi hút riêng và tự hút, không dùng phạm vi nhặt bằng phím. **[CHƯA CHỐT]** Bán kính cụ thể, khả năng chỉnh bằng Inspector và thay đổi theo gameplay; không suy diễn D thành chọn A hoặc B. **[TRẠNG THÁI]** GDD chốt một phần theo ghi chú, chưa code/compile/test Unity, không thay đổi `main`. GDD Q329 và sổ câu đã cập nhật trên `ai-context` commit `a45861233689ccd3d45089a7f4d9f57aac3f0171`. Mã mới tiếp theo **Q330**.

## ML. Q330 — Bán kính nhặt cơ sở của Player chỉnh Inspector và có thể đổi do gameplay (04/11/2026)

**[ĐÃ CHỐT — Q330 C]** Người dùng xác nhận “GDD — Q330 — Cấu hình bán kính nhặt của Player: C. Bán kính cơ sở chỉnh trong Inspector và có thể thay đổi bằng nâng cấp hoặc hiệu ứng gameplay”. Kế thừa Q329: có **bán kính nhặt cơ sở của Player**, chỉnh được trong **Unity Inspector của Player**, không đặt bán kính riêng cho từng world pickup. Nâng cấp hoặc hiệu ứng gameplay **có thể tác động tới bán kính nhặt thực tế của Player** khi được thiết kế/triển khai; không tự tạo thẻ hay cơ chế nâng cấp chưa chốt. Phạm vi nhặt này dùng cho Q319–Q321, phím F mặc định theo Q322 (có thể đổi trong Settings theo Q323–Q328); XP tự hút bằng phạm vi hút riêng theo Q281–Q299. **[CHƯA CHỐT]** Trị số mặc định, công thức cộng/nhân/phần trăm, nhiều hiệu ứng chồng nhau, giới hạn và thời lượng. **[TRẠNG THÁI]** Chỉ chốt GDD, chưa code/compile/test Unity, không sửa `main`. GDD Q330 và chỉ mục đã cập nhật trên `ai-context` commit `13499636281b42eb4eb6eccb8d80eab0275983c9`, câu GDD mới tiếp theo **Q331**.

## MM. Q331 — Thay đổi bán kính nhặt theo phần trăm bán kính cơ sở của Player (04/11/2026)

**[ĐÃ CHỐT — Q331 B]** Người dùng xác nhận “GDD — Q331 — Cách tính thay đổi bán kính nhặt của Player: B. Tăng hoặc giảm theo phần trăm bán kính cơ sở của Player”. Mức thay đổi do nâng cấp/hiệu ứng gameplay được tính theo **bán kính nhặt cơ sở trên Player chỉnh trong Unity Inspector** (Q330): tăng/giảm X% có đóng góp tương ứng ±(bán kính cơ sở × X/100), **không lấy bán kính đã buff/debuff làm cơ sở**. Chưa xác định cách cộng dồn khi nhiều hiệu ứng đồng thời, mức Min/Max, thời lượng, giá trị mặc định và quy tắc làm tròn; không tự chốt công thức cộng dồn. Giữ Q329 phạm vi nhặt thuộc Player, không theo từng item; XP vẫn có phạm vi hút riêng. **[TRẠNG THÁI]** Chỉ thiết kế, chưa code/compile/test Unity, không chỉnh `main`. GDD Q331 + chỉ mục đã lưu trên `ai-context` commit `7d71df34d361e9c22d090d170c6ca1d0b21337ad`; mã mới tiếp theo **Q332**.

## MN. Q332 — Cộng đại số mọi phần trăm tăng/giảm trên bán kính cơ sở (04/11/2026)

**[ĐÃ CHỐT — Q332 A]** Người dùng xác nhận nguyên văn “GDD — Q332 — Cộng dồn nhiều hiệu ứng thay đổi bán kính nhặt: A. Cộng tất cả phần trăm tăng và trừ phần trăm giảm, tính trên bán kính cơ sở”. Khi nhiều nâng cấp/hiệu ứng cùng tác động đến bán kính nhặt của Player, hệ thống **cộng mọi % tăng, trừ mọi % giảm rồi áp dụng một lần lên bán kính nhặt cơ sở trên Inspector**, theo Q330–Q331; **không nhân tuần tự theo bán kính đã thay đổi**. Công thức tạm tính: `R = R_base × (1 + (Σ%tăng − Σ%giảm)/100)`. Ví dụ chỉ để minh họa (không phải thông số chính thức): R_base = 3 m, +20%, +10%, −5% → R = 3,75 m. Giữ Q329: phạm vi nhặt thuộc Player, không theo item; XP dùng phạm vi hút khác. **[CHƯA CHỐT]** Giới hạn tối thiểu/tối đa, đặc biệt khi tổng % giảm từ 100% trở lên, làm tròn và thời lượng hiệu ứng. **[TRẠNG THÁI]** Mới chốt thiết kế GDD, chưa code/compile/test Unity, không sửa `main`. GDD Q332 và chỉ mục đã lưu `ai-context` commit `b71890230ff273eb798a290a5493baf8089f5fc1`. Câu GDD mới tiếp theo **Q333**.

## MO. Q333 — Bán kính nhặt tối thiểu cố định chỉnh Inspector (04/11/2026)

**[ĐÃ CHỐT — Q333 B]** Người dùng xác nhận: “GDD — Q333 — Giới hạn bán kính nhặt tối thiểu của Player: B. Bán kính tối thiểu cố định chỉnh Inspector”. Player có **một giới hạn bán kính nhặt tối thiểu cố định**, cấu hình được trong Unity Inspector. Bán kính hiệu lực sau khi cộng tất cả phần trăm tăng và trừ phần trăm giảm trên bán kính cơ sở theo Q330–Q332 không thể thấp hơn giới hạn này, ngay cả khi hiệu ứng giảm tổng cộng từ 100% trở lên. Công thức: `R_hiệu_lực = max(R_tối_thiểu, R_cơ_sở × (1 + (Σ%tăng − Σ%giảm)/100))`. Phạm vi nhặt dùng cho item/world pickup của Player theo Q319–Q321 và Q329, không áp dụng lên phạm vi hút XP riêng. **[CHƯA CHỐT]** Trị số mặc định, quy tắc cấu hình Min lớn hơn bán kính cơ sở, giới hạn tối đa, cách làm tròn và thời lượng hiệu ứng. **[TRẠNG THÁI]** Đã cập nhật GDD chính thức trên `ai-context` commit `916afa576dca41a6bf37f93e2f44dfbd62f6ed6a`; chưa code/compile/test Unity, không sửa `main`. Câu hỏi GDD mới tiếp theo **Q334**.

## MP. Q334 — Bán kính nhặt càng lớn, phần tăng thêm càng giảm hiệu quả (04/11/2026)

**[CHỐT ĐỊNH HƯỚNG — Q334 D + GHI CHÚ]** Người dùng chọn “GDD — Q334 — Giới hạn bán kính nhặt tối đa: D. Khác / Chưa quyết định” và ghi chú nguyên văn “sẽ có kiểu càng lớn thì giá trị cộng thêm càng giảm”. **Yêu cầu đã xác nhận:** hiệu quả tăng bán kính nhặt có tính giảm dần theo mức bán kính đã đạt; ở bán kính lớn, phần được cộng thêm từ việc tăng tiếp nhỏ hơn. **Không tự biến phương án D thành một giới hạn tối đa cứng hoặc kết luận chắc chắn không có giới hạn cứng.** Q330–Q333 vẫn giữ bán kính cơ sở của Player chỉnh Inspector, hiệu ứng phần trăm tính trên cơ sở và cộng đại số, giới hạn tối thiểu cố định chỉnh Inspector. **[CHƯA CHỐT]** Hàm giảm dần/điểm bắt đầu giảm, các hệ số Inspector, quy tắc giảm bán kính và mức trần tuyệt đối có hay không; cần xác định cách áp dụng hiệu quả giảm dần mà không tự thay đổi phép cộng phần trăm đã chốt ở Q332. Không ảnh hưởng phạm vi hút XP riêng. **[TRẠNG THÁI]** GDD Q334 và chỉ mục đã cập nhật trên `ai-context` commit `7c611b95938008168675055b4edcb4e39a8d035e`; chỉ thiết kế, chưa code/compile/test Unity và không sửa `main`. Mã câu hỏi GDD mới tiếp theo **Q335**.

## MQ. Q335 — Giảm dần liên tục hiệu quả tăng bán kính nhặt (04/11/2026)

**[ĐÃ CHỐT — Q335 A]** Người dùng xác nhận: “GDD — Q335 — Cách giảm hiệu quả tăng bán kính nhặt: A. Giảm dần liên tục theo đường cong mượt”. Khi bán kính nhặt của Player càng lớn thì hiệu quả của phần tăng thêm càng giảm một cách liên tục và mượt; không dùng các ngưỡng bậc thang hoặc chỉ phụ thuộc số lần đã nâng cấp. Giữ các quyết định Q329–Q333 về bán kính nhặt thuộc Player, công thức cộng phần trăm theo bán kính cơ sở, giới hạn tối thiểu cố định chỉnh Inspector; XP hút trong phạm vi độc lập. **[CHƯA CHỐT]** Phương trình đường cong, hệ số và cách chỉnh trong Inspector, quy tắc kết hợp hiệu ứng tăng/giảm, có giới hạn tối đa hay không. Không tự lựa chọn công thức. **[TRẠNG THÁI]** GDD Q335 đã cập nhật trên `ai-context` commit `fd606c686fcb172027e8eab3c016efd23cff3e90`. Chưa code/compile/test Unity, không sửa `main`. Câu mới tiếp theo **Q336**.

## MR. Q336 — Hệ số Inspector tự tính đường cong giảm hiệu quả tăng bán kính nhặt (04/11/2026)

**[ĐÃ CHỐT — Q336 B]** Người dùng xác nhận nguyên văn: “GDD — Q336 — Cách cấu hình đường cong giảm dần: B. Hệ số giảm dần tự tính đường cong mượt”. Thiết kế sử dụng **một hoặc một vài hệ số chỉnh trong Unity Inspector** để hệ thống tự tính đường cong giảm hiệu quả tăng bán kính nhặt liên tục/mượt theo Q334–Q335; **không yêu cầu chỉnh thủ công các điểm AnimationCurve**. Giữ Q329–Q333: bán kính nhặt thuộc Player, riêng với hút XP; có bán kính cơ sở chỉnh Inspector, các hiệu ứng tăng/giảm theo phần trăm bán kính cơ sở và cộng đại số, bán kính tối thiểu cố định chỉnh Inspector. **[CHƯA CHỐT]** Hàm toán học, số hệ số và giá trị mặc định, giới hạn trên tuyệt đối có hay không, cũng như vị trí áp dụng giảm dần trong công thức khi có buff/debuff. Không tự lựa chọn hàm cụ thể. **[TRẠNG THÁI]** GDD Q336 và chỉ mục đã cập nhật trên `ai-context` commit `324b0055511d6b4f6697c65e6c28cab1ec4250c1`; chỉ thiết kế, chưa code/compile/test Unity, không sửa `main`. Câu GDD mới tiếp theo **Q337**.

## MS. Q337 — Đường cong chỉ giảm hiệu quả phần tăng bán kính nhặt (04/11/2026)

**[ĐÃ CHỐT — Q337 A]** Người dùng chọn “GDD — Q337 — Cách áp dụng đường cong giảm dần: A. Chỉ giảm hiệu quả phần tăng”. Đường cong mượt đã chốt Q334–Q336 chỉ tác động **làm giảm hiệu quả các phần tăng bán kính** khi bán kính nhặt Player ngày càng lớn; **không làm suy giảm hoặc làm yếu tác động của hiệu ứng giảm bán kính**, vốn vẫn được tính theo phần trăm bán kính cơ sở Q331–Q332. Các hiệu ứng vẫn cộng dồn theo quy tắc Q332, không tự chuyển thành nhân lần lượt. Giới hạn tối thiểu cố định chỉnh Inspector theo Q333 vẫn có hiệu lực. Phạm vi nhặt item thuộc Player, không áp dụng lên phạm vi tự hút XP. **[CHƯA CHỐT]** Phương trình giảm dần và các hệ số, cách đặt đường cong trong phép cộng dồn khi có đồng thời nhiều tăng/giảm, có giới hạn tối đa hay không, số cân bằng. **[TRẠNG THÁI]** GDD Q337 và chỉ mục đã cập nhật trên `ai-context` commit `276ce9de61dc493e031061cea543a6477d7d3097`. Chưa code/compile/test Unity và không sửa `main`. Mã câu hỏi GDD mới tiếp theo **Q338**.

## MT. Q338 — Đường cong tăng bán kính nhặt tiến tới giới hạn tối đa (04/11/2026)

**[ĐÃ CHỐT — Q338 B]** Người dùng xác nhận: “GDD — Q338 — Công thức đường cong giảm dần: B. Giảm dần hướng tới một giới hạn tối đa”. Khi bán kính nhặt của Player tăng, hiệu quả phần tăng thêm giảm **liên tục và mượt** khi tiến dần tới một giới hạn tối đa. Khác với các dạng logarithm/căn bậc hai không có giới hạn do riêng hàm. Giữ Q336 dùng một hoặc vài hệ số Unity Inspector để tự tính đường cong, không chỉnh AnimationCurve thủ công. Theo Q337, **chỉ phần tăng** chịu đường cong giảm dần; phần giảm vẫn tính theo phần trăm bán kính cơ sở và cộng dồn theo Q331–Q332. Bán kính nhặt thuộc Player, phạm vi tự hút XP riêng biệt; giới hạn tối thiểu theo Q333 vẫn có hiệu lực. **[CHƯA CHỐT]** Giá trị hoặc cách xác định giới hạn tối đa (trị số cố định, tỷ lệ bán kính cơ sở hay khác), phương trình đường cong, hệ số và giá trị mặc định, quy tắc chạm trần/tiệm cận, trường hợp trần và sàn mâu thuẫn, cách ghép tăng/giảm. **[TRẠNG THÁI]** GDD Q338 và sổ câu hỏi cập nhật trên `ai-context` commit `959ef1dff689e0858f8a28d91b1f095557fd1b00`. Chỉ thiết kế, chưa code/compile/test Unity; không sửa `main`. Câu GDD mới tiếp theo **Q339**.

## MU. Q339 — Giới hạn bán kính nhặt tối đa là giá trị cố định chỉnh Inspector (04/11/2026)

**[ĐÃ CHỐT — Q339 A]** Người dùng xác nhận nguyên văn: “GDD — Q339 — Cách xác định giới hạn bán kính nhặt tối đa: A. Giá trị cố định chỉnh Inspector”. Giới hạn tối đa mà đường cong tăng bán kính nhặt Player tiến tới là **một trị số bán kính tuyệt đối, tính theo Unity unit, chỉnh trực tiếp trong Unity Inspector**; không được tính theo tỷ lệ phần trăm của bán kính nhặt cơ sở, nên thay đổi bán kính cơ sở không tự thay đổi trị số giới hạn tối đa đã cấu hình. Giữ Q329–Q338: phạm vi nhặt thuộc Player và độc lập với hút XP; hiệu ứng % tăng/giảm tính trên bán kính cơ sở và cộng dồn; chỉ phần tăng chịu giảm hiệu quả liên tục/mượt tiến tới trần, phần giảm không chịu đường cong; giới hạn tối thiểu cố định chỉnh Inspector vẫn có hiệu lực. **[CHƯA CHỐT]** Giá trị mặc định của trần, công thức và hệ số đường cong, cơ chế chạm/tiệm cận trần, xử lý khi trần thấp hơn bán kính cơ sở hoặc sàn và cách kết hợp buff/debuff. **[TRẠNG THÁI]** GDD Q339 và sổ câu hỏi đã cập nhật `ai-context` commit `b7e7b0d3045bbd4fed8b2e66132062f6441d0581`. Chỉ thiết kế, chưa code/compile/test Unity, không sửa `main`. Câu GDD mới tiếp theo **Q340**.

## MV. Q340 — Bán kính nhặt thực tế luôn bị giới hạn bởi mức tối đa (04/11/2026)

**[ĐÃ CHỐT — Q340 B]** Người dùng xác nhận: “GDD — Q340 — Xử lý khi giới hạn tối đa thấp hơn bán kính cơ sở: B. Luôn giới hạn bán kính thực tế ở giá trị tối đa”. Bán kính nhặt **hiệu lực** của Player không được vượt giới hạn tối đa cố định chỉnh trong Unity Inspector (Q339), kể cả khi bán kính cơ sở đặt cao hơn mức tối đa; không giữ bán kính cơ sở vượt trần hoặc mặc định xem riêng tình huống này là lỗi bắt buộc sửa. Giữ Q329–Q338: phạm vi nhặt thuộc Player và tách biệt hút XP; các hiệu ứng tăng/giảm theo phần trăm bán kính cơ sở và cộng dồn; phần tăng chịu đường cong giảm hiệu quả mượt hướng tới trần, phần giảm không bị đường cong làm yếu. Giới hạn tối thiểu Q333 vẫn tồn tại. **[CHƯA CHỐT]** Khi cấu hình bán kính tối thiểu lớn hơn tối đa thì hai giới hạn mâu thuẫn: chưa quyết định cảnh báo, tự điều chỉnh hay ưu tiên. Chưa chốt công thức tổng hợp cụ thể, hệ số và trị số mặc định. **[TRẠNG THÁI]** GDD Q340 cập nhật trên `ai-context` commit `4319cfbfc0b65bc15fad6db46cdea6f64089bd79`; chưa code/compile/test Unity, không sửa `main`. Mã câu GDD mới tiếp theo **Q341**.

## MW. Q341 — Tự nâng giới hạn bán kính tối đa bằng tối thiểu nếu mâu thuẫn (04/11/2026)

**[ĐÃ CHỐT — Q341 B]** Người dùng xác nhận nguyên văn: “GDD — Q341 — Xử lý khi bán kính tối thiểu lớn hơn tối đa: B. Tự điều chỉnh giới hạn tối đa bằng tối thiểu”. Khi bán kính nhặt tối thiểu cấu hình trên Player trong Unity Inspector lớn hơn giới hạn bán kính tối đa, **hệ thống tự nâng tối đa lên đúng bằng tối thiểu**, không hạ giá trị tối thiểu và không chỉ yêu cầu chỉnh tay. Với giới hạn sau chuẩn hóa, bán kính nhặt hiệu lực được giới hạn bởi cả hai đầu theo Q333, Q339–Q340. Giữ Q329–Q338: phạm vi nhặt thuộc Player, tách khỏi hút XP; các hiệu ứng tăng/giảm trên bán kính cơ sở được cộng dồn; chỉ phần tăng chịu đường cong giảm hiệu quả mượt hướng tới trần, phần giảm không chịu đường cong. **[CHƯA CHỐT]** Cách và thời điểm ghi thay đổi trở lại vào serialized Inspector, giá trị mặc định và phương trình/hệ số đường cong. **[TRẠNG THÁI]** Đã cập nhật GDD Q341 và chỉ mục trên `ai-context` commit `da0928dc9bd4a8d32bd5c8b14ae7a4563fd299e0`; chưa code/compile/test Unity, không sửa `main`. Câu GDD mới tiếp theo **Q342**.

## MX. Q342 — Đường cong tăng bán kính nhặt tiệm cận giới hạn tối đa (04/11/2026)

**[ĐÃ CHỐT — Q342 A]** Người dùng xác nhận nguyên văn: “GDD — Q342 — Cách đường cong đạt giới hạn tối đa: A. Tiệm cận giới hạn tối đa”. Khi có khoảng tăng và nhận các hiệu ứng tăng bán kính nhặt, **đường cong tăng mượt sẽ tiến ngày càng gần giới hạn tối đa nhưng không tự chạm chính xác giới hạn đó chỉ nhờ nâng cấp**, dù nhiều lần tăng, vì phần tăng thêm giảm hiệu quả liên tục. Q340 vẫn giữ **giới hạn cứng** khi bán kính cơ sở hoặc kết quả tính toán vượt mức tối đa; đây không phải trường hợp đường cong tăng tự đạt trần. Q341 vẫn tự nâng trần bằng sàn khi cấu hình tối thiểu lớn hơn tối đa. Giữ Q329–Q339: phạm vi nhặt thuộc Player, khác hút XP; các hiệu ứng tăng/giảm tính theo phần trăm bán kính cơ sở và cộng đại số, chỉ phần tăng chịu đường cong, phần giảm bình thường, Min/Max chỉnh Inspector. **[CHƯA CHỐT]** Công thức toán học tiệm cận cụ thể, các hệ số và giá trị mặc định, phép kết hợp buff/debuff đồng thời, xử lý sai số và trường hợp biên. **[TRẠNG THÁI]** GDD Q342 và chỉ mục đã cập nhật trên `ai-context` commit `db06bc230569ad7c33746d6c3d3323d2dd5f04aa`; chưa code/compile/test Unity, không sửa `main`. Câu GDD mới tiếp theo **Q343**.

## MY. Q343 — Đã chốt hàm mũ tiệm cận sau khi hỏi lại cùng mã (04/11/2026)

**[CHƯA CHỐT — Q343 D + GHI CHÚ]** Người dùng trả lời nguyên văn: “GDD — Q343 — Chọn dạng hàm tiệm cận: D. Khác / Chưa quyết định. Ghi chú: tôi không biết, lựa chon cái nào phù hợp”. **Không được ghi nhận A là lựa chọn của người dùng.** AI tư vấn **hàm mũ tiệm cận** là phương án kỹ thuật phù hợp để cân bằng ban đầu: tăng mượt, phần tăng ngày càng ít, tiệm cận trần cố định và có thể chỉnh mức giảm bằng hệ số Inspector. Đây **chỉ là đề xuất AI, chưa được duyệt**, công thức chưa chính thức. Giữ toàn bộ Q329–Q342, đặc biệt phần giảm bán kính không chịu đường cong, Q340 luôn giới hạn thực tế, Q341 nâng Max bằng Min khi Min lớn hơn Max và Q342 đường cong tự tiệm cận chứ không chạm trần. **[TRẠNG THÁI]** Đã cập nhật GDD Q343 và chỉ mục trên `ai-context` commit `c033c1574073d224900cea5eaed99fe472c5c43b`. Chưa code/compile/test Unity; không sửa `main`. Nếu hỏi xác nhận chọn dạng hàm, vẫn dùng **Q343**; mã cho câu hỏi thực sự mới là **Q344**.

**[XÁC NHẬN MỚI NHẤT — Q343 A, GHI ĐÈ TRẠNG THÁI D TRƯỚC ĐÓ]** Người dùng đã quyết định chính thức: “GDD — Q343 — Xác nhận dạng hàm tiệm cận: A. Hàm mũ tiệm cận”. Vì vậy các câu “chưa chốt” / “AI đề xuất nhưng chưa duyệt” trong mục Q343 phía trên **chỉ còn là lịch sử**, không còn là trạng thái hiện hành. **Quyết định hiện hành:** hàm mũ tiệm cận để tính hiệu quả tăng bán kính nhặt của Player, theo các Q334–Q342, dùng hệ số chỉnh trong Unity Inspector. Giảm hiệu quả tăng mượt, tiệm cận trần tối đa cố định; không tự chạm trần qua riêng đường cong. Q337: chỉ phần tăng chịu hàm mũ, phần giảm vẫn theo % bán kính cơ sở. Q332: mọi phần trăm cộng dồn theo quy tắc đã chốt. Q333/Q339–Q341: ràng buộc sàn/trần và sửa cấu hình Min > Max vẫn giữ nguyên. **[CHƯA CHỐT]** Phương trình đầy đủ, hệ số và trị số mặc định, thứ tự kết hợp các hiệu ứng khi tăng giảm cùng lúc và các trường hợp biên. **[TRẠNG THÁI]** GDD cùng sổ Q343 đã cập nhật trên `ai-context` commit `5acf8365d933a0393b61388923a37508f9e80208`, chưa code/compile/test Unity, không sửa `main`. Mã câu hỏi mới tiếp theo **Q344**.

## MZ. Q344 — Dừng hỏi chi tiết toán học về đường cong bán kính nhặt (04/11/2026)

**[D + GHI CHÚ — ƯU TIÊN ĐƠN GIẢN]** Người dùng phản hồi: “GDD — Q344 — Cách điều chỉnh độ mạnh của đường cong: D. Khác / Chưa quyết định. Ghi chú: sao phức tạp vậy 1 cái đường cong tiệm cận cái tối đa thoi hỏi nhiều vl”. Đây là phản hồi rõ về cách làm việc: **không tiếp tục chia cơ chế đường cong bán kính nhặt thành hàng loạt câu hỏi vi mô** về số lượng hệ số, phương trình, tham số và ngoại lệ. Giữ các quyết định đã chốt Q329–Q343, đặc biệt hàm mũ tiệm cận Q343, hệ số cấu hình Inspector theo Q336 và trần bán kính cố định chỉnh Inspector Q339. Việc chọn cấu trúc tính toán cụ thể, số hệ số và giá trị mặc định là chi tiết triển khai/cân bằng Unity; ưu tiên đơn giản và đúng hành vi gameplay, không cần bắt người dùng duyệt từng chi tiết. **Không ghi Q344 là đã chọn A/B/C.** Đánh dấu Q344 D + ghi chú, mục đường cong kết thúc ở mức GDD hiện tại, chỉ quay lại nếu có một lựa chọn gameplay quan trọng thực sự. **[TRẠNG THÁI]** GDD Q344 và chỉ mục đã cập nhật trên `ai-context` commit `2dc213da7504b3bee80ac3bf11c52535f4625cb0`; chưa code/compile/test Unity, không sửa `main`. Nếu sau này có câu hỏi GDD mới thực sự thì dùng **Q345**, nhưng **không tự động hỏi tiếp ngay về đường cong**.

## NA. Q345 — Không nhặt vật phẩm nếu Inventory không còn sức chứa (04/11/2026)

**[ĐÃ CHỐT — Q345 A]** Người dùng xác nhận nguyên văn: “GDD — Q345 — Xử lý khi túi đồ Player đầy: A. Không nhặt, giữ vật phẩm trong World và thông báo túi đồ đầy”. Nếu Player tương tác với item thông thường mà Inventory **không chứa được bất kỳ đơn vị nào** của item đó, không nhặt item; vật phẩm và số lượng vẫn nằm nguyên trong World; hiển thị thông báo “Túi đồ đầy”. Không tự mở Inventory hay bỏ qua vật gần nhất để nhặt vật xa hơn. **[GIỮ QUY TẮC ĐÃ CHỐT]** Theo §§56–59 và Q319–Q321, khi còn đủ chỗ để chứa **một phần stack**, tự nhận phần chứa được và giữ phần dư trên đất; Q345 chỉ giải quyết trường hợp không thể nhận được item. XP hút riêng; tiền cộng vào số dư không cần slot Inventory. **[CHƯA CHỐT]** Cách hiển thị/thời lượng của UI thông báo và các tiểu tiết kỹ thuật. **[TRẠNG THÁI]** GDD Q345 và chỉ mục đã cập nhật trên `ai-context` commit `6f5617f38a09bc306b9fca88ea89017d7f205f9a`; chưa code/compile/test Unity, không sửa `main`. Mã câu hỏi GDD mới tiếp theo **Q346**. **[QUY TẮC LÀM VIỆC]** Sau mỗi câu trả lời cần tiếp tục hỏi một câu GDD gameplay quan trọng kế tiếp, không dừng chỉ vì vừa kết thúc một nhóm chủ đề.

## NB. Q346 — Mở rộng số ô Inventory bằng nâng cấp (04/11/2026)

**[ĐÃ CHỐT — Q346 B]** Người dùng xác nhận nguyên văn: “GDD — Q346 — Mở rộng túi đồ trong quá trình chơi: B. Mở rộng bằng nâng cấp”. Trong World, Player có thể **mở rộng số slot chứa vật phẩm trong Inventory thông qua nâng cấp**; không phải số slot cố định suốt cuộc chơi và không mặc định phải chế tạo/trang bị túi lớn hơn. **[GIỮ QUY TẮC]** Max Stack chung 25 cho item thông thường, Max Stack 1 cho công cụ/vũ khí theo §§58–59 không tự thay đổi khi tăng số ô; nếu chỉ còn chỗ chứa một phần stack thì nhận phần có thể chứa, còn lại trên đất (§57/Q319–Q321), nếu không thể chứa đơn vị nào thì không nhặt và hiển thị “Túi đồ đầy” (Q345). **[CHƯA CHỐT]** Nguồn nâng cấp tăng ô Inventory (hệ thống thẻ lên level hiện có hay cơ chế khác), số ô mỗi lần nâng cấp, giới hạn số ô, số ô ban đầu và bố cục UI. **[TRẠNG THÁI]** GDD Q346 và chỉ mục cập nhật trên `ai-context` commit `c3c37719f249dd647fbb6e0c694824cd51147cfd`; chưa code/compile/test Unity, không sửa `main`. Câu GDD mới tiếp theo **Q347**.


## NC. Q347 — Mở rộng Inventory qua thẻ nâng cấp +1/+2/+3/+4 ô (04/11/2026)

**[ĐÃ CHỐT — A + GHI CHÚ]** Người dùng trả lời: “GDD — Q347 — Nguồn nâng cấp mở rộng Inventory: A. Qua hệ thống thẻ nâng cấp”; ghi chú: “thẻ sẽ có dạng +1 ô đồ, 2/3/4 tuỳ theo loại thẻ”. Thẻ nâng cấp thuộc hệ thẻ lựa chọn đã chốt có các mức **+1, +2, +3, +4 slot Inventory**, tùy loại thẻ; khi chọn, Player được cộng số slot tương ứng. Không chuyển thành vật phẩm nâng cấp riêng nhặt là tăng slot; không thay đổi Max Stack (25 với item thông thường, 1 với vũ khí/công cụ). **[CHƯA CHỐT]** Số ô khởi đầu, số ô tối đa, phân bố loại thẻ theo bậc hiếm hoặc xác suất, các cấp thẻ. **[TRẠNG THÁI]** GDD đã xác nhận, chưa triển khai/test Unity, không sửa main. Câu hỏi kế tiếp **Q348**.


## ND. Q348 — Inventory có số ô tối đa chỉnh Inspector, đạt trần thì ẩn thẻ tăng ô (04/11/2026)

**[ĐÃ CHỐT — B + GHI CHÚ]** “GDD — Q348 — Giới hạn số ô Inventory: B. Có giới hạn tối đa chỉnh Inspector”; ghi chú: “khi đạt giới hạn ô đồ thì không ra thẻ nâng slot nữa”. Inventory của Player có giới hạn số slot tối đa chỉnh trong Unity Inspector. Khi Player đạt trần, các thẻ nâng slot +1/+2/+3/+4 (Q347) bị loại khỏi pool thẻ nâng cấp; không xuất hiện nữa. **[CHƯA CHỐT]** Số ô ban đầu, giới hạn mặc định, xử lý một thẻ cộng nhiều ô khi chỉ còn ít ô tới trần. Các quyết định Q345–Q347 và Stack giữ nguyên. **[TRẠNG THÁI]** Chỉ GDD; chưa code/test Unity, không sửa main. Mã tiếp theo Q349.


## NE. Q349 — Thẻ tăng ô vượt giới hạn bị loại khỏi pool lựa chọn (04/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận: “GDD — Q349 — Xử lý thẻ nâng cấp vượt giới hạn ô Inventory: B. Thẻ vượt số ô còn thiếu không được xuất hiện”. Trước khi sinh ba thẻ lựa chọn từ hệ nâng cấp hiện hữu, loại mọi thẻ tăng ô Inventory có mức +slot lớn hơn số ô còn thiếu đến giới hạn tối đa đã đặt tại Inspector (Q348). Ví dụ 19/20: chỉ +1 hợp lệ; +2/+3/+4 không xuất hiện; đạt trần: mọi thẻ tăng ô đều không xuất hiện. Không tự cắt phần dư, không cho vượt trần. **[CHƯA CHỐT]** Số ô ban đầu, giới hạn mặc định và tỷ lệ/độ hiếm từng thẻ. **[TRẠNG THÁI]** Chỉ GDD; chưa code/test Unity, không sửa main. Mã mới tiếp theo **Q350**.


## NF. Q350 — Số ô Inventory ban đầu chỉnh Unity Inspector (04/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận: “GDD — Q350 — Số ô Inventory ban đầu: B. Số ô ban đầu chỉnh được trong Inspector”. Mỗi World mới, Player có số ô Inventory ban đầu bằng giá trị cấu hình Inspector, không mặc định cố định 10 ô hoặc phụ thuộc độ khó. Trị số cụ thể chưa chốt; đây là thông số cân bằng dành cho triển khai/test Unity. Giữ các quy tắc Q346–Q349: thẻ +1/+2/+3/+4, trần slot cấu hình Inspector; loại thẻ khi cộng sẽ vượt số ô còn thiếu. **[TRẠNG THÁI]** Chỉ GDD; chưa code/compile/test Unity, không chỉnh main. Câu hỏi GDD mới tiếp theo **Q351**.


## NG. Q351 — Hai cách sắp xếp Inventory (04/11/2026)

**[ĐÃ CHỐT — C]** Player có thể kéo thả để đổi vị trí vật phẩm thủ công và nhấn nút để tự sắp xếp Inventory. Chưa code/test Unity.

## NH. Q352 — Gom Stack khi tự sắp xếp Inventory (04/11/2026)

**[ĐÃ CHỐT — A]** Khi nhấn nút tự sắp xếp, các Stack cùng loại được gom đến Max Stack và Inventory được sắp xếp lại. Ví dụ Stack gỗ 10 và 12 thành Stack 22 nếu Max Stack là 25. Giữ Max Stack đã chốt, không làm thay đổi tổng số item và vẫn hỗ trợ kéo thả thủ công. Thứ tự ưu tiên sắp xếp chưa chốt. Chưa code/test Unity, không sửa main. Câu mới tiếp theo **Q353**.


## NI. Q353 — Inventory Sort (04/11/2026)

**ĐÃ CHỐT C:** Cho phép chọn nhiều kiểu sắp xếp Inventory (theo nhóm, tên hoặc số lượng là ví dụ), kết hợp tự gom Stack theo Q352. Chi tiết UI và kiểu mặc định chưa chốt. Chưa code/test Unity. Q354 tiếp theo.


## NJ. Q354 — Chia Stack tương tự Minecraft (04/11/2026)

**[ĐÃ CHỐT ĐỊNH HƯỚNG — D + GHI CHÚ]** Người dùng ghi: “GDD — Q354 — Chia Stack vật phẩm trong Inventory: D. Khác / Chưa quyết định. Ghi chú: cơ chế tương tự game minecraft”. Ưu tiên ghi chú: chia và quản lý Stack bằng thao tác chuột theo phong cách Minecraft PC; có thể nhấc toàn Stack bằng chuột trái, nhấc nửa bằng chuột phải, đặt từng item bằng chuột phải khi đang cầm Stack và kéo phân phối qua các ô. Đây là tham chiếu thao tác cơ bản, không tự áp toàn bộ phím tắt/hotbar/chế độ Creative của Minecraft. Bảo toàn số item, giới hạn Max Stack và slot, kết hợp kéo thả Q351. Chưa code/test Unity, không sửa main. Câu kế tiếp **Q355**.


## NK. Q355 — World tiếp tục chạy khi mở Inventory (04/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận: “GDD — Q355 — Trạng thái World khi mở Inventory: B. World tiếp tục hoạt động bình thường”. Mở giao diện Inventory không Pause World. Thời gian và gameplay tiếp tục; Zimbo vẫn di chuyển và có thể tấn công bình thường, Player không được bảo vệ chỉ vì Inventory đang mở. Chưa quyết Player có thể di chuyển/bắn khi thao tác Inventory và cách focus input. Chưa code/test Unity, không thay đổi main. Câu mới tiếp theo **Q356**.


## NL. Q356 — Điều khiển khi mở Inventory (04/11/2026)

**[ĐÃ CHỐT — B]** Người dùng chốt: “GDD — Q356 — Điều khiển Player khi mở Inventory: B. Vẫn di chuyển bằng WASD, không tấn công”. Inventory mở: Player được đi WASD, không được bắn/đánh; chuột phục vụ Inventory. World vẫn chạy và Zimbo vẫn hoạt động theo Q355. Chưa code/test Unity, không sửa main. Câu tiếp theo Q357.


## NM. Q357 — Thả vật phẩm ra World bằng kéo thả hoặc phím (04/11/2026)

**[ĐÃ CHỐT — C]** Người dùng xác nhận: “GDD — Q357 — Thả vật phẩm từ Inventory ra World: C. Cả kéo ra ngoài và phím thả đồ”. Player có thể thả vật phẩm từ Inventory xuống World bằng kéo vật phẩm ra ngoài giao diện hoặc dùng phím thả đồ. Phím thả đồ gameplay có thể gán lại theo luật Settings Q323–Q327; không tự chốt phím mặc định. Số lượng thả mỗi thao tác và vị trí xuất hiện chưa chốt. Giữ Q354–Q356 về Stack, World không Pause, WASD được phép và không tấn công lúc mở Inventory. **[TRẠNG THÁI]** GDD, chưa code/test Unity, không sửa main. Câu mới tiếp theo **Q358**.


## NN. Q358 — Thả một item hoặc cả Stack (04/11/2026)

**[ĐÃ CHỐT — C]** User chọn thả một vật phẩm hoặc toàn bộ Stack bằng các thao tác khác nhau tương tự Minecraft. Cả hai cách thả của Q357 đều được giữ. Chưa code/test Unity.

## NO. Q359 — Vật phẩm thả tại chân Player (04/11/2026)

**[ĐÃ CHỐT — A]** User chọn “GDD — Q359 — Vị trí vật phẩm khi thả ra World: A. Tại chân Player”. Vật phẩm được thả từ Inventory xuất hiện tại chân Player. Áp dụng cho cả thả từng item lẫn cả Stack (Q358); tuân thủ vị trí spawn hợp lệ trong World. Không tự cho vật phẩm xuất hiện phía trước hoặc theo vị trí con trỏ chuột. Chưa code/test Unity; không thay đổi main. Q360 tiếp theo.


## NP. Q360 — Vật phẩm thả ra dùng quy tắc tồn tại chung (04/11/2026)

**[ĐÃ CHỐT NGUYÊN TẮC — D + GHI CHÚ]** User: “GDD — Q360 — Thời gian tồn tại của vật phẩm thả ra World: D. Khác / Chưa quyết định. Ghi chú: giống như các vật phẩm khác”. Vật phẩm thả khỏi Inventory (Q357–Q359) **dùng cùng vòng đời với các world pickup/vật phẩm thông thường tương ứng**, không tạo tuổi thọ hoặc thời gian tự biến mất riêng theo nguồn thả. Không áp 60 giây của vật tiền Q316 hay quy tắc XP Q284 làm mặc định chung; thông số/thời hạn chung nếu chưa chốt thì để mở và thống nhất ở giai đoạn thiết kế/triển khai. Không sửa gameplay, chưa có test Unity. Câu tiếp theo **Q361**.


## NQ. Q361 — Tự gộp world pickup cùng loại khi ở gần (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận “GDD — Q361 — Gộp vật phẩm cùng loại trên mặt đất: A. Tự động gộp vật phẩm cùng loại ở gần, không vượt Max Stack”. Vật phẩm cùng loại ở gần nhau trong World tự gộp thành những chồng không vượt Max Stack tương ứng; nếu tổng lớn hơn trần thì giữ nhiều chồng, không mất/thêm item. Áp dụng với vật phẩm do Player thả Q357–Q360 và pickup hợp lệ khác; không nhập nhằng tiền/XP có hệ riêng. Cự ly/thuật toán gộp chưa quyết, có thể chỉnh/thiết kế khi code. Chưa code/test Unity, không thay đổi `main`. **Q362 tiếp theo.**


## NR. Q362 — Hotbar chỉ dành cho vũ khí và công cụ (04/11/2026)

**[ĐÃ CHỐT PHẠM VI — D + GHI CHÚ]** Người dùng: “GDD — Q362 — Thanh Hotbar của Player: D. Khác / Chưa quyết định. Ghi chú: hotbar chỉ là các vũ khí và công cụ”. Hotbar chỉ có **vũ khí và công cụ**, không phải thanh sử dụng nhanh toàn bộ đồ trong Inventory. Mối quan hệ ô Hotbar/Inventory được xác nhận riêng ở Q363. Chưa có code/test Unity mới.

## NS. Q363 — Hotbar có ô trang bị riêng (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng chọn: “GDD — Q363 — Mối quan hệ giữa Hotbar và Inventory: A. Hotbar có ô trang bị riêng; kéo từ Inventory để trang bị”. Hotbar chứa **các ô trang bị riêng**, vũ khí/công cụ được **kéo từ Inventory vào Hotbar để trang bị**; không cho các loại item thông thường vào đây theo Q362. Chưa chốt số ô, thao tác tháo/trả đồ, phím lựa chọn ô và các tình huống chỗ chứa; không tự cho phép nhân bản item khi chuyển ô. Chỉ GDD, chưa triển khai/test Unity, không chỉnh `main`. Câu tiếp theo **Q364**.


## NT. Q364 — Bố trí bốn ô Hotbar (04/11/2026)

**ĐÃ CHỐT — A + ghi chú:** Hotbar cố định 4 ô gồm **2 ô súng, 1 ô vũ khí cận chiến, 1 ô vật phẩm sử dụng** (ví dụ thức ăn hoặc đồ hồi máu). Đây là đính chính mới nhất cho Q362–Q363: ô thứ tư được phép chứa vật phẩm tiêu hao, dù các mô tả cũ chỉ nhắc vũ khí/công cụ. Tiếp tục giữ Q363: ô trang bị riêng và kéo từ Inventory vào Hotbar. Chưa quyết thao tác dùng vật phẩm, bố trí công cụ không phải vũ khí; chưa code/test Unity. Câu tiếp theo Q365.
 

## NU. Q365 — Ô 3 dùng chung cận chiến và công cụ (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng: “GDD — Q365 — Vị trí trang bị công cụ: A. Dùng chung ô số 3 với vũ khí cận chiến”. Ô **Hotbar 3** được sử dụng để trang bị **vũ khí cận chiến hoặc công cụ**, thay thế thông qua Inventory theo Q363. Giữ bố cục Q364: ô 1–2 súng, ô 3 cận chiến/công cụ, ô 4 vật phẩm sử dụng (thức ăn/đồ hồi máu). Đây là quyết định GDD, chưa triển khai hay kiểm thử Unity, không đổi `main`. Tiếp theo **Q366**.


## NV. Q366 — Chọn ô 4 bằng phím 4, dùng vật phẩm bằng chuột trái (04/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận: “GDD — Q366 — Cách sử dụng vật phẩm ở ô Hotbar số 4: B. Nhấn phím 4 chọn ô rồi chuột trái sử dụng”. Phím **4** chỉ chuyển sang ô Hotbar 4, **không sử dụng item ngay**; sau khi đã chọn ô, nhấn **chuột trái** mới dùng vật phẩm phù hợp (thức ăn, nước uống, hồi máu). Giữ Q363–Q365: Hotbar có 4 ô trang bị riêng, ô 1–2 súng, ô 3 cận chiến/công cụ, ô 4 vật phẩm dùng. Chưa chốt tự trả về vũ khí sau khi sử dụng, khi hết item hoặc giữ chuột để dùng liên tục. Mới là thiết kế GDD, chưa code/test Unity, không sửa `main`. Câu tiếp theo **Q367**.


## NW. Q367 — Giữ ô Hotbar số 4 sau sử dụng (04/11/2026)

**ĐÃ CHỐT A:** Sau khi dùng vật phẩm ở ô 4, Player tiếp tục chọn ô 4, không tự trở lại trang bị trước đó. Player chủ động chuyển ô khác, kể cả khi vật phẩm đã hết. Cách nhấn giữ chuột và phản hồi khi ô rỗng chưa chốt. Chưa triển khai/test Unity. Tiếp theo Q368.


## NX. Q368 — Giữ chuột trái để dùng liên tục vật phẩm Hotbar số 4 (04/11/2026)

**[ĐÃ CHỐT — B]** Người dùng chọn “GDD — Q368 — Sử dụng liên tục vật phẩm ở ô Hotbar số 4: B. Giữ chuột tự sử dụng liên tục theo thời gian”. Khi ô 4 được chọn theo Q366, giữ chuột trái sẽ dùng lặp lại vật phẩm hợp lệ với khoảng cách thời gian giữa các lần, không cần click lại. Không tiêu hao vượt số lượng thật, không tự tạo hiệu ứng khi đã hết item. Q367 giữ nguyên: sau khi dùng/hết item, vẫn chọn ô 4. Thời gian giữa các lần sử dụng và tự bổ sung Stack từ Inventory chưa chốt. Chưa code/test Unity, không sửa `main`. Câu tiếp theo **Q369**.


## NY. Q369 — Không tự bổ sung Stack vào Hotbar số 4 (04/11/2026)

**[ĐÃ CHỐT — B]** Người dùng: “GDD — Q369 — Tự bổ sung vật phẩm vào Hotbar: B. Ô 4 trống, Player tự kéo Stack mới”. Khi dùng hết Stack ở ô số 4, ô trống và **không tự lấy Stack cùng loại từ Inventory**; Player tự kéo Stack mới vào. Ô 4 vẫn là ô đang chọn theo Q367, giữ chuột không tiếp tục dùng khi trống theo Q368. Chưa quyết hành vi thay thế đồ khi ô đang có vật phẩm. Chỉ GDD, chưa code/test Unity, không sửa `main`. Tiếp tục **Q370**.


## NZ. Q370 — Hoán đổi Hotbar với ô Inventory nguồn (04/11/2026)

**[ĐÃ CHỐT — A]** User chọn “GDD — Q370 — Thay thế vật phẩm đang có trong Hotbar: A. Hoán đổi với ô Inventory nguồn”. Kéo item từ ô Inventory vào ô Hotbar đã chứa item hợp lệ thì hai item **hoán đổi trực tiếp**: item mới vào Hotbar, item cũ chuyển về **đúng ô Inventory vừa lấy item mới**. Không buộc tháo trước và không tìm ô trống khác; phải giữ dữ liệu/số lượng, không nhân bản hay làm mất vật phẩm. Giữ hạn chế loại ô Q364–Q365. Quy tắc khi cả hai Stack ô 4 là cùng loại chưa chốt. Chỉ GDD, chưa code/test Unity; không sửa `main`. Tiếp theo **Q371**.


## OA. Q371 — Gộp Stack cùng loại vào Hotbar số 4 (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng: “GDD — Q371 — Gộp Stack vật phẩm trong ô Hotbar số 4: A. Tự gộp đến Max Stack, phần dư ở Inventory”. Khi Player chủ động kéo Stack cùng loại từ Inventory vào ô Hotbar 4 đã có Stack, **tự gộp đến Max Stack**, phần dư ở **ô Inventory nguồn**, bảo toàn tổng số lượng. Đây là ngoại lệ cụ thể của Q370 (hoán đổi khi thay thế); không đồng nghĩa tự nạp đồ từ Inventory khi sử dụng hết, vốn bị Q369 loại trừ. Không chỉnh main; mới GDD, chưa code/test Unity. Câu kế tiếp **Q372**.


## OB. Q372 — Cuộn chuột chọn Hotbar và quay vòng (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận “GDD — Q372 — Chuyển đổi ô Hotbar bằng con lăn chuột: A. Cuộn chuột chuyển giữa 4 ô và quay vòng”. Cuộn con lăn chuột chọn lần lượt 4 ô Hotbar, từ ô 4 cuộn tiếp sẽ quay về ô 1 và ngược lại từ ô 1 quay sang ô 4; vẫn có phím số 1–4. Chọn ô không đồng nghĩa sử dụng vật phẩm (Q366), áp dụng cấu trúc Q364–Q365. Chưa quyết hành vi cuộn khi Inventory mở; chưa code/test Unity, không sửa `main`. Tiếp theo **Q373**.


## OC. Q373 — Kéo trang bị từ Hotbar về ô trống Inventory (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q373 — Tháo trang bị khỏi Hotbar: A. Kéo từ Hotbar vào ô trống Inventory”. Tháo đồ bằng cách **kéo từ Hotbar vào ô trống của Inventory**; vật phẩm chuyển sang ô đích, ô Hotbar nguồn trở thành trống, không nhân bản/mất item. Không thiết lập nhấp chuột phải tháo nhanh. Không ảnh hưởng quy tắc hoán đổi Q370 hay gộp Stack cùng loại Q371. Chưa quyết cách tháo khi Inventory hết ô trống, trạng thái chọn Hotbar sau tháo và chuyển giữa Hotbar. Mới là GDD; chưa code/test Unity, không sửa `main`. Tiếp theo **Q374**.


## OD. Q374 — Không tháo Hotbar khi Inventory hết ô trống (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng: “GDD — Q374 — Tháo trang bị khi Inventory đầy: A. Không cho tháo vào Inventory, giữ nguyên trong Hotbar”. Nếu thao tác tháo từ Hotbar về Inventory theo Q373 mà Inventory không có ô trống, **không tháo**: item vẫn ở ô Hotbar, không tự thả World, không xóa hay chuyển sang ô khác. Q370 vẫn cho phép hoán đổi khi kéo item hợp lệ từ Inventory vào Hotbar đã có trang bị; đây không phải thao tác tháo. Chưa chốt trường hợp tháo bằng gộp Stack vào ô Inventory đã có item cùng loại. Chỉ GDD; chưa code/test Unity, không sửa `main`. Tiếp theo **Q375**.


## OE. Q375 — Tự gộp Stack khi tháo từ Hotbar ô 4 vào Inventory (04/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q375 — Gộp Stack khi tháo vật phẩm khỏi Hotbar: A. Tự gộp đến Max Stack, phần dư giữ trong Hotbar”. Khi kéo Stack từ Hotbar ô số 4 vào một ô Inventory đã có cùng loại và còn dung lượng, hệ thống **tự gộp tới Max Stack của vật phẩm**, phần không chứa được **giữ nguyên trong ô Hotbar số 4**; không làm mất hoặc nhân bản vật phẩm. Nếu toàn bộ số lượng chuyển vừa thì Hotbar ô 4 trở thành trống. Đây là thao tác khác Q371 (kéo Inventory → Hotbar), và là ngoại lệ đối với Q373–Q374 về tháo sang ô trống/không tháo khi Inventory đầy. Chỉ chốt thiết kế GDD; chưa có bằng chứng triển khai hoặc test Unity, không thay đổi nhánh `main`. **Câu tiếp theo: Q376.**


## OF. Q376 — Cuộn chuột theo vị trí con trỏ khi mở Inventory (05/11/2026)

**[ĐÃ CHỐT — C]** Người dùng xác nhận “GDD — Q376 — Cuộn chuột khi mở Inventory: C. Tùy vị trí con trỏ chuột”. Khi Inventory mở, con trỏ nằm **trong vùng giao diện Inventory** thì cuộn để cuộn nội dung Inventory (nếu có thể cuộn) và **không chuyển Hotbar**; con trỏ nằm **ngoài vùng Inventory** thì cuộn để chọn Hotbar theo Q372, gồm quay vòng bốn ô. Giữ Q355 (World không Pause) và Q356 (Player WASD được, không tấn công). Q375 đã chốt gộp Stack cùng loại theo chiều Hotbar → Inventory, phần dư giữ trong Hotbar. Đây chỉ là quyết định GDD, chưa có code/test Unity và không thay đổi `main`. **Câu tiếp theo Q377**: hành vi phím số 1–4 khi Inventory đang mở.

## OG. Q377 — Phím số 1–4 vẫn chọn Hotbar khi Inventory mở (05/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q377 — Phím số khi mở Inventory: A. Vẫn dùng phím 1–4 để chuyển ô Hotbar”. Khi đang mở Inventory, Player vẫn dùng phím số 1–4 để chọn đúng ô Hotbar; không bị khóa bởi thao tác giao diện Inventory. Giữ Q355 World không Pause, Q356 Player đi WASD nhưng không tấn công, và Q376 con lăn chuột phân biệt con trỏ trong/ngoài Inventory. Chọn ô không đồng nghĩa kích hoạt dùng item. Chưa code/test Unity, không thay đổi `main`; **câu tiếp theo Q378**.

## OH. Q378 — Đóng Inventory trả Stack đang cầm về ô nguồn (05/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q378 — Đóng Inventory khi đang cầm vật phẩm bằng chuột: A. Tự trả vật phẩm về ô nguồn ban đầu rồi đóng Inventory”. Nếu đang nhấc item hoặc Stack bằng chuột mà chưa đặt xuống, khi đóng Inventory hệ thống **trả phần đang cầm về đúng ô nguồn trước rồi mới đóng**; không tự thả xuống World, không ép người chơi đặt thủ công. Bảo toàn số lượng/trạng thái, kể cả chia Stack theo Q354. Đây là quy tắc thiết kế, chưa có code hoặc test Unity và không thay đổi `main`. **Câu mới tiếp theo Q379.**

## OI. Q379 — Inventory vẫn mở khi Player nhận sát thương (05/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận “GDD — Q379 — Inventory khi Player nhận sát thương: A. Inventory vẫn mở, Player nhận sát thương bình thường”. Khi Player đang mở Inventory và trúng sát thương từ Zimbo, Inventory **không tự đóng**, Player nhận damage bình thường; không Pause World hoặc bảo vệ Player. Giữ Q355–Q356 (World chạy, WASD được, không tấn công) và Q376–Q377 (scroll theo con trỏ, phím số vẫn chọn Hotbar). **Chưa quyết định riêng trạng thái Inventory khi Player chết trong lúc UI mở**. Chỉ GDD; chưa code/test Unity, không thay đổi `main`. **Câu tiếp theo Q380.**

## OJ. Q380 — Tự đóng Inventory khi Player chết (05/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q380 — Inventory khi Player chết: A. Tự đóng Inventory ngay khi Player chết, hiển thị giao diện hồi sinh”. Khi Player chết trong lúc Inventory mở, UI Inventory tự đóng ngay và UI hồi sinh xuất hiện, không giữ Inventory mở dưới giao diện hồi sinh. Q379 vẫn giữ Inventory mở khi mới nhận damage mà chưa chết. Khi còn Stack bám con trỏ, bảo toàn/hoàn về ô nguồn như Q378 trước khi áp dụng xử lý vật phẩm lúc chết đã duyệt. Không thay đổi quy tắc hồi sinh hoặc Reset World; chưa có code/test Unity, không thay đổi `main`. **Câu tiếp theo Q381.**

## OK. Q381 — Giữ ô Hotbar đang chọn sau khi tháo trang bị (05/11/2026)

**[ĐÃ CHỐT — A]** Người dùng chốt: “GDD — Q381 — Tháo vật phẩm đang được chọn khỏi Hotbar: A. Giữ nguyên ô Hotbar đang chọn dù đã trống”. Khi kéo vật phẩm khỏi ô Hotbar hiện được chọn sang Inventory thành công, ô Hotbar vẫn là ô được chọn kể cả khi rỗng; không tự chuyển sang ô khác hoặc ô 1. Tuân thủ Q373–Q375 về tháo và gộp Stack, Q372/Q377 về chuyển ô. Chỉ là GDD, chưa code/test Unity; không thay đổi `main`. **Câu tiếp theo Q382.**


## OL. Q382 — Hoán đổi súng giữa ô Hotbar 1 và 2 (05/11/2026)

**[ĐÃ CHỐT — A]** Player kéo súng từ ô 1 sang ô 2 hoặc ngược lại: nếu cả hai ô có súng, hoán đổi trực tiếp; nếu ô đích trống, chuyển súng sang và làm trống ô nguồn. Không cần đưa súng qua Inventory; không làm mất hoặc nhân bản vật phẩm. Không tự áp dụng sang ô 3/4 vì loại vật phẩm khác nhau. Đây là quyết định GDD, chưa triển khai/kiểm thử Unity, không thay đổi main. Câu kế tiếp **Q383**.

## OM. Q383 — Từ chối vật phẩm sai loại ô Hotbar (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q383 — Kéo vật phẩm vào ô Hotbar không phù hợp: A. Từ chối thao tác, vật phẩm giữ nguyên ở ô nguồn”. Khi kéo item vào ô Hotbar sai loại, không đặt và không tự tìm ô thay thế; item vẫn ở ô nguồn, ô đích không đổi. Hạn chế loại ô theo Q364–Q365: ô 1/2 súng, ô 3 cận chiến hoặc công cụ, ô 4 item sử dụng. Giữ nguyên số lượng/trạng thái, không mất/nhân bản; hoán đổi/gộp chỉ khi hợp lệ. Mới là GDD, chưa code/test Unity, không thay đổi `main`. **Câu tiếp theo Q384.**

## ON. Q384 — Giữ ô Hotbar đang chọn sau hoán đổi súng (06/11/2026)

**[ĐÃ CHỐT — A]** User xác nhận “GDD — Q384 — Ô đang chọn khi hoán đổi hai khẩu súng: A. Giữ nguyên ô đang chọn và sử dụng súng mới trong ô đó”. Sau khi hoán đổi súng giữa Hotbar 1–2 theo Q382, lựa chọn Hotbar gắn với **vị trí ô**, không theo khẩu súng cũ. Ví dụ chọn ô 1 rồi đổi hai khẩu súng: vẫn chọn ô 1, trang bị khẩu súng mới ở ô này. Nếu chuyển súng sang ô trống thì ô đã chọn vẫn được giữ dù trống theo Q381. Không tự mất/nhân bản dữ liệu vũ khí. Khi Inventory mở vẫn không tấn công theo Q356. Đây chỉ là GDD, chưa code/test Unity; không thay đổi `main`. **Câu tiếp theo Q385.**

## OO. Q385 — Kiểm tra chỉ số theo loại item trước khi sử dụng (06/11/2026)

**[ĐÃ CHỐT — A + GHI CHÚ]** Người dùng chọn Q385 A: chỉ số tương ứng đầy thì không sử dụng và không tiêu hao. Ghi chú xác định **mỗi loại item kiểm tra chỉ số riêng**: item hồi máu kiểm tra HP; thức ăn kiểm tra thanh đói; nước uống kiểm tra thanh khát. Không dùng tình trạng HP làm lý do chặn thức ăn/nước uống nếu thanh đói/khát vẫn cần hồi. Hiệu ứng hồi HP phụ của ăn/uống vẫn có trần riêng theo Q128, không làm thay đổi chỉ số được dùng để kiểm tra khả năng ăn/uống. Chỉ GDD; chưa code/test Unity, không sửa `main`. **Câu mới tiếp theo Q386.**

## OP. Q386 — Không dùng vật phẩm Hotbar khi Inventory mở (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận “GDD — Q386 — Sử dụng vật phẩm Hotbar khi Inventory đang mở: A. Không thể sử dụng; chuột trái chỉ thao tác giao diện”. Trong lúc Inventory mở, chuột trái chỉ làm thao tác UI, không dùng vật phẩm ô Hotbar 4 và không tấn công dù con trỏ ở ngoài vùng Inventory. Q377 cho phép phím 1–4 chọn ô, Q376 cho phép cuộn Hotbar ở ngoài vùng Inventory nhưng không kích hoạt item. Giữ Q355–Q356 World chạy/WASD được/không tấn công. Chưa có code/test Unity; không thay đổi `main`. **Câu tiếp theo Q387.**

## OQ. Q387 — Sử dụng bằng nhấp chuột, tiếp tục khi Inventory mở (06/11/2026)

**[ĐÃ CHỐT — D + GHI CHÚ; SỬA Q368]** Người dùng đính chính: “vật phẩm sử dụng dạng click chứ không giữ chuột. khi đã ấn và đang dùng thì mở inventory thì vẫn dùng bình thường”. **Q368 cũ bị thay thế:** Hotbar ô 4 dùng theo từng click chuột trái; giữ nút chuột không tự kích hoạt lặp lại. **Q387:** nếu Player đã click khởi động một lượt dùng item và đang sử dụng, mở Inventory vẫn cho lượt đó tiếp tục bình thường, không hủy hoặc tạm dừng. **Q386 giữ nguyên:** khi Inventory đã mở không khởi động được lượt sử dụng mới bằng chuột trái, chuột chỉ thao tác UI. Không đặt mặc định thời gian sử dụng cho mọi item; băng gạc vẫn sử dụng tức thì theo Q129–Q131. Mới là GDD, chưa triển khai/kiểm thử Unity, không thay đổi `main`. **Câu tiếp theo Q388.**

## OR. Q388 — Ăn uống có thời gian riêng từng vật phẩm (06/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận: “GDD — Q388 — Thời gian sử dụng thức ăn và nước uống: B. Có thời gian sử dụng riêng từng vật phẩm, hoàn tất mới hồi chỉ số”. Mỗi loại thức ăn/nước uống có thời gian sử dụng cấu hình trong Unity Inspector; sau một click khởi động lượt ăn/uống hợp lệ, phải hoàn tất thời gian mới hồi thanh đói/khát tương ứng, không hồi ngay hoặc hồi dần trong lúc dùng. Giữ Q385 kiểm tra thanh đói cho thức ăn, thanh khát cho nước; Q387 dùng bằng click, mở Inventory sau khi bắt đầu không hủy quá trình; Q386 không bắt đầu lượt mới khi Inventory mở. Q128 quy định trần hồi HP phụ của ăn/uống, Q129–Q131 giữ băng gạc tức thì. Chưa quyết di chuyển/tấn công khi đang ăn/uống, ngắt do sát thương hay hành động khác, thời điểm tiêu hao item. Chưa code/test Unity, không sửa `main`. **Câu tiếp theo Q389.**

## OS. Q389 — Giảm tốc độ di chuyển khi ăn/uống (06/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận: “GDD — Q389 — Di chuyển khi đang ăn hoặc uống: B. Vẫn di chuyển nhưng bị giảm tốc độ, chỉnh trong Inspector”. Khi đang ăn/uống trong thời gian sử dụng được định nghĩa riêng theo Q388, Player vẫn di chuyển WASD được nhưng giảm tốc; mức giảm có thể chỉnh ở Unity Inspector. Khi lượt sử dụng kết thúc, hết hạn chế giảm tốc do ăn/uống; các hiệu ứng tốc độ khác không bị xóa. Nếu mở Inventory giữa lượt ăn/uống thì lượt vẫn tiếp tục (Q387), và Player vẫn di chuyển nhưng bị giảm tốc (Q355–Q356). Không tự quyết việc tấn công/ngắt sử dụng. Chỉ GDD, chưa code/test Unity; không thay đổi `main`. **Câu tiếp theo Q390.**

## OT. Q390 — Tấn công hủy lượt ăn/uống đang diễn ra (06/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận “GDD — Q390 — Tấn công khi đang ăn hoặc uống: B. Tấn công sẽ hủy quá trình ăn/uống”. Nếu Player đang ăn/uống có thời gian theo Q388 mà thực hiện thao tác tấn công hợp lệ, lượt ăn/uống bị hủy; không áp hiệu ứng hồi chỉ số vì chưa hoàn tất. Mức giảm tốc do ăn/uống Q389 ngừng khi hủy. Chưa chốt khi hủy có tiêu hao item không (Q391). Click trên Inventory không phải tấn công (Q386) và không hủy lượt ăn/uống đã bắt đầu (Q387). Chỉ quyết định GDD, chưa code/test Unity; không thay đổi `main`. **Câu tiếp theo Q391.**

## OU. Q391 — Không tiêu hao thức ăn/nước uống nếu bị hủy (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q391 — Vật phẩm khi quá trình ăn/uống bị hủy: A. Không tiêu hao, chỉ trừ vật phẩm khi hoàn tất ăn/uống”. Chỉ trừ một item thức ăn/nước uống và hồi chỉ số khi quá trình sử dụng (Q388) **hoàn thành thành công**. Nếu bị hủy giữa chừng do tấn công (Q390) hoặc nguyên nhân được quy định sau, không trừ item, không hồi chỉ số; hiệu ứng giảm tốc do ăn/uống (Q389) kết thúc. Mở Inventory khi đã bắt đầu dùng không tự hủy (Q387), Inventory không cho bắt đầu lượt mới (Q386). Chỉ GDD, chưa triển khai/kiểm thử Unity, không sửa `main`. **Câu tiếp theo Q392.**

## OV. Q392 — Nhận sát thương không ngắt lượt ăn/uống (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q392 — Nhận sát thương khi đang ăn hoặc uống: A. Tiếp tục ăn/uống, không bị gián đoạn”. Khi Player nhận sát thương nhưng vẫn sống trong lúc ăn/uống, lượt dùng item tiếp tục, không hủy/tạm dừng/reset thời gian; HP vẫn giảm theo hệ thống combat. Hoàn tất lượt thì hồi chỉ số và trừ một item theo Q388/Q391. Vẫn giảm tốc theo Q389. Phân biệt Q390: Player chủ động tấn công mới hủy lượt ăn/uống. Không áp dụng khẳng định tiếp tục sử dụng sau khi chết; theo cơ chế chết hiện hành. Chỉ là quyết định GDD, chưa triển khai/test Unity; không sửa `main`. **Câu tiếp theo Q393.**

## OW. Q393 — Chuyển Hotbar hủy ăn/uống (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q393 — Chuyển ô Hotbar khi đang ăn hoặc uống: A. Chuyển ô ngay và hủy quá trình ăn/uống”. Trong lúc đang ăn/uống bằng ô Hotbar 4, chọn ô 1/2/3 qua phím số hoặc cuộn chuột lập tức đổi ô đang chọn và hủy lượt dùng item. Theo Q391 không tiêu hao item hay hồi chỉ số khi hủy; giảm tốc do ăn/uống Q389 ngừng. Áp dụng cả khi Inventory đang mở và vẫn chọn ô được theo Q377, nhưng không thể sử dụng item mới/tấn công khi Inventory mở theo Q386. Q392 chỉ nhận damage thì không hủy. Chỉ GDD, chưa triển khai/kiểm thử Unity; không thay đổi `main`. **Câu tiếp theo Q394.**

## OX. Q394 — Kéo Stack đang ăn/uống sang ô khác (06/11/2026)

**[ĐÃ CHỐT — A]** User xác nhận: “GDD — Q394 — Di chuyển vật phẩm đang ăn/uống trong Inventory: A. Tiếp tục ăn/uống, trừ vật phẩm khi hoàn tất”. Sau khi bắt đầu dùng thức ăn/nước uống từ Hotbar ô 4, nếu mở Inventory rồi kéo Stack đang dùng sang ô khác, quá trình tiếp tục; khi hoàn tất trừ đúng một đơn vị ở Stack đã chuyển, hồi chỉ số đúng loại, không trừ nhầm ô cũ/nhân bản item. Phân biệt Q393: thao tác **đổi ô Hotbar đang chọn** vẫn hủy lượt, không tiêu hao; kéo vị trí Stack **không đồng nghĩa đổi ô đang chọn**. Giữ Q386–Q392. Trường hợp thả Stack đang dùng ra World/chuyển ra khỏi Inventory chưa chốt. Chỉ GDD, chưa code/test Unity, không thay đổi `main`. **Câu tiếp theo Q395.**

## OY. Q395 — Thả Stack đang ăn/uống ra World (06/11/2026)

**[ĐÃ TRẢ LỜI A, SAU ĐÓ ĐƯỢC Q396 ĐÍNH CHÍNH]** Lựa chọn ban đầu: “GDD — Q395 — Thả vật phẩm đang ăn/uống ra World: A. Cho thả và hủy lượt ăn/uống ngay, không tiêu hao thêm”. **Không sử dụng nghĩa hủy ngay tuyệt đối**: ghi chú mới nhất Q396 xác định hủy chỉ khi Player không còn một vật phẩm cùng loại trong túi. Xem GDD Q396 là nguồn quyết định hiện hành.

## OZ. Q396 — Quy tắc tổng quát sử dụng item khi quản lý Inventory (06/11/2026)

**[ĐÃ CHỐT — D + GHI CHÚ; SỬA CÁCH HIỂU Q394–Q395]** Khi đang ăn/uống, Player kéo thả, di chuyển/chia/gộp Stack, sắp xếp hoặc thả item ra World thì lượt dùng vẫn tiếp tục nếu trong túi còn **ít nhất một đơn vị của đúng loại vật phẩm đang dùng**; không bắt buộc ở Stack ban đầu. Khi hoàn tất, trừ đúng một vật phẩm còn trong túi và hồi chỉ số. Nếu không còn vật phẩm cùng loại trong túi, hủy lượt ngay, không hồi chỉ số, không tiêu hao thêm. Giữ Q393: chủ động chuyển ô Hotbar **đang chọn** hủy lượt; Inventory thao tác đơn thuần không tính đổi ô đã chọn. Q386–Q392 vẫn có hiệu lực. **Tránh hỏi liên tiếp các trường hợp vi mô** đã được luật chung bao phủ; chỉ hỏi câu mới thực sự quan trọng. Chỉ GDD, **chưa code/test Unity**, không sửa `main`. **Chưa có Q397.**

## PA. Q397 — Chốt bốn loại Zimbo trong V1 (06/11/2026)

**[ĐÃ CHỐT — A]** User xác nhận: “GDD — Q397 — Các loại Zimbo trong Game V1: A. Cả 4 loại hiện có đều thuộc V1”. Bốn nhóm asset Zombie_Small, Zombie_Big, Zombie_Axe và Shot được đưa vào phạm vi Game V1; bổ sung quyết định Q117: nhiều biến thể hành vi khác nhau, V1 không bắt buộc Boss/Miniboss. Việc có sprite/asset không chứng minh đủ code, prefab, AI và test cho từng loại. Hành vi tấn công cụ thể và cơ chế phân bổ spawn chưa được chốt. **Chỉ GDD, chưa code/test Unity cho cả bốn loại, không sửa `main`. Câu GDD kế tiếp nếu cần: Q398.**

## PB. Q398 — Thứ tự mở loại Zimbo (06/11/2026)

**[ĐÃ CHỐT — B]** Các loại Zimbo mở dần theo số ngày sống sót (bốn loại đã xác nhận tại Q397). Thứ tự và mốc ngày chưa chốt. Xem GDD Q398. Chưa code hoặc test Unity, không sửa `main`.

## PC. Q399 — Hồi sinh giữ tiến trình mở loại Zimbo (06/11/2026)

**[ĐÃ CHỐT — A]** Mở dần các loại Zimbo theo ngày World (Q398). Hồi sinh bằng tiền trong cùng World không reset ngày hoặc các loại đã mở; tạo World mới khởi đầu tiến trình ngày mới. Chưa chốt thứ tự/mốc ngày và tỷ lệ spawn. Xem GDD Q399; cân bằng chỉnh Inspector. Chưa code/test Unity; không đổi `main`.

## PD. Q400 — Giữ các loại Zimbo đã mở trong danh sách Spawn (06/11/2026)

**[ĐÃ CHỐT — A]** User xác nhận: “GDD — Q400 — Các loại Zimbo sau khi mở khóa: A. Tất cả loại đã mở tiếp tục có thể xuất hiện”. Các loại Zimbo đã mở theo ngày World (Q398–Q399) vẫn là ứng viên Spawn khi mở loại mới, không bị thay thế hoặc khóa lại. Không bắt buộc tất cả xuất hiện cùng lúc; tỷ lệ, thứ tự và mốc ngày vẫn chưa chốt, cân bằng chỉnh Inspector. Giữ quy tắc Blood Moon, không mặc định mở loại sớm. Chỉ GDD, chưa code/test Unity; không thay đổi `main`. Câu kế tiếp nếu cần: Q401.


## PE. Q401 — Small từ ngày đầu, ba loại có mốc ngày riêng (06/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận: “GDD — Q401 — Thứ tự mở khóa 4 loại Zimbo: B. Small từ ngày đầu, ba loại còn lại có ngày mở riêng không cố định thứ tự”. Small được phép Spawn từ ngày World 1; Big, Axe, Shot có ngày mở riêng, chỉnh Unity Inspector, không có thứ tự bắt buộc. Theo Q399 hồi sinh trong cùng World không reset, Q400 loại đã mở không mất đi. Chỉ GDD, chưa code/test Unity; không sửa `main`.

## PF. Q402 — Spawn mỗi loại có xác suất riêng, cố định (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q402 — Xác suất Spawn của từng loại Zimbo: A. Xác suất riêng cố định sau mở khóa, chỉnh Inspector”. Small, Big, Axe, Shot có thông số xác suất/trọng số riêng ở Unity Inspector; sau khi mở theo mốc Q401, giá trị cấu hình của loại đó không tự tăng/giảm theo ngày World. Không mở trước loại chưa đủ ngày; không tự gán con số hay công thức chuẩn hóa cụ thể. Các loại đã mở vẫn tham gia tập Spawn theo Q400, còn cơ chế tăng lượng/sức mạnh Zimbo vào các ngày và Blood Moon theo các Q khác vẫn hiệu lực. Đã ghi chi tiết chính thức tại GDD Q401–Q402. Chỉ thiết kế, chưa code/test Unity; không sửa `main`. Câu tiếp theo nếu cần Q403.


## PG. Kiểm kê lại ZIP Asset Pack v1.1.2 (06/11/2026) — sửa tiền đề Q403

**[ĐÃ ĐỐI CHIẾU TẬP TIN NGƯỜI DÙNG GỬI]** Đã kiểm tra lại toàn bộ ZIP (1.387 tệp: 1.113 PNG, 273 GIF, 1 LICENSE.txt; CRC không lỗi) và đối chiếu bản quét trước tại Context mục E. **Hồ sơ kiểm kê đầy đủ hơn:** `ZIMBO_ASSET_PACK_AUDIT_V1_1_2.md` tại nhánh `ai-context`, nguồn ZIP SHA-256 `cb4a761f4979412cfad43f42bd37598e1e8bcf6c49f930749c09884f86164937`. Tài liệu này chỉ ghi metadata/danh sách/animation/license, không đưa sprite hay ZIP lên GitHub.

**Phát hiện ảnh hưởng GDD:** Trong ZIP có ba nhóm **nhân vật** `Zombie_Small`, `Zombie_Big`, `Zombie_Axe`. `Enemies/Shot` chỉ có hai hiệu ứng `shot_1/shot_2` dưới dạng PNG/GIF, **không phải asset zombie thứ tư**. `Zombie_Axe/No-Axe` là trạng thái không rìu của Zombie_Axe; có bộ `Taking-Axe` và hình rìu ném/tiếp đất. `Zombie_Small` và `Zombie_Big` đều có hai bộ animation tấn công, Death chỉ Side/Side-left; Zombie_Axe có hai dạng hình, animation tấn công và rìu phụ. ZIP cũng có nhân vật Player/vũ khí, vật phẩm world, UI và môi trường; không có riêng UI Thirst hay world pickup nước trong các thư mục tương ứng. ZIP không chứa code, prefab, animator controller hay Unity meta.

**Q397–Q403:** Q397 A đã chọn “4 loại” theo câu hỏi có sẵn của AI nhưng **Shot đã được AI phân loại nhầm thành enemy**. Không tự giảm scope V1 từ 4 còn 3 và cũng không tự phát minh enemy `Zombie_Shot`. Cần làm rõ đối tượng thứ tư nếu người dùng muốn đủ bốn **nhân vật zombie**; hiện có bằng chứng ba nhóm zombie từ ZIP. Q398–Q402 là luật mở loại/ngày World/xác suất và vẫn được giữ ở mức nguyên tắc. **Q403 chưa được người dùng trả lời**; câu hỏi cũ dựa trên tiền đề Shot là zombie không hợp lệ, phải sửa theo dữ liệu asset trước khi chốt. Chưa code/test Unity; không sửa `main`.

**License nguồn:** `LICENSE.txt` ghi miễn phí phi thương mại, thương mại phải thanh toán tối thiểu 2 USD, không phân phối lại asset; ghi công tùy chọn. Không xác nhận người dùng đã mua license hoặc dự án đã phát hành.

## PH. Đính chính Q397: Game V1 gồm 3 loại Zimbo theo asset (06/11/2026)

**[ĐÃ CHỐT — LỰA CHỌN TRỰC TIẾP MỚI NHẤT]** User nói nguyên văn: “3 loại theo asset”, nhằm làm rõ sai sót AI ở Q397 coi `Enemies/Shot` là một loại Zimbo. **Phạm vi V1 CHÍNH THỨC: 3 loại Zombie_Small, Zombie_Big, Zombie_Axe** từ ZIP `PostApocalypse_AssetPack_v1.1.2`. `Enemies/Shot` chỉ là hiệu ứng, `Zombie_Axe/No-Axe` là trạng thái không rìu, **đều không phải loại Zimbo thứ tư**. Thay thế các mô tả cũ “4 loại Small/Big/Axe/Shot” trong quyết định Q397–Q402 ở mức đặc tả hiện hành, vẫn giữ lịch sử để truy vết. Các quy tắc mở khóa Q398–Q402 vẫn giữ đối với **3 loại**: Small từ ngày World 1, Big/Axe có mốc ngày riêng chỉnh Inspector (không áp thứ tự), hồi sinh trong cùng World không reset, loại đã mở tiếp tục Spawn, mỗi loại có trọng số Spawn cố định riêng. Chưa chốt mốc ngày/tỷ lệ thực tế và hành vi AI/đòn đánh; **Q403 chưa chốt**, phải sửa câu hỏi theo asset. Chi tiết ZIP có tại `ZIMBO_ASSET_PACK_AUDIT_V1_1_2.md`; chỉ chốt GDD, chưa triển khai/test Unity, không sửa `main`.

## PI. Q403 — Zombie_Axe ném rìu, No-Axe và tùy chọn nhặt lại (06/11/2026)

**[ĐÃ CHỐT — A + GHI CHÚ ƯU TIÊN]** Người dùng chọn Q403 A và mô tả cụ thể hành vi **Zombie_Axe**: bắt đầu cầm rìu; khi tới đủ gần Player có thể ném rìu làm rìu rơi trong World; chuyển **No-Axe** và dùng đòn đánh thường. **Inspector** có toggle **chủ động đi tìm nhặt lại rìu**: bật thì zombie di chuyển tới rìu; tắt thì **không chủ động tìm**, tiếp tục lao vào đánh thường **nhưng nếu tình cờ chạm rìu thì vẫn nhặt**. Khi nhặt lại thành công, bất kể cách nhặt, zombie trở về trạng thái cầm rìu, **lùi về khoảng cách an toàn** và **chờ thêm một khoảng thời gian** trước khi được ném lại; không tự ném ngay. Các mốc khoảng cách/thời gian và ưu tiên AI cụ thể chưa chốt; không tự tạo số mặc định thành GDD đã duyệt.

**Nguồn chuẩn:** GDD `ZIMBO_GAME_DESIGN_DOCUMENT.md` **Q403**, trên `ai-context`. Giữ quyết định hiện hành **3 loại Zimbo theo asset** tại mục PH (Small/Big/Axe) và các luật Q398–Q402. `Enemies/Shot` là FX; `Zombie_Axe/No-Axe` là trạng thái, không phải quái thứ tư. **[CHƯA TRIỂN KHAI/TEST UNITY]** Đây là thiết kế, chưa chứng minh AI ném/nhặt rìu, prefab, animation hoặc vật lý đã chạy trong Unity; không cập nhật `main`. Câu thiết kế kế tiếp nếu cần: Q404.

## PJ. Q404 — Khi chủ động đi nhặt rìu, Zombie_Axe không đánh thường (06/11/2026)

**[ĐÃ CHỐT — B]** User chọn: “GDD — Q404 — Ưu tiên AI khi quay lại nhặt rìu: B. Ưu tiên nhặt rìu, không chủ động đánh thường trong lúc đi nhặt”. Khi tùy chọn chủ động đi nhặt ở **Q403 đang bật** và Zombie_Axe đã bắt đầu **đi về phía rìu đã ném**, zombie ưu tiên nhiệm vụ nhặt rìu, **không chuyển sang đánh thường dù Player tiếp cận**. Nhặt xong phải **lùi về khoảng cách an toàn và chờ rồi mới ném lại** theo Q403. Khi toggle **tắt**, zombie không chủ động tìm rìu, tiếp tục đánh thường trong No-Axe; vẫn nhặt được nếu vô tình chạm lại rìu. Q404 không làm zombie miễn nhiễm sát thương và không thay đổi Spawn/loại Zimbo.

**Nguồn chuẩn:** `ZIMBO_GAME_DESIGN_DOCUMENT.md` — Q403–Q404 trên `ai-context`. **[CHƯA CHỐT]** Cách xử lý khi rìu không thể tiếp cận/bị mất và số liệu thời gian/cự ly. **[CHƯA CODE/TEST UNITY]** Chưa chỉnh script/prefab hoặc `main`; bước hỏi thiết kế tiếp theo nếu cần là Q405 về Zombie_Big.

## PK. Q405 — Zombie_Big: ba đòn thường, một đòn đánh mạnh xuống đất (06/11/2026)

**[ĐÃ CHỐT — A + GHI CHÚ ƯU TIÊN]** `Zombie_Big` có **First-Attack đánh thường** và **Second-Attack mạnh hơn nhưng chậm hơn**, gồm giai đoạn gồng và đánh xuống đất. Chu kỳ tấn công: **3 lần First-Attack → 1 lần Second-Attack → lặp lại**. Không tự tính thành ba lần *đánh trúng* hoặc chốt cách đếm đòn bị hủy/chuyển mục tiêu khi chưa có quyết định. **Bắt buộc đồng bộ thời điểm áp dụng damage của đòn mạnh với frame đánh chạm đất**; **hiệu ứng đất văng lên phải phát cùng thời điểm gây damage**.

**[LỜI NHẮC TRIỂN KHAI UNITY — KHÔNG ĐƯỢC BỎ SÓT]** Khi bắt đầu viết/kiểm thử `Zombie_Big` Attack, **chủ động nhắc người dùng chỉnh thời gian/frame gây damage trong Inspector khớp animation `Second-Attack`** và kiểm tra FX đất văng cùng mốc sự kiện. Không bịa sẵn frame chính xác; cần xem clip đã import/chạy thật. Theo ZIP asset v1.1.2, `Zombie_Big` First-Attack có 8 frame và Second-Attack 15 frame mỗi hướng; đó chỉ là số hình, không phải bằng chứng event/timing Unity.

**[CHƯA CHỐT]** Second-Attack gây damage một mục tiêu hay cả vùng, trị số damage, thời lượng/cooldown, quy tắc combo bị hủy, kích thước và cách dựng hiệu ứng. **[CHƯA CODE/TEST UNITY]** Chỉ cập nhật GDD Q405 và hồ sơ `ai-context`, không sửa `main`. Tiếp tục Q406: phạm vi damage đòn đánh mạnh.

## PL. Q406 — Second-Attack Zombie_Big gây sát thương bằng sóng tròn lan ra ngoài (06/11/2026)

**[ĐÃ CHỐT — B + GHI CHÚ ƯU TIÊN]** Người dùng chọn: “GDD — Q406 — Phạm vi sát thương Second-Attack của Zombie_Big: B. Vùng tròn quanh điểm đánh xuống đất, bán kính chỉnh Inspector”; ghi chú: “1 vùng sóng hình tròn như cái đánh thường với bat của player”. **Vì vậy Second-Attack của Zombie_Big tạo vành sóng hình tròn 360° lan ra theo XZ từ điểm nện đất**, gây damage theo vùng quét tương tự **Bat Wave của Player được đặt 360°**, thay vì damage chỉ một mục tiêu hoặc toàn vòng tức thì. Bán kính chỉnh được Inspector, trị số chưa chốt. Phải **canh đúng frame animation nện đất**: cùng mốc đó bắt đầu **sóng + hiệu ứng đất văng**; mục tiêu nhận damage khi sóng quét đến, không buộc tất cả cùng nhận damage trong một frame. Còn Q405: **ba đòn First-Attack → một Second-Attack mạnh chậm có gồng → lặp**.

**[NHẮC KHI CODE/TEST UNITY]** Chủ động nhắc người dùng chỉnh thời điểm nện/damage animation trong Inspector và kiểm tra Particle đất văng, điểm phát sóng, tiến trình quét damage đồng bộ. Ưu tiên tận dụng kiến trúc `ZimboBatWaveAttack`/`ZimboBatArcWaveVisual` hiện có nếu phù hợp, nhưng không phá cơ chế Bat đã chạy, không mặc định dùng chung hình ảnh hiệu ứng. Chưa chốt bề rộng, tốc độ lan, damage, knockback, kết hợp tính năng khác. **[CHƯA CODE/TEST]** Đây mới là GDD Q406 trên `ai-context`, `main` không đổi. Câu GDD tiếp theo nếu cần: Q407 về hai bộ Attack của Zombie_Small.

## PM. Q407 — Zombie_Small V1 chỉ First-Attack; Second-Attack lao qua và tự quay đầu để sau V1 (06/11/2026)

**[ĐÃ CHỐT — C + GHI CHÚ]** V1 của Zombie_Small **chỉ sử dụng First-Attack** khi tấn công; `Second-Attack` **để dành phiên bản sau V1**, không tự tích hợp vào V1. Người dùng đã mô tả Second-Attack là **lao tới tấn công, vượt qua mục tiêu, tiếp đất**, sau đó **animation có sẵn đoạn quay lại**. **[NHẮC KHI CODE SAU V1]** Khi clip Second-Attack đã kết thúc thì quái **đã quay đầu theo animation**; cần đồng bộ trạng thái/hướng AI với hình ảnh này và **không thêm lần quay đầu dư thừa** sau clip. Trạng thái cơ học cụ thể khi lao vượt/vật cản chưa chốt. Asset ZIP có First-Attack 4 frame và Second-Attack 11 frame mỗi hướng; số frame không phải thời điểm damage.

**Nguồn chuẩn:** GDD `ZIMBO_GAME_DESIGN_DOCUMENT.md` Q407 trên `ai-context`. Không thay đổi phạm vi ba loại Zombie trong V1 hoặc các Q403–Q406. **[CHƯA CODE/TEST UNITY]** Không chỉnh `main`, script, prefab hoặc animation. Khi cần hỏi tiếp Q408, tập trung quy tắc xác định mục tiêu trúng đòn cận chiến trong frame tác động thay vì vi mô các frame.

## PN. Q408 — Chỉ trúng đòn cận chiến khi Player còn trong vùng hợp lệ tại mốc tác động (06/11/2026)

**[ĐÃ CHỐT — A]** User xác nhận Q408: kiểm tra **lại phạm vi và hướng đánh tại thời điểm damage**, không khóa trúng đòn từ đầu animation; nếu Player ra khỏi vùng đánh trước mốc tác động thì **đòn trượt**. Mốc tác động cần canh với animation khi triển khai, thông số có thể chỉnh Inspector; **chưa chốt số frame cụ thể**. **Ngoại lệ Q406:** sóng tròn của Second-Attack Zombie_Big bắt đầu ở mốc nện và tác động theo dải sóng khi lan tới mục tiêu, không gây sát thương toàn vòng tức thời. Lượt Q408 trước đó đã ghi nhận trong trò chuyện nhưng bị chặn thao tác lưu GitHub; phần này bổ sung để không mất quyết định khi chuyển chat.

## PO. Q409 — Dừng di chuyển trong toàn bộ animation đánh cận chiến thông thường (06/11/2026)

**[ĐÃ CHỐT — A]** User xác nhận Q409: khi Zimbo bắt đầu animation đánh cận chiến thường thì **dừng dịch chuyển**, **chờ animation hoàn tất** rồi mới tiếp tục di chuyển/đuổi Player. Trong lúc đánh, Player có thể né xa, và Q408 kiểm tra lại vùng đánh khi đến mốc tác động. **Chưa chốt** khóa hướng xoay khi đánh, tác động knockback/physics và trường hợp animation bị ngắt. Không tự áp lệnh đứng yên cho các chuyển động đặc trưng đã có quyết định riêng như Second-Attack Zombie_Small lao qua mục tiêu sau V1 (Q407); Second-Attack Zombie_Big vẫn có giai đoạn gồng/nện và sóng nện đất theo Q405–Q406.

**[LƯU Ý KHI CODE]** AI NavMeshAgent chỉ tìm đường, CharacterController mới thực hiện dịch chuyển trong kiến trúc hiện hành; tránh để logic đuổi Player tiếp tục kéo quái khi đang phát animation đánh. Chỉ là quyết định thiết kế, **chưa code/compile/test Unity**, không sửa `main`. Nguồn chuẩn GDD Q408–Q409. Tiếp theo có thể hỏi Q410: hướng quay khi đánh tại chỗ.

## PP. Q410 — Khóa hướng đánh ngay khi animation cận chiến bắt đầu (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng chọn: “GDD — Q410 — Hướng đánh của Zimbo khi đứng tấn công: A. Khóa hướng đánh từ lúc bắt đầu animation”. Kết hợp **Q408** kiểm tra lại tầm/góc tại mốc damage và **Q409** đứng tại chỗ đến cuối animation: Zimbo chốt **hướng đánh ban đầu** trong toàn bộ đòn cận chiến thường, **không xoay hướng tấn công đuổi theo Player khi Player né sang bên**. Đòn trượt nếu Player ra khỏi vùng hợp lệ tính theo hướng khóa. Khi hoàn tất animation mới tiếp tục chạy đuổi và điều chỉnh hướng hành động.

**[LƯU Ý KỸ THUẬT KHI CODE]** Không đánh đồng khóa hướng **tấn công** với việc vô hiệu hệ Camera Face/billboard 2.5D của EnemyVisual. Giữ cách phân chia NavMeshAgent tìm đường và CharacterController di chuyển, tránh trượt/đuổi khi clip đánh đang phát. Những kỹ năng đặc biệt như Second-Attack sóng tròn Zombie_Big (Q405–Q406) hoặc Second-Attack Zombie_Small lao qua rồi tự quay đầu **sau V1** (Q407) vẫn tuân mô tả riêng, không tự ép góc đòn thường lên đó. Chưa chốt khi tấn công bị trúng đạn hoặc knockback thì bị ngắt hay không. **[CHƯA CODE/TEST UNITY]** GDD Q410 trên `ai-context` là nguồn thiết kế chính thức, `main` không sửa. Nếu cần hỏi tiếp, Q411 về ngắt đòn khi Zimbo trúng đạn.

## PQ. Q411 — Zimbo nhận damage thường không ngắt animation đánh (06/11/2026)

**[ĐÃ CHỐT — C]** Người dùng chọn: “GDD — Q411 — Zimbo nhận sát thương khi đang tấn công: C. Chỉ hủy khi choáng hoặc Knockback đáp ứng điều kiện, damage thường không hủy”. **Đang đánh + nhận damage thông thường, còn sống:** tiếp tục đòn, không tự hủy. **Đang đánh + Stun hoặc Knockback đạt điều kiện gián đoạn:** hủy đòn đang thực hiện; không thực hiện damage còn chờ của đòn đã hủy. **Chết:** theo quy trình chết, không tiếp tục gây damage của đòn đã hủy bởi trạng thái chết.

**[CHƯA CHỐT]** Điều kiện/giá trị Knockback gây gián đoạn, tham số Stun và phục hồi, cách xử lý bộ đếm combo khi đòn bị hủy. Không tự biến mọi lần mất HP thành Stun/Knockback, không tự tuyên bố có Stun đã code. Giữ Q408 kiểm tra trúng đòn ở mốc damage, Q409 đứng yên khi đánh thường và Q410 khóa hướng. Các đòn đặc biệt theo Q403–Q407 giữ phạm vi riêng. **Nguồn chuẩn:** GDD Q411 trên `ai-context`. **[CHƯA CODE/TEST UNITY]** Không thay đổi gameplay hoặc `main`. Câu tiếp theo có thể hỏi Q412 về điều kiện Knockback ngắt đòn.

## PR. Q412 — Knockback hợp lệ bất kỳ đều hủy đòn đánh của Zimbo (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q412 — Điều kiện Knockback làm gián đoạn đòn đánh: A. Bất kỳ Knockback hợp lệ nào cũng hủy đòn”. Khi **Knockback thực sự được áp dụng hợp lệ cho Zimbo đang tấn công**, **ngắt đòn ngay**, không đòi ngưỡng lực làm gián đoạn; hủy damage còn chờ của đòn. Theo Q411: nhận HP damage thông thường không ngắt, Stun vẫn ngắt, chết thì xử lý chết. Không đồng nhất **mọi hit** với **Knockback hợp lệ**, và không tự sinh Inspector threshold riêng.

**[CHƯA CHỐT]** Nguồn và điều kiện phát sinh Knockback theo vũ khí/hệ thống thực tế, phục hồi sau đẩy lùi, cách xử lý combo Zombie_Big khi đòn bị ngắt. Không tự quyết định khi lập trình. **[CHƯA CODE/TEST UNITY]** Chỉ GDD trên `ai-context`; không thay đổi `main`. Câu tiếp theo nếu cần Q413 về cách rìu Zombie_Axe gây damage khi bay; xem Q403–Q404.

## PS. Q413 — Rìu Zombie_Axe gây damage khi bay va chạm Player; rơi không gây thêm damage (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận: “GDD — Q413 — Cách rìu Zombie_Axe gây sát thương: A. Gây damage khi bay va chạm Player, không gây damage thêm khi rơi”. Rìu chỉ gây damage khi **rìu đang bay thực sự chạm Player**; nếu trượt không tự gây damage. **Rìu tiếp đất/đang nằm trên đất không tạo thêm damage**. Không tự tạo sóng/area damage khi rìu tiếp đất, phân biệt đòn nện đất của Zombie_Big Q405–Q406.

**Giữ Q403–Q404:** Zombie_Axe ném xong thành No-Axe, rìu là vật rơi có thể nhặt, bật toggle thì chủ động tìm nhặt, tắt thì đánh thường nhưng vô tình chạm rìu vẫn nhặt, đang tìm nhặt thì không đánh thường, nhặt xong lùi về vị trí an toàn và chờ rồi ném tiếp. **[CHƯA CHỐT]** Vị trí rìu sau va chạm Player hoặc vật cản, đường bay/Collider/physics, tương tác đa mục tiêu, thời gian tồn tại rìu trong World. **[CHƯA CODE/TEST UNITY]** Đã ghi nguồn chuẩn Q413 trong GDD trên `ai-context`; không sửa `main`. Câu kế tiếp có thể hỏi Q414 về rìu dừng/rơi sau va chạm.

## BỔ SUNG GDD Q414–Q415 — RÌU ZOMBIE_AXE (06/11/2026)

**[Q414 ĐÃ CHỐT A]** Khi rìu Zombie_Axe đang bay va chạm Player hoặc vật cản, rìu dừng bay, rơi trên đất, tồn tại tạm thời rồi tự biến mất sau thời gian chỉnh **Unity Inspector**. Q413 vẫn chỉ gây sát thương khi bay va chạm Player, không gây thêm damage lúc rơi/tiếp đất. Q403–Q404 đã duyệt việc Zombie_Axe nhặt rìu còn tồn tại và chọn chủ động tìm nhặt bằng checkbox Inspector, nên không hỏi lại.

**[Q415 ĐÃ CHỐT A + GHI CHÚ]** Rìu đã ném **không thể được Player nhặt hoặc sử dụng** trong Game V1; **chỉ Zombie mới được nhặt**. Quy trình Zombie_Axe nhặt lại đã chốt Q403–Q404. Không tự coi mọi Zombie khác đều có animation hoặc AI nhặt rìu. **Hiện chưa có asset rìu cho Player**; người dùng nói tương lai *có thể* thêm asset rìu để Player nhặt và đánh cận chiến — ghi **[Ý TƯỞNG TƯƠNG LAI/CHƯA CHỐT]**, không tự biến thành phạm vi V1.

**[CHƯA CHỐT]** Rìu mất vì hết thời gian mà Zombie_Axe chưa nhặt thì AI duy trì No-Axe hay tái sinh/tìm rìu khác; chi tiết thời gian cụ thể và vật lý của rìu. **[CHƯA TRIỂN KHAI/CHƯA TEST UNITY]** Đây chỉ là cập nhật GDD; tuyệt đối không sửa main/gameplay/prefab. Câu hỏi GDD tiếp theo: Q416 về hậu quả rìu biến mất.

## ĐÍNH CHÍNH GDD Q416 — TRÙNG Ý Q403–Q404 (06/11/2026)

**[Q416 ĐÃ CHỐT A + GHI CHÚ]** Người dùng xác nhận: “GDD — Q416 — Khi rìu đã biến mất, Zombie_Axe sẽ làm gì: A. Tiếp tục chiến đấu bằng đòn đánh thường trong trạng thái No-Axe cho đến khi chết”. Ghi chú: “tôi nhớ phần này tôi từng nói rồi mà, quái sẽ có thể bật tắt ở inspector zimbo có thể đi nhặt rìu hoặc khi ném rìu ròi thì chỉ đánh thường, đừng hỏi lại mấy cái tôi đã nói rồi chứ”.

**[ĐÍNH CHÍNH QUY TRÌNH]** Q416 phần lớn lặp lại Q403–Q404 vốn đã chốt: toggle Inspector bật thì Zombie_Axe chủ động tìm/nhặt lại rìu rơi còn tồn tại; tắt thì không chủ động nhặt và tiếp tục cận chiến No-Axe; dù tắt, vô tình chạm rìu vẫn nhặt. Khi nhặt thành công phải lùi khoảng cách an toàn và chờ mới ném lại. Q416 chỉ xác nhận thêm **nếu rìu đã hết thời gian và biến mất**, Zombie_Axe **không tự có rìu mới**, tiếp tục đánh thường No-Axe cho đến khi chết. **Không hỏi lại** những trường hợp/tình huống đã được bao phủ bởi Q403–Q404, không biến ngoại lệ vi mô thành câu hỏi GDD mới. Trước khi đưa câu tiếp theo phải kiểm tra GDD và các câu đã chốt, chỉ hỏi khoảng trống thiết kế thực sự có giá trị.

**[TRẠNG THÁI]** Chỉ chốt yêu cầu thiết kế, chưa code/compile/test Unity; không sửa `main`.

## GDD Q417 — ZIMBO KHÔNG GÂY SÁT THƯƠNG CHO NHAU (06/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q417 — Zimbo có thể gây sát thương cho nhau không: A. Mọi đòn đánh của Zimbo đều không gây sát thương cho Zimbo khác”.

**Quy tắc chiến đấu V1:** Mọi loại Zimbo **không gây damage cho Zimbo khác** bởi bất kỳ đòn đánh nào của chúng. Bao gồm đòn cận chiến thường, rìu bay `Zombie_Axe` và đòn diện rộng của `Zombie_Big`. Quy tắc chặn friendly fire chỉ áp dụng sát thương Zimbo → Zimbo; **không làm mất sát thương tới Player** khi thỏa điều kiện trúng đòn đã chốt ở Q408/Q413. Không tự suy diễn thêm về collision, đẩy lùi, sát thương từ nguồn khác hoặc phá công trình khi chưa được hỏi/chốt.

**[TRẠNG THÁI]** GDD đã chốt, chưa code/compile/test Unity. Không chỉnh gameplay hoặc nhánh `main`. Sau Q417, không hỏi lại các tình huống nhỏ của cùng quy tắc miễn nhiễm sát thương giữa Zimbo.

## GDD Q418 — ZIMBO GHI NHỚ VỊ TRÍ CUỐI VÀ TÌM KIẾM PLAYER (06/11/2026)

**[ĐÃ CHỐT — B + GHI CHÚ NGƯỜI DÙNG]** Người dùng xác nhận nguyên văn: “GDD — Q418 — Zimbo mất dấu Player khi truy đuổi: B. Đến vị trí cuối cùng phát hiện Player, tìm kiếm một khoảng thời gian rồi bỏ cuộc”. Ghi chú nguyên văn: “hệ thông AI thông minh chứ không chỉ đơn thuần là quái di chuyển theo code”.

**Quy tắc gameplay:** Khi Zimbo mất dấu Player (ra ngoài phạm vi phát hiện / không còn xác định Player), Zimbo **ghi nhớ vị trí Player được phát hiện lần cuối**, tiếp tục di chuyển đến đó và **chủ động tìm kiếm trong một khoảng thời gian**. Nếu phát hiện lại Player trong thời gian tìm, quay lại truy đuổi; nếu không, bỏ cuộc và trở lại trạng thái hành vi bình thường. Thời gian, chuyển trạng thái, hoạt ảnh và chiến thuật tìm kiếm chi tiết có thể cấu hình khi triển khai; **chưa có giá trị cân bằng được chốt**.

**[ĐỊNH HƯỚNG AI ĐÃ XÁC NHẬN]** Hệ thống AI Zimbo phải có phản ứng hợp lý, linh hoạt và nhận biết tình huống, không chỉ di chuyển máy móc theo Player bằng một đoạn code đuổi đơn giản. Mô tả này **không tự phê duyệt** nghe tiếng động, điều tra âm thanh, hợp tác bầy đàn, dự đoán đường chạy, né đạn hoặc cảm biến đặc biệt: các cơ chế đó chỉ được coi là đã chốt khi người dùng xác nhận riêng. Giữ nguyên quy tắc AI/NavMesh/CharacterController đã xác nhận ở phần kỹ thuật; đây là GDD, **chưa code/compile/test Unity**.

**[TRÁNH HỎI TRÙNG]** Q418 đã bao gồm trường hợp phát hiện lại Player trong lúc tìm kiếm và thất bại khi tìm kiếm. Không hỏi lại các nhánh hiển nhiên đó. Nếu hỏi câu tiếp theo, ưu tiên vấn đề cấp hệ thống còn trống, như những tín hiệu Zimbo có thể dùng để nhận biết Player.

**[ĐỒNG BỘ]** Nội dung GDD này được ghi bản tóm tắt vào hồ sơ trên `ai-context`; GDD chính có thể cần đồng bộ sau vì GitHub trả về rỗng cho `fetch_file` với file quá lớn. Không sửa `main`.

## GDD Q419 — ZIMBO PHÁT HIỆN PLAYER BẰNG TẦM NHÌN VÀ THÍNH GIÁC (06/11/2026)

**[Q419 ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q419 — Khả năng phát hiện Player của AI Zimbo: B. Kết hợp tầm nhìn và thính giác, điều tra nguồn tiếng động”.

**Quy tắc gameplay:** Zimbo có thể phát hiện Player bằng **quan sát hợp lệ** và bằng **nghe tiếng động** phát ra trong World, gồm tiếng súng hoặc hoạt động phát tiếng động của Player. Khi nghe nguồn âm thanh đáng chú ý, Zimbo có khả năng **điều tra khu vực phát ra âm thanh**, không chỉ đi thẳng theo Player đã nhìn thấy. Hệ nhận biết cần phù hợp định hướng AI linh hoạt đã chốt tại Q418, với hành vi ghi nhớ vị trí cuối cùng phát hiện Player và tìm kiếm một thời gian nếu mất dấu; khi tìm lại thấy Player thì tiếp tục đuổi.

**[CHƯA CHỐT CHI TIẾT]** Cách kiểm tra vật che tầm nhìn, phân nhóm mức độ âm thanh, bán kính/độ nhạy, loại tiếng động cụ thể ngoài ví dụ, độ chính xác của vị trí nguồn âm, thời gian điều tra, điều kiện hủy điều tra, cách các Zombie chia sẻ thông tin. Không tự gán khả năng đánh hơi, theo dấu chân hay định vị chính xác qua mọi bức tường. Thông số phục vụ cân chỉnh (ví dụ bán kính, thời gian, độ nhạy) cần có Tooltip tiếng Việt và chỉnh Inspector khi triển khai, không ấn định số.

**[TRẠNG THÁI]** Đã chốt thiết kế, chưa code/compile/test Unity. Không thay `main`, không tự coi là cơ chế AI đã triển khai. GDD chính quá lớn và công cụ hiện chưa ghi được; nội dung quyết định được đồng bộ vào hồ sơ bàn giao, cần lưu vào GDD chính khi có khả năng cập nhật an toàn.

**[HỎI TIẾP, TRÁNH LẶP]** Q419 đã bao hàm quan sát, nghe và điều tra tiếng động. Không hỏi lại từng hành vi đó; nếu cần làm rõ tiếp thì hỏi riêng vấn đề cấp hệ thống mới, ví dụ việc phát hiện Player của một Zimbo có truyền thông tin/thu hút những Zimbo khác hay không.

## GDD Q420 — ZIMBO CHIA SẺ CẢNH BÁO TRONG PHẠM VI GẦN (06/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q420 — Zimbo có chia sẻ thông tin phát hiện Player không: B. Zimbo gần nhau truyền trạng thái cảnh báo để cùng điều tra hoặc truy đuổi”.

**Quy tắc gameplay:** Khi một Zimbo phát hiện Player, nó **có thể truyền trạng thái cảnh báo đến những Zimbo ở gần**, khiến các cá thể nhận cảnh báo **tham gia điều tra hoặc truy đuổi** phù hợp với thông tin được truyền. **Không yêu cầu tất cả Zimbo phải tự nhìn thấy Player** mới có phản ứng. Kết hợp Q418 (ghi nhớ vị trí cuối và tìm kiếm khi mất dấu) và Q419 (cảm nhận bằng tầm nhìn/thính giác, điều tra tiếng động). Phạm vi và tham số cảnh báo phải có khả năng điều chỉnh trong Unity Inspector với Tooltip tiếng Việt.

**[CHƯA CHỐT]** Cách truyền tín hiệu (logic hoặc tiếng kêu), bán kính mặc định, độ trễ, truyền tiếp nhiều tầng, mức chính xác của vị trí Player, cơ chế ưu tiên giữa cảnh báo và việc đang làm, thuật toán phối hợp chiến thuật. Không tự suy diễn cảnh báo xuyên suốt toàn World hoặc cập nhật tọa độ Player chính xác liên tục khi không có nguồn quan sát. Định hướng AI thông minh đã chốt Q418 vẫn giữ.

**[TRẠNG THÁI]** Thiết kế đã chốt, chưa code/compile/test Unity. Không sửa `main` hoặc gameplay. Không hỏi lại các trường hợp điều tra/truy đuổi hiển nhiên đã bao hàm trong Q418–Q420. GDD chính lớn, nếu không ghi được thì báo đúng trạng thái.

## GDD Q421 — DI CHUYỂN ĐÀN ZIMBO TRÁNH CHEN CHÚC, KHÔNG PHỐI HỢP CHIẾN THUẬT PHỨC TẠP (06/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q421 — AI Zimbo có phối hợp bao vây Player không: B. Zimbo tránh chen chúc và phân tán tiếp cận nhiều hướng, không có chiến thuật nhóm phức tạp”.

**Thiết kế AI Zimbo khi cùng truy đuổi:** Mỗi Zimbo giữ hệ thống tìm đường/di chuyển tránh vật cản; đồng thời tránh chen chúc, chồng lấn để có thể **phân tán tiếp cận Player từ nhiều hướng** theo điều kiện thực tế, nhưng **không có chiến thuật nhóm phức tạp** như chia đội hình/đánh bọc sườn có chủ đích, đoán hướng chạy hay lập kế hoạch chặn đường. Không diễn giải việc phân tán thành cơ chế bao vây chủ động. Giữ Q420 cảnh báo giữa Zimbo gần nhau và Q418–Q419 về tìm kiếm, tầm nhìn và thính giác; **không biến AI thành quái chỉ chạy máy móc theo Player**.

**[CHƯA CHỐT]** Thuật toán separation/avoidance cụ thể, giới hạn đông địch, trọng số phân tán, bán kính, ưu tiên va chạm và đánh giá hiệu năng. Trị số dùng cân chỉnh cần cấu hình Unity Inspector với Tooltip Việt; không tự gán mặc định thành quyết định gameplay.

**[TRẠNG THÁI]** Đã chốt GDD Q421, chưa code/compile/test Unity; không sửa `main`. Kiểm tra phần đã duyệt trước câu tiếp theo để tránh câu hỏi trùng; phần AI khi không có Player/không có mục tiêu chưa có quyết định rõ ràng trong bản GDD đã đọc.

## GDD Q422 — ZIMBO LANG THANG TỰ DO TRONG WORLD (07/11/2026)

**[ĐÃ CHỐT — C]** Người dùng xác nhận nguyên văn: “GDD — Q422 — Hành vi Zimbo khi chưa phát hiện Player: C. Tự do lang thang khắp World, tìm đường và tránh vật cản”.

**Thiết kế AI:** Khi chưa phát hiện Player bằng các kênh Q419 (tầm nhìn/thính giác) và chưa nhận cảnh báo Q420, Zimbo **không bị khóa trong bán kính quanh điểm Spawn**, mà có thể **lang thang tự do trong World**, sử dụng tìm đường để tránh vật cản hiện hữu. Khi có tín hiệu Player/tiếng động/cảnh báo, AI chuyển hành vi nhận biết, điều tra hoặc truy đuổi theo Q418–Q420. Nếu mất dấu, tìm kiếm thất bại và quay về bình thường theo Q418, Zimbo có thể tiếp tục trạng thái lang thang tự do. Không thêm đội hình phức tạp (Q421).

**[RANH GIỚI QUAN TRỌNG]** “Tự do lang thang khắp World” là **phạm vi thiết kế hành vi**, không đồng nghĩa Unity phải mô phỏng mọi Zimbo ở các Chunk đã Unload bằng AI/NavMesh chạy liên tục. Cách lưu vị trí, trạng thái, spawn/despawn hoặc mô phỏng Zimbo khi Chunk Unload/Save–Load chưa được quyết định tại Q422, không tự đặt luật. Cũng không mặc định Zimbo đi xuyên vật cản hoặc mất giới hạn hiệu năng.

**[TRẠNG THÁI]** Chốt GDD Q422, **chưa code/compile/test Unity**. Không sửa `main`. Khi có câu tiếp theo, ưu tiên khoảng trống thiết kế có tác động đến gameplay chứ không chia các biến thể nhỏ của Q418–Q422.

## GDD Q423 — ZIMBO ƯU TIÊN ĐƯỜNG VÒNG, PHÁ VẬT CẢN NẾU KHÔNG CÓ ĐƯỜNG (07/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q423 — Zimbo xử lý vật cản khi truy đuổi Player: B. Ưu tiên tìm đường vòng; nếu không có đường hợp lệ thì có thể phá vật cản phá hủy được để mở đường”.

**Quy tắc hành vi:** Khi truy đuổi Player và gặp vật cản, Zimbo trước hết sử dụng hệ thống tìm đường hợp lệ để **đi vòng/né vật cản**. Chỉ khi **không có đường hợp lệ** để tiếp cận Player, AI **có thể tấn công các vật cản thực sự có thể bị phá hủy** để mở lối; sau khi có lối, tiếp tục truy đuổi. Không tự giả định mọi vật cản đều bị phá được, không cho phép Zimbo xuyên Collider và không tự đổi cơ chế NavMeshAgent tìm đường/CharacterController di chuyển đã kiểm thử. Đây là thứ tự ưu tiên hành vi AI, không tự xác định nguyên tắc kiểm tra đường hoặc phạm vi vật thể cụ thể trong code.

**[LIÊN QUAN GDD ĐÃ CHỐT]** Trạm Crafting có HP và có thể bị Zimbo/Player tấn công phá hủy theo §§164–170. Q423 **không đồng nghĩa** AI sẽ phá mọi trạm, nhà, vách hoặc đồ trang trí ở mọi tình huống; điều kiện phải là vật cản phá được đang chặn đường và không tìm được lối vòng. Giữ Q418–Q422: tìm kiếm vị trí cuối, thị giác/thính giác, chia sẻ cảnh báo, phân tán giảm chen chúc, lang thang World.

**[CHƯA CHỐT]** Danh mục cụ thể vật thể có thể bị phá bằng đòn nào; chi tiết chọn vật cản, xác nhận không có lối vòng, chuyển trạng thái nếu phá không thành; các thông số thời gian/phạm vi/cân bằng; cách mô phỏng Zimbo trong Chunk Unload. Không biến các trường hợp kỹ thuật nhỏ thành hàng loạt câu hỏi GDD trùng nhau.

**[TRẠNG THÁI]** Q423 đã chốt GDD, chưa code/compile/test Unity; không sửa nhánh `main`. Do GDD chính hiện quá lớn và công cụ đọc trực tiếp trả nội dung rỗng, cập nhật ghi nhận chính xác vào hồ sơ bàn giao trên `ai-context`; không tuyên bố GDD chính đã đồng bộ.

## GDD Q424 — MÔ PHỎNG NGẦM ZIMBO KHI CHUNK UNLOAD (07/11/2026)

**[ĐÃ CHỐT — B + GHI CHÚ NGƯỜI DÙNG]** Xác nhận nguyên văn: “GDD — Q424 — Xử lý Zimbo khi Chunk bị Unload: B. Lưu trạng thái và mô phỏng đơn giản hoạt động Zimbo theo thời gian World khi Chunk Unload”. Ghi chú nguyên văn: “khi unload thì vẫn mất nhưng hệ thống vẫn tính ngầm cách nó di chuyển và hoạt động cho đến khi vào chunk load”.

**Thiết kế đã duyệt:** Khi Chunk Unload, **GameObject/biểu diễn Zimbo đang hoạt động được gỡ khỏi Scene** để tiết kiệm tài nguyên, nhưng **dữ liệu mô phỏng từng Zimbo được giữ lại**. Khi không có đối tượng Unity đang hoạt động, hệ thống vẫn **tính ngầm di chuyển và hoạt động AI** theo tiến trình thời gian World; Zimbo không bị đóng băng ở tọa độ và trạng thái thời điểm Unload. Mô phỏng cần cho phép thay đổi vị trí, bao gồm chuyển qua khu vực Chunk khác khi hợp lý, và khi Chunk liên quan Load trở lại phải dựng Zimbo với **vị trí và trạng thái mô phỏng mới nhất**, không khôi phục máy móc vị trí cũ. Tiếp tục bảo toàn dữ liệu qua Save/Load World phù hợp các luật Save/Load; không coi đây là chạy AI đầy đủ trong Scene khi Unload.

**[ĐỊNH HƯỚNG TRIỂN KHAI, CHƯA DUYỆT CHI TIẾT]** Có thể lưu position/HP/trạng thái AI/mục tiêu và sử dụng cập nhật nhẹ hoặc theo bước thời gian, thay cho toàn bộ Animator, CharacterController, NavMeshAgent và physics của từng Zombie khi Unload. Tần suất tick, cách tránh vật cản, phân bố vị trí qua Chunk, xử lý lúc game tắt và các tương tác thế giới vẫn cần thiết kế để vừa hợp lý vừa tối ưu. Không tự coi có hệ thống nền hoạt động ngoài tiến trình game; không hứa chạy khi game tắt.

**[RANH GIỚI]** Q424 xác nhận sự *tiếp tục hoạt động mô phỏng ngầm* khi Chunk Unload, nhưng **chưa chốt** có mô phỏng phá công trình, phá trạm Crafting hoặc tương tác combat ngoài vùng đã Load hay không. Q423 về ưu tiên tìm đường vòng rồi phá vật cản phù hợp vẫn giữ cho AI trong khu vực hoạt động; không tự suy diễn toàn bộ tương tác vật lý phải chạy ở những Chunk đang Unload.

**[TRẠNG THÁI]** Thiết kế Q424 đã chốt; chưa code/compile/test Unity; không sửa `main` hoặc asset. Ưu tiên hỏi một quyết định cấp hệ thống còn mở về phạm vi mô phỏng tương tác khi Unload; không hỏi lại liệu Zimbo mất GameObject nhưng vẫn di chuyển ngầm.

## GDD Q425 — CHUNK UNLOAD CHỈ MÔ PHỎNG AI/DI CHUYỂN, KHÔNG PHÁ CÔNG TRÌNH (07/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q425 — Zimbo khi Unload có tiếp tục phá công trình không: A. Chỉ mô phỏng di chuyển và hành vi AI, không gây sát thương hay phá hủy công trình trong Chunk Unload”.

**Quy tắc gameplay và World:** Khi Chunk chứa Zimbo đang **Loaded**, AI và cơ chế chiến đấu/phá vật cản hoạt động theo Q423 và quy tắc sát thương đã chốt. Khi **Chunk Unload**, đối tượng Zimbo rời Scene, dữ liệu/AI được mô phỏng nhẹ liên tục theo thời gian World như Q424: lưu và tính vị trí, di chuyển và trạng thái hoạt động. Trong chế độ mô phỏng ngầm này, **không áp dụng damage hoặc phá hủy công trình/vật cản**. Không giả lập phá công trình khi không có GameObject; không thay đổi HP/cấu trúc của công trình trong Chunk Unload do Zimbo. Khi Zimbo đi vào Chunk được Load, khôi phục đối tượng và tiếp tục hành vi hợp lệ, có thể kiểm tra lại đường đi/vật cản tại thực trạng hiện tại.

**[KHÔNG TỰ SUY DIỄN]** Chưa chốt chi tiết xử lý kẹt đường trong mô phỏng ngầm, tốc độ tick, hành vi động trước vật cản, chiến đấu với đối tượng khác ngoài phạm vi mô phỏng hay thuật toán chính xác. Q425 không vô hiệu hóa Q423 trong Chunk đang Load và không có nghĩa Zimbo hoàn toàn bất động khi Unload.

**[TRẠNG THÁI]** Đã chốt thiết kế Q425, chưa code/compile/test Unity; không chỉnh `main`. Tránh hỏi lặp các biến thể vi mô về “đã bắt đầu phá thì sao, khi nào khôi phục phá” vì đã có nguyên tắc tổng quát. Câu tiếp theo nếu cần nên giải quyết khoảng trống thiết kế cấp hệ thống mới: liệu Zimbo có sự khác biệt giữa ban ngày và ban đêm thường (khác với Blood Moon), kiểm tra để không xung đột đặc tính Blood Moon đã chốt.

## GDD Q426 — NGÀY VÀ ĐÊM THƯỜNG KHÔNG THAY ĐỔI CHỈ SỐ/HÀNH VI ZIMBO (07/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q426 — Zimbo vào ban đêm thường có nguy hiểm hơn ban ngày không: A. Không khác biệt, Zimbo có sức mạnh và hành vi như nhau giữa ngày và đêm thường”.

**Quy tắc V1:** Trong **ngày thường và đêm thường**, Zimbo có **chỉ số sức mạnh và hành vi AI tương đương**. Thời điểm trời tối **không tự cấp** bonus HP, damage, tốc độ, phạm vi phát hiện, độ hung hãn, hay những hành vi AI mới. Các hành vi Q418–Q425 (mất dấu/tìm kiếm, tầm nhìn-thính giác, chia sẻ cảnh báo, tránh chen chúc, lang thang World, tìm vòng-phá vật cản khi truy đuổi, mô phỏng ngầm khi Chunk Unload và không phá trong Chunk Unload) không bị đổi riêng vì đêm thường.

**[GIỮ NGUYÊN QUY TẮC KHÁC]** Blood Moon có cơ chế tăng độ nguy hiểm riêng đã duyệt, không bị Q426 xóa bỏ. Tăng độ khó theo ngày World nếu đã duyệt vẫn độc lập với chu kỳ ngày/đêm; không đồng nhất đêm thường với Blood Moon. Q426 không tự quy định spawn theo ngày/đêm hoặc thay đổi hiệu ứng ánh sáng của World khi đêm.

**[TRẠNG THÁI]** Chốt GDD Q426, chưa code/compile/test Unity; không sửa `main` hoặc asset. Không hỏi lặp về chỉ số từng loại Zimbo giữa ngày và đêm khi quy tắc chung đã chốt. GDD chính hiện chưa đồng bộ được vì fetch_file nội dung rỗng với file lớn; bản quyết định được ghi vào hồ sơ Context trên `ai-context`.

## GDD Q427 — ZIMBO BỊ TẤN CÔNG CHỈ PHÁT HIỆN VÙNG NGHI NGỜ (07/11/2026)

**[ĐÃ CHỐT — B + GHI CHÚ NGƯỜI DÙNG]** Người dùng xác nhận nguyên văn: “GDD — Q427 — AI Zimbo phản ứng khi bị Player tấn công từ xa nhưng chưa phát hiện Player: B. Nhận biết hướng hoặc khu vực nguồn tấn công, đến điều tra và tìm Player bằng tầm nhìn, thính giác”. Ghi chú nguyên văn: “sẽ chỉ phát hiện 1 vùng rộng quanh player chứ không biết cụ thể vị trí khi tới vùng đó nếu thầy player thì tầng công còn khôgn thấy thì vẫn về trạng thái ban đầu”.

**Quy tắc gameplay:** Khi Zimbo bị Player gây sát thương từ xa mà **chưa nhìn thấy Player và chưa xác định vị trí bằng nghe**, AI chỉ có được **một vùng nghi ngờ tương đối rộng quanh vị trí Player vào thời điểm tấn công**, không biết chính xác tọa độ. Zimbo di chuyển đến vùng nghi ngờ và điều tra bằng khả năng quan sát/thính giác đã chốt Q419. Nếu tới khu vực và **phát hiện Player**, chuyển sang truy đuổi/tấn công phù hợp; nếu **không phát hiện**, **trở về trạng thái AI trước đó**, trong trường hợp đang lang thang thì tiếp tục lang thang tự do Q422. Không tự biến hướng/vùng nghi ngờ thành điểm định vị Player chính xác, không tự khóa mục tiêu vào Player xuyên vật cản hoặc tiếp tục cập nhật vị trí Player khi không có dữ kiện. Điều kiện chuyển trạng thái khi đã nhìn thấy và sau đó mất dấu tiếp tục do Q418 điều chỉnh, không lẫn với trường hợp chưa từng phát hiện mục tiêu ở Q427.

**[INSPECTOR / CHƯA CHỐT SỐ]** Kích thước/bán kính vùng nghi ngờ, thời gian và cách chọn các điểm điều tra bên trong vùng là thông số cần điều chỉnh/thiết kế khi triển khai; chưa chốt số hoặc thuật toán. Không hỏi các nhánh hiển nhiên đã bao phủ: thấy Player thì tấn công; không thấy thì quay lại trạng thái trước đó. Không tự tạo cơ chế biết tọa độ khi chỉ nhận sát thương.

**[TRẠNG THÁI]** Đã chốt GDD Q427, chưa code/compile/test Unity; không sửa `main` hoặc asset. GDD chính trên `ai-context` chưa cập nhật vì giới hạn thao tác với file quá lớn; ghi nhận đúng vào Context và không tuyên bố đã ghi GDD chính.


## GDD Q428 — ZIMBO ƯU TIÊN PLAYER, THỈNH THOẢNG ĐÁNH VÀO ĐỒ VẬT (07/11/2026)

**[ĐÃ CHỐT — A + GHI CHÚ]** Người dùng xác nhận nguyên văn: “GDD — Q428 — AI Zimbo có thể tấn công những mục tiêu nào ngoài Player: A. Chỉ chủ động tấn công Player; phá vật cản khi cần mở đường truy đuổi”. Ghi chú: “kiểu lâu lâu có thể zimbo đánh vài cái vào đồ vật”.

**Quy tắc:** Player là mục tiêu chủ động chính của Zimbo. Khi truy đuổi, ưu tiên đi vòng và chỉ phá vật cản có thể phá hủy nếu không còn đường hợp lệ (Q423). **Ngoại lệ được người dùng bổ sung:** Zimbo đôi khi có hành vi tự phát đánh vài cái vào đồ vật xung quanh, kể cả khi không truy đuổi Player; hành vi này không biến công trình thành mục tiêu phá hủy có hệ thống. Khi Chunk Unload, không gây damage hay phá công trình (Q425). **Chưa chốt** danh sách vật có thể bị đánh, tần suất, số đòn và quy tắc gián đoạn. **Q429 đã chốt gây sát thương thật lên đồ vật có HP và phá hủy được**, không chỉ đánh animation. Không tự gán các thông số cân bằng.

**[TRẠNG THÁI]** Đã chốt GDD Q428; chưa code/compile/test Unity; không sửa `main`. GDD chính đã đồng bộ Q414–Q428 và cập nhật sổ câu hỏi trên `ai-context`. Mã kế tiếp: **Q429**, chỉ hỏi nếu là vấn đề mới có giá trị.


## GDD Q429 — ZIMBO ĐÁNH NGẪU NHIÊN GÂY DAMAGE THẬT CHO ĐỒ VẬT HỢP LỆ (07/11/2026)

**[ĐÃ CHỐT — A]** Xác nhận nguyên văn: “GDD — Q429 — Đòn đánh ngẫu nhiên của Zimbo vào đồ vật có gây sát thương thật không: A. Có, nếu đồ vật có HP và có thể phá hủy thì đòn đánh trừ HP thật”.

**Thiết kế:** Khi Zimbo tự phát đánh vài đòn vào đồ vật theo Q428, các cú đánh hợp lệ thực sự trừ HP nếu vật thể **có HP và thuộc loại phá hủy được**. Không áp dụng damage cho đồ vật không có HP/không phá hủy được. Không chuyển thành AI phá công trình có chủ đích và liên tục. Giữ Q423 (ưu tiên đi đường vòng; phá vật cản cần thiết khi không còn đường) và Q425 (không gây damage/phá công trình trong Chunk Unload).

**[CHƯA CHỐT]** Xác suất, lượng damage, số đòn tự phát, danh sách loại vật thể nhận damage và lựa chọn mục tiêu. Thông số cân chỉnh cần chỉnh Inspector khi triển khai.

**[ĐỒNG BỘ]** Q429 đã cập nhật vào GDD chính và sổ câu hỏi tại nhánh `ai-context`; mã câu hỏi mới tiếp theo là **Q430**. **[CHƯA CODE/TEST UNITY]** Không sửa `main`.


## GDD Q430 — MỖI LOẠI TIẾNG ĐỘNG CÓ PHẠM VI THU HÚT ZIMBO RIÊNG (07/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q430 — Zimbo phân biệt độ lớn của tiếng động như thế nào: A. Mỗi loại nguồn tiếng động có phạm vi thu hút Zimbo riêng, chỉnh được trong Inspector”.

**Quy tắc:** Mỗi loại nguồn tiếng động hợp lệ có phạm vi/bán kính thu hút Zimbo **riêng và có thể cấu hình qua Unity Inspector** (Tooltip tiếng Việt), dùng trong hệ thống thính giác/điều tra Q419. Không dùng chung một bán kính cho mọi tiếng động và không giới hạn chỉ hai mức lớn/nhỏ. Kết hợp các quy tắc AI hiện hành Q418–Q420 và Q427, không làm Zimbo biết chính xác mọi tọa độ Player xuyên vật cản khi thiếu dữ kiện.

**[CHƯA CHỐT]** Danh sách nguồn tiếng, trị số bán kính, độ chính xác của vị trí âm, Q431 đã chốt vật cản không làm suy giảm/chặn âm thanh, ưu tiên khi đang truy đuổi và xử lý nhiều tiếng động. Không tự mặc định các trường hợp chưa quyết định.

**[ĐỒNG BỘ]** GDD chính và sổ câu hỏi đã bổ sung Q430 trên `ai-context`. Mã câu hỏi mới tiếp theo là **Q431**. **[CHƯA CODE/TEST UNITY]** Không sửa `main`.


## GDD Q431 — KHÔNG GIẢM HOẶC CHẶN TIẾNG ĐỘNG VÌ VẬT CẢN (07/11/2026)

**[ĐÃ CHỐT — B]** Xác nhận nguyên văn: “GDD — Q431 — Vật cản có ảnh hưởng đến khả năng nghe của Zimbo không: B. Không, Zimbo nghe theo bán kính riêng bất kể vật cản”.

**Quy tắc:** Mỗi nguồn âm vẫn có **bán kính thu hút riêng** (Q430). Tường, nhà hoặc các vật cản không giảm bán kính và không chặn tiếng động; Zimbo ở trong phạm vi có thể nghe và điều tra (Q419). **Không áp dụng cho tầm nhìn:** Zimbo không nhìn xuyên tường và không định vị Player chính xác chỉ vì nghe được âm thanh. Việc tiếp cận vẫn dùng đường đi hợp lệ theo Q423. Các hành vi Q418–Q420 và Q427 giữ nguyên.

**[CHƯA CHỐT]** Độ rộng khu vực điều tra âm (Q432 đã chốt chỉ là vùng nghi ngờ rộng), ưu tiên nhiều nguồn âm, nguồn âm cụ thể và thông số từng bán kính. Các giá trị đều có thể cấu hình phù hợp Unity Inspector, có Tooltip tiếng Việt.

**[ĐỒNG BỘ]** Q431 đã được thêm vào GDD và sổ câu hỏi trên nhánh `ai-context`, mã câu hỏi kế tiếp là **Q432**. **[CHƯA CODE/TEST UNITY]** Không sửa `main`.


## GDD Q432 — ZIMBO CHỈ PHÁT HIỆN VÙNG NGHI NGỜ RỘNG TỪ TIẾNG ĐỘNG (08/11/2026)

**[ĐÃ CHỐT — B]** Người dùng xác nhận nguyên văn: “GDD — Q432 — Zimbo xác định vị trí nguồn tiếng động chính xác đến mức nào: B. Chỉ xác định vùng nghi ngờ tương đối rộng, đến điều tra bằng tầm nhìn và thính giác”.

**Quy tắc:** Khi có tiếng động hợp lệ trong bán kính nghe theo loại nguồn âm (Q430), Zimbo chỉ nhận biết **vùng nghi ngờ tương đối rộng quanh nơi phát âm**, không biết tọa độ chính xác của nguồn tiếng hay Player chỉ vì nghe thấy. AI đi đến vùng nghi ngờ và dùng **tầm nhìn + thính giác** (Q419) để tìm. Nếu phát hiện Player thì truy đuổi; không tìm được thì xử lý tìm kiếm/bỏ cuộc theo hành vi AI Q418. Không cập nhật tọa độ Player liên tục khi không có dữ liệu. Q431 vẫn cho nghe xuyên vật cản về mặt phạm vi nhưng không cho thấy hoặc đi xuyên tường. Tình huống bị tấn công từ xa Q427 vẫn sử dụng vùng nghi ngờ riêng như đã chốt.

**[CHƯA CHỐT]** Bán kính/kích thước vùng nghi ngờ, điểm điều tra, thời gian, ưu tiên nhiều nguồn tiếng hoặc tín hiệu khi đang truy đuổi Player. Các tham số cân chỉnh cần Tooltip tiếng Việt và Unity Inspector.

**[ĐỒNG BỘ]** Q432 đã ghi vào GDD chính và sổ câu hỏi nhánh `ai-context`; mã câu hỏi mới tiếp theo **Q433**. **[CHƯA CODE/TEST UNITY]** Không sửa `main`.


## GDD Q433 — KHI CÒN THEO DẤU PLAYER, ZIMBO KHÔNG BỎ TRUY ĐUỔI VÌ TIẾNG ĐỘNG KHÁC (08/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q433 — Khi đang truy đuổi Player, Zimbo có bị phân tâm bởi tiếng động khác không: A. Ưu tiên Player khi còn theo dấu, chỉ cân nhắc tiếng động khác khi mất dấu”.

**Quy tắc:** Zimbo đang đuổi và **còn theo dấu Player** thì ưu tiên Player, không bỏ mục tiêu chỉ vì tiếng động khác. Khi **mất dấu**, AI mới có thể cân nhắc tiếng mới và tiếp tục xử lý tìm kiếm/bỏ cuộc theo Q418. Tiếng động mới vẫn chỉ cho vùng nghi ngờ rộng Q432; mỗi nguồn có bán kính riêng Q430; vật cản không suy giảm nghe Q431; điều tra tầm nhìn/thính giác Q419. Không tự quy định rằng mất dấu phải lập tức bỏ vị trí cuối hoặc chuyển sang tiếng gần nhất. Cơ chế cảnh báo đàn Q420 vẫn giữ.

**[CHƯA CHỐT]** Cách xác định đang theo dấu trong code, xếp ưu tiên vị trí cuối và âm mới sau khi mất dấu, nhiều nguồn âm đồng thời. Không tự quyết số/thuật toán.

**[ĐỒNG BỘ]** GDD chính và sổ câu hỏi đã thêm Q433 trên `ai-context`; mã câu hỏi mới tiếp theo là **Q434**. **[CHƯA CODE/TEST UNITY]** Không sửa `main`.


## GDD Q434 — TẦM NHÌN ZIMBO LÀ HÌNH NÓN PHÍA TRƯỚC (08/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q434 — Phạm vi tầm nhìn của Zimbo được xác định như thế nào: A. Hình nón phía trước, góc nhìn và khoảng cách phát hiện chỉnh được trong Inspector”.

**Quy tắc:** Tầm nhìn Zimbo chỉ quan sát theo **hình nón phía trước**, với **góc nhìn** và **khoảng cách phát hiện** độc lập, cả hai chỉnh được trong Unity Inspector (Tooltip tiếng Việt). Phát hiện Player qua tầm nhìn phải hợp lệ theo vùng quan sát và điều kiện không bị che khuất; không tự thêm quan sát 360° hay nhìn xuyên tường. Thính giác Q419, Q430–Q432 hoạt động độc lập, không bị Q434 thu hẹp. Khi mất dấu và điều tra tiếp tục theo Q418/Q433.

**[CHƯA CHỐT]** Góc/tầm xa mặc định, điểm kiểm tra khi che khuất một phần, độ cao phát tia, tốc độ cập nhật, quay đầu/tìm kiếm theo hướng. Không tự đặt thông số.

**[ĐỒNG BỘ]** Đã thêm Q434 vào GDD chính và sổ câu hỏi trên `ai-context`; mã câu tiếp theo **Q435**. **[CHƯA CODE/TEST UNITY]** Không sửa `main`.


## GDD Q435 — CHỈ ZIMBO TRỰC TIẾP PHÁT HIỆN PLAYER GỬI CẢNH BÁO, KHÔNG RELAY (08/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q435 — Cảnh báo phát hiện Player có được truyền tiếp giữa nhiều Zimbo không: A. Chỉ Zimbo trực tiếp phát hiện Player truyền cảnh báo đến các Zimbo gần nó, không truyền tiếp”.

**Quy tắc:** Chỉ **cá thể Zimbo tự phát hiện Player hợp lệ** mới truyền cảnh báo tới các Zimbo gần nó theo Q420. Các cá thể **chỉ nhận cảnh báo** có thể tham gia điều tra hoặc truy đuổi, nhưng **không truyền tiếp thông tin nhận được** tới cá thể ở ngoài phạm vi liên lạc ban đầu. Nếu tự phát hiện Player sau đó thì có thể phát cảnh báo mới dựa trên nguồn phát hiện trực tiếp của chính nó. Không xây dựng chuỗi relay cảnh báo nhiều tầng hay mặc định mọi Zimbo trên World biết vị trí Player. Q419–Q421, Q432 và Q434 giữ nguyên.

**[CHƯA CHỐT]** Nội dung chính xác truyền trong cảnh báo, bán kính liên lạc mặc định, thời gian có hiệu lực, xử lý nhiều nguồn cảnh báo. Các thông số cần chỉnh trong Inspector và Tooltip tiếng Việt nếu triển khai.

**[ĐỒNG BỘ]** Q435 đã cập nhật trong GDD chính và sổ câu hỏi trên `ai-context`; mã câu mới tiếp theo **Q436**. **[CHƯA CODE/TEST UNITY]** Không sửa `main`.


## GDD Q436 — ZIMBO NHẬN CẢNH BÁO CHỈ BIẾT VÙNG NGHI NGỜ RỘNG QUANH PLAYER (08/11/2026)

**[ĐÃ CHỐT — A]** Người dùng xác nhận nguyên văn: “GDD — Q436 — Zimbo nhận cảnh báo từ đồng loại biết vị trí Player chính xác đến mức nào: A. Nhận vùng nghi ngờ rộng quanh Player để điều tra, không biết vị trí chính xác”.

**Quy tắc:** Zimbo nhận cảnh báo theo Q420/Q435 chỉ biết **khu vực nghi ngờ rộng quanh Player**, không nhận tọa độ chính xác hay cập nhật vị trí Player liên tục. Nó có thể tìm đường đến khu vực và điều tra bằng tầm nhìn, thính giác Q419; khi tự phát hiện Player thì áp dụng truy đuổi, khi không tìm thấy thì quay về hành vi tìm kiếm/bỏ cuộc Q418. Không chuyển cảnh báo thành khả năng nhìn xuyên vật cản; tầm nhìn hình nón Q434 vẫn giữ. Q435 không cho cá thể chỉ nhận cảnh báo truyền tiếp cho cá thể khác. Đây là cơ chế vùng nghi ngờ tương tự nguyên tắc nhận biết nguồn tiếng Q432 và nhận đòn tấn công chưa phát hiện Player Q427.

**[CHƯA CHỐT]** Kích thước vùng nghi ngờ, thời gian tồn tại cảnh báo, quy tắc cập nhật khi người phát tiếp tục phát hiện, cách xử lý nhiều cảnh báo cùng lúc và thuật toán chọn điểm điều tra. Thông số nếu dùng Inspector phải có Tooltip tiếng Việt.

**[ĐỒNG BỘ]** Đã thêm Q436 vào GDD chính và sổ câu hỏi trên `ai-context`; mã câu tiếp theo **Q437**. **[CHƯA CODE/TEST UNITY]** Không sửa `main`.


## GDD Q437 — ZIMBO KÊU CẢNH BÁO; DỪNG HỎI VI MÔ, CHUYỂN SANG UNITY (08/11/2026)

**[ĐÃ CHỐT — A]** Nguyên văn: “GDD — Q437 — Khi phát hiện Player, Zimbo có phát ra tiếng kêu cảnh báo không: A. Có, Zimbo phát tiếng kêu cảnh báo Player có thể nghe, cơ chế cảnh báo AI vẫn theo Q420 và Q435”. Ghi chú nguyên văn: “sao hỏi hoài z tôi cần làm unity hỏi ý chính đầy đủ đi”.

**Thiết kế:** Khi tự phát hiện Player, Zimbo phát tiếng kêu cảnh báo mà Player nghe được. Cảnh báo AI vẫn chỉ từ cá thể tự phát hiện đến Zimbo gần (Q420/Q435), không relay và chỉ truyền vùng nghi ngờ rộng (Q436). Chưa chốt file âm thanh, âm lượng, cooldown hay tần suất lặp; không biến từng thông số thành một câu GDD mới.

**[ƯU TIÊN MỚI — ĐỪNG TIẾP TỤC Q438 MÁY MÓC]** Người dùng không muốn bị hỏi nối tiếp các tình huống nhỏ, muốn **triển khai Unity ngay sau các quyết định chính**. Chỉ hỏi khi gặp khoảng trống thiết kế cấp hệ thống không thể giải quyết từ GDD; thông số cân chỉnh đưa vào Unity Inspector với Tooltip tiếng Việt. Không tự đặt Q438 cho câu hỏi vi mô. Giữ Q438 làm mã tiếp theo khi thật sự cần.

**[ĐỐI CHIẾU CODE — MAIN 08/11/2026]** Unity 6000.0.70f1, URP 17.0.4, AI Navigation 2.0.16. Đã đọc `Assets/_Project/Scripts/Enemies/ZimboEnemyMovement.cs`: script dùng NavMeshAgent + CharacterController, tìm Player và đuổi dựa trên phạm vi khoảng cách đơn giản. Chưa thấy logic tầm nhìn hình nón Q434, tiếng động Q430–Q432, tìm kiếm/mất dấu Q418, cảnh báo Q420/Q435/Q436 trong script này. `ZimboEnemyVisual.cs`, `ZimboEnemyHealth.cs`, `PF_ZimboSmall.prefab` hiện có trên main. Đề xuất mốc Unity kế tiếp: triển khai nhận biết/AI Zimbo theo GDD bằng cách sửa tối thiểu và bảo toàn hệ movement/visual/health đang có; sau đó hoàn thiện đòn đánh Zimbo và Player HP, chết/hồi sinh, Spawner. Cần đối chiếu bản Unity local nếu khác GitHub trước khi thay code. **Chưa chạy Unity/compile/test, không sửa main.**

**[ĐỒNG BỘ]** Q437 đã ghi vào GDD chính và sổ câu hỏi trên `ai-context`; tạm dừng chuỗi câu hỏi; mã Q438 chỉ dùng cho câu hỏi lớn mới thật sự. Không sửa `main`.

## ROADMAP TRIỂN KHAI UNITY V1 — 08/11/2026 (M00–M30)

**[ĐÃ COMMIT TÀI LIỆU, CHƯA PHẢI CODE UNITY/TEST]** Theo yêu cầu ngày 08/11/2026 phải trình bày lộ trình và lưu lên GitHub, đã tạo tài liệu riêng **`ZIMBO_UNITY_IMPLEMENTATION_ROADMAP_V1.md`** trên nhánh **`ai-context`**. Roadmap có M00–M30, thứ tự tuần tự theo phụ thuộc, yêu cầu không làm demo hoặc dở dang, tiêu chí khóa mốc và mẫu ghi tiến độ. **Đọc file roadmap này khi tiếp tục làm Unity**, cùng GDD mới nhất và Context; không dùng lộ trình cũ chưa lưu/những giai đoạn thu gọn trong chat thay cho file chuẩn.

**[TRẠNG THÁI MỚI NHẤT]** Người dùng đã xác nhận các cơ chế chiến đấu cũ hoạt động bình thường trong Unity và Console không có lỗi; không bắt kiểm thử lại hàng loạt. `main` được đối chiếu trước khi lập roadmap ở gameplay commit `d7a6cc427a86f0af32f64de695d58f95f1719730`. Hai mã **`ZimboWorldSaveSystem.cs`**, **`ZimboWorldTime.cs`** chỉ **đã gửi nguyên file trong chat**, chưa có bằng chứng import, compile, test hoặc commit gameplay; chúng thuộc mốc **M01**, chưa được đánh dấu hoàn thành. Việc commit tài liệu trên `ai-context` **không** thay cho checkpoint Unity trên `main`. Không đưa code/gameplay lên nhánh tài liệu.

**[NGUYÊN TẮC TIẾP TỤC]** Khi người dùng nói “tiếp”, phải tiếp tục mốc đang mở, tránh quay lại hỏi các câu đã xác nhận, không tự tạo câu Q438, không tạo hệ thống placeholder để đi tiếp. GDD chính thức vẫn là nguồn quyết định gameplay, roadmap là kế hoạch thực thi và có thể cập nhật khi phụ thuộc/ý định được chốt lại.

## M01 — BẮT ĐẦU TRIỂN KHAI UNITY 08/11/2026

**[ĐANG TRIỂN KHAI — CHƯA KIỂM THỬ]** Người dùng yêu cầu “ròi bắt đầu m01”. Đã đọc lại roadmap `ZIMBO_UNITY_IMPLEMENTATION_ROADMAP_V1.md`, GDD Q209–Q211, Q114–Q115 và `main` script/scene. Đã cung cấp **nguyên mã qua chat** cho ba file dự định tạo trong Unity local: `Assets/_Project/Scripts/World/ZimboWorldSaveSystem.cs`, `Assets/_Project/Scripts/World/ZimboWorldTime.cs` và `Assets/_Project/Editor/ZimboWorldManagerEditor.cs`. Hệ thống thiết kế hỗ trợ nhiều World ID/Seed, Save theo participant, World Time 15 phút/ngày, lịch 2050, ngày 05:00–19:00, Blood Moon 14–16; Editor quản lý World dùng API thật. **Chưa có bằng chứng ba file đã được copy/compile/test hoặc push gameplay. Không đánh dấu M01 xong.**

**[RÀ SOÁT AN TOÀN CẦN SỬA TRƯỚC NGHIỆM THU]** Trong phiên bản đầu `ZimboWorldSaveSystem.cs` vừa gửi, luồng khôi phục từ backup trong trường hợp Save chính hỏng cần gia cố: nếu load từ backup thành công nhưng Save kế tiếp gọi `File.Replace` khi primary đã hỏng thì có nguy cơ bản backup bị ghi đè bằng primary lỗi. Cần sửa và gửi **nguyên file thay thế** trước khi dùng với dữ liệu quan trọng, không sửa dạng patch. Đồng thời phải test chuyển World bằng API, Save/Load, backup failover, tính nguyên tử/tính toàn vẹn, vòng đời participant và World Time qua ranh giới 05:00/19:00. Không ghi code gameplay lên `main` khi chưa được người dùng áp dụng và xác nhận.

**[KHÔNG HỎI LẠI]** Nền tảng combat cũ đã được người dùng xác nhận hoạt động, không kiểm tra lại hàng loạt. Tiếp tục hoàn thiện và nghiệm thu **M01**, không nhảy sang M02 và không giả lập chức năng phụ thuộc.

## M01 — XÁC NHẬN WORLD SYSTEMS KHỞI CHẠY TRONG UNITY 08/11/2026

**[NGƯỜI DÙNG ĐÃ XÁC NHẬN — PHẠM VI HẸP]** Người dùng báo “oke ZimboWorldSystems đã hoạt động”. Chỉ xác nhận GameObject/hệ thống World Systems chạy trong Unity theo trải nghiệm của người dùng, **không đồng nghĩa** đã nghiệm thu toàn bộ M01 (nhiều World, lưu/tải, phục hồi từ backup hỏng, ngày/đêm, Blood Moon). Đã nhắc checkpoint cho phần đang chạy nhưng **chưa có bằng chứng đã commit gameplay lên `main`**. Tiếp tục M01, ưu tiên sửa lỗi backup ghi đè đã nhận diện và hoàn thành kiểm thử chức năng thật, không nhảy M02.

## M01 — XÁC NHẬN HOẠT ĐỘNG VÀ COMMIT GAMEPLAY (08/11/2026)

**[USER CONFIRMED]** Người dùng trả lời “rồi hoạt động rồi” sau khi chạy bản sửa SaveSystem trên Unity, xác nhận M01 WorldSystems/Save/Time đang hoạt động. Không yêu cầu test lại những bước đã trả lời. **[MAIN COMMITTED]** `main` commit `32714a506eaf59a399350bef429df95ebf1e2327` (`M01: World Systems initial working version`) đã đưa World Save/Time/Editor vào repo cùng Scene; commit sau `4961b173a7f9d51e7122ffad4ece2dbdddaae81e` (`Complete M01 - World Save and World Time`) đã cập nhật `ZimboWorldSaveSystem.cs`. **Không bịa log QA:** chưa có bằng chứng kiểm thử tự động cho file corruption/backup hoặc bản PC Build ngoài Unity. **Mốc kế tiếp:** M02 Player HP/damage/heal và HUD HP, đọc Player prefab và các code combat trước khi viết. Giữ nguyên code M01 và vũ khí đã test.

## 08/11/2026 — TIẾP TỤC M02 SAU XÁC NHẬN M01

**[HIỆN TRẠNG ĐƯỢC XÁC MINH]** Người dùng đã xác nhận M01 hoạt động trong Unity; `main` HEAD `4961b173a7f9d51e7122ffad4ece2dbdddaae81e` là commit `Complete M01 - World Save and World Time`. Sau khi người dùng hỏi Map vô hạn đã làm chưa, AI giải thích rõ M07 Infinite World/Chunk chưa triển khai, còn trên roadmap nằm sau M02–M06. Người dùng đáp “oke vậy tiếp tục”; tiếp tục M02 theo thứ tự hiện tại, chưa được hiểu là lệnh đảo roadmap.

**[M02 CHƯA ÁP DỤNG]** Hai file `Assets/_Project/Scripts/Player/ZimboPlayerHealth.cs`, `Assets/_Project/Scripts/Player/ZimboPlayerHealthHUD.cs` đã được gửi nguyên file ở chat; truy vấn `main` hiện tại trả 404 cho cả hai, không có bằng chứng đã import/compile/test trong Unity. Đã cung cấp hướng dẫn gắn HP vào Player prefab, Canvas HUD cùng phép thử damage/heal/Save/Load; chỉ tiếp tục chức năng sau khi người dùng xác nhận M02 thực sự chạy. Không làm lại hệ Save/Time đã test hoặc coi M07 Map hoàn thành.

## M02 — HP HUD DÙNG UI SLIDER VÀ TEXTMESHPRO (08/11/2026)

**[YÊU CẦU NGƯỜI DÙNG]** Người dùng cho biết Health Fill không hoạt động vì họ đang dùng **Unity UI Slider**, trong khi HUD trước đó dùng `Image.fillAmount`. AI đã cung cấp **nguyên file thay thế** `Assets/_Project/Scripts/Player/ZimboPlayerHealthHUD.cs` trong chat, đổi trường `healthFill : Image` sang **`healthSlider : UnityEngine.UI.Slider`**, thiết lập `minValue=0`, `maxValue=MaxHealth`, `SetValueWithoutNotify(CurrentHealth)`; chữ dùng **`TextMeshProUGUI`**, không có Legacy Text. Hướng dẫn phải gắn **component Slider trên GameObject gốc của thanh**, không gắn Image Fill con; cấu hình `Fill Rect` trỏ đến RectTransform của đối tượng Fill, loại bỏ Handle nếu không cần và dùng Transition None để tránh màu disabled khi Slider không tương tác.

**[TRẠNG THÁI]** GitHub `main` HEAD `4961b173a7f9d51e7122ffad4ece2dbdddaae81e` tại thời điểm đọc, không tìm thấy cả `ZimboPlayerHealthHUD.cs` và `ZimboPlayerHealth.cs` trên main. Code đã gửi trong chat, **chưa có bằng chứng đã cập nhật hoặc kiểm thử Unity local**, chưa có commit gameplay; không tự ghi lên `main`. Chỉ nghiệm thu M02 sau xác nhận của người dùng. Quy tắc TMP toàn dự án đã được lưu tại `AI_PROJECT_WORKING_RULES.md` §6.3.

## M02 — ANIMATION CHẾT PLAYER VÀ HIỆU ỨNG HP SLIDER (09/11/2026)

**[YÊU CẦU MỚI — 09/11/2026]** Người dùng xác nhận hệ HP/Slider đang hoạt động nhưng **Player chưa có animation chết khi HP=0**, đồng thời yêu cầu **thanh máu trượt mượt khi hồi/mất**, **rung nhẹ khi nhận sát thương**, **Fill sáng nhẹ khi hồi máu**. Giữ dùng Unity UI Slider và chữ TextMeshPro theo quy tắc §6.3; không dùng Legacy Text, không phá Weapon/Movement đang hoạt động.

**[ĐÃ ĐỐI CHIẾU ASSET THẬT]** `main` HEAD khi kiểm tra: `4961b173a7f9d51e7122ffad4ece2dbdddaae81e`. Player prefab có `Visual/Body` mang Animator và SpriteRenderer; `Body.controller` chỉ có Idle/Run, **chưa có state Death**. Asset `Assets/_Project/Art/PostApocalypse_AssetPack_v1.1.2/Character/Main/Death/` có Sprite Sheet `Character_side_death1-Sheet6.png`, `Character_side-left_death1-Sheet6.png`, cùng 2 bộ `_NoHands`, đã slice sáu sprite mỗi bộ. Bởi vậy, lựa chọn kỹ thuật không sửa Animator Controller: component mới trên Player ngừng Animator lúc chết và tự phát sprite Death được gán từ sheet, giữ frame cuối; có context menu Editor tự gán sprite; hướng Up/Down dùng mặt side phù hợp do asset không có Death hướng Up/Down. Không tạo đồ họa Death mới.

**[CODE ĐƯỢC CHUẨN BỊ ĐỂ BÀN GIAO — CHƯA XÁC MINH UNITY]** Hai file liên quan: tạo mới `Assets/_Project/Scripts/Player/ZimboPlayerDeathAnimation.cs`, thay nguyên file `Assets/_Project/Scripts/Player/ZimboPlayerHealthHUD.cs` (giữ `Slider`, `TextMeshProUGUI`, event `DamageTaken`/`HealthRestored`, SmoothDamp unscaled, rung nhẹ RectTransform và Color.Lerp Fill về trắng rồi khôi phục). Không sửa `ZimboPlayerHealth.cs`, `ZimboPlayerMovement.cs`, Animator Controller hoặc `main` qua GitHub; local Unity có thể mới hơn `main`. Sau khi người dùng thử, xác nhận đúng rồi mới nghiệm thu M02/nhắc gameplay commit.

## M02 — SỬA ANIMATION CHẾT SANG ANIMATOR HIỆN CÓ (09/11/2026)

**[CHỈ ĐẠO USER — ƯU TIÊN MỚI NHẤT]** Bỏ cách `ZimboPlayerDeathAnimation.cs` cũ chứa mảng sprite (`deathRight`, `deathLeft`, `deathRightNoHands`, `deathLeftNoHands`) và thay sprite trong Update. Người dùng yêu cầu **thực hiện ngay, chỉ cung cấp code + hướng dẫn**, không giải thích dài. Dùng Animator trên `Player/Visual/Body` hiện có. **Không tạo thêm danh sách sprite gán tay trong Inspector.**

**[ĐÃ TẠO GÓI CÀI ĐẶT, CHƯA TEST UNITY]** Hai file C# mới đã được tạo trong phiên:
- `Assets/_Project/Scripts/Player/ZimboPlayerDeathAnimation.cs` — thay hoàn toàn file cũ, nhận sự kiện `ZimboPlayerHealth.Died`/`HealthChanged`, `Animator.Play` state `Death_Left` hoặc `Death_Right` trên `Body.controller`, giữ frame cuối khi không có transition, khôi phục Animator speed/updateMode khi HP reset. Không còn danh sách sprite hoặc phát sprite thủ công.
- `Assets/_Project/Editor/ZimboPlayerDeathAnimatorSetup.cs` — menu `Tools > Zimbo > Player > Generate Death Animations`; tự đọc 6 sprite mỗi bộ từ `Character/Main/Death/Character_side_death1-Sheet6.png` và `Character_side-left_death1-Sheet6.png`, tạo hoặc cập nhật `Assets/_Project/Art/Animation/Death/Death_Right.anim`, `Death_Left.anim`, gắn hai state vào `Assets/_Project/Art/Animation/Body.controller` hiện có mà không xóa Idle/Run hay đổi override controller. Clip không loop. Đặt bên dưới thư mục Editor để dùng UnityEditor API.
- Đã đóng gói ZIP theo đường dẫn `Assets/...` để người dùng giải nén vào **thư mục gốc Unity project**. Nếu đã gắn component Death cũ, ghi đè C# giữ class `ZimboPlayerDeathAnimation`, Inspector sprite arrays cũ tự biến mất; nếu chưa gắn, Add Component vào Player. Không cần sửa ZimboPlayerHealth, HP Slider/TMP.
**[QUY TẮC]** Gói chỉ được bàn giao qua file; chưa chạy Unity Editor nên không khẳng định compile hay test. **Chưa commit gameplay vào `main`** vì local Unity có thể mới hơn GitHub và chưa được xác nhận gói chạy. User sẽ nhấn Play và test giảm HP xuống 0, phải phát Death sau đó giữ frame cuối, editor Reset Health trở lại bình thường.

## M02 — SỬA HUD THẬT VÀ DEATH BODY + WEAPON (09/11/2026)

**[ĐÍNH CHÍNH NGƯỜI DÙNG]** HP HUD vẫn chưa đạt yêu cầu khi mất/hồi HP; Player Death phải sử dụng **Body có tay khi không trang bị** và **Body NoHands + animation Death của Weapon khi đang trang bị**, không được ẩn vũ khí đang cầm hoặc dùng Body có tay cho mọi trường hợp. Người dùng yêu cầu giao nguyên file C# kèm đường dẫn chính xác ngay trên từng code block, Inspector và các bước test; không bàn giao bằng ZIP thay cho inline.

**[ĐỐI CHIẾU REPO MAIN]** `Player/Visual/Body` có SpriteRenderer và Animator `Body.controller`, `Player/Visual/Weapon` có SpriteRenderer và `WeaponVisualDirection`, sử dụng `WeaponVisualData`. Enum `WeaponAnimationType.Death` đã có sẵn; `WV_AK`, `WV_Pistol`, `WV_Shotgun`, `WV_Bat` đều có Death frames cho hai hướng Left và Right; hướng Up/Down không có Death sheets. Body asset Death1 có 4 sheet 6 frames: trái/phải có tay và trái/phải NoHands. `PlayerEquipmentVisual.IsEquipped` là điều kiện trang bị.

**[PHƯƠNG ÁN M02 MỚI CHƯA TEST UNITY]** Thay toàn bộ 3 file code:
1. `Assets/_Project/Scripts/Player/ZimboPlayerHealthHUD.cs`: giữ Slider+TMP, đọc `ZimboPlayerHealth.CurrentHealth/MaxHealth` mỗi frame thay vì phụ thuộc riêng vào event DamageTaken/HealthRestored, `SmoothDamp` Value (unscaled), rung nhẹ RectTransform khi HP giảm, Fill Image đổi màu sáng khi HP tăng, reset hiệu ứng khi WorldLoaded; mọi thông số sửa Inspector.
2. `Assets/_Project/Scripts/Player/ZimboPlayerDeathAnimation.cs`: chọn state Animator `Death_Unarmed_Left/Right` (Body có tay) khi không trang bị; `Death_Armed_Left/Right` (Body NoHands) khi đang trang bị, đồng thời lấy `WeaponVisualData.GetDirection(side).GetAnimation(WeaponAnimationType.Death)` để phát Death sprite trên SpriteRenderer hiện có, đồng bộ theo thời gian Body Animator; tạm dừng `WeaponVisualDirection` để tránh ghi đè Death, sau revive restore reference/trang bị/state. **Không tạo thêm mảng sprite gán tay hoặc Weapon Animator Controller mới.**
3. `Assets/_Project/Editor/ZimboPlayerDeathAnimatorSetup.cs`: menu `Tools/Zimbo/Player/Generate Death Animations`; tự tạo 4 clip Body và 4 state trên `Body.controller` từ asset đúng có tay/NoHands, không xóa Idle/Run, không sửa override.
**[TRẠNG THÁI]** Code đã chuẩn bị và phải phát nguyên file cho người dùng; `main` chưa cập nhật; chưa xác nhận Unity compile/test; M02 vẫn đang triển khai. Không coi các bản cũ bằng tay hoặc ZIP là nghiệm thu. Nhánh `feature/ai-project-memory` có tin nhắn nguyên văn góp ý mới.

## M02 — FIX HUD FX + DEBUG HP=0 + PIVOT SOURCE (09/11/2026)

**[TRẠNG THÁI LATEST]** Người dùng báo HP Slider chưa thấy hiệu ứng, Sprite Death có tâm/pivot lệch; cần biết chính xác sheet Death và một lệnh thử đưa HP về 0 ngay không phải nhấn 25 damage bốn lần. Chưa có xác nhận nghiệm thu M02.

**[ĐÃ KIỂM TRA FILE META VÀ DATA]** Body Death1 thực tế: `Assets/_Project/Art/PostApocalypse_AssetPack_v1.1.2/Character/Main/Death/`, bốn sheet `Character_side_death1-Sheet6.png`, `Character_side-left_death1-Sheet6.png`, `Character_side_death1_NoHands-Sheet6.png`, `Character_side-left_death1_NoHands-Sheet6.png`, sáu frame mỗi sheet `_00.._05`, tất cả pivot riêng của SpriteRect là **(0.5,0)**, cũng như các Idle body; giá trị top-level import pivot (0.5,0.5) KHÔNG phải pivot từng sprite. Weapon Death có 6 frames/side, pivot lần lượt AK Right (0.3,0.5) Left (0.7,0.5), Pistol Right (0.3,0.4) Left (0.6,0.5), Shotgun Right (0.2,0.3) Left (0.8,0.3), Bat both (0.5,0). Bên cạnh pivot, vị trí/rotation `Player/Visual/Weapon` có thể gây lệch khi Death.

**[ĐÃ BÀN GIAO CODE TRONG CHAT — CHƯA TEST UNITY]** Full replacement `Assets/_Project/Scripts/Player/ZimboPlayerHealthHUD.cs`, Slider + TextMeshPro, polling `ZimboPlayerHealth`, smooth Value, shake `HPShakeRoot`, flash `HealFlashOverlay` (Image trắng alpha0 là con của `Slider/Fill Area/Fill`), context menu HUD `Test HUD/01 - Test mat HP: Smooth + Shake` và `Test HUD/02 - Test hoi HP: Smooth + Flash` dùng preview UI không đổi HP. New Editor script `Assets/_Project/Editor/ZimboPlayerHealthQuickTestEditor.cs` cung cấp `CONTEXT/ZimboPlayerHealth/Test - Dua HP ve 0 ngay` gọi `TakeDamage(CurrentHealth+1, GUID)` để kích hoạt chuỗi thật trong một lần. Không sửa `ZimboPlayerHealth.cs` hay code combat. Hướng dẫn gắn reference Fill/Glow, test case và giải thích khi không thấy hiệu ứng. `main` đang chưa có Health/HUD file nên KHÔNG được ghi gameplay trực tiếp khi local chưa sync, không coi docs commit là checkpoint M02.

## M02 — Death1/Death2/Death3 và công tắc hiệu ứng máu (09/11/2026)

**[CHỐT YÊU CẦU]** Người dùng làm rõ Death2 và Death3 là hai biến thể hoạt ảnh cùng loại, khác chi tiết hình ảnh: **khi hiệu ứng máu TẮT, chỉ phát Death1; khi BẬT, mỗi lượt chết chọn ngẫu nhiên Death2 hoặc Death3 với xác suất ngang nhau**. Không chọn Death1 trong nhóm random bật máu. Chọn một lần mỗi lượt chết, giữ frame cuối. Hiện làm đủ cả ba variant, chưa xây Settings UI (để kết nối sau).

**[AUDIT ASSET LIVE]** Body dùng 12 sheet tại `Assets/_Project/Art/PostApocalypse_AssetPack_v1.1.2/Character/Main/Death/`: mỗi variant 2 hướng Left/Right × có tay/NoHands. **Death1 = 6 sprite mỗi sheet; Death2 và Death3 = 7 sprite mỗi sheet**; các sheet hướng phải Death2/3 có *tên* `Sheet6` nhưng *thực tế* 7 sprite; hướng trái sheet `Sheet7`. Pivot từng SpriteRect cả 12 sheet (0.5,0). `Body.controller` trên `main` chưa có Death state; `AOC_Player_Armed` dùng base `Body.controller`. Weapon Death frames vẫn đọc `WeaponVisualData.GetDirection(...).GetAnimation(WeaponAnimationType.Death)`, không phát sinh danh sách sprite runtime.

**[CODE BÀN GIAO, CHƯA UNITY TEST]** Hai file full replacement trong phản hồi: `Assets/_Project/Scripts/Player/ZimboPlayerDeathAnimation.cs` (mặc định `showBloodEffects=false`, cho Settings tương lai `SetBloodEffectsEnabled(bool)`, chọn Death1/2/3 theo quy tắc, Body Animator có tay/NoHands, Weapon Death đồng bộ với tiến độ Body, tiện chỉnh thêm deathWeaponPositionOffset, menu context Editor ép thử Death2/Death3 chỉ khi bật máu), và `Assets/_Project/Editor/ZimboPlayerDeathAnimatorSetup.cs` (menu Tools/Zimbo/Player/Generate Death Animations, tự tạo/cập nhật 12 clips + states; giữ tên bốn Death1 cũ `Death_Unarmed_Left/Right`, `Death_Armed_Left/Right`, thêm `Death2_...` và `Death3_...`). Hai file đặt đúng đường dẫn, không ghi đè main vì local Unity chưa được xác minh. GDD nguồn chuẩn cần đồng bộ khi nội dung có thể đọc đầy đủ và write hợp lệ; không tuyên bố đã đồng bộ GDD nếu chưa.

**[TEST]** Tắt máu => Death1 luôn; bật máu => random Death2/3; Editor context `Test/Death - Ep Death2 cho lan chet tiep`, `Test/Death - Ep Death3 cho lan chet tiep` giúp thử hai biến thể, kết hợp tool `CONTEXT/ZimboPlayerHealth/Test - Dua HP ve 0 ngay` đã bàn giao. Sau reset HP thử tay không/có trang bị, trái/phải, Save/Load; M02 vẫn **chưa nghiệm thu**, GitHub `main` chưa cập nhật.

## M02 — Debug hotkeys và HUD Slider/FX dễ quan sát (09/11/2026)

**[TÌNH TRẠNG NGƯỜI DÙNG]** Death1/2/3 đã hoạt động (người dùng nói mọi thứ ổn) nhưng HUD HP chưa thấy smooth/trượt tăng giảm, rung khi damage hoặc nháy sáng khi heal. Yêu cầu phím tắt ngay trong Play Mode thay cho menu Inspector: damage, heal, reset; có checkbox bật/tắt và cấu hình phím trong Inspector; tiện test HP=0. KHÔNG sửa Death Animation đã chạy.

**[CODE SỬA M02 — CHƯA TEST UNITY, BÀN GIAO FULL INLINE]**
1. Ghi đè `Assets/_Project/Scripts/Player/ZimboPlayerHealthHUD.cs` (lưu giữ component và các reference cũ): tự tìm/kiểm tra Slider.fillRect, chuyển giá trị `Slider` về normalized 0..1, mỗi thay đổi HP có tween Ease SmoothStep trong `sliderSmoothTime` giây theo `Time.unscaledDeltaTime`; chữ TMP cập nhật tức thì. Khi damage: rung ngang RectTransform + xoay vài độ để vẫn thấy khi có Layout Group, đồng thời Overlay đỏ. Heal: tự tạo `HealFlashOverlay` dưới Fill tại runtime (màu vàng-xanh alpha + pulse) — không chỉ đổi Image.color trắng của sprite Fill; tạo `ZimboDamageFlashOverlay` tương tự. Có ContextMenu test HUD độc lập, không đổi HP thật.
2. Tạo `Assets/_Project/Scripts/Player/ZimboPlayerHealthDebugHotkeys.cs` và gắn vào Player gốc: checkbox `enableDebugHotkeys` mặc định false; F8 damage 25 bằng `TakeDamage` (unique key), F9 Heal 25 qua **ContextMenu Health hiện có** hoặc API `Heal(float)` nếu có, F10 Reset qua ContextMenu Health hoặc phương thức reset reflection, F11 đưa HP về 0 bằng `TakeDamage(CurrentHealth+1)`. Các phím chỉnh bằng `InputSystem.Key` trong Inspector, hoạt động chỉ `#if UNITY_EDITOR`, không phát hành cheats trong Build. Health.cs trên main chưa có (local Unity chưa commit), nên không khẳng định signature Heal/reset; nếu không có phù hợp, code ghi lỗi rõ trong Console.
3. Inspector `PlayerHPPanel`: gắn Slider đúng, `Fill Rect` phải trỏ `Fill`, `HealthFillGraphic` = Image `Fill`, `ShakeTarget` nên là `HPShakeRoot` không do Layout Group điều khiển, `AutoCreateEffectOverlays` bật. Slider SmoothTime 0.55, ShakeAmplitude 6, ShakeDuration 0.30, ShakeRotation 2.5, HealFlashIntensity 0.80, damageFlashIntensity 0.55. Không cần tạo overlay thủ công.
4. Kịch bản: bật debug và focus Game View, F8 thấy HP số đổi ngay, thanh trượt ~0.55s + đỏ/rung; F9 khi HP chưa full thấy fill tăng ~0.55s + flash; F10 reset; F11 chết tức thì và Death animation vẫn hoạt động; tắt `Enable Debug Hotkeys` phím không còn tác dụng.

**[XÁC MINH GITHUB]** `main` HEAD `4961b173a7f9` chưa có `ZimboPlayerHealth.cs`/`ZimboPlayerHealthHUD.cs`; code local chỉ thấy qua lời người dùng và bản bàn giao trong chat. Phải KHÔNG ghi đè code gameplay lên main khi chưa đối chiếu Unity local. Người dùng cần tự compile/test; M02 HUD chưa nghiệm thu. Tin nhắn user đã commit riêng vào `feature/ai-project-memory`.

## M02 — HP HUD Bottom-Left, damage nháy trắng, hồi máu shimmer (09/11/2026)

**[YÊU CẦU SỬA MỚI]** Người dùng đặt HP UI góc Bottom Left, không thích rung xoay vì cảm giác quay lệch tâm; hiệu ứng mất HP chưa hiện đúng và phải **nháy trắng**; hồi HP muốn hiệu ứng thấy rõ. Death Animation và phím debug F8–F11 giữ nguyên. Người dùng đã chỉ ra hiệu ứng màu trước đây không hoạt động.

**[BÀN GIAO MÃ — CHƯA TEST UNITY]** Đã gửi nguyên file thay thế `Assets/_Project/Scripts/Player/ZimboPlayerHealthHUD.cs` ngay trong chat, giữ `ZimboPlayerHealth` là nguồn thật, dùng `Slider.SetValueWithoutNotify` tỷ lệ 0..1 với tween SmoothStep mặc định 0.6s (vẫn hoạt động khi Time.timeScale=0), chữ TextMeshPro cập nhật ngay. Shake chỉ thay `RectTransform.anchoredPosition` (không thay rotation, scale, pivot), trả đúng vị trí gốc. Mất HP tạo hiệu ứng tối rất ngắn rồi nháy trắng hai nhịp thông qua **Image overlay trắng độc lập**, độ dài 0.42s, có tác dụng cả khi Fill sprite ban đầu trắng. Hồi HP tạo lớp phủ xanh nhạt và vệt sáng gradient quét từ trái sang phải trong 0.75s. Sprite trắng riêng và texture gradient được tạo runtime; `ZimboHpFxRoot` + `RectMask2D` là con `Fill`, không sửa sprite gốc hoặc prefab; trường hiệu ứng và log có Tooltip tiếng Việt. ContextMenu preview HUD độc lập giữ nguyên hai hành động test. Phím Debug Hotkeys từ bước trước dùng lại, không sửa Health hay Death. Ràng buộc: Slider.Fill Rect phải trỏ đúng Fill, `Shake Target` nên là HealthSlider (không dùng Canvas/PlayerHPPanel); xóa `HealFlashOverlay` cũ tạo tay nếu cần, không phải tạo Image mới thủ công.

**[TRẠNG THÁI]** Chưa thể compile/test Unity local; M02 HUD chưa nghiệm thu, `main` chưa commit gameplay (HEAD trên GitHub còn `4961b173a7f9`). Chỉ docs branch `ai-context` cập nhật, bộ nhớ câu hỏi user đã commit riêng trên `feature/ai-project-memory` tại `85c594001675da6a951aec8305aa82e31679e642`.

## M02 — Inspector mở rộng màu và thông số HP FX (09/11/2026)

**[ĐÃ CHỐT YÊU CẦU NGƯỜI DÙNG]** HUD hiện tại hoạt động đúng (“oke nó ổn”), yêu cầu **thêm toàn bộ tùy chỉnh hiệu ứng qua Inspector**, đặc biệt các màu sắc; không thay gameplay, Death Animation, debug hotkeys F8–F11 hoặc bố cục Bottom Left.

**[BÀN GIAO FULL FILE TRONG CHAT, CHƯA KIỂM THỬ UNITY]** Ghi đè chỉ `Assets/_Project/Scripts/Player/ZimboPlayerHealthHUD.cs`; giữ class và field Inspector cũ (`playerHealth`, `healthSlider`, `healthNumbers`, `healthFillGraphic`, `shakeTarget`, `enableSmoothSlider`, `sliderSmoothTime`, `damageShakeAmplitude`, `damageShakeDuration`, `damageShakeFrequency`, `damageFlashDuration`, `damageFlashIntensity`, `healFlashDuration`, `healFlashIntensity`, `healSweepWidth`, `logVisualEffects`, `searchInterval`). Bổ sung khoảng **40 serialized fields** trong 7 nhóm: tùy chọn Normal Fill Tint (để tắt mặc định nhằm giữ màu UI hiện tại); thời gian trượt riêng Damage/Heal và đường cong `AnimationCurve`; rung ngang/độ rung dọc/độ giảm biên độ (tịnh tiến không xoay); màu đậm (PreDim), màu nháy damage, Alpha/opacity, số nhịp và độ suy giảm; màu Wash Heal, màu Sweep Heal, opacity độc lập, độ rộng/độ mềm gradient và Ease quét. Color picker Alpha trong Inspector được nhân với các thanh opacity. Hiệu ứng dùng 4 lớp runtime `ZimboHpFxRoot` dưới Fill, không sửa sprite gốc; các cài đặt màu cập nhật khi Play. Giữ hai ContextMenu test HUD chỉ render UI, không đổi HP thật.

**[TRẠNG THÁI]** Mã đã kiểm tra sơ bộ cấu trúc file/brace, chưa thể compile/play-test Unity. Không commit gameplay vào main trước khi user xác nhận local; code main chưa chứa hệ HP HUD hiện tại. Per-message user lưu trên feature/ai-project-memory, commit `dc5fd5dca4dd39d7849a69864d3944cb256f8908`. M02 HUD cần xác minh Inspector màu/Alpha và không mất liên kết component.

## XÁC NHẬN KIỂM THỬ M02 — 10/11/2026

**[NGƯỜI DÙNG XÁC NHẬN CHẠY ĐÚNG Ở UNITY LOCAL]** Tin nhắn nguyên văn: “rồi xong rồi mọi thứ hoạt động ổn”. Đây là xác nhận mới nhất có ưu tiên cao hơn các ghi chú “chưa test” trước đó đối với các tính năng đã bàn giao và chạy trên máy người dùng:
- Hệ thống Player HP và các phím test Unity Editor F8/F9/F10/F11 (damage/heal/reset/HP=0) đã hoạt động theo xác nhận chung.
- HP HUD dùng Unity Slider và TextMeshPro: thanh tăng/giảm mượt, rung tịnh tiến không xoay khi damage (bố trí Bottom Left), nháy damage, vệt sáng khi heal, các màu/Alpha/tốc độ/độ rung/AnimationCurve tùy chỉnh trong Inspector; bản HUD mới nhất từ cuộc hội thoại 09/11 đã được người dùng xác nhận hoạt động.
- Player Death1/Death2/Death3: Death1 khi tắt máu; khi bật máu thì chọn ngẫu nhiên Death2 hoặc Death3; có tay khi không trang bị, NoHands + Weapon Death khi có trang bị. Người dùng đã báo “mọi thứ ổn”.
**[GIỚI HẠN XÁC MINH]** Xác nhận này là từ người dùng kiểm thử Unity local, KHÔNG phải AI đã tự compile Unity. Chưa xác nhận đầy đủ các trường hợp tích hợp Enemy/World damage và vòng đời Save/Load theo toàn bộ tiêu chí roadmap M02. Có thể coi gói tính năng HP HUD/Death đã được người dùng chấp nhận, nhưng không suy diễn rằng mọi hạng mục roadmap M02 đều test hết.

**[CHECKPOINT GAMEPLAY BẮT BUỘC, CHƯA CÓ]** Nhắc người dùng tự commit/push **bản code Unity local đang chạy đúng** trước khi chuyển sang việc khác. Message khuyến nghị: `feat(M02): complete player health, HUD effects and death animations`. Trên GitHub `main` đến lần kiểm tra này vẫn HEAD `4961b173a7f9d51e7122ffad4ece2dbdddaae81e`, CHƯA chứa `ZimboPlayerHealth.cs`, `ZimboPlayerHealthHUD.cs` hoặc `ZimboPlayerDeathAnimation.cs` (và các sửa local liên quan); không được tự commit gameplay thay người dùng, không đánh tráo commit ai-context thành gameplay checkpoint. Sau khi người dùng commit/sync local sẽ đối chiếu version thật trên `main`, rồi đối chiếu nghiệm thu rộng hơn trước khi mở M03.

**[BỘ NHỚ TIN NHẮN]** Tin xác nhận trên đã lưu nguyên văn ở `feature/ai-project-memory`, commit `24c96464ea7d149175c609d17738a6e3f7b7ec0e`; lưu kiểu pending thủ công (không tuyên bố toàn bộ archive v2 đã đầy đủ). Chưa lưu bản AI message.completed từ host.

## Player — chuyển hệ số giảm tốc khi bắn sang từng WD (10/11/2026)

**[YÊU CẦU MỚI]** Người dùng muốn `WeaponData` (WD) quyết định **mức độ giảm tốc của Player khi bắn**, thay vì `ZimboPlayerMovement` dùng một hệ số chung. Thời lượng hiệu ứng vẫn trên Player, vì chưa có yêu cầu chuyển thời lượng sang WD. Không thay đổi luồng shoot, reload, XP, HUD, Death1/2/3.

**[ĐÃ KIỂM TRA GITHUB MAIN]** `Assets/_Project/Scripts/Player/ZimboWeaponCombat.cs` gọi `playerMovement.ApplyShootingSlowdown();` sau `weaponVisual.TryPlayAttackAnimation()` thành công cho súng Rifle/Pistol/Shotgun; nhánh Bat/Melee hiện không gọi hàm này. `WeaponVisualDirection` đã cung cấp `EquippedWeapon`; `Player/Visual/Weapon` nằm dưới Player trong prefab. `ZimboPlayerMovement` trên main đang có `shootingSpeedMultiplier=0.85`, `shootingSlowDuration=0.12`, `moveSpeed=4`. Game local có thể mới hơn main.

**[CODE ĐÃ BÀN GIAO TRONG CHAT; CHƯA TEST UNITY]**
- Ghi đè `Assets/_Project/Scripts/Player/WeaponData.cs`: thêm `[Range(0.1f, 1f)] public float shootingSpeedMultiplier = 0.85f;` trong nhóm Inspector `8. Giảm tốc di chuyển khi bắn`, tooltip tiếng Việt (1 không giảm; 0.85 giảm 15%; 0.5 giảm 50%). Clamp ở `OnValidate`, giữ các trường WD cũ.
- Ghi đè `Assets/_Project/Scripts/Player/ZimboPlayerMovement.cs`: xóa field hệ số chung của Player, giữ `shootingSlowDuration`; thêm `[SerializeField] WeaponVisualDirection weaponVisual` trong tham chiếu (tự tìm kể cả inactive). Giữ API `ApplyShootingSlowdown()` không tham số để **không sửa `ZimboWeaponCombat`**; đọc `weaponVisual.EquippedWeapon.shootingSpeedMultiplier` tại thời điểm bắn, cache vào `activeShootingSpeedMultiplier` và áp dụng đến `Time.time + shootingSlowDuration`; bắn tiếp làm mới thời gian. Không có WD => không áp hiệu ứng.
- Inspector asset trên `main`: `Assets/_Project/Weapon Data/WD_AK.asset`, `WD_Pistol.asset`, `WD_Shotgun.asset`, `WD_Bat.asset`. Gợi ý test: AK 0.85, Pistol 0.95, Shotgun 0.65; Bat hiện không kích hoạt giảm tốc. Thời gian 0.12 giây rất ngắn; tạm dùng 0.35 giây và hệ số 0.5 để xác minh rồi chỉnh lại.

**[TRẠNG THÁI]** Source mới chỉ bàn giao trực tiếp trong chat dựa trên bản main `4961b173a7f9`, chưa Unity compile/play-test; KHÔNG push gameplay lên main vì thiếu ủy quyền riêng và bản Unity local có thể mới hơn. Tin nhắn user được lưu riêng trong `feature/ai-project-memory` tại commit `8fff53c87190706becf5bbe58ef97131645b7c93`. Chưa tự xác nhận tính năng đã hoàn thành.

## Player — tốc độ khi cầm súng và bật lùi ngược hướng bắn theo WD (10/11/2026)

**[ĐÍNH CHÍNH YÊU CẦU NGƯỜI DÙNG]** `Shooting Speed Multiplier` ở WD trước đó KHÔNG được dùng làm hiệu ứng giảm tốc mỗi phát. Người dùng muốn: hệ số này là tốc độ di chuyển **khi đang cầm súng**, kể cả không bắn; khi nổ súng **không giảm thêm tốc độ bằng hệ số khác**. Đồng thời mỗi WeaponData quyết định **khoảng bật lùi Player khi bắn** (trong game) và thời gian hồi; không ảnh hưởng lực Knockback vào Zimbo.

**[CODE ĐÃ CHUẨN BỊ — CHƯA UNITY COMPILE/TEST]** Hai full files:
1. `Assets/_Project/Scripts/Player/WeaponData.cs`: đổi field cũ `shootingSpeedMultiplier` thành `equippedMoveSpeedMultiplier` với `[FormerlySerializedAs("shootingSpeedMultiplier")]` để bảo toàn WD đã chỉnh; default 0.85, `Range(0.1,1)`. Thêm `playerRecoilDistance = 0.12f` (World units / phát), `playerRecoilDuration = 0.14f` (giây), `playerRecoilStackLimit = 2f` (giới hạn phần quãng bật lùi chưa di chuyển); public, chú thích Tooltip tiếng Việt, OnValidate. Không sửa cấu hình damage, magazine, visual, enemy knockback, melee.
2. `Assets/_Project/Scripts/Player/ZimboPlayerMovement.cs`: thêm tham chiếu `PlayerEquipmentVisual` (IsEquipped) + `WeaponVisualDirection` (EquippedWeapon); chỉ vũ khí KHÔNG Melee đang thực trang bị mới dùng `equippedMoveSpeedMultiplier` mọi khung hình. Tay không/Bat = 1.0. Xóa hẳn `shootingSpeedMultiplier` chung, `shootingSlowUntil` và `shootingSlowDuration` khỏi Movement (không tồn tại giảm tốc chỉ khi bắn). Giữ `ApplyShootingSlowdown()` như API cầu nối tương thích `ZimboWeaponCombat` trên main, nhưng hàm NÀY giờ chỉ gọi `ApplyWeaponRecoil()` không slow: mỗi phát hợp lệ xếp một đoạn dịch chuyển ngược `AimDirectionWorldXZ` trên mặt phẳng XZ; tính velocity từ quãng đường bằng ease-out cubic, cộng với tốc độ điều khiển vào **một** lần `CharacterController.SimpleMove`/frame, tôn trọng collision; giới hạn phần recoil chưa thực hiện; xóa recoil khi component disabled/Death. `enablePlayerRecoil` và `logRecoil` ở Inspector Movement.
**[GHI NHỚ]** KHÔNG sửa `ZimboWeaponCombat.cs` vì đã gọi `ApplyShootingSlowdown()` sau `TryPlayAttackAnimation()` hợp lệ; tuy tên legacy không còn mô tả đúng chức năng, được giữ để tránh sửa file combat dài và các luồng shooting/reload cũ. Nếu người dùng muốn đổi tên cho sạch về sau, chỉ sửa có kiểm soát với bản Combat local mới nhất.
**[TEST]** Player moveSpeed 4; cầm AK WD 0.85 -> luôn 3.4 dù chưa bắn; cất bằng F6 -> 4; giữ Bat -> 4. WD playerRecoilDistance 0 -> bắn không gây chuyển động khác; giá trị >0 -> khi đứng yên bắn Player lùi ngược Aim, không lùi nếu hết ammo; AK/Pistol/Shotgun có thông số riêng. Recoil giật ngược hướng ngắm có thể triệt một phần hướng đi nếu Player đang di chuyển tiến về phía bắn (đây là dịch chuyển recoil chứ không phải tốc độ slow). `ZimboPlayerMovement` trên máy có thể mới hơn main; đối chiếu kỹ trước khi ghi đè.
**[TRẠNG THÁI GITHUB]** `main` HEAD `4961b173a7f9` còn phiên bản Movement/WD cũ; không ghi code gameplay lên main vì chưa được cấp quyền cụ thể và chưa xác minh Unity local. Người dùng cần áp hai file, test, rồi tự tạo code checkpoint sau khi xác nhận. Đã ghi nguyên văn tin nhắn ở `feature/ai-project-memory`, commit `4ec83dddaf9b20ad45773bf104daf9f0464fbe4d`; bản AI chưa xác minh host phát hành.

## Player — recoil giảm dần tốc độ đến 0, không khựng cuối (10/11/2026)

**[YÊU CẦU]** Sau khi thử chức năng bật lùi Player theo từng WD, người dùng phản hồi knockback/recoil đang khựng ở cuối; yêu cầu **vận tốc giảm dần liên tục trong đúng `Player Recoil Duration`**, không bị dừng gấp. Đây là recoil Player khi bắn, không phải Knockback Zimbo.

**[PHẠM VI CODE BÀN GIAO — CHƯA TEST UNITY]** Chỉ thay `Assets/_Project/Scripts/Player/ZimboPlayerMovement.cs`, nguyên file trong chat và file người dùng tải `ZimboPlayerMovement.cs`. Giữ nguyên `WeaponData.cs`, `ZimboWeaponCombat.cs`, `PlayerEquipmentVisual`, tốc độ khi cầm súng và Death Animation. Giữ API `ApplyShootingSlowdown()` (legacy) gọi recoil. Thay thuật toán `recoilTotalDisplacement/recoilAppliedDisplacement/recoilClock` bằng danh sách `RecoilPulse` theo **mỗi phát**, gồm direction/distance/duration/elapsed. Mỗi đợt tính phần dịch chuyển chính xác giữa đầu/cuối frame theo hàm quãng đường chuẩn hóa `1 - (1 - t)^(p + 1)` (0<=t<=1), nên vận tốc `(p+1)*D/T*(1-t)^p` tiến liên tục về 0 ở t=1. Inspector `Recoil Deceleration Power` từ 1 đến 3 (1 = giảm tốc tuyến tính, 2 = giảm nhanh hơn ban đầu). Không reset tiến trình phát cũ khi có phát mới. Giữ giới hạn quãng recoil chưa thực hiện theo `WD.playerRecoilDistance * WD.playerRecoilStackLimit`, thêm phát mới chỉ phần còn ngân sách. Cộng vận tốc vào cùng một lần `CharacterController.SimpleMove`/frame, tránh bỏ qua collision. Dùng `Time.deltaTime`. `OnDisable` xóa pulses để không tiếp tục kéo Player sau Death/Disable.

**[KIỂM TRA TĨNH]** Đã xác nhận file nguồn bản trước có ở container `/mnt/data/zimbo_equipped_recoil/ZimboPlayerMovement.cs`, sửa chính xác bản đó; brace balanced; mô phỏng số tại 30/60/120/144 FPS với 0.25 Unity-unit, duration 0.17s, p=1 cho tổng khoảng cách đúng 0.25 và vận tốc cuối thấp dần. Chưa có Unity Editor/compilation/playtest thực tế. Không tự ghi code vào `main` do thiếu quyền và local có thể mới hơn GitHub. Tin nhắn user được lưu riêng trên `feature/ai-project-memory`, commit `2132eaed8aabb4ee5a902570301ed21de9927ffd`.

## M02 checkpoint Recoil đã lên main — 14/11/2026

**[ĐÃ XÁC MINH GITHUB]** Người dùng thông báo “rồi tôi commit lên rồi”. Đã xác minh `main` HEAD `b69242e96adf0c62e22a494033439f5871beb587`, commit message `feat(player): add equipped weapon movement speed and smooth recoil`, commit date UTC 2026-11-14T14:15:10Z. Commit có `Assets/_Project/Scripts/Player/WeaponData.cs`, `ZimboPlayerMovement.cs`, `Player.prefab`, các WD `WD_AK.asset`, `WD_Pistol.asset`, `WD_Shotgun.asset`, `WD_Bat.asset`, `SampleScene.unity` và file phụ khác. Đọc trực tiếp file trên main xác nhận có `recoilPulses`, `recoilDecelerationPower`, `ApplyWeaponRecoil`, `equippedMoveSpeedMultiplier`, `playerRecoilDistance`, `playerRecoilDuration`, `playerRecoilStackLimit`. Đã hoàn thành checkpoint mã nguồn phiên bản đó; khác với các ghi chú cũ cho rằng main chưa chứa code này. Không được tự coi đã Unity Play-test bởi AI; người dùng xác nhận **đã commit**, không nói rõ đã hoàn thành test mọi trường hợp recoil mới.

**[TIẾP THEO THEO ROADMAP]** `M03 — Zimbo nhận biết, tìm kiếm và cảnh báo` theo GDD Q418–Q437. Code `ZimboEnemyMovement.cs` trên main vẫn là AI đơn giản phát hiện Player theo bán kính `detectionRange` rồi đuổi liên tục bằng NavMeshAgent.path + CharacterController.SimpleMove; cần giữ kết cấu này và bổ sung perception/state machine: hình nón nhìn có vật cản, tiếng động, điều tra vị trí nghi ngờ rộng, mất dấu/bỏ cuộc, ưu tiên target, cảnh báo nhóm không truyền tiếp, âm thanh cảnh báo. Không hỏi lại các chốt GDD. M03 chưa được code/kiểm thử, không tự ghi gameplay main. Bước đầu khi người dùng yêu cầu triển khai: đọc đầy đủ GDD Q418–Q437 và toàn bộ script/prefab Enemy mới nhất trước khi viết, sau đó cung cấp code và Inspector/test chính xác.

**[ARCHIVE]** Tin nhắn user đã lưu nguyên văn tại `feature/ai-project-memory`, commit `019f87b50f70012dde7edcca7409def15f684ecb`, dạng pending thủ công, chưa tuyên bố archive v2 đầy đủ.

## M03/1 — Tầm nhìn hình nón, truy đuổi, tìm kiếm và lang thang (14/11/2026)

**[YÊU CẦU HIỆN TẠI]** Người dùng nói “rồi hướng dẫn đi” sau khi đã commit checkpoint Player recoil `b69242e` và được báo bắt đầu bước đầu M03 tầm nhìn Zimbo. Yêu cầu triển khai cụ thể Unity, **không tiếp tục hỏi GDD**.

**[NGUỒN ĐỌC LẠI]** Trực tiếp `ZIMBO_GAME_DESIGN_DOCUMENT.md` trên `ai-context` đã đối chiếu Q418, Q419, Q420, Q421, Q422, Q427, Q432–Q437. `main` trên GitHub có `Assets/_Project/Scripts/Enemies/ZimboEnemyMovement.cs` (AI cũ chỉ bán kính và đuổi tức thì), `ZimboEnemyVisual.cs` dùng `LookDirection` và `IsMoving`, `ZimboEnemyHealth.cs` tắt Movement và NavMeshAgent khi chết, `Assets/_Project/Prefabs/Enemies/PF_ZimboSmall.prefab` có CharacterController (height 1), NavMeshAgent và DetectionRange serialized 20. Player có `ZimboPlayerHealth.IsDead`; roadmap M03 đi trước M04 combat Small.

**[CODE BÀN GIAO M03/1 — CHƯA UNITY PLAY TEST]** Ghi đè **duy nhất** `Assets/_Project/Scripts/Enemies/ZimboEnemyMovement.cs`; file tham khảo đã tạo `/mnt/data/zimbo_M03_vision/ZimboEnemyMovement.cs` (path này chỉ là nơi giao file, không phải đã commit vào main).
- Giữ class, Target, LookDirection, IsMoving, CharacterController.SimpleMove, NavMeshAgent cập nhật thủ công `agent.nextPosition`, thông số moveSpeed, detectionRange, stoppingDistance, repathInterval, targetSampleDistance, showDebugGizmos để giữ prefab/reference.
- Thêm các Inspector trường tiếng Việt: `visionAngle` góc toàn hình nón phía trước; `eyeHeight`, `playerViewHeight`; `visionBlockerLayers`, `visionCheckInterval`; thông số `wanderStepRadius`, `waypointArrivalDistance`, `wanderPauseMin/Max`, `destinationAttempts`, `searchDuration`, `searchRadius`, `maxTravelToLastSeen`, `logStateChanges`. Trị số là điểm bắt đầu thử nghiệm, **không phải chốt GDD**.
- `AwarenessMode.Wandering/Chasing/Searching`, trạng thái public read-only `CurrentMode`, `CanSeePlayer`, `LastSeenPosition`.
- Chỉ nhìn thấy Player nếu nằm trong góc và phạm vi trước mặt AND Raycast không bị vật cản che; dùng `Physics.RaycastNonAlloc` buffer 32, bỏ qua collider của chính Zimbo và Player; không nhìn xuyên tường. Thử 0.12s/lần, rải thời điểm giữa các Zimbo để hạn chế spike.
- Không nhìn => lang thang tự do từng bước quanh **vị trí hiện tại**, không leash quanh Spawn; điểm ngẫu nhiên được NavMesh.SamplePosition và kiểm tra pathComplete.
- Nhìn => Chase theo vị trí quan sát mới; mất LOS => ghi nhớ LAST SEEN không đọc vị trí Player real-time, tới vị trí đó, tìm ngẫu nhiên trong `searchRadius` thời gian `searchDuration` sau khi tới; nếu không thấy thì bỏ cuộc và lang thang. Player dead => Wandering. `ZimboEnemyVisual` vẫn dùng LookDirection/IsMoving; `ZimboEnemyHealth` vẫn disable movement/agent khi chết.
- Đây là **bước M03/1**, chưa có thính giác, nghe tiếng súng, vùng nghi ngờ, cảnh báo đàn, âm thanh báo động, M04 đòn đánh, AI Chunk Unload. Cần tích hợp tiếp theo để hoàn thành M03, tránh gọi toàn bộ M03 đã xong.
- Chỉ đặt script vào Unity local, kiểm tra `PF_ZimboSmall.prefab` và NavMesh Bake, Unity Console, Gizmos/Scene; không tự thêm script hoặc component mới, không chỉnh Combat/Health/Visual. Đặc biệt prefab serial `detectionRange=20` vẫn giữ 20 sau khi thay script, không nhận giá trị default 16 trong C#.
- Test từ đằng trước/đằng sau, che bởi tường, sau mất dấu, Player chết, vô đường NavMesh, nhiều Zimbo; tránh đổi Vision Blocker Layers thành Nothing. Collider Player/Enemy bỏ qua đúng tầng Transform, các vật cản vật lý hợp lệ phải thuộc LayerMask.

**[XÁC MINH]** Đã kiểm tra file chính và dependencies GitHub, kiểm tra sơ bộ cấu trúc code (brace 59 cặp) tại container, chưa compile Unity 6000.0.70f1 / Play Test. Không sửa gameplay `main` vì chưa cấp quyền ghi cụ thể; chờ người dùng tự test. Tin nhắn yêu cầu đã commit thủ công lên `feature/ai-project-memory`: `f88c2360c9ca63f9de9d4fef5895aa0e4dcac2d3`.

## M03 — Enemy Movement hoàn thành, bắt đầu thính giác (15/11/2026)

**[M03/1 — NGƯỜI DÙNG XÁC NHẬN HOÀN THÀNH]** Trong chat 15/11/2026, người dùng đã xác nhận phần Enemy Movement xong. Xem đây là xác nhận của người dùng đối với M03/1 về tầm nhìn/lang thang/truy đuổi/tìm kiếm. Chưa thấy code tương ứng trên main tính đến lần kiểm tra hiện tại (HEAD b69242e), cần nhắc người dùng tự commit/push checkpoint trước khi tiếp tục. Không hỏi lại test M03/1.

**[M03/2 — ĐÃ CHUẨN BỊ CODE, CHƯA TEST UNITY]** Ba file giao để tự áp dụng tại local: Assets/_Project/Scripts/Enemies/ZimboEnemyMovement.cs (thay bản M03/1, giữ toàn bộ serialized fields/API cũ và thêm Investigating, vùng nghi ngờ, damage reaction, cảnh báo trực tiếp, audio); Assets/_Project/Scripts/Enemies/ZimboWorldNoiseSignals.cs (mới, static events không relay); Assets/_Project/Scripts/Player/ZimboPlayerNoiseEmitter.cs (mới, nhận ra attack đã chấp nhận qua WeaponVisualDirection.NextAttackTime, bán kính riêng từng loại súng, melee và footsteps). Không thay Combat/Health/Visual/WeaponData. Hiện chưa biên dịch hoặc chạy Play Mode; chưa gán AudioClip tiếng kêu; không đánh dấu M03/2 hoàn thành.

**[ĐỐI CHIẾU GDD]** Q419/Q430/Q431/Q432: nghe theo bán kính từng nguồn, không bị vật cản cản tiếng và chỉ suy đoán vùng rộng; Q433: ưu tiên Player khi còn nhìn thấy; Q435/Q436: chỉ cá thể trực tiếp nhìn thấy phát cảnh báo, người nhận không relay và chỉ điều tra vùng nghi ngờ; Q437: tiếng kêu cho Player khi đã gán clip. Giới hạn: ZimboEnemyHealth.HealthChanged hiện không chứa nguồn gây sát thương, nhánh điều tra Q427 hiện giả định nguồn damage là Player; cần xem xét khi hệ thống khác có thể gây damage.

**[BƯỚC TEST TIẾP]** Play Mode thử nghe Pistol/Rifle/Shotgun/Bat/footsteps với các bán kính khác nhau, âm thanh xuyên tường nhưng không nhìn xuyên tường, bắn từ xa khi chưa nhìn, nhiều Zimbo A-B-C không truyền tiếp, không phân tâm khi truy đuổi, tiếng kêu có AudioClip. Hoàn thành các test mới và người dùng xác nhận thì nhắc commit trước khi mở mốc tiếp.


## M03/2 — ĐÍNH CHÍNH VÀ BÀN GIAO BẢN THAY THẾ (15/11/2026)

**[THU HỒI BẢN BÀN GIAO TRƯỚC]** Gói ZIP và Markdown được gửi ở phản hồi trước **không dùng làm bản triển khai**. Phản hồi đó đã không tuân thủ §5/§12A vì không gửi nguyên file code trực tiếp trong chat và chưa xác minh đủ các phụ thuộc. Các file trong gói cũ không được coi là code đã kiểm chứng.

**[BẢN CODE THAY THẾ ĐƯỢC GỬI TRỰC TIẾP TRONG CHAT — CHƯA ÁP DỤNG/CHƯA TEST UNITY]**
- Thay `Assets/_Project/Scripts/Enemies/ZimboEnemyMovement.cs`: nối M03/2 vào M03/1; bảo toàn đủ 21 trường Inspector cũ và API công khai `LookDirection`, `IsMoving`, `Target`, `CurrentMode`, `CanSeePlayer`, `LastSeenPosition`; bổ sung 17 trường mới cho thính giác, điều tra, cảnh báo, tiếng kêu và phản ứng khi bị damage.
- Tạo `Assets/_Project/Scripts/Enemies/ZimboWorldNoiseSignals.cs`: lớp static phát sự kiện tiếng động và cảnh báo, không phải MonoBehaviour, không cần tạo GameObject.
- Tạo `Assets/_Project/Scripts/Player/ZimboPlayerNoiseEmitter.cs`: gắn trên GameObject gốc Player; tự tìm `WeaponVisualDirection`, `ZimboPlayerMovement`, `CharacterController`; dùng `CurrentAttackEndTime` + `IsShootAnimationPlaying` để nhận đòn đã được chấp nhận, và vận tốc ngang để phát tín hiệu bước chân.
- Tiếng kêu có công tắc và cooldown riêng, độc lập với bật/tắt chia sẻ cảnh báo AI. Zimbo trực tiếp phát hiện Player bằng tầm nhìn hoặc nghe tín hiệu do Player phát ra đều có thể gửi cảnh báo và phát tiếng kêu; người chỉ nhận cảnh báo không relay. Vị trí tiếng nghe được chỉ dùng làm vùng nghi ngờ, không làm tọa độ truy đuổi. Theo Q433, tiếng từ nguồn khác không làm gián đoạn Chasing/Searching hoặc điều tra đang theo dấu Player; tiếng Player và cảnh báo trực tiếp vẫn là manh mối hợp lệ. Nhiều tín hiệu điều tra/cảnh báo được giới hạn retarget để tránh liên tục reset đường đi.
- Q427 hiện dùng `ZimboEnemyHealth.HealthChanged`; các callsite damage đã đối chiếu trong `ZimboWeaponCombat` (melee) và `ZimboProjectile` (projectile) là đòn Player. Nếu bổ sung nguồn damage không phải Player, phải bổ sung phân loại nguồn trước khi giữ hành vi này.

**[ĐỐI CHIẾU]** GDD chính đã đọc trực tiếp bằng blob trên `ai-context`, bao gồm Q418–Q437; Roadmap M03; Project Context; M03/1 local; các file main `ZimboEnemyHealth.cs`, `ZimboEnemyVisual.cs`, `ZimboPlayerMovement.cs`, `WeaponVisualDirection.cs`, `ZimboWeaponCombat.cs`, `ZimboProjectile.cs`, `WeaponData.cs` và `PF_ZimboSmall.prefab`. Prefab Small hiện giữ nguyên các giá trị serialized M03/1; không yêu cầu sửa prefab Zimbo cho phần này. Player prefab cần thêm component `ZimboPlayerNoiseEmitter` vào GameObject gốc cùng `ZimboPlayerMovement`.

**[TRẠNG THÁI]** Đã kiểm tra tĩnh số lượng trường serialized/API cũ được bảo toàn, dấu ngoặc và token C# bằng bộ phân tích từ vựng; **chưa compile bằng Unity, chưa chạy Play Mode và chưa kiểm thử gameplay**. Không sửa `main`, prefab, Scene hoặc code trên GitHub. Chỉ đánh dấu M03/2 hoàn thành sau khi người dùng áp dụng, chạy Unity và xác nhận.

## M03/2 — ICON TRẠNG THÁI AI TRÊN ĐẦU ZIMBO (15/11/2026)

**[YÊU CẦU NGƯỜI DÙNG]** Khi Zimbo phát hiện tiếng động cần icon dấu **?** phía trên đầu; khi trực tiếp nhìn thấy Player và phát cảnh báo cho các Zimbo khác cần icon dễ hiểu khác. Chọn **! màu đỏ**, icon ? màu vàng. Những Zimbo chỉ nhận cảnh báo/điều tra vẫn hiển thị ?, vì theo Q436 chưa biết Player chính xác. Không tạo câu GDD vi mô mới.

**[CODE ĐÃ BÀN GIAO TRONG CHAT, CHƯA COMPILE/TEST UNITY]** Tạo **duy nhất** file `Assets/_Project/Scripts/Enemies/ZimboAwarenessIndicator.cs` (TextMeshPro 3D), gắn trên GameObject gốc `PF_ZimboSmall`; runtime tạo child `FX_ZimboAwareness_TMP` hướng về gameplay Camera. Dựa trên `ZimboEnemyMovement.CurrentMode` + `CanSeePlayer` của bản M03/2 local, không thay `ZimboEnemyMovement.cs`, `ZimboWorldNoiseSignals.cs`, Player Combat hay prefab trên GitHub. `Investigating`/tùy chọn `Searching` => ?, `Chasing` + nhìn thấy => !; trạng thái bình thường/đã chết => ẩn. Có tùy chọn riêng (mặc định tắt) để cho ! thoáng qua khi **chỉ nghe** tiếng Player nhưng chính Zimbo phát cảnh báo, mặc định vẫn là ? để nhất quán khi nghe vùng nghi ngờ.

**[INSPECTOR]** Ký tự và màu riêng, font TMP tùy chọn, độ cao XYZ, font size, world scale, sorting order, hiệu ứng fade/pop/bob, thời gian flash; mọi trường serialized có Tooltip tiếng Việt. Không gán Canvas/HUD hoặc dùng Unity Legacy Text. Tôn trọng các thông số M03/2 trên prefab và không tự commit gameplay vào `main`.

**[KIỂM THỬ CẦN THỰC HIỆN]** Không nghe/không thấy => ẩn; tiếng súng/Bat/bước chân sau tường => ? (không nhìn xuyên tường); trực tiếp nhìn => !; A thấy và cảnh báo B thì A !, B ? cho tới khi tự thấy; mất dấu thì ? theo tùy chọn và sau đó fade-out; Zimbo chết => icon ẩn; xoay camera thì biểu tượng luôn hướng camera. Chỉ đánh dấu hoàn thành sau khi người dùng áp dụng và xác nhận Play Mode.

## M03/2 — ĐÍNH CHÍNH ICON: SPRITERENDERER + FACE CAMERA (15/11/2026)

**[YÊU CẦU MỚI NHẤT — GHI ĐÈ PHƯƠNG ÁN TMP Ở PHẦN TRƯỚC]** Người dùng xác nhận sẽ tự chuẩn bị sprite icon và đặt trên đầu Zimbo bằng **SpriteRenderer**, icon phải **face camera**. Không dùng TextMeshPro hoặc auto-create child TMP cho chức năng icon này; bản `ZimboAwarenessIndicator.cs` TMP trước đó bị thay thế.

**[BẢN THAY THẾ — ĐÃ TẠO CODE VÀ BÀN GIAO, CHƯA UNITY TEST]** Chỉ thay `Assets/_Project/Scripts/Enemies/ZimboAwarenessIndicator.cs` bằng phiên bản SpriteRenderer. Gắn script trên root `PF_ZimboSmall`; trong Prefab tạo child trực tiếp `FX_ZimboAwareness` (cùng cấp với `Visual`, KHÔNG là con `Visual` để tránh scale death). Gắn SpriteRenderer vào child, drag reference này vào trường `Icon Renderer` trên root. Hai Sprite (dấu hỏi/chấm than) kéo vào `Suspicious Sprite`/`Alerted Sprite`; script điều khiển `sprite`, màu alpha, pop, bob, vị trí overhead, sorting order và `transform.rotation = gameplayCamera.transform.rotation * Quaternion.Euler(offset)`. Giữ child active; script bật/tắt SpriteRenderer. Nếu không gán, chỉ tự tìm đúng child tên `FX_ZimboAwareness`, không bao giờ tự lấy SpriteRenderer body.

**[QUY TẮC HIỂN THỊ]** `Investigating` và `Searching` (có thể tắt riêng) => ?; `Chasing` + `CanSeePlayer` => !; `Wandering`/chết => ẩn. Người chỉ nhận alert ở dạng vùng nghi ngờ giữ ?, không tự động chuyển !. Tùy chọn `Alert Icon On Heard Player` mặc định tắt; nếu bật thì chính Zimbo phát cảnh báo trực tiếp sau khi nghe tiếng Player có ! tạm thời theo event `ZimboWorldNoiseSignals.DirectAlertRaised`. Bản này **chỉ phụ thuộc API M03/2 local của user**, không viết lại AI/Health/Visual/Combat/NoiseEmitter.

**[KIỂM THỬ]** Quan sát dấu ?, ! trong Play Mode, Zimbo nhận cảnh báo B chỉ ?, thay hai Sprite từ Inspector, quay camera nhiều góc, Pop/Bob/Fade, Zimbo death => tắt renderer ngay. Chưa compile/Play Test trong Unity; không chỉnh `main` hoặc prefab trên GitHub. Chỉ nhắc commit gameplay sau khi user xác nhận hoạt động.

## M03/2 — SỬA ICON HIỂN THỊ VĨNH VIỄN (15/11/2026)

**[LỖI DO NGƯỜI DÙNG BÁO]** Icon `?` hoặc `!` không biến mất sau một thời gian, vì script kiểm tra `AwarenessMode` + `CanSeePlayer` mỗi frame và giữ alpha=1 suốt khi trạng thái còn duy trì.

**[ĐÃ SỬA VÀ BÀN GIAO FILE ĐẦY ĐỦ — CHƯA TEST UNITY]** Chỉ thay `Assets/_Project/Scripts/Enemies/ZimboAwarenessIndicator.cs` (SpriteRenderer + Face Camera). Giữ nguyên tên trường Inspector/serialized references và hiệu ứng cũ. Thêm `suspiciousDisplaySeconds` (mặc định 1.5s) và `alertedDisplaySeconds` (mặc định 1.2s), Tooltip tiếng Việt. Tách `observedState` của AI với `visibleUntil` của icon: khi trạng thái chuyển vào Investigating/Searching/Chasing-CanSeePlayer thì phát icon một lần và đặt thời gian hết hạn; không gia hạn mỗi frame nếu AI vẫn ở trạng thái đó. Hết hạn => Fade Out và tự tắt SpriteRenderer. Nếu AI mất trạng thái, Fade Out ngay. Khi chết/disable ẩn ngay; nếu mất dấu rồi thấy lại thì hiện icon mới. Tùy chọn `alertIconOnHeardPlayer` giữ `directAlertFlashSeconds` khi tự phát cảnh báo từ tiếng động. Không thay `ZimboEnemyMovement`, Health hoặc GameObject/prefab trên GitHub.

**[BƯỚC TEST]** Player trong tầm nhìn liên tục > 1.2s => icon ! ẩn, Zimbo vẫn truy đuổi; khi vào Investigating lâu hơn 1.5s => ? ẩn dù còn điều tra; thử mất dấu/tìm lại, Fade Out = 0, thời gian icon = 0, chết, xoay camera. Chưa có bằng chứng chạy compiler/Play Mode. Không tự commit `main`.

## M03/2 — TOOLTIP ĐẦY ĐỦ CHO ICON SPRITERENDERER (15/11/2026)

**[YÊU CẦU NGƯỜI DÙNG]** Sau bản `ZimboAwarenessIndicator.cs` có thời gian icon tự tắt, người dùng hỏi “tooltip đâu?”. Đã đối chiếu lại chính xác file đã bàn giao: bản trước thực tế đã có 24 `[Tooltip]` cho 24 serialized fields, nhưng cần giải thích rõ Tooltip chỉ xuất hiện khi hover vào tên tham số trong Unity Inspector, không tự hiển thị thường trực.

**[BẢN ĐÍNH CHÍNH CỤ THỂ]** Đã tạo và giao nguyên file `Assets/_Project/Scripts/Enemies/ZimboAwarenessIndicator.cs` theo phiên bản SpriteRenderer + Face Camera có Tooltip tiếng Việt **chi tiết hơn cho cả 24 trường Inspector** (mỗi trường nêu ý nghĩa, đơn vị, ảnh hưởng, ví dụ, điều kiện). Đã so sánh bản trước/bản sau khi loại `[Tooltip]`: **mọi logic, API, tên field, giá trị mặc định và cấu trúc khác giống hệt**, không thay đổi gameplay. Đã kiểm tra tĩnh số lượng: 24/24 trường có Tooltip, cấu trúc ngoặc cân bằng. Chưa biên dịch hoặc chạy Unity; không thay đổi `main`/prefab. Người dùng phải rê chuột lên label trường Inspector để hiện tooltip; nếu không thấy cần xác nhận Unity compile và đúng script/component.

## M03/2 — SỬA TOOLTIP KHÔNG HIỂN THỊ VÌ MIN ATTRIBUTE (15/11/2026)

**[NGƯỜI DÙNG BÁO]** Không thấy Tooltip của riêng `suspiciousDisplaySeconds` và `alertedDisplaySeconds`; yêu cầu kiểm tra toàn bộ biến trong `ZimboAwarenessIndicator.cs`.

**[ĐÃ TÌM ĐƯỢC NGUYÊN NHÂN VÀ GIAO FILE CHỈNH SỬA]** Đã kiểm tra bản nguồn đã giao `/mnt/data/ZimboAwarenessIndicator_Tooltips.cs`: có đúng 24 serialized fields và 24 `[Tooltip]`. Duy nhất hai field kể trên có `[Min(0f)]` ngoài Tooltip; Unity 6 có issue UUM-150176: với nhãn dài bị rút gọn, Inspector UI Toolkit có thể hiện nhãn thay vì nội dung Tooltip khi field có Min/Range attribute. Đã tạo phiên bản thay thế nguyên file `ZimboAwarenessIndicator.cs` chỉ bỏ 2 `[Min(0f)]` cho hai field đó; vẫn giữ OnValidate ép giá trị >=0, giữ nguyên toàn bộ 24 Tooltip và mọi mã logic. So sánh text cho thấy không có thay đổi nào khác. Đã kiểm tra tĩnh 24/24 Tooltip, cấu trúc dấu ngoặc, chưa compile/test Unity. Không tự sửa main hoặc prefab.

**[TEST CẦN LÀM]** Thay file, đợi Unity compile, mở rộng chiều ngang Inspector để tên field không bị rút gọn rồi hover lên label; xác nhận hai Tooltip đầy đủ. Kiểm tra thời gian ?/!, Fade, Pop, Bob, Face Camera như trước, không cần reset reference Sprite. Nếu vấn đề chỉ ở nhãn bị cắt thì có thể khắc phục ngay bằng kéo rộng Inspector.

## M03/2 — XÁC NHẬN ICON SPRITERENDERER ĐÃ HOẠT ĐỘNG (15/11/2026)

**[NGƯỜI DÙNG XÁC NHẬN]** Sau khi áp dụng bản cuối `ZimboAwarenessIndicator.cs` dùng SpriteRenderer face camera, thời gian tự tắt theo `suspiciousDisplaySeconds`/`alertedDisplaySeconds` và chỉnh Tooltip Inspector cho hai trường này, người dùng xác nhận nguyên văn: “rồi mọi thứ hoạt động oke”. Ghi nhận **phần icon trạng thái M03/2 đã chạy ổn trong Unity local** theo xác nhận người dùng; không yêu cầu kiểm tra lại icon ở bước tiếp. Đây không phải bằng chứng toàn bộ M03 đã nghiệm thu hoặc code đã push lên `main`.

**[BƯỚC KẾ TIẾP]** Người dùng cần tự commit/push checkpoint gameplay vào `main` sau khi nghiệm thu, tránh tự đẩy ghi đè code local. Tiếp tục M03/3: Q421 tránh chen chúc, phân tán tiếp cận Player nhiều hướng nhưng không chiến thuật nhóm phức tạp; Q423 ưu tiên đường vòng, chỉ phá vật cản thực sự phá được khi không còn đường. Cần kiểm tra script `ZimboEnemyMovement.cs` local mới nhất trước khi viết bản thay thế (GitHub main có thể không trùng local). Chưa xác nhận test M03/3.

## M03/2 — XÁC NHẬN ĐÃ PUSH LÊN MAIN, CHUYỂN M03/3 (15/11/2026)

**[XÁC MINH GITHUB]** Đã xác minh nhánh gameplay `main` HEAD = `8000fda38570223b2d7074236d2805e0802d1942`, commit: `feat(M03/2): complete Zimbo hearing, alerts and awareness icons`, thời gian commit GitHub 2026-11-14T22:26:25Z (ngày 15/11 theo giờ Việt Nam). `Assets/_Project/Scripts/Enemies/ZimboEnemyMovement.cs` trên `main` hiện có `AwarenessMode.Investigating` và toàn bộ code M03/2 (44.518 ký tự); prefab `PF_ZimboSmall` có cấu hình hearing, cảnh báo và icon.

**[KẾ TIẾP — M03/3 Q421]** Không yêu cầu commit M03/2 lần nữa. Trước khi sửa code, nghiệm thu tránh chen chúc khi 5–8 Zimbo cùng đuổi. Prefab hiện có `NavMeshAgent` Radius 0.25, Obstacle Avoidance Type = 4 (High Quality), Avoidance Priority 50, Speed 1.4, Acceleration 8; `ZimboEnemyMovement.cs` cấu hình `agent.updatePosition=false`, `agent.updateRotation=false`, cập nhật `agent.nextPosition` và lấy `agent.desiredVelocity` qua `CharacterController.SimpleMove`. Do đó cần xác nhận thực tế chất lượng tránh chồng và tiếp cận nhiều hướng trước khi thêm separation/steering; không được đổi logic M03/2 mà chưa cần. Chưa có bằng chứng Q421 đã đạt; M03/3 chưa hoàn thành.

**[Q423 PHỤ THUỘC M08]** Ưu tiên kiểm tra đường vòng bằng NavMesh hiện có; phá vật cản chỉ có ý nghĩa sau khi hệ damage/công trình phá được được triển khai ở M08, không tự dựng hệ phá giả hoặc cho xuyên tường.


## M03/3 — BÀN GIAO CODE TRÁNH CHEN CHÚC (15/11/2026)

**[ĐÃ GỬI CODE INLINE — CHƯA ÁP DỤNG/CHƯA TEST UNITY]** Trong phiên người dùng yêu cầu triển khai code M03/3 thay vì chỉ hướng dẫn kiểm thử. Đã cung cấp nguyên file C# mới `Assets/_Project/Scripts/Enemies/ZimboEnemyCrowdSteering.cs`, không thay script M03/2. Script là MonoBehaviour độc lập gắn lên root `PF_ZimboSmall`; `RequireComponent` ZimboEnemyMovement, CharacterController và NavMeshAgent; `DefaultExecutionOrder(200)` thực hiện steering phụ trong LateUpdate sau AI gốc, tính vector tách khi các Zimbo đứng sát (Physics.OverlapSphereNonAlloc 64 phần tử, lọc collider cùng loại và dead, chống đếm trùng), MoveTowards làm mượt, NavMesh.SamplePosition với NavMeshQueryFilter và agent.Raycast bảo vệ bờ NavMesh, CharacterController.Move dịch chuyển ngang XZ, cập nhật agent.nextPosition. Khi health thay đổi tạm ngừng tách để tránh ảnh hưởng Knockback. Mọi Inspector field có Tooltip Việt và code có chú thích logic. Giữ nguyên nghe tiếng động, cảnh báo, icon awareness, tầm nhìn, NavMesh path, Damage/Death/Player và prefab đang có.

**[SETUP BẮT BUỘC]** Tạo script mới trên local Unity; sau compile gắn component vào gốc `Assets/_Project/Prefabs/Enemies/PF_ZimboSmall.prefab` và Apply/Save prefab, không gắn trùng trên từng object con. Mặc định separation radius 0.9, speed 0.7, acceleration 7, scan 0.1s, collision layers Everything vì prefab vẫn ở Default; nav sample 0.2, max deviation 0.06, pause damage 0.2. Cần test 5–8 Zimbo quanh Player, trường hợp trùng vị trí, đi đường vòng, rìa NavMesh, nhận Knockback, Death, trạng thái Investigating/Searching và M03/2 awareness icons. Kiểm tra Circle Gizmo và Console. Chỉ khi user xác nhận Unity hoạt động mới gắn nhãn nghiệm thu và nhắc commit gameplay.

**[PHẠM VI]** Đây là bổ sung tránh chen chúc Q421, chưa chứng minh đủ phân tán tự nhiên hay tối ưu đàn rất đông. Q423 đường vòng sử dụng NavMesh hiện có; KHÔNG thêm phá vật cản trước M08 (damage vật thể). Không chỉnh `main` hay gameplay trên GitHub trong phiên này, không tự tuyên bố code đã compile/test.


## M03/3 — NGHIỆM THU UNITY, KHÔNG CẦN CODE STEERING MỚI (15/11/2026)

**[ĐÃ TEST UNITY — NGƯỜI DÙNG XÁC NHẬN]** M03/3 tránh chen chúc: “Ổn, Zimbo tránh nhau được”; M03/3 tìm đường vòng: “Đi vòng hợp lệ”. Người dùng giải thích collider đang có trên Zimbo đã ngăn Zimbo chồng nhau, đồng thời Zimbo **chặn Player di chuyển** và người dùng thích/giữ hành vi này. Không cần thêm separation script khi hệ thống hiện tại đã đáp ứng bài test. Phản hồi này **thay thế hướng dẫn cài đặt bắt buộc** của bản bàn giao code `ZimboEnemyCrowdSteering.cs` trước: bản code mới chỉ đã gửi trong chat, **không có bằng chứng đã được cài/compile/test/commit**, không được đưa vào checklist M03/3 như phụ thuộc. Nếu local đã thêm, bỏ component/script đề xuất nếu người dùng không chọn giữ, không đụng `ZimboEnemyMovement.cs` M03/2 đang ổn.

**[KẾT LUẬN]** **M03/3 = ĐÃ NGHIỆM THU phạm vi hiện tại**: tránh chồng lấn tự nhiên bằng collider, đường vòng hợp lệ theo NavMesh, giữ Zimbo chặn Player. **Phần Q423 phá vật cản khi không còn đường không thuộc nghiệm thu này**, chờ M08 damage/HP công trình. Không có code gameplay mới cần commit nếu user không thay đổi local kể từ commit M03/2 `8000fda`; không tạo commit rỗng. Khi có thay đổi prefab/scene chưa commit thì nhắc user commit thủ công, gợi ý `test(M03/3): verify Zimbo navigation and physical collision`.

**[BƯỚC KẾ TIẾP]** Chuyển sang **M04 — Zimbo Attack/Combat** theo GDD Q407–Q412: các đòn First/Second, kiểm tra hướng và phạm vi tại frame damage, dừng di chuyển và khóa hướng khi tấn công, chỉ ngắt bởi knockback/stun hợp lệ. Đối chiếu `ZimboEnemyMovement.cs`, `ZimboEnemyVisual.cs`, `ZimboEnemyVisualData.cs`, `ZimboPlayerHealth.cs`, visual data/prefab trước khi thêm code. Không thay gameplay/main qua connector. Chưa khẳng định M04 có code hoặc đã test.


## XÁC NHẬN M03/3 — KHÔNG CÓ THAY ĐỔI LOCAL, KHÔNG CẦN COMMIT (15/11/2026)

**[NGƯỜI DÙNG XÁC NHẬN]** Người dùng làm rõ: “không có thay đổi gì từ commit mới nhất chúng đã hoạt động oke rồi”. Xác nhận **không có thay đổi code/Prefab/Scene nào kể từ commit gameplay mới nhất `8000fda38570223b2d7074236d2805e0802d1942` trên `main`**; các hệ thống đang hoạt động tốt. Vì vậy **không tạo commit gameplay mới, không tạo commit rỗng, không yêu cầu user commit**. Đây là nghiệm thu M03/3 bằng kiểm thử hệ thống hiện có, không có code mới: collider hiện tại ngăn Zimbo chồng nhau, collider Zimbo chặn Player (user muốn giữ), NavMesh đi vòng vật cản hợp lệ. Không áp dụng `ZimboEnemyCrowdSteering.cs` AI từng gửi; đó không phải thay đổi local.

**[CHUYỂN MỐC]** M03/3 đã hoàn tất phạm vi hiện có. Bắt đầu M04 — Zimbo Attack/Combat, theo GDD Q403–Q417 và đặc biệt Q405–Q412. Trên `main` hiện chỉ có prefab `PF_ZimboSmall` và visual data `ZV_ZimboSmall`; chưa có prefab/visual data của Big/Axe, chưa có component enemy attack. Phạm vi code đầu tiên hợp lý là `Zombie_Small` V1 với **First-Attack duy nhất** (Q407); Second-Attack Small tuyệt đối để sau V1. Q408–Q412 quy định hit check tại thời điểm damage, dừng di chuyển trong clip, khóa hướng, damage thường không ngắt, mọi Knockback hợp lệ/Stun hủy đòn và không cho damage pending của đòn đã hủy. Chỉ gây damage Player; Q417 cấm friendly-fire Zimbo→Zimbo.

**[ASSET ĐÃ XÁC MINH]** Asset `Zombie_Small` có First-Attack 4 frame cho Down/Up/Side-left/Side; file sprite sheets đã được slice 4 Sprite (ví dụ `Zombie_Small_Down_First-Attack-Sheet4.png`). `ZimboEnemyVisualData.cs` hiện chỉ hỗ trợ Idle/Walk/Death; `ZimboEnemyVisual.cs` chỉ phát Idle/Walk/Death; `ZimboEnemyVisualDataEditor.cs` auto-find chỉ các sheet Idle/Walk/Death. `ZimboEnemyMovement.cs` chưa có attack lock; `ZimboEnemyHealth.cs` có knockback timer private nhưng chưa expose trạng thái; `ZimboPlayerHealth.TakeDamage(float,string)` đã có API unique hit key. GDD chưa chốt lượng damage/cooldown/attack range/angle/impact frame cho Small; dùng Inspector với giá trị khởi tạo test rõ ràng, không ghi chúng là quyết định GDD.

**[TRẠNG THÁI M04]** Chưa có code/compile/test M04. Không sửa `main` qua connector. Khi triển khai phải bảo toàn M03 movement/hearing/alerts/awareness icons, player HP/death, Zimbo HP/knockback/death và chỉ thêm phạm vi cần thiết. Gửi nguyên file C# mọi file sửa, Tooltip và chú thích tiếng Việt đầy đủ, nói rõ asset auto assignment và cách kiểm thử; nhắc user chỉnh mốc damage First-Attack trong Inspector theo frame tiếp xúc thực tế. Không dùng Second-Attack Small V1. Big/Axe triển khai sau khi Small attack loop đã test ổn.


## M04/1 — GỬI GÓI CODE FIRST-ATTACK CHO ZIMBO_SMALL (15/11/2026)

**[GÓI CODE ĐÃ TẠO — CHƯA ÁP DỤNG/CHƯA COMPILE/CHƯA TEST UNITY]** Đã tạo gói `Zimbo_M04_1_Small_First_Attack.zip`, gồm hai file đặt đúng đường dẫn Unity: `Assets/_Project/Scripts/Enemies/ZimboEnemyAttack.cs` (component mới, chỉ First-Attack của Zombie_Small V1) và bản đầy đủ `Assets/_Project/Scripts/Enemies/ZimboEnemyHealth.cs` (giữ logic gốc, thêm read-only property `IsKnockedBack` để phân biệt damage thường với Knockback thực sự đang chạy). Gói được tạo trong phiên này; người dùng cần giải nén vào root Unity project, để Unity compile, thêm `ZimboEnemyAttack` vào root prefab `PF_ZimboSmall`.

**[PHẠM VI CODE]** Attack component tự tìm các Sprite sheet đã slice theo bốn tên asset Zombie_Small Down/Up/Side-left/Side First-Attack-Sheet4; chỉ điền mảng Sprite đang trống. Chỉ bắt đầu khi `CurrentMode == Chasing` và `CanSeePlayer`; dừng/reset NavMesh, khóa hướng theo `movement.LookDirection`, phát frame theo Attack FPS, tại frame cấu hình kiểm tra lại range + góc hướng đã khóa rồi gọi `ZimboPlayerHealth.TakeDamage(amount, uniqueHitKey)`. Một animation chỉ có một hit key. Damage thường không hủy; `ZimboEnemyHealth.IsKnockedBack` true thì hủy ngay và bỏ damage đang chờ, đợi knockback kết thúc rồi mới bật lại Movement. Có public `InterruptAttack()` làm hook cho Stun tương lai; không tự thêm Stun. Chỉ có target Player Health, nên không gây friendly-fire Zimbo→Zimbo. Không triển khai Small Second-Attack, Big, Axe, structure damage hoặc hit effect ở bước này.

**[GIÁ TRỊ THỬ — KHÔNG PHẢI GDD CHỐT]** Attack Range 0.75 (nhỏ hơn stopping distance 0.85 hiện tại của PF_ZimboSmall), Attack Angle 100°, Damage 10 HP, Cooldown 1.2s, Attack FPS 12, Damage Frame 2 (đếm từ 1). GDD chưa chốt các số này. Người dùng bắt buộc xem sprite/GIF trong Unity và chỉnh `Damage Frame` trùng frame tiếp xúc thật; đây là điều kiện nghiệm thu quan trọng Q408. Các giá trị đều có Tooltip tiếng Việt và chỉnh Inspector.

**[LƯU Ý KIẾN TRÚC CẦN KIỂM THỬ]** Trong clip First-Attack, component tạm `movement.enabled = false` để đảm bảo Q409 dừng di chuyển và Q410 khóa hướng mà không sửa nguyên file Movement 1,482 dòng. `ZimboEnemyMovement.OnDisable` tạm ngừng nhận static noise/direct-alert và HealthChanged trong khoảng animation ngắn; OnEnable đăng ký lại khi đòn kết thúc/Knockback hồi phục. `OnDisable` của Attack khôi phục Movement khi prefab/Chunk bị tắt giữa clip. Kiểm tra đặc biệt phản ứng noise/alert/damage-source nếu xảy ra đúng trong lúc Zimbo đang đánh; nếu có sự kiện bị bỏ lỡ thì M04 cần thay cách tắt Movement bằng attack-lock flag trong Movement (refactor sau, không mặc định đã hoàn hảo).

**[CÁCH CÀI/TEST]** Giải nén vào root project. Trong Unity đợi compile; mở `PF_ZimboSmall` Prefab Mode; Add Component `ZimboEnemyAttack` ở GameObject gốc; xác nhận bốn mảng First-Attack tự có 4 Sprite; Save prefab. Bật `Log Attack Events` tạm để xem Start/Hit/Miss/Finish. Test 4 hướng; Player đứng trước và trong tầm thì nhận damage đúng 1 lần; né ra ngoài range hoặc góc trước Damage Frame thì đòn trượt; di chuyển trong clip không làm Zimbo đuổi theo/đổi hướng; damage thường không hủy; knockback hợp lệ hủy và không có damage pending; Death dừng attack. Nếu compile error, gửi nguyên Console error. Chưa có Unity runtime ở đây, không tuyên bố code đã compile hoặc test. Không commit gameplay cho tới khi user kiểm thử đạt.


## M03/2 BỔ SUNG — ICON COOLDOWN VÀ PACK FOLLOW (15/11/2026)

**[CÂU YÊU CẦU]** Người dùng phản ánh '?'/'!' lặp lại khi tầm nhìn thay đổi nhanh; một số Zimbo đang trong đàn vẫn tách đi điều tra khi mất LOS vì Collider đồng loại, muốn chúng bám đàn có tín hiệu trực tiếp thay vì bỏ nhóm. Xem bổ sung GDD ngày 15/11/2026 (giữ Q435/Q436, không relay, không tiết lộ tọa độ Player chính xác).

**[ĐÃ CUNG CẤP CODE TRONG CHAT — CHƯA THỬ UNITY]** Bản chỉnh sửa nguyên file `Assets/_Project/Scripts/Enemies/ZimboAwarenessIndicator.cs`: 3 trường Inspector `suspiciousRetriggerCooldown`, `alertedRetriggerCooldown`, `suppressQuestionAfterAlertSeconds` với Tooltip tiếng Việt và thời điểm phát mới. Bản chỉnh sửa nguyên file `Assets/_Project/Scripts/Enemies/ZimboEnemyMovement.cs`: danh sách Zimbo active, tìm Leader trực tiếp nhìn thấy Player cùng Target và trong bán kính, `IsFollowingPack` riêng (không gán `CanSeePlayer=true`), đi theo Transform Leader, grace khi mất Leader, trở về tìm kiếm/điều tra tùy việc bản thân có từng trực tiếp nhìn thấy hay chỉ nhận tin; tùy chọn bỏ qua collider đồng loại chỉ trong Raycast tầm nhìn. Không thay NavMeshAgent/CharacterController vật lý, không thêm component/prefab, không sửa `ZV_ZimboSmall`.

**[GIÁ TRỊ BAN ĐẦU CHỈ ĐỂ TEST]** Icon ?: cooldown 3s, icon !: cooldown 5s, chặn '?' sau '!' 2.5s; pack follow radius 10u, spacing 0.7u, grace 2s, cue memory 12s. Tất cả có thể chỉnh Inspector, không phải cân bằng GDD đã chốt. Khuyến nghị test 8 Zimbo, một vài con bị đồng loại/tường che, LOS luân phiên, noise/alert, cùng mất dấu, Player chết, một Leader chết/disable hoặc đang Attack, collider chặn Player vẫn còn, UI icon không lặp, Console. Chưa compile/chưa test, không commit gameplay cho tới khi user xác nhận.


## CHỐT TIẾN ĐỘ TỪ MAIN — M04/2 ZOMBIE_BIG (15/11/2026)

**[ĐÃ XÁC MINH MAIN]** Commit mới nhất `073cef1b65cf6b8bb2db24b5ebf83165f5601f2e` (15/11/2026): `feat(enemy): implement Zimbo first attack, pack following and awareness icon cooldowns`. Commit này chứa `ZimboEnemyAttack.cs`, cập nhật Health, Movement, AwarenessIndicator, Visual, VisualData, VisualDataEditor, `ZV_ZimboSmall.asset`, `PF_ZimboSmall.prefab`, Scene và các asset khác. **Đã commit không đồng nghĩa đã kiểm thử Unity đạt tất cả trường hợp**. Không yêu cầu tách commit.

**[BƯỚC TIẾP THEO]** M04/2 — Zombie_Big. Repository main ở mốc vừa kiểm tra chỉ có `PF_ZimboSmall.prefab` và `ZV_ZimboSmall.asset`, chưa có `PF_ZimboBig`/`ZV_ZimboBig`. M04/2.1 cần tạo Visual Data riêng Big nhưng tập trung toàn bộ Sprite Idle/Walk/Death/First-Attack/Second-Attack trong cùng asset và tạo prefab Big dùng hệ thống chung. Khi đã hoạt động Idle/Walk/Death, triển khai GDD Q405–Q406: 3 First-Attack thường → 1 Second-Attack nện đất; dùng cùng mốc impact đã điều chỉnh theo frame để khởi tạo sóng tròn lan và đất văng, damage thực sự theo sóng quét, không áp dụng tất cả tức thời. Không tạo script combat trùng chức năng nếu có thể mở rộng lớp chung. Trong phiên người dùng hỏi “rồi tới cái gì” mới **xác định bước kế tiếp**, chưa gửi code mới hoặc áp dụng gameplay.


## M04/2.1 — AUTO FIND VISUAL DATA THEO LOẠI ZIMBO (15/11/2026)

**[CHỈ ĐẠO NGƯỜI DÙNG]** Người dùng không muốn gán Sprite Sheet Zombie_Big thủ công sau khi duplicate ZV_ZimboSmall; yêu cầu **Auto Find tự phân biệt theo từng loại Zimbo**, không hardcode Zombie_Small. Trong `Assets/_Project/Editor/ZimboEnemyVisualDataEditor.cs` (`main` trước sửa) Auto Find chỉ tìm tên `Zombie_Small_*` và chỉ điền ô trống; vì thế duplicate `ZV_ZimboSmall` thành `ZV_ZimboBig` sẽ giữ toàn bộ frame Small cũ. Đã xác minh asset ZIP trong repo có thư mục `Enemies/Zombie_Small/`, `Zombie_Big/`, `Zombie_Axe/` với các sheet Idle/Walk/First-Attack và Death mỗi loại (một số Death thiếu theo hướng), trong đó `Zombie_Small_Down_walk-Sheet6` viết `walk` thường. Giữ đúng các trường VisualData hiện tại, không tạo mảng Sprite trong Attack.

**[YÊU CẦU CÀI ĐẶT]** Bản cập nhật một file Editor thay thế dùng tên asset (`ZV_ZimboSmall`, `ZV_ZimboBig`, `ZV_ZimboAxe`) để suy ra prefix/đường dẫn `Zombie_Small`, `Zombie_Big`, `Zombie_Axe`; tìm sheet cùng loại và đúng hướng/animation, chịu được khác biệt chữ hoa/thường của `walk`, xếp Sprite frames Y giảm dần/X tăng dần. Nút Auto Find bổ sung ô trống và **sửa các frame/sheet mang nhầm loại khi nhân bản asset**, không ghi đè các frame hợp lệ hoặc custom được gán thủ công. Nếu không tìm thấy asset loại tương ứng, không dùng sheet Small làm fallback; log số ô sửa/điền/thiếu. Chỉ xử lý các trường sprite thật sự có trong VisualData (`idle`, `walk`, `firstAttack`, `firstDeath`, `secondDeath`); `secondAttack` hiện chưa tồn tại trong class Data, sẽ mở rộng nhất quán cùng VisualData khi triển khai M04/2.2.

**[TRẠNG THÁI]** Mã Editor gửi nguyên file trong chat để user áp dụng; **chưa xác nhận biên dịch/test trong Unity, không ghi `main`**. Sau compile user chọn/duplicate `ZV_ZimboBig`, nhấn Auto Find, xác minh đúng Zombie_Big, rồi gán prefab `PF_ZimboBig`. Không yêu cầu người dùng gán thủ công từng sheet. Nếu sau này thêm loại Zimbo mới không nằm trong ba loại đã có asset, phải mở rộng ánh xạ/logic, không tự nhận sai loại.


## M04 — SỬA LỖI SPRITE ATTACK GIẬT / IDLE-WALK GHI ĐÈ (15/11/2026)

**[BẰNG CHỨNG TỪ UNITY LOG USER GỬI]** File log chứa nhiều đợt `PF_ZimboSmall` và `PF_ZimboBig` `BeginAttack -> ApplyDamageAtImpact -> FinishAttack`, damage -15 HP, Small Damage Frame 3/Big Damage Frame 4. Log **không ghi CancelAttack/Knockback hoặc exception** trong các chu kỳ đó. Thấy người dùng bấm F10 Reset Health định kỳ. Không suy luận lỗi hủy attack liên tục từ log.

**[NGUYÊN NHÂN ĐÃ ĐỐI CHIẾU CODE MAIN]** `ZimboEnemyVisual.LateUpdate` (`DefaultExecutionOrder(200)`) cập nhật Idle/Walk sprite **mọi frame**; `ZimboEnemyAttack.LateUpdate` (`DefaultExecutionOrder(300)`) chỉ gán Attack Sprite khi `frame != currentFrame`. Trong nhiều khung hình giữa hai frame attack, Visual đã ghi đè sprite và Attack không ghi lại, dẫn tới sprite Idle/Walk xen kẽ liên tục và hình ảnh đánh giật/nhấp nháy. `Debug.Log` quá nhiều với Stack Trace khi bật `logAttackEvents` cũng có thể gây khựng Unity Editor khi nhiều Zimbo đồng thời. Ngoài ra Attack hiện `movement.enabled=false` trong đòn: tạm gỡ event AI/pack và ẩn icon, còn hạn chế kiến trúc chưa xử lý trong bản sửa sprite này.

**[ĐÃ GỬI CODE SỬA TRỰC TIẾP TRONG CHAT — CHƯA TEST UNITY]** Thay đầy đủ 2 file `Assets/_Project/Scripts/Enemies/ZimboEnemyVisual.cs` và `Assets/_Project/Scripts/Enemies/ZimboEnemyAttack.cs`: Visual cache Attack và khi `IsAttacking` chỉ xử lý Camera Face bằng `LockedDirection`/`LockedDirectionName`, không gọi UpdateSprite Idle/Walk; Attack expose hai property read-only, `LateUpdate` đảm bảo sprite đang hiển thị là `activeFrames[frame]` ngay cả khi `currentFrame` không đổi. Giữ nguyên toàn bộ SerializedFields cũ, dữ liệu `ZV_ZimboSmall`/`ZV_ZimboBig`, timeline FPS, Damage Frame, hit key, cooldown, knockback và logic damage; chỉ fix lỗi tranh quyền render Sprite. Chưa test/compile trực tiếp trong Unity và chưa commit gameplay lên main. Test 1 Small/1 Big và nhiều Zimbo, nhìn từng frame không xen Idle/Walk; tắt `Log Attack Events` trong Inspector để đo mượt độc lập khỏi log overhead.

**[NỢ KỸ THUẬT]** Tách dừng chuyển động khỏi việc disable toàn component `ZimboEnemyMovement` (hiện làm OnDisable tháo event theo đàn/tiếng động) bằng attack lock khi bước tích hợp AI-Combat tiếp theo. Bản sửa hiện tại chủ đích xử lý lỗi Sprite giật trước, không khẳng định AI liên lạc không gián đoạn trong suốt Attack.


## PLAYER DAMAGE FEEDBACK — TRIỂN KHAI CHỜ UNITY TEST (15/11/2026)

**[TRẠNG THÁI]** Người dùng phản hồi sửa M04/1 Enemy Attack giật đã ổn và nói có thể commit: đề xuất commit riêng `fix(enemy): prevent animation flickering during first attacks` (AI không ghi `main`). Tiếp theo yêu cầu mỗi lần Player nhận damage có knockback mượt và Sprite trắng nhấp nháy. Main Player Health hiện có `DamageTaken(float)` và `Died` (không có nguồn hit); `ZimboPlayerMovement` điều khiển CharacterController, Weapon Recoil đang tích hợp; HUD đã có hiệu ứng damage trắng riêng. Player prefab có `Visual/Body` và `Visual/Weapon`, project URP 17.0.4.

**[ĐÃ GỬI CODE NGUYÊN FILE — CHƯA TEST UNITY]** Hai file mới `Assets/_Project/Scripts/Player/ZimboPlayerDamageFeedback.cs` và `Assets/_Project/Shaders/ZimboPlayerHitWhiteFlash.shader`: component gắn root Player đăng ký `DamageTaken`, xác định Zimbo đang Attack gần nhất qua OverlapSphereNonAlloc để đẩy Player ra xa nguồn đang đánh (fallback ngược hướng ngắm), CharacterController.Move thực hiện knockback tiến trình giảm tốc mượt; tạo SpriteRenderer overlay Body/Weapon tại runtime, shader trắng giữ Alpha texture Sprite hiện tại, không chỉnh Animator hoặc Material của Body gốc. Các field Inspector có Tooltip tiếng Việt, hiệu ứng dừng khi Died. **Chú ý giới hạn**: Health event không mang nguồn chính xác; với nhiều attacker trùng thời điểm việc chọn Zimbo đang đánh gần nhất là gần đúng; khi bổ sung chuẩn nguồn damage nên truyền nguồn tường minh, không khẳng định chính xác 100%. Hai file mới chưa được biên dịch/thử trong Unity; cần user tạo script/shader, thêm component và kéo shader asset tham chiếu Inspector, kiểm tra F8/F10, Enemy First Attack, HUD/Weapon recoil, Death/Respawn. Không sửa code cũ hoặc main qua connector, chưa có commit cho feature mới.


## XÁC NHẬN UNITY TEST + MAIN COMMIT — PLAYER DAMAGE FEEDBACK (15/11/2026)

**[NGƯỜI DÙNG XÁC NHẬN]** Player nhận sát thương Knockback mượt + Sprite trắng nháy đã hoạt động ổn, user đã tự commit. Kiểm tra trực tiếp main: `1e34035dfa9ba32c91bbd303e33b0ab2cb442a1c` (`feat(player): add damage knockback and white hit flash`), có `Assets/_Project/Scripts/Player/ZimboPlayerDamageFeedback.cs`, shader `Assets/_Project/Shaders/ZimboPlayerHitWhiteFlash.shader`, và prefab Big được chỉnh. Trước đó main `59888550895a99da466d37f6c43a14b443c731e1` (`fix(enemy): prevent animation flickering during first attacks`), thêm `ZV_ZimboBig.asset`, `PF_ZimboBig.prefab`, sửa `ZimboEnemyVisualDataEditor.cs` và Attack/Visual. **Không yêu cầu commit lại hai lần nữa.**

**[BƯỚC KẾ TIẾP]** M04/2.2 tiếp tục Zombie_Big: chuẩn bị Second-Attack Sprite trong cùng `ZV_ZimboBig` (không gán ở component Attack), sau đó hệ combo 3 First → 1 Second và sóng nện đất/FX theo GDD Q405–Q406. Phải giữ tương thích asset Small/Big và mã hoạt động; chỉ sửa các file liên quan, gửi nguyên mã C# theo quy tắc, hướng dẫn thao tác trong Unity. Chưa triển khai phần SecondAttack và chưa ghi main ở bước này.


## M04/2.2 — ĐÃ TẠO GÓI CODE ZOMBIE_BIG SECOND-ATTACK (15/11/2026)

**[ĐÃ TẠO CODE — CHƯA ÁP DỤNG, CHƯA COMPILE, CHƯA TEST UNITY, CHƯA COMMIT GAMEPLAY]** Trong chat này, AI đã đối chiếu thực tế nhánh main tại commit `1e34035dfa9ba32c91bbd303e33b0ab2cb442a1c`, đọc `ZimboEnemyAttack.cs`, `ZimboEnemyVisualData.cs`, `ZimboEnemyVisual.cs`, `ZimboEnemyVisualDataEditor.cs`, các API `ZimboEnemyMovement`, `ZimboEnemyHealth`, `ZimboPlayerHealth` và xác minh thư mục asset `Zombie_Big` có đủ 4 sheet `Second-Attack-Sheet15` (Down/Up/Side-left/Side); file .meta của sheet Down đang dùng Sprite Multiple. GDD lớn không trả được nội dung đầy đủ trong lần truy xuất này; yêu cầu cơ chế đối chiếu từ hồ sơ kỹ thuật Q405–Q406 đã ghi.

**[GÓI BÀN GIAO]** `Zimbo_M04_2_2_Big_Second_Attack.zip` đã tạo thành công trong cuộc trò chuyện, chứa cấu trúc `Assets/` và `README_VI.md`: thay thế `Assets/_Project/Scripts/Enemies/ZimboEnemyAttack.cs`, thay thế `Assets/_Project/Scripts/Enemies/ZimboEnemyVisualData.cs`, thay thế `Assets/_Project/Editor/ZimboEnemyVisualDataEditor.cs`, tạo mới `Assets/_Project/Scripts/Enemies/ZimboGroundShockwave.cs`. Không sửa `ZimboEnemyVisual.cs`, code Movement/Health hoặc nhánh main qua GitHub connector. File ZIP của sandbox không tự được đưa vào repository và có thể không còn khi đổi phiên.

**[HÀNH VI MỚI TRONG CODE ĐỀ XUẤT]** Chỉ bật `Enable Second Attack` trên `PF_ZimboBig` (Small mặc định tắt); 3 First-Attack hoàn tất mới chuyển sang Second-Attack nện đất; First bị ngắt không cộng combo, Second bị ngắt không tiêu thụ lượt Second đang chờ; hoàn tất Second reset combo. Các frame lấy từ cùng VisualData theo từng hướng, Editor Auto Find/Sync tìm `Zombie_Big_*_Second-Attack-Sheet15`, không fallback nhầm loại. Tại `Second Attack Impact Frame`, tạo sóng nện đất cố định ở World; bán kính tiến dần theo thời gian, quét khoảng bán kính giữa frame trước/hiện tại, gây damage Player một lần bằng hit key riêng khi mép sóng chạm Player, không gây ngay cho cả vùng và không friendly-fire. Sóng có LineRenderer vòng tròn + hạt đất ParticleSystem dựng runtime, không yêu cầu tạo prefab FX. Khoảng sóng chưa hoàn tất bị hủy khi Knockback/Stun/Death/disable Attack; animation và sóng phải hoàn tất mới mở lại Movement. Giữ logic Visual không ghi đè Idle/Walk trong thời gian Attack.

**[CẤU HÌNH KHỞI TẠO ĐỂ TEST — KHÔNG PHẢI CÂN BẰNG GDD]** Combo 3; Second FPS 15; Impact Frame 9/15 (phải căn lại theo sprite chạm đất); Second Damage 20 HP; sóng bán kính 3.5 Unity Unit, lan trong 0.55 giây, hit band 0.25; viền rộng 0.12, cao 0.08, hạt đất 60/giây. Mọi field mới có Tooltip tiếng Việt. User cần giải nén vào root Unity, compile, mở `ZV_ZimboBig` và nhấn AUTO FIND / SYNC, bật Second Attack trên `PF_ZimboBig`, test combo và damage theo thời điểm mép sóng chạm Player, interrupt và small regression. Chỉ đề nghị commit gameplay sau khi user test đạt: `feat(enemy): add Zombie Big combo and ground shockwave`.

**[GIỚI HẠN CHƯA XỬ LÝ]** Code chưa compile/Play Mode thực tế; `ZimboPlayerDamageFeedback` vẫn suy đoán hướng đẩy từ Zimbo đang Attack gần nhất, có thể fallback ở mép sóng xa; `ZimboEnemyAttack` vẫn tạm disable `ZimboEnemyMovement` trong animation như code main, có thể bỏ lỡ event noise/alert trong lúc tấn công. Chưa giải quyết hai nợ kỹ thuật này trong M04/2.2; không tự thay đổi GDD.


## ĐÍNH CHÍNH BÀN GIAO M04/2.2 — KHÔNG RÚT GỌN CODE GỐC (16/11/2026)

**[CHỈ ĐẠO NGƯỜI DÙNG]** Mã nguồn Unity phải được gửi **nguyên file trực tiếp trong chat**, không dùng ZIP thay thế. Người dùng phản hồi các bản thay thế do AI gửi ngắn hơn code gốc, yêu cầu tuân thủ nghiêm quy tắc giữ nguyên code đã hoạt động. Các bản rút gọn trước đó của `ZimboEnemyAttack.cs`, `ZimboEnemyVisualData.cs` và `ZimboEnemyVisualDataEditor.cs` **KHÔNG ĐƯỢC DÙNG**; chúng không chứng minh bảo toàn Tooltip, chú thích và logic cũ.

**[ĐÃ ĐỐI CHIẾU GỐC `main`]** Blob gốc: `ZimboEnemyAttack.cs` SHA `323dd01e7a40d5b9e2954d4e42e2e947d5e03269` (785 dòng); `ZimboEnemyVisualData.cs` SHA `0b6804547d0245c13eef1cc24fd35c4267118159` (200 dòng); `ZimboEnemyVisualDataEditor.cs` SHA `4936af0e97fb9fed9b80384ab5630060a9c732ad` (913 dòng). Phiên này đã trình bày lại nguyên mã đầy đủ của ba file, dựa vào nội dung các file gốc và chỉ bổ sung Second-Attack/Visual Data/Auto Find, giữ các trường cũ và thuật toán cũ; `ZimboGroundShockwave.cs` là file mới đã được gửi nguyên mã trực tiếp trong chat trước đó.

**[TRẠNG THÁI]** Đây mới là **CODE ĐÃ GỬI — CHƯA COMPILE, CHƯA TEST UNITY, CHƯA ÁP DỤNG VÀ CHƯA COMMIT GAMEPLAY**. Không tự nhận hoàn tất M04/2.2; hướng dẫn user chạy Auto Find trên `ZV_ZimboBig`, bật Second Attack trên `PF_ZimboBig`, test Small regression, combo 3 First → 1 Second, sóng, Knockback, Death; chỉ đề xuất commit khi user xác nhận hoạt động. Repo `main` không bị sửa qua GitHub connector.


## M04/2.2 — THAY ĐỔI SÓNG XUNG KÍCH CHẠM MỚI GÂY DAMAGE VÀ HẤT TUNG (16/11/2026)

**[YÊU CẦU MỚI CỦA NGƯỜI DÙNG]** Cho chỉnh chính xác **frame bắt đầu sóng xung kích** của Zombie_Big Second-Attack; sát thương Player **chỉ khi mép sóng chạm collider**; các đối tượng nằm trong vùng sóng và bị mép sóng quét qua sẽ được **hất tung lên**. Không được viết lại rút gọn code gốc hay thay bằng ZIP: bàn giao nguyên file trên chat.

**[ĐÃ ĐỐI CHIẾU]** Nhánh gameplay `main` đến lúc kiểm tra vẫn ở commit `1e34035dfa9ba32c91bbd303e33b0ab2cb442a1c`, chưa có `ZimboGroundShockwave.cs`. Bản mở rộng Second-Attack với `secondAttackImpactFrame` và combo đã được gửi trong chat trước nhưng không xác nhận đã áp dụng local. Player dùng `CharacterController.SimpleMove` và DamageFeedback `CharacterController.Move`, Zimbo dùng `CharacterController` + `NavMeshAgent.updatePosition=false`, Rigidbody động dùng AddForce.

**[CODE ĐÃ GỬI TRỰC TIẾP TRONG CHAT — CHƯA TEST UNITY]** Hai nguyên file: thay `Assets/_Project/Scripts/Enemies/ZimboGroundShockwave.cs` (file mới so với main nhưng đã cung cấp trong chat trước), thay `Assets/_Project/Scripts/Enemies/ZimboEnemyAttack.cs` (giữ First-Attack và Second-Attack combo, bổ sung các trường Inspector cho hất tung). Không sửa `ZimboEnemyVisualData.cs`, Editor, Visual, Movement hoặc Health trong lượt này; các file VisualData/Editor của mốc trước phải được áp dụng để Second-Attack có Sprite. Cấu hình `Second Attack Impact Frame` vẫn chọn frame phát sóng 1–15; khi sóng chạy, `OverlapSphereNonAlloc` + kiểm tra khoảng bán kính mép sóng so với collider bounds trên mặt phẳng XZ, damage Player tại lần chạm đầu tiên bằng uniqueHitKey, hất Rigidbody động qua `ForceMode.VelocityChange`, hất Player/các CharacterController qua `Move` và trọng lực riêng, không hất vật tĩnh/nguồn phát, không damage Zimbo đồng loại. Sóng không cấp thêm component cho prefab. Mỗi đối tượng hất tối đa một lần mỗi sóng; sóng bị ngắt không nhận hit mới, chuyển động đã phát tiếp tục cho tới khi rơi/timeout.

**[THÔNG SỐ TEST MỚI — CHƯA CHỐT CÂN BẰNG]** Impact Frame 9/15, tốc độ hất lên 6.5u/s, ra ngoài 1.5u/s, trọng lực CharacterController 18u/s², tối đa theo dõi rơi 2s, chiều cao tiếp xúc 1.4u, layer mask Everything; các trường có Tooltip tiếng Việt và chỉnh trong `PF_ZimboBig > ZimboEnemyAttack`. Chỉ tác động collider có Rigidbody không kinematic hoặc CharacterController; Static Collider không di chuyển. Chưa có compile/Play Mode thực tế; cần test Big combo, 4 hướng impact, damage mép sóng, Rigidbody, Player knockup/landing, Zimbo NavMesh sau hất, FPS thấp, ngắt đòn, Small regression. Không commit gameplay cho tới khi user xác nhận.


## M03 BỔ SUNG — PHÁT HIỆN PLAYER 360 ĐỘ Ở CỰ LY GẦN (16/11/2026)

**[YÊU CẦU NGƯỜI DÙNG]** Mọi Zimbo có một vùng phát hiện Player **360 độ trong bán kính nhỏ** tùy chỉnh trong Inspector, đồng thời giữ hình nón phát hiện xa (GDD Q434) và không phá các hệ thống AI đã hoạt động. Phạm vi gần cho phép nhìn cả phía sau lưng khi Player ở sát nhưng vẫn bị tường/công trình cản bởi Raycast đã có; không tự cấp khả năng nhìn xuyên tường.

**[ĐÃ ĐỐI CHIẾU CODE]** `Assets/_Project/Scripts/Enemies/ZimboEnemyMovement.cs` tại nhánh `main` SHA `290830b6b0f0af8c572fe7538fb60292df09628b` (1942 dòng). `CheckPlayerVisible()` hiện chặn bằng `detectionRange` và `visionAngle` trước Raycast. `UpdatePerception()` và `IsPlayerStillVisibleNow()` đều gọi hàm này. Do đó chỉ cần bổ sung cờ `enableNear360Detection` và bán kính `near360DetectionRadius`, bỏ kiểm tra góc/giới hạn xa khi nằm trong bán kính gần rồi **giữ nguyên khâu Raycast**. Gizmo màu cyan hiển thị vùng gần, `OnValidate` chặn bán kính âm; hai trường mới không dùng `MinAttribute`/`RangeAttribute` để tránh Tooltip bị che như người dùng đã phản ánh.

**[TRẠNG THÁI]** Đang bàn giao nguyên file `ZimboEnemyMovement.cs` trực tiếp trong chat theo quy tắc. Chưa áp dụng local, chưa compile/Play Mode, chưa commit gameplay lên `main`. Giá trị ban đầu thử nghiệm bán kính gần 2 Unity Units, có thể chỉnh trên từng prefab Zimbo. Kiểm tra Player phía sau lưng trong bán kính và ở xa ngoài hình nón, Player sau tường trong bán kính, phản ứng đàn và icon, Gizmo, Small/Big regression. Không đồng nhất chỉnh sửa `ai-context` với đã code gameplay.


## CHUẨN HÓA TÊN ZIMBO VÀ SỬA COMMIT MAIN (16/11/2026)

**[YÊU CẦU]** Người dùng chốt tên nhân vật game là **Zimbo Small, Zimbo Big, Zimbo Axe**, không tự gọi là Zombie khi mô tả hoặc đặt commit. Các tên định danh asset gốc `Zombie_*` (thư mục `Enemies/Zombie_*`, các sheet trong asset pack, các chuỗi mapping Auto Find trong `ZimboEnemyVisualDataEditor.cs`) **phải giữ nguyên** để tránh gãy tham chiếu và tìm Sprite sai.

**[ĐÃ SỬA THÀNH CÔNG MAIN]** Commit cũ `4eca831dbc617f52ba1befc1bd3cd4bfb642d5e9` đã được thay thế bằng commit mới `0879658308e6d77afc81c2f6ab2c94f876627c7f` (cùng parent `1e34035dfa9ba32c91bbd303e33b0ab2cb442a1c`) bằng cập nhật ref `main` có `expected_sha`/force-with-lease. Tên commit mới: `feat(enemy): add Zimbo Big shockwave attack and 360-degree close-range detection`. Trong tree mới đã sửa CHỈ các chuỗi hiển thị/chú thích: `ZimboEnemyAttack.cs` (8 chỗ), `ZimboEnemyVisualData.cs` (4 chỗ), `ZimboGroundShockwave.cs` (1 chỗ) từ `Zombie_Big`/`Zombie_Small` sang `Zimbo Big`/`Zimbo Small`. Không đổi tên class, field, asset, thư mục, Sprite, prefab hoặc gameplay. Đã truy vấn lại `main` và xác nhận SHA commit/tên commit mới và 3 blob mới. `ZimboEnemyVisualDataEditor.cs` còn các chuỗi `Zombie_Small`/`Zombie_Big`/`Zombie_Axe` vì đây là mapping thực tới tên thư mục và sprite gốc, **không thay**.

**[LƯU Ý LOCAL]** Vì yêu cầu đổi commit đã push dẫn đến thay SHA, bản local đang đứng trên commit cũ có thể phân nhánh với `origin/main`. Khi working tree sạch và không có commit local mới, nên `git fetch origin` rồi đồng bộ nhánh local về `origin/main`; không reset hard khi còn thay đổi chưa lưu.


## M06/1 — VISUAL DATA ZIMBO AXE VÀ AUTO FIND ĐẦY ĐỦ (16/11/2026)

**[ĐỐI CHIẾU]** Trên `main` (sau commit sửa tên `0879658`) đã đọc `ZimboEnemyVisualData.cs`, `ZimboEnemyVisualDataEditor.cs` (924 dòng), `ZimboEnemyVisual.cs` và cấu trúc asset `Enemies/Zombie_Axe/` với hai thư mục con `No-Axe/` và `Axe/`. Prefix `Zombie_*` là **tên nguồn asset pack**, không phải tên nhân vật game; mọi giao diện và commit dùng **Zimbo Small/Big/Axe**. GitHub main trước bước này có `PF_ZimboSmall`, `PF_ZimboBig`, chưa có `PF_ZimboAxe`.

**[ĐÃ GỬI CODE NGUYÊN FILE TRỰC TIẾP TRONG CHAT — CHƯA COMPILE/TEST UNITY]** M06/1 chỉ sửa hai file: `Assets/_Project/Scripts/Enemies/ZimboEnemyVisualData.cs` (bổ sung dữ liệu No-Axe theo bốn hướng, Taking-Axe, bộ sprite của rìu bay/tiếp đất/nằm đất và accessor, giữ nguyên các trường/method cũ), `Assets/_Project/Editor/ZimboEnemyVisualDataEditor.cs` (Auto Find cùng một nút cho các sprite ở thư mục gốc, No-Axe và Axe; giữ cách điền/sửa dữ liệu và preview Editor gốc; tên hiển thị Zimbo, prefix tìm asset vẫn `Zombie_Axe`). Thông số không dùng thêm Min/Range. Có chú thích và Tooltip Việt. M06/1 **CHỈ DỮ LIỆU HÌNH ẢNH**, chưa triển khai chuyển trạng thái gameplay, ném/nhặt rìu, hiển thị No-Axe runtime.

**[ASSET ĐÃ XÁC MINH]** `Zombie_Axe_No-axe_[Down/Up/Side-left/Side]_[Idle/Walk/First-Attack/Taking-Axe]-SheetN`, Death chỉ Left/Right. Trong `Axe/`: `Axe_Vertical_Thrown-Sheet9` dùng chung hướng Up/Down, `Axe_Side-left_Thrown-Sheet9`, `Axe_Side_Thrown-Sheet9`, Landing-Sheet5 có Down/Side-left/Side nhưng KHÔNG có `Axe_Up_Landing-Sheet5`, Landed PNG có cả bốn hướng. PNG `Axe_Up_Landed.png` có meta SpriteMode Multiple nhưng không chứa sprite slice: Editor mới tự chuyển sang Sprite Single **chỉ với *_Landed.png chưa có Sprite**. Không gán fallback sai hướng.

**[THAO TÁC CẦN USER LÀM]** Chép nguyên hai file, chờ Unity compile; duplicate `ZV_ZimboSmall.asset` thành `ZV_ZimboAxe.asset` và `PF_ZimboSmall.prefab` thành `PF_ZimboAxe.prefab` (nếu chưa có), gán Visual Data mới vào `ZimboEnemyVisual`, nhấn `AUTO FIND / SYNC ZIMBO AXE` trong Visual Data, kiểm tra các mảng frame/nguồn của Cầm rìu, No-Axe, rìu bay/tiếp đất. Up Landing trống là đúng asset. Không bật Big Second-Attack trong Axe. Chỉ sau khi user xác nhận test mới gợi ý commit gameplay `feat(enemy): prepare Zimbo Axe visual states and sprite auto-sync`.

**[TIẾP THEO]** M06/2 phải đọc code main đã cập nhật rồi mới thêm logic riêng Zimbo Axe: trạng thái có/không rìu, ném đạn rìu va chạm Player mới damage (Q413), rìu rơi tồn tại theo Inspector (Q414), No-Axe First-Attack, tùy chọn tìm nhặt (Q403–Q404), vô tình chạm rìu vẫn nhặt, khi nhặt lùi và chờ, không tự tạo rìu mới sau despawn (Q416). Không sửa main qua connector và không tự tuyên bố M06 hoàn thành.


## M06/2 — ZIMBO AXE NÉM RÌU / NO-AXE / NHẶT LẠI (16/11/2026)

**[NGUỒN KIỂM TRA]** GitHub `main` hiện đã có commit `59e41f880c695993aafe5d685c34232778c33676` (`feat(enemy): prepare Zimbo Axe visual states and sprite auto-sync`) sau M06/1. Đọc `ZimboEnemyAttack.cs` (1206 dòng), `ZimboEnemyMovement.cs` (2004 dòng), `ZimboEnemyVisual.cs` (574 dòng), `ZimboEnemyVisualData.cs` (498 dòng), `ZimboEnemyHealth.cs`, `ZimboPlayerHealth.cs`. M06/1 đã cung cấp accessor No-Axe, Taking-Axe và Axe Projectile; giao diện Visual hiện chưa hỗ trợ đổi trạng thái ở runtime.

**[CODE ĐÃ BÀN GIAO NGUYÊN FILE TRONG CHAT — CHƯA TEST UNITY]** M06/2 gồm ba file: (1) mới `Assets/_Project/Scripts/Enemies/ZimboAxeProjectile.cs`, rìu là GameObject riêng SpriteRenderer + SphereCollider trigger, animation Flying→Falling→Landing→Landed, SphereCastNonAlloc phát hiện Player/vật cản khi bay, damage chỉ Player khi bay chạm, bỏ qua Zimbo khác, dò mặt đất khi rơi, chỉ chủ Zimbo Axe nhặt, tự mất sau `axeLandedLifetime`. (2) mới `Assets/_Project/Scripts/Enemies/ZimboAxeCombat.cs`, độc lập Generic Attack với cờ `startsWithAxe`, ném tại `throwReleaseFrame`, melee có/không rìu, tự đi nhặt theo toggle `autoRetrieveAxe` hoặc nhặt khi tới gần, bật chế độ nhặt không đánh, dùng Agent điều hướng + CharacterController.SimpleMove, nhặt xong Taking-Axe, lùi và chờ, rìu mất giữ No-Axe đến chết, Knockback ngắt đòn. (3) thay nguyên `Assets/_Project/Scripts/Enemies/ZimboEnemyVisual.cs`, giữ Camera Face/Idle/Walk/Death và Attack cũ cho Small/Big, thêm tham chiếu Axe Combat, No-Axe Idle/Walk/Death, khóa hướng animation Axe, không ghi Idle lên Attack, Tooltip Việt và OnValidate thay Min/Range trong Visual.

**[THAO TÁC UNITY]** Tạo mới hai file script, thay nguyên `ZimboEnemyVisual.cs`, đợi compile. Trên `PF_ZimboAxe` phải có `ZV_ZimboAxe` đã Auto Find đầy đủ M06/1, `ZimboEnemyMovement`, `ZimboEnemyVisual`, `ZimboEnemyHealth`, `CharacterController`, `NavMeshAgent`. Thêm `ZimboAxeCombat`, **disable hoặc gỡ `ZimboEnemyAttack` chung** trên prefab Axe (mới có auto-disable khi script khởi tạo nhưng nên vô hiệu hóa trong prefab). Chỉnh Throw Release Frame khớp animation 9 frame, Melee Damage Frame khớp animation 7 frame, collision layers gồm Player/tường/đất, No-Axe frames, trọng lực và tuổi thọ rìu. Khi thử nghiệm ghi log nếu cần. Chỉ commit gameplay sau khi người dùng xác nhận Play Mode; đề xuất `feat(enemy): implement Zimbo Axe throwing, retrieval and no-axe combat`. Không sửa main từ connector.

**[LƯU Ý CHƯA XÁC NHẬN]** Chưa có compile/Unity Play Mode/kiểm thử nhiều Axe đồng thời; cần xác nhận rìu không xuyên tường, không gây damage khi rơi/nằm, No-Axe animation, nhặt chủ động/tình cờ, lùi/chờ, rìu tự mất, Knockback/Death, Small/Big regression. Khi Movement bị Axe Combat tạm disable trong animation hoặc lúc chủ động nhặt/lùi, như thiết kế Generic Attack hiện hành, sẽ không nhận event noise/alert trong thời gian đó; có thể cải tiến để điều khiển trực tiếp không disable AI ở bước review tiếp nếu gameplay yêu cầu. Chưa có Save/Load vật thể rìu qua Chunk Unload; thuộc tích hợp World M09.


## M06/2 — BẢN TRIỂN KHAI KHÔNG SỬA CODE GỐC (16/11/2026)

**[ĐÃ GỬI CODE TRỰC TIẾP TRONG CHAT — CHƯA TEST UNITY]** Sau yêu cầu «tiếp», AI bàn giao một phương án M06/2 khác với gói ba file được ghi phía trên: chỉ tạo mới `Assets/_Project/Scripts/Enemies/ZimboAxeProjectile.cs` và `Assets/_Project/Scripts/Enemies/ZimboAxeCombat.cs`, không thay `ZimboEnemyVisual.cs` hay các file gameplay gốc từ commit `59e41f880c695993aafe5d685c34232778c33676`. Phương án mới dựa trên thực tế `ZimboEnemyVisual` chạy ở `DefaultExecutionOrder(200)`, còn `ZimboAxeCombat` ở 500, ghi đè Sprite Axe/No-Axe trong LateUpdate, nên cần tránh trộn với Visual đã sửa từ phương án cũ.

**[HÀNH VI CODE]** Projectile runtime dùng SphereCastNonAlloc khi bay, bỏ qua collider Zimbo; chỉ damage Player khi bay va chạm, sau đó rơi, phát Landing/Landed từ VisualData và tự biến mất theo thời gian Inspector. Axe Combat điều khiển Second-Attack ném ở frame đã chỉnh, First-Attack cầm rìu/No-Axe, chọn chủ động tìm nhặt hoặc vô tình nhặt gần rìu, ưu tiên tìm nhặt không đánh, phát Taking-Axe, dùng NavMeshAgent + CharacterController để lùi/chờ, không tái sinh rìu sau khi mất, ngắt đòn khi Knockback. Disable Generic Attack trên prefab Axe để tránh hai bộ combat chạy song song. Field chỉnh đều có Tooltip Việt, không thêm Min/Range. Các trị số là mặc định test, không phải cân bằng GDD.

**[CHƯA XÁC MINH]** Chưa có Unity compile/Play Mode thực tế, chưa chắc đã áp dụng ở máy user, chưa commit gameplay trên main. Cần test Asset auto-find 4 hướng, throw release, collider Player/tường/đất, No-Axe, lấy rìu tự động/tình cờ, lùi/chờ, despawn, Knockback/Death và hồi quy Small/Big. Nếu user đã áp dụng bản M06/2 ba file trước đó, không trộn hai phương án; code Unity local mới nhất của user được ưu tiên. Chưa có Save/Load rìu qua Chunk unload; phụ thuộc mốc World tích hợp sau.


## XÁC NHẬN NGƯỜI DÙNG + COMMIT MAIN M06/2 (16/11/2026)

**[NGƯỜI DÙNG XÁC NHẬN]** Sau bản bàn giao M06/2 chỉ gồm hai script mới và hướng dẫn test Unity, người dùng trả lời «xong rồi». Ghi nhận người dùng đã hoàn tất bước đang làm, không tự suy rộng thành toàn bộ QA đa trường hợp, build PC hay Save/Load qua Chunk unload đã được kiểm chứng.

**[ĐÃ XÁC MINH COMMIT GAMEPLAY TRÊN MAIN]** GitHub `main` HEAD lúc kiểm tra là `622e3649561ac990e2ea74d518984a3f0c977532`, thông điệp `feat(enemy): implement Zimbo Axe throwing, retrieval and no-axe combat`. Commit gồm hai script `Assets/_Project/Scripts/Enemies/ZimboAxeCombat.cs`, `Assets/_Project/Scripts/Enemies/ZimboAxeProjectile.cs` cùng meta, thay đổi `PF_ZimboAxe.prefab`, `SampleScene.unity`. **Không yêu cầu người dùng commit lại**. AI không trực tiếp sửa `main` trong cuộc trao đổi này.

**[TIẾN ĐỘ]** M06/2 đã được người dùng xác nhận hoàn tất và đã push gameplay. M06 tổng thể vẫn có hạng mục tích hợp trạng thái rìu với World/Chunk Save/Load và thử nghiệm hồi quy nhiều thực thể ở mốc World phù hợp, không nhận vơ đã hoàn thành mọi tiêu chí M06/M09. Theo lộ trình, giai đoạn kế tiếp chuẩn bị **M07 — Infinite World và Chunk Prefab**, bắt đầu thiết kế tọa độ Chunk, seed/lưới và cơ chế load/unload dựa trên M01 World identity/Save; chỉ viết code sau khi đọc các file/asset World hiện hành và đối chiếu GDD liên quan.


## M07/1 — BỘ QUẢN LÝ TỌA ĐỘ / STREAMING CHUNK ĐẦU TIÊN (16/11/2026)

**[ĐỐI CHIẾU NGUỒN]** Đọc trực tiếp GDD bản lớn qua GitHub blob SHA `a9934ad2642c42e1adb23e9745515c64145d267d`, nhất là §§118,120,183: World vô hạn ghép **Chunk prefab nguyên khối dựng thủ công**, seed dùng chọn/sắp xếp Chunk, load/unload theo Player, không procedural rải decor; chưa chốt kích thước/luật kề/thuật toán streaming. Roadmap M07 yêu cầu Editor chỉnh luật kề, NavMesh, collider, ID và Save. Nhánh `main` tại `622e3649561ac990e2ea74d518984a3f0c977532`. Đã đọc SaveSystem M01 (`IZimboWorldSaveParticipant`, `WorldSeed`, `WorldId`, `WorldLoaded`, Register/Unregister), Scene `SampleScene`, `Chunk.prefab` và `Packages/manifest.json`. Chunk thật có Tilemap XZ từ ô -8..7 ở cả X/Z, 16x16 ô CellSize 1; `SampleScene` đang có instance Chunk gốc và `ZimboNavigation` với `NavMeshSurface` trên hai layer `NavGround`, `NavObstacle`; `com.unity.ai.navigation` 2.0.16 đã có.

**[ĐÃ GỬI CODE NGUYÊN FILE TRỰC TIẾP TRONG CHAT — CHƯA AP DỤNG/COMPILE/TEST UNITY]** Tạo mới một file `Assets/_Project/Scripts/World/ZimboWorldChunkManager.cs`: thư viện prefab với ID ổn định/trọng số, tọa độ lưới XZ dựa World origin và offset góc Tilemap, mặc định kích thước 16x16/góc -8,-8, hash thuần số nguyên theo seed/toạ độ để chọn prefab, lưu lại ID cho tọa độ đã khám phá qua `IZimboWorldSaveParticipant` `core.world-chunks`, streaming theo Player có bán kính load/unload và budget số Chunk mỗi frame, reuse `NavMeshSurface` của Scene (BuildNavMesh lần đầu rồi UpdateNavMesh bất đồng bộ), Gizmos và Tooltip Việt, không dùng Min/Range. Thông số ban đầu là cấu hình test riêng M07/1, không phải số liệu cân bằng đã chốt GDD. Bản code chỉ lưu **bố cục và ID prefab**, chưa lưu thay đổi nội dung vật thể, Zimbo, loot, HouseCell; **chưa có hệ chọn prefab tôn trọng luật kề** cho nhiều mẫu, phải làm Editor/adjacency trước khi mở rộng thư viện. Không sửa `main` qua GitHub connector.

**[THAO TÁC BÀN GIAO]** Người dùng tạo file, thêm GameObject riêng `ZimboChunkWorld` trong Scene, gắn Manager, gán Player, gán `ZimboNavigation` NavMeshSurface, gán prefab `Assets/_Project/Prefabs/Chunks/Chunk.prefab` với ID ổn định, bỏ instance `Chunk` tĩnh đã đặt sẵn trong `SampleScene` để tránh chồng hình/collider. NavMeshSurface giữ Collect Objects=All, Use Geometry=Physics Colliders, Layer Mask=NavGround + NavObstacle. Test Chunk gần Player, qua ranh giới X/Z âm, load/unload, Build/Update NavMesh, Save/Load bố cục và các hệ đã có. **Chưa có xác nhận test Unity hoặc commit gameplay**; chỉ sau khi user xác nhận hoạt động mới đề nghị commit `feat(world): add seeded chunk coordinate grid and runtime streaming`.

**[BƯỚC TIẾP]** M07/2: editor trực quan cấu hình luật nối cạnh/adjacency giữa các Chunk prefab, lựa chọn có ràng buộc và lưu trạng thái riêng vật thể theo World/Chunk; cần tiếp tục đọc thực tế file Unity mới nhất trước khi sửa. Chưa đánh dấu M07 tổng thể hoàn thành.


## M07/1 — CAMERA FOLLOW PLAYER (17/11/2026)

**[YÊU CẦU]** Người dùng xác nhận M07/1 và yêu cầu Camera di chuyển theo Player khi mở rộng World. Đã kiểm tra `SampleScene.unity`: `Main Camera` dùng Camera Perspective FOV 20, góc nghiêng X 35°, vị trí `(0,11.2,-16)`; chưa có Cinemachine Brain hoặc script follow Camera trên Camera. Package Cinemachine có sẵn nhưng không cần tạo camera điều khiển song song. `ZimboPlayerMovement` và các script ngắm/visual dùng Camera.main, không nên sửa.

**[ĐÃ BÀN GIAO CODE TRỰC TIẾP TRONG CHAT — CHƯA TEST UNITY]** Tạo mới `Assets/_Project/Scripts/Player/ZimboCameraFollow.cs`, gắn lên `Main Camera`, không thay code Player/M07. Script giữ nguyên rotation/FOV, theo Player root bằng offset `(0,11.2,-16)` world-space, SmoothDamp tùy chỉnh, hỗ trợ snap khi Teleport/nhận mục tiêu, tùy chọn theo trục Y, tự tìm `ZimboPlayerMovement` nếu chưa gán, tooltip tiếng Việt cho mỗi Inspector field, OnValidate không dùng Range/Min. `DefaultExecutionOrder(10000)` để cập nhật sau `ZimboPlayerMovement` (900). Đây là thay đổi local cần người dùng áp dụng; chưa tự sửa `main`, chưa xác nhận compile/Play Mode. **Chỉ đề nghị commit gameplay sau khi user kiểm thử thành công** với tên `feat(camera): follow player smoothly across streamed world`.


## M07/1 — AUDIT SORTING 2.5D VÀ MATERIAL LIT (17/11/2026)

**[YÊU CẦU]** Người dùng muốn rìu ném Zimbo Axe dùng Default Sorting Layer/Order 0, không cộng Order làm sai che khuất trục Z của game 2.5D. Yêu cầu kiểm tra mọi chỗ ghi Sorting Order và Material trong Scene/prefab/source, sử dụng shader có phản ứng 3D Light.

**[ĐÃ ĐỌC THỰC TẾ]** main HEAD lúc audit: 9286e9e66e8c4abafaec15f790c421f0eb6a8f55. Đã đọc các file combat Axe, Projectile, Weapon, MuzzleFlash, PlayerDamageFeedback, ZimboAwarenessIndicator, ZimboGroundShockwave, các Editor Setup/Material Fix, các prefab Player/Enemies/Chunks/Combat/Impacts/Grass và SampleScene, Shader PlayerHitWhiteFlash, M_Pixel, M_Pixel_Emission và Particle Lit, GraphicsSettings. Tìm thấy Axe Combat đang cộng SortingOffset +1, Projectile chưa gán Material, đạn +5, muzzle +1/relative, Weapon ±1, Icon mặc định100/prefab1, flash overlay +1 dùng shader SRPDefaultUnlit, Big Shockwave tạo Sprites/Default hoặc URP/Unlit. Các editor sinh Zimbo/Grass/Impact vẫn gán Order cao và Shader Unlit. Chunk.prefab có Order 0/-1; Impact V3 phần lớn dùng Particle Lit và Order0. M_Pixel/M_Pixel_Emission dùng shader URP với ZWrite và AlphaClip, dùng lại làm material world Sprite.

**[ĐÃ GỬI CODE NGUYÊN FILE TRONG CHAT — CHƯA COMPILE/TEST]** Hai file mới: Assets/_Project/Shaders/ZimboPlayerHitWhiteFlashLit.shader (silhouette nháy trắng có main/additional URP lights), Assets/_Project/Editor/ZimboRenderConsistencyEditor.cs (menu Tools/Zimbo/Rendering/01 - Audit World Render và 02 - Apply Render Fixes). Editor tool đọc script hiện tại, preflight thay đúng chuỗi đã kiểm tra, backup C# trong Temp/ZimboRenderBackups, rồi sửa nguồn phát sinh SortingOrder cao/Unlit; quét prefab Assets/_Project/Prefabs và Scene mở, đặt World Renderer Default/0, giữ material 3D Lit có sẵn, chuyển Sprite/Tilemap Unlit sang M_Pixel, clone Particle/Mesh material sang Lit phù hợp với texture/color. Không động vào UI TMP/CanvasRenderers, gameplay logic hay GitHub main. Kết quả phụ thuộc việc chạy Apply trên Unity local sau khi tạo shader; chưa xác nhận chạy, vẫn cần Unity compile, QA lighting, occlusion, VFX, performance.

**[KIỂM THỬ]** Tạo đủ hai file, chờ Unity compile, chọn Audit, backup/commit local, chạy Apply, chờ recompile, Audit lại, test Axe projectile flying/landing với ánh sáng và vật cản, weapon/projectiles/muzzle, ?/! icons, Player white flash, Big shockwave, Grass/Impact Particle, Chunk, mặt đất và Player/Enemy. Lưu Scene và chỉ commit gameplay sau xác nhận. Các tool Legacy sinh prefab vẫn có thể tái dùng Material Unlit cũ khi tạo lại; cần audit lại sau khi re-run hoặc sửa generator sâu hơn. M07 tổng thể chưa hoàn thành.


## 17/11/2026 — UNITY RENDER AUDIT THỰC TẾ: PHÁT HIỆN RỦI RO AUTO APPLY

**[LOG UNITY NGƯỜI DÙNG GỬI]** Chạy menu 01 - Audit World Render trên Unity: tổng 87 renderer đã kiểm tra, 10 trường hợp Sorting sai, 14 trường hợp Material không hợp lệ, 0 renderer sửa (đúng vì Audit chỉ đọc). Các cảnh báo gồm Chunk/Ground/Base Sorting -1 với M_Pixel Lit; Grass/Soft_Grass_Dust Sorting -2 nhưng đã Particles/Lit; Zimbo Axe/Big/Small Visual Sorting0 với Sprite-Unlit-Default; FX_ZimboAwareness Sorting1, Sprite-Unlit-Default; Player/Visual/Weapon Sorting1, M_Pixel Lit; Player/shadow Sorting0, Sprite-Unlit-Default. Các prefab còn xuất hiện ở SampleScene nên log lặp lại đối tượng, không phải 14 loại material độc lập.

**[ĐÍNH CHÍNH AN TOÀN]** KHÔNG nên chạy 02 - Apply Render Fixes của bản tool đã gửi khi chưa sửa: công cụ chuyển mọi Sprite Unlit về cùng M_Pixel Lit (AlphaClip=1, ZWrite=1), làm FX icon ?/! có alpha fade và bóng Player có nguy cơ mất độ mờ mềm; cũng có thể ảnh hưởng lớp Sprite đang dựa vào transparency. Phải phân loại Sprite opaque/alpha cutout (thân Zimbo) và Sprite cần alpha blend (icon, bóng), tạo vật liệu URP Lit Transparent phù hợp riêng, kiểm tra khả năng occlusion; Particle Grass đã Lit nên chỉ chỉnh Sorting nếu có lý do. Bảo toàn Material FX và không tự chỉnh hàng loạt một cách mù quáng. Các source runtime như WeaponVisualDirection, ZimboAxeCombat, ZimboAxeProjectile, ZimboAwarenessIndicator vẫn cần sửa Sort/Material đúng từng chỗ; audit prefab một lần không đủ.

**[TRẠNG THÁI]** Đây là đánh giá dựa trên Unity log người dùng và code/tool đã đọc; chưa chạy Apply, không xác nhận visual test, không sửa main. Ưu tiên thay tool auto-apply bằng bản an toàn theo loại renderer trước khi dùng tiếp. 
## M07/1 — M_PIXEL_ALPHA LIT TRANSPARENT CHO SHADOW/ICON (17/11/2026)

**[YÊU CẦU]** User muốn một Material tương tự M_Pixel nhưng hỗ trợ alpha mềm để dùng cho shadow và sprite FX, và muốn code trực tiếp trong chat.

**[ĐÃ ĐỐI CHIẾU MÃ NGUỒN]** M_Pixel.mat gốc dùng Universal Render Pipeline/Lit, _Surface=0, _AlphaClip=1, _AlphaToMask=1, _ZWrite=1, queue=2450. Player.prefab shadow dùng SpriteRenderer.color alpha khoảng 0.196 và trước đó Material Sprite-Unlit-Default. Chỉ clone URP/Lit và đổi surface có thể không tôn trọng SpriteRenderer vertex color, nên lựa chọn shader riêng Sprite vertex alpha phù hợp.

**[ĐÃ GỬI CODE 2 FILE TRONG CHAT — CHƯA COMPILE/TEST]** Assets/_Project/Shaders/ZimboPixelLitAlpha.shader: shader URP UniversalForward Lit khuếch tán, lấy _MainTex gắn bởi SpriteRenderer và màu alpha của SpriteRenderer qua vertex COLOR; tính main/additional lights + SH ambient, Alpha Blend SrcAlpha OneMinusSrcAlpha, ZTest LEqual, ZWrite Off, Cull Off, queue Transparent, Sorting Order của renderer vẫn dùng Default/0. Có _Opacity và _AmbientStrength tùy chỉnh. Chú ý dòng #pragma multi_compile phải một dòng, user đã được cung cấp đoạn thay thế chính xác. Assets/_Project/Editor/ZimboPixelAlphaMaterialCreator.cs: menu Tools/Zimbo/Materials/Create M_Pixel_Alpha; tạo Assets/_Project/Art/Material/M_Pixel_Alpha.mat bằng shader này, lấy màu _BaseColor từ M_Pixel; không ghi đè Material có sẵn. Shader là diffuse Lit thực dụng, không phải bản sao toàn bộ PBR M_Pixel. Dùng cho Shadow/FX Alpha, không thay M_Pixel cho Sprite opaque và không dùng cho Particle/TMP. M_Pixel nguyên bản không thay.

**[THAO TÁC CẦN USER]** Tạo 2 file, sửa #pragma đúng một dòng, chờ compile, chạy menu Create M_Pixel_Alpha, gắn Material vào Player/shadow SpriteRenderer, chỉnh opacity bằng SpriteRenderer.color.a (shadow đang 0.196), Order 0. Có thể gắn cho FX_ZimboAwareness để fade. Với bóng trên nền cần nâng cao nhẹ theo Y tránh z-fighting; kiểm tra ánh sáng và soft alpha. Chưa áp dụng lên GitHub main và chưa test Unity.


## 17/11/2026 — LỖI CS0246/CS0103 THIẾU ZimboWorldTime TRONG UNITY

**[LOG USER]** `Assets/_Project/Editor/ZimboWorldManagerEditor.cs(133,9)` CS0246 và `(133,32)` CS0103: `ZimboWorldTime` không được tìm thấy. **[ĐỐI CHIẾU main]** GitHub main HEAD `9286e9e66e8c4abafaec15f790c421f0eb6a8f55` vẫn có `Assets/_Project/Scripts/World/ZimboWorldTime.cs`, khai báo `public class ZimboWorldTime : MonoBehaviour, IZimboWorldSaveParticipant`, public static `Instance`. File `ZimboWorldManagerEditor.cs` dòng 133 gọi `ZimboWorldTime.Instance` đúng; không có asmdef trong `Assets/_Project` gây chặn tham chiếu. Nghi ngờ file runtime local thiếu, bị đổi đuôi, bị xoá nhầm khi dọn Shader `.cs` trước đó, hoặc class local bị sửa; chưa được kiểm chứng trực tiếp trên local. **[HƯỚNG DẪN]** Kiểm tra `Assets/_Project/Scripts/World/ZimboWorldTime.cs`; nếu thiếu, khôi phục riêng script + meta từ origin/main bằng `git fetch origin main` và `git restore --source=origin/main -- <paths>` sau backup nếu có local changes; Assets Refresh/Clear Console. Không sửa Editor hoặc tạo class stub. Nếu file vẫn có mà không compile, cần xem nội dung và lỗi mới đầu tiên. Chưa sửa main.


## 17/11/2026 — CẢNH BÁO CS0414 SAU SỬA SORTING ORDER

**[UNITY LOG USER]** `ZimboAwarenessIndicator.cs(165,34)` báo field `sortingOrder` được gán nhưng không đọc; `ZimboAxeCombat.cs(182,34)` báo `projectileSortingOffset` được gán nhưng không đọc. Đây là warning CS0414, không phải lỗi compile, xuất hiện do `ZimboRenderConsistencyEditor` đã cố định sorting của icon/rìu về 0 mà chưa loại bỏ field serialize cũ. **[ĐÃ KIỂM TRA MAIN]** Main lưu hai field và nơi dùng cũ (`iconRenderer.sortingOrder = sortingOrder` và `bodyRenderer.sortingOrder + projectileSortingOffset`), nhưng code máy người dùng đã được script auto fix, nên không được chép đè nguyên file `main` lên Unity local. **[HƯỚNG DẪN]** Xóa cả Tooltip và field `sortingOrder`/`projectileSortingOffset` ở bản local, kể cả `[HideInInspector]` nếu có; giữ `iconRenderer.sortingLayerID=0`, `iconRenderer.sortingOrder=0` và `int sortingOrder=0` truyền vào `newProjectile.Initialize`, không sửa logic khác; kiểm tra compile và cảnh báo biến mất, sau đó QA rendering. Chưa chỉnh main.


## 17/11/2026 — ZIMBO AXE WALK KHI DỪNG LÙI SAU NHẶT RÌU

**[YÊU CẦU]** User báo Zimbo Axe nhặt rìu, lùi đến khoảng cách an toàn, đã dừng vị trí nhưng animation vẫn Walk.

**[KIỂM TRA THỰC TẾ]** GitHub main HEAD `9b4951ccab9f3245e2f59658f374e33f21753182`, file `Assets/_Project/Scripts/Enemies/ZimboAxeCombat.cs` 1509 lines (`[DefaultExecutionOrder(500)]`). Sau TakingAxe -> Retreating -> BeginWaiting, `LockMovement()` disable `ZimboEnemyMovement`. Trong `ZimboEnemyMovement.Update`, IsMoving chỉ reset đầu Update; khi component disable, giá trị IsMoving cũ có thể true. `ZimboEnemyVisual.LateUpdate` lại dùng `movement.IsMoving` để chọn Walk. `ZimboAxeCombat.LateUpdate` chỉ override sprite khi có rìu VÀ state Retreating, do điều kiện `if (hasAxe && state != AxeAction.Retreating) return;`, nên trạng thái Waiting không override Idle. `MoveAlongNavMesh` tính `customVelocity` từ agent.desiredVelocity trước SimpleMove nên có thể báo Walk khi kẹt vật cản.

**[GIẢI PHÁP ĐÃ CHỌN - CHƯA TEST UNITY]** Chỉ sửa full `ZimboAxeCombat.cs`: (1) `LateUpdate` khi hasAxe cho phép `Waiting` tiếp tục vào vẽ sprite thay vì return; ép isMoving=false ở state Waiting; (2) `MoveAlongNavMesh` sau `controller.SimpleMove(customVelocity)` gán `customVelocity = Flat(controller.velocity)` để hoạt ảnh đọc vận tốc thực; (3) `BeginWaiting` đảm bảo dừng controller và customVelocity zero. Không đụng các script AI chung, logic khoảng cách, attack/damage/projectile, Material Lit, sortingOrder=0, Inspector Tooltip. Sau khi user test thành công mới đề xuất tên commit `fix(enemy): sync Zimbo Axe idle animation after retreat`. Không sửa source main bằng connector.


## 17/11/2026 — M07/2 CHUNK ADJACENCY RULES, CHỜ UNITY TEST

**[NGƯỜI DÙNG]** Sau commit fix Walk/Idle Zimbo Axe 51dec45610096aae34c4d7aab7111f5e60c495fa trên main, user nói 'rồi tiếp'. Đọc roadmap: tiếp tục M07 Infinite World và quy tắc kề Chunk chỉnh Editor.

**[ĐỐI CHIẾU MAIN]** Assets/_Project/Scripts/World/ZimboWorldChunkManager.cs SHA blob 32e0a25066a2b024d5b61f48aa3fbaa7bd76271a, 1150 dòng. Giữ ID/weight, hash seed+coordinate, discoveredChunks SaveKey core.world-chunks version1, NavMeshSurface, streaming 16x16 XZ. Chunk.prefab root rotation identity.

**[GỬI FULL CODE 2 FILE TRONG CHAT — CHƯA TEST UNITY]** 1. Thay toàn bộ Assets/_Project/Scripts/World/ZimboWorldChunkManager.cs giữ M07/1 runtime/Save/NavMesh/Tooltip và bổ sung northEdge/eastEdge/southEdge/westEdge của ZimboChunkPrefabOption (mặc định open; mã trống cũng open). IsCompatibleWithDiscoveredNeighbors kiểm tra N/S E/W với mọi Chunk đã khám phá kể cả unload. SelectPrefabId chọn theo weight và coordinate hash trên candidates nối hợp lệ. Nếu không có mẫu phù hợp, ghi lỗi và không đặt Chunk sai; không tự thay prefab save ID cũ. ValidateRestoredConnections kiểm tra snapshot trước khi ApplyWorldState, giữ version 1 và SaveKey. API TryGetDiscoveredChunkId. 2. Tạo Assets/_Project/Editor/ZimboChunkAdjacencyEditor.cs: PropertyDrawer bố cục la bàn và CustomEditor nút Kiểm tra thư viện Chunk (ID, prefab, weight, rotation/scale, tương thích hai cạnh).

**[HẠN CHẾ CẦN NÓI RÕ]** Chọn theo hàng xóm đã khám phá nên có thể phụ thuộc thứ tự khám phá; Save giữ bố cục ổn định. Không có backtracking/WFC để luôn bảo đảm vô hạn không bị kẹt cấu hình; Editor chỉ kiểm tra từng cạnh tồn tại mate, không chứng minh phủ lưới khả thi hay kiểm tra physical seam. Nếu không có ứng viên hợp lệ, log error và để trống tọa độ thay vì sai cạnh. Nếu thay đổi edge codes của prefab sau khi đã tạo Save, snapshot có thể không load do validation, phải backup và giữ version edge contracts. M07 tổng thể chưa xong: còn object IDs/object persistence.

**[THAO TÁC ĐÃ GIAO]** Thay manager, tạo editor, Refresh, chọn ZimboChunkWorld > Chunk Prefabs, dùng open cho 4 cạnh Chunk cũ, thêm prefab variants có ID riêng và thống nhất kích thước root, bấm kiểm tra thư viện, test Play qua ranh giới âm/dương và Save/Load/unload/reload. Không commit gameplay đến khi user xác nhận. Nếu test xong có thể commit feat(world): enforce chunk edge adjacency during streaming.


## 17/11/2026 — ĐIỀU CHỈNH M07: CẦN CÓ PREFAB CHUNK/BUILDING THẬT TRƯỚC KHI TEST ADJACENCY

**[PHẢN HỒI USER]** User nói hiện chưa có các Chunk khác nhau, chưa có các công trình khác nhau. Công nhận M07/2 adjacency code đã giao nhưng trước khi test nhiều loại cần dựng asset content thực tế; không ép user test tính năng chưa có nguồn. Phân lại M07/2A nội dung Chunk/Building prefab, M07/2B luật kề, M07/3 ID/save state. Chưa viết code gameplay bổ sung.

**[ĐÃ KIỂM TRA MAIN]** Trong Assets/_Project/Prefabs/Chunks có duy nhất Chunk.prefab. Root Chunk có Ground/Base, Ground/Grass, Objects, kích thước 16x16 theo M07/1, đi cùng world layout. Có prefab object rời Barrel_blue_1, Bush_2_Green, nhiều cây. Asset PostApocalypse_AssetPack_v1.1.2 trong repo có Tiles/Buildings/Buildings_beige/dark/gray/white_TileSet.png, Roof_TileSet.png, Objects/Buildings/door, vents, entrance etc, Objects/Windows/window sprites. Chưa có prefab building hoàn chỉnh trong Prefabs/Buildings. Không phát sinh art mới là điều kiện kỹ thuật để test, có thể dựng bằng asset đang có.

**[HƯỚNG DẪN TIẾP THEO]** Giữ Chunk.prefab gốc/ID chunk_grass_01 không đổi để không phá Save cũ; duplicate thành Chunk_Grass_Forest.prefab và Chunk_Grass_Ruins.prefab. Dựng Forest bằng prefab cây/bụi dưới Objects, không chắn mép. Dựng PF_RuinSmall_01 trong Prefabs/Buildings bằng sprites/TileSet building/tường/mái/cửa từ asset và collider 3D trên NavObstacle, SpriteRenderer Lit Default/Order0, tôn trọng XZ/3D depth. Đặt trong Objects của Ruins, tránh vật thể chắn đường mép Chunk. Ba loại mặc định bốn mã cạnh open để test seam; đặt ID/weight riêng trong Chunk Manager sau khi nội dung xong. Không làm tương tác/phá hủy giả/placeholder, M08 bổ sung lifecycle thực. Bảo toàn Save ID cũ, chỉ commit sau khi user nghiệm thu.


## 24/11/2026 — KHẮC PHỤC COMMIT NHẬT KÝ AI SAI NHÁNH `main` VÀ XÁC NHẬN CODE CORE-01

**[NGƯỜI DÙNG YÊU CẦU]** Xóa các commit nhật ký AI bị đưa nhầm vào `main`, **giữ nguyên các commit code của người dùng**, rồi cập nhật lại tài liệu trên `ai-context`.

**[ĐÃ ĐỐI CHIẾU LỊCH SỬ GIT]**
- Commit code CORE-01 của người dùng: `c49b14552dc9ed467a006cf1aea23d1f69bd2a0e`, thông điệp `feat(world): add seed-based chunk navigation and preserve Zimbo AI states across unload`; parent là `92fc1b2a55a749cf5e0fc72c359d844a40470e86`.
- Các commit do AI ghi nhầm vào `main`: `5750312520cc8f59719cec5e1135fc3270b68e04`, `accdd0659566a22473bb6e577a0803e8904c66c3`, `26bbefd77071a151190c5d07fa4b61a8e578bd48`, `8fcdfcc4d3dea2d3c88de3e3d13b1956289822ca`.
- Merge `a42a9769f936b10aca4479ad98976b3fb0c7921a` nhập nhánh nhật ký vào nhánh chứa commit code `c49b145`. Phép so sánh `c49b145...8fcdfcc` chỉ thay đổi duy nhất `Docs/ChatLogs/2026-11-23-core01-chunk-dormancy.md`; không có thay đổi source, prefab hay asset Unity mới được đưa vào bởi các commit AI.

**[ĐÃ THỰC HIỆN VÀ XÁC MINH]**
- Sau khi kiểm tra đúng HEAD trước khi sửa, đã cập nhật ref `main` bằng **force-with-lease có `expected_sha`** từ `8fcdfcc4d3dea2d3c88de3e3d13b1956289822ca` về chính `c49b14552dc9ed467a006cf1aea23d1f69bd2a0e`.
- Đọc lại GitHub xác minh HEAD `main` **đúng `c49b145`**; SHA commit code của người dùng được bảo toàn **nguyên vẹn**, không phải commit tái tạo.
- Các commit nhật ký AI và merge chỉ mang file AI không còn thuộc lịch sử nhánh `main`. File nhật ký riêng AI không còn trên HEAD `main`. Điều này **không đồng nghĩa xóa vĩnh viễn đối tượng Git ở mọi ref/reflog**.
- Không ghi đè, xóa hoặc thay đổi mã nguồn Unity; không chỉnh GDD hay luật gameplay.

**[NGUỒN VÀ NHÁNH ĐÚNG — QUY TẮC ĐÃ CÓ TỪ TRƯỚC]** Tuân thủ `AI_PROJECT_WORKING_RULES.md` §§10A–10E:
- `main` chỉ chứa dự án Unity thật; **cấm tài liệu/nội dung AI nội bộ**.
- `ai-context` là nguồn chính thức của GDD, quy tắc, hồ sơ dự án, tiến độ và bàn giao.
- `feature/ai-project-memory/AI-Memory/` là nơi ghi sự kiện từng tin nhắn, mỗi tin nhắn commit riêng theo nguồn có thật; không trộn nhật ký thô vào `ai-context`.
- Không tự ghi mã Unity lên `main` nếu không có quyền cụ thể; mọi commit code gameplay do người dùng quản lý. Đoạn này là **sự kiện khắc phục đã thực hiện**, không sửa hay thay thế các điều khoản của file quy tắc.

**[TÌNH TRẠNG CORE-01]** Commit `c49b145` chứa Navigation Baker, dữ liệu điều hướng Chunk theo Seed, `ZimboWorldNavigation`, `ZimboEnemyChunkDormancy`, cập nhật `ZimboAxeCombat`, các prefab và Scene liên quan. Đã xác minh có trong Git; **không tuyên bố đã chạy lại Unity Play Mode hoặc kiểm thử hồi quy trong lượt khắc phục Git này**.

**[LƯU Ý MÁY LOCAL]** Vì remote `main` đã được chỉnh lịch sử theo yêu cầu, máy local từng pull merge `a42a976` hoặc các commit nhật ký cần `git fetch origin` và kiểm tra `git status`/lịch sử trước khi đồng bộ. Không dùng `git pull` thông thường một cách mù quáng và không dùng `git reset --hard` khi còn thay đổi local chưa sao lưu.


## 24/11/2026 — CHUYỂN HƯỚNG SANG ONLINE, DÙNG UNITY NETCODE FOR GAMEOBJECTS

**Nguồn:** Người dùng xác nhận “làm online. bây giờ bắt đầu làm tiếp đi. nhớ code để làm online”, bổ sung “dùng notcode” (= Netcode for GameObjects trong ngữ cảnh). **Quyết định mới này thay thế giả định Q110 V1 chỉ Single-player**; các quyết định gameplay còn lại trong GDD vẫn giữ trừ phần xung đột khi nhiều người chơi cùng một World.

**Kiến trúc phải tuân thủ:** Dedicated Authoritative Game Server; Unity Client chỉ gửi Input/Intent và hiển thị. Server duyệt chuyển động, vật lý/tương tác, AI/Combat Zimbo, HP, Inventory/Loot, XP/Level, Spawn, World time/Chunk và persistent state. NGO 2.x + Unity Transport trên Unity 6000.0.x. Tránh Host/Player-authoritative làm mô hình sản phẩm. Authentication, database backend, persistence và server deployment sẽ là các giai đoạn cần làm; không khẳng định đã có.

**Việc đang làm:** Bắt đầu đường chạy online tối thiểu bằng scene/prefab riêng để thử kết nối Dedicated Server và Client, Server tạo NetworkObject Player, Client gửi move input, Server xác minh và broadcast vị trí. Sau khi Unity thử được mới mở rộng vào gameplay hiện hữu. Nền CORE-02 Entity Registry trước đây chỉ là định danh, không thay thế thẩm quyền Server hoặc transport.

**An toàn nhánh:** `main` chỉ cho code Unity người dùng kiểm thử/cho phép commit; `ai-context` dùng cho GDD/Context/Roadmap; mỗi tin nhắn được lưu trên `feature/ai-project-memory` theo quy tắc.


## 24/11/2026 — ONLINE-00 ĐÃ ĐƯỢC NGƯỜI DÙNG XÁC NHẬN CHẠY ỔN, CHUYỂN ONLINE-01

**[XÁC NHẬN NGƯỜI DÙNG]** Sau khi nhận hướng dẫn sửa lỗi Inspector Unity và cảnh báo hàng đợi Unity Transport, người dùng báo: “oke nó hoạt động ổn không lỗi gì xuất hiện ở console”. Đánh dấu **ONLINE-00 hoạt động ổn theo thử nghiệm của người dùng**, không tự khẳng định đã chạy test tự động, nhiều máy/mạng thật, kiểm thử tải hoặc bảo mật công khai.

**[GIT/WORKFLOW]** Mã nguồn `ZimboNetcodeBootstrap.cs`, `ZimboOnlinePlayerMotor.cs` và Scene test được gửi trong chat và chạy ở máy người dùng; **chưa có bằng chứng đã commit code lên `main`**. Đề xuất commit `feat(network): establish NGO dedicated server and authoritative player movement test`, người dùng tự commit sau khi xác nhận. AI không tự commit Unity.

**[BƯỚC TIẾP]** ONLINE-01: tích hợp chính prefab Player Zimbo.exe (sử dụng bản sao để kiểm thử, không làm hỏng Player/World Scene hiện tại) vào NGO bằng `NetworkObject` + bridge RPC. Client gửi vector hướng di chuyển/hướng ngắm; Server giới hạn input và áp dụng vào `ZimboPlayerMovement` hiện có để CharacterController, tốc độ/WD, animation chạy trên Server; Client hiển thị position/aim và camera local. Combat/HP/Inventory chưa được coi là server-authoritative trong bước đầu; không dùng test scene hoặc prefab có `ZimboPlayerHealth` trùng SaveKey để giả định multiplayer đã xong.

**[BẢO TOÀN GDD ONLINE]** Dedicated authoritative server, NGO 2.x + Unity Transport; client không tự gửi damage, HP, vật phẩm, XP. Mọi cơ chế multiplayer còn lại theo các milestone ONLINE-02 đến ONLINE-05.


## 24/11/2026 — ONLINE-01 PLAYER THẬT ĐÃ HOẠT ĐỘNG Ở LOCAL; TIẾP TỤC TRANG BỊ QUA SERVER

**[XÁC NHẬN NGƯỜI DÙNG]** Sau khi thực hiện ONLINE-01 thay Player kiểm thử bằng Player sprite thật (`ZimboOnlinePlayerBridge` và bản cập nhật `ZimboPlayerMovement`), người dùng xác nhận “oke nó hoạt động đó nhưng cần làm tiếp các code thay thế code cũ. bạn cứ hướng dẫn đi”. Đây là xác nhận chức năng cơ bản hoạt động trên máy, **không** phải xác nhận đã thực hiện kiểm thử bảo mật, tải, lag hoặc combat networked.

**[ĐỐI CHIẾU REPO]** `main` hiện có commit `3929c5f91898e8f2b2ddf8ff512b97be4ef8303e` chứa ONLINE-00: `ZimboNetcodeBootstrap.cs`, `ZimboOnlinePlayerMotor.cs`, NetworkPlayer test prefab, scene, Unity Transport/NGO. Chưa có commit chứa `ZimboOnlinePlayerBridge` hoặc code `ZimboPlayerMovement` ONLINE-01. **Code ONLINE-01 mới nhất đang nằm trên máy người dùng**, phải ưu tiên, không áp đè file từ GitHub.

**[HẠNG MỤC ĐANG TRIỂN KHAI]** ONLINE-01/2: thay `PlayerEquipmentVisual.cs` với API cũ không đổi và gắn `ZimboOnlineEquipmentBridge.cs` vào prefab Online Player; client owner chỉ gửi yêu cầu Equip/Unequip/Toggle/Slot, Server xác thực connection/slot, cập nhật một `NetworkVariable<int>` biểu diễn slot+trạng thái, đồng bộ visual/WD/Animator của mọi client. Không đổi `WeaponVisualDirection.cs` trên `main` trong bước này. Bộ hotkey 1–4 của `PlayerEquipmentVisual` là công cụ thử nghiệm hiện hành, **không phải thiết kế Hotbar 4 ô cuối cùng** theo GDD Q364–Q365. Khi làm Inventory cần chuyển hệ này sang item+hotbar server-authoritative.

**[GIỚI HẠN NGHIỆM THU]** Bắn, damage, HP, tiền, inventory, save theo nhiều Player chưa Server-authoritative; giữ vô hiệu hóa `ZimboWeaponCombat`, `ZimboPlayerHealth`, `ZimboPlayerNoiseEmitter` trong prefab online kiểm thử đến khi tích hợp an toàn. Không commit code Unity hộ người dùng.


## 24/11/2026 — ONLINE-01/2 SERVER-AUTHORITATIVE EQUIPMENT ĐÃ HOẠT ĐỘNG (LOCAL)

**[NGƯỜI DÙNG XÁC NHẬN]** Sau khi nhận bản thay toàn bộ `PlayerEquipmentVisual.cs` và file mới `ZimboOnlineEquipmentBridge.cs` và hướng dẫn prefab, người dùng báo “rồi hoạt động tốt”. Đây là xác nhận **trang bị vũ khí qua Server** chạy đúng ở local; chưa phải Combat, HP hoặc Persistence online được nghiệm thu.

**[BASELINE GIT]** `main` tại thời điểm tiếp tục là `3929c5f91898e8f2b2ddf8ff512b97be4ef8303e` (`feat(network): establish NGO dedicated server and authoritative player movement test`); source ONLINE-01/1 và ONLINE-01/2 mới nhất ở máy người dùng, **không được ghi đè bằng file cũ từ main**. Sau khi kiểm thử thành công, người dùng tự commit chung toàn bộ thay đổi ONLINE-01 với message đề xuất `feat(network): integrate server-authoritative player movement and equipment synchronization`.

**[VIỆC TIẾP THEO]** ONLINE-03/1 — chuyển Weapon Combat sang Server-authoritative, dùng NGO trên prefab Player Online, giữ Offline Combat cũ nguyên trạng. Client gửi chỉ input bắn/nạp; Server xác minh ownership, equipped weapon, đạn, fire rate, reload, hit/damage, recoil. Broadcast animation/VFX cho Client. Hiện `ZimboProjectile` phiên bản cũ chạy SphereCast/damage; chỉ instantiate nó bên **Server**, Client tuyệt đối không chạy collision/damage của script đó. Các projectile cosmetic nếu thêm phải hoàn toàn không gây damage. Không đánh dấu Online combat hoàn chỉnh trước khi tích hợp Bat shockwave, impacts/grass VFX và Enemy/World authoritative qua mạng; player health per-player/Save chưa giải quyết.

**[AN TOÀN NHÁNH]** `main`: user commit Unity code sau test; `ai-context`: lưu bối cảnh; `feature/ai-project-memory`: nhật ký hội thoại, không gửi vào main.


## 24/11/2026 — ONLINE-03/1 SERVER-AUTHORITATIVE WEAPON COMBAT ĐÃ ĐƯỢC NGƯỜI DÙNG XÁC NHẬN

**[NGƯỜI DÙNG XÁC NHẬN]** Người dùng thông báo nguyên văn: “**ONLINE-03/1 — Chuyển chiến đấu sang Server**. đã hoạt động đúng”. Đánh dấu **ONLINE-03/1 [ĐÃ TEST UNITY LOCAL THEO NGƯỜI DÙNG]**: chuyển logic chiến đấu vũ khí sang Server bằng Netcode for GameObjects đã hoạt động đúng trong phạm vi người dùng kiểm tra. Không suy diễn đã hoàn tất tất cả HP, chống gian lận, AI/World multiplayer, Bat shockwave, impact/grass VFX trên mạng hoặc kiểm thử tải/lag/reconnect.

**[MỐC CHECKPOINT]** Đề xuất người dùng tự commit gameplay trên `main` với thông điệp `feat(network): implement server-authoritative weapon combat` sau khi xác minh các file của phiên này. AI không commit code/asset lên `main`. Tại thời điểm ghi hồ sơ **chưa có xác nhận người dùng đã commit riêng ONLINE-03/1**.

**[TIẾP THEO]** Tiếp tục ONLINE-03/2 — HP và damage nhiều Player dưới thẩm quyền Server: mỗi Player có HP riêng và lifecycle spawn/despawn an toàn; chỉ Server được phép ghi HP/áp sát thương và xử lý death; Owner và observers nhận trạng thái HP/VFX phù hợp, không tạo hai health component hoặc SaveKey dùng chung. Phải đọc bản mới nhất tại Unity local của `ZimboOnlineWeaponCombat.cs`, `ZimboOnlinePlayerBridge.cs`, `ZimboPlayerHealth.cs` và dependencies trước khi thay mã, bởi các file online mới có thể chưa có trên `main`. Chỉ đánh dấu ONLINE-03/2 hoàn thành sau khi user kiểm thử. Nhánh `ai-context` chỉ dùng để cập nhật hồ sơ; không cập nhật GDD vì không có quyết định thiết kế mới.


## 24/11/2026 — ONLINE-03/1 ĐÃ COMMIT VÀ ONLINE-03/2 ĐÃ GỬI LỚP ĐỒNG BỘ HP

**[ĐÃ XÁC MINH COMMIT GAMEPLAY]** GitHub `main` đã có commit `1251d5faa9a50f7af472c1132c39457a776b02b8`, message `feat(network): implement server-authoritative weapon combat`. Commit gồm `Assets/_Project/Scripts/Network/ZimboOnlineWeaponCombat.cs`, `ZimboOnlineCosmeticProjectile.cs`, hai tệp meta và `Assets/_Project/Prefabs/ZimboOnlinePlayer.prefab`. Người dùng đã xác nhận ONLINE-03/1 chạy đúng; không cần nhắc commit lại.

**[ĐÃ ĐỐI CHIẾU SOURCE]** Đọc các file thực tế mới nhất trên `main`: `ZimboOnlineWeaponCombat.cs`, `ZimboOnlinePlayerBridge.cs`, `ZimboOnlineEquipmentBridge.cs`, `ZimboPlayerMovement.cs`, `ZimboPlayerHealth.cs`, `ZimboPlayerDamageFeedback.cs`, `ZimboEnemyAttack.cs`, `ZimboAxeCombat.cs` và prefab `ZimboOnlinePlayer.prefab`. Trên prefab Online hiện có `ZimboPlayerHealth` disabled; `ZimboPlayerDamageFeedback` enabled; hệ Combat Online mới nằm ở `Assets/_Project/Scripts/Network/`. Enemy Attack/Axe vẫn gọi `ZimboPlayerHealth.TakeDamage` nên cần giữ API legacy cho Server.

**[ĐÃ GỬI CODE — CHƯA TEST UNITY]** ONLINE-03/2 bắt đầu bằng **một file mới**, `Assets/_Project/Scripts/Network/ZimboOnlinePlayerHealth.cs`, đã gửi nguyên file trong chat: `NetworkBehaviour` dùng `NetworkVariable<HealthState>` cho HP/MaxHP/dead riêng từng `NetworkObject`; Server khởi tạo và sử dụng `ZimboPlayerHealth` disabled làm nguồn tính damage/Heal/MaxHP/Death, chặn Combat Online khi chết; Client nhận snapshot, áp vào HP legacy để tận dụng UI/death/white-flash events; HUD chủ sở hữu dùng TMP và Image, Server-only ContextMenu test. Không bật HP legacy trên Online prefab vì `SaveKey` chung; không cho Client gửi RPC tự sửa HP.

**[CẦN TEST VÀ HẠN CHẾ]** Mốc ONLINE-03/2 chưa được người dùng xác nhận. Phải thêm component vào prefab, gán HUD, kiểm thử Server Editor + hai Client để chắc mỗi Player có HP riêng, damage/heal/death và chặn combat, reconnect/late join trong phạm vi test. Tác động knockback của ZimboPlayerDamageFeedback trên Client bị CharacterController disabled; Knockback cần Server tính khi tích hợp AI/attack. AI Zimbo/Spawner trên Server, WorldTime, persistent Player HP, xác thực người chơi và production anti-cheat chưa hoàn thiện. Không tự đồng nhất việc gửi file này với toàn ONLINE-03 hay ONLINE-02 hoàn tất. Không sửa source trên `main` từ connector.


## 24/11/2026 — ĐỔI ONLINE HP HUD SANG SLIDER, BỎ THAM CHIẾU UI TRONG PLAYER

**[YÊU CẦU MỚI]** Thanh máu trong Scene của người dùng dùng **Unity UI Slider**, không phải Image Fill. `ZimboOnlinePlayerHealth` thuộc Network Player Prefab, không thể kéo trực tiếp Canvas Scene vào field Prefab asset. Mỗi Client hiển thị HP riêng của Player có `IsOwner` từ HUD Scene; không dựng Canvas riêng trên mỗi Player.

**[ĐÃ GỬI NGUYÊN FILE — CHƯA TEST UNITY]** Thay toàn bộ `Assets/_Project/Scripts/Network/ZimboOnlinePlayerHealth.cs` và `Assets/_Project/Scripts/Network/ZimboOnlineHealthHUD.cs` trực tiếp trong chat. `ZimboOnlinePlayerHealth` đã bỏ toàn bộ `Owner Hud Root`, `Health Text`, `Health Fill`, UI imports, các hàm trực tiếp cập nhật Canvas; chỉ giữ tham chiếu HP legacy, Online Combat và log, `NetworkVariable<HealthState>`, API Server damage/heal/maxHP/reset, phản hồi damage trên Client. `ZimboOnlineHealthHUD` gắn Canvas Scene, chỉ còn 3 setting `Slider healthSlider`, `TMP_Text healthText` (tùy chọn) và `searchInterval`; tìm `ZimboOnlinePlayerHealth` sở hữu qua IsClient/IsOwner, cập nhật Slider min/max/value bằng SetValueWithoutNotify, hiển thị số HP nếu có TMP, tự hủy đăng ký khi despawn/disconnect. Không có Hud Content Root hoặc Image Fill trong hai file mới.

**[HƯỚNG DẪN GẮN]** Giữ Canvas/Slider UI hiện hành trong Hierarchy, gắn `ZimboOnlineHealthHUD` vào Canvas hoặc GameObject UI đang luôn active và gán Slider/TMP. Trên `ZimboOnlinePlayer.prefab`, gắn `ZimboOnlinePlayerHealth` và kéo các component HP legacy/Online Combat cùng prefab, giữ HP legacy disabled; không gán tham chiếu UI scene trên prefab. Nếu script HUD cũ Offline cũng điều khiển cùng Slider, tạm disable bản đó trong Scene Online. Chưa có xác nhận compile/test, không đánh dấu ONLINE-03/2 hoàn thành. Không sửa code trên main.


## 24/11/2026 — ONLINE-03/2 HP & SLIDER HUD ĐÃ ĐƯỢC NGƯỜI DÙNG XÁC NHẬN

**[NGƯỜI DÙNG TEST UNITY]** Người dùng xác nhận sau khi thay toàn bộ `ZimboOnlinePlayerHealth.cs` và `ZimboOnlineHealthHUD.cs` theo Slider: “oke hoạt động tốt”. Đánh dấu **[ĐÃ TEST UNITY LOCAL THEO NGƯỜI DÙNG]** cho hệ đồng bộ HP độc lập từng Player với HUD Slider theo Owner. Không tự suy diễn đã test tải, lưu hồ sơ server, AI multiplayer, knockout/knockback, chết/hồi sinh nhiều Player hoặc các điều kiện reconnect nếu người dùng chưa nêu chi tiết.

**[CHECKPOINT GAMEPLAY]** Hai script online HP/HUD hiện chỉ có bản nguồn được gửi trong chat/local, chưa được xác minh có trên `main`. Nhắc người dùng tự commit sau kiểm thử: `feat(network): synchronize player health and owner HUD`. Mốc gameplay commit thực tế chỉ được xem là hoàn tất trên GitHub khi xác minh commit.

**[RÀ SOÁT PHỤ THUỘC TIẾP THEO]** `main` ở mốc đọc tiếp vẫn thấy commit mới nhất `1251d5faa9a50f7af472c1132c39457a776b02b8`; đã đọc `ZimboPlayerDamageFeedback.cs`, `ZimboEnemyMovement.cs`, `ZimboEnemyAttack.cs`, `ZimboAxeProjectile.cs`, `ZimboOnlinePlayerBridge.cs`. DamageFeedback cũ đã đăng ký `ZimboPlayerHealth.DamageTaken` và di chuyển bằng `CharacterController.Move`; PlayerBridge disable CharacterController trên Client và chỉ Server ghi vị trí. EnemyAttack/Axe gọi `ZimboPlayerHealth.TakeDamage` trực tiếp nên phải giữ API/giữ server authority. Đặc biệt EnemyMovement hiện tìm `FindFirstObjectByType<ZimboPlayerMovement>()`, không phải chọn Player phù hợp từ nhiều người, do đó chưa đạt AI multiplayer.

**[VIỆC TIẾP THEO]** ONLINE-03/3 tích hợp Enemy→Player damage/knockback dưới thẩm quyền Server; trước khi coi hoàn chỉnh cần triển khai nền ONLINE-02 World/AI với Zimbo NetworkObject/snapshot/server-only AI, target-selection nhiều Player và world streaming ổn định. Không tạo hai hệ knockback song song trên Server và không gửi phiên bản rút gọn phá mất chức năng Enemy/Player cũ. Chưa code/test phần AI network này; chờ đọc code Unity local mới nhất sau checkpoint.


## 24/11/2026 — ONLINE-02/1 BRIDGE NGO ZIMBO SERVER VÀ ĐỒNG BỘ SPRITE CHƯA TEST

**[ĐÃ XÁC MINH CODE TRÊN MAIN]** Commit `3f913841fe93957e9058d18f2ea87bd7bd12ec7e` (`feat(network): synchronize player health and owner HUD`) đã tồn tại trên GitHub, bao gồm `Assets/_Project/Scripts/Network/ZimboOnlinePlayerHealth.cs`, `ZimboOnlineHealthHUD.cs`. Không yêu cầu người dùng commit lại mốc này. Đã đối chiếu `ZimboEnemyMovement.cs` (2.004 dòng), `ZimboEnemyVisual.cs`, `ZimboEnemyVisualData.cs`, `ZimboEnemyHealth.cs`, `ZimboEnemyAttack.cs`, `ZimboAxeCombat.cs`, `ZimboAxeProjectile.cs`, `ZimboAwarenessIndicator.cs`, `ZimboEnemyChunkDormancy.cs`, và các file Player/Network.

**[ĐÃ GỬI CODE NGUYÊN FILE — CHƯA TEST UNITY]** Tạo `Assets/_Project/Scripts/Network/ZimboOnlineEnemyBridge.cs`. Đây là bước nền ONLINE-02/1: `NetworkBehaviour` trên prefab Zimbo Online riêng, Require `NetworkObject` và NGO `NetworkTransform`; Server giữ AI/Combat/HP/NavMesh/CharacterController cũ, Client vô hiệu hóa các script gameplay và chỉ nhận vị trí qua NetworkTransform; Sprite Animation đồng bộ dưới dạng `NetworkVariable<int>` với bảng frame xác định từ 8 hướng/bộ sprite trong `ZimboEnemyVisualData` (không dùng GetInstanceID), tối đa 20 lần kiểm tra/giây, chỉ gửi khi thay đổi. Không cập nhật `ZimboEnemyMovement` 2.004 dòng, không cài hệ AI thay thế, không ghi gameplay trên main.

**[HƯỚNG DẪN GẮN/TEST]** Duplicate prefab Small thành bản Online độc lập; thêm `NetworkObject`, `NetworkTransform`, `ZimboOnlineEnemyBridge`; đăng ký Netcode prefabs nếu sẽ spawn runtime; dùng Server-spawn hoặc in-scene NetworkObject được NGO quản lý, tuyệt đối không Instantiate Zimbo trên Client rồi tự chạy AI; cấu hình NavMesh/collider Server; kiểm tra hai Client nhận cùng vị trí/Sprite, Client không tự chạy AI/Combat, World Offline giữ nguyên.

**[CHƯA XONG/PHỤ THUỘC]** `ZimboEnemyMovement.FindPlayerIfNeeded` vẫn `FindFirstObjectByType<ZimboPlayerMovement>()`, nên chưa tìm đúng mục tiêu nhiều Player; cần sửa toàn bộ file gốc khi đến bước target selection và gửi nguyên file. Chưa đồng bộ !/? awareness icon, projectile rìu, sóng Big, FX riêng hoặc Chunk Dormancy Server-only, chưa tích hợp spawn động/despawn theo Save/World chunk trên NGO. `ZimboEnemyHealth` trên Server vẫn tự Destroy(gameObject) sau chuỗi chết; phải kiểm thử NGO despawn. ONLINE-02/1 chưa nghiệm thu, không nâng trạng thái từ [ĐÃ GỬI CODE] sang [ĐÃ TEST UNITY] trước phản hồi người dùng.


## 24/11/2026 — BẢN SỬA CHỜ TEST: ZIMBO ONLINE DEATH/DESPAWN VÀ PLAYER RECONNECT

**[BÁO LỖI NGƯỜI DÙNG]** Client bắn Zimbo: Server thấy animation chết + Blink/Scale + biến mất, Client thấy Zimbo quay lại Idle, không Blink/Scale và đối tượng tồn tại để đi xuyên qua. Player trên Client có lúc bị vô hiệu hóa khác Server; Client thoát/kết nối lại xuất hiện Player thứ hai trong khi Player cũ còn ở trạng thái tắt.

**[ĐỐI CHIẾU SOURCE MAIN]** `ZimboEnemyHealth.cs` có hai lệnh `Destroy(gameObject)` trong DeathSequence cuối; `ZimboOnlineEnemyBridge.cs` được gửi chat trước đó chỉ đồng bộ SpriteIndex, không có trạng thái chết/phasing Blink/Scale. `ZimboOnlinePlayerBridge.OnNetworkDespawn()` đang bật lại CharacterController trên Client. `NetworkObject` của `ZimboOnlinePlayer.prefab` đã đặt `DontDestroyWithOwner: 0` và `NetworkManager` Scene test bật EnableSceneManagement, PlayerPrefab tự spawn; chưa xác định riêng được nguyên nhân root của Client Player ghost nếu có Player được đặt thủ công trong scene. Unity NGO docs đề xuất đối tượng phá hủy nên là dynamically spawned NetworkPrefab, không in-scene placed.

**[ĐÃ GỬI 4 FULL FILE TRONG CHAT — CHƯA TEST UNITY]** (1) Thay `Assets/_Project/Scripts/Enemies/ZimboEnemyHealth.cs`: giữ API/Inspector HP/Knockback/Death, thêm read-only fade settings + `DisappearanceStarted`, dùng `NetworkObject.Despawn(true)` khi Server kết thúc death sequence, Offline vẫn `Destroy`; damage khi NetworkObject đang spawn chỉ Server xử lý. (2) Thay `Assets/_Project/Scripts/Network/ZimboOnlineEnemyBridge.cs`: NetworkVariable sprite/dead và fade start time + settings để Client không trở lại Idle và tự tái hiện Blink/Scale theo ServerTime; Server giữ AI/Combat, Client disable các phần gameplay. (3) Thay `Assets/_Project/Scripts/Network/ZimboOnlinePlayerBridge.cs`: giữ Input/movement/aim, bỏ bật CharacterController Client ở OnNetworkDespawn, cleanup dự phòng GameObject runtime không còn spawned sau một frame (không tác động in-scene). (4) Tạo `Assets/_Project/Scripts/Network/ZimboOnlineEnemyTestSpawner.cs`: chỉ Server tạo 1 Enemy động khi OnServerStarted bằng NetworkObject.Spawn sau khi NavMesh.SamplePosition hợp lệ, không client-instantiation.

**[THAO TÁC BẮT BUỘC TRƯỚC TEST]** Xóa instance `PF_ZimboSmall_Online` đặt trực tiếp trong Hierarchy Scene nhưng GIỮ prefab asset Project; đặt spawner non-networked trong Scene, gán prefab và điểm spawn gần NavMesh, giữ NetworkPrefabsList registration; xác nhận Player không bị đặt thủ công vào Scene nếu NetworkManager đã tự spawn Player; rebuild Server và Client cùng phiên bản mã. Kiểm tra damage→Death/Blink/Scale→despawn trên Server và hai Client, reconnect nhiều lần, Client Player HUD/HP đúng và không còn ghost; nếu HP 0 thì phải phân biệt với việc chết hợp lệ. Không tự khẳng định sửa hết trước test.

**[TRẠNG THÁI]** ĐÃ GỬI CODE/CHƯA COMPILE VÀ TEST UNITY. Không có quyền tự commit gameplay `main`; khi user xác nhận test mới đề xuất commit. Các bước World/AI nhiều Player, Zimbo Axe projectile/sóng Big, Chunk Dormancy authority chưa hoàn thành.


## 24/11/2026 — ONLINE-02/1 DEATH/DESPAWN VÀ PLAYER RECONNECT ĐÃ COMMIT VÀ USER XÁC NHẬN

**[NGƯỜI DÙNG XÁC NHẬN]** Người dùng báo “rồi commit rồi” sau khi được hướng dẫn kiểm thử bốn nhóm: Death Animation, Blink/Scale, Enemy Despawn, Player Disconnect/Reconnect. Đã kiểm tra GitHub commit history và xác minh `main` HEAD là `1dd0a5f98764a74eee605b12dd9c4636368d92a7`, message `fix(network): synchronize enemy death and player reconnect`. Commit thay đổi 13 file: `Assets/DefaultNetworkPrefabs.asset`, prefab `PF_ZimboSmall_Online`, Scene `ZimboNetcodeTest` và NavMesh asset, `ZimboEnemyHealth.cs`, `ZimboOnlineEnemyBridge.cs`, `ZimboOnlineEnemyTestSpawner.cs`, `ZimboOnlinePlayerBridge.cs`. Không yêu cầu commit lại. User xác nhận commit; chưa nêu chi tiết kết quả riêng từng mục test nên chỉ ghi commit đã có, không suy diễn thêm test coverage.

**[ĐỐI CHIẾU MAIN CHO BƯỚC KẾ]** `ZimboEnemyMovement.cs` SHA blob `dc56af85093e6db8506dacab5a75920d60a63e0e`, 2004 dòng: `FindPlayerIfNeeded()` chỉ tìm `FindFirstObjectByType<ZimboPlayerMovement>()` một lần khi `target == null`, không xử lý danh sách nhiều Player, Player chết/ngắt kết nối hoặc chọn mục tiêu nhìn thấy gần nhất. `ZimboEnemyAttack.cs` và `ZimboAxeCombat.cs` đọc `movement.Target` + `CanSeePlayer`; giữ API này để không phá combat. `TryFindPackLeader()` so sánh cùng `candidate.target == target`; phải giữ nhận biết mục tiêu cùng Player trong nhóm. `ZimboOnlinePlayerHealth.cs` SHA blob `4b5ee29567aee774041e346ed6c46d652ad36d38`, 588 dòng: Server có `NetworkVariable` HP độc lập và giữ `ZimboPlayerHealth` legacy disabled nhưng khởi tạo/điều khiển từ Server; đây là nguồn trạng thái IsDead/TakeDamage legacy tương thích Enemy Attack. `ZimboOnlineEnemyBridge` disable Enemy Movement trên Client; AI đang chỉ chạy Server trong prefab online.

**[VIỆC TIẾP THEO — ONLINE-02/2A]** Tạo registry Player Online server-authoritative dựa trên `ZimboOnlinePlayerHealth.OnNetworkSpawn/OnNetworkDespawn`, không quét `FindObjectsByType` mỗi Enemy. Sửa `ZimboEnemyMovement` để trong Network Server chọn Player hợp lệ (HP initialized, chưa chết, NetworkObject còn Spawn), ưu tiên giữ target hiện tại khi còn nhìn thấy; khi mất target thì chọn Player gần nhất đang nhìn thấy, nếu không ai visible thì giữ target còn sống để tiếp tục điều tra hoặc chọn nearest alive chỉ làm ứng viên nhận biết, không di chuyển theo vị trí chưa nhìn thấy. Player chết/disconnect phải được bỏ khỏi registry và Zimbo chọn lại người còn sống. Giữ nguyên toàn bộ AI/vision/hearing/pack alert/noise/attack interfaces và offline fallback. Với cảnh báo đàn, receiver cần cùng nhận diện Player mà leader đang trực tiếp thấy nhưng vẫn chỉ điều tra vùng nghi ngờ rộng, không dùng vị trí chính xác của Player theo Q435–Q436. Không tự đặt giới hạn player count hoặc đổi gameplay. Gửi nguyên file từng file cần thay trong chat theo Rules §5, không gửi code rút gọn/patch. Chưa viết hoặc test phần này.

**[TRẠNG THÁI]** ONLINE-02/1 death/despawn/reconnect code đã commit trên `main`; người dùng báo commit xong. ONLINE-02/2A chưa code. AI đa Player, projectile rìu/sóng Big, awareness indicator replication, Chunk/World authoritative streaming và production persistence vẫn chưa hoàn thành. Không tự commit gameplay.


## 24/11/2026 — ONLINE-02/2A GỬI REGISTRY PLAYER VÀ AI CHỌN MỤC TIÊU NHIỀU PLAYER

**[ĐÃ GỬI NGUYÊN FILE TRONG CHAT — CHƯA ÁP DỤNG/COMPILE/TEST UNITY]** Người dùng yêu cầu tiếp tục ngay (“chỉ đi”) sau khi nhận đề xuất AI giữ mục tiêu hiện tại khi còn nhìn thấy, khi mất dấu chọn Player gần nhất đang nhìn thấy, và bỏ mục tiêu chết/disconnect. Đã gửi ba file:
1. Tạo mới `Assets/_Project/Scripts/Network/ZimboOnlinePlayerRegistry.cs`: static registry server-authoritative, đăng ký/gỡ Player theo `ZimboOnlinePlayerHealth.OnNetworkSpawn/OnNetworkDespawn`, giữ entry của Player chết khi NetworkObject còn Spawn để không mất khả năng revive trên cùng object, buffer List tái sử dụng.
2. Thay `Assets/_Project/Scripts/Network/ZimboOnlinePlayerHealth.cs`: giữ nguyên toàn bộ API HP, NetworkVariable, damage/heal/MaxHP/death/Client feedback, chỉ thêm Register sau khi Server khởi tạo HP và Unregister khi Despawn.
3. Thay toàn bộ `Assets/_Project/Scripts/Enemies/ZimboEnemyMovement.cs`: giữ API `Target`, `CanSeePlayer`, AwarenessMode và AI Offline; Server Online đọc registry, giữ target hiện tại khi còn nhìn thấy, khi mất dấu thử các Player sống khác bằng đúng Vision Angle/Near360/Detection Range/Raycast và chọn Player nhìn thấy gần nhất. Nếu không nhìn thấy ai khác thì giữ target còn sống để tiếp tục Searching/Investigation quanh LastSeenPosition; nếu target chết/disconnect thì chọn Player còn sống, nhưng không đuổi tới vị trí chưa nhìn thấy. Noise và Direct Alert có thể gắn danh tính Player; receiver vẫn điều tra vùng nghi ngờ rộng theo Q435–Q436, không dùng vị trí báo cáo làm đích đuổi chính xác. Bảo toàn pack following bằng cách so sánh cùng Transform target.
 
**[CÁCH LẮP ĐẶT]** Chỉ tạo file registry trong thư mục Network; không gắn component registry vào Prefab. Thay hai file còn lại đúng đường dẫn. Không cần đổi Prefab/Scene/Inspector cho bước này. Giữ Enemy Online Bridge hiện tại: Server chạy Movement, Client không chạy AI.

**[TRẠNG THÁI XÁC MINH]** Đã đối chiếu bản nguồn trên `main`, kiểm tra class registry chưa tồn tại, kiểm tra cân bằng dấu ngoặc và các điểm gọi API ở mức văn bản. Chưa có Unity Editor/compiler trong phiên để biên dịch; người dùng chưa áp dụng hoặc kiểm thử. Không ghi gameplay lên `main`, không tạo commit code. `main` vẫn giữ commit gameplay gần nhất `1dd0a5f98764a74eee605b12dd9c4636368d92a7`. Không yêu cầu commit cho đến khi người dùng kiểm thử thành công.

**[TEST CẦN THỰC HIỆN]** Sau khi Unity compile sạch: (1) 2 Player cùng Spawn, Zimbo chọn Player nhìn thấy gần nhất; (2) đang nhìn Player A, Player B chạy lại gần nhưng A vẫn còn thấy thì giữ A; (3) A khuất tầm nhìn, B đang thấy thì chuyển sang B; (4) A chết khi B còn sống thì bỏ A và chọn B nếu nhìn thấy; (5) A disconnect thì không giữ Transform cũ, chọn Player còn sống; (6) tất cả Player chết/disconnect thì Zimbo ngừng truy đuổi; (7) nhiều Zimbo nhận cảnh báo cùng một Player thì pack following vẫn nhận đúng cùng target, không relay cảnh báo và không đuổi chính xác theo vị trí Player của đồng loại; (8) Scene Offline giữ nguyên cách hoạt động. Kiểm tra Console không có lỗi và test lại reconnect/late join.

**[CÒN MỞ]** Đây mới là ONLINE-02/2A — registry và chọn mục tiêu. Chưa đồng bộ AwarenessIndicator (!/?), projectile rìu, Big shockwave, Chunk/World streaming authoritative, Save/Load nhiều Player, persistence hoặc production anti-cheat. Chưa đánh dấu ONLINE-02 hoàn thành.


## 24/11/2026 — SỬA 3 UNITY WARNING NGO 2.14 (CHƯA TEST)

Người dùng báo warnings sau khi dán code local reconnect/resume: (1) `Assets/_Project/Scripts/Network/ZimboOnlinePlayerBridge.cs` các dòng 745 và 765: `CS0618 NetworkObject.IsSceneObject` obsolete, NGO 2.14 hướng dẫn dùng `NetworkObject.InScenePlaced`; (2) `ZimboNetcodeBootstrap.cs` dòng 63: `CS0414 autoStartDedicatedServer` assigned but never used do chỉ đọc dưới `#if UNITY_SERVER`.

**[ĐÃ GỬI CODE NGUYÊN FILE TRONG CHAT — CHƯA TEST UNITY]** Thay toàn bộ hai script local `ZimboOnlinePlayerBridge.cs` và `ZimboNetcodeBootstrap.cs`. Trong PlayerBridge chỉ thay hai chỗ `IsSceneObject` bằng bool `InScenePlaced`, giữ đăng ký token phiên PlayerPrefs, lưu vị trí server-side, input/animation/camera/cleanup; không làm thay đổi Prefab. Trong Bootstrap đưa việc đọc trường `autoStartDedicatedServer` ra ngoài `#if UNITY_SERVER`: `if (!autoStartDedicatedServer) return;` rồi trong `#if UNITY_SERVER` mới gọi `StartDedicatedServer()`; giữ AutoReconnect, UI OnGUI, các callbacks, Inspector và lập trình trạng thái.

Đã đối chiếu GitHub main gần nhất vẫn `1dd0a5f`, các bản code reconnect mà user đang compile là local/chưa commit; không được ghi rằng main đã cập nhật. **Chưa biên dịch Unity**, chỉ dự kiến giải quyết ba warning do user nêu; cần người dùng báo Console và thực nghiệm reconnect. Không yêu cầu commit trước test.


## 24/11/2026 — USER XÁC NHẬN RECONNECT/PAUSE VÀ WARNINGS HOẠT ĐỘNG

**[USER TEST UNITY]** Sau khi nhận full code sửa `ZimboOnlinePlayerBridge.cs` (sửa IsSceneObject obsolete → InScenePlaced), `ZimboNetcodeBootstrap.cs` (sửa CS0414 AutoStartDedicatedServer), thêm hồ sơ test Client, lưu vị trí trên Server trong session và AutoReconnect sau Unity Pause/timeout, người dùng xác nhận “rồi mọi thứ oke”. Tính là đã xác nhận hoạt động trên máy user, nhưng không đồng nghĩa đã test tải cao, late join hoặc production persistence. 

**[GIT MAIN CHECK]** Đã truy vấn lịch sử và xác nhận main gần nhất vẫn `1dd0a5f98764a74eee605b12dd9c4636368d92a7`, message `fix(network): synchronize enemy death and player reconnect`; code mới cho reconnect chưa được thấy trên main. User chưa nói đã commit những thay đổi local này. Có thể nhắc checkpoint commit sau khi user xác nhận, nhưng tránh coi đã commit. Có khả năng mã AI multi-Player ở turn trước cũng vẫn local/chưa commit; nếu gộp, commit message bao quát cả AI và reconnect như `feat(network): support multiplayer targeting and session reconnect`. 

**[TIẾP THEO]** Nếu người dùng muốn tiếp tục, kiểm tra và tích hợp server-authoritative Zimbo→Player hit damage/knockback/feedback, vì `ZimboEnemyAttack.cs` và `ZimboAxeProjectile.cs` trước đó vẫn gọi legacy TakeDamage trực tiếp. Cần xem code trên main sau commit và không đè local chưa push. Không nên tự nhận đã hoàn thành mọi nội dung ONLINE-02/03.


## 25/11/2026 — ONLINE-03/1 SERVER-AUTHORITATIVE PLAYER DAMAGE VÀ CLIENT VISUAL FEEDBACK

**[MAIN CHECK]** Trước khi code đã xác nhận HEAD gameplay main `69106fae83a5e754adf7a395485dd286cf71c840` ("feat(network): support multiplayer targeting and session reconnect"). Đọc thực tế `ZimboEnemyAttack.cs`, `ZimboAxeCombat.cs`, `ZimboAxeProjectile.cs`, `ZimboGroundShockwave.cs`: Server đã gọi trực tiếp `ZimboPlayerHealth.TakeDamage(amount,uniqueHitKey)`, nên không thay 4 file AI dài và không tuyên bố hệ combat chưa có damage. `ZimboOnlinePlayerHealth.cs` đã nhận event HP và replicate HealthState bằng NetworkVariable; hiện gọi `playerHealth.TakeDamage(damage)` *trên Client* chỉ để phát DamageTaken. `ZimboPlayerDamageFeedback.cs` đã subscribe DamageTaken, làm white flash và CharacterController knockback; trên Client CharacterController đã disabled bởi `ZimboOnlinePlayerBridge`, nên knockback vật lý chỉ Server thật sự thực hiện và được đồng bộ vị trí. Sóng Big có riêng CharacterController flights chạy ở Server, chưa có Network visual cho shockwave.

**[ĐÃ GỬI 2 FULL FILE TRONG CHAT — CHƯA COMPILE/TEST]** (1) `Assets/_Project/Scripts/Player/ZimboPlayerHealth.cs`: giữ API HP Offline, Save/Load, DamageTaken, HealthRestored, ApplyLifeState, debug; cache `ZimboOnlinePlayerHealth` trong Awake; chặn `TakeDamage`, `Heal`, `SetMaxHealth`, `AddMaxHealth`, `InitializeForNewWorld` khi NetworkObject đã Spawn trên Client (!IsServer); thêm `PlayReplicatedDamageFeedback(float amount)` chỉ phát DamageTaken trên Client mà không thay HP; không đăng ký WorldSave Offline khi là Player Online; tránh log `Start` Offline init error trên Player Online. (2) `Assets/_Project/Scripts/Network/ZimboOnlinePlayerHealth.cs`: giữ toàn bộ NetworkVariable/Registry/combat state/HP server APIs và Client HealthState ApplyWorldState, thay việc Client gọi `playerHealth.TakeDamage(damage)` bằng `playerHealth.PlayReplicatedDamageFeedback(actualDamage)` trước khi áp dụng snapshot; chỉ phát nếu HP giảm, Player trước đó còn sống và MaxHP không đổi. Server vẫn là authority; Knockback chạy qua ZimboPlayerDamageFeedback và Server-controlled player bridge hiện có. Không có thêm NetworkBehaviour/NetworkObject/Prefab thay đổi.

**[TEST TIẾP THEO]** (1) Unity compile sạch; (2) server + 2 Clients, cho Zimbo Small cận chiến gây HP thật đúng người, HUD cả Client thống nhất, white flash; (3) trên Client gọi context menu legacy `ZimboPlayerHealth.Take 25 Damage` (Editor) phải không giảm HP khi Spawn online; (4) từ Server context menu OnlineHealth Damage 25 phải giảm HP và Client có flash; (5) knockback diễn ra từ Server, Client thấy Player bị đẩy theo authoritativePosition; (6) Zimbo Axe melee/projectile và Big wave gây damage server, visual projectile/wave chưa replicated; (7) kill, reconnect, offline HP Save/Load regressions. Nếu user báo bug, check source mới/console trước khi sửa.

**[STATUS]** ĐÃ GỬI CODE nhưng người dùng chưa áp dụng/kiểm thử; không có quyền xác minh Unity compile. Không commit gameplay main, không đề xuất commit sớm. Các bước tiếp theo: direct hit direction (nếu cần), client cosmetic projectile/wave replication, awareness icon; authoritative multi-player world/chunk/save.


## 25/11/2026 — FIX TEST PLANE PLAYER SPAWN NGO (CHƯA TEST)

**[NGƯỜI DÙNG BÁO LỖI]** Player Online thường spawn ngoài Plane trong Scene `ZimboNetcodeTest`.

**[ĐỐI CHIẾU MAIN]** `Assets/_Project/Scenes/ZimboNetcodeTest.unity`: Plane (Layer 6 `NavGround`), MeshCollider, localPosition(0,0,0), localScale(1,1,1); Unity built-in Plane 10x10 nên X,Z [-5,+5]. `Assets/_Project/Scripts/Network/ZimboOnlinePlayerBridge.cs` SHA `bcfc061733134fed7e9bb8c8e4bae44edb704f98`, `OnNetworkSpawn` dùng `slot=(int)(OwnerClientId % 12UL)`; `transform.position = (slot*testSpawnSpacing, transform.position.y,0)`; Player Prefab `Assets/_Project/Prefabs/ZimboOnlinePlayer.prefab` có testSpawnSpacing 2.5. ClientId 3 => x7.5, ngoài Plane; tăng ClientId khi reconnect càng dễ xảy ra. Một số vị trí trong session reconnect cũ cũng có thể nằm ngoài Plane. Có NavMeshSurface nhưng Player Spawn không dùng NavMesh; không phải vấn đề Bake NavMesh.

**[ĐÃ GỬI FULL CODE TRONG CHAT — CHƯA TEST]** Tạo `Assets/_Project/Scripts/Network/ZimboOnlineTestPlaneSpawnArea.cs`, MonoBehaviour chỉ dùng cho Scene test, attach trực tiếp vào GameObject `Plane` (Collider tự nhận). [DefaultExecutionOrder(650)] chạy Server LateUpdate trước `ZimboOnlinePlayerBridge` [DefaultExecutionOrder(700)], duyệt `NetworkManager.Singleton.ConnectedClientsList` và `NetworkClient.PlayerObject`; kiểm tra vị trí Server so với Collider.bounds với edgeMargin (mặc định1) => safe XZ[-4,+4]; chỉ điều chỉnh khi Player mới Spawn ngoài vùng bằng slot lưới 2D thay vì slot*spacing theo X, hoặc khi reconnect/đi ra ngoài dùng vị trí gần nhất trong vùng an toàn; dùng Collider.Raycast xuống mặt Plane, tắt CharacterController tạm khi teleport. Giữ nguyên PlayerBridge + logic token phục hồi vị trí, không sửa Prefab, không thêm NetworkObject. Inspector: GroundCollider Plane MeshCollider, EdgeMargin 1, SpawnSpacing2.5, SpawnHeightOffset0, KeepPlayersInsidePlane true, LogCorrections true. Đây là guard kiểm thử, không thay World spawn/chunk production.

**[TEST]** Chạy Server và >=2 Client, disconnect/reconnect >=3 lần, các ClientId 3/4/5 vẫn spawn trong Plane, session saved position vẫn được restore nếu hợp lệ, nếu ngoài thì kẹp vào vùng hợp lệ; di chuyển tới mép sẽ bị giữ lại nếu keepInsidePlane true; kiểm tra không lỗi Console và HP/damage/reconnect cũ vẫn hoạt động. Không nói hoàn thành/commit cho đến khi user xác nhận.


## 25/11/2026 — ONLINE WORLD/CHUNK REAL SPAWN SOURCE PACKAGE (UNTESTED)

Người dùng không muốn giải pháp Spawn bằng Plane test, yêu cầu tích hợp thật với Chunk.
Đã kiểm tra main: SampleScene có 7 Chunk IDs (chunk_connect, chunk_grass_00..05), ChunkManager WorldSave/Seed/Adjacency/NavMesh/LoadRadius 1/UnloadRadius2, WorldNavigation dữ liệu baked IsWalkable/TryGetNodePosition. ChunkManager gốc hiện chỉ stream quanh 1 Player; PlayerBridge gốc dùng OwnerClientId modulo 12 x spacing 2.5.
Đã tạo và gửi trong chat artifact Zimbo_Online_World_Chunks_Integration.zip gồm Editor installer, 5 template txt, README tiếng Việt và FULL_SOURCE bốn C# component. Installer menu Tools/Zimbo/Online World/Install Chunk Integration. Khi chạy nó backup ba file nguồn (ZimboWorldChunkManager.cs, ZimboOnlinePlayerBridge.cs, ZimboWorldSaveSystem.cs), chèn integration hooks, tạo runtime files ZimboWorldChunkManager.Online.cs, ZimboOnlineWorldSpawnDirector.cs, ZimboOnlineWorldChunkReplica.cs, ZimboOnlineWorldPlayerPositionStore.cs.
Thiết kế: Server load Chunk union quanh tất cả PlayerObject và vẫn dùng Saved ID + Seed, SpawnDirector chọn ô Walkable và Collider đất thật (NavGround), tránh vật cản và chờ terrain mới bật movement, reconnect ưu tiên vị trí cũ; WorldSave participant riêng lưu vị trí Player; Client replica nhận đúng Chunk ID bằng targeted RPC với Client Ready handshake, client WorldSave read-only. Token PlayerPrefs hiện chưa xác thực tài khoản.
Setup: Import Editor folder trong ZIP trước, run menu Installer; tạo Scene Online World mới từ SampleScene, bỏ Player Offline, copy NetworkManager + Online HUD từ ZimboNetcodeTest, không mang Plane test; gắn SpawnDirector và PositionStore lên ZimboWorldSystems; tạo in-scene NetworkObject ZimboOnlineWorldSync với ChunkReplica và gán refs. Xem README đầy đủ.
Kiểm tra: ZIP đã kiểm tra hợp lệ, các template/installer cân bằng ngoặc theo lexer, các chuỗi anchor installer khớp một lần với main. CHƯA compile hoặc test trong Unity. Không thay đổi main và không commit gameplay. Sau khi người dùng kiểm thử, cần khắc phục bất kỳ lỗi compiler đầu tiên trước commit.
Phạm vi: Đây là tích hợp Spawn + địa hình Chunk streaming, không phải hoàn thành toàn bộ world multiplayer. Công trình động, Zimbo unload simulation, items/loot, WorldTime sync, hệ tài khoản xác thực và persistence phức tạp còn thiếu.


## 25/11/2026 — ONLINE WORLD/CHUNK CLIENT KHÔNG HIỆN VÀ PLAYER 2 KHÓA DI CHUYỂN

Người dùng báo: Client không thấy Chunk và Player thứ 2 không điều khiển được di chuyển sau khi lắp bộ tích hợp World thật. Đã mở lại nguyên mã của ZIP bản trước trong container và đối chiếu mã ChunkManager/WorldNavigation/PlayerMovement, prefab Chunk và NetworkManager NGO trên GitHub main (HEAD lúc kiểm tra: 69106fae83a5e754adf7a395485dd286cf71c840).

**[ĐÃ GỬI NGUYÊN 3 FILE TRONG CHAT, CHƯA UNITY TEST]**
- Thay ZimboWorldChunkManager.Online.cs: giữ enabled=true trên Client khi vào chế độ Replica, tránh OnDisable của ChunkManager gốc dọn runtime và xóa singleton Instance; Client Update hook vẫn không tự sinh Chunk Seed.
- Thay ZimboOnlineWorldSpawnDirector.cs: bổ sung registrationFallbackSeconds (mặc định 2 giây), nếu Client không đăng ký được session (đặc biệt trùng token khi dùng cùng Client Test Profile) vẫn được Server tìm ô Walkable đúng World và bật movement/CharacterController; không cấp quyền đọc Save của token trùng. Giữ nguyên toàn bộ chức năng Spawn, collision, reconnect và cấu hình Inspector.
- Thay ZimboOnlineWorldChunkReplica.cs: thêm Client Ready retry mỗi 2 giây trước Chunk đầu tiên; server không đánh dấu đã gửi ngay khi SetChunkRpc, mà chờ AckChunkReadyRpc sau Instantiate; khi cùng ID gửi lại, Client chỉ ACK không Instantiate trùng; khi remove cũng chờ AckChunkRemovedRpc; có log khi thiếu Ready/Chunk. RPC trên scene-owned NetworkObject dùng InvokePermission=Everyone (NGO 2.14). Giữ targeted RPC, WorldId state và client prefab catalog.

**[KIỂM TRA CẤU HÌNH]** Unity Scene ZimboOnlineWorld: ZimboOnlineWorldSync phải tồn tại trên Server và Client cùng Scene hash, chứa NetworkObject in-scene + ZimboOnlineWorldChunkReplica, NetworkManager.EnableSceneManagement bật, Awake/OnNetworkSpawn phải thành công trên Client. Bật LogChunks để kiểm tra Ready và Prefab ID. Client 1 profile client-1, Client 2 profile client-2 (khác tên); nếu cùng token trên máy thì session thứ hai bị từ chối bởi RegisterTestSessionRpc, fallback chỉ cho spawn tạm và không lưu Save. Trên Server bật logSpawning; xác nhận hai Player có log Spawn thành công và Movement.enabled/CharacterController.enabled true. GroundLayers NavGround layer6, BlockingLayers Default + NavObstacle, WorldNavigation đủ baked data, ChunkManager của Server có loaded Chunk. Restart cả Server và Client với cùng source mới.

**[TRẠNG THÁI]** Chưa compile/test trong Unity, không commit gameplay main. Nếu vẫn lỗi, cần Console phía Server và Client (log Chunk và Spawn) để xác định missing Scene object, thiếu prefab, NavGrid hoặc Collider. Không tuyên bố đã hoàn thiện multiplayer/world. Bộ cài đặt/Installer cũ không được chạy lại khi người dùng đã tích hợp vào source; chỉ thay 3 runtime .cs.


## 26/11/2026 — BẮT BUỘC ĐỐI CHIẾU TIẾN ĐỘ VỚI COMMIT GITHUB MỚI NHẤT

Từ nay, trước khi tiếp tục bất kỳ đầu việc nào hoặc báo cáo tiến độ Zimbo.exe, AI phải kiểm tra trực tiếp repository và commit mới nhất của đúng nhánh nguồn (mặc định code là `main`), đọc danh sách file/diff của commit và các file phụ thuộc liên quan, rồi đối chiếu với GDD, hồ sơ này và xác nhận kiểm thử mới nhất của người dùng. Không dùng SHA, tiến độ hoặc kết luận từ phiên trước thay cho lần kiểm tra hiện tại.

Báo cáo phải nêu đúng nhánh, SHA, thời điểm/thông điệp commit; phân biệt rõ đã có code, đã kiểm tra code, người dùng đã test Unity xác nhận, chưa test và còn thiếu. Không suy ra tính năng đã hoạt động chỉ vì thấy code. Sau mọi thay đổi GitHub, kiểm tra lại commit/nhánh/file thực tế để xác nhận kết quả. Quy tắc chi tiết và áp dụng chung nằm trong `AI_PROJECT_WORKING_RULES.md`, mục **“BẮT BUỘC KIỂM TRA TIẾN ĐỘ DỰ ÁN THEO COMMIT MỚI NHẤT TRÊN GITHUB”**. Chỉ cập nhật tài liệu trên `ai-context`; không thay đổi `main` nếu không có yêu cầu và quyền riêng.


## 26/11/2026 — KIỂM TRA MAIN MỚI NHẤT VÀ BẮT ĐẦU M10/1 ITEM DATABASE

**[XÁC MINH NHÁNH CODE]** GitHub `main` HEAD tại lần kiểm tra: `de7797161f5eec8f26dd8ea92bbe4ea3d28100f9`, commit `feat(network): implement authoritative Zimbo world spawning`, thời gian `2026-11-25T06:12:06Z`. Đã xác minh trực tiếp metadata nhánh và đọc diff commit. Các file chính của commit gồm `ZimboOnlineWorldEnemySpawner.cs`, Scene `ZimboOnlineWorld.unity`, prefab Online Small/Big và Network Prefabs. Scene Online hiện có `ZimboEnemyChunkDormancy` cùng `ZimboOnlineWorldEnemySpawner`; không được tiếp tục ghi thiếu mô phỏng Chunk unload như trạng thái chắc chắn.

**[TRẠNG THÁI ONLINE-02/M09 THEO CODE]** Trên `main` đã có Chunk streaming nhiều Player, Chunk Replica, World Time Online, Player spawn thật trong Chunk, Zimbo Online Prefab/Bridge, Server-authoritative Spawn và thành phần mô phỏng Zimbo khi Chunk unload. Spawner hiện cấu hình Small/Big/Axe với unlockDay lần lượt 0/10/25 và spawnWeight 70/20/10 trong Scene; đây là giá trị Inspector đang lưu, không tự nâng thành quyết định cân bằng GDD đã chốt. Việc có code/Scene không tự chứng minh đã compile hoặc Unity Play Test. Trong hồ sơ hiện tại chưa có bằng chứng nghiệm thu riêng đầy đủ cho toàn bộ M09.

**[KIỂM TRA M10]** Đọc `PlayerEquipmentVisual.cs`, `WeaponData.cs`, `WeaponVisualDirection.cs`, `ZimboOnlineEquipmentBridge.cs`, `ZimboOnlinePlayerBridge.cs`, `ZimboOnlinePlayerHealth.cs`, `ZimboPlayerMovement.cs` và `ZimboWorldSaveSystem.cs`. Cây thư mục `Assets/_Project/Scripts` trên `main` chưa có Item Database, Inventory hoặc Hotbar runtime. `PlayerEquipmentVisual` và `ZimboOnlineEquipmentBridge` hiện là hệ trang bị kiểm thử, chưa phải quyền sở hữu Item theo GDD. Bảo toàn `WeaponData`/visual/combat hiện có khi chuyển sang Item thật.

**[M10/1 — ĐÃ GỬI NGUYÊN 3 FILE TRONG CHAT, CHƯA ÁP DỤNG]** Đã bàn giao:
- `Assets/_Project/Scripts/Inventory/ZimboItemDefinition.cs`
- `Assets/_Project/Scripts/Inventory/ZimboItemDatabase.cs`
- `Assets/_Project/Editor/ZimboItemDatabaseEditor.cs`

Editor menu `Tools/Zimbo/Inventory/Create Item Database From WeaponData` tạo Database/Definition từ bốn `WeaponData` hiện có, giữ nguyên Definition đã tồn tại và không ghi đè dữ liệu thủ công. Luật MaxStack: vũ khí/công cụ 1, item thường 25; quy tắc phân loại Hotbar theo Q364–Q365. **[CHƯA ÁP DỤNG] [CHƯA COMPILE] [CHƯA TEST UNITY] [CHƯA COMMIT MAIN]**. Chưa có Inventory NetworkList/RPC, UI kéo thả/chia Stack, Save/Load inventory hoặc tích hợp Hotbar thật; không được gọi M10 hoàn thành.

**[VIỆC TIẾP THEO]** Sau khi M10/1 được áp dụng và compile trong Unity, tiếp tục M10/2: Inventory/Hotbar server-authoritative, thao tác Stack/kéo thả theo GDD, đồng bộ qua NGO và tích hợp `PlayerEquipmentVisual` mà không làm hỏng WeaponData/Combat. Cần giải quyết định danh Player dùng cho Save; session token hiện tại chỉ là token kiểm thử, chưa phải tài khoản xác thực. Không sửa `main` hoặc commit gameplay hộ người dùng.


## 04/12/2026 — ĐỐI CHIẾU MAIN, CORE-05/M11 SINH LOOT THEO CHUNK

**[ĐÃ KIỂM TRA CODE]** HEAD main `f6256acc816453b94053f0d1a660457cc756fb3c`, `Add World Item Quantity`, 2026-12-03T21:40:37Z. Đã có Database, Inventory/Hotbar, Nearby, nhặt/thả/gộp và Store Inventory/World Item, Quantity View và sửa Tooltip. Chưa có xác nhận nghiệm thu riêng cho commit Quantity mới nhất. Đã đọc các API WorldItem.SpawnServer, WorldItemStore, WorldSaveSystem, ChunkManager, ItemDefinition, ItemDatabase và scene/prefab hiện hành. NGO 2.14.0.

**[CẢNH BÁO GDD]** Nội dung file GDD trả về trên ai-context hiện chỉ có phần chuyển Online (2214 ký tự). Bản trước `90d4516ce3bb8a8b7dd555b9b95175da0c9c6436` còn nội dung GDD dài; sử dụng đối chiếu với bổ sung Online mới, không tự sửa hoặc khôi phục GDD. Chưa xác minh nguyên nhân mất nội dung.

**[ĐÃ GỬI NGUYÊN HAI FILE TRONG CHAT — CHƯA COMPILE/TEST]** `Assets/_Project/Scripts/Inventory/ZimboWorldLootPoint.cs` và `Assets/_Project/Scripts/Network/ZimboOnlineWorldLootSpawner.cs`. Marker không có NetworkObject, đặt trong Chunk prefab với Point ID duy nhất trong Chunk, xác suất 0–100, danh sách ItemDefinition, trọng số và Min/Max không vượt MaxStack. Server chọn theo World Seed + tọa độ Chunk + Point ID, lưu kết quả đã chọn/chưa spawn hoặc hoàn tất bằng SaveKey `network.online-world-loot`, dùng WorldItem.SpawnServer và WorldItemStore hiện có; không sinh trùng khi unload/reload. Gắn Spawner vào ZimboWorldSystems trong ZimboOnlineWorld, gán database, prefab và chunk manager. Không sửa code/prefab hiện có trên GitHub. Các thông số ví dụ không phải cân bằng đã duyệt; chọn một Stack mỗi điểm và chưa tự tái sinh là lựa chọn kỹ thuật ban đầu cần kiểm thử, không chốt GDD.

**[VIỆC TIẾP THEO]** Unity compile, Dedicated Server + Clients, nhặt một phần/nhặt hết, unload/reload, mở lại World cũ, tạo World mới và kiểm thử hai Client đồng thời. Sau xác nhận test mới nhắc commit. Loot Box mở/phá và loot theo container vẫn chưa triển khai; không đánh dấu hoàn thành M10/M11 hoặc CORE-05 chỉ vì có code. Không đụng main.


## 04/12/2026 — ĐÍNH CHÍNH CORE-05/M11: LOOT TỪ VẬT CHỨA VÀ BỀ MẶT ĐỒ VẬT

**[YÊU CẦU MỚI — THAY PHƯƠNG ÁN TRƯỚC]** Không sinh item ngẫu nhiên trực tiếp trên đất. Loot sinh từ phá Box/thùng hoặc mở Container phải bật ra như thả đồ; Loot có thể đặt trực tiếp trên bàn, mặt thùng, kệ và bề mặt hợp lý. Xem quyết định mới trong GDD trên ai-context. Vật phẩm đã nhặt/thả và rơi từ nguồn hợp lệ vẫn được phép nằm trên đất. Không suy ra mọi decor có thể phá.

**[THU HỒI PHƯƠNG ÁN TRƯỚC]** Hai file `ZimboWorldLootPoint.cs` và `ZimboOnlineWorldLootSpawner.cs` đã gửi trước đây không được dùng nguyên trạng để sinh Loot tự do trên đất. Chưa có bằng chứng người dùng đã áp dụng. Không xóa World Save hoặc thay gameplay đang hoạt động. Cần thay cách tạo Loot theo nguồn vật chứa/bề mặt, không tạo hệ quản lý World Item thứ hai.

**[KIỂM TRA MAIN]** HEAD vẫn là `f6256acc816453b94053f0d1a660457cc756fb3c`, `Add World Item Quantity`, 2026-12-03T21:40:37Z. `ZimboWorldItem.SpawnServer(..., launch:true)` sử dụng TryPrepareFlight, kiểm tra Collider và mặt đỡ; `launch:false` bỏ qua hiệu ứng văng và kiểm tra mặt đỡ nên nguồn bề mặt phải xác minh Collider/vị trí trước khi gọi. Auto Merge hiện kiểm tra độ cao và đường di chuyển qua TryGetMergeSupport/TryGetMergePath. ZimboOnlineWeaponCombat xử lý cận chiến, ZimboProjectile xử lý hit đạn; chưa có xử lý damage cho Box được xác minh. ZimboOnlineItemPickup đang dùng F cho pickup; không tự gán phím mở mới hoặc khiến một lần F thực hiện hai hành động.

**[VIỆC TIẾP THEO]** Triển khai nguồn Loot trên đồ vật, trạng thái nguồn ổn định theo Chunk, vật chứa có tương tác mở/phá và đồng bộ trạng thái Server/Client; tái sử dụng WorldItemStore và SpawnServer, kiểm tra mặt đỡ và chống sinh trùng. Chưa chốt cơ chế refill, phím mở, HP/cách phá cụ thể, loot table; không tự chốt cân bằng. Chưa gửi code thay thế trong lượt xác nhận thiết kế này, chưa compile/test. Main giữ nguyên.

## 13/12/2026 — ĐỐI CHIẾU MAIN v1.0.0: HIỆN TRẠNG THỰC TẾ SAU PHÁT HÀNH (ƯU TIÊN HƠN CÁC ẢNH CHỤP CŨ)

**[NGUỒN]** Đối chiếu trực tiếp `main` ngày 13/12/2026 (commit `93252a3d` — “Thêm icon ứng dụng, thống nhất phiên bản 1.0.0”, tag `v1.0.0`), README trên `main` và log Unity Editor. Mục này **thay thế** các ảnh chụp hiện trạng cũ ở §A, §D, §F (mốc 30/10/2026, 24 file C#) và các trạng thái “CHƯA CODE/CHƯA TEST” của CORE-01…CORE-10 khi mâu thuẫn. GDD vẫn là nguồn ý định thiết kế.

**[TRẠNG THÁI DỰ ÁN]**
- **[ĐÃ COMMIT] Phiên bản 1.0.0 đã phát hành** bản Windows trên GitHub Releases; README tiếng Việt đầy đủ, giấy phép **CC BY-NC-ND 4.0**, icon ứng dụng đã có.
- Dự án do **một người phát triển** (chủ dự án Dev-GiaPhu).
- Toàn bộ vòng chơi Game Core CORE-01…CORE-10 **đã có code trên `main`** và đã qua nhiều đợt playtest (08–12/12/2026). Các hệ trước đây “tạm hoãn” (đói/khát, tiền/hồi sinh, tài nguyên tái sinh, Crafting/Workbench, xây dựng, Blood Moon) **cũng đã có code**.
- **[CHÊNH LỆCH GDD]** HouseCell (nhà theo ô, mái/vách, chi phí bậc thang ở các mục BB–EF) **không được triển khai** trong v1.0.0; bản thực tế dùng **công trình rời** (tường/cổng gỗ và gia cố tự nối đầu, bẫy, turret, giường, cờ, Workbench). Không tự coi HouseCell là đã có.

**[CÔNG NGHỆ THỰC TẾ]** Unity 6000.0.70f1 · URP 17.0.4 · Input System 1.19 · AI Navigation 2.0.16 · **Netcode for GameObjects 2.14** + Unity Transport + **Unity Relay** (`com.unity.services.multiplayer` 2.2.2, project đã liên kết Unity Cloud) · Multiplayer Play Mode 1.6.3 · Unity Test Framework. Burst bị tắt trong Editor (lỗi function pointer của Transport); Relay dùng UDP thay DTLS.

**[CẤU TRÚC CODE]**
- Khoảng **140 script runtime** trong `Assets/_Project/Scripts/` (Assembly-CSharp, không asmdef, không namespace, mọi lớp có tiền tố `Zimbo`) và **~47 công cụ Editor** trong `Assets/_Project/Editor/` (menu `Tools/Zimbo/...`). Thư mục con của `Scripts/` có thể được sắp xếp lại: **luôn tìm script theo tên lớp**, không giả định đường dẫn thư mục cố định.
- Scene: `ZimboMainMenu.unity` (khởi đầu), `ZimboOnlineWorld.unity` (gameplay; chơi đơn cũng chạy dưới dạng Host cục bộ, bạn bè có thể vào nếu mở), `ZimboNetcodeTest.unity`, `SampleScene.unity` (cũ).
- Dữ liệu ScriptableObject trong `Assets/_Project/Data/` (Items, Loot, Enemies, UI): **41 vật phẩm, 27 công thức, 12 công trình, 7 bảng Loot, 4 vũ khí, 3 loại Zimbo**.
- Kiểm thử: `Assets/Tests/Tests.asmdef` (PlayMode) và `Assets/Tests/Editor/ZimboEditorTests.asmdef`, tổng **~355 ca** (phần lớn trong `ZimboCore05GddTests.cs`). Assembly test **không tham chiếu Assembly-CSharp**: truy cập lớp game qua reflection (`ZimboAutoTestUtil.GameType("ZimboX")`, `U.Get`...). Đổi tên lớp/field/hằng số sẽ làm test lỗi lúc chạy chứ không lỗi biên dịch. Một số test đọc trực tiếp file nguồn theo đường dẫn (ví dụ `ZimboSupplyDropEvent.cs`) và công cụ `ZimboInventoryUIPrefabTools` ghi cứng đường dẫn script Inventory — phải cập nhật khi di chuyển file.

**[HỆ THỐNG CHÍNH THEO LỚP]**
- **Mạng/phiên chơi:** `ZimboNetcodeBootstrap` (+partial `.Host`: chuẩn bị World Save trước `StartHost`), `ZimboRelayService` (Join Code, tự chuyển LAN khi lỗi), `ZimboMenuSession`, `ZimboOnlineChat`. Server-authoritative: Host quyết định máu, sát thương, vật phẩm, XP, World; Client gửi ý định qua `[Rpc(SendTo.Server)]`. Tối đa 8 người. ID người chơi ổn định tách khỏi tên hiển thị; Friendly Fire bật/tắt. Đã bỏ Join bằng địa chỉ IP.
- **Player:** `ZimboPlayerMovement` (WASD, Dash có afterimage), `ZimboWeaponCombat`, `ZimboBatWaveAttack`, `ZimboPlayerHealth`, `ZimboPlayerNoiseEmitter`; cầu nối online `ZimboOnlinePlayerBridge`, `ZimboOnlinePlayerMotor`, `ZimboOnlinePlayerHealth`, `ZimboOnlinePlayerSurvival` (đói/khát, túi nặng làm tụt nhanh hơn), `ZimboOnlinePlayerProgression` (Level, 23 thẻ nâng cấp), `ZimboOnlineWeaponCombat`, `ZimboOnlineEquipmentBridge`, `ZimboOnlinePlayerRegistry` (danh sách Player phía Server cho AI chọn mục tiêu), `ZimboOnlineWorldSpawnDirector` (điểm spawn hợp lệ). Chết: trả 100 tiền hồi sinh tại chỗ trong 5 giây hoặc hồi sinh xa.
- **Vũ khí:** Bat (sóng cung pixel), Pistol, AK, Shotgun (nạp từng viên + lên đạn); tự nạp khi hết băng, tiếng bóp cò khô khi hết đạn; mở khóa Shotgun cấp 2, AK cấp 3, Turret cấp 5, Heavy Turret cấp 8.
- **Zimbo AI:** `ZimboEnemyMovement` (tầm nhìn hình nón bị tường che + phát hiện 360° khi quá gần, nghe tiếng động theo bán kính: bước chân 3 m, Bat 5 m, Pistol 12 m, AK 18 m, Shotgun 20 m; gào gọi đồng loại 11 m; tìm quanh vị trí thấy cuối; bám bầy; icon ❓/❗), `ZimboEnemyAttack`, `ZimboAxeCombat`/`ZimboAxeProjectile`, `ZimboGroundShockwave`, `ZimboWorldNoiseSignals`, `ZimboAwarenessIndicator`. 3 loại Small/Big/Axe. Cào phá tường/công trình. `ZimboEnemyChunkDormancy` = CORE-01: khi Chunk unload, Zimbo tiếp tục di chuyển bằng A* trên dữ liệu điều hướng đã bake, giữ HP/cá thể khi Chunk nạp lại. Online: `ZimboOnlineEnemyBridge`, `ZimboOnlineWorldEnemySpawner`. Độ khó +8%/ngày; Blood Moon ×2.5 số lượng và buff chỉ số.
- **World/Chunk:** `ZimboWorldChunkManager` (+partial `.Online`) — World vô hạn ghép Chunk 16×16 m dựng tay theo seed, `loadRadius` 2 / `unloadRadius` 3; `ZimboOnlineWorldChunkReplica` đồng bộ Client. Điều hướng: `ZimboWorldNavigation`, `ZimboChunkNavigationData` (dữ liệu NavMesh theo loại Chunk, bake bằng `ZimboWorldNavigationBaker`). Cây trong Chunk dùng Rigidbody Kinematic.
- **Lưu World:** `ZimboWorldSaveSystem` — JSON mỗi World trong `Application.persistentDataPath`, ghi qua `.tmp.json` + `.backup.json` chống hỏng file, tự lưu tối đa mỗi 30 giây và khi mở menu tạm dừng/chuyển cửa sổ/thoát. Các Store dùng chung hệ Save: `ZimboOnlineWorldItemStore`, `ZimboOnlineStructureStore`, `ZimboOnlineLootSourceStore`, `ZimboOnlineVendingStore`, `ZimboOnlineWorldPlayerInventoryStore` / `PositionStore` / `StatsStore`. Nhiều World: chọn/tạo/xóa ở menu.
- **Thời gian/thời tiết:** `ZimboWorldTime`, `ZimboOnlineWorldTime` (1 ngày = 11 phút thực, lịch Gregory từ 06:00 01/01/2050, Blood Moon một đêm ngày 14–16 mỗi tháng), `ZimboDayNightWeather` (quang, mây, mưa, bão sấm, sương mù), `ZimboAtmosphere` (đom đóm, bụi, bloom, ánh trăng).
- **Loot/Inventory/Crafting:** `ZimboOnlineInventory` (+UI, Hotbar 4 ô, dùng nhanh bằng double-click/chuột phải), `ZimboItemDatabase`, `ZimboItemDefinition`, `ZimboLootTable` (theo độ hiếm), `ZimboLootContainer`, `ZimboLootSurfacePoint` (Loot trên bàn/kệ theo CORE-05/M11), `ZimboWorldItem` (gộp chồng, nhãn số lượng), `ZimboNearbyItemsUI`, `ZimboRecipeBook`, `ZimboCraftingStation` (Workbench, Shift+click chế tối đa, công thức mở khóa theo cấp), `ZimboVendingMachine` (tự xuất hiện, bán đạn/đồ ăn/thuốc/vật liệu/thẻ, phá ra chỉ rơi vật liệu), `ZimboSupplyDropEvent` (tiếp tế quân dụng mỗi 12–17 phút, báo trong chat). Cây, đá, sắt vụn mọc lại theo thời gian; đèn đường phá được.
- **Xây dựng:** `ZimboOnlinePlayerBuilder` (chế độ xây B, bóng mờ xem trước, xoay R, Server xác thực vị trí), `ZimboBuildCatalog`, `ZimboBuildPalette`, `ZimboOnlineStructureStore` (sinh, lưu, đồng bộ công trình, nạp lại khi vào World), `ZimboDefenseVisual` (bẫy chông, bẫy kẹp có độ bền, Auto/Rapid/Heavy Turret tự nạp đạn từ túi người chơi gần đó), `ZimboBlockModel` (mô hình khối kiểu Blockbench dựng lúc chạy). Giường: cả đội cùng ngủ thì tua tới sáng (`ZimboSleepTransition`). Cột cờ đánh dấu có tên (`ZimboFlagNameDialog`, `ZimboFlagIndicators`).
- **Tiến trình/phần thưởng:** `ZimboOnlineXpDirector` (viên XP tự hút), `ZimboOnlineRewardDirector` (tiền + XP khi Zimbo chết), `ZimboProgressionHUD` (thẻ lật, cột sáng khi lên cấp).
- **UI:** dựng chủ yếu bằng code (`ZimboMenuUIBuilder`, `ZimboHudSkin`, `ZimboGameMenuStyle`, `ZimboMenuTransition`); HUD chính đặt sẵn trong Scene; đổi phím chính + phụ (`ZimboInputBindings`, `ZimboKeyBindingPanel`); `ZimboPlayerSettings`, `ZimboAudioSettingsUI`; chat (`ZimboChatUI`), mũi tên chỉ đồng đội (`ZimboPlayerIndicatorHUD`).
- **Phản hồi:** `ZimboSfx`/`ZimboMusic` (âm thanh và nhạc **tổng hợp bằng code**, âm 3D theo vị trí), `ZimboVfx`, `ZimboCameraShake`, `ZimboDamageNumbers`, `ZimboHitFlash`, `ZimboCameraOcclusion` (khoét tròn dither vật che giữa camera và Player), hiệu ứng va chạm theo vật liệu, đạn xuyên bụi làm lá bay.

**[QUY TẮC KHI LÀM TIẾP]**
- Di chuyển asset/script luôn kèm file `.meta` (ưu tiên `git mv`) để giữ GUID tham chiếu trong scene/prefab.
- Giá trị cân bằng nằm trong ScriptableObject/serialized field và nhiều test khẳng định giá trị chính xác (khoảng thời gian, sát thương, bán kính): đổi cân bằng thì cập nhật test cùng lúc.
- Code online: không để Client tự quyết trạng thái gameplay; xác thực trên Server, đồng bộ bằng NetworkVariable/RPC.
- Việc còn mở sau v1.0.0 (chưa chốt): HouseCell theo GDD, bản Android/iOS, cân bằng thêm. Không tự đưa thành yêu cầu hiện tại.

## 13/12/2026 — DANH MỤC TÍNH NĂNG ĐẦY ĐỦ ĐANG CÓ TRÊN `main` (v1.0.0)

**[NGUỒN]** Rà từng script runtime trên `main` (chú thích `<summary>` và code), dữ liệu `ZimboRecipeBook.asset`, `ZimboBuildCatalog.asset`, `Data/Items/Definitions`, `Data/Loot`, `Data/Enemies` và README. Mọi mục dưới đây là **[ĐÃ COMMIT]**; phần lớn đã qua playtest 08–12/12/2026 nhưng không phải mọi chi tiết đều có xác nhận riêng của người dùng. Khi mâu thuẫn với các mục lịch sử phía trên, **mục này phản ánh code hiện tại**; GDD vẫn là nguồn ý định.

### 1. Menu, phiên chơi và kết nối
- **Menu chính** (`ZimboMainMenu`, scene `ZimboMainMenu`): Play (danh sách World trên máy, tạo World mới với Seed ngẫu nhiên, xóa World có xác nhận), Multiplayer (vào bằng Join Code), Settings (tên người chơi, gán phím, âm lượng), Quit có xác nhận. Nền động (`ZimboMenuBackground`: trời đêm, sao, trăng máu, thành phố đổ nát parallax, zombie và nhân vật Idle, sương đỏ, tàn lửa), nhạc menu, chuyển màn hình mờ + trượt + nút so le (`ZimboMenuTransition`), hiệu ứng nút (`ZimboMenuButtonFX`), hộp thoại dùng chung (`ZimboMenuDialog`). Giao diện theo asset `ZimboGameMenuStyle`, prefab dựng bằng `Tools/Zimbo/Menu`.
- **Vào World = Host** (giống Minecraft): máy người chơi vừa là Server vừa có Player. Bật “Friends Can Join: Online” để mở Join Code qua **Unity Relay** (`ZimboRelayService`, UDP); lỗi Relay/StartHost thì tự mở World LAN. Bản Dedicated Server vẫn dùng `StartDedicatedServer`. Đã bỏ Join bằng IP ở menu chính.
- **Netcode** (`ZimboNetcodeBootstrap`): Server chuẩn bị World Save trước khi Start; Client khóa quyền Save; Client tự kết nối lại khi mất mạng (ngắt thủ công thì không). Màn hình Connecting/Loading, mất kết nối có thông báo và nút về menu.
- **Menu trong World** (`ZimboPauseMenu`, Esc, **World không dừng**): Host có Back to Game, Invite Friends (Join Code), Save World, Settings, Save & Quit to Title, Quit Game; Client có Back to Game, Settings, Disconnect, Quit Game.
- **Thiết lập người chơi** (`ZimboPlayerSettings`, PlayerPrefs): tên người chơi (chỉ chữ tiếng Anh, số, `-`, `_`) cũng là hồ sơ lưu túi đồ trên Server; lựa chọn mở World Online; thông tin kết nối lần trước.

### 2. Người chơi
- Di chuyển WASD trên mặt phẳng XZ, ngắm theo chuột, sprite thân 4 hướng quay về camera (`ZimboPlayerMovement`, `ZimboPlayerBodyFaceCamera`, `PlayerVisualAim`). Online: Client chỉ gửi hướng di chuyển, Server tính bằng CharacterController và giới hạn tần suất input (`ZimboOnlinePlayerMotor`).
- **Dash (Shift)** có bóng mờ afterimage; cầm súng nặng bị giảm tốc và giật lùi.
- Camera bám mượt (`ZimboCameraFollow`), tự căn Player vào vùng màn hình không bị UI che, không có zoom.
- HP (`ZimboPlayerHealth` + `ZimboOnlinePlayerHealth`): chỉ Server đổi HP; Client nhận snapshot. Phản hồi khi trúng: knockback về hướng Zimbo đang đánh, nháy trắng, viền đỏ màn hình theo độ mạnh đòn (`ZimboDamageFlash`), thanh máu trượt, rung, vệt sáng khi hồi (`ZimboPlayerHealthHUD`).
- Chết: 3 kiểu Death animation (`ZimboPlayerDeathAnimation`); màn hình chết có **Revive Here** (trả 100 tiền, hồi tại chỗ trong 5 giây) hoặc **Respawn** ở xa; rơi đồ tại chỗ chết, giữ XP/Level, giữ Bat.
- Spawn do Server chọn điểm hợp lệ trên ô Navigation, không đè công trình/Player khác, khôi phục vị trí đã lưu, chỉ cho di chuyển khi Chunk sẵn sàng (`ZimboOnlineWorldSpawnDirector`). Danh tính Player ổn định theo tên/token, tách khỏi NetworkObject ID (`ZimboOnlinePlayerBridge`).
- Đồ ăn/uống/thuốc cầm trên tay có mô hình khối 3D và hoạt ảnh đưa lên miệng (`ZimboHeldItemVisual`).
- Phím debug HP chỉ chạy trong Editor (`ZimboPlayerHealthDebugHotkeys`); overlay debug ẩn mặc định, F3 bật/tắt (`ZimboDebugOverlay`).

### 3. Vũ khí và chiến đấu
- 4 vũ khí cấu hình bằng `WeaponData` / `WeaponVisualData` / `WeaponVisualDirection`: **Bat** (15 dmg, 1.5/s, sóng cung pixel 60°), **Pistol** (20 dmg, 4/s, băng 12, 14 m), **AK** (15 dmg, 8/s, băng 30, 18 m), **Shotgun** (15×7 viên, 0.8/s, băng 2, 4.5 m, nạp từng viên + lên đạn).
- Online: Client chỉ gửi input bắn/nạp; Server xác thực trang bị, đạn, tốc độ bắn, reload, sinh đạn thật và damage (`ZimboOnlineWeaponCombat`); Client chỉ vẽ đạn hình ảnh (`ZimboOnlineCosmeticProjectile`). Không bắn khi thao tác Inventory/Hotbar hoặc khi chuột vừa rời UI mà chưa nhả.
- Tự nạp khi hết băng, tiếng bóp cò khô khi hết sạch đạn, lưu đạn trong băng. Trang bị qua Hotbar 1–4 / cuộn chuột, F6 cất/lấy vũ khí (`PlayerEquipmentVisual`, đồng bộ bằng `ZimboOnlineEquipmentBridge`).
- Đạn (`ZimboProjectile`): bay trên XZ, SphereCast, damage + knockback + kiểu chết theo WD, xuyên bụi cỏ làm lá bay (`ZimboGrassBulletPassThrough`). Collider nòng súng chống xuyên tường (`ZimboWeaponGroundCollider`). Muzzle flash theo hướng (`ZimboMuzzleFlash`).
- **Bat Wave** (`ZimboBatWaveAttack`, `ZimboBatArcWaveVisual`): sóng cung pixel quét ra ngoài, góc 0–360°, Gradient màu, gây damage khi sóng chạm, phá được vật thể/bụi cây, Live Preview trong Play Mode.
- Hiệu ứng va chạm theo vật liệu, Prefab First, Object Pool (`ZimboImpactEffects`, `ZimboImpactSurface`).
- Phản hồi chung: số sát thương bay lên (`ZimboDamageNumbers`), nháy trắng sprite (`ZimboSpriteWhiteFlash`) và model khối (`ZimboHitFlash`), rung màn hình kiểu trauma (`ZimboCameraShake`), hạt Debris/Dust/Sparkle dùng chung (`ZimboVfx`).
- Friendly Fire bật/tắt.

### 4. Zimbo AI
- 3 loại (`ZV_ZimboSmall`, `ZV_ZimboBig`, `ZV_ZimboAxe`), mọi sprite theo hướng nằm trong `ZimboEnemyVisualData`.
- **Giác quan** (`ZimboEnemyMovement`): tầm nhìn hình nón bị tường che (tùy chọn bỏ qua collider Zimbo khác), phát hiện 360° trong bán kính gần; **nghe tiếng động** (`ZimboPlayerNoiseEmitter`, `ZimboWorldNoiseSignals`): bước chân 3 m, Bat 5 m, Pistol 12 m, AK 18 m, Shotgun 20 m.
- **Hành vi**: lang thang, truy đuổi, gào gọi Zimbo gần (11 m), tìm quanh vị trí thấy cuối, đi điều tra khi bị bắn lén, bám bầy theo đồng loại đang thấy Player (không truyền tiếp cảnh báo, không lộ vị trí chính xác), đi đường partial vào phòng. Icon ❓ nghi ngờ / ❗ phát hiện có cooldown (`ZimboAwarenessIndicator`).
- **Tấn công** (`ZimboEnemyAttack`): chỉ đánh khi thấy trực tiếp, khóa hướng, kiểm tra tầm/góc ở Damage Frame, không đánh đồng loại. **Big** đập đất tạo sóng xung kích lan dần, hất Rigidbody và CharacterController (`ZimboGroundShockwave`). **Axe** đánh cận chiến hoặc ném rìu (bay → rơi → nằm đất → biến mất), mất rìu thì đánh tay không và tự đi nhặt lại (`ZimboAxeCombat`, `ZimboAxeProjectile`).
- Cào phá tường/công trình; không thể xây đè lên Zimbo.
- HP, knockback, death, biến mất (`ZimboEnemyHealth`); chỉ Server gây damage.
- **Chunk unload** (`ZimboEnemyChunkDormancy`): Zimbo tiếp tục đi bằng A* trên dữ liệu điều hướng bake theo Seed (`ZimboWorldNavigation`, `ZimboChunkNavigationData`), giữ HP/cá thể, chống nhấp nháy ngủ/thức ở ranh giới, ngắt đòn đánh, giữ trạng thái rìu, tự dọn cá thể ngủ đông lâu.
- **Spawn** (`ZimboOnlineWorldEnemySpawner`): cấu hình từng loại, mật độ cao có giới hạn hiệu năng, tăng **8% mỗi ngày**; Blood Moon ×2.5 số lượng và buff chỉ số cho mọi Zimbo đang sống, hết buff khi sáng.
- Online (`ZimboOnlineEnemyBridge`): Server chạy AI/HP/Combat/NavMesh, Client chỉ hiển thị frame sprite, nháy và thời điểm biến mất. Mục tiêu chọn từ `ZimboOnlinePlayerRegistry`.

### 5. Sinh tồn, tiến trình và kinh tế
- **Đói/Khát** (`ZimboOnlinePlayerSurvival`): giảm theo thời gian, túi càng nặng giảm càng nhanh; về 0 thì mất máu và đi chậm, viền màn hình tối dần. Băng gạc hồi ngay; đồ ăn/uống có thanh tiến độ sử dụng. Đồ tăng tốc (Energy Drink, Adrenaline).
- **Tiền**: Zimbo chết rơi một cục tiền theo tỉ lệ từng loại, tự biến mất sau thời gian (`ZimboOnlineRewardDirector`); dùng để hồi sinh tại chỗ và mua ở máy bán hàng.
- **XP** (`ZimboOnlineXpDirector`): viên XP rơi, vào tầm thì tự bay về Player, chỉ cộng khi chạm; vẽ bằng một ParticleSystem, Client mô phỏng cùng hạt giống.
- **Level và thẻ** (`ZimboOnlinePlayerProgression`, `ZimboProgressionHUD`): thanh XP, “LEVEL UP!”, cột sáng + sóng; phím U mở bảng chọn **1 trong 3 thẻ** (chuột hoặc 1–5), World không dừng. 23 thẻ theo 16 chỉ số (Damage, FireRate, ReloadSpeed, MoveSpeed, MaxHealth, HealthRegen, MagnetRange, SurvivalDrain, Armor, XpGain, CoinGain, DashCooldown, DashPower, Accuracy, ExtraProjectiles, MeleeRange): Hollow Points, Trigger Discipline, Speed Loader, Light Feet, Thick Skin, Second Wind, Scavenger, Iron Stomach, Kevlar Vest, Quick Learner, Scrounger, Juggernaut, Deadeye, Quick Step, Burst Step, Steady Aim (damage), Combat Drills, Quick Hands, Parkour Training, Field Medic, Steady Aim (độ chụm), Extra Rounds, Long Reach. Có độ hiếm theo trọng số, icon pixel riêng, khung theo độ hiếm, thẻ lật; vật phẩm “Upgrade Card” rơi lấp lánh.
- Mở khóa theo cấp: Shotgun cấp 2, AK cấp 3, Turret cấp 5, Heavy Turret cấp 8.

### 6. Vật phẩm, túi đồ và Loot
- **41 vật phẩm** (`ZimboItemDatabase`, `ZimboItemDefinition`): vũ khí (Bat, Pistol, AK, Shotgun); đạn (Pistol/Rifle/Shotgun Ammo Box và Ammo Crate); tiêu hao (Canned Food, Canned Soup, MRE Ration, Water Bottle, Energy Drink, Bandage, First Aid Kit White/Red, Painkillers, Adrenaline Shot); vật liệu (Wood, Rock, Scrap Metal, Cloth, Nails, Duct Tape, Gunpowder); công trình (Wooden/Reinforced Wall & Gate, Workbench, Spike Trap, Bear Trap, Auto/Rapid/Heavy Turret, Bed, Marker Flag); Coins; Upgrade Card.
- **Túi đồ** (`ZimboOnlineInventory`, `ZimboOnlineInventoryUI`): Tab mở, trượt từ trái; Hotbar 4 ô; kéo thả, gộp/chia chồng, thả ra World bằng kéo hoặc Q / Ctrl+Q cả chồng; dùng nhanh bằng double-click hoặc chuột phải trên Hotbar; tooltip thường và tooltip 4 thông số cho vũ khí (`ZimboItemTooltipStats`); vẫn đánh được bên ngoài vùng UI khi túi mở; báo túi đầy.
- **Đồ ở gần** (`ZimboNearbyItemsUI`, `ZimboNearbySlotView`): bảng trượt từ phải, click để nhặt hoặc kéo vào đúng ô.
- **Vật phẩm trên đất** (`ZimboWorldItem`, `ZimboWorldItemQuantityView`, `ZimboOnlineItemPickup`): Server quản lý, văng ra khi thả, tự gộp chồng, nhãn số lượng, nhặt một phần; lưu theo World kể cả khi Chunk unload.
- **Tương tác E** thống nhất (`ZimboInteractionTargeting`): chấm điểm theo khoảng cách, hướng nhìn, con trỏ chuột, bị tường che; gợi ý nổi “[E] …” khớp với phím (`ZimboInteractionPrompt`).
- **Nguồn Loot** (CORE-05/M11, `ZimboLootSourceBase`, `ZimboOnlineLootSourceStore`): **vật chứa** (`ZimboLootContainer`: thùng, hộp, tủ, Container) mở bằng E hoặc phá bằng đạn/Bat, máu theo kích thước, mở ra không bao giờ rỗng; **điểm Loot trên bề mặt** (`ZimboLootSurfacePoint`: bàn, kệ, mặt thùng) tung một lần khi Chunk tải lần đầu. Trạng thái lưu theo World, không sinh lại. Không sinh Loot ngẫu nhiên trên đất trống. Hiệu ứng mở/trúng/vỡ (`ZimboLootFeedback`).
- **7 bảng Loot** (`ZimboLootTable`, trọng số theo độ hiếm, chỉ Server Roll): Default, Food, Medical, Military, Rock, Scrap, Tree.
- **Tài nguyên**: chặt cây, đập đá, đống sắt vụn; **mọc lại theo thời gian**. Đèn đường, bụi cây, máy bán hàng phá được (đèn tắt, rơi sắt vụn).
- **Thả hàng tiếp tế** (`ZimboSupplyDropEvent`): mỗi 12–17 phút, cách một người chơi ngẫu nhiên 14–22 m, 3–5 chồng đồ quân dụng hiếm, báo hướng trong chat.
- **Máy bán hàng** (`ZimboVendingMachine`, `ZimboOnlineVendingStore`, `ZimboVendingMachineUI`): Server thỉnh thoảng đặt máy quanh người chơi; hàng ngẫu nhiên có giới hạn (đồ ăn, nước, đạn, vật tư, đôi khi thẻ nâng cấp giá cao); Server kiểm tra tiền/chỗ/khoảng cách; phá máy chỉ rơi vật liệu, không rơi hàng; lưu theo World.

### 7. Chế tạo
- **Chế tạo tay** (C, `ZimboCraftingHUD`) và **Workbench** (E cạnh bàn, `ZimboCraftingStation`, `ZimboCraftingStationUI` kiểu Minecraft: danh sách công thức bên trái, lưới 3×3 nguyên liệu, ô kết quả; Shift chế tối đa; khóa theo cấp / cần bàn). Server kiểm tra nguyên liệu và khoảng cách tới bàn; túi đầy thì thành phẩm rơi xuống đất (`ZimboOnlinePlayerBuilder`).
- **27 công thức** (`ZimboRecipeBook`), định dạng *thành phẩm — nơi chế — cấp — nguyên liệu*:
  - Tay, cấp 1: Workbench (6 Wood, 2 Scrap Metal); Bandage (2 Cloth); Wooden Wall (4 Wood); Wooden Gate (3 Wood, 1 Scrap Metal); Bat (3 Wood); Nails ×4 (1 Scrap Metal); Duct Tape (2 Cloth); Marker Flag (2 Wood, 2 Cloth).
  - Workbench cấp 1: First Aid Kit White (2 Bandage, 1 Cloth); Pistol Ammo Box ×10 (2 Scrap Metal, 1 Rock); Pistol (5 Scrap Metal, 2 Wood, 1 Duct Tape); Bed (6 Wood, 4 Cloth, 4 Nails).
  - Workbench cấp 2: Rifle Ammo Box ×10 (3 Scrap Metal, 1 Rock); Shotgun Ammo Box ×6 (3 Scrap Metal, 1 Cloth); Gunpowder ×2 (1 Rock, 1 Wood); Spike Trap (4 Wood, 6 Nails); Shotgun (8 Scrap Metal, 4 Wood, 3 Gunpowder).
  - Workbench cấp 3: Reinforced Wooden Wall (1 Wooden Wall, 3 Scrap Metal, 2 Rock); Reinforced Wooden Gate (1 Wooden Gate, 3 Scrap Metal); Bear Trap (4 Scrap Metal, 2 Nails, 1 Duct Tape); AK (12 Scrap Metal, 6 Wood, 5 Gunpowder, 3 Duct Tape); Pistol Ammo Crate (3 Pistol Ammo Box, 4 Scrap Metal, 3 Gunpowder).
  - Workbench cấp 4: First Aid Kit Red (1 First Aid Kit White, 2 Painkillers, 1 Duct Tape).
  - Workbench cấp 5: Auto Turret (10 Scrap Metal, 2 Gunpowder, 2 Duct Tape, 4 Nails); Rapid Turret (10 Scrap Metal, 4 Gunpowder, 3 Duct Tape, 5 Nails).
  - Workbench cấp 6: Adrenaline Shot (1 First Aid Kit Red, 1 Energy Drink).
  - Workbench cấp 8: Heavy Turret (18 Scrap Metal, 8 Gunpowder, 5 Duct Tape, 8 Nails).

### 8. Xây dựng và công trình
- **Chế độ xây** (B, `ZimboOnlinePlayerBuilder`): bóng mờ xanh/đỏ theo lưới, cuộn chuột đổi loại, R xoay mượt (đồng bộ), chuột trái đặt (tiêu hao 1 Item), chuột phải tháo (hoàn Item); đặt sát/chồng nhẹ được; không đặt đè Zimbo, Player hay công trình khác. Bảng chọn công trình góc phải dưới (`ZimboBuildPalette`). Chỉ một bảng lớn mở cùng lúc (`ZimboPanelGroup`).
- **12 công trình** (`ZimboBuildCatalog`): Wooden Wall, Wooden Gate, Reinforced Wall, Reinforced Gate, Workbench, Spike Trap, Bear Trap, Auto Turret, Rapid Turret, Heavy Turret, Bed, Marker Flag.
- Tường/cổng **tự nối đầu**; cổng mở/đóng bằng E; tường chỉ mất máu khi bị đánh; Zimbo cào phá được.
- **Bẫy chông**, **bẫy kẹp** có độ bền (giữ E để giương lại). **Auto / Rapid / Heavy Turret** tự bắn Zimbo trong 10 m, tự lấy đạn từ túi người chơi gần đó. Mô hình khối và hiệu ứng dựng bằng code (`ZimboDefenseVisual`, `ZimboBlockModel`).
- **Giường**: cả đội cùng ngủ thì Server tua đêm tới sáng, có màn hình mờ (`ZimboSleepTransition`); ngủ được cả khi mưa.
- **Cột cờ đánh dấu**: đặt tên khi cắm (`ZimboFlagNameDialog`), mũi tên chỉ hướng + tên tới chân cờ (`ZimboFlagIndicators`), cờ Việt Nam.
- **Lưu và đồng bộ** (`ZimboOnlineStructureStore`): Server sinh, lưu theo World, đồng bộ mọi Client, nạp lại khi vào World; công trình bị vật che sẽ được khoét nhìn xuyên.
- **[KHÁC GDD]** HouseCell (nhà theo ô, mái/vách, cửa chính, chi phí bậc thang ở các mục BB–EF) **chưa được triển khai**.

### 9. World, Chunk và lưu trữ
- **World vô hạn** ghép từ Chunk 16×16 m dựng tay, chọn theo Seed với luật kề (`ZimboWorldChunkManager`); nạp quanh **mọi** Player (bán kính 2) và giải phóng khi xa (bán kính 3). Tilemap XZ chuyển thành MeshCollider 3D theo từng Chunk (`TilemapToMeshCollider`). Cây trong Chunk dùng Rigidbody Kinematic; vật cao mảnh tự khớp collider (`ZimboAutoFitCollider`).
- Online (`ZimboWorldChunkManager.Online`, `ZimboOnlineWorldChunkReplica`): Server chọn Chunk và gửi Prefab ID; Client không tự sinh Chunk từ Seed, phải xác nhận đã dựng/đã gỡ; Server gửi lại khi chưa xác nhận.
- **Lưu World** (`ZimboWorldSaveSystem`): nhiều World độc lập (ID, Seed, file riêng) trong `Application.persistentDataPath`, ghi qua `.tmp.json` và giữ `.backup.json`; tự lưu tối đa mỗi 30 giây, khi mở menu tạm dừng, khi chuyển cửa sổ và khi thoát. Chỉ Server đọc/ghi Save. Dữ liệu lưu: vật phẩm trên đất (`ZimboOnlineWorldItemStore`), túi đồ (`ZimboOnlineWorldPlayerInventoryStore`), vị trí (`ZimboOnlineWorldPlayerPositionStore`), chỉ số sinh tồn/tiến trình (`ZimboOnlineWorldPlayerStatsStore`), công trình, nguồn Loot, máy bán hàng, thời gian World, Zimbo.

### 10. Thời gian, thời tiết và không khí
- **Đồng hồ World** (`ZimboWorldTime`, đồng bộ bằng `ZimboOnlineWorldTime`, HUD `ZimboOnlineWorldTimeHUD`): lịch Gregory đầy đủ, World mới bắt đầu **06:00 01/01/2050**; 1 ngày World = 11 phút thực.
- **Blood Moon**: một đêm mỗi tháng (ngày 14–16), trời đỏ, chữ BLOOD MOON trên HUD (`ZimboHudCallouts`), Zimbo đông và mạnh hơn.
- **Ánh sáng và thời tiết** (`ZimboDayNightWeather`, chỉ Client): bình minh cam, đêm xanh tối, Blood Moon đỏ; thời tiết đổi mỗi 6 giờ World, tính tất định từ đồng hồ nên mọi máy giống nhau: quang, nhiều mây, mưa, bão sấm chớp, sương mù.
- **Không khí** (`ZimboAtmosphere`): Bloom/độ sáng/bão hòa/Vignette theo giờ, đom đóm ban đêm (tắt khi mưa), bụi lấp lánh ban ngày, ánh trăng.
- **Nhìn xuyên vật che** (`ZimboCameraOcclusion`): khoét lỗ tròn dither trên vật giữa camera và Player (shader `Zimbo/OccluderDitherLit`), chỉ khoét vật đủ lớn, lỗ ổn định, không ảnh hưởng collider/bóng.

### 11. Giao diện, chat và âm thanh
- **HUD**: máu, đói, khát, tiền (“+$”), đạn băng/dự trữ, RELOADING, NO AMMO (`ZimboSurvivalHUD`); XP/Level; ngày giờ World; gợi ý ngắn chỉ hiện một lần không chặn input. HUD đặt sẵn trong Canvas của scene, bổ sung bằng `Tools/Zimbo/HUD`; skin sprite `ZimboHudSkin`.
- **Chat** (Enter, `ZimboOnlineChat`, `ZimboChatUI`): màu tên riêng từng Player, thông báo hệ thống (vào/rời, chết, lên cấp, tiếp tế…), chống spam, tự mờ khi không gõ, khóa điều khiển khi đang gõ.
- **Chỉ đồng đội** (`ZimboPlayerIndicatorHUD`): mũi tên ở mép màn hình kèm tên + khoảng cách, ẩn khi ở gần.
- **Gán phím** (`ZimboInputBindings`, `ZimboKeyBindingPanel`): mỗi hành động có phím Chính và Phụ, không cho trùng, lưu trên máy, khôi phục mặc định có xác nhận, chuột không đổi được. Mặc định: WASD, chuột trái bắn, Shift Dash, R nạp đạn/xoay, E tương tác, Tab túi, 1–4/cuộn Hotbar, Q/Ctrl+Q thả, C chế tạo, B xây, U thẻ, Enter chat, Esc menu.
- **Âm thanh tự tổng hợp bằng code**: `ZimboSfx` (súng, cận chiến, trúng đòn, vỡ thùng, nhặt đồ, tiền, XP, lên cấp, chế tạo, xây, sấm, chết, nút; âm 3D, giới hạn số lần phát) và `ZimboMusic` (nhạc menu La thứ 72 BPM, nhạc World u tối, cross-fade). Âm lượng nhạc/hiệu ứng dùng chung menu chính và menu tạm dừng (`ZimboAudioSettingsUI`). Dedicated Server không phát âm thanh/hiệu ứng.

### 12. Công cụ Editor và kiểm thử
- ~47 công cụ dưới `Tools/Zimbo/...`: dựng Menu/HUD, thiết lập Inventory/Item/Loot, bake NavMesh theo Chunk (`ZimboWorldNavigationBaker`, `ZimboNavMeshMeshScanner`), cài đặt World Online (`ZimboOnlineWorldInstaller`, `ZimboOnlineSceneAuthoring`), Impact/Particle, Bat Wave, Prop Forge, bóng sprite, biến thể shader che khuất, icon ứng dụng, an toàn Burst (`ZimboBurstSafety`).
- **~355 test tự động** (EditMode và PlayMode) trong `Assets/Tests`, truy cập lớp game bằng reflection; nhiều test khẳng định chính xác các giá trị cân bằng.

### 13. Chưa có / còn mở sau v1.0.0
- HouseCell theo GDD; bản Android/iOS; hệ tài khoản xác thực (token phiên hiện chỉ dựa trên tên người chơi); matchmaking/lobby. Không tự coi các mục này là yêu cầu hiện tại.

## 14/12/2026 — CẬP NHẬT TỪ `main`: PHIÊN BẢN 1.1.0 VÀ 1.2.0

**[NGUỒN]** Đối chiếu `origin/main` tới commit `e9d0a984` (tag `v1.1.0`, `v1.2.0`). Mục này bổ sung và **ghi đè** các điểm tương ứng trong “13/12/2026 — DANH MỤC TÍNH NĂNG ĐẦY ĐỦ”. Mọi mục là **[ĐÃ COMMIT]**.

### Phiên bản và kiểm tra khi kết nối
- Phiên bản hiện tại: **1.2.0** (Player Settings > Version, README, `ZimboBuildTools`). Lịch sử: 1.0.0 → 1.1.0 → 1.2.0 cùng ngày 14/12/2026.
- **Quy tắc đánh số (Semantic Versioning):** `MAJOR.MINOR.PATCH`. Đổi **PATCH** khi chỉ sửa lỗi, vẫn chơi chung được; đổi **MINOR** khi thêm tính năng/đổi dữ liệu mạng; đổi **MAJOR** khi thay đổi lớn. Khi nâng phiên bản phải sửa đồng thời Player Settings, README (badge) và `ZimboBuildTools`.
- **Chặn khác phiên bản** (`ZimboNetcodeBootstrap.NetworkProtocolVersion`): `NetworkConfig.ProtocolVersion = MAJOR * 100 + MINOR`, gán trước khi kết nối. NGO đưa giá trị này vào mã băm cấu hình nên **khác MAJOR hoặc MINOR thì bị từ chối**, cùng MAJOR.MINOR khác PATCH vẫn vào được. Bản 1.0.x dùng giá trị mặc định 0 nên cũng bị chặn. Client bị từ chối thấy thông báo rõ lý do kèm phiên bản của mình (`ZimboPauseMenu`).

### PvP / Friendly Fire (làm lại)
- Server tính trúng người chơi khác bằng `ZimboOnlinePlayerRegistry` cho **sóng Bat** và **đạn** (`ZimboBatWaveAttack`, `ZimboProjectile`, `ZimboOnlineWeaponCombat`, `ZimboOnlinePlayerHealth`), không dựa vào va chạm phía Client.
- Đòn Bat chỉ trúng mỗi người chơi **một lần** mỗi cú đánh (do sóng đòn xử lý, bỏ nhánh cận chiến riêng).
- Trúng người chơi khi PvP bật: tiếng Hit và hiệu ứng máu giống khi trúng Zimbo.
- **PvP tắt: đạn bay xuyên qua đồng đội**, không bị chặn và không gây sát thương.
- Bật/tắt bằng lệnh Admin `/pvp on|off` hoặc bảng Admin.

### Nhìn xuyên vật che (làm lại `ZimboCameraOcclusion` + shader `ZimboOccluderDither.hlsl`)
- Bán kính lỗ **cố định**, chỉ mờ dần bằng dither; dùng vị trí camera của đúng frame đang vẽ, hết nhấp nháy.
- **Độ mở lỗ dùng chung một giá trị** cho mọi vật: vật lân cận được đổi Material sẵn nhưng không điều khiển kích thước lỗ, hết hiện tượng vòng thu phóng.
- **[16/12/2026]** Dither đã bỏ, thay bằng bán trong suốt mịn: xem mục 16/12/2026 bên dưới.

### Giao diện và hiển thị
- **Màn che đen** phía sau thông báo mất kết nối khi Host thoát (`ZimboPauseMenu`).
- **Tỉ lệ màn hình khác 16:9**: mọi `CanvasScaler` chuyển sang **Expand** (menu chính, menu trong World, scene); thêm `ZimboDisplayAspectGuard`: khi toàn màn hình mà tỉ lệ độ phân giải khác tỉ lệ màn hình thật, đặt lại về độ phân giải gốc của màn hình để không bị cắt mép (chế độ cửa sổ không bị động tới).
- **Chat** (`ZimboChatUI`, `ZimboOnlineChat`): giữ lịch sử **150 tin**, khi mở chat cuộn bằng con lăn hoặc kéo thanh cuộn, tự xuống tin mới trừ khi đang cuộn lên xem tin cũ. **Thanh cuộn chỉ hiện khi đang mở chat**, ẩn bằng `CanvasGroup` vì ScrollRect (Permanent) tự bật lại thanh cuộn mỗi khung hình.

### Chế độ Admin / Sáng tạo (`Scripts/Admin/ZimboAdmin.cs`, `ZimboAdminPanel.cs`)
- Phát triển trên nhánh `feature/admin-mode`, **đã gộp vào `main`** (commit `a62847d5`).
- Server kiểm tra quyền và thực thi lệnh qua Named Message của NGO, không cần NetworkObject hay sửa Prefab. **Host luôn là Admin**; chỉ Host dùng `/op` và `/deop` (`/deop all` gỡ quyền mọi người, Host vẫn giữ). Quyền và chế độ Admin **chỉ giữ trong phiên chơi**, không lưu vào World.
- Lệnh chat bắt đầu bằng `/` (gõ `/help`): `give`, `take`, `clearinv`, `items`, `money`, `heal`, `feed`, `revive`, `kill`, `god`, `ammo`, `freebuild`, `notarget` (alias `ignore`, `invisible`), `creative` (= god + ammo + freebuild), `xp`, `level` (lên cấp có lượt chọn thẻ), `cards`, `tp`, `bring`, `time` (set HH:MM, day/noon/dusk/night/midnight, add giờ, speed, freeze/resume), `weather` (clear/cloudy/rain/storm/fog/auto, ép đồng bộ mọi máy), `bloodmoon` (start/end), `spawn`, `killzimbo`, `spawning on|off`, `supplydrop`, `pvp`, `save`, `announce`, `op`, `deop`, `admins`, `admin`. Phần lớn nhận đối tượng `[player|all]`.
- Móc vào hệ thống có sẵn: God chặn sát thương và đói/khát; vô hạn đạn không trừ đạn; xây tự do không tốn Item và không giới hạn khoảng cách; `/notarget` làm Zimbo không phát hiện, không đuổi, không đánh người chơi đó (`ZimboEnemyMovement` + cờ trong `ZimboOnlinePlayerRegistry`); tua/đóng băng giờ World (`ZimboWorldTime`); triệu hồi/giết Zimbo và tạm dừng sinh Zimbo (`ZimboOnlineWorldEnemySpawner`); thả tiếp tế ngay (`ZimboSupplyDropEvent`).
- **Bảng Admin** mở bằng **F2** hoặc `/admin`, dựng bằng code, các tab **Me, Players, Items, World, Zimbo, Build, Console**; tab Me có nút “Zimbo ignore me”, tab Players có nút Ignore cho từng người.
- Phím mở bảng đổi từ F7 sang **F2** vì F7 trùng phím căn chỉnh hướng vũ khí của `WeaponVisualDirection` (chỉ trong Editor), làm tắt `ZimboPlayerMovement` và khóa nhân vật.

### Khóa di chuyển khi mở bảng
- `ZimboInputBindings` thêm `PushUiBlock` / `PopUiBlock` (chặn bắn và phím tắt nhưng vẫn cho đi lại) và cờ `MovementBlocked`. `ZimboOnlinePlayerBridge` / `ZimboOnlinePlayerMotor` chỉ dừng di chuyển khi `MovementBlocked`.
- **Bảng chọn thẻ nâng cấp** và **bảng Admin** không còn khóa di chuyển; bảng Admin chỉ khóa khi đang gõ vào ô nhập và nhả ngay khi bỏ chọn hoặc đóng bảng.

### Ghi chú cho người làm tiếp
- Thư mục script mới: `Assets/_Project/Scripts/Admin/`. Vẫn nên tìm script theo tên lớp.
- Còn một log `[Zimbo PvP] Friendly Fire = ...` trong `ZimboOnlinePlayerBuilder` từ đợt sửa PvP; dọn khi không cần.

**[LỘ TRÌNH 14/12/2026]** Kế hoạch sau v1.2.0 đã được chủ dự án trao đổi và ghi tại mục “LỘ TRÌNH SAU v1.2.0” trong `ZIMBO_UNITY_IMPLEMENTATION_ROADMAP_V1.md`: Giai đoạn 0 phát hành itch.io và Steam để lấy phản hồi; 1.3.0 sửa lỗi + công thức Rifle/Shotgun Ammo Crate + tên trùng + giới hạn LAN; 1.4.0–1.5.0 nhà ở, điện và máy móc; 1.6.0 Zimbo mới và động vật; địa hình 2.5D làm sau cùng. Chưa có kế hoạch 2.0.

## 16/12/2026 — NHÌN XUYÊN VẬT CHE: BÁN TRONG SUỐT MỊN THAY CHO DITHER (commit `828ba833` trên `main`, chưa test trong Unity)
- Theo yêu cầu chủ dự án: vật che Player **mờ một phần (bán trong suốt)**, **không còn dạng chấm chấm** (dither đã bỏ hẳn).
- Shader `ZimboOccluderDither.hlsl` / `Zimbo/OccluderDitherLit` có thuộc tính Material `_ZimboOccluderGhost` chọn chế độ bản sao:
  - `0` vật 3D (Material chính, hàng đợi gốc): bỏ phần nằm trong vòng tròn, trước Player.
  - `1` lớp mờ của vật 3D: `ZimboCameraOcclusion.DrawGhosts` vẽ lại mỗi frame bằng `Graphics.RenderMesh` cho từng submesh (hỗ trợ static batch qua `subMeshStartIndex`), chỉ phần trong vòng, alpha blend, ZWrite tắt, hàng đợi Transparent+50 (sau Player vì Player là sprite Transparent).
  - `2` cây/sprite: cả sprite chuyển sang alpha blend ở hàng đợi Transparent, phần trong vòng mờ.
- Độ đục ở tâm vòng = `coverOpacity` (mặc định 0.35, truyền qua `_ZimboOccluderParams.w`), đục dần lên 1 ở viền nên liền mạch với phần ngoài vòng. Độ mở vòng vẫn dùng chung một giá trị (`_ZimboOccluderParams.z`) như bản sửa nhấp nháy trước.
- Thuộc tính `_ZimboOccluderGhost` nằm ngoài CBUFFER nên shader này không tương thích SRP Batcher (chỉ ảnh hưởng vài vật đang bị che). Vật 3D không có `MeshFilter` thì không bị làm mờ.

## 16/12/2026 — LÀM ĐẸP PARTICLE, HIỆU ỨNG KINH NGHIỆM VÀ ICON ĐỒNG XU (đang ở máy chủ dự án, chưa commit lên `main`, chưa test trong Unity)
- Theo yêu cầu chủ dự án: “làm lại các particle cho đẹp, làm lại các hiệu ứng kinh nghiệm nữa, icon đồng xu nữa”.
- **`ZimboVfx`** (`Scripts/Phu_UI_Building/Feedback/ZimboVfx.cs`): hạt lấp lánh hình **sao 4 cánh**, quầng sáng cộng màu (additive glow), tia lửa kéo dài theo hướng bay, bụi xoáy, mảnh vỡ đa dạng hơn. API mới: `Flash`, `Glow`, `GlowDot`, `Sparks`, `LevelUp`, `CoinBurst`, `CreateGlowSystem`.
- **Viên XP** (`Scripts/Thong_Player/Network/ZimboOnlineXpDirector.cs`): lõi sáng + quầng, màu đổi theo lượng XP; có vệt bay, chớp sáng khi chạm đất, lấp lánh khi nằm yên, nhấp nháy mượt trước khi biến mất, nổ hạt khi nhặt.
- **Lên cấp** (`Scripts/Phu_UI_Building/UI/ZimboProgressionHUD.cs`): cột sáng + sóng xung kích quanh Player; chữ “+XP” nảy (punch).
- **Đồng xu** (`Scripts/Thong_Player/Network/ZimboOnlineRewardDirector.cs`): gọi `CoinBurst` khi đồng xu biến mất; icon mới 16x16 `Art/Icon/Generated/ICON_coins.png`.
- Cần mở Unity để biên dịch và chơi thử; nếu hạt hiện màu hồng là thiếu shader/material, báo để sửa.

## 16/12/2026 — EXTRA ROUNDS BẮN HÌNH QUẠT, 12 THẺ NÂNG CẤP MỚI, GIỚI HẠN CÂN BẰNG (đang ở working tree của `main`, CHƯA commit, CHƯA biên dịch/test trong Unity)
- **Extra Rounds (hình quạt đều):** với súng 1 viên/phát, tia thứ `i` lệch góc cố định `FanAngle(i, step)` = 0, +step, −step, +2step, −2step… (1 viên đúng hướng ngắm; 2 viên: 1 thẳng + 1 lệch một bên; 3 viên: thẳng + đối xứng). `step` = `ExtraProjectileFanStep` 10° × `Mathf.Clamp(SpreadMultiplier, 0.2, 1)` nên các thẻ tăng chính xác thu hẹp góc (tối thiểu 2°). Shotgun (`projectilesPerShot > 1`) giữ tản ngẫu nhiên sẵn có, chỉ tăng số tia. Mỗi viên thêm −15% sát thương mỗi viên (`ExtraProjectileDamagePenalty`, sàn 55%). Đạn hiển thị phía Client dùng cùng công thức (`EffectiveFanStep`, `FanAngle`, `GetFanSpreadDirection` trong `ZimboOnlineWeaponCombat`, tham số `fanStep` gửi qua `PlayAttackVisualRpc`).
- **12 thẻ mới** (`ZimboUpgradeStat` 16–27, trong `ZimboOnlinePlayerProgression`): Wild Shots (+15% sát thương súng, +6° tản/bậc), Heavy Swing (+25% sát thương gậy, −8% tốc chạy/bậc), Incendiary Rounds (đốt 5 dmg/s trong 3s), Toxic Trail (lướt để lại khói độc 8 dmg/s), Blood Pact (hồi 3% sát thương gây ra), Static Charge (12% tia điện lan sang 2 Zimbo gần), Cryo Rounds (làm chậm 15% trong 2s), Executioner (+30% sát thương lên Zimbo dưới 35% máu), Adrenaline Rush (hạ Zimbo +12% tốc chạy 3s), Last Stand (+20% sát thương khi mình dưới 35% máu), Glass Cannon (+20% sát thương, −10% máu tối đa), Overclock (+15% tốc bắn, −10% tốc nạp).
- **Luồng trúng đòn (Server):** `ZimboOnlineWeaponCombat.OnEnemyHitServer` được gọi từ `ZimboProjectile.EnemyHitCallback`, đòn gậy Server và `ZimboBatWaveAttack`. Script mới trong `Thong_Player/Combat`: `ZimboBurnStatus`, `ZimboChillStatus`, `ZimboToxicCloud`, `ZimboShockArc`. Hiệu ứng đồng bộ Client qua `StatusVisualRpc`, `ChainVisualRpc`, `ToxicCloudVisualRpc`. Lướt gọi `SpawnToxicCloudServer` (`ZimboPlayerMovement`).
- **Giới hạn cân bằng** (tổng mọi thẻ): sát thương ≤ +200%, tốc bắn ≤ +90%, tốc nạp ≤ +80% (sàn x0.5), tốc chạy 0.5–1.5x (trước Adrenaline), hồi máu ≤ 2 HP/s, hút máu ≤ 10%, tỉ lệ lan điện ≤ 35%, máu tối đa sàn x0.5. Chỉnh thẻ cũ: Deadeye 0.25→0.2, Juggernaut 0.3→0.25, thẻ id `steady_aim` đổi tên hiển thị thành “Marksman” 0.1→0.08.
- **Icon:** 12 icon 16x16 `Art/UI/Cards/Card_*.png` thêm cuối mảng `ZimboHudSkin.cardIcons` (đánh chỉ số theo `ZimboUpgradeStat`).
- Cùng working tree còn các thay đổi đang làm dở thuộc việc khác (particle `ZimboVfx`, hiệu ứng kinh nghiệm `ZimboOnlineXpDirector`/`ZimboProgressionHUD`, icon đồng xu `ICON_coins.png`, font SDF) — chưa ghi nhận ở đây.
- **Việc tiếp theo:** chủ dự án mở Unity biên dịch và test; khi chạy ổn mới commit gameplay lên `main` (theo §10 quy tắc, cần xác nhận riêng).

## 16/12/2026 — MƯA THẬT TRONG MÔI TRƯỜNG VÀ BLOOD MOON ĐỔI ÁNH SÁNG SCENE (đang ở working tree của `main`, CHƯA commit, CHƯA biên dịch/test trong Unity)
- Theo yêu cầu chủ dự án: mưa và Blood Moon trước đây trông như lớp phủ màn hình; muốn mưa thật (mặt đất có vũng nước, gợn sóng giọt mưa rơi ngẫu nhiên, phản chiếu mặt nước) và Blood Moon là ánh sáng đỏ thật của môi trường.
- **Mới `ZimboRainEnvironment`** (`Scripts/Phu_UI_Building/World/`): thay hệ hạt mưa cũ (vệt dài bám camera). Giọt mưa ngắn rơi từ độ cao 10 m xuống vùng camera nhìn, có gió nghiêng, va chạm mái/cây/tường (Particle Collision World) hoặc chết đúng mặt đất; khi chạm bề mặt bắn tia nước + vòng gợn sóng nằm ngang (sub-emitter Death). Vũng nước: lưới ô 3.5 m, chọn tất định theo toạ độ ô (giống nhau mọi máy), raycast đặt trên mặt đất (bỏ nóc vật thể), to dần theo độ ướt (`Wetness`, ~30 s mưa) và khô dần sau tạnh (~120 s). Phản chiếu phẳng bằng camera phụ (ma trận gương + oblique clip, độ phân giải 0.5, lọc Point cho hợp pixel art, đảo culling qua `RenderPipelineManager`, ẩn chính vũng khi vẽ phản chiếu); bầu trời + mặt trăng phản chiếu trong vũng (trăng đỏ khi Blood Moon).
- **Mới shader `Zimbo/Puddle`** (`Resources/Shaders/ZimboPuddle.shader`): hình vũng theo nhiễu, mép pixel theo `pixelsPerUnit`, viền đất ướt sẫm, gợn sóng thủ tục mật độ theo cường độ mưa làm méo ảnh phản chiếu, có Fog. Hàng đợi 2480 (sau M_Pixel AlphaTest 2450, trước Transparent).
- **Mới `ZimboBloodMoonEnvironment`**: Directional Light phụ màu đỏ chiếu xiên (mặc định không đổ bóng), sương máu nằm ngang sát đất, tro tàn đỏ phát sáng (tắt khi mưa to).
- **Sửa `ZimboDayNightWeather`**: bỏ mục “6. Hạt mưa” cũ, thay bằng 2 công tắc tự gắn 2 component trên vào đèn khi Play; Blood Moon nhuộm ambient Scene sang đỏ (`bloodMoonAmbient*`) và thêm sương đỏ mỏng (`bloodMoonFog*`); public `RainLevel`, `CloudLevel`, `BloodLevel`, `NightLevel`, `LightTint`; static `DebugBloodMoonOverride`.
- **Sửa `ZimboAtmosphere`**: đêm Blood Moon thay màu lọc xanh ban đêm bằng `bloodMoonFilter` nhẹ và Bloom ngả đỏ (không còn triệt tiêu ánh đỏ).
- **Sửa `ZimboWorldManagerEditor`**: thêm “Ép Blood Moon” (Theo lịch/Tắt/Bật) và dòng Mưa/Độ ướt/Blood để test.
- Không đụng `ZimboVfx` (hai component tự tạo vật liệu hạt riêng), shader nhìn xuyên vật che, code vũ khí/nâng cấp.
- **Rủi ro chưa kiểm:** `GL.invertCulling` với Render Graph của URP 17 (nếu vật 3D trong vũng bị lộn mặt thì cần đổi cách); va chạm hạt mưa tốn hiệu năng (có thể tắt `dropCollision`); `surfaceMask` mặc định Default Raycast Layers.
- **Việc tiếp theo:** chủ dự án mở Unity, Window World Manager → Ép thời tiết Rain/Storm và Ép Blood Moon = Bật để xem; khi chạy ổn mới commit gameplay lên `main` (theo §10 quy tắc, cần xác nhận riêng).

## 16/12/2026 — VẬT CHE TRONG VÒNG NHÌN: CHỈ HIỆN MẶT GẦN NHẤT (commit `f44a8ea9` trên `main`)
**Trạng thái:** **[ĐÃ COMMIT]** `f44a8ea9` trên `main` (chưa push) · C# biên dịch bằng `dotnet build` không lỗi · **[CHƯA TEST]** trong Unity · chưa có xác nhận của người dùng.
- Người dùng phản hồi bản `828ba833`: trông vẫn như xuyên 100%; muốn vật cản **giảm alpha** nhưng **chỉ thấy mặt phía trước**, không thấy các mặt khác của vật / nhiều lớp mờ chồng lên nhau.
- Lớp mờ của vật 3D giờ vẽ hai lượt bằng `Graphics.RenderMesh`: chế độ `3` (`_ZimboOccluderGhost = 3`, `_ZimboColorMask = 0`, ZWrite bật, hàng đợi Transparent+49) chỉ ghi độ sâu phần trong vòng của mọi vật che; sau đó chế độ `1` (Transparent+50, ZWrite tắt, ZTest LEqual) mới tô màu bán trong suốt. Kết quả: chỉ mặt gần camera nhất được tô, giữa các vật che cũng chỉ vật gần nhất hiện.
- Shader `Zimbo/OccluderDitherLit` thêm thuộc tính `_ZimboColorMask` (mặc định 15) dùng cho `ColorMask` của pass ForwardLit.
- `coverOpacity` mặc định tăng từ 0.35 lên **0.55** (độ đục ở tâm vòng).
- **Cách kiểm tra:** đứng sau hàng rào / nhà / tường: trong vòng tròn vật cản phải mờ một phần (không trống hẳn), chỉ thấy mặt trước, không thấy mặt sau hay nội thất chồng mờ; Player vẫn nhìn thấy được. Nếu vẫn trống hẳn: gửi Console và tên vật đang che.

## 16/12/2026 — BLOOD MOON CHỈ DÙNG ÁNH SÁNG THẬT, SỬA VŨNG NƯỚC NHẤP NHÁY/KHÔNG KHÔ, BÓNG MÂY TRÔI (working tree của `main`, CHƯA commit, CHƯA test Unity)
- Theo phản hồi chủ dự án: Blood Moon không muốn hậu kỳ giả; vũng nước nhấp nháy và hết mưa vẫn không khô; Nhiều mây chưa khác biệt, muốn bóng mây trên đất, trời nắng sáng và chân thật hơn.
- **`ZimboAtmosphere`**: bỏ `bloodMoonFilter`/`bloodMoonBloomTint`; đêm Blood Moon màu lọc hậu kỳ về trung tính, Bloom giữ màu gốc. Màu đỏ chỉ đến từ ánh sáng Scene (đèn trăng đỏ `ZimboBloodMoonEnvironment` tăng 0.9→1.4, ambient đỏ, sương đỏ, màu Directional Light).
- **Vũng nước (`ZimboRainEnvironment` + `Zimbo/Puddle`)**: mỗi ô chỉ dò mặt đất một lần rồi lưu (so với điểm thấp nhất của 5 tia dò), giới hạn 96 vũng ưu tiên gần camera (trước đây cắt theo thứ tự duyệt ô nên tập vũng ở mép đổi liên tục); ảnh phản chiếu lọc Bilinear thay Point; Stencil bit 64 để chỗ hai vũng chồng nhau chỉ tô một lần. Khô nhanh hơn: ướt 20 s, khô 35 s; vũng co lại tới biến mất.
- **Bóng mây (`ZimboDayNightWeather` mục 6)**: Light Cookie trên Directional Light, texture nhiễu lặp 128x128 sinh bằng code, độ che phủ theo mức mây (quang 0.12 → u ám 0.92), trôi theo gió (`lightCookieOffset`). Trời quang ban ngày: nắng x1.25, hơi ấm, ambient x1.12; u ám: ambient x0.85.
- **Rủi ro chưa kiểm:** bóng mây chỉ hiện trên vật liệu URP Lit (shader tự viết như `ZimboPixelLitAlpha` của nhân vật không nhận Cookie); cần URP Asset cho phép Light Cookies.

## 16/12/2026 — TIA LỬA NÒNG SÚNG CHO HOST, ICON ĐỒNG XU V2, ĐỒNG BỘ UI (working tree của `main`, CHƯA commit, CHƯA test Unity)
**Trạng thái:** C# biên dịch bằng `dotnet build Assembly-CSharp-Editor.csproj` không lỗi · **[CHƯA TEST]** trong Unity · **[CHƯA COMMIT]** trên `main` · chưa có xác nhận của người dùng.
- **Nguyên nhân tia lửa nòng súng không hiện:** hiệu ứng vẫn còn đủ (`ZimboMuzzleFlash`, 4 prefab `PF_MuzzleFlash_*`, `ZimboWeaponMuzzles.asset`, `enableMuzzleFlash = 1`), nhưng chỉ được tạo trong `PlayAttackVisualRpc` khai báo `[Rpc(SendTo.NotServer)]` → host (kể cả chơi một mình) không bao giờ chạy, chỉ client thuần mới thấy. Phụ: material `M_Pixel_Emission` là URP/Lit với `_BaseMap` trống nên sprite có thể hiện thành khối cam đặc; đèn quá yếu (0.2 / range 1).
- **Sửa:** `ZimboOnlineWeaponCombat` — trong khối `if (IsClient)` cạnh `ZimboSfx.PlayAttack` phía server thêm `if (!melee && enableMuzzleFlash) SpawnClientMuzzleFlash(aim, face)`; RPC vẫn `SendTo.NotServer`.
- Material mới `Art/Material/M_MuzzleFlash.mat` (shader URP `2D/Sprite-Unlit-Default`, có pass `UniversalForward`), 4 prefab `PF_MuzzleFlash_*` chuyển sang material này; `M_Pixel_Emission` giữ nguyên (đạn `PF_AK/Pistol/Shotgun_Projectile` vẫn dùng). Point Light trong prefab: Intensity 2.5, Range 3.5, màu (1, 0.7, 0.3).
- `ZimboMuzzleFlash.Initialize` cuối hàm thêm `ZimboVfx.Flash` + `ZimboVfx.Sparks` (6 hạt theo hướng ngắm trên mặt phẳng ngang) + `ZimboVfx.Glow` (khói nhẹ).
- **Icon đồng xu v2:** thay `Art/Icon/Generated/ICON_coins.png` (16x16, 273 B), giữ `.meta`. Bản cũ chưa commit (6109 B) sao lưu tại `_backup_2026-12-16/ICON_coins.before.png` ở gốc repo (ngoài `Assets`, chưa track).
- **Đồng bộ UI:**
  - Font pixel `pixelpro-2p SDF` (qua `ZimboHudSkin.Load().damageFont`) cho `ZimboAdminPanel` và `ZimboBuildPalette` thay vì rơi về LiberationSans; chữ "x12" duy nhất còn dùng `Pixels SDF` trong `Resources/UI/ZimboInventoryUI.prefab` chuyển sang `pixelpro-2p SDF`.
  - `ZimboBuildPalette`: nền dùng `skin.panel` (9-slice, `panelScale` 5); thiếu skin giữ nền phẳng.
  - `ZimboInteractionPrompt` ("[E] Open…"): nền `skin.panel` và ô phím `skin.craftCell`, cùng tỉ lệ 2.5 (nhãn chỉ cao ~72 px; craftCell 21 px x 2.5 ≈ ô 52 px); thiếu skin giữ kiểu Menu.
  - `ZimboHudSkin` thêm hằng số `ButtonScale = 4` và `ThumbCellScale = 2.5`. Nút `skin.button` ở Crafting HUD / Crafting Station / Vending đổi 3 → `ButtonScale`; ô lớn Crafting Station (lưới 4, kết quả 5) → `skin.panelScale`; ô nhỏ danh sách công thức → `ThumbCellScale`.
  - **Bỏ qua (có lý do):** ô nhỏ 54–56 px không lên tỉ lệ 5 (viền 5 px x 5 che hết icon); thanh "use" và dòng chỉ số phụ của Survival HUD (khung `BuildBar` có icon đói/khát/XP bên trái, không hợp; cần vẽ khung riêng); màu FX nút Vending/Crafting giữ vì là màu chữ tối trên nút sáng, đổi sang vàng sẽ khó đọc.
- **Bắt buộc để thấy thay đổi UI:** chạy `Tools/Zimbo/HUD/Dựng lại HUD trong Scene (xóa bản cũ)` (Build palette, Crafting, Vending, Survival HUD) và `Tools/Zimbo/Menu/Dựng lại Prefab Menu (sau khi sửa Style)` (nhãn nhắc phím). Admin panel dựng lúc chạy nên có hiệu lực ngay.
- **Rủi ro chưa kiểm:** tia lửa dùng shader Unlit, sorting vẫn 0 trong hàng Transparent — có thể bị súng/nhân vật che (nếu có, cho `ConfigureSorting` dùng sortingOrder của vũ khí + 1); súng AK bắn nhanh làm đèn nháy liên tục, giảm Intensity nếu chói.

## 16/12/2026 — CÔNG TRÌNH MỚI, QUẶNG, ĐỘNG VẬT, BẾP/LÒ NUNG VÀ HỆ ĐIỆN (working tree của `main`, CHƯA commit, CHƯA test Unity)
**Trạng thái:** `dotnet build` không lỗi với `Assembly-CSharp.csproj`, `Assembly-CSharp-Editor.csproj`, `Tests.csproj`, `ZimboEditorTests.csproj` (11 file `.cs` mới được thêm tay vào `Assembly-CSharp.csproj`; Unity tự sinh lại csproj) · **[CHƯA TEST]** trong Unity · **[CHƯA COMMIT]** trên `main` · chưa có xác nhận của người dùng.
- **Yêu cầu của chủ dự án (15/12, nguyên văn ý):** thêm cối xoay gió, quặng kim loại, lò nung, tủ lạnh, động vật hoang và nguyên liệu mới; bàn bếp chế biến đồ ăn sống thành chín, đồ nằm trong bếp chờ thời gian; thiết bị điện phải nối dây với cối xoay gió; dây không đặt ra mà chỉ hiện trong chế độ nối dây, có độ dài tối đa, cần cột điện để nối tiếp.
- **Item mới (22, `Data/Items/Definitions/ITM_*.asset`, icon pixel 16x16 `Art/Icon/Generated/ICON_*.png`, đã thêm vào `ZimboItemDatabase.asset`):** `material.ore_copper/ore_iron/ore_gold/coal`, `material.ingot_copper/ingot_iron/ingot_gold`, `material.copper_wire`, `material.leather`, `material.animal_fat`; `consumable.raw_meat` (đói 10) → `consumable.steak` (đói 45, +12 máu); `consumable.raw_rabbit` (đói 7) → `consumable.roast_rabbit` (đói 32, +8 máu); `consumable.cold_water` (khát 60, +8 máu); công trình `building.cooking_stove/furnace/windmill/power_pole/fridge/electric_lamp/electric_stove`.
- **Bảng Loot mới (`Data/Loot/`):** `LT_OreCopper/OreIron/OreGold/OreCoal`, `LT_AnimalDeer/AnimalRabbit/AnimalBoar` (thịt sống, da, mỡ).
- **Máy móc = công trình thường** trong `ZimboOnlineStructureStore` (`ZimboDefenseKind` thêm `CookingStove=8 … ElectricStove=14`, mô hình khối dựng bằng code ở `Machines/ZimboMachineVisual.cs`, gọi từ `ZimboDefenseVisual.Create`). 7 piece mới cuối `Resources/ZimboBuildCatalog.asset` (prefab trống, `defense` 8–14) nên tự có trong Build Palette, máu, phá/tháo như công trình cũ.
- **`Machines/ZimboOnlineMachineStore.cs`** (tự tạo, `IZimboWorldSaveParticipant` key `network.online-machines`): giữ ô đồ, nhiên liệu, dây điện; chạy trên Server theo giây thực, **không phụ thuộc Chunk** (đồ vẫn chín khi đi xa); lưu vào World Save nên tải lại World chạy tiếp (không tính bù thời gian lúc Server tắt). Đồng bộ bằng named message `Zimbo.Mach.*` (Hello/Status/Open/Close/Contents/Put/Take/Wire/Notice). Máy bị phá/tháo: đồ trong máy rơi ra đất, dây nối vào nó bị gỡ.
- **Chế biến (`Resources/ZimboMachineConfig.asset`):** Bếp củi 4 ô, Lò nung 3 ô, Tủ lạnh 8 ô, Bếp điện 4 ô (nhanh x1.25). Cả ô chín cùng lúc, mỗi món thêm +25% thời gian. Công thức: Raw Meat→Steak 20 s, Raw Rabbit→Roast Rabbit 15 s; Copper/Iron/Gold Ore→Ingot 25/35/45 s, Wood→Coal 20 s; Water Bottle→Cold Water 60 s (tủ lạnh có điện; tủ lạnh nhận mọi item để cất). Nhiên liệu Bếp củi/Lò nung: Wood 30 s, Coal 90 s, Animal Fat 45 s.
- **Hệ điện:** Cối xoay gió 100 W x hệ số gió (đọc `ZimboDayNightWeather.CurrentWeather`, không sửa file đó: quang 0.8, mây 1, mưa 1.3, bão 1.8, sương 0.6). Tủ lạnh 40 W, Đèn 15 W (chỉ khi đêm hoặc mưa/bão), Bếp điện 120 W (chỉ khi đang nấu). Server tính lưới bằng BFS trên các dây, chia điện theo id công trình tăng dần (máy đặt trước ưu tiên). Dây tối đa **10 m** mỗi đoạn (đo ngang giữa chân hai công trình), Cột điện tối đa 8 dây, máy khác 3 dây, tầm với khi nối 14 m.
- **Chế độ nối dây (`Machines/ZimboWireMode.cs`, phím mới `ZimboInputAction.WireMode = 16`, mặc định V, tên "Wiring Mode"):** chỉ khi bật mới thấy dây (LineRenderer võng) và quả cầu điểm nối (vàng = có điện, xám = không, xanh = đang chọn). Click trái điểm nguồn → click điểm đích để nối (điểm vừa nối thành đầu dây tiếp theo để kéo liên tục); dây xem trước xanh/đỏ kèm "x.x / 10 m"; chuột phải: hủy chọn, hoặc gỡ dây dưới con trỏ, hoặc gỡ mọi dây của điểm đang trỏ. V/Esc thoát (dây ẩn). Trong chế độ này không bắn được nhưng vẫn đi lại (`PushUiBlock`); Esc không mở Pause cùng frame.
- **Bảng máy (`Machines/ZimboMachineUI.cs`, dựng bằng code):** [E] cạnh Bếp/Lò/Tủ lạnh/Bếp điện; ô có thanh tiến độ, ô Nhiên liệu có thanh lửa; hàng "trong túi" liệt kê nguyên liệu/nhiên liệu bỏ vào được (trái = cả chồng, phải = 1); click ô trong máy để lấy ra. [E] vào Cối xoay gió/Cột điện/Đèn: hiện thông báo trạng thái lưới.
- **Mỏ quặng (`Wild/ZimboOreNodeSpawner.cs`):** mỗi Chunk 1–3 mỏ (đồng 5, sắt 4, than 4, vàng 1.2 theo trọng số), vị trí **tất định** từ tọa độ Chunk + collider có sẵn trong Chunk prefab (không dùng seed vì Client không có seed), nên Server và Client tự sinh giống nhau. Mỗi mỏ là `ZimboLootContainer` (Break) ID thủ công `ore_<i>` → dùng nguyên hệ Loot: đập bằng gậy/đạn, rơi theo bảng Loot, lưu trạng thái vỡ, mọc lại sau 10/12/8/20 phút. Thêm API: `ZimboLootSourceBase.ConfigureRuntimeSource`, `ZimboLootContainer.ConfigureRuntime`, `ZimboWorldChunkManager.CollectLoadedChunks`, `ZimboOnlineWorldChunkReplica.CollectClientChunks`.
- **Động vật hoang (`Wild/ZimboWildAnimalDirector.cs`, `ZimboWildAnimal.cs`, `Resources/ZimboWildConfig.asset`):** Server sinh hươu/thỏ/lợn rừng cách người chơi 18–32 m, tối đa 10 con, 4 con quanh mỗi người, biến mất khi xa > 55 m; **không lưu Save**, tách hẳn khỏi hệ sinh Zimbo. Lang thang, thấy người trong 10/6 m thì chạy; lợn rừng trong 7 m lao vào húc 12 sát thương (nghỉ 1.8 s). Server di chuyển bằng NavMesh (dự phòng Physics), gửi snapshot `Zimbo.Wild.Snap` 10 lần/giây cho Client. Collider là Trigger (không chặn người chơi), trúng đạn (`ZimboProjectile`) và đòn cận chiến (`ZimboOnlineWeaponCombat.ApplyServerMeleeToLootContainers`) → `ApplyDamageServer`. Chết rơi đồ theo bảng Loot.
- **Công thức Workbench (cuối `Resources/ZimboRecipeBook.asset`, đều `requiresStation`):** Cooking Stove (cấp 1: 8 Rock, 4 Wood, 2 Scrap), Furnace (2: 14 Rock, 4 Wood, 2 Scrap), Copper Wire x4 (2: 1 Copper Ingot), Windmill (4: 10 Wood, 4 Iron Ingot, 6 Copper Wire, 2 Cloth), Power Pole (4: 4 Wood, 2 Copper Wire), Electric Lamp (4: 2 Copper Wire, 1 Iron Ingot, 1 Scrap), Fridge (5: 6 Iron Ingot, 4 Copper Wire, 1 Gold Ingot, 2 Leather), Electric Stove (6: 4 Iron Ingot, 6 Copper Wire, 1 Gold Ingot), Cloth x2 (1: 1 Leather). Tổng 36 công thức (Crafting Station tối đa 40 dòng).
- **File sửa:** `ZimboDefenseVisual`, `ZimboOnlineStructureStore` (`CollectMachines/TryGetMachine/MachineVisual/CollectMachinesNear`), `ZimboInteractionTargeting` (`Kind.Machine`), `ZimboInteractionPrompt`, `ZimboOnlineItemPickup`, `ZimboInputBindings`, `ZimboPauseMenu`, `ZimboOnlinePlayerBuilder` (tự tạo 3 hệ mới ở `OnNetworkSpawn`, bóng mờ bỏ đèn/hiệu ứng máy), `ZimboProjectile`, `ZimboOnlineWeaponCombat`, `ZimboLootContainer`, `ZimboLootSourceBase`, `ZimboWorldChunkManager`, `ZimboOnlineWorldChunkReplica`, `ZimboItemDatabase.asset`, `ZimboBuildCatalog.asset`, `ZimboRecipeBook.asset`. Không đụng Camera Occlusion, Rain/Blood Moon, DayNightWeather, Atmosphere, Puddle, ZimboVfx, icon đồng xu; không đổi phiên bản.
- **Cách test trong Unity:** Host → F2 (Admin) phát `building.*`, `material.ingot_*`, `material.copper_wire`, `consumable.raw_meat`, `material.coal`… → B đặt máy. Bếp củi: E, bỏ Wood vào ô Nhiên liệu, bỏ Raw Meat → chờ ~20 s ra Steak (đi xa rồi quay lại vẫn chín). Điện: đặt Cối xoay gió + Cột điện + Tủ lạnh/Đèn, V → click nối từng đoạn (thử đoạn > 10 m bị báo cần Cột điện), E vào tủ lạnh thấy "Powered"; đổi thời tiết bão thấy W tăng. Đi khám phá: thấy mỏ quặng trên đất, đập ra quặng; gặp hươu/thỏ/lợn, bắn hạ nhặt thịt. Thử Client thứ hai: mỏ cùng vị trí, động vật di chuyển mượt.
- **Rủi ro chưa kiểm:** mô hình/collider máy và động vật chưa xem trong Unity (tỉ lệ có thể cần chỉnh); mỏ chỉ tránh collider có sẵn trong Chunk prefab — có thể mọc chồng lên công trình người chơi đã xây trước đó (hệ Loot hoãn hồi sinh nếu bị công trình chặn); nếu NavMesh không phủ hết Chunk thì động vật ít sinh; Shader `Sprites/Default` của dây phải có trong build; động vật không lưu Save (tải lại World sinh mới); chưa có XP khi săn.

## 16/12/2026 — SÚNG TỰ ĐỘNG NHẬN ĐẠN CRATE, ICON RIÊNG TỪNG LOẠI SÚNG TỰ ĐỘNG, GIẢM/GIÃN SINH ZIMBO, TĂNG ĐỘNG VẬT, ADMIN SINH ĐỘNG VẬT (working tree của `main`, CHƯA commit, CHƯA test Unity)
**Trạng thái:** `dotnet build` không lỗi với `Assembly-CSharp.csproj` và `Assembly-CSharp-Editor.csproj` · **[CHƯA TEST]** trong Unity · **[CHƯA COMMIT]** trên `main` (working tree đang lẫn thay đổi chưa commit của các mục 16/12 trước) · chưa có xác nhận của người dùng.
- **Yêu cầu của chủ dự án (16/12, nguyên văn):** "sửa lại các súng tự động đặt ra nó đang bị chỉ lấy loại đạn của box chứ không lấy của crate, icon súng cũng đang bị giống nhau. giảm zimbo lại tôi lấy có con vừa chết nó lại spawm ngay mà nó spawn gần player tôi muốn tăng phạm vi spawm, có thời gian giữa các lần spawn. tăng tỉ lệ xuất hiện động vật. admin cũng chưa có spawm động vật nữa."
- **Nguyên nhân lỗi đạn súng tự động:** `ZimboOnlineStructureStore` nạp đạn (giữ E: `TryLoadTurretServer`; tự nạp khi người chơi đứng trong 4 m: `TryAutoReloadTurret`) chỉ đếm/trừ đúng một ID `turretAmmoItemId = "ammo.box_blue"`, nên `ammo.crate_blue` (Pistol Ammo Crate, cùng `ZimboAmmoType.Pistol`) không bao giờ được lấy.
- **Sửa:** thêm field `turretAmmoType` (mặc định `Pistol`) và hàm Server `TakeTurretAmmoServer`: duyệt `ZimboItemDatabase.Items`, lấy mọi vật phẩm `IsAmmo` cùng `AmmoType` (Box và Crate) tới khi đầy băng (`turretCapacity` 60). `turretAmmoType = None` thì quay về cách cũ theo `turretAmmoItemId`. Thông báo thiếu đạn: "No Pistol Ammo to load". Mô tả `ITM_auto_turret` ghi "(Box or Crate)". Chạy trên Server nên đúng cả multiplayer.
- **Nguyên nhân icon giống nhau:** `ITM_auto_turret`, `ITM_rapid_turret`, `ITM_heavy_turret` cùng trỏ một sprite `ICON_auto_turret.png` (guid `6af66cb7…`). **Sửa:** tạo 2 icon pixel 16x16 mới cùng phong cách: `Art/Icon/Generated/ICON_rapid_turret.png` (thân xanh dương, 2 nòng mảnh; guid `90b959df48bb485cbc2c15080eb63e32`) và `ICON_heavy_turret.png` (thân đỏ cam to, nòng dày; guid `1792b506696746848cfd399ffd3c04e3`), `.meta` chép từ icon auto turret; gán vào 2 item tương ứng. Auto Turret giữ icon xanh lá cũ.
- **Sinh Zimbo (`ZimboOnlineWorldEnemySpawner` + giá trị trong Scene `ZimboOnlineWorld.unity`, Scene ghi đè code nên sửa cả hai):**
  - Trước: mục tiêu mỗi người = 12 × 1.6 × 1.8 ≈ 35 con, trần 64, cứ ~0.8 s sinh tối đa 5 con, khoảng cách sinh 6–15 m, bán kính đếm 15 m → con vừa chết là có con khác ngay sát người chơi.
  - Sau: `targetEnemiesPerPlayer` 8, `populationScale` 1, `survivalPressure` 1, `spawnRateScale` 1, `survivalSpawnSpeed` 1, `spawnInterval` 6 s, `maximumSpawnsPerCycle` 1, `survivalSpawnsPerCycle` 1, `minimumWorldCap` 20, `survivalWorldCap` 30 (trần thực tế 30, `performanceCap` 64 giữ), `minimumSpawnDistance` 20 m, `maximumSpawnDistance` 30 m, `populationRadius` 34 m. Ban ngày ~8 con/người, đêm ×1.4, Blood Moon ×2.5, tăng theo ngày như cũ.
  - Field mới mục "3c": `minimumSecondsBetweenSpawns` 5 s (khoảng cách tối thiểu giữa hai lần sinh tự nhiên) và `respawnDelayAfterDeath` 20 s (một Zimbo chết → lùi lần sinh kế tiếp ít nhất 20 s; `NoticeEnemyDeaths`, cờ `EnemyRecord.deathNoticed`). Blood Moon chia cả hai cho `bloodMoonSpawnSpeed` (2).
  - Khoảng cách tối thiểu kiểm tra với **mọi** người chơi (`IsTooCloseToAnyPlayer`, có sẵn). Vùng Chunk tải `loadRadius` 2 × 16 m nên tối đa 30 m vẫn nằm trong Chunk đã tải.
  - Admin `/spawn` vẫn sinh 3–9 m quanh người được chọn, không chịu thời gian chờ.
- **Động vật (`Resources/ZimboWildConfig.asset` + mặc định `ZimboWildConfig.cs`):** `maxAnimals` 10 → 20, `maxAnimalsPerPlayer` 4 → 8, `spawnInterval` 6 → 3 s. `ZimboWildAnimalDirector.TrySpawn` không bỏ lượt nữa khi người chơi được chọn ngẫu nhiên đã đủ con: thử lần lượt người chơi khác.
- **Admin sinh động vật:**
  - `ZimboWildAnimalDirector.AdminSpawnServer(ZimboAnimalSpecies? species, Vector3 center, int count, out string error)` (sinh 3–8 m quanh điểm, bỏ qua giới hạn số lượng, null = ngẫu nhiên theo trọng số) và `AdminClearServer(center, radius)`; tách hàm chung `SpawnAnimalServer`.
  - Lệnh chat mới trong `ZimboAdmin`: `/animal [deer|rabbit|boar|random|list] [count] [player]` (bí danh `/spawnanimal`, `/animals`; nhận cả tên hiển thị, ví dụ `wildboar`) và `/killanimals [radius]` (bí danh `/clearanimals`).
  - `ZimboAdminPanel` tab **Zimbo**: mục mới "Wild animals near the selected target" — nút Random, Deer, Rabbit, Wild Boar (lấy từ `ZimboWildConfig.Species`, dùng ô Count phía trên và người nhận đang chọn) cùng "Remove all animals" / "Remove within 25 m".
- **File sửa:** `Scripts/Phu_UI_Building/Network/ZimboOnlineStructureStore.cs`, `Scripts/Huan_ZimboAI/Network/ZimboOnlineWorldEnemySpawner.cs`, `Scripts/Phu_UI_Building/Wild/ZimboWildAnimalDirector.cs`, `Scripts/Phu_UI_Building/Wild/ZimboWildConfig.cs`, `Scripts/Admin/ZimboAdmin.cs`, `Scripts/Admin/ZimboAdminPanel.cs`, `Scenes/ZimboOnlineWorld.unity` (chỉ 13 giá trị của Spawner), `Resources/ZimboWildConfig.asset`, `Data/Items/Definitions/ITM_auto_turret/rapid_turret/heavy_turret.asset`; file mới `Art/Icon/Generated/ICON_rapid_turret.png(.meta)`, `ICON_heavy_turret.png(.meta)`.
- **Cách test trong Unity:** (1) F2 → Items phát `ammo.crate_blue` (không có box), đặt Auto/Rapid/Heavy Turret, đứng cạnh giữ E hoặc đứng gần khi hết đạn → phải nạp được, crate giảm số viên. (2) Mở túi/Build Palette: 3 súng tự động 3 icon khác nhau. (3) Chơi bình thường: Zimbo xuất hiện xa ≥ 20 m, giết một con thì ≥ 20 s sau mới có con mới; ít hơn trước rõ rệt. (4) Đi khám phá thấy nhiều động vật hơn. (5) F2 → tab Zimbo → mục Wild animals → bấm Deer/Rabbit/Wild Boar; hoặc chat `/animal boar 3`. Thử với Client thứ hai.
- **Rủi ro chưa kiểm:** nếu thấy quá ít Zimbo có thể tăng `targetEnemiesPerPlayer` hoặc giảm `respawnDelayAfterDeath` trong Inspector; Rapid/Heavy Turret vẫn dùng chung đạn Pistol (chưa có yêu cầu đổi loại đạn theo từng súng); tab Zimbo dài thêm 3 hàng — nếu tràn khung trên màn hình nhỏ cần thêm cuộn.
- **Ghi chú nhánh:** nhánh `ai-context` cục bộ đang có commit chưa push `4fa84e50` (mục "sửa sprite vẽ sai thứ tự gần vùng xuyên thấu", ở worktree của phiên khác) và đã lệch với `origin/ai-context`; mục này được commit thẳng trên `origin/ai-context`, commit `4fa84e50` cần được rebase lên trước khi push.

## 16/12/2026 — SỬA PHẢN CHIẾU/VŨNG NƯỚC, ĐỘNG VẬT CHỈ CHẠY KHI BỊ DỌA, SÓNG BAT GÂY SÁT THƯƠNG Ở SERVER, SÚNG TỰ ĐỘNG NHẬN ĐẠN RIÊNG QUA Ô ĐẠN [E], ICON SÚNG ĐÚNG MÀU, UI DÙNG SKIN GAME (working tree của `main`, CHƯA commit, CHƯA test Unity)
**Trạng thái:** `dotnet build` không lỗi với `Assembly-CSharp`, `Assembly-CSharp-Editor`, `Tests`, `ZimboEditorTests` (file mới `ZimboTurretAmmoUI.cs` được thêm tay vào `Assembly-CSharp.csproj`; Unity tự sinh lại) · shader `Zimbo/Puddle` chưa biên dịch được ngoài Unity · **[CHƯA TEST]** trong Unity · **[CHƯA COMMIT]** trên `main` (working tree vẫn lẫn thay đổi chưa commit của các mục 16/12 trước) · chưa có xác nhận của người dùng.
- **Yêu cầu của chủ dự án (16/12, nguyên văn):** "giao diện chưa đồng bộ assets của game các panel m chưa dùng đúng asset game đang dùng. phản chiếu dưới nước đang bị khi đứng yên thì nó phản chiếu ở góc độ khác mà di chuyển thì nó lại phản chiếu ở góc độ khác, động vật luôn chạy sao bắt, phải cho nó lại gần, chỉ tiếng động hoặc quá gần hoặc sát thương thì nó mới chạy. tôi thấy bat của tôi nó lại bị sóng sát thương không gây cho đối tượng. tại sao cứ làm sai là sao. icon súng cũng bị khác màu với súng thật. tôi muốn mỗi súng nhận các loại đạn khác nhau và các nó bắn cũng theo loại đạn đó, và súng không tự nạp đạn khi player lại gần mà player ấn e để mở ô đạn của súng và đặt đạn vào, đạn súng lục thì bắn từng viên, đạn ak thì bắn liên tục được, shotgun thì ngắn và loe nhiều tia." Bổ sung: "các vũng nước khi chồng nhau nó không gợp lại với nhau mà nó lại là 2 mảng nhấp nháy chồng nhau".
- **Diễn giải "súng":** là 3 súng tự động đặt ra (Auto/Rapid/Heavy Turret) vì chỉ chúng có cơ chế tự nạp khi người chơi lại gần (`TryAutoReloadTurret`) và icon riêng; súng cầm tay của Player đã có sẵn bắn tự động/từng viên theo `WeaponData`.
- **Phản chiếu nước — nguyên nhân:** mặt gương của camera phản chiếu dùng `groundY` dò bằng tia nhìn camera và nội suy mỗi frame (`UpdateFocus`); khi di chuyển tia trúng bề mặt khác (cỏ, vỉa hè, đồ vật) nên mặt gương trôi khỏi mặt vũng, đứng yên thì hội tụ về giá trị khác → ảnh phản chiếu lệch góc khác nhau. **Sửa (`ZimboRainEnvironment`):** mặt gương = trung vị cao độ thật của các vũng đang hiện (`reflectionPlaneY`, cập nhật khi quét vũng 0.25 s), không phụ thuộc tia nhìn.
- **Vũng chồng nhau nhấp nháy — nguyên nhân:** mỗi vũng tự vẽ hình riêng, Stencil chỉ cho quad vẽ trước thắng; thứ tự vẽ (sắp theo khoảng cách) đổi khi camera đi nên vùng giao lúc là vũng A lúc là vũng B. **Sửa:** `ZimboRainEnvironment` gửi mảng mọi vũng đang hiện (`_PuddleRects[128]`, `_PuddleCount`, `MaxShaderPuddles = 128`) cho shader; `Zimbo/Puddle` tính trường hợp nhất mượt (smooth max k = 0.18) của mọi vũng nên mỗi điểm ảnh cho cùng kết quả dù quad nào vẽ → các vũng chồng nhau thành một mặt nước liền, viền chung, gợn sóng/phản chiếu liền mạch. Quad mở rộng 1.5 lần để mép nhiễu và phần nối không bị cắt vuông.
- **Động vật — nguyên nhân:** `alertRadius` (hươu 10 m, thỏ 6 m) vừa vào là bỏ chạy với tốc độ > người chơi. **Sửa (`ZimboWildAnimalDirector`, `ZimboWildConfig`, `Resources/ZimboWildConfig.asset`):** trong `alertRadius` chỉ dừng lại quay nhìn; chỉ bỏ chạy khi (a) nghe tiếng súng/tiếng đánh (đăng ký `ZimboWorldNoiseSignals.NoiseEmitted`, bán kính tiếng × `gunshotHearingScale` 1.25 / `meleeHearingScale` 1; bỏ qua Footstep), (b) người chơi vào quá gần `startleRadius` (hươu 4 m, thỏ 2.8 m, lợn 3.2 m) — Server tự đo tốc độ người chơi: chậm hơn `sneakSpeed` 2.4 m/s (rón rén/đứng) × `sneakStartleScale` 0.55, nhanh hơn `sprintSpeed` 5.2 m/s × `sprintStartleScale` 1.8, (c) trúng đòn. Bình tĩnh lại sau `calmDownSeconds` (hươu 7, thỏ 5, lợn 8 s). Lợn rừng: quá gần/trúng đòn thì nổi giận lao húc (`angerTimer`), tiếng súng thì bỏ chạy.
- **Sóng Bat không gây sát thương — nguyên nhân:** sát thương Zimbo của phần sóng lan xa chỉ được tính trong `ZimboBatWaveAttack.ScanWaveHits` ở máy đang chạy hoạt ảnh; trên Client `ZimboEnemyHealth.TakeDamage` bị chặn (không có quyền Server), còn Server chỉ tính `ApplyServerMelee` theo `meleeRange`/110° (ngắn hơn sóng rất nhiều). **Sửa:** `ZimboOnlineWeaponCombat.ApplyServerMelee` khi vũ khí Melee có `ZimboBatWaveAttack` → chạy coroutine Server `ServerBatWaveSweep` theo đúng hình sóng (`GetServerWaveShape`: gốc, hướng, tầm gần/xa, độ dày, góc quét, thời gian lan, độ trễ) quét từng dải bán kính mỗi frame, trúng Zimbo (`TakeDamage` + `OnEnemyHitServer`), động vật, vật phá được/mỏ quặng, máy bán hàng, Player khi PvP; mỗi mục tiêu một lần mỗi cú. `ZimboBatWaveAttack` khi Online (`ServerDrivesDamage`) chỉ còn hình ảnh/lá cỏ/hiệu ứng va chạm, không tự trừ máu (tránh trừ hai lần trên Host).
- **Súng tự động — đạn riêng, ô đạn [E], kiểu bắn (`ZimboOnlineStructureStore`):** bỏ tự nạp khi lại gần (`TryAutoReloadTurret`, `TakeTurretAmmoServer`, field `turretAmmoItemId`/`turretAmmoType` đã xóa). `TurretAmmoTypeFor`: Auto Turret = Pistol (bắn từng viên chính xác 12 dmg / 0.45 s, 60 viên), Rapid Turret = Rifle (liên tục 7 dmg / 0.12 s, tản 4°, 150 viên), Heavy Turret = Shotgun (tầm 6 m, 7 tia loe 38°, 9 dmg/tia giảm còn 30% ở cuối tầm, 1.1 s, 30 viên). Mỗi tia tìm Zimbo gần nhất trên tia (`FindPelletTarget`), hiệu ứng viên đạn gửi từng tia (`BroadcastTurretShot` thêm tham số tầm). `TryLoadTurretServer(id, inventory, pos, itemId, amount)` chỉ nhận item `IsAmmo` đúng `AmmoType` (Box hoặc Crate), sai loại báo "Wrong ammo: … only takes …". RPC `RequestLoadTurret(id, itemId, amount)`.
- **Bảng ô đạn mới `Scripts/Phu_UI_Building/UI/ZimboTurretAmmoUI.cs`:** [E] cạnh súng mở; ô đạn (icon đạn đúng loại, số viên, thanh đầy), dòng kiểu bắn, hàng đạn trong túi (đúng loại: trái = đặt hết, phải = 1; sai loại mờ, bấm chỉ báo lỗi). E/Esc/đi xa đóng; chặn bắn (`PushGameplayBlock`), chặn Pause (`ZimboPauseMenu`). Nhãn nhắc phím: "Open Auto Turret ammo (x/60 Pistol Ammo)". Mô tả 3 item súng tự động cập nhật theo loại đạn.
- **Icon súng tự động — nguyên nhân:** icon Rapid xanh dương, Heavy đỏ cam trong khi mô hình (`ZimboDefenseVisual.BuildTurret`) là xanh ngọc (0.24,0.55,0.48) và xám (0.38,0.4,0.44); hộp đạn mô hình màu olive. **Sửa:** tô lại 3 icon `ICON_auto/rapid/heavy_turret.png` theo đúng bảng màu mô hình (thân = màu vỏ × 1.35 như mô hình có ánh sáng, chấm tối = màu vỏ, hộp đạn olive), giữ nguyên hình dáng. Bản cũ lưu ở `_backup_2026-12-16/ICON_*_turret.before-recolor.png` (gốc repo, ngoài `Assets`, chưa track).
- **UI dùng skin game:** `ZimboMachineUI` (bếp/lò/tủ lạnh), `ZimboAdminPanel` (F2), băng hướng dẫn `ZimboWireMode` và bảng ô đạn mới dùng khung `skin.panel` (Inventory_1, `panelScale`), ô `skin.craftCell` (ô lớn `panelScale`, ô nhỏ `ThumbCellScale`), nút `skin.button` (`ButtonScale`, chữ tối 0.17/0.11/0.2 như Vending), màu chữ theo `ZimboGameMenuStyle` (tiêu đề 0.65/0.82/0.35, chữ phụ 0.6/0.58/0.51), font `pixelpro-2p SDF`. Thiếu skin thì giữ kiểu phẳng cũ. Admin: màu nút giờ là màu nhuộm sprite (trắng/đỏ nhạt/vàng đang chọn). Các bảng này dựng lúc chạy nên không cần chạy lại công cụ dựng HUD.
- **Cách test trong Unity:** (1) Ép mưa: đứng yên rồi đi, ảnh phản chiếu trong vũng phải cùng góc; chỗ hai vũng chồng phải là một vũng liền, không nhấp nháy. (2) Đi bộ lại gần hươu/thỏ: chúng dừng nhìn; đi chậm sát được ~2 m; chạy nhanh/bắn súng/đánh trúng thì chạy, vài giây sau bình tĩnh. (3) Client thứ hai cầm Bat đánh Zimbo/động vật/thùng ở xa trong sóng → mất máu; Host cũng vậy, không trừ hai lần. (4) Đặt 3 súng tự động, đứng gần không tự nạp; E mở ô đạn, đặt đúng loại; thử đặt sai loại bị từ chối; quan sát Auto bắn từng viên, Rapid bắn liên tục, Heavy tầm ngắn loe tia. (5) Mở túi/Build palette: màu icon 3 súng khớp mô hình. (6) Mở bếp/lò, F2, V: khung/ô/nút giống Vending.
- **Rủi ro chưa kiểm:** shader vũng chạy vòng lặp tối đa 128 vũng/điểm ảnh (có loại nhanh theo khoảng cách) — nếu nặng giảm `maxPuddles`; đất dốc nhiều tầng thì vũng khác cao độ trung vị phản chiếu hơi lệch; sóng Bat Server dùng hướng ngắm Server (`aim` đồng bộ) nên có thể lệch nhẹ với hình sóng Client khi mạng trễ; súng tự động đã chứa đạn cũ (Pistol) ở Rapid/Heavy vẫn bắn hết số đó theo kiểu mới; kích thước nút Admin với sprite nút cần xem tận mắt.
- **Ghi chú môi trường:** ổ C: của máy đang hết dung lượng (0 byte trống) nên lần này cập nhật nhánh `ai-context` bằng lệnh git cấp thấp, không tạo worktree.

## 16/12/2026 — NÔNG NGHIỆP BƯỚC 1: NỀN TẢNG Ô ĐẤT CÀY, CÂY TRỒNG, ĐỘ ẨM, MƯA LÀM ƯỚT ĐẤT (working tree của `main`, CHƯA commit, CHƯA test Unity)
**Trạng thái:** [ĐÃ GỬI CODE] vào working tree `main` trên máy chủ dự án · [CHƯA TEST] trong Unity · [CHƯA COMMIT] gameplay · kế hoạch đầy đủ 13 bước: file dự án `farming-water/KE_HOACH_TRONG_CAY_HO_NUOC.md` (thread "Lên kế hoạch trồng cây, nông nghiệp và hồ nước").
- **Yêu cầu chủ dự án (16/12, ý chính):** trồng cây; chặt cây có tỉ lệ rơi chồi; cây nông nghiệp đào đất trồng, mầm → cây non → ra quả/củ/hoa; phân bón; máy tưới và mưa làm ướt đất; chunk hồ nước không vuông, đất đồng bộ chunk đất tự dựng, hồ ghép được nhiều chunk (tối đa 2–3); múc nước; bơi, cơ thể chìm một phần; gợn sóng theo nhân vật; ống nước đi theo đường lưới (không nối tự do như dây điện); câu cá kiểu mini-game kéo dây có item và chế biến; máy móc/chunk khác đồng bộ asset và style game (màu theo asset pack).
- **[ĐÃ CHỐT GDD] (câu trả lời của chủ dự án):** đất khô là cây chết (ân hạn ngắn 1 giờ World chỉnh được); hồ ghép nhiều chunk, tối đa 2–3 chunk; ống đặt từng ô, nối 4 hướng, không xuyên công trình; câu cá mini-game kéo dây; câu cá có XP nhưng ít; art theo màu asset pack. Các câu còn lại theo gợi ý mặc định trong file kế hoạch (rơi chồi 25%, cây lớn cả khi đi xa, rau 1–2 ngày World, 6 cây + 2 hoa, Cuốc ô 1×1 m, 3 loại phân, máy tưới dùng lưới điện + ống, 1 bơm ≤ 4 máy tưới / 40 ô ống, đất khô sau 1 ngày World, 2 mức nước nông/sâu, Zimbo chỉ lội nước nông, múc ra Nước hồ phải nấu).
- **File mới (`Scripts/Phu_UI_Building/Farming/`):**
  - `ZimboWeatherClock` (static): thuật toán chọn thời tiết tách khỏi `ZimboDayNightWeather` để Server (kể cả Dedicated) biết đang mưa; ưu tiên thông số của component trong Scene, tôn trọng `/weather`. `ZimboDayNightWeather.PickWeather` giờ gọi `ZimboWeatherClock.PickWith` (kết quả giữ nguyên) và có thêm `public Weather WeatherAt(...)`.
  - `ZimboCropConfig` (ScriptableObject, `Resources/ZimboCropConfig.asset`): ô 1 m, khô sau 24 giờ World, chết sau 1 giờ World khi đất khô (hạt chưa nảy mầm không chết), ô trống bỏ hoang 72 giờ thì trở lại cỏ, tối đa 4000 ô; 12 cây (tomato Repeat, corn, potato, carrot, pumpkin, sunflower, flower_red, flower_blue, 4 chồi cây gỗ sapling_* kiểu Tree cho bước 2); 3 phân bón (manure ×1.25, compost ×1.35 +1, chemical ×1.6 +1); vật liệu M_Pixel; màu lấy từ asset pack.
  - `ZimboOnlineFarmStore` (save key `network.online-farm`, named message `Zimbo.Farm.Hello/Full/Delta`): Server giữ ô đất theo lưới, tính cây lớn theo **giờ World** (lớn cả khi đi xa và khi ngủ tua), chia bước 10 phút World để biết từng đoạn có mưa; mưa/bão làm ướt đẫm; gửi trạng thái gọn khi phần nhìn thấy đổi. API Server: `TryTillServer` (chỉ trên MeshCollider của Tilemap, không đè vật cản), `TryPlantServer`, `WaterServer`, `SetMoistureServer`, `TryFertilizeServer`, `GrowServer`, `TryHarvestServer` (rơi item nếu item đã có trong Database), `ClearServer`, `DescribeServer`.
  - `ZimboFarmVisuals`: vẽ ô đất (texture pixel 16×16, 3 mức khô/ẩm/ướt, chấm phân) và cây (Sprite pixel 16 px/m sinh bằng code theo mẫu ký tự, M_Pixel, quay theo camera; héo vàng, chết nâu).
- **File sửa:** `ZimboDayNightWeather` (như trên), `ZimboOnlinePlayerBuilder.OnNetworkSpawn` gọi `ZimboOnlineFarmStore.EnsureInstance()`, `ZimboAdmin` thêm lệnh `/farm` (bí danh `/crop`): `till|plant <crop>|water|dry|grow <giờ>|fertilize <loại>|harvest|info|clear [bán kính]|crops` + `[size]` vùng vuông trước mặt; `Assembly-CSharp.csproj` thêm 4 file.
- **Cách test trong Unity:** Host → chat `/farm till 3` (cày 3×3 trước mặt) → `/farm plant tomato 3` → `/farm water 3` → `/farm grow 30 3` thấy cây lên dần tới ra quả → `/farm harvest 3` (bước 1 chưa có item rau nên báo "item not in database yet") → `/farm dry 3` rồi chờ ~30 giây thật thấy héo rồi chết → `/weather rain` thấy đất ướt sẫm. Thoát/vào lại World: ô và cây còn. Client thứ hai thấy giống Host.
- **Rủi ro chưa kiểm:** hình pixel cây/đất chưa xem trong Unity (tỉ lệ, M_Pixel trên Quad đất); ô đất đặt theo lưới 1 m giả định khớp lưới Tile của Chunk; `TryFindGround` chỉ nhận Collider có `TilemapToMeshCollider` ở cha.
- **Việc tiếp theo:** bước 2 — chồi cây khi chặt (bảng rơi thêm có tỉ lệ trong `ZimboLootContainer`) + trồng chồi thành cây thật.

## 16/12/2026 — QUY TẮC BẮT BUỘC PREFAB-FIRST CHO MỌI VẬT THỂ (chỉ tài liệu, không đổi code)

- **Yêu cầu của chủ dự án (16/12, nguyên văn):** "làm kiểu nào để sau này tôi dễ nâng cấp cũng như thay đổi assets chỉnh chu hơn nhe, có thể làm 1 prefab để dán mỗi cái sau màu chỉ thay prefab model kiểu thế" — xác nhận áp dụng cho "tất cả", và "thêm vào context nữa đừng để tao cứ nhắc".
- Đã thêm mục **"QUY TẮC BẮT BUỘC: PREFAB-FIRST"** ở **đầu file này** (ngay dưới tiêu đề). Quy tắc này mở rộng mục **AE** (Prefab First cho Particle, 30/10/2026) ra toàn bộ vật thể trong game.
- Hiện trạng cần chuyển dần: nhiều hệ đang dựng hình bằng code (`ZimboDefenseVisual`/`ZimboBlockModel` cho công trình và súng tự động, `ZimboMachineVisual` cho máy móc, `ZimboHeldItemVisual`, động vật, quặng, `ZimboVfx`...). Theo quy tắc mới, khi chạm vào hệ nào thì chuyển hệ đó sang prefab, giữ code cũ làm dự phòng khi prefab chưa gán.

## 16/12/2026 — NÔNG NGHIỆP BƯỚC 2–3: CHƠI THẬT BẰNG VẬT PHẨM (không cần lệnh) + PREFAB CHO CÂY / Ô ĐẤT (chưa test Unity, build dotnet 0 lỗi)

- **Yêu cầu chủ dự án:** "sao lại bằng lệnh?" → làm phần chơi thật; sau đó "làm kiểu nào để sau này tôi dễ nâng cấp… làm 1 prefab… chỉ thay prefab model" → hệ trồng trọt theo PREFAB-FIRST (hình pixel tự vẽ chỉ còn là dự phòng khi chưa gán Prefab).
- **27 vật phẩm mới** (`Data/Items/Definitions/ITM_*.asset`, icon 16×16 bảng màu pack ở `Art/Icon/Generated/ICON_*.png`, đã thêm vào `ZimboItemDatabase`):
  - Tool (Hotbar ô 3): `tool.hoe` Cuốc, `tool.watering_can` Bình tưới.
  - Consumable (Hotbar ô 4, không ăn được): 8 hạt `seed.tomato|corn|potato|carrot|pumpkin|sunflower|flower_red|flower_blue`, 4 chồi `seed.sapling_oak|big|pine|birch`, 3 phân `material.fertilizer_manure|compost|chemical` (id giữ tiền tố material theo ZimboCropConfig, category = Consumable).
  - Nông sản ăn được: `consumable.tomato|corn|potato|carrot|pumpkin|sunflower_seeds`; món nấu `consumable.baked_potato`, `consumable.roast_corn` (Bếp củi / Bếp điện: khoai 18 s, ngô 15 s trong `ZimboMachineConfig`).
  - `material.flower_red|flower_blue` (nguyên liệu phân).
- **Cách chơi:** cầm Cuốc → chuột trái lên cỏ = đào ô (lên ô có cây chết = dọn). Cầm hạt / chồi → chuột trái lên ô đã đào = gieo (trừ 1). Bình tưới → tưới 1 ô (8 lần / bình, hết tự dùng 1 Water Bottle; số lần lưu theo người chơi trên Server, không lưu World). Phân → bón (trừ 1). Giữ chuột kéo để làm nhiều ô. Khung chọn ô vàng = dùng được, đỏ = không. `[E]` lên ô cây chín = Harvest, cây non đã lớn = Chop (ra 3–8 Gỗ + 50% trả chồi), cây chết = Clear.
- **Nguồn:** chặt cây gỗ 25% rơi chồi đúng loại (Big / Pine / Birch / còn lại Oak; Tree-trunk không rơi), phá bụi 15% rơi gói hạt ngẫu nhiên (`ZimboFarmDrops`, gọi trong `ZimboOnlineLootSourceStore.ReleaseContainerServer` khi Broken, chỉ với bảng `LT_Tree*`). `LT_Food` thêm 6 loại hạt. Phân chuồng rơi từ Hươu / Lợn rừng / Thỏ. Máy bán hàng nhóm 5 (hạt, Cuốc 150, Bình tưới 180, phân hoá học), 50% máy có 1 món. Công thức (sổ đủ 40/40 dòng): Cuốc = 3 Gỗ + 2 Sắt vụn; Bình tưới = 4 Sắt vụn; 2 Compost = 2 Manure + 1 Red Flower; 2 Chemical = 1 Gunpowder + 1 Sắt vụn + 1 Blue Flower (Workbench, cấp 3).
- **Code:**
  - `ZimboOnlineFarmStore`: thêm Named Message `Zimbo.Farm.Use`, `Zimbo.Farm.Harvest` (Client → Server, x/z ô) và `Zimbo.Farm.Notice` (Server → Client, chữ + âm). Server tự đọc vật phẩm đang chọn trên Hotbar, kiểm tra còn sống + tầm với (`useReach` 2.6 m + 1 m dung sai), rồi gọi TryTill / TryPlant / Water / TryFertilize / TryHarvest. Host xử lý tại chỗ. Thêm `CollectHarvestableNear`, `TryGetClientPlot`, `IsHarvestable` cho [E]. Cây Tree chín giờ chặt được.
  - `ZimboFarmTools` (mới, tự gắn vào Farm Store): input chuột + khung chọn ô.
  - `ZimboInteractionTargeting` thêm `Kind.Crop`; `ZimboOnlineItemPickup.Interact` gửi harvest; `ZimboInteractionPrompt` hiện Harvest / Chop / Clear dead.
  - `ZimboCropConfig`: mỗi cây có `stagePrefabs[5]` (hạt, mầm, cây non, trưởng thành, chín), `wiltPrefab`, `deadPrefab`; config có `soilPrefab`, `cellHighlightPrefab`, `plantPrefabsFaceCamera`. Chồi cây ra `material.wood`.
  - `ZimboFarmVisuals`: dùng Prefab nếu gán, trống thì vẽ pixel như cũ. `ZimboFarmSoilLook` (mới) cho Prefab ô đất: 3 object khô / ẩm / ướt + dấu bón phân.
  - Editor `Tools > Zimbo > Farming > Xuất cây ra PNG + Prefab` (`Editor/ZimboFarmAssetExporter.cs`): xuất PNG (`Art/Farming/Crops`, `Art/Farming/Soil`) + Prefab (`Prefabs/Farming/Crops/<id>_<seed|sprout|young|mature|ready|wilt|dead>`, `Prefabs/Farming/FarmSoil`, `FarmCellHighlight`), gốc + con `Visual`, rồi gán vào config. Chỉ tạo phần thiếu, không ghi đè PNG / Prefab đã có.
- **Build:** `dotnet build` Assembly-CSharp và Assembly-CSharp-Editor: 0 lỗi, chỉ các cảnh báo cũ.
- **Cách test:** Host → (tuỳ) chạy menu xuất Prefab một lần → lấy Cuốc / hạt / Bình tưới (chế tạo, máy bán hàng hoặc `/give`) → đào, gieo, tưới → `/farm grow 30` cho nhanh → `[E]` thu hoạch → nướng khoai / ngô trong bếp. Chặt cây / phá bụi vài lần thấy rơi chồi / hạt. Client thứ hai làm được như Host.
- **Rủi ro chưa kiểm:** chưa xem trong Unity (khung chọn ô dùng M_Pixel có ăn màu SpriteRenderer không; icon mới); chỉ 1 ô Hotbar cho đồ tiêu hao nên đổi hạt phải mở túi; số lần tưới mất khi thoát game.
- **Việc tiếp theo:** bước 4–5 (máy tưới / ống nước, thùng ủ phân) rồi hồ nước nhiều Chunk, bơi, câu cá.

## 16/12/2026 — PREFAB HOÁ BƯỚC 1: CÔNG TRÌNH, MÁY MÓC, BÀN CHẾ TẠO, MÁY BÁN HÀNG (Visual Catalog) (working tree của `main`, CHƯA commit, CHƯA test Unity)

- **Theo quy tắc PREFAB-FIRST** ở đầu file. Phần hình của các vật thể này lấy từ prefab; khi chưa gán prefab thì dùng khối dựng bằng code như cũ, nên game vẫn chạy y như trước khi chạy menu bake.
- **Mới `Scripts/Phu_UI_Building/World/ZimboVisualCatalog.cs`** (ScriptableObject, asset `Resources/ZimboVisualCatalog.asset` do menu bake tạo): danh sách `{id, prefab, note}`.
  - API: `TryGet(id, out prefab)`, `TrySpawn(id, parent, out visual)` (sinh prefab làm con tên `Visual`, giữ local pos/rot/scale của gốc prefab, đặt layer theo gốc, **tắt Collider trong Visual** vì gốc đã có Collider), `FindChild(root, name)` (đệ quy), `ExpectedChildren(id)`.
- **Quy ước id:** `build.spike_trap|bear_trap|turret|rapid_turret|heavy_turret|bed|marker_flag`, `machine.cooking_stove|furnace|windmill|power_pole|fridge|electric_lamp|electric_stove`, `station.workbench`, `vending.style0..2` (màu thân; dự phòng `vending.default`). Bước sau: `animal.*`, `ore.*`, `item.world.*`, `item.held.*`.
- **Tên con code tìm theo (đệ quy; thiếu thì bỏ qua hiệu ứng, không lỗi):**
  - Súng tự động: `Head` (xoay ngắm, trục +Z là hướng nòng), `Muzzle` (tùy chọn), `MuzzleFlash` (bật 0.06 s mỗi phát).
  - Bẫy chông: `Spikes` (nhô lên khi đâm, cộng vào vị trí gốc).
  - Bẫy kẹp: `JawLeft`, `JawRight` (xoay quanh trục X, cộng vào góc gốc).
  - Cờ: `FlagCloth` (lay theo gió).
  - Bếp củi / lò nung: `FireOn`, `FireOff`, `Glow` (Light), `Chimney` (điểm khói, tùy chọn).
  - Bếp điện: `FireOn` (vòng nhiệt), `LedOn`/`LedOff`, `Glow`.
  - Tủ lạnh: `LedOn`/`LedOff`.
  - Đèn điện: `BulbOn`/`BulbOff`, `Glow`.
  - Cối xay gió: `Rotor` (quay quanh trục Z).
  - Máy bán hàng: `ScreenOn`, `ScreenOff`, `Display`.
  - Giường, cột điện, bàn chế tạo: không có bộ phận động.
- **Đèn/màn hình đổi trạng thái bằng bật/tắt 2 con** (On/Off) thay vì tạo material theo màu lúc chạy. Hình dựng bằng code cũng đổi sang cách này để dùng chung quy ước.
- **Sửa code:**
  - `ZimboDefenseVisual`: thêm `VisualId`, `AllVisualKinds`, `BuildFallbackModel` (tĩnh), `Bind` theo tên con; lưu tư thế gốc của Spikes/Jaw/FlagCloth; vệt đạn LineRenderer vẫn tạo ở gốc.
  - `ZimboMachineVisual`: `Build` → `Attach(go, model, kind)` (Collider/NavMeshObstacle ở gốc như cũ) + `BuildFallbackModel` + `Bind`.
  - `ZimboCraftingStation`: thử `station.workbench` trước, rồi khối code (`cubeMaterial`), rồi Sprite cũ.
  - `ZimboVendingMachine`: thử prefab, sau đó dựng khối bằng code.
  - Không sửa `ZimboOnlineStructureStore`, `ZimboOnlinePlayerBuilder`, `ZimboAdmin`, `ZimboBuildCatalog.asset` (5 mục đã có prefab giữ nguyên). Không có NetworkObject mới (công trình đồng bộ bằng message riêng).
- **Editor mới `Editor/ZimboVisualPrefabBaker.cs`:**
  - Menu `Tools/Zimbo/Prefabs/Bake visual prefabs from code`: chạy đúng hàm dựng khối cũ và lưu `Prefabs/Visuals/<Build|Machines|Stations>/PF_VIS_<id>.prefab`. Material theo màu lưu dùng chung ở `Prefabs/Visuals/Materials/M_VIS_*.mat`, mesh lá cờ ở `Prefabs/Visuals/Meshes`. Prefab được gán vào catalog. **Không ghi đè prefab đã có.**
  - `Rebake visual prefabs (overwrite)` có hộp xác nhận.
  - `Validate visual catalog`: báo id thiếu prefab và prefab thiếu con.
- **Test:** `ZimboCore05GddTests` — test bàn chế tạo chấp nhận `Model3D/Cube` hoặc `Visual`.
- **Biên dịch:** `dotnet build` Assembly-CSharp, Assembly-CSharp-Editor và Tests: 0 lỗi. **CHƯA chạy menu bake, CHƯA test trong Unity.**
- **Cách thay model:** mở `PF_VIS_<id>`, thêm model mới, xoá các khối cũ, giữ (hoặc đổi tên đúng) các con bắt buộc ở trên, chạy Validate.
- **Việc tiếp theo:**
  - Bước 2: động vật, quặng, dây điện/điểm nối (có thể thêm con `WireAnchor`).
  - Bước 3: item rơi ngoài thế giới / cầm tay (`ZimboItemDefinition` cần trường prefab) và rìu ném.
  - Bước 4: VFX và thời tiết.

## 16/12/2026 — PREFAB HOÁ BƯỚC 2: ĐỘNG VẬT, MỎ QUẶNG, DÂY ĐIỆN (working tree của `main`, CHƯA commit, CHƯA test Unity)

- Dùng lại `ZimboVisualCatalog` + `ZimboVisualPrefabBaker` của bước 1. Chưa gán prefab thì game dựng khối bằng code như cũ.
- **Động vật (`Wild/ZimboWildAnimal.cs`)**
  - Id: `animal.deer`, `animal.rabbit`, `animal.boar`.
  - Thứ tự ưu tiên: catalog → ô mới `prefab` của từng loài trong `ZimboWildConfig` → khối code.
  - Con theo tên:
    - `Body`: nhún khi đi, phồng khi trúng đòn (cộng vào vị trí/scale gốc).
    - Mọi con có tên bắt đầu bằng `Leg` (khối code đặt `Leg0..Leg3`): đung đưa quanh trục X, cộng vào góc gốc.
  - Collider Trigger luôn đặt ở gốc theo loài.
  - `ZimboWildAnimal.Create` thêm tham số tùy chọn `configPrefab`; `ZimboWildAnimalDirector` truyền `spec.prefab`.
- **Mỏ quặng (`Wild/ZimboOreNodeSpawner.cs`)**
  - Id: `ore.` + Display Name viết thường, ký tự lạ thành `_` (ví dụ `ore.copper_ore`, `ore.iron_ore`, `ore.coal`, `ore.gold_ore`).
  - Thứ tự ưu tiên: catalog → ô mới `prefab` của OreKind trong `ZimboWildConfig` → khối code (theo màu, biến thể vân quặng).
  - Không có bộ phận động. Khi vỡ, hệ Loot ẩn mọi Renderer con nên prefab tự ẩn theo.
  - Collider ở gốc như cũ.
- **Dây điện (`Machines/ZimboWireMode.cs`)**
  - `wire.segment`: prefab chứa LineRenderer (material, độ dày). Code chỉ đặt điểm võng và màu theo trạng thái; nên dùng shader nhận màu đỉnh.
  - `wire.preview`: dây xem trước; không có thì dùng `wire.segment`.
  - `wire.node`: điểm nối, nên đường kính 1 m vì code nhân scale với Marker Size.
    - Có con `Idle`/`Powered`/`Selected`/`Hover` thì bật đúng một con.
    - Không có thì tô màu bằng `MaterialPropertyBlock`, không tạo material mới.
  - Chưa có prefab: LineRenderer + Sphere như cũ.
  - Hàm tĩnh `BuildFallbackSegment` / `BuildFallbackNode` cho baker.
- **ZimboWildConfig:** thêm `OreKind.prefab`, `AnimalSpecies.prefab` (tùy chọn). Tooltip `blockMaterial` ghi rõ chỉ dùng cho khối code.
- **Baker** bake thêm các id trên vào `Prefabs/Visuals/Animals`, `Ores`, `Wires` (mỏ quặng lấy theo danh sách ore trong `Resources/ZimboWildConfig.asset`, biến thể 0). Vẫn không ghi đè prefab có sẵn. Validate báo thêm prefab dây thiếu LineRenderer.
- **Biên dịch:** `dotnet build` Assembly-CSharp, Editor, Tests: 0 lỗi. **CHƯA bake, CHƯA test Unity.**
- **Cách test:**
  - Host + Client: động vật đi/chạy (chân đung đưa), trúng đòn phồng, chết.
  - Mỏ quặng đủ 4 loại hiện đúng màu, đập vỡ thì ẩn, mọc lại.
  - Chế độ nối dây (V): dây võng đổi màu, điểm nối đổi trạng thái, dây xem trước xanh/đỏ.
- **Việc tiếp theo:** bước 3 (item rơi/cầm tay, rìu ném), bước 4 (VFX/thời tiết).

## 16/12/2026 — PREFAB HOÁ BƯỚC 3: VẬT PHẨM NGOÀI WORLD / CẦM TAY, RÌU NÉM (working tree của `main`, CHƯA commit, CHƯA test Unity)

- **`ZimboItemDefinition`:** thêm 2 ô tùy chọn trong mục Display: `worldPrefab` (getter `WorldPrefab`) và `heldPrefab` (`HeldPrefab`).
  - Icon cũ giữ nguyên, vẫn dùng cho UI.
  - Không sửa hàng loạt asset `ITM_*`, không đụng các ITM nông nghiệp.
- **`ZimboWorldItem`** (vật phẩm rơi):
  - Thứ tự lấy hình: `definition.WorldPrefab` → catalog `item.world.<itemId>` → Sprite Icon như cũ.
  - Khi có prefab: sinh con `Visual` dưới gốc NetworkObject, tắt Collider trong hình, ẩn SpriteRenderer, nhấp nhô theo `floating*` và xoay chậm quanh trục đứng (không xoay khi đang bay).
  - Đổi Item hoặc stack rỗng / despawn thì xoá hình.
- **`ZimboHeldItemVisual`** (đồ ăn/nước/thuốc cầm tay):
  - Thứ tự lấy hình: `item.HeldPrefab` → catalog `item.held.<itemId>` → catalog `item.held.shape.<can|bottle|bandage|medkit_white|medkit_red|medical|food>` → khối code.
  - Gốc prefab = lòng bàn tay, +Z ra trước. Tắt bóng mọi Renderer.
  - `Build` đổi tên thành `BuildFallbackModel` (public static); `Shape` thành public.
- **`ZimboAxeProjectile`:**
  - Catalog `projectile.axe` có prefab thì sinh `Visual` và ẩn Sprite.
  - Model hướng theo đường bay (+Z), xoay quanh X khi bay/rơi, về tư thế gốc của prefab khi tiếp đất.
  - Không có prefab: Sprite từ ZV_ZimboAxe như cũ.
  - Baker không bake rìu (hình gốc là sprite trong asset pack); chủ dự án tự làm prefab rồi thêm id vào catalog.
- **Baker:** thêm 7 prefab `item.held.shape.*` vào `Prefabs/Visuals/Items/Held`. Không bake `item.world.*` (chưa có model code; hiện dùng Icon).
- **Test sửa:** `ZimboCore05GddTests` gọi `BuildFallbackModel` thay `Build` của ZimboHeldItemVisual.
- **Biên dịch:** `dotnet build` Assembly-CSharp, Editor, Tests: 0 lỗi. **CHƯA bake, CHƯA test Unity.**
- **Cách test:**
  - Bake → cầm đồ hộp / nước / băng gạc / bộ sơ cứu / đồ ăn: hình như cũ, ăn uống vẫn đưa lên miệng.
  - Gán thử `worldPrefab` cho một Item, thả ra đất: thấy model thay Icon, nhặt được bình thường (Host + Client).
  - Thêm `projectile.axe` vào catalog: Zimbo Axe ném thấy rìu 3D xoay.
- **Việc tiếp theo:** bước 4 VFX/thời tiết (`ZimboVfx`, `ZimboGroundShockwave`, mưa/vũng nước, bóng mây), UI icon vẽ bằng code.

## 16/12/2026 — PREFAB HOÁ BƯỚC 4: VFX, THỜI TIẾT, UI (working tree của `main`, CHƯA commit, CHƯA test Unity)

- **`ZimboVisualCatalog`:**
  - Thêm bảng `assets` (`AssetEntry{id, asset, note}`) cho Material/Texture2D/Sprite/Mesh.
  - Hàm `TryGetAsset<T>(id, out T)`: Texture2D nhận cả Sprite. `TryGetMaterialCopy`: bản sao cho nơi code đổi thuộc tính hoặc Destroy.
- **`ZimboVfx`:**
  - 5 hệ hạt dùng chung lấy prefab `vfx.debris/dust/sparkle/glow/sparks` nếu có (ParticleSystem ở gốc; debris tìm con `Ground Plane`).
  - Vật liệu `vfx.mat.glow/star`, ảnh `vfx.tex.soft/star` lấy từ danh mục.
  - Không có thì dựng như cũ (`Build*` tách khỏi `Get*`). Thêm `SystemIds`, `BuildFallbackSystem(id)` cho baker.
- **Hiệu ứng khác (chỉ vật liệu):**
  - `ZimboGroundShockwave`: `vfx.mat.ground_shockwave` (bản sao); tách `CreateFallbackMaterial()` và `BuildEffectObjects()`.
  - `ZimboSpriteWhiteFlash`: `vfx.mat.hit_flash`.
  - `ZimboPlayerDamageFeedback`: `vfx.mat.player_hit_flash` (bản sao); tách `AttachFlashOverlays()`.
  - Dash ghost trong `ZimboPlayerMovement`: `vfx.mat.dash_ghost`.
- **Thời tiết:**
  - `ZimboRainEnvironment`:
    - Vật liệu giọt/bắn/gợn: `env.rain.*`, dùng bản sao.
    - Ảnh: `env.tex.soft/ring`.
    - Vũng nước: `env.puddle.material` (bản sao, vẫn đặt renderQueue theo code) và `env.puddle.mesh` (bản sao).
    - `CreateParticleMaterial`, `SoftTexture`, `RingTexture`, `BuildQuad` thành public cho baker. Shader ZimboPuddle không đổi.
  - `ZimboAtmosphere`: `env.atmosphere.material`, `env.tex.dot`.
  - `ZimboBloodMoonEnvironment`: `env.blood_moon.mist/embers` (bản sao).
  - `ZimboDayNightWeather`: ảnh nhiễu `env.cloud_shadow` (phải bật Read/Write) thay nhiễu fBm. Ngưỡng che phủ vẫn tính lúc chạy. `BuildTileableNoise` thành public.
  - Giữ nguyên thay đổi chưa commit có sẵn của RainEnvironment/DayNightWeather.
- **UI:** ô Sprite tuỳ chọn trong Inspector, ưu tiên hơn danh mục, rồi mới đến code.
  - `ZimboPlayerIndicatorHUD.arrowSpriteOverride` / `ui.teammate_arrow`.
  - `ZimboDamageFlash.edgeSpriteOverride` / `ui.damage_edge`.
  - `ZimboSurvivalHUD.vignetteSpriteOverride` / `ui.survival_vignette`.
  - `ZimboPlayerHealthHUD.fxSolidSpriteOverride` / `ui.health_fx_solid` và `healSweepSpriteOverride` / `ui.health_heal_sweep`. Sprite từ asset không bị Destroy.
- **Baker:**
  - Tạo PNG (import Sprite cho UI; trong suốt, không mipmap, không nén) và vật liệu (ảnh trong vật liệu trỏ sang PNG đã lưu), mesh puddle, và 5 prefab hạt ở `Prefabs/Visuals/Vfx`.
  - Gán vào danh mục và không ghi đè thứ đã có. Rebake chép đè nội dung nhưng giữ GUID.
  - Dọn nút "Zimbo VFX" tạm trong Scene. Validate kiểm thêm 5 prefab hạt và bảng assets.
- **Biên dịch:** `dotnet build` Assembly-CSharp, Editor, Tests: 0 lỗi. Test cũ (field `debris/dust/sparkle/groundPlane/softTexture`, `ArrowSprite`...) vẫn khớp tên. **CHƯA bake, CHƯA test Unity.**
- **Cách test:**
  - Chạy Bake rồi Validate.
  - Bắn/đập vật thể: mảnh vỡ nảy trên đất, bụi, tia lửa, lấp lánh như cũ.
  - Boss đập đất: vòng sóng.
  - Trúng đòn: nháy trắng quái và Player.
  - Lướt: bóng mờ.
  - Mưa: giọt, bắn, gợn, vũng nước phản chiếu.
  - Bóng mây: bật Read/Write cho env.cloud_shadow.
  - Blood Moon: sương, tàn tro.
  - UI: mũi tên đồng đội, viền đỏ khi bị đánh, vignette đói/khát, hiệu ứng thanh máu.
- **Còn dựng bằng code:** xem cuối mục "Bảng Visual Catalog" ở đầu file.

## Nông nghiệp bước 4 — Hồ nước, bơi, múc nước, câu cá (chưa test trong Unity)
- Thư mục mới Scripts/Phu_UI_Building/Water: ZimboWaterConfig (ScriptableObject, Resources "ZimboWaterConfig", có mặc định trong code), ZimboLakeField (hàm hồ tất định theo WorldSeed: blob metaball + nhiễu mép, hồ không vuông, trải tối đa ~2–3 chunk, không sinh gần điểm spawn), ZimboLakeSystem (đồng bộ seed qua Zimbo.Lake.Hello/Seed; dựng mesh nước + bờ bùn theo marching squares cho từng chunk quanh người chơi, bám độ cao Tilemap; ẩn decor nằm trong nước; bơi: thân chìm theo độ sâu, chậm 0.55; gợn sóng theo nhân vật), ZimboFishing (Zimbo.Fish.*, server chọn cá theo trọng số, kiểm tra thời gian; minigame kiểu giữ thanh xanh trên cá, màu theo pack).
- PREFAB-FIRST: ZimboWaterConfig có waterMaterial, shoreMaterial, ripplePrefab, bobberPrefab; để trống thì dùng hình vẽ bằng code làm dự phòng.
- Vật phẩm mới: tool.fishing_rod, consumable.lake_water (khát +12, nấu bếp ra Water Bottle 25s), consumable.raw_minnow/carp/catfish/pike → grilled_* (nấu 16s). Cần câu bán ở máy bán hàng nhóm 5 (200) và rơi từ LT_Default (sổ công thức đã đầy 40/40 nên không chế được).
- Múc nước: đứng cạnh hồ bấm [E] ("Scoop Lake Water"); Bình tưới bấm vào nước để nạp đầy; không cuốc đất trên nước.
- Sửa: ZimboOnlinePlayerBuilder gọi ZimboLakeSystem.EnsureInstance(); ZimboOnlinePlayerSurvival.ApplySpeed nhân SwimSpeedMultiplier; FarmStore/FarmTools/InteractionTargeting(Kind.Water)/ItemPickup/InteractionPrompt.
- Việc tiếp: ống nước theo ô (4 hướng, không xuyên công trình), bơm, van, bồn, máy phun tưới, thùng ủ phân; máy móc + chunk khác.

## Nông nghiệp bước 5 — Ống nước, máy bơm, máy phun tưới, bồn, van, thùng ủ phân (chưa test trong Unity)
- File mới (Scripts/Phu_UI_Building/Water): ZimboWaterworksConfig (Resources "ZimboWaterworksConfig", có mặc định trong code), ZimboOnlineWaterworksStore (Server, lưu World key "network.online-waterworks", tin nhắn Zimbo.Pipe.*), ZimboWaterworksVisuals, ZimboWaterworksTools.
- Đặt theo ô lưới đất trồng: cầm Item ở ô Hotbar 4, chuột trái đặt (giữ kéo để đặt ống liên tiếp), chuột phải tháo (hoàn Item). Ống nối 4 hướng; không đặt xuyên công trình / cây / đá (dùng FarmStore.IsBlocked), không đặt trên mặt hồ hay ô đất trồng.
- Máy bơm phải cạnh hồ (1 ô) mới bơm; van bấm trái để đóng/mở (chặn nước); bồn trữ nước thừa, mưa đổ đầy bồn; máy phun có nước thì tưới ô đất 3×3 (FarmStore.WaterServer). Thùng ủ phân: cầm đồ hữu cơ bấm trái vào thùng, 3 món → 1 Compost sau 150 giây, tự rơi ra cạnh thùng (Survival bỏ qua việc ăn khi đang chĩa vào thùng: ZimboWaterworksTools.LocalClickTaken).
- PREFAB-FIRST: Prefab cho từng bộ phận + pipeCenterPrefab / pipeArmPrefab (nhánh ống chĩa +Z, code xoay) + sprayPrefab + valveClosedPrefab. Con tên "Water" / "Handle" / "WaterLevel" / "Fill" được code điều khiển. Để trống thì dựng khối theo màu pack.
- Item mới (category 3): building.pipe, building.water_pump, building.sprinkler, building.pipe_valve, building.water_tank, building.compost_bin. Công thức chế mới + cần câu (3 gỗ + 1 dây đồng). Bảng chế tạo tự thêm dòng nên không còn giới hạn 40. Máy bán nhóm 5 thêm ống và máy phun.
- Việc tiếp: máy móc + chunk khác đồng bộ asset.

## Nông nghiệp bước 6 — Pin mặt trời, bình điện, máy ép, chuồng gà, địa điểm tự sinh (chưa test trong Unity)
- ZimboDefenseKind mới: SolarPanel = 15, Battery = 16, Juicer = 17, ChickenCoop = 18 (IsMachine tới ChickenCoop). Mô hình khối dự phòng trong ZimboMachineVisual (màu pack), VisualId machine.solar_panel / battery / juicer / chicken_coop để gán Prefab qua ZimboVisualCatalog.
- Lưới điện (ZimboOnlineMachineStore.RecomputePower): pin mặt trời phát solarOutput × nắng (0 ban đêm, solarRainFactor khi mưa/bão); bình điện sạc bằng điện thừa, xả khi thiếu (batteryCapacity, batteryRate), lưu "charge" trong Save máy. Ô status.wind dùng chung: pin gửi hệ số nắng, bình gửi mức sạc 0–1.
- Máy ép (cần điện, juicerDraw) nhóm công thức Juicing = 3: cà chua / cà rốt / bí → nước ép. Chuồng gà (không cần điện) nhóm Laying = 4: bắp / hạt hướng dương → trứng; trứng chiên trên bếp (Cooking).
- Item mới: building.solar_panel, building.battery, building.juicer, building.chicken_coop (category 4, có trong ZimboBuildCatalog), consumable.egg, fried_egg, tomato_juice, carrot_juice, pumpkin_juice. Có công thức chế tạo.
- ZimboLandmarks + ZimboLandmarkConfig (Water/): địa điểm tự sinh theo seed chồng lên chunk có sẵn — ruộng bỏ hoang và bến cá ven hồ (cầu gỗ chìa ra hồ, thuyền). Lần đầu người chơi tới gần: rơi hạt giống / cá, đôi khi cần câu; lưu key "network.landmarks". PREFAB-FIRST: abandonedFarmPrefab, fishingDockPrefab.

## Bước 7 – Sửa không thấy hồ/vùng mới + gợi ý đặt ống (2026-12-16)
- Nguyên nhân: hồ chỉ sinh ngoài bán kính ~52 m quanh gốc World, tỉ lệ 22%/vùng 40 m; bến cá/ruộng bỏ hoang còn hiếm hơn → người chơi gần spawn không thấy.
- ZimboLakeField: luôn có 1 "hồ khởi đầu" ở một vùng sát spawn (cách gốc ~50–75 m, hướng theo Seed); thêm StarterLakeCenter, TryFindNearestLake.
- ZimboLandmarks: luôn có bến cá ở bờ hồ khởi đầu và ruộng bỏ hoang phía đối diện (~55 m); thêm TryFindNearest(kind).
- ZimboAdmin: lệnh /find lake|dock|farm (alias /nearest, /goto) dịch chuyển tới chỗ gần nhất để thử.
- Waterworks: CanPlaceClient trả lý do (máy bơm phải sát hồ…); ZimboWaterworksTools vẽ gợi ý phím + lý do dưới giữa màn hình khi cầm bộ phận ống nước.
- Chưa test trong Unity, chưa commit main.

## Bước 7b – Hiện dụng cụ trên tay, ô cuốc theo chuột, mở khóa đồ ống nước (2026-12-16)
- Đồ ống nước hiện "???" trong bảng chế tạo vì khóa LV 2–3: hạ ống, máy bơm, máy phun, van, bồn về LV 1 (máy bơm, máy phun vẫn cần Bàn chế tạo).
- ZimboHeldItemVisual: thêm Shape Hoe / WateringCan / FishingRod (id catalog item.held.shape.hoe|watering_can|fishing_rod, khối code dự phòng màu pack); IsHeldTool(); Survival.ServerHeldTick đồng bộ cả dụng cụ này.
- Online, ZimboPlayerMovement.AimPointWorld chỉ là điểm cố định 10 m theo hướng ngắm → ô cuốc luôn ở mép tầm với. Thêm ZimboFarmTools.TryMouseGround (raycast chuột xuống mặt phẳng chân người chơi); FarmTools và WaterworksTools dùng nó, giới hạn trong UseReach.
- Chưa test trong Unity, chưa commit main.

## 17/12/2026 — ĐỘNG VẬT ĐỨNG YÊN VẪN CHẠY HOẠT ẢNH DI CHUYỂN (working tree của `main`, CHƯA commit, CHƯA test Unity)
- **Phản hồi chủ dự án (nguyên văn):** "động vật đang bị luôn animation di chuyển".
- **Nguyên nhân:** `ZimboWildAnimal.Update` luôn tăng pha bước (`gait += dt * (running ? 16 : 7)`) và đung đưa chân 18° kể cả khi con vật đứng yên (lúc nghỉ hoặc trạng thái "dừng lại nhìn" mới thêm 16/12); hoạt ảnh chỉ đọc cờ `running` chứ không đọc chuyển động thật.
- **Sửa (`Scripts/Phu_UI_Building/Wild/ZimboWildAnimal.cs`):** đo tốc độ ngang thực tế từ quãng dịch chuyển Transform mỗi frame (làm mượt, bỏ qua dịch chuyển tức thời > 20 m/s), dùng cho cả Server và Client (Client đo trên vị trí đã nội suy từ Snapshot). < 0.15 m/s → chân thu về tư thế nghỉ (trọng số `gaitWeight` về 0, pha bước reset); đi chậm → bước nhỏ; ≥ ~3.5 m/s → sải dài nhanh như chạy. Cờ `running` giữ lại chỉ để tham khảo (`IsRunningFlag`), thêm `MeasuredSpeed`. `dotnet build Assembly-CSharp` không lỗi.
- **Cách test:** đứng gần hươu/thỏ cho nó dừng lại nhìn → chân phải đứng yên; đi lang thang → bước chậm; dọa cho chạy → sải nhanh; thử cả trên Client thứ hai.
