# ZIMBO.EXE — PROJECT HANDOFF / LIVING CONTEXT FOR NEW CHATGPT CHATS

> **MỤC ĐÍCH:** Đây là hồ sơ bàn giao **KỸ THUẬT** và trạng thái kiểm thử cho mọi chat về Zimbo.exe. Khi chuyển chat hoặc đề xuất hệ thống mới, **PHẢI đọc cả `ZIMBO_GAME_DESIGN_DOCUMENT.md` trên nhánh `ai-context` để hiểu game ĐANG HƯỚNG TỚI GÌ**; sau đó đọc hồ sơ này để biết dự án ĐANG CÓ GÌ, và đọc roadmap để biết CÒN LÀM GÌ. GDD là nguồn thiết kế, không được lấy code hiện có thay thế ý định game của người dùng. Đọc đúng code/asset mới nhất; GitHub có thể lạc hậu so với Unity cục bộ.
>
> **PHẠM VI QUYỀN GHI GITHUB (CỰC KỲ QUAN TRỌNG):** Người dùng cho phép AI cập nhật **ZIMBO_PROJECT_CONTEXT.md** và, khi được yêu cầu cập nhật bộ luật chung, **AI_PROJECT_WORKING_RULES.md** — cả hai **CHỈ trên nhánh `ai-context`**. Mọi tài liệu chỉ dành cho AI (quy tắc, hồ sơ, tiến độ, bàn giao, changelog ngữ cảnh, checklist AI) nếu được cho phép tạo/cập nhật cũng **chỉ được commit trên `ai-context`**, **KHÔNG BAO GIỜ** trên `main` hoặc bất kỳ nhánh gameplay/feature đang làm. Việc này không mở rộng quyền ghi tùy ý lên file khác. Không sửa gameplay/Editor/code/asset trên GitHub; gửi **nguyên file trực tiếp trong chat** để người dùng tự áp dụng.
>
> **CẬP NHẬT HỒ SƠ TRONG PHẠM VI ĐƯỢC PHÉP:** Khi đang làm việc với người dùng và có thông tin mới, tính năng được kiểm thử hoặc yêu cầu thay đổi, đọc bản mới nhất và cập nhật **ZIMBO_PROJECT_CONTEXT.md trên `ai-context`**. Nếu người dùng yêu cầu sửa luật dùng chung, cập nhật **AI_PROJECT_WORKING_RULES.md trên `ai-context`**. Không ghi bất kỳ tài liệu AI nào vào `main`/nhánh người dùng đang làm; không cập nhật file khác nếu chưa được ủy quyền. Không có khả năng tự cập nhật ngoài phiên làm việc hoặc thiếu công cụ; nếu không cập nhật được, báo rõ và đưa nội dung cần đồng bộ.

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
- **BẮT BUỘC TÁCH NHÁNH TÀI LIỆU AI:** Mọi quy tắc, tiến độ, nhật ký, hồ sơ, checklist và tài liệu phục vụ riêng AI phải ở nhánh **`ai-context`** trong repository này; **không commit vào `main`, bất kỳ nhánh feature hay nhánh người dùng đang làm**. Quyền cập nhật hiện tại chỉ dành cho hai file đã được người dùng yêu cầu: **`ZIMBO_PROJECT_CONTEXT.md`** và **`AI_PROJECT_WORKING_RULES.md`**, đều trên `ai-context`. Các file khác cần chỉ thị riêng; GitHub gameplay chỉ đọc.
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
1. Đọc toàn bộ file. Xác nhận rõ các vấn đề đang triển khai & các phần chưa xác minh; **không hỏi lại những gì đã ghi rõ**.
2. Kết nối và **chỉ đọc** GitHub repo trên main; kiểm tra HEAD, tree, script, asset, prefab và Editor liên quan. Nếu không có quyền đọc repo private, nói rõ; không giả vờ đã đọc.
3. Với các script đã được sửa CHỈ Ở UNITY/CHAT mà GH còn cũ, phải đối chiếu bản mới nhất có trong chat, hoặc lấy bản local khi việc sửa đòi hỏi độ chính xác. **Không viết lại từ bản GH cũ làm mất tính năng.**
4. Lập danh sách phụ thuộc trước khi đổi code (Player/EnemyVisual/EnemyHealth/Projectile/Editor/Prefab/Data).
5. Gửi **nguyên file C#** cho TẤT CẢ file được thay; code trực tiếp trong chat; hướng dẫn Inspector ngắn, chính xác. Không tạo download artifact thay cho code.
6. Khi người dùng nói đã test xong hoặc thay đổi yêu cầu: cập nhật duy nhất **ZIMBO_PROJECT_CONTEXT.md** tại GitHub (read current content SHA rồi update). Ghi ngày, kết quả, thay đổi, phần chưa kiểm thử. **Không ghi các file khác**.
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


## R. Policy: context branch + Bullet Impact v1 (2026-10-30)

- User explicitly dislikes separate context documentation commits in **main**. IMPORTANT: GitHub changes to a tracked file **always create a commit**. A branch `ai-context` was created based on main. From now on update **only `ZIMBO_PROJECT_CONTEXT.md` on branch `ai-context`**; NEVER update main for documentation unless explicitly requested. Future chats must use `ref: ai-context` when reading file to get latest handoff, not assume main has latest context. This leaves main commit history focused on user-driven gameplay commits. Historical doc commits already on main remain historical; we cannot delete them just by moving updates to a branch.
- The user committed `Complete Weapon Combat, Reload and Enemy Hit Feedback` on 2026-10-30 (commit `54159d1fd2c6`, merged in main commit `170b8b44f84a`). Latest GitHub main has `ZimboProjectile.ConfigureWeaponImpact()` and `ZimboEnemyHealth`, no Bullet Impact manager/prefab.
- User explicitly began **Bullet Impact System**. Use existing Projectile SphereCast collision `RaycastHit` before destruction; detect Enemy by `ZimboEnemyHealth` on collider parent and classify non-Enemy via optional `ZimboImpactSurface` component on collider or parent. Suggested surface categories: Zimbo, Soil/Grass, Wood, Metal, Stone, Default.
- **v1 design sent in chat**: one new `ZimboImpactSurface.cs` enum/marker component; new `ZimboImpactEffects.cs` scene manager with Inspector fields for per-surface ParticleSystem prefab, pool active/inactive, auto-return when `IsAlive(true)==false`, orientation along hit.normal (Particle System local +Y); full replacement of `ZimboProjectile.cs` adding call into impact manager on hit while preserving damage/WD/death/light/sprite physics. No changes to Combat, WeaponVisualDirection, Health, scripts on GitHub. Actual ParticleSystem prefabs are NOT found in GitHub tree and must be authored in Unity and linked; can reuse a generic prefab temporarily for all slots. Do not claim effects visible before those are assigned.
- Pool uses no per-hit ParticleSystem Instantiate after warming up/reusing, subject to maxActive; visual-only impacts should not change damage and should not create additional lights/shadows.
- Reminder Unity XZ bullets move horizontally: ground on horizontal plane may not receive hits unless projectile physically intersects it; surface marker enables Soil/etc for hit colliders and default fallback applies.
- Status **NOT YET TESTED IN UNITY**. Once tested & confirmed, remind user to manually commit gameplay files, suggested message `Add Pooled Surface Bullet Impacts`. Only GitHub-write file above on `ai-context`.


## S. Restarted Bullet Impact integration after cleanup (2026-10-30)

- User completed local Git sync of `main` to clean gameplay commit `54159d1` after moving remote main ref with force-with-lease; user said "oke xong rồi tiếp tục đi". We have **not** independently observed their local `git log`, but GitHub main confirmed `54159d1`. Do not try to rewrite main history again; avoid any future writes to main from assistant.
- Read latest `Assets/_Project/Scripts/Player/ZimboProjectile.cs` from GitHub main SHA `54159d1`: contains `ConfigureWeaponImpact(WeaponData)`, `Initialize(direction,speed,range,radius,mask,owner,camera,sortingLayer,sortingOrder,log)`, SphereCastAll, `ZimboEnemyHealth.TakeDamage(...)`, billboard visual. No Particle manager on main.
- Reissued **ONE full replacement** `ZimboProjectile.cs` preserving all existing code and adding `spawnImpactEffect=true` and `ZimboImpactEffects.PlayImpact(hit, health != null)` before damage. Also reissued complete new scripts `ZimboImpactSurface.cs` (enum Default/Ground/Wood/Metal/Stone) and `ZimboImpactEffects.cs` (ParticleSystem per-surface, dedicated Zimbo prefab, fallback Default, prewarm/pooling, return on IsAlive(false), impactPoint/normal rotation, debug).
- User must create `Assets/_Project/Scripts/Combat/` and prefab `PF_Impact_Test` with non-looping, PlayOnAwake off, Burst and URP particle material; put one `ZimboImpactEffects` manager in Scene; set Default/Zimbo/Ground prefab slots; add Surface marker to Wood/Metal/Stone colliders. For reliable test shoot an upright 3D Cube at muzzle height, not horizontal floor (bullets travel XZ). Verify collision layers include targets.
- On Scene GameObject `ZimboImpactManager`: Inspector `Log Impacts` optional; particle prefabs MUST Looping Off, Play On Awake Off, Stop Action None, Simulation Space World. No lights to avoid shadow atlas warning. Effects added only on actual hits.
- **NOT YET tested or confirmed in Unity**; after user confirms functioning, remind user to manually commit with `Add Pooled Surface Bullet Impacts`. Keep all documentation updates strictly on branch `ai-context`, preserving clean main.


## T. One-click Unity Editor Particle prefab setup (2026-10-30)

- User asked if Particle System test prefab can be generated with a script instead of manual Inspector work. Provided complete Unity Editor-only `Assets/_Project/Scripts/Editor/ZimboImpactSetupEditor.cs` (not written to gameplay repository) with menu `Tools > Zimbo > Generate Impact Effects`.
- Editor generator requires `ZimboImpactEffects.cs` already present/compiled; creates folders `Assets/_Project/Prefabs/Combat/Impacts/`, material `M_ImpactParticle.mat` using `Universal Render Pipeline/Particles/Unlit`, six distinct prefabs `PF_Impact_{Default,Zimbo,Ground,Wood,Metal,Stone}`, shapes/colors/burst/count/lifetime/material. It creates or reuses Scene `ZimboImpactManager` and fills all six serialized prefab fields automatically.
- **Important**: ParticleSystem Cone emits along local +Z; generator sets `shape.rotation=(-90,0,0)` to align emitted direction with local +Y, because runtime manager defaults `prefabEmissionAxis=Vector3.up` and uses Quaternion.FromToRotation to align with hit normal. Does not add lights.
- Script **does not overwrite existing prefab/material assets** on subsequent runs; Scene manager refs may be reassigned. Save Scene after generation. User must still add `ZimboImpactSurface` to test Cube, test under Unity; script not yet installed, tested, or committed by user.
- Do not generate such assets in GitHub or commit them; user pastes code manually, tests, then commits gameplay when confirmed. Never write docs to main; `ai-context` only.


## U. Bullet Impact visual quality V2 request (2026-10-30)

- User tested the V1 generated Impact Particle Prefabs and reported **all effects are tiny opaque square dots**, not visually credible, with **no obvious outward-flying streaks**. This is a clear rejection of V1 visuals, not a confirmed success. Prior V1 generator used tiny sizes (~0.045-0.09 units), slow speeds, simple generic particle material and single layer. Do not describe V1 as complete.
- Assistant created replacement editor code `ZimboImpactSetupEditor.cs` as a full downloadable C# file, path `/mnt/data/ZimboImpactSetupEditor.cs` in that conversation (sandbox path not reusable across sessions), generates **V2** visual FX without changing combat or Projectile:
  - New `Assets/_Project/Prefabs/Combat/Impacts/V2/` folder, **six prefabs** `PF_ImpactV2_{Default,Zimbo,Ground,Wood,Metal,Stone}`, separate from V1 and not overwriting preexisting V2 files.
  - Procedural Texture2D soft circular alpha and tapered narrow streak, saved .asset; two separate URP/Particles/Unlit transparent materials with textures as Base Map.
  - Each prefab has parent ParticleSystem flash/core and 3 children ParticleSystems `Fast_Streaks`, `Flying_Debris`, `Soft_Dust`. Sparks/debris use `ParticleSystemRenderMode.Stretch` with lengthScale/velocityScale and speed ranges around 2.6..5.5 units/s, life ~.17-.31s, so actual outward trails; dust billboards visibly bigger and longer-lived; `OverallScale=2.0f` constant to increase scale. Particle cone shape rotated -90° X to emit local +Y and existing runtime manager orients +Y toward hit.normal.
  - Original `ZimboImpactEffects` manager with `Play(true)/Stop(true)/IsAlive(true)` supports nested child ParticleSystems; new menu `Tools > Zimbo > Generate Better Impact Effects (V2)` auto reassigns 6 new prefab refs in Scene manager. Requires user to replace prior `Assets/_Project/Scripts/Editor/ZimboImpactSetupEditor.cs`, **not add another class with same name**. User needs to save Scene; no changes to `ZimboProjectile.cs`, `ZimboImpactEffects.cs`, or `ZimboImpactSurface.cs`.
  - Key caveat: generator intentionally does not overwrite existing V2 prefab/material assets when rerun; adjust prefab via Inspector or deliberately delete generated V2 assets before regeneration. User can tune `OverallScale` and select V2 prefabs in Inspector to alter speeds and sizes.
  - **No Unity compilation or visual test performed by assistant.** User must test with a vertical Collider at muzzle height. No shadows/lights added.
