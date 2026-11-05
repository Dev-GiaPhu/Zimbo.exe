# Kiểm kê đối chiếu PostApocalypse Asset Pack v1.1.2 — Zimbo.exe

> **Loại tài liệu:** bằng chứng kỹ thuật về nội dung ZIP do người dùng cung cấp, KHÔNG phải quyết định gameplay hay bằng chứng đã triển khai Unity.
>
> **Ngày kiểm tra:** 06/11/2026. **Nguồn:** `PostApocalypse_AssetPack_v1.1.2 (1).zip` được người dùng tải trực tiếp vào cuộc trò chuyện (không đưa ZIP hay sprite lên GitHub).
>
> **SHA-256 của ZIP:** `cb4a761f4979412cfad43f42bd37598e1e8bcf6c49f930749c09884f86164937`.
>
> **Trạng thái đối chiếu:** `ZIMBO_PROJECT_CONTEXT.md` mục E đã có bản quét sơ bộ thư mục asset và cấu trúc Zombie_Small từ chat trước. Bản kiểm kê này bổ sung kiểm tra toàn ZIP, đặc biệt phân biệt `Enemies/Shot` với một loại Zimbo.

## 1. Tổng quan theo nội dung ZIP

Đã duyệt tên của toàn bộ 1.534 entry (1.387 tệp và 147 thư mục), kiểm tra tính toàn vẹn ZIP bằng `ZipFile.testzip` (không phát hiện lỗi CRC). Tổng kích thước dữ liệu chưa nén xấp xỉ 2,34 MB. File gồm **1.113 PNG**, **273 GIF**, **1 TXT (LICENSE.txt)**. Không có Unity prefab, Animator Controller, script C#, file `.meta`, Scene hoặc ScriptableObject trong ZIP.

| Thư mục | Tệp | Nội dung chính |
|---|---:|---|
| `Enemies/` | 181 | Zombie Small/Big/Axe và hiệu ứng Shot |
| `Character/` | 324 | Player Main, Gun/Pistol/Shotgun, Bat, Helmet; animation và effect |
| `Objects/` | 755 | Nature, Buildings, Vehicles, Buildable, Containers, Windows, Pickable và trang trí |
| `UI/` | 100 | Inventory, Menu, Crafting, Bullet Indicators, HP, Hunger |
| `Tiles/` | 24 | Background/Tileset, Buildings, fence, roof và wire-fence |
| Gốc ZIP | 3 | `LICENSE.txt`, `Little Guide_Environment.gif`, `Little Guide_Player.gif` |

Đây là số **tệp nguồn**, KHÔNG phải số lượng item độc nhất, prefab hoặc tính năng hoàn chỉnh.

## 2. Nhóm Enemies — bằng chứng đúng từ ZIP

| Thư mục | PNG | GIF | Chứng cứ |
|---|---:|---:|---|
| `Enemies/Zombie_Small/` | 20 | 20 | Một nhân vật zombie, nhiều hướng và animation |
| `Enemies/Zombie_Big/` | 20 | 20 | Một nhân vật zombie, nhiều hướng và animation |
| `Enemies/Zombie_Axe/` | 50 | 47 | Một zombie có các trạng thái mang rìu, không rìu và bộ hình rìu |
| `Enemies/Shot/` | 2 | 2 | Chỉ hai hiệu ứng `shot_1`, `shot_2`, mỗi hiệu ứng 3 frame; **không có nhân vật `Zombie_Shot`** |

### Zombie_Small
- Hướng: `Down`, `Up`, `Side`, `Side-left`.
- Mỗi hướng có `Idle` (6 frame), `Walk` (6 frame), `First-Attack` (4 frame), `Second-Attack` (11 frame).
- `First-Death` (6 frame) và `Second-Death` (7 frame) **chỉ có Side và Side-left**, không có Death Up/Down.
- Ví dụ: `Enemies/Zombie_Small/Zombie_Small_Side_Second-Attack-Sheet11.png`. Bản quét cũ ở Context mục E đã ghi đúng 20 PNG + 20 GIF và phạm vi Death bên; giữ nguyên các ràng buộc đó.

