# SHADOW ARENA — PHASE 06.4 · AshenVillage Production Integration

**Kết quả nghiệm thu: DỪNG, chưa đạt điều kiện đưa vào production.** Bốn khu môi trường từ RPG Poly Pack - Lite (Gigel3d, mã 148410) đã được tích hợp và kiểm tra trên bản sao bằng Unity **6000.6.11f1**, URP **17.6.0**. [AshenVillage chính thức](../../Scenes/AshenVillage.unity), NavMesh chính thức và công cụ bake vẫn khớp bản sao lưu. Các kết quả và ảnh dưới đây thuộc bản sao tích hợp.

## Phạm vi tích hợp

| Hành động | Đối tượng |
| --- | --- |
| Giữ instance production | `Kael_Player`, `Spawn Points/Player Spawn`, `Presentation/Main Camera`, `Combat Practice`, `Practice Target A/B`, `Combat HUD`, `Village Enemy Encounters` với ba enemy và `Scene Navigation`. |
| Thêm dưới `Village Layout` | `00 Terrain and backdrop`, `01 Village Entrance`, `02 Village Center`, `03 Abandoned District` và hình học, Collider, đèn cục bộ của `04 Combat Area`. |
| Ánh sáng | Tái dùng Directional Light production làm nguồn nắng chiều. Thêm ánh bù lạnh, fog, skybox và Volume `Village Dusk Grade`. Bật skybox và post-processing trên instance camera production. Thông số orbit, FOV và các tham chiếu điều khiển vẫn như ban đầu. |
| Thay thế phần hình khối cũ | `Ground`, `Village Road`, `Gate Left/Right`, `West Building Footprint`, `East Building Footprint` được gom vào `Legacy Blockout` ở trạng thái tắt. Mười instance art thử nghiệm được giữ trong `Legacy Art References` ở trạng thái tắt. |
| Thành phần dùng chung | Material và Volume Profile tham chiếu lại sub-asset của `Preview_EnvironmentSupport.prefab`. Production giữ một `EnemyNavigationSurface` và asset NavMesh riêng. |

Kael và marker spawn cùng đặt tại **(0, 0,06, −24)**. Cụm tập nằm bên phải lối vào tại **(8,45, 0,04, −24,05)**, giữ nguyên khoảng cách và thứ tự hai mục tiêu. Tọa độ Goblin Scout **(−3, 0,037, 21)**, Skeleton Warrior **(2,65, 0,037, 22,4)** và Shadow Wolf **(6,04, 0,037, 25,8)** đã được chiếu lên NavMesh sau khi bake. Giữ yaw production **210° / 180° / 180°** và profile, hitbox, Animator, tầm phát hiện hiện có.

## NavMesh production

Trên bản sao, đã cập nhật bản sao của [AshenVillageNavigationBaker.cs](../../Editor/AshenVillageNavigationBaker.cs) và bake lại bản sao của [AshenVillage_NavMesh.asset](../../Settings/Enemies/AshenVillage_NavMesh.asset) tại GUID cũ. Baker chỉ đọc Collider đang hoạt động dưới `Village Layout`, bỏ qua trigger. Bề mặt dành cho di chuyển `Ground`, `Village Road`, `Walkable ground` được xếp **Walkable** khi đang hoạt động. Lần bake này sử dụng sàn mới `Walkable ground`; các bề mặt hình khối cũ đã tắt. Nhà, rào, giếng, xe, vật cản lớn và **13 CapsuleCollider thân cây** được xếp **Not Walkable**. Tổng cộng **1 nguồn Walkable và 89 nguồn cản**. Các vật cản đều tĩnh, nên bake trực tiếp phù hợp với bố cục này.

| Cấu hình | Giá trị |
| --- | --- |
| Agent type | ID 0 · Humanoid |
| Bán kính bake / chiều cao bake | 0,50 m / 2,00 m |
| Step height / max slope | **0,75 m / 45°**, giá trị hiệu dụng mà baker cũ và mới lấy qua `NavMesh.GetSettingsByID(0)`. Trường `agentClimb` trong khối NavMeshSettings của scene ghi 0,40 m, nhưng scene dùng NavMeshData đăng ký bởi component và baker dùng cấu hình agent trong Project Settings. |
| NavMeshAgent Goblin / Skeleton / Wolf | Bán kính lần lượt 0,32 / 0,39 / 0,37 m. Chiều cao 1,27 / 1,88 / 0,94 m. Giữ nguyên prefab và Project Settings. |

### Kết quả các tuyến

| Tuyến kiểm tra | Độ dài | Điểm góc | Kết quả |
| --- | ---: | ---: | --- |
| Cổng → trung tâm | 28,02 m | 2 | `PathComplete` |
| Trung tâm → khu bỏ hoang | 23,74 m | 4 | `PathComplete` |
| Khu bỏ hoang → sân chiến đấu | 21,73 m | 4 | `PathComplete` |
| Trung tâm → sân chiến đấu | 20,02 m | 2 | `PathComplete` |
| Cổng → khu tập | 8,58 m | 2 | `PathComplete` |
| Qua sân tại Z = 16 | 18,00 m | 2 | `PathComplete` |
| Qua sân tại Z = 21 | 18,00 m | 2 | `PathComplete` |
| Qua sân tại Z = 26 | 18,00 m | 2 | `PathComplete` |
| Sân → spawn Shadow Wolf | 4,24 m | 2 | `PathComplete` |
| Sân → spawn Skeleton Warrior | 6,30 m | 2 | `PathComplete` |
| Sân → spawn Goblin Scout | 3,10 m | 2 | `PathComplete` |
| Vòng qua hàng rào sân | 28,30 m | 9 | `PathComplete` |