- Context handling: **only** GitHub `ai-context` branch is updated by assistant; `main` untouched. Once tests pass, ask user to commit gameplay/assets.


## V. Bullet-through passable bushes: leaf burst feature proposal (2026-10-30)

- User wants **bullets passing through nonblocking grass bushes to kick up flying green leaves**, even when bullets do not stop. Important distinguish pass-through **decorative bushes** from existing `Grass` XZ **terrain Tilemap/MeshCollider used for NavMesh and ground**. Do NOT attach leaf triggers to entire ground tilemap.
- Delivered **complete inline C# (NO downloads)** for:
  1. NEW `Assets/_Project/Scripts/Combat/ZimboGrassBulletPassThrough.cs`: `ZimboGrassBulletPassThrough` component holds `leafBurstPrefab`, `OnBulletPassed(position,direction)`, and `ZimboGrassLeafPool` internal class using shared pooled ParticleSystem instances with max active 96/max idle 32, Play/Stop/IsAlive recursive, upward and slightly forward leaf burst.
  2. FULL REPLACEMENT `Assets/_Project/Scripts/Player/ZimboProjectile.cs` built on current local V1/V2 Particle support: preserves `ConfigureWeaponImpact`, `Initialize`, actual enemy damage/knockback/death, `ZimboImpactEffects.PlayImpact`, billboard logic, WD. In `TryFindHit`, SphereCastAll with `QueryTriggerInteraction.Collide`, two-pass: select nearest real blocking collider while skipping **marked grass triggers**, then fire grass events up to distance of nearest solid and dedupe using `HashSet<int>` per projectile. Note Unity initial overlap hits may have `RaycastHit.point==Vector3.zero`, so fallback to projectile position if hit.distance==0. Does not prevent normal solid-collider hits.
  3. NEW `Assets/_Project/Scripts/Editor/ZimboGrassLeafSetupEditor.cs` generates procedural alpha leaf-shaped texture plus soft dust texture, two URP/Particles/Unlit materials, 2-layer `PF_GrassLeafPassThrough.prefab` at `Assets/_Project/Prefabs/Combat/Impacts/Grass/`; menu `Tools/Zimbo/Grass/01 Generate Leaf FX`. Menu `02 Add Trigger To Selected Bushes` creates/reuses child `BulletGrassTrigger` with trigger BoxCollider (default center y .55 / size 1.2,1.3,1.2), marker component, and assigns leaf prefab automatically for selected bush scene objects. Child inherits parent layer.
- **Setup requirements:** Collider must be `isTrigger=true`, marker on it or parent, trigger Layer MUST be included in `ZimboWeaponCombat.Projectile Hit Layers`; if bush has separate nontrigger physical blocking Collider on bullet path, that still blocks; disable/remove only bush-specific blocking Collider if intended to be passable. Adjust BoxCollider center/size to sprite and muzzle height in 2.5D XZ world. Projectile does not need Rigidbody because it uses explicit Physics.SphereCastAll. User may select multiple bush GameObjects in Hierarchy and run menu 02, then save scene; don't attach to ground tilemap.
- User specifically requires complete file code inline in response, NEVER .cs download links. No Unity compile/runtime test yet; test trigger collision, pass-through, leaf direction/scale, no double burst, hit enemies behind bushes, no main commits. Keep docs updates on branch `ai-context` ONLY.


## W. Grass trigger hierarchy design correction (2026-10-30)

- User rejected the unnecessary `BulletGrassTrigger` CHILD GameObject created by the first leaf-FX Editor setup. For decorative/passable bushes, **attach `BoxCollider` with `isTrigger=true` and `ZimboGrassBulletPassThrough` directly to the existing grass bush GameObject**, assign `leafBurstPrefab` there. Avoid Hierarchy proliferation. `ZimboProjectile.GetPassThroughGrass` already supports this because it calls `collider.GetComponentInParent<ZimboGrassBulletPassThrough>()` and checks `isTrigger`.
- For bushes with existing blocking colliders, do **not** silently change solid physics to triggers; add a separate trigger BoxCollider on the SAME GameObject or use a child only in exceptional cases where separation is necessary. Solid collider will still block bullets until separately configured.
- **Need change** `ZimboGrassLeafSetupEditor.cs` menu 02 to attach `BoxCollider` and marker directly to selected roots, not make a child. Original script has NOT YET been revised or tested; don't claim menu 02 currently does this. User has explicitly requested all replacement `.cs` files FULLY INLINE in chat, never downloadable source files.

 
## X. Surface-specific Impact V3 + grass-leaf palette fix (2026-10-30)

