# SHADOW ARENA — Phase 2E · Stink và Slime

Phạm vi runtime là `AshenVillage_EnvironmentPreview` và `WhisperingForest`. Tất cả test chạy trên bản sao Unity 6000.6.11f1. Đường combat, projectile, AoE, damage, cooldown và DOT dùng dữ liệu và điểm thực thi trước thay đổi.

## Khắc phục

Trước thay đổi, controller thoát sớm trong recovery. Ngoài recovery, cú nhấn trước khi cooldown hết bị `TryBegin` từ chối và không được lưu. Giữ chuột vẫn có thể thử lại mỗi khi controller về Ready. Hai cast dùng pose kiếm với blend chung, và pool thu hồi charge/trail ngay khi kết thúc. Vì vậy tap ngắn dễ mất, còn chuyển pose và phần hạt cuối dễ bị cắt cụt.

- **Buffer một lần nhấn chuột cho riêng slot 3 và 6.** Tap trong recovery của đúng cast, hoặc trong 0,24 giây cuối của cooldown, đăng ký một yêu cầu. Thời hạn giữ kết thúc 0,24 giây sau khi slot sẵn sàng. Chỉ `TryBegin` hiện có quyết định phát đòn và tiêu thụ queue. Giữ LMB vẫn dùng continuousAttacks. Đổi slot, mất capture, đổi nguồn input, ngắt đòn và chết dọn queue.
- **Animation.** Hai cast vẫn dùng pose Light 1, recovery **0,45 s**, Release khoảng **0,235 s** theo tỷ lệ cũ. Blend vào pose được nâng lên **0,11–0,145 s** theo locomotion, và blend ra **0,16 s**. Điều này làm dịu phần pose khi chuyển tiếp. Khóa di chuyển có sẵn trong cast vẫn giữ nguyên.
- **Stink.** Charge và đuôi khói dùng cue riêng. Trail lấy mẫu theo quãng đường của projectile. Hạt thừa được ngừng phát và tan trong tối đa **0,32 s** khi đạn kết thúc bình thường. Lớp Smoke tách từ **Smoke AOE explosion** bùng tại tiếp xúc môi trường hoặc khi AoE xác nhận Hit/Killed. Cloud cũ vẫn biểu diễn vùng AoE đã phát sát mặt đất. Block và Parry giữ cue phòng thủ.
- **Slime.** Ba cue dùng texture **Splat.png** trên material URP alpha riêng. Thân đạn co giãn theo hướng bay. Trail thêm giọt theo quãng đường. Một splash khi có tiếp xúc hợp lệ. DOT giữ bốn nhịp và dùng ba hạt nhẹ cho tick Hit/Killed thay cho phản hồi flash lớn. Hủy trước Release và chết dọn hiệu ứng qua các mốc cũ.

## File thay đổi

| File | Phạm vi |
| --- | --- |
| [CombatInputHandler.cs](../../Scripts/Combat/CombatInputHandler.cs) | Điểm đọc cạnh nhấn chuột dành cho buffer Stink/Slime. |
| [PlayerCombatController.cs](../../Scripts/Combat/PlayerCombatController.cs) | Nối buffer và hai blend riêng. Logic combo kiếm và Heavy giữ nguyên. |
| [PsArsenal.cs](../../Scripts/PSGameplay/PsArsenal.cs) | Quản lý một yêu cầu, thêm cue, lifecycle và hiệu ứng DOT nhẹ. |
| [PsCombatVisuals.cs](../../Scripts/PSGameplay/PsCombatVisuals.cs) | Lấy mẫu trail theo khoảng cách và dáng đạn Slime. API projectile này chỉ có hai caller gameplay là Stink và Slime qua coroutine chung. |
| [WeaponParticleEffects.cs](../../Scripts/PSGameplay/WeaponParticleEffects.cs) | Fade riêng và giới hạn pool tách biệt cho lớp hạt mới. |
| [WeaponParticles](../Combat/Resources/WeaponParticles) | Bổ sung sáu prefab **StinkCharge, StinkTrail, StinkBloom, SlimeCharge, SlimeTrail, SlimeImpact** và **SlimeSplat_Alpha.mat** cùng metadata. Material Smoke cũ của Frost được dùng lại nguyên trạng. |

Ngân sách effect cũ vẫn là **18 slot active**, và lớp mới có ngân sách riêng **9 active**, tối đa **3 instance mỗi cue**. Sáu prefab mới giới hạn **19–24 hạt mỗi hệ**. Hạt charge/trail dừng phát rồi tan khi hoàn tất; khi ngắt hoặc chết, pool clear theo vòng đời hiện có. Không có raycast mới hay collider trên hiệu ứng.

## Kết quả kiểm thử

Các bài kiểm thử chạy trong **Play Mode** trên bản sao của hai scene. Bài giữ chuột và buffer dùng chuột/bàn phím mô phỏng qua Unity Input System. Bài VFX kết xuất Game View. Các bài kiểm tra sát thương và vòng đời VFX gọi trực tiếp những mốc combat cần đo.