### Zombie_Big
- Bốn hướng `Down`, `Up`, `Side`, `Side-left`.
- Mỗi hướng có `Idle` (6 frame), `Walk` (8 frame), `First-Attack` (8 frame), `Second-Attack` (15 frame).
- `First-Death` (7 frame), `Second-Death` (8 frame) **chỉ có Side và Side-left**.
- Ví dụ: `Enemies/Zombie_Big/Zombie_Big_Down_Second-Attack-Sheet15.png`.
- Tên Big và độ dài animation KHÔNG tự quyết định HP, damage, tốc độ hoặc vai trò của enemy trong code.

### Zombie_Axe
- Bản **có rìu**: `Enemies/Zombie_Axe/Zombie_Axe_...` và `Enemies/Zombie_Axe/Gif/`; có `Idle` (6 frame), `Walk` (8 frame), `First-Attack` (7 frame), `Second-Attack` (9 frame) ở đủ bốn hướng; Death 6/7 frame ở Side/Side-left.
- Bản **không rìu**: `Enemies/Zombie_Axe/No-Axe/`, gồm **20 PNG và 20 GIF**; có Idle, Walk, First-Attack (7 frame), `Taking-Axe` (3 frame) ở bốn hướng; hai animation Death ở hai hướng bên. **Không có `Second-Attack` riêng trong thư mục No-Axe**.
- **Rìu tách riêng**: `Enemies/Zombie_Axe/Axe/`, gồm **11 PNG và 7 GIF** (thrown/landing/landed); các GIF `Thrown` có 9 frame, `Landing` có 5 frame, theo những hướng được cung cấp.
- Điều này **hỗ trợ mỹ thuật cho khả năng ném rìu, rìu tiếp đất và động tác lấy lại rìu**, nhưng chưa chứng minh hành vi AI, thu hồi rìu hoặc collision/damage đã được code. `No-Axe` là trạng thái/biến thể hình ảnh của Zombie_Axe, không tự động là enemy độc lập thứ tư.

### Shot không phải Zombie thứ tư trong ZIP
- `Enemies/Shot/shot_1-Sheet3.png` (21×6 px), `shot_1.gif` (7×6 px, 3 frame).
- `Enemies/Shot/shot_2-Sheet3.png` (18×6 px), `shot_2.gif` (6×6 px, 3 frame).
- Kiểm tra hình cho thấy đây là hiệu ứng pixel nhỏ; **không có Idle, Walk, Attack, Death, prefab hay hình nhân vật** của `Zombie_Shot` trong ZIP.
- **Hệ quả đối với Q397:** người dùng đã chọn phương án “cả 4 loại hiện có thuộc V1”, trong khi danh sách `Small, Big, Axe, Shot` do AI đưa ra trước đó đã coi nhầm `Shot` là loại Zimbo. Giữ **nguyên lịch sử Q397** và đánh dấu **cần người dùng làm rõ phạm vi loại thứ tư**; không âm thầm đổi kết quả sang chỉ 3 loại hoặc tự tạo ZimboShot.
- **Q403 vẫn chưa được người dùng trả lời**. Không dùng lựa chọn Q403 A cũ (`Shot` tấn công tầm xa) để tự xác nhận hành vi gameplay.

## 3. Nhân vật, vũ khí, vật phẩm, UI