- User screenshot `Screen Shot 2026-10-30 at 20.09.42.png`: vegetation dark, muted olive/pixel art; previously generated leaf particles unnaturally vivid lime green. User reports V2 Bullet Impact fast streak/sparks firing for **Zimbo and wood/trees and other nonmetal surfaces**, making every hit look alike; they want physically differentiated FX.
- Analysis: old V2 `ZimboImpactSetupEditor.cs` included `Fast_Streaks` in **all six prefab variants**, merely tinted and changed counts. Fix by **full inline replacement** editor generator `ZimboImpactSetupEditor.cs` with menu `Tools/Zimbo/Generate Material Impacts V3`; creates independent V3 prefabs in `Assets/_Project/Prefabs/Combat/Impacts/V3/` (does not overwrite V1/V2), creates soft/shard/streak/drop alpha textures + URP/Particles/Unlit materials. Material-specific composition: Metal only sparks/stretched yellow streaks + metal fragments; Zimbo muted red droplets + soft red hit (no streaks); Wood brown splinters/dust; Stone grey chips/dust; Ground earth/soil/dust; Default neutral chips/dust. Auto assign six prefabs to existing `ZimboImpactEffects` scene manager. Needs user to run menu in Editor and save scene. Existing manager selection via `ZimboImpactSurface` marker still required: set Wood/Stone/Metal surfaces explicitly; unmarked uses manager `unmarkedSurface` fallback.
- Grass tint solution **full inline replacement** `ZimboGrassBulletPassThrough.cs`: per-bush serialized `leafTint` default dark muted olive (0.29,.36,.19), boolean `applyLeafTint`; pooled ParticleSystem root startColor overridden at each emission, child dust startColor muted with low alpha; prevents reused pool retaining another bush's tint. No child GameObjects added to grass bush.
- Grass setup editor **full inline replacement** `ZimboGrassLeafSetupEditor.cs`: existing menu 01 generates leaf FX if needed, 02 directly adds root trigger, component, assigns prefab **and automatically samples bush SpriteRenderer pixel color** (GPU Graphics.Blit textureRect to tiny RenderTexture, ReadPixels, weighted green-biased average, HSV clamp max value .52 to avoid neon, doesn't require source texture importer Read/Write), removes safe known legacy `BulletGrassTrigger` child. NEW menu `Tools/Zimbo/Grass/03 Match Leaf Colors On Selected Bushes` for already configured grass bushes, no need to re-add trigger. User can manually tweak `leafTint` in Inspector after sampling.
- All 3 files have been supplied as complete inline C# CodeBlocks; **NO downloadable code files**. `ZimboProjectile.cs`, `ZimboImpactEffects.cs`, combat, Reload unchanged. Not tested in Unity; user to paste, compile, run V3 generator and 03 Match Leaf Colors, check material markers and save scene. No writes to main. Await confirmation before suggesting gameplay commit.


## Y. Impact V4 physics + adjustable profiles / optional object color and texture (2026-10-30)

- User wants Impact V3 effects somewhat smaller, **editable toggle and parameters for all impact types**, fake static-angle Zimbo red droplets fixed by random rotation/spin and gravity/ground collision, physics for debris/sparks, particles shrinking to zero after lifetime, optional use of object appearance colors or original sprite texture for fragments.
- Delivered **COMPLETE INLINE** replacements (no downloaded .cs files) for:
  1. `Assets/_Project/Scripts/Combat/ZimboImpactSurface.cs`: retains enum `Default/Ground/Wood/Metal/Stone` and serialized `surfaceType`, adds `overrideImpactColor`, `impactColor`, `useSourceSpriteTexture`, optional `sourceSpriteRenderer`, `ResolveSpriteRenderer()`. Existing components preserve type.
  2. `Assets/_Project/Scripts/Combat/ZimboImpactEffects.cs`: retains per-type ParticleSystem prefab serialized field names and `PlayImpact(RaycastHit,bool)` signature (no projectile code change), adds `overallSize=0.7f`, per-type serializable `ImpactSettings` (enabled, amount/size/speed/lifetime multipliers, enable physics/gravity/bounce/dampen, random rotation/spin speed, shrink over lifetime, match object color, source sprite texture). Unity 6 ParticleSystem 3D World collision, adjustable `particleCollisionLayers` (set to actual **ground/solid 3D Collider layers**, avoid player/grass triggers), randomness/spin for moving debris and Zimbo droplets, size over life curve ending zero, pool snapshots reset to original prefab on reuse. Prewarm/max active etc preserved.
- Dynamic color matching: explicit marker override preferred, else when `matchObjectColor` enabled sample 6×6 sprite pixels once (cached per Sprite; requires Texture Importer Read/Write for readable sprites), else use nonwhite SpriteRenderer.tint. Child physical debris layers tinted while dust/core stay prefab tones. Optional `useSourceSpriteTexture` via ParticleSystemRenderer.SetPropertyBlock for layer names containing Fragment/Splinter/Debris/Soil; uses `_BaseMap`/`_MainTex` and texture ST from Sprite.textureRect; OFF by default and atlas/URP shader may not crop exactly. Note that texture sampling is not guaranteed and is optional; user can manually override impactColor. No automatic mesh generated from object's sprite.
- **Important integration:** Existing Impact V3 prefabs in Unity remain; no changes to V3 editor generator nor to `ZimboProjectile.cs`, `ZimboWeaponCombat.cs`, Reload, grass leaf scripts. `ParticleSystem` world physics is NOT per-particle Rigidbody; ground collision requires a 3D collider (e.g. Grass terrain MeshCollider at XZ plane). With some Camera/SpriteRenderer setups billboard particle remains camera facing, but random startRotation and rotationOverLifetime create appearance of tumbling while it moves. Default Zimbo profile size .7, lifetime 1.6, gravity 1.5, bounce .06, dampen .72, spin 6; global overallSize .7; Metal profile bounce .35, gravity 1.25; Wood bounce .16 gravity .95.
- **Known caveat**: Settings are serialized and reconfigured during each PlayImpact; tests not run in Unity. If user reports compile errors, repair with FULL inline replacement. Another caveat: world collision Quality.High with lots of pellets and effects may be expensive; user can disable physics per surface and reduce amount/maxActive. After testing, remind user to commit manually. NEVER commit code or docs on `main`; only docs on `ai-context`.


## Z. Latest: AK grass pass-through + Impact physics + verbose Vietnamese Inspector Tooltips (2026-10-30)

- User reported three live issues: (1) Metal sparks too long compared with V2, (2) impact fragments (particularly Zimbo droplets) do not appear to fall, collide with XZ 3D ground, or rest briefly; (3) AK projectiles do not trigger leaf effects from pass-through grass. Also UnityException `CreateImpl is not allowed ... MonoBehaviour constructor / instance field initializer` at `ZimboImpactEffects.cs:230` caused by `new MaterialPropertyBlock()` in field initializer.
- Assistant supplied full replacement `ZimboImpactEffects.cs` and `ZimboProjectile.cs` in prior response; then **user explicitly requested detailed Vietnamese Tooltip on EVERY Inspector setting and detailed code annotations as earlier milestones**. Current assistant turn reissues **BOTH COMPLETE files inline with clear Vietnamese Inspector descriptions**; never attach/download .cs files. Only gameplay source code is for user to paste into Unity; not committed by assistant.
- Impact manager: `MaterialPropertyBlock` field is DECLARED uninitialized, constructed in `Awake()`; serialized per-surface ImpactSettings and prefab fields preserved, `overallSize`, physical debris min lifetime, 3D ParticleSystem World Collision, gravity, bounce/dampen, random spin, shrink lifetime, optional object sprite color/texture, Metal spark length/velocity/speed (~V2), object pool. User needs actual XZ terrain 3D MeshCollider and `Particle Collision Layers` matching ground for any ground collision; ParticleSystem is not Rigidbody. Settings values in previously serialized Scene override new code defaults; inspect Inspector and adjust.
- Projectile: retains weapon-configured damage, Knockback, DeathVariant, billboard/Muzzle/LightAnchor, spherecast solid collision and V3/V4 surface FX; grass uses separate `Physics.OverlapCapsuleNonAlloc` to detect pass-through grass triggers independently of solid hit layer mask; `grassTriggerLayers` default all, `grassDetectionRadius` .28, per-projectile `HashSet<int>` dedup, scan only up to first real solid wall, `GetGrassMarker` requires `isTrigger` and a `ZimboGrassBulletPassThrough` component on trigger or parent.
- Unity scene setup: Set `ZimboImpactManager > Particle Collision Layers` to actual ground layer (3D Collider, not Grass decorative Trigger); enable World Collisions & usePhysics per material; `metalSparkLength` initial 2.6 and `metalSparkSpeedMultiplier` initial .7; prefab V3 still referenced. On EACH AK projectile prefab, ensure `Enable Grass Interaction=true`, `Grass Trigger Layers` covers grass Collider's layer, `Grass Detection Radius` adjust as needed; check `ZimboGrassBulletPassThrough` on exact passable bush GO and trigger BoxCollider. The three gun projectile prefabs can have different serialized values. The system excludes grass trigger from stopping bullets only if marker recognized. Test without changing Combat/Reload.
- **NOT YET confirmed compiling or working in user's Unity for latest patch.** Main branch remains clean gameplay commit `54159d1`. Only document updates on `ai-context`, NEVER write code / .md to main. When user confirms working, prompt them to commit gameplay snapshot manually.


## AA. URP Lit particle rendering and 2.5D occlusion correction (2026-10-30)

- User reported that **all Bullet Impact and Grass Leaf particles appear over objects even when behind them**, and objects use game lighting but generated Particle materials are `URP/Particles/Unlit`. User wants natural object occlusion and lit Particle materials.
- Inspected repo rendering assets: `Assets/Settings/PC_Renderer.asset` is **URP 3D Universal Renderer**, not 2D Renderer; `Assets/Settings/PC_RPAsset.asset` has depth texture and Forward rendering. `Assets/_Project/Art/Material/M_Pixel.mat` / `M_Pixel_Emission.mat` use **alpha clipped opaque materials** with **`_ZWrite=1` and render queue 2450**, which should write depth for pixel sprites using them. Original V3 particle generator sets `ParticleSystemRenderer.sortingOrder=90` (Grass 100/90), and generates `Universal Render Pipeline/Particles/Unlit` materials.
- Supplied new **COMPLETE C# INLINE** Editor-only tool `Assets/_Project/Scripts/Editor/ZimboParticleRenderSetupEditor.cs`. Menu: `Tools > Zimbo > Particles > Configure Lit and Occlusion`. EditorWindow with detailed Vietnamese GUI tooltips for Simple Lit (default) vs Lit, Sorting Layer, Sorting Order (default 0 rather than 90/100), Receive Shadows, optional conversion of custom materials (OFF default), selecting Impact V3/Grass/V2 prefab folders. Tool scans existing prefabs, uses PrefabUtility.LoadPrefabContents/SaveAsPrefabAsset, preserves small relative internal sorting order (e.g. leaf front of dust), sets particle renderers' sortingLayerName/sortingOrder and shadowCastingMode Off, receiveShadows configurable. Clones existing URP/Particles/Unlit shared materials into `Assets/_Project/Prefabs/Combat/Impacts/LitMaterials/`, preserving existing alpha textures, converts to `Universal Render Pipeline/Particles/Simple Lit` (or `.../Lit`), Transparent alpha blend, RenderQueue Transparent, ZWrite Off, ZTest LEqual if property exposed, no shadows cast, low smoothness and color mode Multiply; assigns new mats to prefab renderers without altering old Unlit mats. It does not regenerate particle prefabs or modify Combat/Reload/Physics code.
- Unity documentation confirms Particles Simple Lit supports real-time lighting, lower cost than PBR Lit, and 2D sorting is primarily Sorting Layer/Order; depth testing only hides particles **behind occluders that write to the depth buffer**. IMPORTANT: even after tool, no generic solution can guarantee correct per-pixel occlusion from transparently blended SpriteRenderer materials that do not write depth. For those, use appropriate sorting setup or develop custom sprite depth prepass/shader; don't claim full sorting fixed without user test. World 3D position must actually place particle behind pixel sprite for depth test to reject it. `ZimboImpactEffects` runtime manager doesn't change renderer Sorting properties, so prefab edits survive pool Instantiate. A developer using previous `Generate Material Impacts V3` again might rebuild/reassign old high-order/unlit prefabs? V3 generator doesn't overwrite existing prefabs; current converted assets persist. Shader settings are subject to actual project and renderer and need live Unity testing.
- The tool source has NOT been tested in Unity. User to paste full Editor script, open menu, choose same Sorting Layer as objects and order 0, apply, test visual occlusion in Game view with `M_Pixel` sprites. No assistant writes to main; only `ai-context` doc update allowed. If problems, deliver full inline updated source, no file downloads. If user confirms visual shading and sorting milestone, remind them to commit manually.


## AB. Impact surface physical realism correction, crisp lit fragments, small nonphysics sparks (2026-10-30)

User reported: V3/V4 **metal sparks had unrealistic world physics and long rectangular streaks**, wood chips/fragments were fuzzy translucent like smoke, and fragments kept spinning even after landing. They require materially differentiated behaviors, controls with detailed Vietnamese inspector tooltips, and complete replacement scripts IN CHAT.

Provided in this conversation:
1) FULL REPLACEMENT `Assets/_Project/Scripts/Combat/ZimboImpactEffects.cs`. Keep six serialized prefab fields, `PlayImpact(RaycastHit,bool)` and previous per-surface serialized settings unchanged where possible. New `ImpactSettings` inspector toggles `enableCoreFlash`, `enableFragments`, `enableDust`, `enableSparks`, plus previous amount/size/speed/lifetime/gravity/bounce/dampen etc. Differentiates layers by name. Only **physical solid fragments** (splinter/fragment/debris/soil/droplet/chip, or other non-core non-spark non-dust children) get gravity and 3D World Collision, minimumPhysicalLifetime, alpha 1, 100% alpha over life, shrink near death; **sparks/streaks get NO gravity, NO world collision, NO extended physical lifetime, NO rotation by lifetime**, short lifetime and small size. New metal-specific `shortMetalSparks=true` converts sparkle renderer to **Billboard rather than Stretch**, `metalSparkSizeMultiplier=.55`, `metalSparkSpeedMultiplier=.7`, `metalSparkLifetimeMultiplier=.65`, optional stretch `metalSparkLength=.35` / `metalSparkVelocityScale=.02`; Spark Trails disabled. Dust and Flash no gravity/world collision; Dust retains soft alpha. For fragments, `RotationOverLifetime` disabled and `RotationBySpeed` curve is zero until `stopSpinBelowSpeed=.45`, ramps to `spinSpeed` at `fullSpinAtSpeed=3`, therefore stops visibly spinning when moving slowly/at rest. Random initial 2D billboard rotation preserved. Existing Sprite color match + optional sprite texture override retained; MaterialPropertyBlock instantiates ONLY in Awake, avoids prior Unity constructor error. Object pooling, position orientation, damage unaffected. Note: values already serialized in user's scene override code defaults; check Inspector. This is Particle System physics approximation, not per-particle rigidbodies; small residual motion may persist.
2) NEW Editor file `Assets/_Project/Scripts/Editor/ZimboImpactMaterialFixEditor.cs`; menu `Tools/Zimbo/Particles/Fix Solid Impact Fragments`. Inspector GUI in Vietnamese has target Simple Lit (default) or Lit, adjustable alpha cutoff ~.38, Receive Shadows, Update Existing Materials. Scans **existing** V3 prefab assets (does not regenerate V3 nor affect leaf prefabs), only layers containing `fragment`, `splinter`, `debris`, `soil`, `droplet`, `chip` excluding dust/spark/streak. Creates derivative materials under `Assets/_Project/Prefabs/Combat/Impacts/LitMaterials/SolidFragments/`; preserves alpha texture and color, sets URP/Particles/Simple Lit (or Lit), Opaque with AlphaClip ON and cutoff, ZWrite on, LEqual, RenderQueue AlphaTest, double-sided, no shadow casting, receive shadows optional. Sets fragment particle renderer Billboard. Original dust/spark Lit materials preserved. Existing material derivatives safely updated in place if enabled. Actual prefab editing with PrefabUtility.LoadPrefabContents/SaveAsPrefabAsset. Aims for hard opaque fragment silhouettes instead of translucent haze; requires soft alpha texture to have adequate coverage, user can reduce cutoff. Uses Unity URP alpha clipping support.
No gameplay or documentation commits on main; only update ZIMBO_PROJECT_CONTEXT.md on ai-context. No local Unity compilation runtime testing done; user to paste full code inline, run Editor menu and Play, check collision layer for actual 3D XZ ground and tune profiles.


## AC. Wood / Metal long shard visual FIX with varied polygon atlas (2026-10-30)

- User complained **Wood and Metal fragments still appear as long identical streaks**, despite previous alpha clipping and lit-material setup. Root cause: V3 generator uses **one elongated `TextureKind.Shard` shape** for ALL hard-surface debris; material conversion doesn't change texture shape or renderer geometry.
- Provided FULL replacement inline C# for **`Assets/_Project/Scripts/Editor/ZimboImpactMaterialFixEditor.cs`**, reusing original class/menu `Tools/Zimbo/Particles/Fix Solid Impact Fragments`. It REPLACES previous editor implementation rather than creating a competing duplicate script. This revised editor targets **only** `PF_ImpactV3_Wood.prefab` child `Wood_Splinters` and `PF_ImpactV3_Metal.prefab` child `Metal_Fragments` (does not edit Metal_Fast_Sparks, dust, or other surfaces). Uses deterministic procedural 4x4 **16-varied-polygon grayscale alpha-opaque cutout texture atlases** with Point filtering, polygon silhouettes with mostly 3-6 corners and aspect ratios near 1 (no elongated rods). Creates asset files `T_Wood_VariedFragments.asset`, `T_Metal_VariedFragments.asset` in `Assets/_Project/Prefabs/Combat/Impacts/LitMaterials/VariedFragments/`, plus distinct `URP/Particles/Simple Lit` (or optional `Particles/Lit`) alpha-clipped depth-writing mats. Inspector GUI offers target Wood/Metal toggles, independently adjustable min/max particle sizes (wood .13-.23, metal .075-.14 before Manager's `overallSize` and profile multipliers), alpha cutoff (.45), shader, receive shadows.
- Sets fragment renderers **Billboard** (never Stretch), `velocityScale=0`, `cameraVelocityScale=0`, no trails, and ParticleSystem.TextureSheetAnimation grid 4x4 with `frameOverTime=0`, `startFrame=RandomBetweenTwoConstants(0,15.9999)` for each particle to randomly choose a **STATIC** one of 16 silhouettes. Sets startSize range and random starting 2D rotation. Preserves ParticleWorldCollision, gravity, rotation by speed, lifetime and pool behavior from `ZimboImpactEffects.cs` runtime manager (runtime automatically uses source prefab size and renderer mode).
- Unity docs cited: `ParticleSystem.TextureSheetAnimationModule` startFrame random selection and `URP Particles Simple Lit` Alpha Clipping. Need user to paste complete editor file, open menu, Apply and Play; **turn OFF `Use Source Sprite Texture` on Wood/Metal ImpactSettings and on relevant `ZimboImpactSurface` markers**, or runtime property-block may overwrite atlas texture and shapes. Similarly running older `Configure Lit and Occlusion` conversion editor AFTER might replace the new cutout Material if Convert Custom Materials ON; leave OFF. In-scene asset paths may not exist on main because editor-generated assets are local and not committed, but user has been running generators.
- Tool not tested in Unity. NEVER make gameplay commits to main; only documentation to ai-context. User requires ALL C# source inline and detailed Vietnamese Tooltips/comments; do not send downloadable .cs file.


