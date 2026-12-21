# SHADOW ARENA · PHASE 01.5 — Thư viện nhân vật

Ngày kiểm tra **12/12/2026**. Đường dẫn trong các bảng tính từ `Assets/_Project/Art/Characters/`. Đây là thư viện để thử dáng, rig và thiết bị khi thiết kế nhân vật cho Unity 6. Các mẫu KayKit có tỉ lệ hoạt hình rõ và thích hợp để thử trong góc nhìn thứ ba. Kael và The Fallen Knight vẫn cần một lựa chọn mỹ thuật cuối.

## Bản tải công khai

| Gói và tác giả | Giấy phép | Game thương mại | Ghi công | Chỉnh sửa | Nguồn chính thức |
| --- | --- | --- | --- | --- | --- |
| KayKit Adventurers 1.0 · Kay Lousberg | CC0 1.0 · miễn phí | Có | Tùy chọn | Có | [Kho tác giả](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0) · [ZIP đúng commit](https://codeload.github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0/zip/672074b73ba276876a19e8816ecdc5241817ab47) |
| KayKit Skeletons 1.0 · Kay Lousberg | CC0 1.0 · miễn phí | Có | Tùy chọn | Có | [Kho tác giả](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0) · [ZIP đúng commit](https://codeload.github.com/KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0/zip/15b62b9bad122f72926c10fb14d622c73819fa54) |
| Animated Characters Pack · Quaternius | CC0 1.0 · miễn phí | Có | Tùy chọn | Có | [Bài đăng của tác giả](https://opengameart.org/content/animated-characters-pack) · [ZIP](https://opengameart.org/sites/default/files/ultimate_animated_character_pack_by_quaternius.zip) |
| LowPoly Animated Monsters · Quaternius | CC0 1.0 · miễn phí | Có | Tùy chọn | Có | [Bài đăng của tác giả](https://opengameart.org/content/lowpoly-animated-monsters) · [ZIP](https://opengameart.org/sites/default/files/Animated%20Monster%20Pack%20by%20%40Quaternius.zip) |
| LowPoly Animated Knight · Quaternius | CC0 1.0 · miễn phí | Có | Tùy chọn | Có | [Bài đăng của tác giả](https://opengameart.org/content/lowpoly-animated-knight) · [ZIP](https://opengameart.org/sites/default/files/Knight%20Character%20by%20%40Quaternius.zip) |

Hai kho KayKit là bản **1.0** công khai. Bản Adventurers trên itch.io hiện có bản miễn phí **2.0** với FBX và các gói Extra/Source riêng. Có thể dùng bản FBX tác giả cung cấp nếu bắt đầu một biến thể mới và giữ nguyên đường dẫn của các prefab hiện tại. Bản 1.0 đã nhập dùng model GLB của tác giả, xuất FBX qua Blender 4.5.3, giữ các mesh và rig gốc, bỏ đối tượng trợ giúp hiển thị của Blender, chọn 21 clip trên mỗi nhân vật và giữ atlas PNG gốc. [KayKit Adventurers](https://kaylousberg.itch.io/kaykit-adventurers) · [KayKit Skeletons](https://kaylousberg.itch.io/kaykit-skeletons) · [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)

Giấy phép gốc của hai gói KayKit và của LowPoly Animated Monsters nằm trong [Imported/KayKit](../Imported/KayKit/) và [Imported/Quaternius](../Imported/Quaternius/). Điều khoản của hai gói Quaternius còn lại được ghi trên bài đăng CC0 của tác giả. FBX Quaternius được giữ nguyên từ ZIP và dùng màu material gốc. Atlas KayKit nằm trong `Textures/`, material URP rời trong `Materials/`. Bấm mũi tên cạnh FBX để xem clip bên trong. `Animations/` dành cho clip và Animator Override Controller do dự án tạo sau.

| Archive nguồn | SHA-256 |
| --- | --- |
| KayKit Adventurers | `00777a7b9811a7c7f8dd3fda4e56604f6a93b33673d64557153f354d677b47af` |
| KayKit Skeletons | `2e3e1107009fcb1ff4b2bccfe91c7e823264e267f20124438916f21a2d6b8e6f` |
| Quaternius Animated Characters | `0295062cbc72da52ee804f39ac38694901a40458011f9b2638fc7ef13ed509da` |
| Quaternius LowPoly Animated Monsters | `acab2bddc5939f9b1b92c930507d73e0fd80037a39631cf2049bb6cfcaec1acd` |
| Quaternius LowPoly Animated Knight | `36aed14d0e27282bd006982e00206a852b1d8c00fc72f95c2437d9b4b5dccdb9` |

## Chọn mẫu theo vai trò

| Vai trò | Mẫu và vị trí | Cách dùng |
| --- | --- | --- |
| Kael | `MainCharacter/Knight.fbx` | Ưu tiên thử giáp thép xỉn, áo choàng đỏ rượu và silhouette kiếm một tay. Model có mesh mũ và áo choàng riêng. |
| Knight | `MainCharacter/Knight.fbx` | Làm nhân vật phụ hoặc địch hiệp sĩ bằng vật liệu và bộ vũ khí riêng. |
| Warrior | `Humanoid/Barbarian.fbx` | Thân rộng, thử giáp nặng và `Weapons/axe_2handed.fbx`. |
| Mage | `Humanoid/Mage.fbx` | Dùng với `Weapons/staff.fbx`. Skeleton Mage phù hợp cho pháp sư địch. |
| Archer | `Humanoid/Rogue.fbx` hoặc `Humanoid/Rogue_Hooded.fbx` | Phối cùng `Weapons/crossbow_2handed.fbx` để dựng cung thủ dùng nỏ. |
| Skeleton | `Monsters/Skeleton_Warrior.fbx`, `Skeleton_Mage.fbx`, `Skeleton_Rogue.fbx`, `Skeleton_Minion.fbx` | Bốn silhouette cùng atlas. Warrior có giáp đầu và áo choàng, dùng được cho địch cận chiến hoặc miniboss thử nghiệm. |
| Goblin | `Monsters/Quaternius/Goblin_Male.fbx`, `Goblin_Female.fbx` | Dùng để thử dáng thấp và bộ trang bị gọn cho Goblin Scout. Dark Fantasy Goblin là phương án có texture PBR để xem thêm. |
| Dark Monster | `Monsters/Quaternius/Bat.fbx`, `Dragon.fbx` | Bat cho quái bay nhỏ, Dragon cho quái lớn hoặc một Boss thử nghiệm. Crypt Cyclops là ứng viên có vật liệu chi tiết hơn. |
| The Fallen Knight | `Bosses/Quaternius/KnightCharacter.fbx` hoặc KayKit Skeleton Warrior | Thử giáp rời từ `Armor/Quaternius/` và kiếm trong `Weapons/Quaternius/`. Dark Knights Full Pack và Hollowed Knight là ứng viên mỹ thuật trả phí. |

## Tải thủ công hoặc cần giấy phép mua

| Tài nguyên và tác giả | Giá và giấy phép | Game thương mại | Ghi công | Chỉnh sửa | Đường dẫn và thư mục đích |
| --- | --- | --- | --- | --- | --- |
| Free Model – Rigged Fantasy Knight Character · Michael Fry | Miễn phí · CC Attribution như ghi trên listing | Có, theo CC Attribution | Bắt buộc. Ghi tác giả, URL model và giấy phép, nêu thay đổi | Có | [Sketchfab](https://sketchfab.com/3d-models/free-model-rigged-fantasy-knight-character-674a92bf33724d42888be228fa856392) → đăng nhập, bấm **Download 3D Model** → `Imported/MichaelFry/`. Phù hợp đối chiếu Knight hoặc boss. Listing công bố có texture và rig, còn mapping Humanoid cần kiểm tra sau tải. |
| Ultimate Monsters · Quaternius | Miễn phí · CC0 theo trang gói | Có | Tùy chọn | Có | [Trang gói](https://quaternius.com/packs/ultimatemonsters.html) · [Drive từ nút Download chính thức](https://drive.google.com/drive/folders/18m4KpzpEzhC9wl7jzr6dUc0N8Jozr79C?usp=sharing) → `Imported/Quaternius/UltimateMonsters/`, chọn từ `Big/FBX`. Drive báo vượt hạn mức khi lấy file giấy phép, nên gói này chưa được nhập. Đọc `License.txt` của bản lấy được trước khi sử dụng. |
| Dark Fantasy Goblin · Darkplates, giấy phép của Bento Pack | Miễn phí · giấy phép riêng trên itch.io | Có, khi đóng gói trong game theo điều khoản | Không | Có, trong phạm vi giấy phép | [Trang và giấy phép](https://darkplates.itch.io/dark-fantasy-goblin-free) → bấm **Download** cho `dark-fantasy-goblin-free-goblin.zip` → `Imported/Darkplates/Goblin/`. FBX và texture PBR; tác giả công bố đã thử URP 17.3. Tài nguyên có thành phần tạo bằng AI và chuyển động cấp phép bên thứ ba. Giữ `AI_DISCLOSURE.txt` và chỉ dùng nguồn trong kho riêng của đội theo giấy phép. |
| Dark Knights Full Pack · Novozhilov3D | Trả phí · Standard Unity Asset Store EULA, Single Entity theo listing | Có, nhúng trong game theo EULA | EULA chuẩn không đặt nghĩa vụ chung. Giữ thông báo kèm gói nếu có | Có, trong phạm vi EULA | [Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/humanoids/fantasy/dark-knights-full-pack-377178) → `Imported/Novozhilov3D/DarkKnights/`. Bộ giáp modular, Humanoid và vũ khí. Hợp làm bản mỹ thuật cho Kael hoặc The Fallen Knight. Listing ghi URP trên Unity 2022.3, cần xác nhận thêm với dự án này. |
| Hollowed Knight – Dark Fantasy Character · Njordmund | Trả phí · Standard Unity Asset Store EULA, Extension Asset theo listing | Có, nhúng trong game theo EULA | EULA chuẩn không đặt nghĩa vụ chung. Giữ thông báo kèm gói nếu có | Có, trong phạm vi EULA | [Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/hollowed-knight-dark-fantasy-character-409816) → `Imported/Njordmund/HollowedKnight/`. Ưu tiên thử cho The Fallen Knight. Listing mô tả hiệp sĩ modular, hỗ trợ URP và có animation. |
| Crypt Cyclops · AH Art Hiraeth | Trả phí · Standard Unity Asset Store EULA, Extension Asset theo listing | Có, nhúng trong game theo EULA | EULA chuẩn không đặt nghĩa vụ chung. Giữ thông báo kèm gói nếu có | Có, trong phạm vi EULA | [Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/humanoids/fantasy/crypt-cyclops-424084) → `Imported/AHArtHiraeth/CryptCyclops/`. Mẫu quái lớn hoặc boss khác, có lựa chọn Generic và Humanoid; listing dùng Unity `6000.5.7` và công bố URP. |
| Mixamo · Adobe | Miễn phí với Adobe ID · điều khoản Adobe/Mixamo, royalty-free theo FAQ | Có, với model và clip được tích hợp vào game | FAQ không nêu yêu cầu ghi công. Xem điều khoản tài khoản tại lúc tải | Có thể chỉnh animation và retarget trong luồng Adobe; quyền với model tự tải lên thuộc nguồn model đó | [Mixamo](https://www.mixamo.com/) · [FAQ Adobe](https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html) → đăng nhập, chọn và tải FBX → `Animations/Mixamo/`. Dùng khi cần thêm clip hai chân. |

Với gói Asset Store đã có quyền dùng, đăng nhập Unity và vào **Window → Package Manager → My Assets**. Xem trước gói, chọn model, vật liệu, texture và animation cần thiết. Một số gói sẽ nhập vào thư mục mặc định của tác giả. Nếu cần tổ chức lại, di chuyển bằng Project window để Unity giữ GUID, hoặc tạo prefab variant của dự án trong thư mục vai trò. Tôn trọng yêu cầu seat đối với asset có nhãn Extension, các thông báo đi kèm và quyền phân phối game với asset nhúng. [Unity Asset Store EULA](https://unity.com/legal/as-terms) · [Unity Asset Store EULA FAQ](https://assetstore.unity.com/browse/eula-faq)

## Kiểm tra trong Unity

Thư viện có **14 nhân vật và sinh vật**, **12 FBX vũ khí hoặc phụ kiện**, **5 atlas KayKit 1024 × 1024**, và **4 prefab thử hình dáng**. Unity `6000.6.11f1` đã mở FBX, kiểm tra liên kết material và xương, rồi render các mẫu bằng URP 17.6.0. [Ảnh render các mẫu](CHARACTER_PREVIEW.png)

Thứ tự trong ảnh, từ trái sang phải và từ trên xuống dưới.

1. Knight, Barbarian, Mage, Rogue, Rogue Hooded.
2. Skeleton Warrior, Skeleton Mage, Skeleton Rogue, Skeleton Minion, Goblin Female.
3. Goblin Male, Bat, Dragon, KnightCharacter.

| Mẫu đã nhập | Rig Unity | Clip trên mỗi FBX | Chiều cao thô đo theo renderer |
| --- | --- | --- | --- |
| Knight, Barbarian, Mage, Rogue và Rogue Hooded | Humanoid | 21 | 2,28–2,40 m |
| Skeleton Warrior, Mage, Rogue và Minion | Generic | 21 | 2,25–2,26 m |
| Goblin Female và Male | Generic | 11 | 3,12–3,18 m |
| Bat và Dragon | Generic | 5 | 4,12–4,29 m |
| KnightCharacter | Generic | 12 | 5,71 m |

Các số phía trên là kích thước của model khi mới nhập, tính cả phần hiển thị ảnh hưởng đến bounds như mũ. Prefab thử dùng tỷ lệ mục tiêu riêng. Mở Prefab Mode bằng một trong các đường dẫn sau.

- [Knight_ArtPreview](../MainCharacter/Knight_ArtPreview.prefab) · cao 1,85 m. Mẫu Kael với kiếm và khiên, cùng các mesh mũ và áo choàng có sẵn.
- [Skeleton_Warrior_ArtPreview](../Monsters/Skeleton_Warrior_ArtPreview.prefab) · cao 1,95 m.
- [Goblin_Male_ArtPreview](../Monsters/Quaternius/Goblin_Male_ArtPreview.prefab) · cao 1,30 m.
- [KnightCharacter_ArtPreview](../Bosses/Quaternius/KnightCharacter_ArtPreview.prefab) · thân cao 3,25 m. Các prefab mũ, giáp vai và kiếm được gắn theo xương.

Đã lấy mẫu một clip trên rig của mỗi prefab thử và xác nhận chuyển động xương. Unity có cảnh báo nhập animation cho năm FBX Humanoid KayKit. Kiểm tra từng clip retarget, root motion, khoảng trống giữa trang bị và độ biến dạng trong Animation Preview trước khi dùng trong gameplay. Các mẫu Generic giữ clip trên rig tương ứng và cần công đoạn retarget riêng nếu lấy clip từ bộ khác.

## Quy trình tùy chỉnh trong Unity 6

1. **Tạo bản thiết kế.** Mở prefab thử trong Prefab Mode và tạo Prefab Variant, đặt trong `MainCharacter/`, `Humanoid/`, `Monsters/` hoặc `Bosses/`. Chọn giá trị thiết kế cho chiều cao trước khi chỉnh scale, dùng một đối tượng mốc 1 m để đo. Đặt scale đồng đều trên đối tượng gốc hiển thị của variant. Kiểm tra trục hướng mặt và vị trí bàn chân trên sàn.
2. **Thay giáp, áo choàng, tóc và mũ.** Trong hierarchy, tắt mesh cần thay và bật mesh thay thế nếu đã có. Mũ cứng hoặc phụ kiện gắn đầu có thể parent vào xương `head`. Giáp mềm, tóc dài và áo choàng cần skin weights nếu phải biến dạng với cơ thể. Giữ cùng armature, rest pose và tên xương. Mỗi lần thay bộ phận nên xem một tư thế cúi gối, giơ tay và xoay thân để tìm lỗi xuyên giáp.
3. **Thay vũ khí.** Gắn mesh tĩnh vào `handslot.r` hoặc `handslot.l` nếu model có slot. Dùng một transform con để chỉnh vị trí và góc cầm, giữ nguyên bone transform. Tắt vũ khí đi kèm khi dùng vũ khí mới. Kiểm tra hướng lưỡi kiếm hoặc nỏ ở cả tư thế nghỉ và ra đòn.
4. **Chỉnh màu và vật liệu.** Nhân bản material sang `Materials/` để tránh đổi màu toàn bộ prefab dùng chung. Với atlas, Base Color sẽ nhuộm toàn bộ vùng đang dùng material đó. Muốn chỉ đổi vải hoặc kim loại, sửa bản sao của atlas trong `Textures/` hoặc tách slot vật liệu. Với gói PBR, nhập normal map dưới loại **Normal map**, nối albedo vào **Base Map** và thiết lập bản đồ metallic/smoothness theo shader URP Lit.
5. **Ghép đồ mới trong Blender khi khác rig.** Nhập model và đồ cần ghép. Khớp đơn vị, trục và rest pose. Giữ đúng một armature của nhân vật đích, dùng Armature Modifier cùng nhóm đỉnh có tên xương đích. Chuyển weights từ phần thân gần nhất nếu phù hợp, sau đó chỉnh trong Weight Paint. Xuất FBX gồm mesh và armature cần dùng, tắt **Add Leaf Bones**, so sánh lại rig và tỷ lệ sau khi Unity nhập. [Blender FBX](https://docs.blender.org/manual/en/latest/addons/import_export/scene_fbx.html) · [Unity Model Import Settings](https://docs.unity.com/en-us/engine/6000.3/manual/assets-and-media/asset-types/models/importing/fbximporter-model)
6. **Đổi animation theo variant.** Với cơ thể hình người, kiểm tra **Rig → Humanoid → Configure**. Dùng **Generic** cho rig đặc thù hoặc clip đi kèm cần giữ xương phụ. Khi đã có Animator Controller nền, tạo **Animator Override Controller** để thay clip Idle, Walk, Attack hoặc Dodge cho từng variant trong khi giữ các state và tham số mà Player Controller sử dụng. Kiểm tra root motion và clip in-place trước khi gắn vào controller gameplay. [Unity Humanoid Avatar](https://docs.unity3d.com/6000.0/Documentation/Manual/ConfiguringtheAvatar.html) · [Unity Animator Override Controller](https://docs.unity3d.com/6000.0/Documentation/Manual/AnimatorOverrideController.html)
