# SHADOW ARENA — Phase 2E · Magic Effects FREE

Tích hợp presentation cho cả sáu vũ khí trong AshenVillage_EnvironmentPreview và WhisperingForest. Runtime chỉ dựng pool khi đường dẫn scene được `PsArsenal.Supports` chấp nhận. Hai scene build dùng nội dung gốc đang lưu, bổ sung VFX lúc chạy. Không đưa demo hoặc profile của gói vào gameplay.

## Biến thể và vị trí kích hoạt

| Slot | Prefab nội bộ và nguồn | Nhịp sử dụng |
| --- | --- | --- |
| Ancient Sword | `ElectricCharge` từ Lightning aura. `HeavyArc` từ Charge slash blue. `SilverSparks` từ Sparks explode white. `Dust` từ Dust puff. | Charge bạc xanh tăng dần dọc Blade Base/Tip trước Heavy. Cung bổ sung ở nhịp phát đòn. Tia bạc ở contact Heavy. Bụi hổ phách riêng cho bề mặt. Block dùng tia hổ phách, Perfect Parry dùng `ElectricHit` màu ngọc. |
| Rifle | `RifleCharge` từ Sparks yellow. `MuzzleFlash` từ Sparks flashing yellow. `SilverSparks` và `Dust`. | Tụ vàng cam và flash tại Muzzle. Tia lửa ở mục tiêu hoặc bề mặt cứng, bụi ở mặt đất. Dùng đúng điểm và pháp tuyến của raycast đang có. |
| Stink | `Smoke` từ Smoke puff. `PoisonCloud` từ Smoke ground. `GreenImpact` từ Green hit. | Khói ôliu ở tay, bám đường bay hiện có, rồi lan thấp tại tâm AoE. Vệt chạm mục tiêu chỉ phát theo outcome Hit/Killed. |
| Frost | `IceCharge` và `IceMist` lấy từ Snow slash. `IceShards` lấy từ Crystals front attack. `IceBurst` lấy từ Snow hit. Biến thể `Smoke` màu lạnh theo slow. | Tinh thể tụ ở tay, sương lúc Release, mảnh băng lấy điểm trên hai tia đã có của quạt. Snow hit ở mục tiêu hợp lệ. Slow VFX đọc mốc hết hạn thật và dọn khi mục tiêu chết/despawn. |
| Lightning | `ElectricCharge` từ Lightning aura. `ElectricHit` từ Electro hit. | Hồ quang tím trắng quanh tay trong windup, burst ở điểm chạm thật. Khi trúng vật cản, xung nhỏ hơn bám điểm trace. Beam và nhánh hiện có giữ nguyên. |
| Slime | `SlimeDrops` và `SlimeSplash` từ Sparks explode green. | Tụ xanh ở tay, hạt đi theo vị trí projectile gốc với scale đàn hồi. Một splash khi contact hợp lệ. Các tick DOT tiếp tục dùng logic và presentation cũ. |

## File bàn giao

- [PsArsenal.cs](../../Scripts/PSGameplay/PsArsenal.cs) nối các mốc charge, release, trace, projectile, slow và outcome. Khi cần thông tin bề mặt, lấy từ chính kết quả raycast đang dùng.
- [KaelCombatEffects.cs](../../Scripts/Combat/KaelCombatEffects.cs) mở rộng kiếm và phòng thủ. BladeRibbon, CombatAfterimages, flash, xung Heavy, rung camera, pose và audio gốc vẫn được sử dụng.
- [PlayerCombatController.cs](../../Scripts/Combat/PlayerCombatController.cs) truyền mốc charge sau khi cast đã được chấp nhận và dọn cue khi mất quyền input hoặc bị ngắt.
- [EnemyMovement.cs](../../Scripts/Enemy/EnemyMovement.cs) chỉ thêm một thuộc tính nội bộ đọc mốc hết slow hiện có. Không đổi hàm áp dụng hoặc hành vi điều hướng.
- [WeaponParticleEffects.cs](../../Scripts/PSGameplay/WeaponParticleEffects.cs) và metadata mới. Pool nạp một instance mỗi cue khi scene sẵn sàng, tối đa ba mỗi cue và 18 effect hoạt động. Burst về pool khi hạt kết thúc hoặc đạt thời hạn bảo vệ. Ticket có số thế hệ để callback cũ không dọn nhầm instance tái sử dụng. Charge và trail được clear khi bị ngắt, hết vòng đời hoặc owner rời scene.
- [WeaponParticles](../Combat/Resources/WeaponParticles) gồm **16 prefab nội bộ và 9 material URP**. Giữ texture từ gói, chọn blend alpha/additive theo vai trò. Variant tắt Play On Awake, Prewarm, Collision và Light. Burst không loop. Chỉ các cue bám tay/đạn/slow dùng emission duy trì có giới hạn. Soft Particles được tắt ở bản trình bày này và dùng alpha texture để làm mềm viền. Camera, HDR và Bloom giữ nguyên.
- Báo cáo này và [logs/ảnh Game View](../../../../Logs/Phase2E_MagicEffects) là bằng chứng bàn giao. Script tạo asset và harness kiểm thử chỉ ở bản sao tạm.

