# SHADOW ARENA · Kiểm kê tài nguyên nhân vật 3D

Ngày kiểm tra **12/12/2026**. Unity **6000.6.11f1** đã đọc toàn bộ thư mục `Assets/_Project/Art/Characters/` trên bản sao của dự án bằng AssetDatabase, ModelImporter và dữ liệu renderer. Cấu hình URP đang dùng là `PC_RPAsset`. Mọi đường dẫn dưới đây tính từ thư mục thư viện.

## Tóm tắt

| Hạng mục | Kết quả |
| --- | --- |
| File model | 26 FBX gồm 14 nhân vật/sinh vật và 12 vũ khí/phụ kiện. Không có OBJ, GLB, glTF, DAE, BLEND hoặc định dạng model khác trong thư mục. |
| Prefab | 4 prefab thử, mỗi prefab dùng lại một FBX nguồn và Avatar của nó. |
| Rig và Avatar | 14 Avatar hợp lệ gồm 5 Humanoid và 9 Generic. Các FBX phụ kiện là mesh tĩnh. |
| Animation | 233 clip sử dụng được dưới dạng sub-asset FBX, gồm 105 clip Humanoid và 128 clip Generic. Unity còn tạo 233 clip nội bộ `__preview__`, đã loại khỏi số liệu. Không có file `.anim` rời. |
| Material và texture | 6 file `.mat`, 32 material nhúng trong FBX, 5 atlas PNG dùng cho model và 1 ảnh PNG tài liệu. |

Các prefab được kiểm tra có Animator và Avatar kế thừa từ FBX. Chúng đang ở mức prefab hiển thị. Chưa có Animator Controller, Input, CharacterController, Rigidbody hay logic gameplay gắn trên chúng. Đánh giá “có thể điều khiển” bên dưới xét model, rig và clip có sẵn, chưa phải xác nhận điều khiển trong Play Mode.

## Nhân vật và sinh vật

Số xương là số Transform xương khác nhau được tham chiếu qua `SkinnedMeshRenderer.bones` trên từng model. Unity xác nhận không có slot xương rỗng trong các model hoặc prefab đã kiểm tra. Đây là số xương skin đang tham chiếu, khác với số trường ánh xạ Mecanim.

