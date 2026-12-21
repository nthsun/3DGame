# SHADOW ARENA — Phase 2E, Đợt 1 · Ancient Sword

Đợt này mở rộng trình bày kiếm và chuyển tiếp animation trên `AshenVillage_EnvironmentPreview` và `WhisperingForest`. Sáu slot hiện có qua kiểm thử hồi quy. Các hiệu ứng mới cho Rifle, Stink, Frost, Lightning và Slime thuộc Đợt 2, chờ phê duyệt.

## Thay đổi đã triển khai

| File | Thay đổi |
| --- | --- |
| [PlayerCombatController.cs](../../Scripts/Combat/PlayerCombatController.cs) | Tăng blend vào đòn kiếm tùy mức locomotion từ 0,105–0,145 s, nối combo khoảng 0,135 s và blend về locomotion tối thiểu 0,145 s sau đòn kiếm. Giới hạn phần blend tăng thêm trước hit window. Chỉ áp dụng khi có KaelCombatEffects trên đúng hai scene. Giữ nguyên cơ chế Animator state, playback rate và lịch xét hit/cooldown. |
| [KaelCombatEffects.cs](../../Scripts/Combat/KaelCombatEffects.cs) | Giữ aura xanh bạc đã có và thêm lõi bạc dọc lưỡi. Heavy tăng chiều dài và độ sáng theo nhịp gồng. Light 2, Light 3 và Heavy lấy dư ảnh theo nhát kiếm. Heavy chạm hợp lệ có xung xanh và cung bạc nhỏ ở vị trí combat trả về. Đòn hụt giữ vệt kiếm, va bề mặt dùng phản hồi bề mặt, Block và Perfect Parry giữ cue riêng. Ngắt đòn dọn aura, lõi, trail và dư ảnh kiếm. |
| [BladeRibbon.cs](../../Scripts/Combat/BladeRibbon.cs) | Nội suy vệt kiếm khi khoảng cách giữa frame dài, lấy hai pose lưỡi thực tế làm đầu và cuối. Ngắt vệt khi khoảng trống ≥ 90 ms hoặc tay kiếm dịch quá xa. Giữ bộ đệm 24 mẫu và bộ nhớ sẵn có. |
| [CombatAfterimages.cs](../../Scripts/Combat/CombatAfterimages.cs) | Dùng lại ba slot dư ảnh. Dư ảnh kiếm xanh bạc có thời gian sống 0,15 s và chỉ chụp tối đa một pose mỗi đòn đủ điều kiện. Dư ảnh tím của Dodge/Shadow Step giữ thiết lập cũ và có vòng đời riêng. |

Lõi kiếm và cung xung bổ sung được tạo một lần khi KaelCombatEffects khởi tạo, dùng shader và material có sẵn. Không thêm hướng raycast, xử lý Damageable, debuff, asset VFX, prefab hay clip. File mới trong dự án gồm báo cáo này và bằng chứng trong `Logs/Phase2E_Wave1/`. Đối chiếu SHA-256 cho **357 file** thuộc scene, prefab, settings, rig, animation, model và tài nguyên combat cho kết quả trùng khớp. Bốn script bàn giao cũng khớp byte với bản đã chạy Play Mode.

## Kiểm thử

Dùng Unity 6000.6.11f1 Play Mode trên bản sao với hai loại kiểm thử. Bộ chuyển động đưa phím và chuột ảo qua Input System để chọn đủ 1–6, giữ LMB cho combo, nhả LMB, chạy và chuyển sang Heavy. Bộ hồi quy dùng Hurtbox, collider, HealthSystem, đường phát đòn có sẵn và kết quả Damageable thực tế để cô lập các tình huống va chạm.

| Hạng mục | AshenVillage_EnvironmentPreview | WhisperingForest |
| --- | --- | --- |
| Phím 1–6 và HUD | Chọn đúng sáu slot và icon | Chọn đúng sáu slot và icon |
| Animation kiếm | Blend vào Light 1 → 2 → 3 được quan sát. Nhịp giữa hai đòn đầu lần lượt khoảng 0,65 và 0,70 s. Nhả chuột về locomotion. Chạy → Heavy kích hoạt charge. | Kết quả tương đương |
| VFX và ngắt đòn | Quan sát được ribbon và dư ảnh. Đòn gây HitStun thực tế dọn aura, lõi và vệt kiếm ngay. | Kết quả tương đương |
| Hồi quy va chạm | Đánh hụt không impact, tường chặn đòn, Heavy gây 55 damage đúng một lần, Block và Perfect Parry có renderer riêng. Heavy vẫn dùng kiếm khi slot Rifle đang chọn. | Kết quả tương đương |
| Hồi quy vũ khí 2–6 | Rifle 20, Stink 25, Frost 8, Lightning 20, Slime 32 gồm DOT trong fixture. | Kết quả tương đương |

Lượt hồi quy ghi **47 kiểm tra đạt**, lượt kiểm tra chuyển động và chụp khung hình ghi **37 kiểm tra đạt**. Hai lượt cuối ghi 0 lỗi gameplay Console. Unity Editor có ngoại lệ Quick Search trong lúc lập chỉ mục. Lần đầu chạy công cụ chuyển động tạm bị trùng tên hằng với enum phím; đã sửa trên bản sao và chạy lại. Không có ảnh hay log do người chơi thao tác thủ công hoặc webcam vật lý trong lượt này.

### Mẫu hiệu năng trong Editor

Marker CPU `Main Thread` đo trên Game View với cả hai director boss tạm đứng yên trong bài đo. Đây là phép đo ngắn theo tải của đoạn kiểm thử, chưa đo GPU, chưa có đối chiếu trước/sau cùng cấu hình và không đại diện FPS bản build.

| Scene | Đứng yên, median / p95 | Giữ combo, median / p95 |
| --- | --- | --- |
| AshenVillage_EnvironmentPreview | 1,46 / 1,81 ms | 1,61 / 2,28 ms |
| WhisperingForest | 1,39 / 1,80 ms | 1,32 / 1,77 ms |

Bằng chứng: [hồi quy combat](../../../../Logs/Phase2E_Wave1/combat-regression.log) · [chuyển động và CPU](../../../../Logs/Phase2E_Wave1/motion-and-cpu.log).

**Dừng sau Đợt 1.** Đợt 2 dự kiến tiếp tục trên `PsArsenal.cs` và `PsCombatVisuals.cs` cho năm slot còn lại, sau khi được duyệt.