## AD. Metal sparks restoration after varied fragments (2026-10-30)

- User reports after Wood/Metal varied-polygon atlas tool successfully creates **Metal_Fragments**, the **Metal_Fast_Sparks** layer is no longer visibly producing sparks. Cause likely earlier V4 runtime switch from stretched thin streak texture to **Billboard** with original very narrow streak alpha and `metalSparkSizeMultiplier=.55`, leaving sparks essentially invisible; existing Scene `metalSettings.enableSparks` may also be OFF due serialization.
- Solution supplied as **FULL INLINE new Editor file** `Assets/_Project/Scripts/Editor/ZimboMetalSparksRepairEditor.cs`, class `ZimboMetalSparksRepairEditor`, menu `Tools/Zimbo/Particles/Restore Metal Sparks`. Do **not** regenerate V3 prefab and do **not** modify Metal_Fragments or its 16-shape atlas, physics or damage. EditorWindow shows detailed Vietnamese Inspector-style tooltips for spark count (16), particle min/max size (.12-.20), lifespan (.12-.23 s), speed (1.7-3.7), cone spread, URP Particles/Simple Lit or Lit, and optional Scene Manager repair.
- Repair tool loads **existing** `Assets/_Project/Prefabs/Combat/Impacts/V3/PF_ImpactV3_Metal.prefab` via PrefabUtility, finds/creates child named `Metal_Fast_Sparks`, configures one short single burst, gold sparks, no gravity, no 3D Particle Collision, no trails/texture sheet/spin, renders Billboard with velocityScale 0; copies sorting layer/order of Metal_Fragments (avoids previous 90-100 orders). Procedurally creates new **fat short oval dot** transparent `T_MetalShortSpark.asset` texture and matching URP Lit Transparent `M_MetalShortSpark_<shader>.mat` under `Assets/_Project/Prefabs/Combat/Impacts/LitMaterials/MetalSparkRepair/`; leaves existing fragment assets/material untouched.
- Optional manager repair for scene `ZimboImpactEffects`: uses `SerializedObject` on current Scene managers to set `metalSettings.enableSparks=true`, `shortMetalSparks=true`, `metalSparkSizeMultiplier=1.2`, `metalSparkSpeedMultiplier=.75`, `metalSparkLifetimeMultiplier=1`, without touching other surfaces or prefab fields. Saves prefab asset and marks scene dirty; user must save scene manually.
- This editor tool is **not tested directly in Unity**; if user reports compile/running issues, fix full script inline, don't send downloadable files. Maintain all gameplay code changes on user's local side; don't change GitHub main. Unity API reference confirms Billboard vs Stretch behaves differently.


## AE. PREFAB FIRST ARCHITECTURE: impact prefab authoritative (2026-10-30)

- User objected: prior tools edited prefab but `ZimboImpactEffects.cs` performed dynamic runtime overrides to particle size/gravity/lifetime/rotation/emission/render mode; **Prefab Mode didn't reflect final game appearance**. User demands applying effect tuning directly to prefab: "sao không áp dụng ngay vào prefab? để prefab làm gì?".
- Resolved by changing architecture: **Particle Prefab is single source of truth** for particle modules and material/texture/sorting. Runtime Impact Manager ONLY chooses the prefab by Zimbo vs `ZimboImpactSurfaceType`, positions at `RaycastHit`, plays it with children and pools completed instances. It does NOT adjust particle modules, materials or gradients. Gave **FULL REPLACEMENT INLINE** `Assets/_Project/Scripts/Combat/ZimboImpactEffects.cs` (Prefab First manager). Retains six serialized prefab reference field names, unmarkedSurface, surfaceOffset, prefabEmissionAxis, pool settings, static `PlayImpact(RaycastHit,bool)` so projectile unchanged. New simple per-surface enable bools in manager. Older profile multiplier/physics settings are intentionally **removed**; artist must edit prefab or use Editor bake tool, as requested. `MaterialPropertyBlock` removed entirely, eliminating constructor error and per-object sprite overrides. Note: prior `ZimboImpactSurface` optional `overrideImpactColor` and `useSourceSpriteTexture` marker properties are no longer used for per-hit tint/texture since that would contradict prefab-authoritative source. No changes to damage, projectile, Reload.
- Gave **FULL NEW INLINE** `Assets/_Project/Scripts/Editor/ZimboImpactPrefabBakeEditor.cs` (distinct class `ZimboImpactPrefabBakeEditor`, menu `Tools/Zimbo/Particles/Bake Settings Into Prefabs`), with detailed Vietnamese Tooltip for each profile and setting. It uses `PrefabUtility.LoadPrefabContents` and `SaveAsPrefabAsset` to update actual existing `PF_ImpactV3_Default/Zimbo/Ground/Wood/Metal/Stone.prefab` assets, rather than scene instances or temporary runtime clones. EditorWindow supports per-prefab selection, `enableFlash/enableFragments/enableDust/enableSparks`, explicit min/max physical lifetimes (per surface), gravity, bounce/dampen, spin By Speed thresholds, shrink near end, global 3D collision layers/radius/max shapes. Separates layer behavior: root flash, dust/soft (no world collision), spark/streak (no gravity/collision, Billboard, no trails), and all other child fragments (3D World Collision, gravity, no RotationOverLifetime, RotationBySpeed based on speed, late shrink, solid alpha colorOverLifetime). Preserves existing `ParticleSystemRenderer.sharedMaterial`, textures, 4x4 varied Wood and Metal fragment atlases, `startSize`, `startSpeed`, emission counts and sorting. Sets child GameObjects active/inactive when profile layer flags toggled; layer enable is visible in prefab hierarchy. **No scaling multiplication during editor bake** so rerunning is idempotent for size/lifetime; prior manager scene serialized multipliers no longer apply, so user may need adjust prefab sizes and look in Inspector after bake.
- IMPORTANT integration order: (1) replace manager source, (2) add Editor Bake script, (3) compile, (4) run editor menu Apply Directly to V3 Prefabs, selecting 3D ground collision layer, (5) open actual prefab, select `Metal_Fast_Sparks` and `Metal_Fragments`, press Unity Particle Preview Play for child systems when PlayOnAwake false; edit prefab directly, (6) Scene/Asset save then gameplay test. For previously repaired metal sparkle ensure `Metal_Fast_Sparks` child exists and is active; if missing, rerun `Restore Metal Sparks` tool BEFORE prefab bake. Avoid rerunning old generator or older tools after this since they can replace parts of intended prefab setup.
- Unity Particle System prefab preview is not identical to gameplay lighting, occlusion or scene 3D ground collision because Prefab Mode isolates the asset from Scene; BUT all actual serialized settings persist and are no longer overridden in gameplay. Preview via ParticleSystem Scene/Pefab mode Play control, not `main.playOnAwake`.
- No assistant code writes/commits to main; only ai-context document updated. Files NOT tested compiled in actual Unity. If user reports issues, give FULL inline script(s) with Vietnamese Tooltips and comments.

 
## AF. Bat melee attack Particle FX, prefab first (2026-10-30)
- User says "đòn đánh của bat hiện đang không có particle": Bat attack currently has **no Particle effect**.
- Verified GitHub `main` source: `ZimboWeaponCombat.cs` `HandleMeleeInput` accepts animation `weaponVisual.TryPlayAttackAnimation()` and sets `pendingMelee`; `LateUpdate` runs `PerformMeleeHit(weapon,aim)` (OverlapSphere and `ZimboEnemyHealth.TakeDamage`) but does NOT spawn Particle. Guns separately spawn projectiles/muzzle flash. `WeaponVisualDirection.cs` exposes `IsShootAnimationPlaying`, `CurrentShootFrame`, `NextAttackTime`, `EquippedWeapon`, supports Melee Attack animation from `WV_Bat.asset` in all directions. `WD_Bat.asset` has `weaponType=3` (Melee), `meleeRange=1.2`, `meleeDamage=15`; player prefab `Assets/_Project/Prefabs/Player.prefab` has `Visual/Weapon`.
- Delivered **two complete inline C# scripts** (no .cs downloads, no changes to Weapon Combat or Reload):
  1) NEW `Assets/_Project/Scripts/Player/ZimboBatAttackParticles.cs` component (recommended attached to `Player/Visual/Weapon`), `[DefaultExecutionOrder(1200)]`, observes attack animation `IsShootAnimationPlaying`, `NextAttackTime` token and configurable `CurrentShootFrame >= effectFrame` (default 0). Emits one-shot `PF_BatSwing` on any accepted Bat attack, located in player's XZ aim direction + configurable height/distance, oriented using gameplay camera. Optional `PF_BatHit` emitted by visual-only physics `OverlapSphereNonAlloc` around player and cone dot check against Zimbo health (radius based on WD_Bat.meleeRange, default 110-degree arc; deduplicates targets, limits FX). No changes to damage. NOTE visual hit check duplicates Combat's approximate targeting but is NOT authoritative damage event and could differ slightly especially movement/killed targets; precise contact event would require editing Combat in future. Inspector fields have detailed Vietnamese Tooltips. Prefab Particle modules remain authoritative.
  2) NEW `Assets/_Project/Scripts/Editor/ZimboBatParticleSetupEditor.cs` EditorWindow menu `Tools/Zimbo/Particles/Generate Bat Attack FX`. Generates `Assets/_Project/Prefabs/Combat/Bat/PF_BatSwing.prefab`, `PF_BatHit.prefab`, their procedural textures (`T_BatSwingArc.asset`, `T_BatHitMote.asset`) and URP `Particles/Simple Lit` or optional `Particles/Lit` transparent materials. Swing has single curved crescent particle with no gravity/collision, duration ~.18s; Hit has ~8 small, short soft particles with no gravity/collision; no long stretched billboards, no trail. Defaults preserve existing generated prefab assets on rerun (`Rebuild Existing Prefabs` OFF). Tool may automatically install/assign `ZimboBatAttackParticles` in `Assets/_Project/Prefabs/Player.prefab` `Visual/Weapon` using `PrefabUtility.LoadPrefabContents`/SaveAsPrefabAsset; existing Scene Player prefab instances should inherit component unless overrides/unpacked. All settings stored in actual prefabs; runtime component only spawns them, no module changes. GUI has detailed Vietnamese field tooltips.
- Suggested steps: paste both full files, Unity compile, menu Generate & Install Bat Particles, open Player.prefab / Visual / Weapon confirm references and component, press 4 equip Bat and LMB to test; check scene Player is prefab instance and gameplay Camera is MainCamera tagged or assign Inspector. Tune Bat FX prefab directly in Prefab Mode and component's spawn offsets/sorting if needed.
- Neither tool has been Unity-compiled/tested. Main not edited. Only context docs committed to `ai-context` as per strict repo safety.


## AG. Bat attack changes from instant spherical melee to EXPANDING PIXEL ARC WAVE / annular sector (2026-10-31)

User supplied a reference screenshot (a stepped/pixelated wide bright arc shape) and requested: Bat's attack should have a **full particle hit impact analogous to bullets**, a **configurable annular cone/fan-shaped region in XZ** with adjustable nearest and farthest radii and full arc opening angle, and a **pixelated curved wave/arc traveling outward from Player** that is the **actual source of melee damage**. The previous Bat FX implementation (`ZimboBatAttackParticles`) was purely animation cosmetics, with Combat still instantly damaging via `PerformMeleeHit`; this is now changed.

Verified `main` source `ZimboWeaponCombat.cs`: `HandleMeleeInput` starts animation and sets pendingMelee; LateUpdate calls `PerformMeleeHit` only if serialized `enableMeleeHits` is true. `WeaponVisualDirection.cs` exposes `IsShootAnimationPlaying`, `NextAttackTime` unique accepted attack token, EquippedWeapon, IsPoseEditing, supports bat Attack animation in all directions. `WeaponData` exposes `meleeDamage`, `meleeRange`, `knockbackForce`, `ResolveDeathVariant`. Existing Prefab-First manager static `ZimboImpactEffects.PlayImpact(RaycastHit,bool)` supports spawning same Bullet Impact V3 FX.

