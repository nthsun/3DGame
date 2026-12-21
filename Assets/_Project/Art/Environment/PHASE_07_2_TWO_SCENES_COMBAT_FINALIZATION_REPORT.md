# SHADOW ARENA · PHASE 07.2 · Hoàn thiện chiến đấu bằng kiếm

## Phạm vi và audit

Hai scene mục tiêu là [AshenVillage_EnvironmentPreview](../../Scenes/AshenVillage_EnvironmentPreview.unity) và [WhisperingForest](../../Scenes/WhisperingForest.unity). Cả hai dùng chung Kael_Player, Ancient Sword gắn ở socket tay phải, Blade Base/Blade Tip, Animator Kael, CombatInputHandler, PlayerCombatController, SwordHitbox, CombatFeedback, CombatHud và KaelShadowSkills. Ba prefab enemy dùng chung Damageable, Hurtbox, EnemyHealth, EnemyController, EnemyMovement và NavMeshAgent. Audit xác nhận Heavy đã có lực đẩy 2,25 so với 0,75, 0,85 và 1,35 của Light. Enemy đã có máy trạng thái Hit, Stagger và Death, nên không cần thay prefab, AI hay animation.

## VFX và phản hồi

| Tính năng | Triển khai |
| --- | --- |
| Light 1, 2, 3 | Ribbon dựng từ lịch sử vị trí thật của hai điểm trên lưỡi kiếm. 1H_Melee_Attack_Chop tạo vệt bạc dọc, 1H_Melee_Attack_Slice_Diagonal tạo vệt xanh lam chéo và 1H_Melee_Attack_Slice_Horizontal tạo vệt xanh băng ngang. Hai mép mờ dần, bề rộng và thời gian tồn tại phân biệt theo đòn. Đứng yên không có ribbon. |
| Heavy | Vệt sáng rộng theo 2H_Melee_Attack_Chop. Khi trúng có flash 0,14 s, 28 tia lửa và rung camera giảm dần tối đa 0,075 m trong 0,19 s. Tia camera vẫn đi qua phép kiểm tra vật cản của orbit. Lực đẩy 2,25 của dữ liệu Heavy được giữ nguyên. |
| Hit và miss | Điểm VFX lấy từ bề mặt Hurtbox gần đoạn lưỡi kiếm của lần quét trúng. Flash và particle chỉ phát khi nhận kết quả có damage. Kiểm tra phe, tầm, tường và một lần trúng trên mỗi mục tiêu vẫn do SwordHitbox xử lý. HUD dùng damage thực tế qua CombatFeedback. |
| Q · Shadow Slash | Năng lượng tím theo kiếm và vòng cung bắn ra theo hướng Kael. VFX contact độc lập cho enemy nhận damage. Giữ góc đánh, tầm, kiểm tra tường và damage. |
| E · Shadow Step | Lưu dáng Kael ở điểm đi và điểm tới, kèm pulse ngắn. Particle đến xuất hiện tại vị trí thật sau khi CharacterController di chuyển. Step kiểm tra nền theo từng đoạn tối đa 0,18 m để dừng trước khoảng trống hoặc nền vượt giới hạn dốc. Ghost tự tắt sau tối đa 0,21 s mỗi bản. |
| R · Shadow Burst | Vòng tích năng lượng thu lại trước lúc nổ. Hai vòng shockwave mở rộng cùng particle phát tán khi kỹ năng chạm. Mỗi enemy chỉ nhận damage một lần, mục tiêu sau tường bị loại. |
| Block, Perfect Parry, Dodge | Block phát tia lửa màu hổ phách. Parry dùng flash bạc/xanh và pulse, đòn parry thật vẫn đẩy enemy vào Stagger. Dodge giữ i-frame và để lại tối đa ba dáng bóng ngắn. |

Camera của hai scene chạy SDR. Thiết lập này xử lý hiện tượng Game View trên máy kiểm thử có thể tô xanh toàn bộ vật thể khi camera dùng HDR. Giữ skybox, fog, ánh sáng, camera orbit và các thiết lập URP dùng chung. Không bổ sung âm thanh vì audit không tìm thấy bản ghi phù hợp trong dự án.

## Thông số giữ nguyên

| Đòn | Damage | Cửa sổ chạm | Cooldown hoặc điều kiện |
| --- | ---: | --- | --- |
| Light 1 | 22 | 0,34–0,51 s | 0,13 s sau khi đòn kết thúc nếu không nối combo |
| Light 2 | 26 | 0,26–0,45 s | 0,15 s sau khi đòn kết thúc nếu không nối combo |
| Light 3 | 32 | 0,21–0,52 s | 0,26 s sau khi đòn kết thúc |
| Heavy | 55 | 0,51–0,78 s | 0,34 s sau đòn |
| Shadow Slash | 35 | Sau 0,18 s, tầm 5,1 m | 5 s |
| Shadow Step | 0 | Tối đa 3,1 m trong 0,22 s | 4 s |
| Shadow Burst | 68 | Sau 0,32 s, bán kính 4,6 m | 12 s và ba nhịp kiếm có damage |