| Bài kiểm tra | AshenVillage_EnvironmentPreview | WhisperingForest |
| --- | --- | --- |
| Stink | Giữ chuột qua hai cooldown cho đúng ba release. Tap trong recovery và gần hết cooldown mỗi lần thêm đúng một đòn. AoE giảm 25 HP mỗi mục tiêu trong bài thử hai mục tiêu. | Cùng kết quả. |
| Slime | Giữ chuột qua hai cooldown cho đúng ba release. Tap trong recovery và gần hết cooldown mỗi lần thêm đúng một đòn. Giảm 32 HP trong fixture (8 ban đầu và bốn nhịp 6). Một splash đầu tiên, không phát lại trong DOT. | Cùng kết quả. |
| Ngắt cast | Đổi slot và chuyển quyền input xóa tap đã lưu. HitStun trước Release hủy cast, không sinh đạn muộn. | Cùng kết quả. |
| Hồi quy chung | Sáu slot, kiếm combo, Rifle, Frost và slow, Lightning, Heavy khi chọn Rifle, Block/Perfect Parry, chuyển động, chạy, nhảy và camera. Phép Magic giữ chi phí 80% mana trong fixture. | Cùng kết quả. |
| Boss ambush | Skell_Warrior và Orc spawn, áp sát, vào Attack, nhận damage từ fixture, chết, tắt agent và được dọn. | Minotaur và WereWolf qua các kiểm tra tương ứng. |
| Vòng đời VFX | Kiểm tra URP, trả effect sau khi hoàn tất, dọn khi chết và khi reload/chuyển scene. | Cùng kết quả. |

Khoảng cách đo giữa các lần bắt đầu cast khi giữ chuột là **5,000 s** cho Stink và **3,500 s** cho Slime ở cả hai scene. Mỗi tổ hợp scene và slot cho hai khoảng cách giữa ba lần Release.

Bài stress cách ly chạy **32 lần release Rifle mỗi 45 ms** để kiểm tra việc mở rộng pool không lấn ngân sách hiệu ứng cũ. Cả hai scene đạt đỉnh **6 effect active**, về **0** sau khi chờ. Tổng số slot đã cấp phát trong phép đo từ **24 lên 28**. CPU p95 của nhịp lấy mẫu cũ/mới là **1,19/1,21 ms** ở làng và **1,20/1,21 ms** ở rừng. GC p95 tương ứng **10.053/10.053 B** và **10.071/10.151 B**. Số đo này áp dụng cho fixture Rifle trong Editor. Chưa có benchmark FPS/GPU của riêng Stink/Slime hoặc Windows build.

Unity biên dịch ứng viên và chạy Play Mode. Bộ VFX chạy có kết xuất và không ghi lỗi Console từ gameplay. Bộ đầu vào chạy batch không có thiết bị đồ họa, nên thao tác mở Game View của fixture báo lỗi khởi tạo view. Lỗi đó làm cờ tổng hợp Console của riêng fixture này báo lỗi. Editor cũng ghi lỗi lập chỉ mục Quick Search ở một lượt chạy GUI. Các log giữ nguyên những thông báo này để đối chiếu. Chưa có kiểm thử người chơi thao tác trực tiếp, webcam vật lý hoặc tinh chỉnh hình ảnh tương tác ở nhiều tỷ lệ màn hình. Bài thử boss xác nhận chuyển Attack, nhận đòn và dọn dẹp; lượt này chưa xác nhận boss đánh trúng Kael. Các lượt thăm dò sớm có lỗi fixture khi lấy chỉ số enum và giữ chuột ảo sau khi Editor reset focus. Một lượt GUI dừng ở ca recovery Slime và một lượt chạy lại với Metal mất focus giữa bài giữ chuột. Lượt batch giữ Game View nhận input đã kiểm lại ca này theo thời gian từ input đến Release. Kết quả đầu vào dùng lượt đã hiệu chỉnh.

## Bằng chứng và bảo toàn

Ảnh được chụp từ Unity Game View. Bốn cặp ảnh trước/sau dùng hai bộ fixture, nên bố cục và góc nhìn có thể khác nhẹ.

| Scene | Stink | Slime |
| --- | --- | --- |
| AshenVillage_EnvironmentPreview | [Trước](../../../../Logs/Phase2E_MagicEffects/AshenVillage_EnvironmentPreview/Stink.png) · [Sau](../../../../Logs/Phase2E_Stink_Slime/AshenVillage_EnvironmentPreview/Stink.png) | [Trước](../../../../Logs/Phase2E_MagicEffects/AshenVillage_EnvironmentPreview/Slime.png) · [Sau](../../../../Logs/Phase2E_Stink_Slime/AshenVillage_EnvironmentPreview/Slime.png) |
| WhisperingForest | [Trước](../../../../Logs/Phase2E_MagicEffects/WhisperingForest/Stink.png) · [Sau](../../../../Logs/Phase2E_Stink_Slime/WhisperingForest/Stink.png) | [Trước](../../../../Logs/Phase2E_MagicEffects/WhisperingForest/Slime.png) · [Sau](../../../../Logs/Phase2E_Stink_Slime/WhisperingForest/Slime.png) |

- [Log đầu vào](../../../../Logs/Phase2E_Stink_Slime/input-and-cooldown.log) · [VFX và sát thương](../../../../Logs/Phase2E_Stink_Slime/vfx-and-damage.log) · [Combat](../../../../Logs/Phase2E_Stink_Slime/combat.log) · [Di chuyển](../../../../Logs/Phase2E_Stink_Slime/movement.log) · [Boss](../../../../Logs/Phase2E_Stink_Slime/boss.log).
- [SHA-256 ban đầu](../../../../Logs/Phase2E_Stink_Slime/baseline.sha256) · [SHA-256 bàn giao](../../../../Logs/Phase2E_Stink_Slime/delivery.sha256). Manifest ban đầu liệt kê 1.855 file trong `Assets`, `Packages` và `ProjectSettings`. 1.850 file có hash giữ nguyên, gồm tất cả scene, prefab nhân vật/boss/enemy, rig, clip, Animator Controller, environment, tài nguyên Magic Effects FREE gốc, packages và Project Settings. Năm script và bảy asset mới cùng metadata được đối chiếu byte với bản đã chạy Play Mode. Log và báo cáo được lưu riêng.