Assistant delivered THREE FULL C# scripts INLINE, with detailed Vietnamese Tooltips, not downloadable scripts:
1. NEW `Assets/_Project/Scripts/Player/ZimboBatWaveAttack.cs`: attach to `Player/Visual/Weapon`, `[DefaultExecutionOrder(1300)]`; watches accepted Bat Attack animation via `IsShootAnimationPlaying` and changed `NextAttackTime`. Inspector adjustable annular sector `minRange=.25`, `maxRange=1.6`, `arcAngle=110` degrees, `waveWidth=.18`, `travelTime=.22`, `waveHeight=.52`, pixel step .045, arcSegments 64, hitLayers, detect height .5, enableWaveDamage, surfaces toggle, fallbackHitPrefab, Gizmos and Log. Each accepted attack spawns standalone `ZimboBatArcWaveVisual` prefab at Player position oriented to XZ aim. Sweeps wave radius from min to max over time; `Physics.OverlapSphereNonAlloc` per frame broadphase, checks radial range, cone dot angle, swept band between previous/current wave radii to avoid fast-frame misses, `HashSet<int>` once-per-target per swing, excludes player's own colliders. Hit on Zimbo invokes EXISTING `ZimboImpactEffects.PlayImpact` using `collider.Raycast` to obtain actual RaycastHit; applies `health.TakeDamage(weapon.meleeDamage,direction,weapon.knockbackForce,weapon.ResolveDeathVariant())` when wave reaches Zimbo. Hit marked Wood/Metal/Stone props can similarly spawn matching prefab FX but do not cause damage (unless health). Excludes ground marker by default to avoid constant ground impacts. Optional fallback hit particle if Collider.Raycast fails. No changes gun/reload. **Must disable legacy `ZimboWeaponCombat.enableMeleeHits` to prevent immediate/double melee damage.** Old Bat cosmetic component should be disabled/removed for non-duplicate wave effects.
2. NEW `Assets/_Project/Scripts/Player/ZimboBatArcWaveVisual.cs`: MeshFilter/MeshRenderer required, runtime generates *independent* ring-sector flat mesh on XZ, local +Z forward; `BuildArcMesh(mesh,radius,width,angle,pixelStep,segments)` uses triangles and pixel-coordinate snapping for stepped crescent. Runtime `Awake` creates own mesh; `SetArc` updates per frame; `OnDestroy` cleans mesh. Mesh material not Unlit, uses URP/Simple Lit.
3. NEW `Assets/_Project/Scripts/Editor/ZimboBatWaveSetupEditor.cs`: menu `Tools > Zimbo > Particles > Generate Bat Pixel Arc Wave`; creates prefab `Assets/_Project/Prefabs/Combat/Bat/PF_BatArcWave.prefab`, material `M_BatArcWave.mat` (URP/Simple Lit opaque with ZWrite and depth test, no long trails), and **persistent preview mesh** `MESH_BatArcPreview.asset` using BuildArcMesh (so visible in Prefab Mode). Optional rerun Rebuild Wave Assets toggled OFF to preserve manual edits. Auto installs `ZimboBatWaveAttack` on `Assets/_Project/Prefabs/Player.prefab` `Visual/Weapon` and optionally all loaded Scene Players, assigns wavePrefab and existing PF_BatHit fallback if available, removes prior `ZimboBatAttackParticles` component, **sets serialized `ZimboWeaponCombat.enableMeleeHits=false` on Player prefab and Scene Player instances**. Has Vietnamese tooltips for preview mesh shape, installation, color, disabling old melee. Wave range/damage parameters edited on newly installed component; preview mesh displays sample radius/angle while runtime updates radius. Does not alter any Combat C# code, gun logic or Reload.

Installation: copy 3 full files, Unity recompile, run menu Generate & Install Bat Wave with Disable Old Melee Hits=true and Update Scene Players=true, verify Player/Visual/Weapon ZimboBatWaveAttack assigned PF_BatArcWave and Combat enableMeleeHits=false, edit min/max/angle/wave timing in Inspector, select proper Enemy/props hitLayers, save Scene, equip Bat (4) and attack. Existing ZimboImpactManager must be present to show V3 Impact. Potential limitations: impact source uses collider.Raycast which may fail for complex targets (optional fallback PF_BatHit), multiple colliders deduplicated for health but separate surface colliders may each emit, 3D wave Mesh is drawn on XZ plane at configurable waveHeight, default URP Simple Lit is subject to scene lighting and depth, collider center-based radial check for health. The Wave's angular band is *visual mesh*, not itself physics body; damage is logical swept annular sector. Newly provided scripts NOT Unity compiled/tested; fix any errors with complete inline replacement. No gameplay commits to main; only doc commits on ai-context.


## AH. Bat Wave animation/damage delay, Color Over Lifetime, per-game pixel grid and weapon offsets (2026-10-31)

User requests configurable **delay before Bat wave damage to align with Attack animation**, Inspector-configurable **Color Over Lifetime gradient**, pixel steps **matching actual pixel scale in game**, and **positional offsets to align the wave to the moving Bat/Weapon**. Responded with COMPLETE INLINE replacement C# scripts, Vietnamese detailed Tooltip on all serialized settings.

Verified actual GitHub `main` sprite importer metadata: Bat attack sprites `Bat_down_attack-Sheet4.png.meta`, `Bat_up_attack-Sheet4.png.meta`, and Gun idle sprite metas use **`spritePixelsToUnits: 16` (16 PPU)** and Point `filterMode:0`. One world pixel ≈ `1/16 = 0.0625` Unity unit. Because project uses inclined 3D URP camera, world grid snapping may not correspond to uniform screen pixels under perspective; optional screen-space pixel snapping projects Wave mesh vertices into camera screen, quantizes X/Y and back-projects at original depth, approximate across depth.

Three files supplied:
1. **FULL REPLACEMENT `Assets/_Project/Scripts/Player/ZimboBatWaveAttack.cs`**:
   - Keeps previous public serialized fields `minRange`, `maxRange`, `arcAngle`, `waveWidth`, `travelTime`, `waveHeight`, `pixelStep`, `arcSegments`, `hitLayers`, `hitDetectionHeight`, `enableWaveDamage`, `impactOnMarkedSurfaces`, `fallbackHitPrefab`, `maxTargetsToProcess`, `showAttackGizmos`, `logWaveHits`, `weaponVisual`, `playerMovement`, `wavePrefab`.
   - New `attackStartDelay=.08` sec since accepted animation: both visible wave and corresponding damage radial scan begin after this windup. `additionalDamageDelay=0` default for damage exactly synchronized to wave; optional extra positive value shifts only damage progress behind rendered wave.
   - `WaveOriginMode` enum Player, Weapon, CustomTransform; `customOrigin` transform, `wavePositionOffset` X = right of XZ aim, Y vertical, Z = forward of aim, applies to both wave origin **and damage zone**; `waveHeight` additional visual Y only; `hitDetectionHeight` additional physics overlap Y.
   - PixelSnapMode defined in visual class, serialized `pixelSnapMode=MatchSpritePPU`; `pixelReferenceRenderer` optional otherwise auto weapon SpriteRenderer; `fallbackPixelsPerUnit=16`, `spritePixelsPerStep=1` => `1/16=0.0625`; legacy `pixelStep=.0625` used in ManualWorldStep; `screenPixelsPerStep=2`, optional auto estimation by camera projected width of one sprite pixel. CameraScreenPixels mode snaps mesh vertices to screen pixel blocks at original projection depth; None disables.
   - Uses `List<WaveState>` each accepted Bat Attack keyed by `WeaponVisualDirection.NextAttackTime`; wave state queued until delay then snaps orientation and origin at actual onset (so moving weapon is aligned); supports multiple overlapping attack waves instead of destroying previous. Visual progress calls `SetArc` + `SetNormalizedLifetime`; damage progress sweeps independently with optional delay, same cone/ring geometry and nonalloc collider search, once per target, reuses existing `ZimboImpactEffects.PlayImpact` for matching particle on Zimbo/surface, WD meleeDamage/knockback/death variant. Does NOT edit Combat or Reload; disable original Combat `enableMeleeHits` still required to prevent duplicate instant damage.
   - Gizmos preview respects origin offsets, Min/Max and arc.
2. **FULL REPLACEMENT `Assets/_Project/Scripts/Player/ZimboBatArcWaveVisual.cs`**:
   - Keeps old static `BuildArcMesh(Mesh,float,float,float,float,int)` signature for prior `ZimboBatWaveSetupEditor`, adds `SetArc(... PixelSnapMode, Camera, int screenPixelBlock)`. New nested enum `PixelSnapMode`: None, ManualWorldStep, MatchSpritePPU, CameraScreenPixels. Runtime world step snapped local XZ geometry; screen snap uses `Camera.WorldToScreenPoint`, screen grid quantization relative to pixelRect, `ScreenToWorldPoint` and inverse TransformPoint. Keeps Mesh source asset unchanged, creates dynamic instance Mesh in Awake, destroys it on teardown.
   - Serialized `enableColorOverLifetime=true` and `Gradient colorOverLifetime` on **PF_BatArcWave** component, inspector gradient controls both RGB and alpha. Default gradient available via `Reset()` and context menu `Reset Color Over Lifetime to Default` (pale gold, alpha fade in then out). `SetNormalizedLifetime` evaluates gradient and multiplies authored base material color, uses `MaterialPropertyBlock` instantiated in **Awake** (not field initializer; avoids previous UnityException) to set `_BaseColor` per instance. Prefab Gradient is authoritative while runtime only evaluates it.
   - **Transparent Lit/SimpleLit material mandatory for alpha fade**; Opaque ignores alpha.
3. **NEW `Assets/_Project/Scripts/Editor/ZimboBatWaveMaterialUpgradeEditor.cs`**, menu `Tools/Zimbo/Particles/Enable Bat Wave Gradient`. Converts EXISTING `Assets/_Project/Prefabs/Combat/Bat/M_BatArcWave.mat` to Transparent Alpha Blend in place, keeps current URP Simple Lit/Lit shader and texture/base color, sets SrcBlend SrcAlpha/DstBlend OneMinusSrcAlpha, ZWrite Off, ZTest LEqual, renderQueue Transparent; does NOT regenerate or modify any Particle Prefab/Mesh/Combat. User should not rerun original Generate Bat Pixel Arc Wave with `Rebuild Wave Assets` ON after this, because old tool would recreate Opaque material. If gradient initially all white on older prefab, select `PF_BatArcWave` and component context menu `Reset Color Over Lifetime to Default` then edit gradient.

Setup: replace both Player scripts, add material upgrade Editor script, Unity recompile, run menu `Enable Bat Wave Gradient`, open `PF_BatArcWave` and tune Color Over Lifetime; select Player/Visual/Weapon -> `ZimboBatWaveAttack` set `attackStartDelay`, `additionalDamageDelay=0`, Origin Mode Weapon and `wavePositionOffset=(x,y,z)`, PixelSnapMode MatchSpritePPU (auto reads current Bat Sprite `pixelsPerUnit=16`), SpritePixelsPerStep 1, or ScreenPixels mode at angle-perspective camera. Keep `ZimboWeaponCombat.enableMeleeHits=false`. Do NOT run older `ZimboBatAttackParticles` in parallel. Files untested in live Unity; code is pasted locally by user; GitHub main untouched. Any required fixes should return full inline sources and comprehensive Vietnamese Tooltip. Docs-only ai-context branch commit.


## AI. Main gameplay commit Bat Wave Attack & scene duplicate Combat risk (2026-10-31)

