# SHADOW ARENA · PHASE 07 · Hai màn chơi và combat của Kael

## Hai màn

| Scene | Nhiệm vụ | Bố cục và encounter |
| --- | --- | --- |
| [AshenVillage_EnvironmentPreview](../../Scenes/AshenVillage_EnvironmentPreview.unity) | **The Fallen Village**, 7 mục tiêu | Cinder Gate → Village Center → Abandoned District → Combat Yard. Scout thưa dọc cổng/quảng trường, Skeleton + Wolf ở khu bỏ hoang, nhóm ba loại ở sân cuối. Waygate mở sau khi dọn sân và tương tác. |
| [WhisperingForest](../../Scenes/WhisperingForest.unity) | **Whispers of the Cursed Forest**, 10 mục tiêu | Briar Gate → Ancient Trail → Cursed Grove/Howling Glade → Ruined Shrine → Forest Arena ở Broken Sepulchre. Có địch nhẹ, phục kích, nhóm phối hợp và trận cuối. Lối tạt sang shrine có cụm đá đánh dấu riêng. Watcher’s Hollow là nhánh khám phá tùy chọn có bia dẫn tích truyện. |

Giữ bố cục và collider đã có của làng và rừng. Tái sử dụng prefab miễn phí RPG Poly Pack - Lite. Thêm marker ánh cam/xanh, đá và chi tiết shrine. Đá trang trí nhỏ không tạo vật cản hoặc đường NavMesh giả. Mỗi cảnh giữ một Kael, camera, AudioListener, NavMesh và UIDocument. Unity chạy chung một SceneNavigator. Camera làng preview giữ orbit, fog và đèn dusk; tắt xử lý hậu kỳ của camera preview để tránh Game View bị phủ màu trên cấu hình kiểm thử. Camera cả hai màn xuất SDR. Môi trường vẫn dùng phong cách stylized, kiến trúc và đạo cụ hiện có ở mức prototype chơi được.

## Cách chơi và trạng thái

Mở trực tiếp một trong hai scene và bấm Play. WASD, Shift, Space, chuột và Left Alt giữ như cũ. LMB combo, RMB Heavy, Left Ctrl đỡ/Perfect Parry. **F** tương tác và hồi sinh (**X** trên tay cầm Xbox), E là Shadow Step trong hai scene này. HUD hiển thị mục tiêu hiện hành, khoảng cách/hướng, số địch sống, HP của địch gần nhất, HP Kael, cooldown, charge và kết quả thắng/thua.

- Tương tác với Ward để hồi 100 HP và đặt điểm hồi sinh. Sau khi chết, F đưa Kael tới Ward đã đặt hoặc spawn đầu màn. Scene giữ nguyên, quái đã chết và mục tiêu đã đạt vẫn được giữ lại. Khi rời scene rồi quay lại, mục tiêu đã hoàn thành vẫn lưu trong phiên. Nhóm hiện hành chưa dọn xong có thể được nạp lại từ đầu.
- Cổng làng sang rừng chỉ hoạt động khi nhiệm vụ làng hoàn tất. Sau màn rừng, cổng cuối đưa Kael về bản làng nhiệm vụ. Briar Gate vẫn có lối về AshenVillage production để giữ tuyến cũ. HP đi qua cổng được giữ. MainMenu xóa dữ liệu nhiệm vụ trong phiên. Tiến trình chưa được lưu xuống đĩa.
- Chiến thắng rừng mở khóa lối truyện Hollow Catacombs. Scene HollowCatacombs chưa được triển khai, nên cửa chương mới chưa tải scene. Người chơi có thể quay về làng bằng cổng cuối.

## Kiếm và combat

Ancient Sword vẫn gắn tại socket tay phải của Kael. Hai điểm Blade Base và Blade Tip của SwordHitbox quét collider theo animation. Kiếm giữ kiểm tra tầm, vật cản, phe, mỗi mục tiêu một lần trong một nhịp. Light 1 dùng 1H_Melee_Attack_Chop, Light 2 dùng 1H_Melee_Attack_Slice_Diagonal, Light 3 dùng 1H_Melee_Attack_Slice_Horizontal và Heavy dùng 2H_Melee_Attack_Chop. Hit VFX tại điểm chạm phân biệt Heavy và Light. Giữ phản hồi parry, khựng đòn, stagger và death của hệ thống gốc.

| Đòn | Damage cơ sở | Tổng thời gian | Hit window | Cửa sổ nối combo | Hồi thêm sau đòn |
| --- | ---: | ---: | ---: | ---: | ---: |
| Light 1 | 22 | 0,65 s | 0,34–0,51 s | 0,30–0,58 s | 0,13 s |
| Light 2 | 26 | 0,70 s | 0,26–0,45 s | 0,31–0,62 s | 0,15 s |
| Light 3 | 32 | 0,77 s | 0,21–0,52 s | — | 0,26 s |
| Heavy | 55 | 1,14 s | 0,51–0,78 s | — | 0,34 s |

