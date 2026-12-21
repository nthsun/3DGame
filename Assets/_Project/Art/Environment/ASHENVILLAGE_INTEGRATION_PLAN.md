# SHADOW ARENA — PHASE 06.3 · Phương án tích hợp AshenVillage

Ngày kiểm tra 12/12/2026 · Unity **6000.6.11f1** · **URP 17.6.0**.

**Phương án đề xuất là tích hợp lớp môi trường vào scene chính thức và giữ nguyên các instance gameplay của scene đó.** Nguồn hình học là RPG Poly Pack - Lite của Gigel3d, mã **148410**, trong `Assets/RPGPP_LT/`. Tọa độ và thay đổi bên dưới là phương án để duyệt. Lượt này chỉ đọc hai scene trên bản sao và tạo báo cáo.

## 1. Đối chiếu hai scene

| Hạng mục | [AshenVillage chính thức](../../Scenes/AshenVillage.unity) | [AshenVillage_EnvironmentPreview](../../Scenes/AshenVillage_EnvironmentPreview.unity) |
| --- | --- | --- |
| GameObject | 17 root, 527 GameObject, 33 MeshRenderer. Số đếm gồm cả con trong prefab instance. | 9 root, 1.035 GameObject, 410 MeshRenderer. Môi trường dùng 50 prefab RPG Poly Pack - Lite, 398 instance. |
| Player và spawn | Một `Kael_Player` và marker `Spawn Points/Player Spawn`. Cả hai ở `(0, 0.08, -8)`. Marker và instance là hai Transform riêng. | Một instance của cùng `Kael_Player.prefab` ở `(0, 0.06, -24)`, không có marker spawn riêng. |
| Enemy và spawn | `Village Enemy Encounters` chứa Goblin Scout, Skeleton Warrior và Shadow Wolf. Vị trí đặt instance là điểm xuất phát, không thấy marker spawn riêng cho từng quái. | `04 Combat Area/Existing combat encounters` chứa cùng ba loại prefab, đặt xuất phát trong sân. |
| Sân tập | `Combat Practice` có `CombatTraining`, `Practice Target A`, `Practice Target B` và `Combat HUD`. | Không có sân tập. |
| Camera | `Presentation/Main Camera`, tag `MainCamera`, FOV 49, nền Solid Color, post-processing tắt. `KaelOrbitCamera` theo `Camera Focus` và dùng `KaelInput`. | `Main Camera` là root. Cùng FOV, orbit 4,2 m và thông số điều khiển. Camera hiển thị Skybox và bật post-processing. |
| Ánh sáng và fog | Một directional light, ambient Flat, fog tắt, dùng Default-Skybox. | 13 Light, gồm nắng chiều, ánh bù lạnh và các đèn cục bộ. Ambient Trilight, `Horizon at dusk`, fog Exponential Squared mật độ 0,0128, Volume `Ashen dusk grade`. |
| NavMesh | Một `EnemyNavigationSurface` trên `Village Enemy Encounters`, tham chiếu `Settings/Enemies/AshenVillage_NavMesh.asset`. | Một `EnemyNavigationSurface` trên `Preview_EnvironmentSupport`, tham chiếu sub-asset `Preview walkable geometry` trong prefab hỗ trợ. |
| Môi trường và collider | `Village Layout` có 6 khối nền, đường, trụ cổng và footprint nhà. Scene có thêm 10 root mẫu art riêng. | `00 Terrain and backdrop` đến `04 Combat Area` tạo nền, cổng, khu trung tâm, khu bỏ hoang và sân chiến đấu. Môi trường có 77 BoxCollider và 13 CapsuleCollider thân cây. |
| UI và quản lý | `Scene Navigation` có `FoundationNavigation` và `UIDocument`. HUD dưới `Combat Practice` có `CombatHud` và `UIDocument`. Scene dùng `GameBootstrap.SceneNavigator` qua mã runtime. | Không có HUD tập luyện, menu đi tiếp hoặc manager riêng trong hierarchy. |
| Thiết lập scene | Trong danh sách build. Nút tiếp tục dẫn tới `BossArena_FallenKnight.unity`; có nút về MainMenu. `acceptCancelShortcut = false`. | Mở trực tiếp trong Editor để chơi thử. Không nằm trong danh sách build và không có scene transition. |