Kael có 100 HP. Goblin Scout có 62 HP, Skeleton Warrior 125 HP và Shadow Wolf 80 HP. Block giảm 70% sát thương trực diện, cửa sổ Perfect Parry 0,18 s và hồi 0,75 s. Dodge giữ i-frame từ 0,03 tới 0,25 s và hồi 0,55 s sau phần di chuyển. Không thêm tài nguyên mana. Heavy và Light giữ dữ liệu damage, timing và lực đẩy cũ. Điểm thay đổi logic là kiểm tra nền Shadow Step và tính điểm tiếp xúc VFX từ Hurtbox.

## Kiểm thử theo scene

| Kiểm tra | AshenVillage preview | WhisperingForest |
| --- | --- | --- |
| Ba đòn Light | PASS. 22 + 26 + 32, đúng một contact mỗi nhịp. Mesh ribbon có tọa độ đầu mũi khớp transform lưỡi kiếm và tự tắt khi đứng yên. | PASS. Cùng kết quả. Ba độ rộng và pose được kiểm tra độc lập. |
| Heavy | PASS. 55 damage một lần. Flash nằm tại điểm tiếp xúc của lần quét và camera nhận rung. | PASS. Cùng kết quả. |
| Miss và tường | PASS. Đòn ngoài tầm có ribbon, không có contact hoặc damage. Tường chặn Sword, Slash và Burst với mục tiêu phía sau. | PASS. Cùng kết quả. |
| Q, E, R | PASS. Slash 35. Step có điểm đi/điểm tới, tường chặn và mép nền thử dừng Step. Burst dùng ba charge và gây 68 một lần cho mỗi mục tiêu hợp lệ. | PASS. Cùng kết quả. Đã thử ground probe trên hai bố cục. |
| Phòng thủ | PASS. Block 30 còn 9 damage, Parry và Dodge 0. Quan sát spark/flash, pulse và bóng Dodge. | PASS. Cùng kết quả. |
| Goblin, Skeleton, Wolf | PASS từng prefab. Mỗi enemy tự vào Attack. Perfect Parry có canh thời gian đưa cả ba vào Stagger với agent vẫn ở trên NavMesh. Fixture Light/Heavy chạy qua Damageable để xác nhận Hit và lực đẩy, Death tắt agent/hurtbox. | PASS cả ba với cùng ma trận. Có thêm một Goblin của nhiệm vụ bị hạ bằng Q từ Input System. |
| Compile và tham chiếu | PASS. Unity 6000.6.11f1 / URP 17.6.0, không Missing Script hoặc serialized reference hỏng trong scene. | PASS. Không lỗi gameplay Console trong tuyến kiểm thử. |

Lượt Play Mode đi qua hai màn và quay lại làng. Kael chỉ có một cụm VFX sau khi chuyển cảnh và không còn hạt sót từ scene trước. Hai nhiệm vụ và checkpoint vẫn hoàn thành, HP qua cổng được giữ. Bộ hồi quy Edit Mode đạt **4/4**. Lượt ma trận riêng thực hiện sáu đối chiếu Light, Heavy, Stagger và Death trên ba prefab ở hai scene. Trạng thái Hit dùng fixture Damageable và thông số lực Light/Heavy. Stagger trong ma trận do AI ra đòn thật và người chơi ảo nhấn Block đúng cửa sổ Parry.

Toàn bộ là kiểm thử tự động bằng Unity và Game View, với phím/chuột ảo qua Input System. Các assertion hình học đối chiếu mesh ribbon với transform Blade Tip và flash với điểm contact trả về bởi SwordHitbox. Chưa có kiểm thử chuột/bàn phím vật lý của người chơi. Unity Editor có ngoại lệ lập chỉ mục Quick Search trong lượt chạy, được phân biệt với log gameplay dựa trên stack trace.

## File tạo và sửa

