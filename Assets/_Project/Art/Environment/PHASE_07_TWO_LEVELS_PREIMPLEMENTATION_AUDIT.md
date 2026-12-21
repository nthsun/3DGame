# PHASE 07 · Audit trước triển khai hai màn chơi

Hai scene mục tiêu là AshenVillage_EnvironmentPreview và WhisperingForest. AshenVillage production, MainMenu, BossArena và asset Boss được bảo vệ.

## Player và combat

- Kael_Player có CharacterController, KaelInput, KaelMotor và Animator Kael. KaelOrbitCamera dùng sphere cast, bám camera target trong prefab và bỏ qua collider của chính Kael. Prefab gắn Ancient Sword theo socket tay phải, với hai điểm Blade Base/TIp để quét capsule theo chuyển động lưỡi kiếm. Đường quét kiểm tra tầm, phe, tường và một lần chạm trên mỗi mục tiêu trong mỗi đòn.
- Chuỗi hiện hữu dùng ba state Animator riêng và bốn asset AttackDefinition cho Light 1, 2, 3 và Heavy. Dữ liệu lần lượt là 22, 26, 32 và 55 damage. EnemyHealth đã chuyển màu báo đòn/va chạm; EnemyController có Hit, Stagger và Dead. HealthSystem của Kael có 100 HP, PlayerCombatController có Block, Perfect Parry, i-frame Dodge, hitstun, chết và hồi phục đòn. CombatFeedback và CombatHud có phản hồi damage và đồng hồ parry.
- Không tìm thấy hệ thống skill hoặc stamina/mana của Kael. E là Interact của Input System; R hiện dùng trong CombatTraining khi vào phạm vi tập. Thiết kế trước khi sửa dùng cooldown cho Q/E và yêu cầu ba nhịp kiếm trúng để dùng R, không cần thêm mana. F được dành cho tương tác trên hai màn mục tiêu, giúp tránh trùng E. Skill chỉ kích hoạt nếu scene gắn component skill. Không tìm thấy audio game đã import ở định dạng WAV/OGG/MP3.

## Enemy

| Prefab | HP | Damage gốc | Hành vi đang có |
| --- | ---: | ---: | --- |
| Goblin Scout | 62 | 16 | Tuần tra, tiếp cận, đánh rồi rút. |
| Skeleton Warrior | 125 | 24 | Tuần tra, đỡ và phản công khi phù hợp. |
| Shadow Wolf | 80 | 21 | Vòng bên sườn và vồ. |

AI và prefab đều tái sử dụng. EnemyDetection và EnemyCombat có kiểm tra tường, tầm và hướng. Đòn AI có wind-up và recovery, chống lặp. Độ khó sẽ tăng bằng phối hợp loại quái và kích hoạt encounter theo khu vực.

## Hai scene

| Nội dung | AshenVillage_EnvironmentPreview | WhisperingForest |
| --- | --- | --- |
| Visual | Bốn khu đã có, ánh dusk, fog và cây/nhà/đường từ RPG Poly Pack - Lite. | Địa hình tự dựng, cây/đá miễn phí, đèn mốc, Ward, Howling Glade và Broken Sepulchre. |
| Gameplay | Kael và camera hoạt động theo cấu hình preview. Ba enemy trước đây tập trung tại sân cuối. Chưa có HUD nhiệm vụ hay chiến thắng, scene chưa có trong build list. | Kael, camera, Combat HUD, ba enemy, checkpoint và cổng về AshenVillage production. Chưa có quest/arena cuối. |
| Navigation | NavMesh sub-asset của Preview_EnvironmentSupport. Hình học có nền và collider nhà, rào, giếng, xe, thân cây. Kết quả cũ cần kiểm lại sau khi đặt encounter. | NavMesh riêng của rừng. Kết quả trước đây là 8 tuyến PathComplete. Cần kiểm tra lại các điểm xuất hiện và tuyến phụ. |
| Dịch vụ | GameBootstrap dùng một SceneNavigator; HUD UI Toolkit dùng PanelSettings hiện có; không cần tạo EventSystem riêng cho phím tương tác. | Cùng GameBootstrap và SceneNavigator; WorldArea hiện dùng E và tải lại scene khi chết, sẽ được thay ở instance rừng để checkpoint giữ cảnh. |

Kế hoạch triển khai AshenVillage preview trước, rồi tới rừng. Mỗi màn có các bước khám phá, các nhóm địch được kích hoạt theo quest, checkpoint và bảng hoàn thành. Dùng lại asset miễn phí hiện hữu, các marker có kiểm soát và scene navigation hiện có. Việc hồi sinh diễn ra tại chỗ và giữ nhiệm vụ. Cổng hoàn thành làng sang rừng giữ HP. Rừng sẽ giữ đường quay về bản production ở Briar Gate để bảo toàn tuyến PHASE 07 trước, đồng thời mở đường quay về bản mission khi hoàn thành. Broken Sepulchre báo mở khóa chương tiếp theo khi thắng; scene sau chưa có nên không tạo chuyến đi tới scene rỗng. BossPresentation.animator được ghi Technical Debt và đứng ngoài phạm vi.