Unity mở được hai scene trên bản sao. Kiểm tra serialized reference cho kết quả **0 Missing Script và 0 tham chiếu hỏng** trên cả hai. `NavMeshSettings.m_NavMeshData` của hai scene đều trống vì hệ thống hiện tại đăng ký NavMesh thông qua `EnemyNavigationSurface` lúc runtime.

## 2. Đối tượng cần giữ và các tham chiếu cần khóa

| Phải giữ trong scene chính thức | Tham chiếu hoặc cấu hình phải bảo toàn |
| --- | --- |
| Instance `Kael_Player` hiện có và `Spawn Points/Player Spawn` | Giữ prefab, Animator, CharacterController, KaelMotor, KaelInput, PlayerCombatController, SwordHitbox và các prefab override đang dùng. Nếu đổi vị trí xuất hiện, cập nhật cả marker và vị trí của instance này. |
| `Presentation/Main Camera` | Giữ instance, tag MainCamera, AudioListener, `KaelOrbitCamera.followTarget → Kael_Player/Camera Focus`, `input → KaelInput` và `KaelMotor.orbitCamera → camera chính thức`. Giữ FOV, khoảng cách, độ nhạy và giới hạn xoay. Chỉ chuyển Skybox và bật post-processing trên camera này khi áp dụng ánh sáng preview. |
| `Combat Practice`, `Practice Target A`, `Practice Target B`, hai `Target Surface` | `CombatTraining.player → PlayerCombatController`; mảng `targets[0/1]` trỏ đúng hai đối tượng A/B. Giữ thứ tự mảng, health, hurtbox, material feedback, nút T/R và bán kính T **3,25 m**. Di chuyển theo root của cụm nếu cần. |
| `Combat Practice/Combat HUD` | `CombatHud.player` trỏ vào cùng PlayerCombatController. Giữ `FoundationPanel.asset`, sorting order 5 và hướng dẫn tập hiện có. |
| `Village Enemy Encounters` và ba instance con hiện tại | Giữ `EnemyController.profile`, định nghĩa đòn, NavMeshAgent, hurtbox, Animator và override instance. `EnemyDetection.target` của từng quái vẫn trỏ đến `Kael_Player/Damageable`. Giữ một `EnemyNavigationSurface` gắn với asset bake chính thức. |
| `Scene Navigation` và luồng package hiện có | Giữ `FoundationNavigation`, `UIDocument`, `FoundationPanel.asset` (sorting order 0), đích đấu boss, nút về MainMenu, `acceptCancelShortcut = false`, Input System và `GameBootstrap.SceneNavigator`. Giữ đường dẫn, GUID và mục Build Settings của scene chính thức. |

### Tọa độ đề xuất để duyệt

Tọa độ là **(X, Y, Z)** theo world space, đơn vị mét. Giữ yaw hiện tại cho các enemy ở bước đầu để giảm thay đổi spawn configuration; đánh giá lại góc quay bằng Play Mode sau khi đổi không gian.

| Đối tượng | Chính thức hiện tại | Bố trí đề xuất |
| --- | --- | --- |
| `Player Spawn` và `Kael_Player` | `(0, 0.08, -8)`, yaw 0° | `(0, 0.06, -24)`, yaw 0°, tại cổng preview. |
| Root `Combat Practice` | `(3.10, 0.08, -7.35)` | `(8.45, 0.04, -24.05)`, sân tập phía đông lối vào. Giữ offset con. |
| `Practice Target A` / `B` | `(2.55, 0.08, -4.70)` / `(3.65, 0.08, -4.70)` | `(7.90, 0.04, -21.40)` / `(9.00, 0.04, -21.40)`. Giữ khoảng cách 1,10 m. Điểm đứng thử `(8.45, 0.04, -22.50)` cách mỗi mục tiêu khoảng 1,23 m. |
| `Goblin_Scout` | `(-1.45, 0.08, 7.40)`, yaw 210° | `(-3.00, 0.04, 21.00)`, mốc vị trí từ preview. |
| `Skeleton_Warrior` | `(-4.60, 0.08, 11.40)`, yaw 180° | `(2.65, 0.04, 22.40)`, mốc vị trí từ preview. |
| `Shadow_Wolf` | `(4.00, 0.08, 11.30)`, yaw 180° | `(6.04, 0.04, 25.80)`, mốc vị trí từ preview. |