| Skill | Hiệu ứng | Recovery/timing | Cooldown và chi phí |
| --- | --- | --- | --- |
| Q · Shadow Slash | 35 damage hình quạt phía trước, tầm 5,1 m, kiểm tra tường. | Chạm sau 0,18 s, tổng khóa 0,57 s. | 5 s. Không mana. |
| E · Shadow Step | Tiến 3,1 m theo hướng Kael, bị CharacterController chặn ở vật cản. | Dịch chuyển trong 0,22 s, tổng khóa 0,28 s. | 4 s. Không i-frame, Dodge riêng. |
| R · Shadow Burst | 68 damage diện rộng trong 4,6 m, kiểm tra tường và phe. | Chạm sau 0,32 s, tổng khóa 0,83 s. | 12 s và ba nhịp kiếm có damage, tối đa một charge mỗi nhịp. |

Block trực diện giảm 70%, Perfect Parry có cửa sổ 0,18 s và thời gian chờ 0,75 s. Dodge dùng animation cũ, 0,40 s chuyển động, i-frame từ 0,03 s tới 0,25 s và cooldown hiện hữu 0,55 s. Slash và Burst mượn pose từ clip đòn cũ, có VFX riêng và không có animation skill chuyên dụng. Không thêm audio vì chưa có hệ thống/asset âm thanh game hiện hữu được xác nhận.

## Enemy và độ khó

| Enemy | HP | Damage gốc | Chuẩn bị đòn | Vai trò |
| --- | ---: | ---: | ---: | --- |
| Goblin Scout | 62 | 16 | 0,52 s | Tuần tra, áp sát, đánh rồi rút. |
| Skeleton Warrior | 125 | 24 | 0,64 s | Phòng thủ và phản công. |
| Shadow Wolf | 80 | 21 | 0,54 s | Vòng bên sườn, lao vào mục tiêu. |

Độ khó tăng bằng thành phần và thứ tự nhóm. Nhóm chưa tới lượt giữ tắt để hạn chế dồn địch. Nhóm hiện hành cần khoảng trống 3,3 m quanh các spawn trước khi kích hoạt. Các thông số prefab/AI và form damage gốc giữ nguyên.

## Kiểm thử

| Hạng mục | Kết quả |
| --- | --- |
| Biên dịch và hồi quy | Unity **6000.6.11f1** / URP **17.6.0**. **4/4 FoundationTests** đạt trong Edit Mode. Mỗi scene tải được riêng, một Kael, camera, AudioListener, NavMesh và HUD. Kiểm tra Inspector trên hai scene không phát hiện Missing Script hoặc tham chiếu serialized hỏng. |
| Di chuyển và va chạm | Dùng WASD, Shift, Space, chuột và Left Alt trong mỗi scene. Camera xoay và tự thu vào trước vật cản. CharacterController chặn Shadow Step. Kiểm tra bằng fixture vật cản trong Play Mode và dùng lại collision môi trường của hai scene. |
| NavMesh | **20 tuyến PathComplete** gồm 17 chặng nhiệm vụ, hai đường từ spawn tới Ward và một đường sang Watcher’s Hollow. Kiểm tra thêm cả 15 vị trí enemy có tuyến tới được. |
| Kiếm và phòng thủ | Combo đo đúng 22 + 26 + 32, Heavy 55. Quét lưỡi kiếm ngoài tầm và xuyên tường đều trượt. Block đúng hướng giảm 30 còn 9 damage. Parry hoàn hảo và Dodge trong i-frame đều nhận 0 damage. |
| Skill | Q gây 35, E dừng tại tường và đi đủ khoảng kiểm tra trên nền trống, R gây 68 trên hai mục tiêu và trừ hết ba charge. Kiểm tra cooldown chạy trên HUD và trong logic. Q cũng hạ Goblin thật của encounter ở mỗi scene sau khi QA hạ HP mục tiêu để tái hiện ổn định. |
| AI | Cả ba loại lên NavMesh, bắt mục tiêu và vào trạng thái combat trong từng scene. Log capture hành vi tấn công và xác nhận đối tượng chết đi qua HealthSystem, EnemyController và tiến độ nhiệm vụ. |
| Nhiệm vụ và checkpoint | Hoàn thành **7/7** và **10/10**; cổng cuối khóa trước thời điểm chiến thắng. Defeat hiện đúng; hồi sinh tại Ward trong cùng instance scene, giữ các mục tiêu đã đạt. Lore phụ ở rừng không tự hoàn thành nhiệm vụ chính. |
| Chuyển scene | AshenVillage_EnvironmentPreview → WhisperingForest → AshenVillage_EnvironmentPreview giữ đúng **87/100 HP** và tiến độ đã thắng. Tuyến cũ từ Briar Gate về AshenVillage production và quay lại bằng E giữ **82/100 HP**. Forest cũng được kiểm tra khi mở thẳng, khởi đầu **100/100 HP**. |
| Console | Lượt Play Mode của hai màn và tuyến cũ không ghi lỗi gameplay. Quick Search trong Unity Editor có ngoại lệ lập chỉ mục được phân biệt bằng stack trace. |

