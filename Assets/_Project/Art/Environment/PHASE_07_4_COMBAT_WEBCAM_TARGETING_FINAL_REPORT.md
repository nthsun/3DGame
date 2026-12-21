# SHADOW ARENA · PHASE 07.4

## Kết quả

Hai scene `AshenVillage_EnvironmentPreview` và `WhisperingForest` đã được kiểm tra trong Unity 6000.6.11f1 Play Mode. Chọn mục tiêu, giữ chuột lặp combo và kết liễu ba loại enemy đã được xác minh bằng Input System mô phỏng chạy qua Animator, hitbox và AI thực của scene. Camera vật lý MacBook Air truyền 640×480 vào HUD ở cả hai scene. Apple Vision trả `Hand Detected · Right · 79%` từ stream vật lý ở cả hai scene trong lượt cuối. Các cử chỉ được kiểm tra bằng landmark tổng hợp. Nghiệm thu chuỗi cử chỉ do người chơi thực hiện trước webcam còn mở.

## Chẩn đoán

- **Webcam.** Mã cũ đọc `WebCamTexture.devices` trước khi hỏi quyền. Nếu danh sách thiết bị trống, mã thoát trước khi gọi hộp thoại cấp quyền. Nút bật nằm trong F8. Khi camera có frame nhưng người chơi chưa hiệu chỉnh, nguồn input đã chuyển sang webcam trong khi bộ nhận cử chỉ chưa sẵn sàng. Chưa có dữ liệu xác định tình trạng quyền trên máy tại thời điểm người dùng gặp lỗi.
- **Chuột.** Cả hai scene đã bật `continuousAttacks`. Điều kiện đọc chuột cũ phụ thuộc khóa con trỏ và chế độ Webcam. Escape, Game View mất focus hoặc chuyển nguồn có thể làm mất trạng thái giữ nút trong khi đòn hiện tại vẫn kết thúc. Lượt kiểm thử Phase 07.3 trước đó cũng xác nhận lặp được khi nguồn chuột đang hoạt động.
- **Animation.** Các state Light 1/2/3 và Heavy có clip thực. Một mức blend cũ được dùng cho vào đòn, nối đòn và về locomotion. Lock-on webcam cũ gán rotation trực tiếp.
- **Death.** Ba enemy nhận `Killed` qua `Damageable.Receive`. `EnemyHealth` trước đây không nhận đường HP về 0 trực tiếp từ `HealthSystem`. Death của Wolf dùng clip IdleLoop và động tác ngã theo transform, nên phần clip có thể tiếp tục lặp sau khi nằm.

[Báo cáo chẩn đoán viết trước khi chỉnh sửa](PHASE_07_4_PREIMPLEMENTATION_DIAGNOSIS.md).

## Sử dụng trong Game View

1. Nhấn **T** để đổi giữa chuột tự do và orbit có tâm ngắm. Rê chuột hoặc đặt tâm ngắm lên enemy để hiện mũi chỉ. Bấm vào enemy để chọn, HUD bên trái hiện tên và HP. **Tab** chọn hoặc bỏ khóa. Khi mục tiêu chết, HUD tự bỏ chọn.
2. Giữ **LMB** để lặp Light 1 → 2 → 3. Giữ **RMB** để lặp Heavy theo recovery. Khi giữ đồng thời, Heavy được ưu tiên ở lần ra đòn hợp lệ kế tiếp. Thả nút để dừng lặp, đòn đang chạy kết thúc theo timing hiện có. Một lần nhấn riêng trong combo window vẫn có thể nằm trong buffer.
3. Webcam mặc định tắt. Bấm **F9** hoặc nút Webcam trong HUD khi đang dùng chuột tự do. Cấp quyền Camera cho Unity trong macOS nếu có yêu cầu. Dùng **F8** để chọn thiết bị và độ nhạy, rồi chọn **Calibrate**. Giữ lòng bàn tay mở ở tâm khoảng một giây, sau đó đưa tay sang trái, phải và lên trên theo hướng dẫn. Đóng Settings để đánh. Khi chưa hiệu chỉnh, mất tracking hoặc thiết bị dừng, chuột và bàn phím tiếp quản.
4. Vung ngang để Light, vung nhanh để Heavy. Nắm tay để giữ Block và mở tay để thả. Đẩy lòng bàn tay về ống kính để Shadow Slash. Giơ và giữ lòng bàn tay để yêu cầu Shadow Burst. Burst vẫn cần ba nhịp kiếm gây sát thương. **F9** tắt stream và giải phóng webcam.

HUD hiển thị `Camera Off`, `Initializing`, `Camera Ready` hoặc `Camera Error`. Trạng thái tracking hiển thị riêng `Hand Detected`, độ tin cậy và `Tracking Lost`. Backend là Unity WebCamTexture và plugin Apple Vision/AVFoundation đã có từ Phase 07.3, xử lý cục bộ trên macOS. Lượt này tiếp tục dùng binary và package sẵn có. Kiểm tra macOS Player và ảnh offline ở Phase 07.3 được ghi trong báo cáo cũ.

[Báo cáo backend và build Phase 07.3](PHASE_07_3_CONTINUOUS_COMBAT_WEBCAM_REPORT.md).

## Combat và Death

| Đòn | Damage | Thời lượng | Cửa sổ gây damage |
| --- | ---: | ---: | ---: |
| Light 1 | 22 | 0,65 s | 0,34–0,51 s |
| Light 2 | 26 | 0,70 s | 0,26–0,45 s |
| Light 3 | 32 | 0,77 s | 0,21–0,52 s |
| Heavy | 55 | 1,14 s | 0,51–0,78 s |