- User confirmed they finished committing/pushing their current local Unity changes. GitHub `main` was independently checked at **42cd6e33f1ff55d07115f3325cd811a4b6ae1ac8** (commit message `Bat Wave Attack`, date in GitHub UTC 2026-10-30 18:31:59), exactly one commit ahead of prior confirmed gameplay SHA `54159d1fd2c6`. Keep main clean of AI documentation writes.
- Commit adds `ZimboBatWaveAttack.cs`, `ZimboBatArcWaveVisual.cs`, `ZimboBatWaveSetupEditor.cs`, `ZimboBatWaveMaterialUpgradeEditor.cs`, `PF_BatArcWave.prefab` and its mesh/material; also includes Zimbo Impact V3/Prefab First, grass-leaf feature assets, `ZimboImpactEffects.cs`, `ZimboImpactSurface.cs`, edited projectile, modified player prefab/scene and WD settings. These are genuinely present in `main` now, unlike earlier local-only handoff notes.
- **Important confirmed serialized Scene/prefab discrepancy:** `Assets/_Project/Prefabs/Player.prefab` root contains `ZimboWeaponCombat` with `enableMeleeHits: 0` and child `Visual/Weapon` contains `ZimboBatWaveAttack` wired to Bat Arc Wave prefab. In `Assets/_Project/Scenes/SampleScene.unity`, Player prefab instance `1904896912159588771` has **an additional active scene-only `ZimboWeaponCombat` component** `2129328829` added to root GameObject, with `enableMeleeHits: 1`; `m_RemovedComponents: []`, so inherited component has not been removed. This can cause duplicate combat/input and immediate old melee damage alongside Bat Wave. `ZimboWeaponCombat.cs` contains no duplication guard (normal Update+LateUpdate). Recommended user inspect Player Inspector and Revert Added Component for scene-only extra while preserving original prefab combat and its refs; keep inherited `enableMeleeHits=false`. This is a recommended Unity-side correction, **NOT yet fixed** and no main files were modified by assistant.
- `M_BatArcWave.mat` on main is transparent (`_Surface:1`, `_SrcBlend:5`, `_DstBlend:10`, `_ZWrite:0`) and `ZimboBatArcWaveVisual.cs` has `colorOverLifetime`/ `SetNormalizedLifetime`; new `ZimboBatWaveAttack.cs` has `attackStartDelay`, `additionalDamageDelay`, `MatchSpritePPU`, weapon origin offsets. GitHub validates source/serialization presence, **not actual Unity compile or runtime visuals**.
- No explicit user confirmation of all Bat Wave / impact effects runtime tests in this turn. Continue troubleshooting from latest `main` SHA and user local changes. Only the handoff file on `ai-context` may be written by assistant; never touch gameplay on main. Future gameplay fixes should be supplied as FULL .cs content inline with detailed Vietnamese Tooltips.


## AJ. Bat Wave Arc Angle 360° and unrestricted Inspector numeric entry (2026-10-31 — requested, NOT UNITY TESTED)

- User requested `ZimboBatWaveAttack.Arc Angle` up to **360 degrees** so arc can form a complete ring, and requested other numeric Inspector settings no arbitrary Range/Min slider restrictions. They prefer direct numeric input for ranges/timing/pixel scale/segment counts; preserve other Bat Wave features.
- Inspected latest `main` commit `42cd6e33f1ff55d07115f3325cd811a4b6ae1ac8`: `ZimboBatWaveAttack.cs` has `[Range(5,180)] arcAngle`, several other `[Range]` and `[Min]` attributes, `OnValidate()` clamps min/max range, PPU, travelTime, arcSegments/maxTargets; `ZimboBatArcWaveVisual.BuildArcMeshInternal` clamps angle to 5..180 and segments to 12..128. Damage uses `cos(arcAngle/2)` cone test; at 360 degrees all XZ directions should be valid. Existing `ZimboBatWaveSetupEditor.cs` has preview-only sliders with their own limits, independent from runtime component.
- Required adjustment: provide FULL latest-compatible script replacements INLINE, no downloadable C#; all existing serialized references, public methods, animation token/timing, origin/offset, PPU snapping, gradient, mesh damage sweep, impact FX preserved. Remove arbitrary numeric Inspector attributes and OnValidate value rewriting. Safeguard invalid numeric settings only at runtime (e.g. nonnegative radii, nonzero division, 3..practical mesh segment cap); ensure visual and damage use same effective arc in [0,360], with 360 as full circle, 0 as no area. Keep 16 PPU sprite behavior, transparent gradient material, no change to Combat, Reload, WD, projectile or main branch. Large segment/collider settings may affect performance and must be bounded only by practical resource safeguards at runtime rather than Inspector sliders.
- **NOT compiled/tested in Unity**; if user reports issues, fix with complete scripts inline. Existing Scene Player has duplicate `ZimboWeaponCombat` component with old melee enabled as noted in AI; correct Scene-side in Unity to avoid double damage.

## AK. Nhắc lại yêu cầu Tooltip/comment (2026-10-31)

- Người dùng xác nhận yêu cầu Tooltip tiếng Việt đầy đủ cho **mọi trường Inspector** và chú thích giải thích chi tiết **mọi khối logic đáng kể** đã được ghi trước đây ở mục Z/AC/AH. Assistant từng gửi bản sửa Arc Angle 360 với Tooltip và comment bị rút gọn, trái yêu cầu.
- **Đã nâng yêu cầu lên mục B — QUY TẮC BẮT BUỘC** để áp dụng cho TẤT CẢ gameplay scripts, Editor scripts, Custom Inspector và những lần sửa code về sau, không chỉ Bat Wave. Không được tự rút gọn khi code dài; gửi nguyên .cs inline, bảo toàn tất cả tính năng đang có và Tooltip/comment đã có.
- Việc cập nhật này chỉ đổi file hồ sơ trên nhánh `ai-context`; `main` và gameplay không bị ghi hay kiểm thử trong lượt này.


## AL. Remove Arc Segments from Bat Wave Inspector (2026-10-31, requested; runtime NOT tested)

- User noted that after switching Bat wave rendering to **real pixel-cell mesh**, `Arc Segments` Inspector parameter does not control the pixel look, and requested removing this redundant field. Do not keep unnecessary settings merely for old fallback modes.
- Correct minimal change: remove serialized `arcSegments` field, its Tooltip and slider from **`ZimboBatWaveAttack.cs`**. Keep the existing `ZimboBatArcWaveVisual.SetArc(..., int segments, ...)` API and `BuildArcMesh(..., int segments)` editor compatibility (the setup generator uses the static API). Derive **automatic fallback strip segment count** internally from effective angle only for polygon fallback modes `None` or `CameraScreenPixels`; real pixel-cell modes `MatchSpritePPU` and `ManualWorldStep` ignore the derived count and use `Pixel Step`, `PPU`, `Max Pixel Cells`. Do not introduce a new Inspector parameter to replace the redundant one.
- Use current conversation's most recent FULL `ZimboBatWaveAttack.cs` version, which includes 360 degree support, detailed Vietnamese tooltips and comments, serialized fields and previous functionality; GitHub `main` may be older and must not be used to silently roll back local revisions. Supply **FULL revised .cs inline**, not a short patch. `ZimboBatArcWaveVisual.cs`, `ZimboBatWaveSetupEditor.cs`, prefabs and other gameplay files should remain unchanged. Do not write gameplay to main. Runtime compile/test unverified.

## AM. Tinh gọn chọn lọc và Bat Wave Play Mode preview (2026-10-31)

- Người dùng yêu cầu **xóa thiết lập/script không còn tác dụng**, nhưng giữ API, component hoặc tham số vẫn có công dụng ở mode khác hoặc có khả năng tái sử dụng thực tế. Kiểm tra caller, serialization, prefab, scene và công cụ Editor trước khi loại bỏ. Quy tắc chung đã bổ sung trong AI_PROJECT_WORKING_RULES.md.
- Bat Wave cần **preview luôn bật mặc định khi Play**, có chế độ **Loop** để xem liên tục và **Hold** để đứng yên ở một mức tiến độ hiệu ứng (0..1). Inspector cần chỉnh live mà hiệu ứng cập nhật ngay. Preview chỉ trực quan, không gây damage, impact hay trigger attack; di chuyển theo Weapon/Player/Offset và được hủy khi tắt.
- Giữ API Visual cho fallback nếu còn cần, nhưng không hiện Arc Segments trong Inspector. Không chỉnh gameplay main; gửi nguyên file .cs trong chat. Chưa có xác nhận compile/test.

## AN. Lưu cấu hình Bat Wave khi Play (2026-10-31 — requested, chưa chạy Unity)

- Người dùng yêu cầu **nút lưu thông số chỉnh trong Unity Play Mode**, không mất sau khi thoát Play.
- Chọn cách **một Custom Inspector Editor-only mới** cho ZimboBatWaveAttack, giữ nguyên runtime Bat Wave Attack/Visual scripts, không tạo hệ thống Save gameplay hoặc EditorWindow dư. Button trong Inspector lúc Play chụp cấu hình số/bool/enum/Vector3/LayerMask đang dùng và, nếu preview đang tồn tại, Gradient Color Over Lifetime + Real Pixel Cells settings của preview Visual.
- Lưu snapshot tạm bằng EditorPrefs theo project khi nhấn. Khi Unity báo EnteredEditMode, tự áp dụng cấu hình vào đúng Player instance trong scene (GlobalObjectId + hierarchy fallback), ghi prefab instance overrides và SaveScene xuống đĩa; dùng LoadPrefabContents/SaveAsPrefabAsset để lưu Visual config vào source wave prefab độc lập. Nút fallback Restore khi Edit nếu có snapshot chưa áp dụng.
- Không chụp hay ghi đè các UnityEngine.Object references bị sửa tạm trong Play; chúng giữ từ Edit Mode. Chỉ capture config khi người dùng nhấn; chỉnh tiếp trong Play cần nhấn lại. Nếu không có Visual preview, chỉ lưu Attack settings.
- Chỉ gửi nguyên .cs Editor script inline với chú thích tiếng Việt, không thay gameplay main, chưa compile/test được trong Unity.

## AO. Bat Wave preview OFF, no attack visual: diagnose and fix (2026-10-31)

- User reports that disabling Live Preview causes no Bat wave to appear during Play. Preview OFF is intended to hide only continuously shown review visual; a valid melee LMB attack must still spawn an actual gameplay wave.
- Latest code examined: WeaponVisualDirection.TryPlayAttackAnimation requires valid melee weapon/Attack animation; ZimboWeaponCombat handles LMB; BatWaveAttack detects IsShootAnimationPlaying and NextAttackTime. Turn on Log Wave Hits temporarily: a [Bat Wave] START message proves real wave instantiated. Without it check Attack animation, equipped Bat, input settings, prefab references, duplicate Combat in scene. When START exists but wave not visible, inspect Mesh/material, short travelTime and Gradient.
- Concrete error in previously supplied true-pixel-cell Visual source: AddPixelCell quad corners x0z0 -> x1z0 -> x1z1 -> x0z1 and triangles 0-1-2 / 0-2-3 create normal -Y; gameplay wave sits on XZ and should have normal +Y. Reversing winding to triangles 0-2-1 and 0-3-2 fixes normal lighting. Current GitHub material _Cull=0 so incorrect winding does not guarantee culling, but can cause weak/dark lighting under URP Lit.
- Real wave default travelTime=0.22 sec, much shorter than persistent preview, and Fade gradient can make endpoints faint; testing 0.5 seconds is useful. Do not claim root cause confirmed until runtime test. Keep full C# script, detailed Vietnamese tooltip/comment, source API and existing prefab support. Main untouched.

## AP. Screenshot shows partial Bat pixel wave (2026-10-31, investigation not yet Unity-tested)

- User screenshot 456x378 shows a bright yellow Bat Wave crescent occupying only part of the projected ring near Player; asks why only half remains and how to inspect. Screenshot alone does not establish inspector values.
- Concrete possible code bug in assistant's latest real-pixel-cell Visual: loop scans Z rows sequentially from negative to positive, adds pixel quads until cellCount >= maxCells, then breaks early. When Max Pixel Cells is reached, only first spatial portion is generated, which in a 360-degree ring can look like a half-ring. Default 4096 cap; estimated cells ~2*pi*radius*waveWidth/(pixelStep squared). r5, width1, step .0625 => ~8042 >4096; r1.6,width.18,step.0625 => ~463 <4096.
- Recommended tests in Unity: enable Log Pixel Mesh Warnings on active preview instance (prefab edit may not propagate to running instance); set HoldAtProgress .5 and Arc Angle 360; compare Max Pixel Cells 4096 vs 16384 / 32768; toggle PixelSnapMode None for polygon fallback. If full ring with increased budget then cap confirmed. Otherwise inspect actual angle (110/180 means sector), Origin and WaveHeight plus depth occlusion/material.
- Permanent fix if confirmed: do not stop constructing ring half-way; evenly adapt pixel resolution with explanation or combine adjacent cells into runs preserving blocky silhouette and resource safety. Provide whole script in chat with Vietnamese Tooltips; do not write gameplay main. Unity runtime untested.

## AQ. Max Pixel Cells confirmed as partial wave cause (2026-10-31)