| Vai trò | FBX | Xương skin | Rig / Avatar | Clip | Khả năng điều khiển | Tùy chỉnh |
| --- | --- | ---: | --- | ---: | --- | --- |
| Kael, hiệp sĩ | [MainCharacter/Knight.fbx](MainCharacter/Knight.fbx) | 41 | Humanoid · `KnightAvatar` | 21 | Phù hợp nhất để tích hợp điều khiển humanoid. | Bật tắt riêng mũ, áo choàng, kiếm và khiên. Có slot hai tay và atlas giáp. |
| Chiến binh | [Humanoid/Barbarian.fbx](Humanoid/Barbarian.fbx) | 41 | Humanoid · `BarbarianAvatar` | 21 | Phù hợp cho nhân vật cận chiến humanoid. | Mũ, áo choàng, rìu một tay hoặc hai tay, khiên và vật liệu riêng. |
| Mage | [Humanoid/Mage.fbx](Humanoid/Mage.fbx) | 41 | Humanoid · `MageAvatar` | 21 | Phù hợp cho nhân vật pháp sư humanoid. | Mũ, áo choàng, sách, đũa phép và trượng có renderer riêng. |
| Chiến binh nhẹ, cung thủ dùng nỏ | [Humanoid/Rogue.fbx](Humanoid/Rogue.fbx) | 41 | Humanoid · `RogueAvatar` | 21 | Phù hợp cho nhân vật humanoid thiên về tầm xa. | Áo choàng, dao, nỏ một tay hoặc hai tay và vật liệu. Tóc nằm trong mesh đầu của mẫu. |
| Chiến binh nhẹ, cung thủ dùng nỏ | [Humanoid/Rogue_Hooded.fbx](Humanoid/Rogue_Hooded.fbx) | 41 | Humanoid · `Rogue_HoodedAvatar` | 21 | Phù hợp cho nhân vật humanoid thiên về tầm xa hoặc né tránh. | Mesh đầu có mũ trùm, áo choàng và thiết bị tay riêng. Đổi sang đầu không mũ bằng biến thể phù hợp. |
| Goblin | [Monsters/Quaternius/Goblin_Female.fbx](Monsters/Quaternius/Goblin_Female.fbx) | 23 | Generic · `Goblin_FemaleAvatar` | 11 | Có thể điều khiển trong chế độ thử hoặc AI với clip Generic của bộ này. | Một mesh thân. Có slot material cho da, áo, mặt, tóc và quần. Có thể gắn vũ khí vào xương `Fist.L` hoặc `Fist.R`. |
| Goblin Scout | [Monsters/Quaternius/Goblin_Male.fbx](Monsters/Quaternius/Goblin_Male.fbx) | 23 | Generic · `Goblin_MaleAvatar` | 11 | Có thể điều khiển ở tỷ lệ prefab thử với clip Generic. | Một mesh thân. Đổi màu da, răng, mặt và quần theo material. Dùng xương `Fist.L` hoặc `Fist.R` để gắn vũ khí. |
| Skeleton, chiến binh | [Monsters/Skeleton_Warrior.fbx](Monsters/Skeleton_Warrior.fbx) | 41 | Generic · `Skeleton_WarriorAvatar` | 21 | Có thể điều khiển với Animator Generic và clip đi kèm. | Mũ, áo choàng và mắt là renderer riêng. Có hai slot tay và material phát sáng cho mắt. |
| Skeleton, Mage | [Monsters/Skeleton_Mage.fbx](Monsters/Skeleton_Mage.fbx) | 41 | Generic · `Skeleton_MageAvatar` | 21 | Có thể điều khiển với Animator Generic và clip đi kèm. | Mũ, sọ, hàm, mắt và hai slot tay. Có thể gắn trượng và đổi material. |
| Skeleton, chiến binh nhẹ | [Monsters/Skeleton_Rogue.fbx](Monsters/Skeleton_Rogue.fbx) | 41 | Generic · `Skeleton_RogueAvatar` | 21 | Có thể điều khiển với Animator Generic và clip đi kèm. | Mũ trùm, áo choàng, hàm và mắt tách riêng. Có hai slot tay. |
| Skeleton | [Monsters/Skeleton_Minion.fbx](Monsters/Skeleton_Minion.fbx) | 41 | Generic · `Skeleton_MinionAvatar` | 21 | Có thể điều khiển với Animator Generic và clip đi kèm. | Áo choàng, đầu, hàm và mắt tách riêng. Có hai slot tay. |
| Monster bay | [Monsters/Quaternius/Bat.fbx](Monsters/Quaternius/Bat.fbx) | 24 | Generic · `BatAvatar` | 5 | Có thể điều khiển với hệ thống bay riêng. | Thân và mắt là hai renderer. Đổi material vùng thân, mắt, mũi hoặc bụng. Trang bị tay kiểu humanoid không áp dụng. |
| Monster bay, Boss thay thế | [Monsters/Quaternius/Dragon.fbx](Monsters/Quaternius/Dragon.fbx) | 28 | Generic · `DragonAvatar` | 5 | Có thể điều khiển với hệ thống bay hoặc logic quái riêng. | Thân và mắt là hai renderer. Đổi material cánh, móng, mắt, thân và bụng. |
| Boss The Fallen Knight | [Bosses/Quaternius/KnightCharacter.fbx](Bosses/Quaternius/KnightCharacter.fbx) | 31 | Generic · `KnightCharacterAvatar` | 12 | Có thể điều khiển với clip Generic, gồm chạy, nhảy, lăn và tấn công. | Mũ, giáp vai và kiếm là FBX rời. Prefab thử gắn vào `Head`, `Neck` và `Palm.R`. Thân, da và ủng có material riêng. |

## Đề xuất Kael

**Ưu tiên [Knight_ArtPreview](MainCharacter/Knight_ArtPreview.prefab)** và FBX nguồn [Knight](MainCharacter/Knight.fbx). Mẫu có 41 xương skin, Avatar Humanoid hợp lệ, 21 clip gồm đi, chạy, nhảy, né, đỡ và nhiều kiểu đánh. Mũ và áo choàng là bộ phận riêng. Prefab thử đã đặt chiều cao 1,85 m, giữ kiếm một tay và khiên huy hiệu, đồng thời tắt các biến thể vũ khí chồng lấn. Các slot `handslot.l` và `handslot.r` cho phép thay thiết bị ngay trong Prefab Variant.