- `Character/Main/`: `Idle`, `Run`, `Punch`, `Pick-up`, `Death` với sheet/GIF theo hướng; `Character/Bat/` và `Character/Helmet/` cung cấp visual phụ.
- `Character/Guns/`: `Pistol`, `Gun`, `Shotgun` có các bộ hình idle/run, shoot, reload (Shotgun còn nhiều tổ hợp reload), fire muzzle và hình đạn/vỏ đạn. Bộ `Character/Guns/Shotgun/` có nhiều ảnh cho số lần nạp cụ thể; không coi số frame là ammo capacity đã chốt.
- `Objects/Pickable/`: đúng 13 PNG, gồm ammo-crate ba màu, bullet-box ba màu, `Bandage`, `Bat`, `Canned-food`, `Canned-soup`, `Gun`, `Pistol`, `Shotgun`. Không thấy file hình đồ uống/water thuộc chính thư mục `Objects/Pickable/`.
- `UI/Inventory/Objects/`: 20 icon, bao gồm Bandage, Bat, đạn/hộp đạn, đồ ăn, súng, first-aid kit (đỏ/trắng), wall/gate, rock. Có **icon** không chứng minh có **world pickable sprite** tương ứng.
- `UI/` có sẵn HP/Heart, Hunger, Inventory, Crafting, Menu, Bullet Indicators; **không có thư mục/file UI Thirst riêng** trong ZIP. Hệ khát đã chốt của game vì vậy cần hình UI phù hợp khi triển khai, không giả định pack cung cấp sẵn.
- `Objects/Buildable/`: bộ Wooden và Reinforced wall/gate với ảnh đóng/mở; `Objects/` còn có Nature, Vehicles, Buildings, Container, Windows và nhiều vật trang trí. `Tiles/` có các tile set, fence và roof.
- Kiểm kê chỉ xác nhận **tệp hình**. Không chứng minh crafting recipe, loot table, UI hoàn thiện, cách điều khiển, AI, thời gian gameplay hay hệ thống damage trong Unity.

## 4. Điều kiện sử dụng được cung cấp trong ZIP

`LICENSE.txt` ghi: miễn phí cho mục đích **phi thương mại**; sử dụng trong dự án **thương mại** phải thanh toán tối thiểu **2 USD** (hoặc hơn); **không được phân phối lại** bộ asset dưới dạng gốc hay sửa đổi; ghi công là tùy chọn nhưng được khuyến khích. Đây là nội dung license trong ZIP, **chưa kiểm chứng tình trạng giấy phép/mua hàng của tài khoản người dùng**. Không đưa ảnh/source asset lên nhánh tài liệu AI hoặc công bố lại ZIP.

## 5. Quy tắc sử dụng hồ sơ kiểm kê

1. Với câu hỏi dựa trên asset, đọc tài liệu này và Context mục E trước khi đề xuất hoặc code.
2. Tên thư mục hoặc GIF chỉ chứng minh tài nguyên hình có sẵn; mọi quyết định về hành vi, sát thương, tầm đánh, độ khó, spawn, AI phải dựa trên GDD đã chốt hoặc cần được duyệt.
3. Không tự tạo animator, animation Death Up/Down, enemy `Zombie_Shot`, trạng thái/clip không có trong ZIP.
4. Kết quả này là quét **tệp ZIP nguồn v1.1.2**. Trạng thái import vào Unity, slicing, prefab, component, code và asset người dùng thêm bên ngoài pack phải được kiểm chứng riêng trong repository/Unity khi cần.

## 6. Quyết định phạm vi từ người dùng sau kiểm kê (06/11/2026)

**[ĐÃ CHỐT, ƯU TIÊN Q397 CŨ]** Người dùng xác nhận “3 loại theo asset”. Game V1 dùng **Zombie_Small, Zombie_Big, Zombie_Axe** là ba loại Zimbo; Shot chỉ là hiệu ứng và No-Axe là trạng thái visual của Axe. Lịch sử Q397 có lựa chọn “4 loại” do AI gọi nhầm Shot là enemy; người dùng đã đính chính sau kiểm kê. Xem GDD mục “Đính chính phạm vi V1: 3 loại Zimbo theo asset”. Các quy tắc spawn Q398–Q402 chỉ áp dụng ba loại. Q403 chưa chốt.