- User confirmed the previously half-missing Bat Arc Wave became complete after increasing Max Pixel Cells **on PF_BatArcWave prefab**. This confirms **pixel-cell count cap** was reached in their tested settings; scanline-based generation prematurely stopped and left remaining ring undrawn. No need to assume depth occlusion or normal orientation caused that observed half-ring.
- Recommend starting Max Pixel Cells 8192, raising to 16384 for wider/full-360 rings if necessary, 32768 only if actually needed and performance tested. Every cell generates 4 mesh vertices and 2 triangles; high counts and per-frame regeneration cost CPU and allocation. Required approximate cells for a 360 annular band: 2*pi*radius*waveWidth/(pixelStep*pixelStep). Values are estimates; user's actual radius/width/step not known.
- This is a **workaround**, not full resolution of underlying bug. Future visual generation should never truncate half the shape when cell cap reached; must adapt to budget gracefully or combine cells while preserving pixel edges. User has confirmed result in their own Unity, so remind them to manually commit an appropriate tested gameplay milestone; assistant still must not commit to main.

## AR. Bat Grass interaction confirmed by user (2026-10-31)

- User explicitly confirmed **new Bat Wave grass interaction successfully works in Unity**: the real Bat wave triggers the existing pass-through bush leaf effect, reuses ZimboGrassBulletPassThrough and leaf particle pooling, while visual-only Live Preview should not emit leaves. User said "oke đã hoạt động tiếp theo làm gì".
- This is a new locally validated milestone, but NOT YET confirmed committed/pushed to GitHub main. Latest code in chat includes local Bat Wave enhancements (Arc Angle 360, actual pixel cells, Gradient, Live Preview, Play Mode Save, and Grass interaction); GitHub main can lag and must not be treated as current local for future code changes.
- Assistant recommended a user-executed commit checkpoint: "Complete Bat Wave Attack and Grass Interaction". Never commit gameplay/main on user's behalf.
- Next logical feature group as agreed development sequence: Player HP & damage reception, then Zimbo actual Attack Animation + hit timing/range, then Player Death + Game Over/Respawn, then Enemy Spawning. Inspect freshest repo and/or local scripts before proposing any concrete code, preserve existing NavMeshAgent + CharacterController behavior.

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

## AU. Roadmap dashboard V1 — 15 hệ thống, 59 đầu việc, baseline 47.775% (2026-10-31)

- User requested a durable visual progress tracker from current state to 100% complete V1. AI created downloadable workbook Zimbo_Game_Progress_Roadmap_V1.xlsx as a conversation artifact only, NOT committed into repo. Sheets: Dashboard with formulas and phase chart; Cong viec with 59 task rows, editable completion column G; Lo trinh with milestones and definition of done.
- **Verified latest GitHub main HEAD d7a6cc427a86f0af32f64de695d58f95f1719730** with message Complete Bat Wave Attack and Grass Interaction (2026-10-30 21:14:10Z). User already committed the Bat/Grass milestone; do not repeatedly remind same commit. Check code commit includes Bat Wave visuals and Attack, prefabs/scene; Editor Play Mode Save script does NOT appear in main Editor folder, so do not claim saved there.
- **47.775% is an ESTIMATE derived from agreed provisional V1 scope, not measured release readiness.** Modules with weight -> current progress: A Foundation 7%->80%; B Player/Aim/Camera 7%->85%; C Weapons/Reload 9%->90%; D Projectile/Impact/Grass 6%->92.5%; E Bat Wave 6%->77.5%; F Zimbo AI 8%->85%; G Zimbo HP/Death 6%->92.5%; H Zimbo Attack + Player HP 9%->0%; I Enemy Spawner 7%->0%; J Gameplay loop/objectives 8%->0%; K UI/HUD/Menu 5%->10%; L Audio 4%->0%; M Gameplay Save/Load 4%->0%; N Level/World content 7%->60%; O Optimization/QA/Release 7%->12.5%. Sum weights 100 and weighted progress ~47.8.
- 59 task weights within each module sum 100. Overall = sum(module weight × module completion). **100%** means planned tasks tested and a coherent PC V1 playable beginning-to-end with enemy attacking Player, HP/death, spawn, objectives, UI, audio, save/continue, content, optimization and build QA. This roadmap is provisional until the user decides game design/target release scope; extra features can change weights and denominator.
- Priority next milestone M1 = Player HP + Zimbo Attack; then Death/Game Over; Enemy Spawner/waves; goals & gameplay loop; HUD menus, audio; content; actual gameplay Save/Load; QA and PC build. Existing main has Zimbo movement/health but no PlayerHealth or EnemyAttack code evident; do not equate code presence with Unity test success.
- On future confirmed milestones, suggest gameplay commits if not already committed, update this running roadmap in ZIMBO_PROJECT_CONTEXT.md **only on ai-context** under allowed write permissions; never commit AI progress docs on main. For detailed Excel edits, user can re-upload workbook or regenerate within conversation. No automatic monitoring outside active chat.

## AV. Living GDD v0.1 — thiết kế game và tiếp nối xuyên cuộc trò chuyện (2026-10-31)

- User explicitly asks for a **persistent, gradually completed Game Design Document** for Zimbo.exe, including capturing all design descriptions in future messages, asking focused clarification questions when necessary, and maintaining continuity across chats.
- New file **ZIMBO_GAME_DESIGN_DOCUMENT.md** created on **ai-context** (not main), starting v0.1 **draft/incomplete**, with confirmed/current features distinguished from hypotheses, unanswered design issues, and approval criteria for v1.0. It is a game-vision/intent source of truth rather than a retrospective of code implementation.
- Universal rule added to **AI_PROJECT_WORKING_RULES.md** (section 11A): for all game projects read and maintain GDD; identify player-confirmed decisions versus discussed ideas, implementation facts, AI proposals and open questions; gently ask one meaningful open design question per turn; track decisions and align roadmap/features with GDD; read GDD on every new chat. All AI documents must be in each repository's **ai-context**, within explicit file-write authorizations.
- Existing facts from project context include 2.5D XZ pixel-art Unity gameplay, WASD and mouse aim, AK/Pistol/Shotgun/Bat, ZimboSmall AI and hit/death, material impacts and bush leaves, PC priority. Actual genre/high concept, core/session/meta loops, win/loss, survival systems, crafting/inventory role, narrative, world structure and full V1 target **HAVE NOT YET been approved by user**; must not guess or claim a fully specified GDD.
- Critical first clarification to user: **What is the central player fantasy / objective and gameplay loop of Zimbo.exe?** Next questions should depend on the answer. The previous 47.8% roadmap baseline is provisional and must be revised based on approved GDD. Game code main unchanged.

## AW. Khôi phục định hướng game từ Project files (2026-10-31)

- User asked whether AI can inspect **other chats of this same Project** to recover earlier GDD statements. AI **cannot directly open all complete chat transcripts**; only partial Project conversation context provided in current session, Project files, Library-accessible sources and GitHub handoff can be checked.
- Found earlier Project file **Zimbo_Project_Audit_2026-10-29.md** via Project/Library search, which explicitly states that prior user chat described game as **2.5D top-down pixel-art survival against many Zimbo, like Vampire Survivors**. This is **secondary evidence of prior user intent**, NOT an original GDD or a currently reconfirmed design decision.
- Same audit records player-requested Zimbo physics/crowd requirements: real collision, obstacle-aware routing, reduce overlap as swarms gather, optimize high enemy counts. This supports core design direction, but enemy count/FPS and spawn mechanics remain unspecified.
- A separate old daily-report Project file mentions a team having drafted GDD sections on core loop, win/loss, input and scoring, but there is no actual GDD content accessible and insufficient evidence that this report's GDD is definitely Zimbo.exe. Do not transplant details or assert document was read.
- Added archive discoveries and provenance/status to **ZIMBO_GAME_DESIGN_DOCUMENT.md** at section 17 and updated Q1 to confirm current survival-horde direction. Users can provide actual old GDD or explicit descriptions to refine. Main gameplay branch unchanged.

## AX. Quy tắc chọn nhanh khi hỏi + Khác / Ghi chú (2026-10-31)

- Người dùng yêu cầu khi AI hỏi/đề nghị chốt thiết kế, nhất là GDD, nên ưu tiên **mẫu chọn nhanh/tích chọn**, để người dùng không phải gõ lại dài dòng.
- Luôn đưa **“Khác / Không có ý đúng”** và ô **“Ghi chú thêm (tùy chọn)”** hoặc cách trả lời tự do, để người dùng diễn giải hoặc sửa ý AI gợi ý. Chọn radio cho một đáp án, checkbox cho nhiều đáp án, câu đơn giản không ép dùng form chiếm chỗ.
- GDD: hỏi **một điểm trọng tâm mỗi lượt**, có thể có “Chưa quyết định”. Ghi nhận cả đáp án và ghi chú; chỉ biến thành quyết định GDD khi người dùng đã xác nhận. Không cần bảng form dài cho câu hỏi đơn.
- Quy tắc này đã được thêm vào **AI_PROJECT_WORKING_RULES.md mục 11B + checklist**, áp dụng **mọi dự án**. Hai bản tài liệu chỉ commit trên `ai-context`, không đưa vào gameplay/main.

## AY. Xác nhận định hướng GDD: tương tự nhưng khác Vampire Survivors (2026-10-31)

- User submitted interactive GDD choice: **"Tương tự nhưng có nhiều điểm khác biệt"** to question whether Zimbo.exe is still horde-survival against Zimbo, with inspiration comparable to *Vampire Survivors*.
- Treat as **user-confirmed broad resemblance AND significant differences**, NOT affirmation of any individual Vampire Survivors mechanism. Precise defining differences, manual/auto combat, progression, map structure, and win/loss are OPEN until user answers.
- Updated ZIMBO_GAME_DESIGN_DOCUMENT.md main genre table, one-line vision, Q1, and change log on ai-context; all gameplay and user branches unaffected.
- Next GDD question: let user CHECK MULTIPLE likely differences (e.g. manual mouse-aim shooting, world exploration/chunks, inventory/crafting/survival, quests/story, enemy AI/physics, character progression), with Other and freeform notes. These are EXAMPLES only; do not record as GDD decisions until selected by user.


## AZ. GDD định hướng thế giới và sinh tồn (31/10/2026)

User confirmed free mouse aim, exploration of large multi-Chunk world, pathfinding/physical/vision-aware Zimbo, and some character/gear/skill progression. Zimbo occur scattered during normal world exploration, not routine continuous waves. Day/night clock and weather are in scope as direction; Blood Moon is the special mass-encounter event. Destructible containers may yield ammo, supplies, medical items, weapons or upgrades. Online multiplayer via join code/password/public and eating/drinking survival are being considered, NOT finalized. Updated GDD section 18 on ai-context. AI suggested A sandbox, B safehouse expeditions, C hybrid; none chosen. Revisit 47.8% roadmap after game scope is decided. Next ask user a single-choice design direction with Other and optional note. Do not modify main.

## BA. Open world shelter undecided; capability constraints and design alternatives (2026-10-31)

- User did **NOT choose** proposed gameplay models A/B/C. **Confirmed**: wants an open world and exploration; do not pretend user settled on an expedition hub or fixed base.
- User struggles with full house modelling; can make a limited set of outdoor items, tools, devices and spiked fences. Pure outdoor setup has no rain shelter; physical roof blocks Player in existing inclined 2.5D camera; full crafting requires recipes, resource gathering, 3D placement code.
- **Shelter/building/crafting remain undecided**, rather than confirmed features or explicitly rejected ones. Do not insist building complete house interiors or full crafting as a prerequisite to reaching gameplay milestone.
- Updated living ZIMBO_GAME_DESIGN_DOCUMENT.md section 19, v0.3, documenting user facts, production limits, and AI-proposed paths: found shelter (no player-built house), small placeable outdoor camp with simple roof, mixed sites + placeables, or no mandatory shelter/hunger penalty. Treat as suggestions until chosen.
- Proposed minimal technical split: hide/fade only ROOF visual when occluding Player while ShelterZone weather-protection trigger remains active; world placement using ground-plane XZ raycast, preview/validation, prefab and collider; check Zimbo NavMesh when dynamic obstacles placed. Crafting and multiplayer should be carefully scoped, not assumed.
- Next GDD question, ONE multiple-choice with Other and optional notes: V1 shelter role (none / found world shelters / placeable simple outdoor structures / combination / undecided / other). Do not revise previous 47.8% weighted game progress as if new gameplay scope had been approved.


## BB. Ý tưởng nhà trọn bộ và ba loại vị trí đặt (31/10/2026)

