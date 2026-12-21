# SHADOW ARENA — PHASE 07 · Eldoria

## Phạm vi và kết quả audit

WhisperingForest là khu vực chơi được đầu tiên của Eldoria. AshenVillage tiếp tục làm hub, thêm cổng hai chiều vào rừng. HollowCatacombs, EmberFortress và ShadowRealm có thiết kế sơ bộ bên dưới.

Asset audit xác nhận MainMenu, AshenVillage, BossArena_FallenKnight và SampleScene đã có trong Build Settings. AshenVillage chính thức vẫn dùng môi trường blockout. Bản tích hợp mỹ thuật PHASE 06.4 chỉ được kiểm tra trên bản sao. Phase này thêm cổng vào scene production và giữ AshenVillage_EnvironmentPreview làm tài nguyên độc lập. Unity Editor **6000.6.11f1**, URP **17.6.0**. Tái sử dụng RPG Poly Pack - Lite, prefab Kael, KaelOrbitCamera, CombatHud, SceneNavigator, ba prefab enemy và cấu hình AI hiện có.

## Sơ đồ Eldoria

Trục dự kiến đi từ hub qua rừng, hầm mộ, pháo đài rồi tới ShadowRealm. Mỗi cửa nối có điểm đến ngoài vùng tương tác để người chơi có thể quay lại có chủ đích. Đấu trường Fallen Knight hiện hữu là một nhánh riêng từ hub. Kích thước của các khu chưa dựng là kích thước thiết kế cho bước blockout.

| Khu vực | Kích thước và bố cục | Kết nối, spawn và checkpoint | Encounter và đấu trường |
| --- | --- | --- | --- |
| **AshenVillage** · hub | Nền production hiện hữu 25 × 32 m. Bốn khu của preview dành cho đợt tích hợp riêng. | Kael đến ở marker cũ gần X/Z (0, −8). Cổng rừng ở (0, −11,6). Điểm nghỉ hub dự kiến ở trung tâm, bên cạnh đường vào các tuyến phụ. | Giữ hai mục tiêu tập và ba enemy. Lối vào đấu trường Fallen Knight giữ trong menu hiện hữu. |
| **WhisperingForest** · triển khai | Địa hình **96 × 110 m**. Đường uốn từ Briar Gate qua Wayfarer’s Ward, Howling Glade tới Broken Sepulchre. | Spawn và cổng về ở phía nam, khoảng Z = −41 và −46. Ward tại X/Z (−5, −20). Broken Sepulchre tại Z = 47 dành cho cửa hầm mộ. | Goblin tại (5, −1), Wolf tại (7, 12), Skeleton tại (−5,65, 37). Glade là sân đánh nhóm. Sân sepulchre dành chỗ cho miniboss về sau. |
| **HollowCatacombs** · thiết kế | Khoảng **66 × 88 m**. Tiền sảnh, hai nhánh mộ, hành lang vòng và hầm tế lễ 23 × 20 m. | Spawn ở tiền sảnh phía nam nối Broken Sepulchre. Checkpoint tại phòng bảo hộ giữa hai nhánh. Cửa đông bắc dẫn tới EmberFortress. | Skeleton giữ góc hành lang, nhóm phục kích ở giao cắt. Hầm tế lễ dành chỗ cho encounter lớn. |
| **EmberFortress** · thiết kế | Khoảng **108 × 86 m**. Cầu đá, cổng ngoài, tường thành vòng và sân 30 × 24 m. | Spawn ở chân cầu phía tây. Cổng nam về hầm mộ. Checkpoint tại phòng gác sau tường. Cổng trên đỉnh dẫn tới ShadowRealm. | Goblin trinh sát ngoài cổng, Skeleton ở sân trong. Sân cao dành cho boss và có lối né quanh rìa. |
| **ShadowRealm** · thiết kế | Khoảng **96 × 116 m**. Đảo nối bằng cầu, một đường vòng trước sân boss **36 × 32 m**. | Spawn tại mỏm nam nối EmberFortress. Checkpoint trên đảo chính. Cổng cuối vào sân boss. Cổng về pháo đài nằm tại mỏm đến. | Có thể tái sử dụng Wolf và Skeleton ở đợt mở màn. Boss cuối, phần thưởng và điều kiện thắng được thiết kế riêng. |