Hình thể KayKit mang phong cách chibi, phù hợp thử dáng và thiết bị. Atlas chung thuận tiện để đổi màu, nhưng các bộ giáp và tóc không có sẵn như một hệ thống wardrobe độc lập. **Cần kiểm tra trước retarget** vì Unity báo cảnh báo nhập animation cho cả năm FBX Humanoid của KayKit. Mapping hiện tại của Knight ánh xạ `LeftHand` và `RightHand` vào `wrist.l` và `wrist.r`, trong khi hierarchy cũng có `hand.l` và `hand.r`. Hãy xem độ xoay cổ tay, vị trí nắm vũ khí và root motion trong Animation Preview trước khi duyệt tích hợp.

**Phương án dự phòng** là [Barbarian](Humanoid/Barbarian.fbx) nếu muốn dáng chiến binh nặng trên cùng bộ Humanoid. [KnightCharacter](Bosses/Quaternius/KnightCharacter.fbx) hợp với vai trò The Fallen Knight nhờ dáng cao và phụ kiện giáp rời. Mẫu này hiện dùng Generic, thuận tiện hơn khi giữ bộ clip riêng cho Boss.

## Prefab thử

| Prefab | Model nguồn | Avatar gắn trên Animator | Nội dung nhận diện |
| --- | --- | --- | --- |
| [MainCharacter/Knight_ArtPreview.prefab](MainCharacter/Knight_ArtPreview.prefab) | [Knight.fbx](MainCharacter/Knight.fbx) | `KnightAvatar` | Mũ, áo choàng, kiếm một tay và khiên huy hiệu đang bật. Các khiên khác, kiếm tay phụ và kiếm hai tay đang tắt. |
| [Monsters/Skeleton_Warrior_ArtPreview.prefab](Monsters/Skeleton_Warrior_ArtPreview.prefab) | [Skeleton_Warrior.fbx](Monsters/Skeleton_Warrior.fbx) | `Skeleton_WarriorAvatar` | Giữ mũ, áo choàng, mắt và các phần cơ thể của Skeleton Warrior. |
| [Monsters/Quaternius/Goblin_Male_ArtPreview.prefab](Monsters/Quaternius/Goblin_Male_ArtPreview.prefab) | [Goblin_Male.fbx](Monsters/Quaternius/Goblin_Male.fbx) | `Goblin_MaleAvatar` | Giữ một skinned mesh Body và bốn material gốc. |
| [Bosses/Quaternius/KnightCharacter_ArtPreview.prefab](Bosses/Quaternius/KnightCharacter_ArtPreview.prefab) | [KnightCharacter.fbx](Bosses/Quaternius/KnightCharacter.fbx) | `KnightCharacterAvatar` | Có ba FBX phụ kiện gắn theo xương gồm Helmet1, ShoulderPads và Sword. |

Không phát hiện Missing Script hoặc material slot rỗng trong bốn prefab.

## FBX vũ khí và phụ kiện

Toàn bộ 12 FBX dưới đây có rig `None`, không chứa Avatar hay clip. Cột material ghi các slot được renderer dùng thực tế.

| FBX | Material trên renderer |
| --- | --- |
| [Armor/Quaternius/Helmet1.fbx](Armor/Quaternius/Helmet1.fbx) | `DarkGrey`, `Grey` |
| [Armor/Quaternius/ShoulderPads.fbx](Armor/Quaternius/ShoulderPads.fbx) | `Grey` |
| [Armor/Skeleton_Shield_Large_A.fbx](Armor/Skeleton_Shield_Large_A.fbx) | `skeleton_texture` |
| [Armor/shield_badge.fbx](Armor/shield_badge.fbx) | `knight_texture` |
| [Weapons/Quaternius/Katana.fbx](Weapons/Quaternius/Katana.fbx) | `Black`, `Golden`, `Metal` |
| [Weapons/Quaternius/Sword.fbx](Weapons/Quaternius/Sword.fbx) | `Brown`, `Gold`, `Metal`, `Red` |
| [Weapons/Skeleton_Blade.fbx](Weapons/Skeleton_Blade.fbx) | `skeleton_texture` |
| [Weapons/axe_2handed.fbx](Weapons/axe_2handed.fbx) | `barbarian_texture` |
| [Weapons/crossbow_2handed.fbx](Weapons/crossbow_2handed.fbx) | `rogue_texture` |
| [Weapons/staff.fbx](Weapons/staff.fbx) | `mage_texture` |
| [Weapons/sword_1handed.fbx](Weapons/sword_1handed.fbx) | `knight_texture` |
| [Weapons/sword_2handed.fbx](Weapons/sword_2handed.fbx) | `knight_texture` |