Người dùng đưa ý tưởng CHƯA CHỐT: chế tạo và đặt một căn nhà nhỏ nguyên khối gồm cửa, vách, sàn và mái thay vì ghép từng mảnh. Người chơi về sau chọn mở rộng nhà khi khu vực kế bên không bị cản. Đồ vật có ba loại vị trí hợp lệ: chỉ ngoài trời, chỉ trong nhà, cả hai. Bản đồ có một số ít kiểu nhà khác nhau về kích thước và hình dáng. Chi tiết nhà có sẵn trên bản đồ, quy tắc nâng cấp, crafting và tiến độ V1 còn mở. Đã ghi nhận toàn bộ ở mục 20 của ZIMBO_GAME_DESIGN_DOCUMENT.md trên ai-context. Đề xuất AI: thử prefab nhà hoàn chỉnh, renderer mái riêng và kiểm tra footprint trước khi đặt/mở rộng. Câu hỏi tiếp theo: mở rộng bằng thay toàn bộ nhà lớn hơn, ghép module phòng mẫu, kết hợp, hoặc chưa quyết định. Không sửa main.


## BD. Door and HouseCell rules (2026-10-31)

HouseCell grid uses four-edge connectivity; player prefers cell prefabs with shared walls hidden. User proposed initial home prefab includes one main door. Players can choose to replace a wall with a door-wall or window-wall prefab; whether this is restricted to exterior walls is not yet decided. Every home must retain at least one main door. Full house-building remains unapproved design exploration. See GDD section 24. Next question: what happens to main door if extending into its side? No main gameplay changes.


## BE. Courtyard open-air and outward door movement (2026-10-31)

Design ideas, NOT final: a completed house has at least one main entrance; expansion moves that entrance automatically in a straight line along its original facing direction to the outermost external wall, including donut-like layouts. The hole enclosed by a donut-shaped HouseCell footprint is an **unroofed outdoor courtyard** exposed to rain/weather and not an indoor room. Door and indoor/outdoor placement details remain under design, including access to courtyard from the surrounding home. GDD updated in section 25 on ai-context; main/gameplay not modified. Next question: whether the courtyard gets a manually chosen secondary interior door, automatic door, or other access. The house system remains tentative and not committed V1 scope.


## BF. Courtyard secondary door manual placement (2026-10-31)

User explicitly chose player-placed secondary door onto open-air donut courtyard, as a choice within the TENTATIVE HouseCell building design (not approved scope or implemented). Player replaces a courtyard-facing wall module with a door-wall prefab; this is not an automatically inserted door on courtyard enclosure. The exterior main door remains required and keeps its outward alignment/automatic relocation behavior from GDD section 25. The courtyard stays uncovered outdoor space exposed to weather. Recorded as GDD section 26, version 0.12. Next unresolved decision: whether closing the HouseCell ring without any courtyard access is allowed until the player places a door, or must be prevented. No changes to main or gameplay and no new completed roadmap scope.


## BG. Courtyard may be enclosed before adding door (2026-10-31)

User picked **allow construction; add door later**. A donut-shaped house may form a completely enclosed open-air courtyard even when no secondary access door exists yet. Do not auto-create a door or block the last HouseCell solely for missing courtyard access. Later player may replace a courtyard-facing wall with a secondary door-wall prefab. Still require at least one main door on the outer boundary; courtyard remains roofless and exposed to rain/weather. This is a preference within the tentative, NOT-YET-APPROVED HouseCell construction system. Recorded in ZIMBO_GAME_DESIGN_DOCUMENT.md v0.13 section 27 on ai-context. Future GDD question: visibility of HouseCell roof when it occludes Player in tilted 2.5D camera (whole roof vs per-cell vs fade), with Other and notes. No main branch or gameplay edits; 47.8% roadmap remains provisional.


## BH. Whole-house roof hide (2026-10-31)

User selected a tentative HouseCell design rule: when Player is inside a house, hide ALL roof visuals belonging to that house, not only roofs of nearby cells. When Player exits the house, restore the roof visuals. Only render visibility is intended; AI suggests shelter/rain protection must remain independently functional (not yet approved technical specification). The donut courtyard is an outdoor unroofed area, and whether stepping into it should restore or keep hidden the surrounding house roof is not yet determined. See GDD v0.14 section 28 on ai-context. Full building system remains unapproved / not implemented V1 scope; main and gameplay files unchanged. Next question: roof visibility while Player stands in donut courtyard.


## BI. HouseCell roof and wall visibility update (31/10/2026)

User clarified that there are only two area types: indoors if Player is on a HouseCell, outdoors otherwise, including open gaps inside donut-shaped layouts. No special courtyard type. When indoors, hide all roofs of the current house; when outdoors, do not hide all roofs. In BOTH states, walls around Player within a circular radius are made translucent so they do not obstruct Player. Both radius and wall opacity must be adjustable. Earlier courtyard references are historical terminology, not a separate state. See updated GDD v0.15, section 29; full building feature still tentative, no code or V1 approval. Next question: uniform wall alpha versus distance-based alpha falloff.


## BJ. Occlusion-triggered transparency with two Inspector modes (31/10/2026)

User clarified HouseCell design: translucent walls/objects only when BOTH (1) within adjustable circular radius near Player AND (2) actually occluding Player in camera view. Nearby objects that do not cover Player stay opaque. Unity Inspector should allow switching between uniform opacity and distance-based falloff, with adjustable radius and opacity. Default behavior allows all eligible objects to fade, but individual objects may be marked never-transparent (opt out); the user has not specified which. Applies both indoors and outdoors. The independent house roof rule remains hide all roof visuals if Player stands on a HouseCell; otherwise restore roof. This corrects previous shorthand saying every wall in range becomes transparent. GDD v0.16 section 30 is authoritative on ai-context. Open question: how to detect actual occlusion (camera-to-Player raycast vs on-screen overlap vs hybrid). Full building design remains unapproved; no gameplay code, V1 approval or main branch edits.


## BK. Camera-to-Player line-of-sight selected (2026-10-31)

User chose **Camera-to-Player line-of-sight** for object occlusion instead of screen-overlap or a combined technique. An object may fade only when within the adjustable circular range AND blocking the camera's view of Player; nearby objects not in the sight line stay opaque. Two Inspector opacity modes remain: uniform opacity or distance-dependent fade. Default objects participate but individual objects can opt out. The number of casts/sample points, exact Raycast vs ShapeCast and partial occlusion behavior are not decided. GDD v0.17 section 31 on ai-context records the choice. This remains an unapproved house/visibility design; do not claim it exists in Unity, add V1 progress, or edit main. Next design question: single camera-center cast versus multiple casts to Player sample points for partial cover.


## BL. Single and multiple camera rays in Inspector (2026-10-31)

User chose **both Single Ray and Multiple Rays modes selectable via Unity Inspector** to find objects blocking Camera-to-Player sight line. Single checks one Player point; multiple checks several Player sample points for partial occlusion. No number/locations of sample points or default mode has been approved. This is independent of the earlier two Inspector alpha modes (uniform opacity or distance-based fade). Existing conditions remain: object must both be inside configurable Player-radius and actually block sight; nearby unblocking objects remain opaque; objects opt in by default with individual opt-out capability. GDD v0.18 section 32 records this TENTATIVE design. No gameplay implementation or V1 decision. Next question: for large obstructing objects, fade entire renderer vs only area around Player inside the circle, or Inspector-selectable both. No main branch edits.


## BM. Full object or circular only fade in Inspector (2026-10-31)

User explicitly chose **both fade coverage modes selectable in Unity Inspector**: (1) make the entire occluding object/renderer translucent, or (2) make only the area of the object inside the Player-centered circle translucent while the remainder stays opaque. This choice is independent of both one/multiple camera rays and fixed/distance-varying alpha Inspector modes. All existing conditions apply: object inside configurable radius AND actually blocks Camera-to-Player sight line, otherwise leave opaque; default objects eligible with opt-out. Partial-object fade likely requires shader/mask, but this is unapproved AI implementation advice, not a decided code feature. See GDD v0.19 section 33. Next question: restore transparency immediately vs smooth fade vs configurable both. HouseCell still an unapproved design; main and gameplay unchanged.


## BN. Opacity restore modes (2026-10-31)

User selected BOTH options in Unity Inspector for restoring object opacity once an object no longer blocks Camera-to-Player sight: (1) instantaneous reset to opaque, and (2) smooth fade back to opaque with configurable transition speed/time. This is specifically for the END of occlusion, not a confirmed behavior for BEGINNING occlusion. Existing HouseCell screen visibility decisions remain: objects fade only when inside configured Player radius AND actually blocking sight, with configurable single/multi rays, fixed/distance alpha, whole-object/circular-region coverage, and per-object opt-out. Updated tentative GDD v0.20 section 34 on ai-context. Next design question: what happens when an object starts occluding Player (instant, smooth or both; whether speed independently adjustable). No change to main or gameplay and not approved V1.


## BO. Independent fade-in and fade-out modes (2026-10-31)

User explicitly chose BOTH Instant and Smooth transition modes selectable via Unity Inspector when an object BEGINS occluding Player; this is in addition to the previously selected Instant/Smooth restoration once occlusion ends. The fade-in (toward transparency) and fade-out (back to opaque) transition speeds/durations must be independently adjustable in Inspector; individual mode selection is also independent for each direction. No exact speeds or defaults chosen. Keep all earlier conditions: object both in Player-radius and on Camera-to-Player sight line, optional single/multiple rays, uniform/distance-dependent alpha, whole-object/circle-only transparency, and object-level opt-out. No gameplay code was changed or V1 approved. Authoritative GDD is v0.21 section 35 on ai-context. Next unresolved question: Player-centered transparency circle expressed in world XZ or on-screen space.


## BP. Screen-space circular transparency region (2026-10-31)

User selected **Screen Space** for the Player-centered circular transparency mask, not World Space XZ. Center the visual effect on Player's image position on screen; circle remains circular in screen space with tilted 2.5D camera. Radius is adjustable in Inspector; whether it is fixed pixels or scales with apparent Player size/zoom/resolution is not yet selected. This affects circular-only portion of object transparency; whole-renderer transparency remains an independent Inspector mode. Continue detecting actual obstruction through Camera-to-Player ray(s), NOT screen-overlap detection and NOT mere screen proximity. Single/multiple ray mode, constant/distance-based transparency and independent instant/smooth fade-in/out options remain as selected. All building/visibility decisions are tentative, no V1 approval or Unity implementation. GDD v0.22 section 36 on ai-context is authoritative. Next question: fixed screen-pixel radius vs Player-size-relative radius vs both options in Inspector.


## BQ. No camera zoom assumption (2026-10-31)

User corrected a mistaken GDD question about Screen Space fade radius during camera zoom: **there is no camera zoom in the currently described Zimbo.exe gameplay**. Do NOT presume a camera zoom feature or require zoom-based scaling. Screen Space circular fade remains Player-centered with editable radius in Inspector; resolution/pixel-scale choices are not yet decided and need not be raised until relevant. Prior choices on sight-line occlusion, opacity effects, HouseCell classification and roof visuals remain tentative and intact. Updated GDD v0.23 section 37 on ai-context. Suggested next GDD question: whether per-object transparency opt-out is configured per object/prefab, per Layer/category, or both. No edits to main or gameplay.


## BR. Per-object transparency opt-out (2026-10-31)

User chose a per-object or per-prefab Inspector checkbox named Allow Transparency (conceptual name), default enabled. Unchecking it prevents that specific object from becoming transparent even when it is inside the screen-space radius and blocks Camera-to-Player sight. The checkbox may be set on prefab assets or on individual Scene instances, without requiring Layer filtering. When enabled, all previous radius-and-occlusion requirements and configurable modes remain in force. Implementation/component layout for nested renderers is not yet chosen. Record: GDD v0.24 section 38, on ai-context. HouseCell and transparency features remain unapproved design; no code/main changes or V1 progress. Next meaningful question: whether player may remove an already built HouseCell, and under what connectivity/entrance constraints.


## BS. Conditional HouseCell demolition (2026-10-31)

User selected **ALLOW removal of already-built HouseCells, but only if all remaining cells of that house stay connected by four-edge adjacency AND at least one valid main door remains**. A removal that disconnects the house or deletes its last main door is invalid. Deleting a cell may require recomputing external walls and roofs; graph validation is AI implementation advice only, not approved code. Automatic main-door relocation upon REMOVAL has not been selected (earlier behavior for EXPANSION does not automatically apply). Furniture/placed items inside a deleted cell, refunds, remaining minimum house size and occupied tiles remain unresolved. GDD v0.25 section 39 on ai-context is the definitive tentative design. The full house-building system is still not approved for V1; no Unity code or main branch changes. Next question: what happens to furniture/placed objects when attempting to dismantle their HouseCell (block until cleared, inventory transfer, drop to ground, or other).