Vị trí địch cần được chiếu lại vào **NavMesh bake cuối** trước khi chốt. Sân tập dự kiến đặt ngoài lối chính và ngoài vùng truy đuổi từ Combat Yard theo bố trí trên. Việc đổi vị trí chỉ tác động các instance trong scene, các cấu hình spawn và profile dùng chung giữ nguyên.

## 3. Môi trường cần thêm và phần cũ có thể thay thế

| Nguồn từ preview | Tích hợp đề xuất |
| --- | --- |
| `00 Terrain and backdrop` | Thêm nền đi được, địa hình nhìn thấy, ranh giới, đồi, núi và hàng cây hậu cảnh. Dùng nền BoxCollider mới làm nguồn walkable. |
| `01 Village Entrance` | Thêm cổng, đường đất, hàng rào, cây và các đèn chậu. Giữ khe cổng thông cho Kael và camera theo sau. |
| `02 Village Center` | Thêm cụm nhà, giếng, xe, mái quầy, thùng và đường dẫn. Giữ giếng và xe ngoài luồng đi thẳng giữa cổng và Combat Yard. |
| `03 Abandoned District` | Thêm nhánh đi phía tây, các căn nhà thưa, mái che nghiêng, xe đổ, đá, cây và hàng rào hư. Đảm bảo lối quay về trung tâm và lối sang sân chiến đấu. |
| `04 Combat Area` | Dùng hình học, Collider, đèn chậu và khoảng sân khoảng **18 × 16 m**. Bỏ qua nhánh `Existing combat encounters` khi chuyển môi trường, vì scene chính thức đã có ba instance gameplay. |
| `05 Dusk lighting` và tài nguyên hỗ trợ | Áp thông số nắng chiều lên `Presentation/Directional Light` hiện có để giữ đèn chính, thêm `Cool cloud bounce` và tái sử dụng đèn cục bộ đi cùng geometry. Tạo một Volume cho scene chính thức trỏ profile `Ashen dusk grade`, áp RenderSettings cho Skybox, ambient và fog. Giữ tham chiếu các sub-asset material/profile đã dùng trong [Preview_EnvironmentSupport.prefab](AshenVillagePreview/Preview_EnvironmentSupport.prefab), bỏ qua component đăng ký NavMesh preview. |

Giữ root `Village Layout` làm mốc hierarchy production. Sáu child cũ **Ground**, **Village Road**, **Gate Left**, **Gate Right**, **West Building Footprint** và **East Building Footprint** có thể chuyển vào một nhánh lưu trữ tắt trong lần tích hợp được duyệt. Xác minh Collider cũ đã tắt cùng geometry để tránh nền chồng và tường vô hình.

Mười instance mẫu art tại root cần được xem như một nhóm riêng khi rà va chạm/thị giác: `Helmet1`, `KnightCharacter`, `KnightCharacter_ArtPreview`, `Skeleton_Mage`, `crossbow_2handed`, `staff`, `Goblin_Female`, `Goblin_Male`, `Rogue` và `Bat`. Giữ asset nguồn của cả mười. Sau khi duyệt, có thể chuyển các instance thử nghiệm gây lẫn với quái gameplay vào một nhóm art tắt, hoặc giữ lại từng mục nếu được chọn làm đạo cụ. Hai mục tiêu tập và ba instance dưới `Village Enemy Encounters` nằm ngoài nhóm art thử nghiệm này.

## 4. Collider, NavMesh và bằng chứng hiện có