## Avatar và cấu hình rig

Cả 14 FBX nhân vật đặt `Avatar Definition = Create From This Model`, bật `Import Animation`, tắt `Optimize Game Objects` và có `Scale Factor = 1` trong ModelImporter. Bảng nhân vật liệt kê đủ các Avatar nhúng. Prefab dùng lại Avatar của nguồn. Scale Factor của importer không chỉ định chiều cao gameplay cho mọi model.

Cả năm Avatar Humanoid dùng cùng 17 ánh xạ hiện tại.

- `Head → head`
- `Hips → hips`
- `LeftFoot → foot.l`
- `LeftHand → wrist.l`
- `LeftLowerArm → lowerarm.l`
- `LeftLowerLeg → lowerleg.l`
- `LeftToes → toes.l`
- `LeftUpperArm → upperarm.l`
- `LeftUpperLeg → upperleg.l`
- `RightFoot → foot.r`
- `RightHand → wrist.r`
- `RightLowerArm → lowerarm.r`
- `RightLowerLeg → lowerleg.r`
- `RightToes → toes.r`
- `RightUpperArm → upperarm.r`
- `RightUpperLeg → upperleg.r`
- `Spine → spine`

Các Avatar Generic của Skeleton, Goblin, Bat, Dragon và KnightCharacter giữ hierarchy riêng. Chúng không có bảng ánh xạ Mecanim Humanoid.

## Animation Clip nhúng

Các nhóm dưới đây liệt kê đầy đủ tên của 233 clip, gộp những FBX có cùng bộ tên. Một tên lặp trên các FBX là một sub-asset riêng. Dấu `|` trong tên clip Quaternius là một phần tên Unity đã nhập.

### KnightCharacter

**12 clip trên mỗi FBX.** Nguồn [KnightCharacter.fbx](Bosses/Quaternius/KnightCharacter.fbx).

`HumanArmature|Death`, `HumanArmature|Idle`, `HumanArmature|Idle_swordLeft`, `HumanArmature|Idle_swordRight`, `HumanArmature|Jump`, `HumanArmature|Roll`, `HumanArmature|Roll_sword`, `HumanArmature|Run`, `HumanArmature|Run_swordAttack`, `HumanArmature|Run_swordRight`, `HumanArmature|Walking`, `HumanArmature|swordAttackJump`.

### Barbarian, Mage, Rogue, Rogue_Hooded, Knight, Skeleton_Mage, Skeleton_Minion, Skeleton_Rogue, Skeleton_Warrior

**21 clip trên mỗi FBX.** Nguồn [Barbarian.fbx](Humanoid/Barbarian.fbx), [Mage.fbx](Humanoid/Mage.fbx), [Rogue.fbx](Humanoid/Rogue.fbx), [Rogue_Hooded.fbx](Humanoid/Rogue_Hooded.fbx), [Knight.fbx](MainCharacter/Knight.fbx), [Skeleton_Mage.fbx](Monsters/Skeleton_Mage.fbx), [Skeleton_Minion.fbx](Monsters/Skeleton_Minion.fbx), [Skeleton_Rogue.fbx](Monsters/Skeleton_Rogue.fbx), [Skeleton_Warrior.fbx](Monsters/Skeleton_Warrior.fbx).

`1H_Melee_Attack_Chop`, `1H_Melee_Attack_Slice_Diagonal`, `1H_Melee_Attack_Slice_Horizontal`, `2H_Melee_Attack_Chop`, `2H_Ranged_Aiming`, `2H_Ranged_Shoot`, `Block`, `Death_A`, `Death_B`, `Dodge_Forward`, `Hit_A`, `Hit_B`, `Idle`, `Jump_Idle`, `Jump_Land`, `Jump_Start`, `Running_A`, `Running_B`, `Spellcast_Shoot`, `Walking_A`, `Walking_B`.

### Bat

**5 clip trên mỗi FBX.** Nguồn [Bat.fbx](Monsters/Quaternius/Bat.fbx).

`BatArmature|Bat_Attack`, `BatArmature|Bat_Attack2`, `BatArmature|Bat_Death`, `BatArmature|Bat_Flying`, `BatArmature|Bat_Hit`.

### Dragon

**5 clip trên mỗi FBX.** Nguồn [Dragon.fbx](Monsters/Quaternius/Dragon.fbx).

