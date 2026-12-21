# SHADOW ARENA — Phase 2E · Sức mạnh vũ khí ×3 và VFX

Phạm vi runtime gồm `AshenVillage_EnvironmentPreview` và `WhisperingForest`. Cả hai scene giữ nguyên checksum.

## Sát thương đo trong Play Mode

Cùng fixture đo HP trước/sau và số sự kiện `Damageable.Resolved` trên mục tiêu đủ máu, không phòng thủ. Áp dụng cùng kết quả cho hai scene.

| Vũ khí / đòn | Trước | Sau | Số lần xử lý trên một mục tiêu |
| --- | ---: | ---: | --- |
| Ancient Sword · Light 1 | 22 | 66 | 1 |
| Ancient Sword · Light 2 | 26 | 78 | 1 |
| Ancient Sword · Light 3 | 32 | 96 | 1 |
| Rifle | 20 | 60 | 1 |
| Stink · AoE | 25 | 75 | 1 mỗi mục tiêu |
| Frost · hình quạt | 8 | 24 | 1 mỗi mục tiêu |
| Lightning | 20 | 60 | 1 |
| Slime · va chạm và DOT | 8 + 4 × 6 = 32 | 24 + 4 × 18 = 96 | 1 va chạm + 4 tick |
| **Heavy Attack · kiếm** | **55** | **165** | **1** |

Kiếm nhân sát thương ở `SwordHitbox` sau kiểm tra hit hợp lệ. Năm vũ khí còn lại nhân tại điểm gọi `Damageable.Receive` của Arsenal. Các đường này độc lập và mỗi yêu cầu chỉ nhân một lần. Kiểm tra kiếm yêu cầu nguồn thuộc phe Player, có PlayerCombatController và nằm trong đúng đường dẫn scene. Arsenal đã dùng chung cổng đường dẫn trước khi bật. Hệ thống phòng thủ vẫn xử lý trước khi trừ HP, và HP mất được giới hạn bởi HP còn lại. Giá trị ×3 áp dụng trên đòn hợp lệ được áp dụng đầy đủ. Một đòn kết liễu, Block hoặc Perfect Parry vẫn tuân theo giới hạn và làm tròn cũ.

Stink và Frost xác nhận đúng một lần sát thương trên mỗi mục tiêu trong fixture hai mục tiêu. Slime giữ khoảng cách tick **0,5 giây** và cơ chế làm mới DOT cũ. Bài hai phát liên tiếp xác nhận hai splash cho hai điểm chạm, bốn tick sau lần làm mới và không phát splash theo tick. Heavy vẫn dùng kiếm khi đang chọn Rifle. Phép Magic giữ nguyên 30 sát thương mỗi mục tiêu và chi phí 80% mana.

## VFX trình bày

- **Kiếm và Heavy** giữ BladeRibbon, CombatAfterimages, điện bạc xanh và cung từ Charge slash blue. Vệt giữ lâu hơn một chút, lõi sáng rõ hơn và vòng xung kích Heavy rộng hơn ở điểm trúng.
- **Rifle** giữ charge vàng ở nòng, muzzle flash và tracer kết thúc tại raycast cũ. Prefab mới **RifleImpact** lấy từ **Sparks explode yellow** với **Point_Additive.mat** hiện có. Bụi mặt đất giữ cue riêng. Bớt flash tím dùng chung tại điểm trúng.
- **Stink** giữ Smoke hemisphere loop, Smoke puff, Smoke ground, lớp Smoke của Smoke AOE explosion và Green hit. Lớp khói sát nền đậm hơn, vòng phát sáng dịu hơn. Bán kính gameplay giữ nguyên.
- **Frost** giữ Snowflakes, Snow slash, Crystals và Snow hit. Giảm độ sáng và bề dày viền, đưa ba cụm tinh thể vào các tia đã dùng để vẽ quạt. Slow và vòng đời theo mục tiêu giữ nguyên.
- **Lightning** giữ Lightning aura, lõi beam và Electro hit. Ba nhánh ngắn lấy điểm neo trực tiếp trên beam và uốn theo thời gian. Các nhánh dùng pool đường nét, điểm cuối beam vẫn là kết quả trace cũ.
- **Slime** giữ thân co giãn, trail và các hạt Sparks green với Splat.png. Splash dùng cùng một cue mỗi lần va chạm hợp lệ, tăng kích thước trình bày và giảm lớp chớp tím dùng chung.

