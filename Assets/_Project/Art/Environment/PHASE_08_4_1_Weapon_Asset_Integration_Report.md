# PHASE 08.4.1 — Kiểm kê và tích hợp vũ khí

## Kiểm kê hai dự án

Đã quét `Assets` theo đường dẫn và loại tài nguyên, sau đó đối chiếu GUID, renderer, mesh và material trong prefab cùng hai scene mục tiêu.

| Slot | PS nguồn | SHADOW ARENA |
|---|---|---|
| 1 · Ancient Sword | Có `Sword.fbx` và `Sword_tex.fbx` của RPGPackFree cùng các prefab đi kèm. | Kiếm một tay thật được kế thừa từ `Knight_ArtPreview` trong `Kael_Player`. Kiểm tra Game View thấy renderer và material của kiếm hoạt động. `SwordHitbox` dùng hai điểm trên lưỡi kiếm. |
| 2 · Rifle | Mesh `Gun` trong `Assets/Models/Characters/Player.fbx`, fileID `4300000`. Prefab `Assets/Prefabs/Player.prefab` dùng SkinnedMeshRenderer và `GunMaterial`; PS có diffuse, normal, occlusion và specular. | `RifleVisual.prefab` có MeshFilter với 1.450 vertex, MeshRenderer, material URP/Lit, diffuse/normal/occlusion và một transform Muzzle. Hai scene đã trỏ đúng prefab. |
| 3 · Stink | `StinkAttack`, `StinkProjectile` và `StinkHit` có particle, material, texture và scripts. | Projectile, trail, vùng va chạm và logic sát thương trong PsArsenal/PsCombatVisuals. |
| 4 · Frost | `FrostAttack` và `FrostCone` dùng particle và logic slow/debuff. | Hình nón, particle, sát thương vùng và slow. |
| 5 · Lightning | `LightningAttack` và `LightningBolt` có LineRenderer, particle, material và texture. | Tia sét, điểm trúng và logic ray. |
| 6 · Slime | `SlimeAttack`, `SlimeProjectile`, `SlimeHit` và `SlimeDebuff` là tài nguyên đòn đánh. | Projectile, trail, splash và bốn nhịp sát thương theo thời gian. Model `Slime_Level_1.fbx` của PS thuộc quái vật, không phải vũ khí. |
| G · Magic | `Assets/Scenes/Magic.prefab` chứa hệ thống particle và script xử lý đòn. | Hai vòng lan tỏa, particle và sát thương vùng. |

Không tìm thấy model cầm tay riêng cho Stink, Frost, Lightning, Slime hoặc Magic trong các prefab PS tương ứng. Target có thêm các FBX kiếm một tay, kiếm hai tay, rìu, staff, crossbow, Skeleton Blade, Sword và Katana của Quaternius. Chúng là tài nguyên 3D riêng và chưa được gán làm các slot PS.

## Tài nguyên sử dụng và thay đổi

- **Prefab sử dụng lại** [RifleVisual.prefab](../Combat/PSRifle/RifleVisual.prefab), [RifleMesh.asset](../Combat/PSRifle/RifleMesh.asset) và [RifleURP.mat](../Combat/PSRifle/RifleURP.mat). Mesh tĩnh được tách từ Gun, giữ hình học và UV. Ba texture GunDiffuse, GunNormals và GunOcclusion trong target khớp byte với PS. Không sao chép thêm asset hoặc tạo prefab trùng trong lượt này. Kiếm hiện có tiếp tục lấy từ [Kael_Player.prefab](../../Prefabs/Kael_Player.prefab).
- **Script cập nhật** [PsArsenal.cs](../../Scripts/PSGameplay/PsArsenal.cs). Hiển thị sáu nút slot và slot đang chọn, nhận cả hàng phím số và NumPad. `T` mở khóa con trỏ để chọn bằng HUD. Khi ra đòn Rifle, hướng visual chuyển dần từ tư thế mang sang hướng bắn, trong khi vị trí cầm bám Right Weapon Socket. Logic ray, timing ra đòn, damage và hồi chiêu giữ nguyên.
- **Scene chỉnh sửa trong lượt này** không có. Hai override `rifleVisual` sẵn có được dùng lại. Đối chiếu mã và cấu hình xác nhận đòn từ PsArsenal đi qua `Damageable.Receive` và `HealthSystem`. `PlayerCombatController` vẫn dùng state Animator hiện có và mốc `HitStart` cho thời điểm phát đòn. Không thêm animation event hoặc sửa clip, controller, rig, skeleton, model hay môi trường.
- Editor log dự án ghi lần mở cuối trước đợt kiểm tra là `BossArena_FallenKnight`. Scene đó nằm ngoài phạm vi bộ slot PS. Trong hai scene được hỗ trợ, slot mặc định vẫn là Ancient Sword và cần chọn Rifle để thấy súng.

## Kiểm thử riêng từng scene

| Kiểm thử | AshenVillage Environment Preview | Whispering Forest |
|---|---|---|
| Unity Game View, Input System mô phỏng | Kiếm hiện, NumPad 2 chọn Rifle, W di chuyển với Rifle bám socket, LMB bắn Goblin từ 62 xuống 42 HP. Đổi 3 → 4 → 5 → 6 → 1 → 2, chỉ có một instance Rifle và không chồng kiếm. | Cùng các bước và kết quả. |
| Hiệu ứng qua input chiến đấu | LMB thực sự đi qua combat và tạo hiệu ứng Stink, Frost, Lightning và Slime. | Cùng các bước và kết quả. |
| Hồi quy Play Mode tách riêng | Kiểm tra Magic, tường chặn sát thương, Block, Perfect Parry và một sự kiện Death đối với Goblin, Skeleton, Wolf. | Cùng các bước và kết quả. |

Ảnh lấy từ Game View của bản sao kiểm thử. Góc bên hông chỉ được đặt lúc chụp để thấy thân Rifle. Kiểm thử dùng phím và chuột mô phỏng qua Unity Input System, chưa có phiên điều khiển thủ công. Unity Editor trong bản sao vẫn ghi lỗi QuickSearch đã thấy ở phase trước, không phát hiện lỗi compile, shader hoặc exception gameplay trong các ca nghiệm thu. PS nguồn được truy cập chỉ đọc.

- [AshenVillage Preview — Game View](Evidence/Phase08_4_1/AshenVillage_EnvironmentPreview_GameView.jpg)
- [WhisperingForest — Game View](Evidence/Phase08_4_1/WhisperingForest_GameView.jpg)