- **Preview đã chạy Play Mode ở PHASE 06.2.** Kael đi qua cổng, chạy tới trung tâm, nhảy và tiếp đất. CharacterController bị chặn bởi nhà, hàng rào, giếng và xe kéo. Camera vẫn xoay và giữ được khoảng 4,2 m tại điểm kiểm tra trung tâm. Ba quái phát hiện và truy đuổi Kael, và một đòn AI thực sự gây sát thương. [Log Play Mode preview](/tmp/shadow-arena-preview.82kx4X/preview-play.log)
- **Kiểm tra lại đường trên hai NavMesh đã bake.** Scene chính thức có đường hoàn chỉnh từ spawn đến cả ba quái. Preview trả `PathComplete` cho cổng → trung tâm **28,02 m**, trung tâm → khu bỏ hoang **23,74 m**, trung tâm → sân chiến đấu **20,02 m**, khu bỏ hoang → sân chiến đấu **21,73 m**. Ba đường ngang sân tại Z = 16, 21, 26 đều dài **18,00 m**, với hai điểm góc mỗi đường. Đây là phép thử các tuyến đã lấy mẫu, chưa phải xác nhận mọi bề mặt đi được sau tích hợp.
- **Sân tập đề xuất.** Trên preview, root sân tập, hai mục tiêu và điểm đứng đề xuất đều lên được NavMesh và không lọt vào solid collider khi dò bằng capsule xấp xỉ CharacterController và bỏ qua trigger. Từ cổng đến điểm đứng có đường hoàn chỉnh dài **8,58 m**. Cần kiểm tra lại sau khi đưa các mục tiêu và Collider thực tế vào scene tích hợp.
- **Baker cần thích ứng với layout mới trước khi tích hợp.** [AshenVillageNavigationBaker.cs](../../Editor/AshenVillageNavigationBaker.cs) hiện lấy BoxCollider dưới root `Village Layout` và chỉ coi đối tượng tên `Ground` hoặc `Village Road` là walkable. Preview dùng `Walkable ground` và CapsuleCollider thân cây. Nếu chạy nguyên baker cũ trên layout mới, có thể loại cả nền mới khỏi mặt đi được hoặc bỏ qua thân cây. Sau khi phê duyệt, cập nhật phạm vi lấy nguồn, dùng nền chính làm Walkable và nhà/hàng rào/giếng/xe/thân cây làm vật cản. Các Collider đã tắt, các trigger, Collider của Kael, quái và mục tiêu tập phải ở ngoài nguồn bake.
- **Bake production riêng.** Giữ một đăng ký từ `Village Enemy Encounters`. Thử bản bake ứng viên trên bản sao trước khi cập nhật dữ liệu của [AshenVillage_NavMesh.asset](../../Settings/Enemies/AshenVillage_NavMesh.asset) với GUID hiện có. Dữ liệu preview là một sub-asset khác, dùng để đối chiếu. Giữ layer và agent type hiện có, kiểm tra NavMesh có tuyến qua các điểm giao rồi mới cập nhật chính thức.
- **Va chạm.** Tái dùng các BoxCollider cho nhà, tường/rào, giếng, xe và đá lớn, cùng CapsuleCollider thân cây gần tuyến chơi. Nền vật lý thống nhất, hình học đường đất/phủ đá và props nhỏ dùng để nhìn. Kiểm tra mép chân tường, chân giếng, hông xe, cổng và đường vòng phía tây bằng CharacterController và camera. Sân chiến đấu giữ dải trống cho lùi/né và camera vòng, thay đổi đồ trang trí nếu làm hẹp các tuyến ngang đã đo.

[Bảng kiểm tra Unity và tọa độ](/tmp/shadow-arena-integration-plan.72lNUk/ashenvillage-comparison.tsv) · [Log Unity đọc hai scene](/tmp/shadow-arena-integration-plan.72lNUk/integration-readonly.log)

## 5. Rủi ro và trình tự tích hợp sau khi duyệt