## Hồi quy và kiểm thử

- Cả hai scene chạy Play Mode; kiểm tra hit, trượt và tường chặn, gồm kiếm và raycast Rifle/Lightning. Block và Perfect Parry của Kael vẫn áp dụng đúng với đòn cố định trong fixture. Boss ambush qua kiểm thử spawn, truy đuổi, Attack, nhận sát thương, chết và được dọn. Fixture boss chưa xác nhận boss đánh trúng Kael.
- Bài đầu vào dùng chuột/bàn phím mô phỏng. Giữ LMB trên 5 giây giữ nhịp Stink **0,800 s** và Slime **0,500 s** theo log. Slime có đỉnh hai viên đang bay. Kiểm tra cả nhấn dồn, đổi slot, mất quyền input qua Controls, HitStun và chết. Combo Light 1–3, chuyển chạy sang Heavy, nhảy và xoay camera chạy trong bài hồi quy riêng.
- Hiệu ứng ngắn thu hồi về pool, charge dọn khi chết, pool sạch khi chuyển sang rừng, quay về làng và reload. Bài Game View và bài runtime không ghi gameplay Console error. Công cụ chạy headless có thông báo thuộc việc mở cửa sổ Game View của fixture. Ảnh Game View được lấy từ lượt có kết xuất. Các lượt thăm dò đã sửa fixture để chờ UI khởi tạo, đọc DOT theo thời gian gameplay và khởi tạo đúng HP mục tiêu. Unity Quick Search ghi lỗi ngoài gameplay trong Editor.
- Chưa kiểm thử thao tác trực tiếp bằng người chơi, webcam vật lý, GPU hoặc hiệu năng bản build Windows. Stress test Rifle 32 lượt phát liên tiếp ghi đỉnh 6 hiệu ứng cùng hoạt động ở mỗi scene và pool trở về 0 sau khi chờ. Số đo này chỉ mô tả vòng đời effect trong Editor.

## File và checksum

| File | Thay đổi |
| --- | --- |
| [SwordHitbox.cs](../../Scripts/Combat/SwordHitbox.cs) | Nhân ×3 trước Receive với kiếm của Kael trong hai scene. |
| [KaelCombatEffects.cs](../../Scripts/Combat/KaelCombatEffects.cs) | Nhánh hiệu ứng kiếm và Heavy giới hạn qua Arsenal của hai scene. |
| [PsArsenal.cs](../../Scripts/PSGameplay/PsArsenal.cs) | Nhân ×3 trước Receive cho năm vũ khí và các thay đổi cue trình bày. |
| [PsCombatVisuals.cs](../../Scripts/PSGameplay/PsCombatVisuals.cs) | Nhánh điện ngắn tái sử dụng pool Stroke. |
| [WeaponParticleEffects.cs](../../Scripts/PSGameplay/WeaponParticleEffects.cs) | Đăng ký cue RifleImpact trong ngân sách hiệu ứng hiện có. |
| [RifleImpact.prefab](../Combat/Resources/WeaponParticles/RifleImpact.prefab) | Bản nội bộ mới cùng metadata, tái sử dụng material URP. |

**1.868 file được bảo vệ giữ nguyên SHA-256.** Gói nhà cung cấp, toàn bộ scene, model, rig, Avatar, Animator Controller, clip, prefab nhân vật, dữ liệu Combat, Input, AI và Project Settings giữ nguyên. Material URP dùng lại nguyên trạng. Các fixture chỉ tồn tại ở bản sao tạm.

- [SHA-256 trước](../../../../Logs/Phase2E_Weapon_Power_X3/before.sha256) · [SHA-256 bàn giao](../../../../Logs/Phase2E_Weapon_Power_X3/after.sha256).
- [Sát thương/VFX trước](../../../../Logs/Phase2E_Weapon_Power_X3/before-vfx.log) · [Sát thương/VFX sau](../../../../Logs/Phase2E_Weapon_Power_X3/after-vfx.log) · [Nhịp phóng và input](../../../../Logs/Phase2E_Weapon_Power_X3/input.log) · [Kiếm và di chuyển](../../../../Logs/Phase2E_Weapon_Power_X3/motion.log) · [Heavy, tường và phòng thủ](../../../../Logs/Phase2E_Weapon_Power_X3/contact.log) · [Boss](../../../../Logs/Phase2E_Weapon_Power_X3/boss.log).