`DragonArmature|Dragon_Attack`, `DragonArmature|Dragon_Attack2`, `DragonArmature|Dragon_Death`, `DragonArmature|Dragon_Flying`, `DragonArmature|Dragon_Hit`.

### Goblin_Female, Goblin_Male

**11 clip trên mỗi FBX.** Nguồn [Goblin_Female.fbx](Monsters/Quaternius/Goblin_Female.fbx), [Goblin_Male.fbx](Monsters/Quaternius/Goblin_Male.fbx).

`CharacterArmature|Defeat`, `CharacterArmature|Idle`, `CharacterArmature|PickUp`, `CharacterArmature|Punch`, `CharacterArmature|RecieveHit`, `CharacterArmature|Shoot_OneHanded`, `CharacterArmature|SitDown`, `CharacterArmature|StandUp`, `CharacterArmature|Victory`, `CharacterArmature|Walk`, `CharacterArmature|Walk_Carry`.

## Material và texture

Tất cả 38 material kiểm kê dùng shader `Universal Render Pipeline/Lit`. Năm material KayKit trỏ vào atlas màu sRGB 1024 × 1024. `Skeleton_Glow` dùng màu và phát sáng từ material. Các material nhúng dưới đây dùng màu riêng và không có Base Map trỏ vào texture ngoài.

| Material rời | Base Map |
| --- | --- |
| [Materials/Skeleton_Glow.mat](Materials/Skeleton_Glow.mat) | Không gắn texture |
| [Materials/barbarian_texture.mat](Materials/barbarian_texture.mat) | [Textures/barbarian_texture.png](Textures/barbarian_texture.png) |
| [Materials/knight_texture.mat](Materials/knight_texture.mat) | [Textures/knight_texture.png](Textures/knight_texture.png) |
| [Materials/mage_texture.mat](Materials/mage_texture.mat) | [Textures/mage_texture.png](Textures/mage_texture.png) |
| [Materials/rogue_texture.mat](Materials/rogue_texture.mat) | [Textures/rogue_texture.png](Textures/rogue_texture.png) |
| [Materials/skeleton_texture.mat](Materials/skeleton_texture.mat) | [Textures/skeleton_texture.png](Textures/skeleton_texture.png) |

| FBX có material nhúng | Tên toàn bộ material nhúng |
| --- | --- |
| [Armor/Quaternius/Helmet1.fbx](Armor/Quaternius/Helmet1.fbx) | `DarkGrey`, `Grey` |
| [Armor/Quaternius/ShoulderPads.fbx](Armor/Quaternius/ShoulderPads.fbx) | `Grey` |
| [Bosses/Quaternius/KnightCharacter.fbx](Bosses/Quaternius/KnightCharacter.fbx) | `Armor`, `Boots`, `Skin` |
| [Monsters/Quaternius/Bat.fbx](Monsters/Quaternius/Bat.fbx) | `Belly`, `Black`, `Eyes`, `Main`, `Nose` |
| [Monsters/Quaternius/Dragon.fbx](Monsters/Quaternius/Dragon.fbx) | `Belly`, `Claws`, `Eyes`, `Main`, `Wings` |
| [Monsters/Quaternius/Goblin_Female.fbx](Monsters/Quaternius/Goblin_Female.fbx) | `Face`, `Hair`, `Pants`, `Shirt`, `Skin` |
| [Monsters/Quaternius/Goblin_Male.fbx](Monsters/Quaternius/Goblin_Male.fbx) | `Face`, `Pants`, `Skin`, `Teeth` |
| [Weapons/Quaternius/Katana.fbx](Weapons/Quaternius/Katana.fbx) | `Black`, `Golden`, `Metal` |
| [Weapons/Quaternius/Sword.fbx](Weapons/Quaternius/Sword.fbx) | `Brown`, `Gold`, `Metal`, `Red` |

Ảnh còn lại là [CHARACTER_PREVIEW.png](Documentation/CHARACTER_PREVIEW.png), ảnh tài liệu nguồn 1600 × 960. Unity nhận ảnh này là `Cubemap` trong lần kiểm tra, và không có material nào trong thư viện dùng nó làm Base Map.

## Phạm vi kiểm tra

Kiểm tra trên bản sao có file nguồn khớp byte với thư viện trong dự án. Mã kiểm tra chỉ đọc sub-asset, cấu hình importer và các tham chiếu đã lưu. Báo cáo này là deliverable duy nhất. Chưa triển khai PHASE 02.