| Rủi ro | Cách kiểm soát |
| --- | --- |
| Hai Player hoặc camera cùng tag; HUD/camera lấy nhầm Player | Chỉ đưa hierarchy hình học có tên trong mục 3 vào scene chính thức. Đếm một `Kael_Player`, một camera tag MainCamera và một AudioListener đang hoạt động. Kiểm tra liên kết Inspector theo mục 2. |
| Quái gấp đôi, target trỏ sang Kael preview hoặc hai lớp NavMesh đồng thời | Tách nhánh địch preview khỏi `04 Combat Area` khi đưa hình học vào. Giữ chính xác ba quái production. Kiểm tra một `EnemyNavigationSurface`, ba `EnemyDetection.target` và agent ở trên NavMesh production. |
| Lỗi do HUD, mục tiêu tập hoặc menu bị ghi đè | Giữ `Combat Practice`, `Combat HUD` và `Scene Navigation`. Kiểm tra hai mục tiêu còn nằm đúng mảng, các `UIDocument` giữ Panel Settings, nút chuyển scene dùng đường dẫn cũ. |
| Đèn chính bị nhân đôi, hiệu ứng phụ thuộc support prefab hoặc fog không theo hierarchy | Áp RenderSettings trực tiếp lên scene chính thức khi thực hiện. Tái dùng đèn chính, thêm đúng fill và đèn props. So trước/sau bằng Game View, bảo toàn liên kết các sub-asset đã dùng. |
| Chuyển GameObject làm mất prefab connection hoặc reference fileID | Chuyển theo các root đã định danh trong bản sao kiểm thử. Đối chiếu prefab source và dependency, đối chiếu YAML đã serialize theo cấu hình hiện hữu, giữ object gameplay thay vì tạo lại. So GUID/fileID và serialized reference trước khi chấp nhận. |

Trình tự đề xuất: lưu mốc của scene chính thức và asset NavMesh → lập bản tích hợp thử cô lập → chuyển môi trường và ánh sáng có chọn lọc → đặt lại các instance gameplay đã được duyệt → bake lại và kiểm tra → chỉ cập nhật scene chính thức tại cùng đường dẫn/GUID khi các tiêu chí dưới đây đạt. Nếu có lỗi, quay về bản scene và NavMesh đã lưu để giữ nguyên luồng MainMenu.

## 6. Tiêu chí kiểm tra sau tích hợp

1. **Mở và tham chiếu.** Unity compile thành công. Mở scene chính thức, không có Missing Script hoặc Missing Reference. Đếm 1 Player, 1 camera chính/AudioListener, 2 mục tiêu tập, 3 địch, 1 bộ HUD, 1 menu điều hướng và 1 surface NavMesh. So các override của Kael, camera, UI và quái với mốc trước tích hợp.
2. **Điều khiển và va chạm.** Thử WASD, Shift, Space, Left Alt và chuột từ cổng qua trung tâm, khu bỏ hoang và sân. Kiểm tra respawn ban đầu, độ dốc/mép nền, vật cản vô hình, góc camera cạnh nhà và qua cổng. Thử toàn bộ tuyến chơi chính và nhánh thực sự sử dụng, không dựa riêng vào các điểm đo ở mục 4.
3. **NavMesh và AI.** So lại các cặp tuyến ở mục 4 trên asset production, kiểm tra tất cả actor đặt đúng surface và không đứt lối ở cổng/nhánh phía tây. Thử cả ba quái tiếp cận, tránh vật cản, quay về, giữ khoảng cách và đánh trong sân. Kiểm tra sân tập ở ngoài phạm vi aggro.
4. **Hồi quy sân tập và combat.** Kiểm combo ba đòn, Heavy, Block, Perfect Parry và Dodge. Phím T đánh từ đúng mục tiêu gần nhất; phím R khôi phục đúng Kael và hai mục tiêu. HUD cập nhật HP và phản hồi. Xác minh đòn bị chặn khi có nhà hoặc hàng rào chắn.
5. **Hồi quy scene.** Chạy MainMenu → AshenVillage → BossArena_FallenKnight → MainMenu. Kiểm tra nút điều hướng, phím Esc xử lý con trỏ trong làng, tải scene bất đồng bộ và không nhân bản bootstrap. Tiếp tục kiểm tra SampleScene và danh sách build như cũ.
6. **Hình ảnh và chi phí.** So các góc camera ở cổng, giếng, khu bỏ hoang và sân. Kiểm tra sương xa, độ rõ của Kael/địch và vật cản ở điều kiện sáng tối. Xem draw call và chi phí bóng trên cấu hình PC đại diện vì pack chưa có LOD mesh.

**Trạng thái: chỉ lập kế hoạch.** Chờ phê duyệt trước khi chỉnh sửa AshenVillage chính thức hoặc bake lại asset NavMesh production.