## Ảnh Game View trước và sau

| Vũ khí | AshenVillage_EnvironmentPreview | WhisperingForest |
| --- | --- | --- |
| Ancient Sword | [Trước](../../../../Logs/Phase2E_Weapon_Power_X3/before/AshenVillage_EnvironmentPreview-Sword.png) · [Sau](../../../../Logs/Phase2E_Weapon_Power_X3/after/AshenVillage_EnvironmentPreview-Sword.png) | [Trước](../../../../Logs/Phase2E_Weapon_Power_X3/before/WhisperingForest-Sword.png) · [Sau](../../../../Logs/Phase2E_Weapon_Power_X3/after/WhisperingForest-Sword.png) |
| Heavy | [Trước](../../../../Logs/Phase2E_Weapon_Power_X3/before/AshenVillage_EnvironmentPreview-Heavy.png) · [Sau](../../../../Logs/Phase2E_Weapon_Power_X3/after/AshenVillage_EnvironmentPreview-Heavy.png) | [Trước](../../../../Logs/Phase2E_Weapon_Power_X3/before/WhisperingForest-Heavy.png) · [Sau](../../../../Logs/Phase2E_Weapon_Power_X3/after/WhisperingForest-Heavy.png) |
| Rifle | [Trước](../../../../Logs/Phase2E_Weapon_Power_X3/before/AshenVillage_EnvironmentPreview-Rifle.png) · [Sau](../../../../Logs/Phase2E_Weapon_Power_X3/after/AshenVillage_EnvironmentPreview-Rifle.png) | [Trước](../../../../Logs/Phase2E_Weapon_Power_X3/before/WhisperingForest-Rifle.png) · [Sau](../../../../Logs/Phase2E_Weapon_Power_X3/after/WhisperingForest-Rifle.png) |
| Stink | [Trước](../../../../Logs/Phase2E_Weapon_Power_X3/before/AshenVillage_EnvironmentPreview-Stink.png) · [Sau](../../../../Logs/Phase2E_Weapon_Power_X3/after/AshenVillage_EnvironmentPreview-Stink.png) | [Trước](../../../../Logs/Phase2E_Weapon_Power_X3/before/WhisperingForest-Stink.png) · [Sau](../../../../Logs/Phase2E_Weapon_Power_X3/after/WhisperingForest-Stink.png) |
| Frost | [Trước](../../../../Logs/Phase2E_Weapon_Power_X3/before/AshenVillage_EnvironmentPreview-Frost.png) · [Sau](../../../../Logs/Phase2E_Weapon_Power_X3/after/AshenVillage_EnvironmentPreview-Frost.png) | [Trước](../../../../Logs/Phase2E_Weapon_Power_X3/before/WhisperingForest-Frost.png) · [Sau](../../../../Logs/Phase2E_Weapon_Power_X3/after/WhisperingForest-Frost.png) |
| Lightning | [Trước](../../../../Logs/Phase2E_Weapon_Power_X3/before/AshenVillage_EnvironmentPreview-Lightning.png) · [Sau](../../../../Logs/Phase2E_Weapon_Power_X3/after/AshenVillage_EnvironmentPreview-Lightning.png) | [Trước](../../../../Logs/Phase2E_Weapon_Power_X3/before/WhisperingForest-Lightning.png) · [Sau](../../../../Logs/Phase2E_Weapon_Power_X3/after/WhisperingForest-Lightning.png) |
| Slime | [Trước](../../../../Logs/Phase2E_Weapon_Power_X3/before/AshenVillage_EnvironmentPreview-Slime.png) · [Sau](../../../../Logs/Phase2E_Weapon_Power_X3/after/AshenVillage_EnvironmentPreview-Slime.png) | [Trước](../../../../Logs/Phase2E_Weapon_Power_X3/before/WhisperingForest-Slime.png) · [Sau](../../../../Logs/Phase2E_Weapon_Power_X3/after/WhisperingForest-Slime.png) |