- Hai scene mục tiêu thêm một KaelCombatEffects trên instance Kael và lưu cấu hình camera SDR. Giữ GUID scene.
- [KaelCombatEffects.cs](../../Scripts/Combat/KaelCombatEffects.cs), [BladeRibbon.cs](../../Scripts/Combat/BladeRibbon.cs) và [CombatAfterimages.cs](../../Scripts/Combat/CombatAfterimages.cs) quản lý ribbon, particle, pulse và các snapshot dáng Kael.
- [PlayerCombatController.cs](../../Scripts/Combat/PlayerCombatController.cs), [SwordHitbox.cs](../../Scripts/Combat/SwordHitbox.cs), [KaelShadowSkills.cs](../../Scripts/Combat/KaelShadowSkills.cs) và [KaelOrbitCamera.cs](../../Scripts/Camera/KaelOrbitCamera.cs) truyền sự kiện, điểm tiếp xúc, vị trí Step và rung camera tới VFX.
- [CombatGlow.shader](../Combat/CombatGlow.shader), [KaelCombatGlow.mat](../Combat/KaelCombatGlow.mat), ảnh Game View, báo cáo và [log Unity](../../../../Logs/Phase07_2_SwordCombat_Validation.log).
- [Bản sao lưu và checksum](../../../../Backups/SwordCombat_Phase07_2_20261214_235011/SHA256SUMS.txt). Đã đối chiếu checksum của AshenVillage production, BossArena, BossPresentation, prefab Kael/enemy, Animator Controller, ScriptableObject damage, NavMesh, Input System và Project Settings.

## Ảnh Game View

### AshenVillage

- [Light 1](Evidence/Phase07_2/AshenVillage/01_Light1.png)
- [Light 2](Evidence/Phase07_2/AshenVillage/02_Light2.png)
- [Light 3](Evidence/Phase07_2/AshenVillage/03_Light3.png)
- [Heavy impact](Evidence/Phase07_2/AshenVillage/04_HeavyImpact.png)
- [Shadow Slash](Evidence/Phase07_2/AshenVillage/05_ShadowSlash.png)
- [Shadow Burst tích năng lượng](Evidence/Phase07_2/AshenVillage/06_BurstCharge.png)
- [Shadow Burst shockwave](Evidence/Phase07_2/AshenVillage/07_BurstShockwave.png)
- [Shadow Step lúc rời](Evidence/Phase07_2/AshenVillage/08_StepDeparture.png)
- [Shadow Step lúc đến](Evidence/Phase07_2/AshenVillage/09_StepArrival.png)
- [Perfect Parry](Evidence/Phase07_2/AshenVillage/10_Parry.png)
- [Block](Evidence/Phase07_2/AshenVillage/11_Block.png)
- [Dodge](Evidence/Phase07_2/AshenVillage/12_Dodge.png)
- [Goblin Stagger sau Parry](Evidence/Phase07_2/AshenVillage/13_EnemyStagger.png)
- [Goblin Death](Evidence/Phase07_2/AshenVillage/14_EnemyDeath.png)

### WhisperingForest

- [Light 1](Evidence/Phase07_2/WhisperingForest/01_Light1.png)
- [Light 2](Evidence/Phase07_2/WhisperingForest/02_Light2.png)
- [Light 3](Evidence/Phase07_2/WhisperingForest/03_Light3.png)
- [Heavy impact](Evidence/Phase07_2/WhisperingForest/04_HeavyImpact.png)
- [Shadow Slash](Evidence/Phase07_2/WhisperingForest/05_ShadowSlash.png)
- [Shadow Burst tích năng lượng](Evidence/Phase07_2/WhisperingForest/06_BurstCharge.png)
- [Shadow Burst shockwave](Evidence/Phase07_2/WhisperingForest/07_BurstShockwave.png)
- [Shadow Step lúc rời](Evidence/Phase07_2/WhisperingForest/08_StepDeparture.png)
- [Shadow Step lúc đến](Evidence/Phase07_2/WhisperingForest/09_StepArrival.png)
- [Perfect Parry](Evidence/Phase07_2/WhisperingForest/10_Parry.png)
- [Block](Evidence/Phase07_2/WhisperingForest/11_Block.png)
- [Dodge](Evidence/Phase07_2/WhisperingForest/12_Dodge.png)
- [Goblin Stagger sau Parry](Evidence/Phase07_2/WhisperingForest/13_EnemyStagger.png)
- [Goblin Death](Evidence/Phase07_2/WhisperingForest/14_EnemyDeath.png)

## Giới hạn

Lỗi BossPresentation.animator đã biết tiếp tục nằm trong [Technical Debt](BOSSPRESENTATION_ANIMATOR_INVESTIGATION.md). Chưa thử bản build Windows, chưa có lượt chơi thủ công do một người điều khiển. Q và R vẫn dùng các pose animation hiện hữu. Các hiệu ứng được chụp từ Game View trong Unity Editor bằng ScreenCapture, có HUD runtime. Những ảnh cận kiếm có dùng góc camera kiểm thử và mục tiêu QA.

Dừng ở PHASE 07.2.