## Gameplay và môi trường

- **Đi lại hai chiều.** Từ spawn AshenVillage, đi về phía nam tới hai waystone màu xanh và nhấn E. Nhấn E ở Briar Gate để về lại làng. Cả hai cổng dùng action Player/Interact hiện có (E trên bàn phím, Y trên tay cầm Xbox) và SceneNavigator.
- **Trạng thái trong phiên.** Kael giữ chính xác HP qua cổng và vẫn dùng prefab, trang bị, camera và combat gốc. E tại Ward hồi HP và kích hoạt checkpoint. Sau khi chết trong rừng, E đưa Kael về Ward đã kích hoạt hoặc lối vào. Kẻ địch được khởi tạo lại khi scene tải. Checkpoint và dữ liệu chuyển cổng nằm trong RAM và được xóa khi về MainMenu.
- **Mỹ thuật.** Dùng prefab cây lá rộng, cây thông, đá, bụi, cỏ, hàng rào và nhà kho của RPG Poly Pack - Lite. Thêm địa hình thấp đa giác, material URP, fog, ánh sáng chiều xanh và đèn đánh dấu đường. Ward, waystone và kiến trúc Broken Sepulchre là blockout bằng hình khối. Cửa Broken Sepulchre đang đóng và có collider.
- **Navigation.** Bake từ MeshCollider nền Walkable và nguồn Not Walkable cho thân cây, đá lớn, công trình và ranh giới. Bụi cỏ nhỏ bỏ collider. Giữ Agent 0 với radius **0,50 m**, height **2,00 m**, step **0,75 m**, slope **45°**. Giữ NavMesh AshenVillage hiện có.

## File tạo và sửa

| Hành động | File |
| --- | --- |
| Tạo | [WhisperingForest.unity](../../Scenes/WhisperingForest.unity), [WhisperingForest_NavMesh.asset](../../Settings/Enemies/WhisperingForest_NavMesh.asset), [WhisperingForest_Art.asset](WhisperingForest/WhisperingForest_Art.asset) và metadata tương ứng. |
| Tạo | [WorldArea.cs](../../Scripts/SceneManagement/WorldArea.cs), [WorldTravelState.cs](../../Scripts/SceneManagement/WorldTravelState.cs) và metadata tương ứng. |
| Sửa | [AshenVillage.unity](../../Scenes/AshenVillage.unity) thêm một cổng và WorldArea gắn vào HUD. [EditorBuildSettings.asset](../../../../ProjectSettings/EditorBuildSettings.asset) thêm WhisperingForest vào cuối. |
| Sửa | [SceneNavigator.cs](../../Scripts/SceneManagement/SceneNavigator.cs) giữ trạng thái chuyển cổng trong phiên. [FoundationScenes.cs](../../Scripts/Settings/FoundationScenes.cs) khai báo đường dẫn rừng. |
| Tạo | Báo cáo, ảnh bằng chứng và [log nghiệm thu](../../../../Logs/Eldoria_Phase07_Validation.log). |

[Backup AshenVillage và Build Settings trước thay đổi](../../../../Backups/AshenVillage_Phase07_20261213_111752/SHA256SUMS.txt). Đối chiếu SHA-256 xác nhận MainMenu, BossArena, Kael/enemy prefabs, combat, input, môi trường preview và NavMesh AshenVillage giữ nguyên.

## Nghiệm thu Unity

