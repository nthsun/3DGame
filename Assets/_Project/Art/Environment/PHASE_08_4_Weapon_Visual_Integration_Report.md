# PHASE 08.4 — Weapon & Combat Visual Integration

## Phạm vi

Hai scene được tích hợp là `AshenVillage_EnvironmentPreview` và `WhisperingForest`. Mỗi scene chỉ thêm một tham chiếu `rifleVisual` trên `PsArsenal` hiện có. Đối chiếu từng byte với backup sau khi bỏ đúng dòng đó cho kết quả khớp. Model, prefab Kael và enemy, vật liệu và texture gốc, rig, skeleton, Avatar, Animator Controller, clips, môi trường, lighting, skybox, volume, bố cục và scene ngoài phạm vi được giữ nguyên.

## Asset từ PS và quyết định chuyển đổi

- `Assets/Prefabs/Player.prefab` trong PS tham chiếu mesh subasset `Gun` trong `Assets/Models/Characters/Player.fbx`. Renderer nguồn là SkinnedMeshRenderer. FBX cũng có node và liên kết deformer của rig súng, còn hình học Gun là mesh riêng. Đã xuất lại 1.450 vertex, normals, UV và triangles thành mesh tĩnh, bỏ phụ thuộc FBX, bone weights, Animator và Player PS. Xác định lại trục dọc, điểm cầm và vị trí Muzzle trước khi lưu prefab.
- Tái sử dụng đúng ba texture PS `GunDiffuse.png`, `GunNormals.png` và `GunOcclusion.png`. Normal map dùng import type Normal Map, occlusion dùng linear. Material `RifleURP.mat` dùng URP/Lit. Material Built-in của PS và specular texture cũ không được dùng trong target.
- Prefab Stink, Frost, Lightning, Slime và Magic của PS mang tham chiếu tới scripts, shaders hoặc bố cục object của dự án nguồn. Các kiểu hiệu ứng đã được triển khai trên material `KaelCombatGlow` trong target. Prefab phép, animation và rig của PS không được nhập vào target.
- Trang chính thức của bộ Zombie Toys liệt kê Unity Companion License. Bản PS cục bộ có tài nguyên khóa học cũ. Cần lưu hồ sơ nguồn và điều khoản đúng gói đã sở hữu trước khi phát hành thương mại. [Zombie Toys – Unity Asset Store](https://assetstore.unity.com/packages/templates/tutorials/zombie-toys-chapter-1-20-certification-courseware-243482), [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license).

## Visual theo slot

| Điều khiển | Hình ảnh trong Game View |
|---|---|
| `1` | Ancient Sword kế thừa từ model Knight của Kael. Khi quay về slot 1, visual cũ được bật lại; slot này không tạo bản sao kiếm. |
| `2` | Rifle tĩnh gắn tại Right Weapon Socket, dùng lại đúng một instance. Kiếm ẩn khi mang Rifle. Trong nhịp kiếm hiện có như Heavy, kiếm xuất hiện theo hitbox cũ và Rifle tạm ẩn. Muzzle flash và tracer đi từ đầu súng tới điểm ray hiện tại. |
| `3` | Quả cầu vàng lục bay vòng cung với trail; khi va chạm có đám hạt và vòng vùng ảnh hưởng. |
| `4` | Dải băng xanh, đường viền hình nón, hạt lạnh và phản hồi trúng đòn. Giữ điều kiện gây slow cũ. |
| `5` | Tia sét tím có lõi sáng và đường gấp khúc từ tay đến điểm ray, cùng hạt va chạm khi trúng. |
| `6` | Quả cầu slime xanh, trail và splash khi va chạm. Damage over time vẫn chạy bốn nhịp như trước. |
| `G` | Hạt phép tại tâm, hai vòng tím lan ra. Chi phí 80% mana, hồi chiêu và phép thử sát thương một lần mỗi mục tiêu giữ nguyên. |

Hiệu ứng dùng pool tối đa 32 LineRenderer và một ParticleSystem tối đa 320 hạt cho Kael. Projectile visual bám đường bay rồi trả stroke vào pool. Hình ảnh xuất phát lệch về tay để nhìn rõ hơn từ sau lưng và hội tụ về điểm va chạm vật lý. Visual không có collider, không thực hiện truy vấn sát thương và được tắt khi component vô hiệu hóa. Rifle chỉ tạo khi cần, không có Animator hoặc collider riêng.

## File tạo hoặc sửa

- Tạo thư mục [PSRifle](../Combat/PSRifle/) với `RifleMesh.asset`, `RifleURP.mat`, `RifleVisual.prefab` và ba texture từ PS. Đây là prefab mới duy nhất.
- Thêm [PsCombatVisuals.cs](../../Scripts/PSGameplay/PsCombatVisuals.cs) và sửa [PsArsenal.cs](../../Scripts/PSGameplay/PsArsenal.cs) để quản lý visual trang bị và phát hiệu ứng đúng mốc của combat.
- [KaelAppearance.cs](../../Scripts/Character/KaelAppearance.cs) và [PlayerCombatController.cs](../../Scripts/Combat/PlayerCombatController.cs) chỉ thêm thuộc tính đọc visual kiếm mặc định và trạng thái nhịp kiếm. Không đổi combat state, hitbox, timing, damage, cooldown hoặc mana.
- Hai scene mục tiêu chỉ thêm dòng tham chiếu prefab. Backup nằm tại `Backups/Phase08_4_WeaponVisuals_20261215_150815/`.

## Kiểm thử

| Kiểm thử | AshenVillage Environment Preview | Whispering Forest |
|---|---|---|
| Play Mode có Game View, Unity 6000.6.11f1, URP 17.6, Metal | Đã xem ảnh trực tiếp từ renderer của Game View cho Ancient Sword, Rifle, Stink, Frost, Lightning, Slime, Magic và đổi về Sword. [Ảnh Game View](Evidence/Phase08_4/AshenVillage_EnvironmentPreview_GameView.jpg) | Đã xem ảnh trực tiếp từ renderer của Game View cho cùng trình tự. [Ảnh Game View](Evidence/Phase08_4/WhisperingForest_GameView.jpg) |
| Tích hợp visual | Input System mô phỏng phím 2 → 3 → 4 → 5 → 6 → 1 và G. Một Rifle ở đúng socket, kiếm và súng luôn loại trừ nhau. Kiểm tra URP material và vòng Magic. Line và particle tắt đúng hạn. | Cùng bài kiểm tra và đạt. HUD có hồi mana sau khi tiêu hao nên có thể hiển thị 20–21% ở thời điểm chụp. |
| Combat Play Mode tự động | Xác nhận Rifle, Frost, Lightning, Stink, Slime và Magic gây sát thương đúng; tường chặn Lightning và Magic; Goblin, Skeleton, Wolf phát một sự kiện Death, tắt hurtbox. Block giảm sát thương và Perfect Parry đỡ đòn đầu. | Cùng bài kiểm tra. |
| Import và compile | Unity biên dịch thành công; không có Missing Script trong scene. Mesh, material và renderer của Rifle được giải tham chiếu đúng. | Cùng kết quả. |

**Cách tạo bằng chứng.** Game View thật trong Unity nhận các phím mô phỏng, sau đó chụp khung đang render. Các đòn ngắn được gọi tại điểm `Release` để bắt đúng hình ảnh; Magic đi từ phím G qua combat. Một số khung dùng chậm hoặc tạm dừng thời gian trong bản sao kiểm thử. Đây là phép kiểm thử tự động có render, kèm kiểm tra trực quan ảnh thật. Lượt này chưa có phiên thao tác tay trực tiếp bằng chuột và bàn phím, kiểm thử webcam hoặc Windows build.

**Console.** Unity Editor trên bản sao tạm báo một `ArgumentOutOfRangeException` trong `UnityEditor.Search.SearchDatabase.IndexationOnStartup`, cũng xuất hiện ở log thử nghiệm trước phase này. Không thấy lỗi compile, lỗi shader hoặc lỗi gameplay từ các component visual mới. Các log và khung hình riêng nằm trong `/private/tmp/shadow-arena-phase08.ky1Zui/`: `phase084-gameview-Village.log`, `phase084-gameview-Forest-final.log`, `phase084-combat-regression.log` và `phase084-images/`.