Combo giữ buffer 0,12 s, khoảng tối thiểu giữa các Light 0,60 s và nghỉ ít nhất 0,27 s sau Light 3. Heavy giữ khoảng tối thiểu 1,55 s. Blend vào đòn, nối đòn và về locomotion có thể chỉnh trong Inspector, mặc định 0,09 / 0,10 / 0,11 s trong hai scene. Kael xoay tối đa 660°/s trong wind-up, dừng hiệu chỉnh trước cửa sổ gây damage. Raycast kiểm tra collider theo thứ tự khoảng cách, vật cản chặn chọn và SwordHitbox tiếp tục kiểm tra tầm, phe, vật cản và một hit mỗi mục tiêu mỗi swing. Sword Trail tiếp tục nhận cùng sự kiện swing.

HP gốc của Goblin, Skeleton và Wolf lần lượt 62, 125 và 80. Khi HP về 0, EnemyController nhận Death một lần, dừng AI và agent, tắt collider/hurtbox và bỏ chọn mục tiêu. Goblin và Skeleton giữ pose cuối clip Death. Wolf vẫn dùng tư thế ngã có sẵn, Animator dừng lấy mẫu sau khi ngã vì asset hiện tại chưa có clip Death riêng. Giá trị HP, sát thương, cooldown và điều kiện skill được giữ nguyên. Shadow Slash và Shadow Burst lần lượt 35 và 68 damage, Q/E/R 5/4/12 s.

## Kiểm thử

| Bài kiểm thử | AshenVillage Environment Preview | WhisperingForest |
| --- | --- | --- |
| Unity Play Mode, bàn phím và chuột mô phỏng | Chọn mục tiêu, marker và HP, xoay từ lệch 70°, chuỗi `1,2,3,1,2,3,1` khi giữ 5,33 s, thả dừng, Heavy 1,550–1,567 s. | Cùng chuỗi, Heavy 1,550 s, thả dừng. |
| Hitbox và phòng thủ | Một hit mỗi swing, tường chặn chọn và damage, ngoài tầm không damage, Perfect Parry, Block giảm 30 xuống 9, Dodge i-frame. Kael tử trận thì ngừng ra đòn. | Cùng kết quả. |
| Ba enemy thật | Kiếm kết liễu ba prefab trong lúc giữ đòn. Cả ba vào Death một lần, agent và collider tắt, target được bỏ và Animator giữ pose. | Cùng kết quả. |
| Webcam vật lý | Camera MacBook Air 640×480 trên HUD. Chủ động ngắt stream và xác nhận trở về điều khiển chuột. | Camera MacBook Air 640×480 trên HUD. F9 tắt và giải phóng stream, chuột hoạt động sau khi tắt. |
| Landmark tổng hợp | Cấp bộ landmark trực tiếp cho bộ nhận cử chỉ để kiểm tra swipe trái/phải, Heavy, Block/mở tay, push, raised, mất tracking và confidence. | Cùng bộ nhận cử chỉ dùng chung. |
| Kiểm tra reference | Duyệt các GameObject và object reference serialize trong scene. Unity compile và suite không báo lỗi. Tổng cộng 109 kiểm tra đạt. | Cùng kết quả. |

Chưa kiểm thử thao tác chuột do người chơi thực hiện, cử chỉ tay trực tiếp qua webcam, replay video, hộp thoại macOS trên máy chưa cấp quyền, nhiều thiết bị camera hoặc bản build mới của Phase 07.4. Log hiện tại phân biệt rõ luồng video camera thật với đầu vào landmark tổng hợp.

[Log kiểm thử Phase 07.4](../../../../Logs/Phase07_4_CombatWebcamTargeting_Validation.log).

## File bàn giao

| File | Thay đổi |
| --- | --- |
| `AshenVillage_EnvironmentPreview.unity`, `WhisperingForest.unity` | Gắn component targeting trên Kael hiện có, nối camera và UIDocument của từng scene. |
| `CombatTargeting.cs` và metadata | Raycast, chọn mục tiêu, marker, HP trên HUD, reticle và xoay trong wind-up. |
| `CombatInputHandler.cs`, `KaelInput.cs` | Dùng chung lệnh combat, cho phép di chuyển với chuột tự do và giữ orbit khi khóa con trỏ. |
| `PlayerCombatController.cs`, `KaelShadowSkills.cs` | Blend, hướng trong thời gian chuẩn bị và dùng trạng thái wind-up hiện có của skill. |
| `WebcamCombatControl.cs`, `WebcamControlPanel.cs` | Thứ tự permission, camera opt-in, HUD, trạng thái, thiết bị và fallback input. |
| `EnemyHealth.cs`, `EnemyController.cs`, `EnemyAnimator.cs` | Death theo HP ở enemy thường, dừng agent/collider và giữ pose cuối. |

Backup được đối chiếu trước khi bàn giao. Checksum trước và sau bàn giao khớp cho scene production AshenVillage, BossArena, các prefab Kael và Fallen Knight, VFX assets, nhiệm vụ, checkpoint, chuyển scene, Packages và ProjectSettings. Technical Debt `BossPresentation.animator` vẫn được theo dõi ngoài nghiệm thu này.

[Backup trước khi chỉnh sửa](../../../../Backups/CombatTargeting_Phase07_4_20261215_101957/SHA256SUMS.txt).