| Hạng mục | Kết quả |
| --- | --- |
| Biên dịch và hồi quy | Unity biên dịch các script gameplay. **4/4 FoundationTests** Edit Mode đạt, gồm kiểm tra đường dẫn chưa đăng ký, thứ tự build và SampleScene. |
| Scene và Inspector | Mở được WhisperingForest. Kiểm tra serialized của WhisperingForest và AshenVillage, không phát hiện Missing Script hoặc Missing Reference. Mỗi scene có một Kael, camera, HUD, hệ thống cổng và NavMesh, cùng ba enemy. Kiểm tra shader/material đang dùng trong rừng. |
| Movement và camera | Kiểm tra đi, chạy, nhảy, né và xoay camera bằng Input System. Kael tiếp đất trên mesh, cửa sepulchre chặn CharacterController, camera tự thu vào trước vật cản. |
| NavMesh | **8/8 tuyến PathComplete**. Gồm lối vào → Ward → Glade → sân sepulchre, sân → cổng, ba tuyến đến vị trí spawn và một đường vòng cửa bị khóa. Tâm thân cây kiểm tra nằm ngoài NavMesh, cửa chặn tuyến thẳng. Bake dùng 184 nguồn, gồm một MeshCollider nền. |
| Enemy và combat | Goblin, Skeleton và Wolf spawn trên NavMesh, phát hiện, truy đuổi và tấn công. Đòn enemy gây sát thương Kael. Đòn thường trúng Goblin. Đòn nặng thật hạ Goblin ở tình huống kiểm thử 1 HP và hurtbox tắt. |
| Chuyển cảnh và checkpoint | Dùng Enter từ MainMenu, đi tới cổng rồi dùng E để vào rừng. E ngoài bán kính giữ scene hiện tại. HUD xác nhận giữ chính xác HP hai chiều, spawn về AshenVillage đúng vị trí cũ. Ward hồi máu và lượt chết thử hồi sinh đúng checkpoint với đầy HP. Hai mục tiêu tập và ba enemy cũ trong làng vẫn hiện diện. |
| Console | Không ghi nhận lỗi gameplay trên tuyến nghiệm thu. Unity Editor báo ArgumentOutOfRangeException trong Quick Search khi lập chỉ mục bản sao ở chế độ batch. Stack trace của Editor được phân loại riêng trong log. |

Các thao tác kiểm thử được phát bằng bàn phím và chuột ảo của Input System trong Unity Play Mode. Dấu mốc và tình huống combat được đặt trực tiếp trong bản sao kiểm thử để đo từng hành vi.

### Ảnh nghiệm thu

- [Briar Gate](WhisperingForest/Evidence/01_BriarGate_GameView.png)
- [Wayfarer’s Ward](WhisperingForest/Evidence/02_WayfarersWard_GameView.png)
- [Howling Glade](WhisperingForest/Evidence/03_HowlingGlade_GameView.png)
- [Broken Sepulchre](WhisperingForest/Evidence/04_BrokenSepulchre_GameView.png)
- [Toàn cảnh từ Scene View](WhisperingForest/Evidence/05_WhisperingForest_SceneView.png)

Bốn ảnh Game View render từ camera gameplay trong Play Mode, không kèm lớp HUD. HUD được kiểm thử riêng. Ảnh Scene View dùng camera Editor ở góc trực giao, tắt fog trong lúc chụp để đọc bố cục.

## Technical Debt và phần còn lại

- BossPresentation.animator có thể mất tham chiếu khi tải BossArena_FallenKnight. [Báo cáo điều tra](BOSSPRESENTATION_ANIMATOR_INVESTIGATION.md) ghi lỗi runtime và phạm vi xử lý. Phase này giữ nguyên script, prefab và scene Boss. Tiêu chí nghiệm thu tập trung vào MainMenu → AshenVillage ⇄ WhisperingForest.
- HollowCatacombs, EmberFortress và ShadowRealm mới có sơ đồ thiết kế. Các khu đó cần scene, cổng, cách bố trí enemy và encounter boss. Trạng thái liên khu hiện phục vụ phiên chơi, chưa lưu xuống đĩa.
- Mỹ thuật giữ mức playable blockout. Ảnh dùng để đánh giá đường mòn, hình dáng xa, khoảng trống chiến đấu và ánh sáng. Chưa đo hiệu năng hoặc build Windows.

Dừng sau PHASE 07.