Đây là kiểm thử **Edit Mode tự động** và **Play Mode trong Game View với bàn phím/chuột ảo do Input System nhận**. Bài kiểm tra dùng dịch chuyển tới mốc, fixture HP và Damageable cho các lượt thắng ổn định. Có input thật trong luồng runtime đối với giữ phím, nhấn phím, chuột, đòn kiếm, skill, checkpoint và đổi scene. Chưa có lượt chơi thủ công của một người điều khiển từ đầu tới cuối.

## Thay đổi và sao lưu

- Hai scene mục tiêu, danh sách build, [LevelMission.cs](../../Scripts/SceneManagement/LevelMission.cs), [KaelShadowSkills.cs](../../Scripts/Combat/KaelShadowSkills.cs) và material glow. Skill và mission gắn trên instance của hai scene.
- Mở rộng CombatHud, CombatInputHandler, PlayerCombatController, WorldTravelState và FoundationScenes. Skill tùy chọn để prefab và vòng lặp sản phẩm trước giữ đầu vào cũ. Không đổi trực tiếp prefab Kael, Animator Controller, enemy prefabs hoặc prefab Boss.
- [Audit trước triển khai](PHASE_07_TWO_LEVELS_PREIMPLEMENTATION_AUDIT.md) · [Backup và checksum](../../../../Backups/TwoPlayableLevels_20261214_232730/VERIFIED_ASSET_CHECKSUMS.txt) · [Log Unity](../../../../Logs/TwoPlayableLevels_Validation.log).

## Ảnh Game View

Ảnh chụp trực tiếp từ Unity Game View bằng ScreenCapture, có HUD runtime. Góc toàn cảnh và góc cận kiếm được đặt camera trong Play Mode để dễ quan sát.

### AshenVillage

- [Toàn cảnh](Evidence/Phase07/AshenVillage/01_Overview.png)
- [Góc nhìn Kael](Evidence/Phase07/AshenVillage/02_Kael.png)
- [Khu chiến đấu](Evidence/Phase07/AshenVillage/03_CombatZone.png)
- [Light Attack](Evidence/Phase07/AshenVillage/04_LightAttack.png)
- [Heavy Attack](Evidence/Phase07/AshenVillage/05_HeavyOrSkill.png)
- [Enemy encounter](Evidence/Phase07/AshenVillage/06_EnemyEncounter.png)
- [HUD và mục tiêu](Evidence/Phase07/AshenVillage/07_MissionHud.png)
- [Level Completed](Evidence/Phase07/AshenVillage/08_LevelCompleted.png)

### WhisperingForest

- [Toàn cảnh](Evidence/Phase07/WhisperingForest/01_Overview.png)
- [Góc nhìn Kael](Evidence/Phase07/WhisperingForest/02_Kael.png)
- [Khu chiến đấu](Evidence/Phase07/WhisperingForest/03_CombatZone.png)
- [Light Attack](Evidence/Phase07/WhisperingForest/04_LightAttack.png)
- [Heavy Attack](Evidence/Phase07/WhisperingForest/05_HeavyOrSkill.png)
- [Enemy encounter](Evidence/Phase07/WhisperingForest/06_EnemyEncounter.png)
- [HUD và mục tiêu](Evidence/Phase07/WhisperingForest/07_MissionHud.png)
- [Level Completed](Evidence/Phase07/WhisperingForest/08_LevelCompleted.png)

## Giới hạn và Technical Debt

- BossPresentation.animator trong BossArena_FallenKnight vẫn là [Technical Debt](BOSSPRESENTATION_ANIMATOR_INVESTIGATION.md). Scene, script, prefab và metadata Boss không thuộc tiêu chí nghiệm thu.
- Chưa đo hiệu năng Windows hoặc kiểm thử bằng một lượt chơi thủ công hoàn chỉnh. Chưa triển khai Hollow Catacombs và lưu tiến trình xuống đĩa. Hiệu ứng vũ khí là VFX nhẹ ở mức prototype và dùng lại animation hiện có.

Dừng ở PHASE 07.