Ray trên NavMesh bị chặn khi đi xuyên hàng rào sân. Điểm ở tâm thân cây kiểm tra không nằm trên NavMesh. Goblin dùng EnemyMovement và NavMeshAgent hiện có để đi hết tuyến vòng 28,30 m. Agent đến đích và không cắt qua Collider đặc trong lượt kiểm tra.

## Gameplay regression và kiểm tra hình ảnh

| Hạng mục | Kết quả |
| --- | --- |
| Scene và Inspector | Scene mở và compile thành công. Không phát hiện Missing Script hoặc Missing Reference. Có đúng một Kael, camera, AudioListener, surface NavMesh, HUD, cụm tập, menu điều hướng và Volume; hai mục tiêu tập, ba enemy. |
| Kael | Spawn đứng trên nền. Input System chạy WASD, Shift, Space và Left Alt. Camera xoay qua chuột, thu vào trước hàng rào cao và giữ khoảng cách ở trung tâm/sân. CharacterController bị chặn tại nhà, hàng rào, giếng và xe. |
| Enemies | Goblin, Skeleton và Wolf đều đứng trên NavMesh, phát hiện, truy đuổi và vào Attack. Đòn AI gây sát thương thật. Kiểm tra capsule của các agent đang hoạt động không chồng với Collider môi trường tại thời điểm đo. |
| Combat và Training | Light và Heavy bằng chuột gây sát thương thật lên mục tiêu. Tạo tình huống 1 HP để xác nhận nhát kiếm thật kích hoạt Death trên mục tiêu tập và enemy; hurtbox enemy tắt sau khi chết. Phím T xác nhận Hit, Block giảm sát thương, Perfect Parry và Dodge i-frame không mất HP. Phím R phục hồi mục tiêu tập, HUD hiển thị đúng HP sau từng tình huống. |
| Chuyển scene | Kiểm tra MainMenu → AshenVillage → BossArena_FallenKnight → MainMenu qua Input System. Bản tích hợp giữ đích điều hướng, cấu hình nút và tham chiếu bootstrap. Khi đấu trường Boss tải xong, Console báo lỗi Animator. |
| Game View | Xem bốn góc từ camera Kael trong Play Mode. Mặt đường, cổng, giếng và đường viền sân đọc được dưới ánh chiều tối. Fog tách hậu cảnh mà vẫn thấy quái; không thấy vật thể môi trường bay hoặc xuyên bất thường ở các góc kiểm tra. Ảnh render trực tiếp từ camera gameplay, kiểm tra HUD được thực hiện riêng trong Play Mode. |

- [Village Entrance](AshenVillageProductionEvidence/01_ENTRANCE_GAMEPLAY.png)
- [Village Center](AshenVillageProductionEvidence/02_VILLAGE_CENTER_GAMEPLAY.png)
- [Abandoned District](AshenVillageProductionEvidence/03_ABANDONED_DISTRICT_GAMEPLAY.png)
- [Combat Yard](AshenVillageProductionEvidence/04_COMBAT_YARD_GAMEPLAY.png)

## Lỗi còn tồn tại và giới hạn

Lượt đầu với metadata ở thời điểm sao lưu chạy hết các kiểm tra. Trong lúc kiểm thử, ba file metadata import của `CHARACTER_PREVIEW.png`, `shield_badge.fbx` và `KnightCharacter.fbx` thay đổi ở dự án chính. File `KnightCharacter.fbx.meta` đổi `avatarSetup` từ 1 sang 0. Khi đưa cả ba file hiện tại vào bản sao và chạy lại, Unity báo `UnassignedReferenceException` vì `BossPresentation.animator` không được gán khi mở đấu trường. Stack trace trỏ đến `BossPresentation.SetSpeed` dòng 26 và `FallenKnight.Update` dòng 142. Đây là lỗi chặn nghiệm thu theo điều kiện dừng. Để xác định nguyên nhân, cần kiểm tra cấu hình import, Animator và liên kết prefab Boss trong một lượt riêng được duyệt. Ba file metadata, prefab Boss và scene đấu trường đều được giữ nguyên trong dự án chính. Ánh sáng và camera được kiểm tra ở bốn góc và trên các tuyến đã chạy. Chưa đo hiệu năng hoặc kiểm thử bản build Windows.

## Sao lưu và đối chiếu

[Bản sao lưu và SHA-256](../../../../Backups/AshenVillage_Phase06.4_20261212_234834/BACKUP_MANIFEST.json) · [Ảnh chụp cấu hình và tham chiếu cũ](../../../../Backups/AshenVillage_Phase06.4_20261212_234834/INSPECTOR_AND_NAV_BASELINE.tsv) · [Checksum cấu hình agent](../../../../Backups/AshenVillage_Phase06.4_20261212_234834/NAVMESH_SETTINGS_SHA256.txt).

Backup lưu scene, NavMeshData, baker cũ và các file `.meta` tương ứng. Từng file khớp checksum gốc và backup được giữ nguyên. **109/109 ID serialized của scene cũ** còn trong scene sau tích hợp. Tệp `.meta` scene và NavMesh giữ nguyên, nên liên kết build scene và tham chiếu từ `Village Enemy Encounters` vẫn trỏ vào cùng asset. Ba tệp ứng viên trên bản sao gồm AshenVillage.unity, AshenVillage_NavMesh.asset và AshenVillageNavigationBaker.cs. Ba tệp production tương ứng vẫn có checksum gốc. MainMenu, BossArena_FallenKnight, preview, prefab nhân vật/quái, script combat và Project Settings cũng khớp mốc trước khi làm.

[Trích log tích hợp, bake và Play Mode](../../../../Logs/AshenVillage_Phase06.4_Validation.log).

Dừng sau PHASE 06.4.
