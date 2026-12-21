# Phase 2E — Nhịp phóng liên tục của Stink và Slime

## Nhịp đo trong Play Mode

Đo thời gian **phóng thực tế** từ lúc mỗi projectile nhận trail riêng, qua Input System với chuột mô phỏng. Mỗi lượt giữ LMB ít nhất 5,25 giây. Thời gian tính theo đồng hồ gameplay của Unity.

| Scene | Slot | Attack interval | Release quan sát | Khoảng cách giữa Release | Projectile cùng bay tối đa |
| --- | --- | ---: | ---: | ---: | ---: |
| AshenVillage_EnvironmentPreview | Stink | 0,800 s | 7 | 0,800 s | 1 Stink |
| AshenVillage_EnvironmentPreview | Slime | 0,500 s | 11 | 0,500 s | 2 Slime |
| WhisperingForest | Stink | 0,800 s | 7 | 0,800 s | 1 Stink |
| WhisperingForest | Slime | 0,500 s | 11 | 0,498–0,502 s | 2 Slime |

Hồi phục cast vẫn **0,45 s**, với Release theo mốc animation hiện có, khoảng **0,235 s** sau khi bắt đầu cast. Nhịp bắt đầu cast là giới hạn riêng của từng slot. Projectile tự thực hiện hành trình và va chạm theo coroutine đã có. Slime có đường bay tối đa **9 m**, tương đương khoảng **0,692 s** khi không va chạm, nên lần phóng tiếp theo diễn ra khi viên trước còn bay. Stink bay tối đa **5 m**, khoảng **0,385 s** khi không va chạm. Với nhịp **0,800 s**, hai viên Stink cùng slot không chồng thời gian bay. Cả hai scene xác nhận **một viên Stink và một viên Slime cùng bay** sau khi đổi slot. Hai viên kết thúc độc lập.

Impact dùng thời lượng cue cũ. DOT Slime giữ bốn nhịp cách nhau **0,5 s** sau lần áp dụng cuối. Hai lần đánh cùng mục tiêu cập nhật DOT theo cơ chế làm mới có sẵn. Trong bài thử, mỗi va chạm trừ 8 HP và tạo một splash. DOT tiếp theo trừ thêm 24 HP qua bốn nhịp và không thêm splash.

## Kiểm thử và hồi quy

- Cả hai scene qua kiểm tra nhả chuột dừng phóng, nhấn dồn chỉ giữ một yêu cầu chờ và mỗi lần phóng có charge và trail riêng. Stink nhận cả cú nhấn sau recovery, trước cửa sổ buffer cũ.
- Đổi slot xóa thao tác đang chờ. Mở Controls làm mất quyền điều khiển và ngắt đòn chưa Release. HitStun hủy cast và buffer trên cả hai slot. Ca chết được chạy ngay trong windup của Slime ở cả hai scene.
- Bộ hồi quy Game View kiểm tra kiếm, Rifle, Frost, Lightning, Heavy khi đang chọn Rifle, Block, Perfect Parry, HP và sát thương. Ca Frost xác nhận slow và vòng đời VFX. Magic giữ chi phí 80% mana.
- Hai scene qua fixture ambush cho Skell_Warrior, Orc, Minotaur và WereWolf. Kiểm tra spawn, điều hướng, vào Attack, chết và dọn dẹp. Phép đo này không xác nhận boss đánh trúng Kael.
- Bài đầu vào dùng batch Play Mode với chuột mô phỏng. Ảnh dùng Game View có kết xuất. Chưa kiểm thử bằng webcam vật lý hoặc thao tác trực tiếp của người chơi.

## File và checksum

- [PsArsenal.cs](../../Scripts/PSGameplay/PsArsenal.cs) cấu hình 0,80/0,50 giây riêng và giữ tối đa một tap trong khoảng cooldown ngắn.
- [PlayerCombatController.cs](../../Scripts/Combat/PlayerCombatController.cs) nối hai điểm nhận tap với buffer này. Nhánh hồi phục vẫn kiểm tra đúng Stink/Slime và đường vào buffer cũng tự kiểm tra slot.
- Hai script trên là hai file gameplay duy nhất có thay đổi. 1.869 file có SHA-256 giữ nguyên, gồm scene, prefab, Animator Controller, dữ liệu sát thương, VFX, projectile, cấu hình và thư viện webcam. Fixture kiểm thử chỉ có trên bản sao tạm.
- [Checksum trước](../../../../Logs/Phase2E_Rapid_Stink_Slime/before.sha256) · [Checksum sau](../../../../Logs/Phase2E_Rapid_Stink_Slime/after.sha256).

## Log và ảnh Game View

- [Nhịp phóng và input](../../../../Logs/Phase2E_Rapid_Stink_Slime/rapid.log) · [Đạn bay đồng thời](../../../../Logs/Phase2E_Rapid_Stink_Slime/overlap.log) · [Combat/VFX](../../../../Logs/Phase2E_Rapid_Stink_Slime/vfx.log) · [Kiếm và di chuyển](../../../../Logs/Phase2E_Rapid_Stink_Slime/motion.log) · [Boss](../../../../Logs/Phase2E_Rapid_Stink_Slime/boss.log).
- AshenVillage_EnvironmentPreview [Stink](../../../../Logs/Phase2E_Rapid_Stink_Slime/AshenVillage_EnvironmentPreview-Stink.png) · [Slime](../../../../Logs/Phase2E_Rapid_Stink_Slime/AshenVillage_EnvironmentPreview-Slime.png).
- WhisperingForest [Stink](../../../../Logs/Phase2E_Rapid_Stink_Slime/WhisperingForest-Stink.png) · [Slime](../../../../Logs/Phase2E_Rapid_Stink_Slime/WhisperingForest-Slime.png).