## Kết quả Unity Play Mode

Kiểm thử trên bản sao Unity 6000.6.11f1 với URP 17.6. Ảnh Game View của hai scene được chụp khi phát đòn; các ảnh dùng mục tiêu fixture để lặp lại chính xác điểm va chạm. Kết quả chạy có tổng **118 kiểm tra tích hợp**, **61 kiểm tra phân loại outcome**, **37 kiểm tra chuyển động** và **47 kiểm tra hồi quy combat**. Lượt cuối chạy đầy đủ trên mã bàn giao. Ba bộ phân loại/chuyển động/hồi quy được chạy ngay trước tinh chỉnh cao độ khói Stink cuối cùng; chính tinh chỉnh đó đã qua lượt tích hợp cuối.

| Hạng mục | AshenVillage_EnvironmentPreview | WhisperingForest |
| --- | --- | --- |
| Charge, Release và impact | Các cue theo slot phát đúng nhánh được kiểm tra. Heavy vẫn là đòn kiếm khi Rifle được chọn. | Kết quả tương đương. |
| Sát thương hồi quy | Heavy 55, Rifle 20, Stink 25, Frost 8, Lightning 20, Slime 32 gồm DOT. | Kết quả tương đương. |
| Outcome và đường bắn | Tường chặn damage kiếm. Đánh hụt không phát impact mục tiêu. Fixture Blocked/Parried/Evaded chạy riêng cho năm vũ khí PS. Stink đánh hai mục tiêu một lần mỗi mục tiêu. | Kết quả tương đương. |
| Animation và ngắt hành động | Input System với thiết bị ảo chọn đủ 1–6, giữ LMB qua Light 1→2→3, chuyển Run→Heavy, HitStun tắt charge. Đã kiểm tra mở Controls, Kael chết và target Frost despawn. | Kết quả tương đương. |
| Cleanup | Stress Rifle làm pool tăng từ 18 lên 22 instance, đỉnh sáu active, cuối đợt không còn active. Từ làng sang rừng, về lại làng rồi reload làng đều có pool mới trống. | Stress có cùng số instance và active. Pool được dọn khi chuyển scene. |

**Mẫu hiệu năng Editor:** 32 lượt Rifle Release cách nhau 45 ms trên cùng fixture, đo cùng tải trước/sau khi bật lớp particle mới. Đây là test stress bỏ qua nhịp cooldown để phơi tải pool, còn cooldown gameplay giữ nguyên. Kết quả Main Thread p95 **1,21 → 1,31 ms** ở Ashen Village, **1,21 → 1,19 ms** ở Whispering Forest. GC Allocated In Frame p95 lần lượt **9.893 → 9.893 B** và **9.991 → 9.991 B** trong cửa sổ lấy mẫu. Chưa đo GPU hoặc FPS bản build.

Bốn lượt hoàn tất không ghi lỗi gameplay Console. Unity Editor ghi ngoại lệ Quick Search khi lập chỉ mục bản sao. Các lần đầu của harness chờ sai timing khi màn giới thiệu còn mở và khi khói Stink chưa hết lifetime, sau đó sửa fixture và chạy lại. Chưa thử webcam vật lý hoặc nghe cân bằng audio bằng tai, chưa có lượt chơi thủ công từ đầu đến cuối.

## Bảo toàn và phạm vi xác nhận

Đối chiếu SHA-256 với trạng thái trước triển khai cho thấy **1.794 file hiện có** giữ nguyên ngoài bốn script được sửa. Scene, vendor package, Project Settings, prefab gameplay, rig, clip, Animator Controller, định nghĩa tấn công và tài nguyên cũ đều trong tập đối chiếu. Những thay đổi nối cue không điều chỉnh HP, Mana, sát thương, cooldown, combo, hit window, hành vi boss/enemy, tốc độ hoặc vòng đời đạn và debuff. Mẫu chi phí mana từ đợt audit trước vẫn là bằng chứng cũ; lượt này tập trung đo HP, đường phát và đối chiếu dữ liệu.

Dừng sau khi tích hợp cả sáu slot trong hai scene được duyệt.
