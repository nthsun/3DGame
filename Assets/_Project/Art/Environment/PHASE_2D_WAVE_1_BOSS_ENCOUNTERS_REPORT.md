# SHADOW ARENA — Phase 2D, Đợt 1

Đợt 1 bổ sung Đồ Tể Tro Tàn (Orc) ở Ashen Village và Lang Vương Rừng Thẳm (WereWolf) ở Whispering Forest. Hai encounter Phase 2C vẫn có mặt. Mỗi scene có hai encounter phục kích, trên mục tiêu năm encounter của Phase 2D. Hai model mới đã được kiểm tra rig và có bảy clip tương thích trên mỗi model.

## Encounter và thông số

| Scene | Encounter đã có | Encounter mới và hành vi | NavMeshAgent và CapsuleCollider |
| --- | --- | --- | --- |
| AshenVillage_EnvironmentPreview | Vệ Binh Cốt Giáp (Skell_Warrior) | Orc có 175 HP, đòn quét 23 sát thương, tầm 1,92 m. Đổi màu báo hiệu, phát clip Attack ở tốc độ ×0,62. Cửa sổ hit từ 0,26–0,42 giây trên clip, tương đương khoảng 0,42–0,68 giây thực. Hồi 0,70 giây. | Bán kính 0,58 m, cao 1,80 m. Tốc độ đi/chạy 1,65/3,31 m/s. |
| WhisperingForest | Ngưu Đầu Phá Trận (Minotaur) | WereWolf có 155 HP, đòn vồ 19 sát thương, tầm 1,70 m. Vồ với tốc độ tối đa 4,8 m/s trước cửa sổ hit từ 0,42–0,56 giây, kiểm tra vật cản từng bước. Trong 0,95 giây hồi đòn, lùi về phía sau đến 2,5 m nếu tuyến phù hợp. | Bán kính 0,51 m, cao 1,95 m. Tốc độ đi/chạy 1,97/4,14 m/s. |

Orc có bốn điểm phục kích quanh sân giao chiến. Vị trí Unity chọn trong lần chạy ghi bằng chứng là (15,50; 0,04; 17,00), trên tuyến PathComplete có sáu góc. WereWolf có bốn điểm quanh phía tây đền trong rừng. Vị trí được chọn là (−18,95; 0,82; 17,65), trên tuyến PathComplete có bốn góc. Hai lần spawn đều cách Kael hơn 7,5 m và nằm ngoài vùng thấy của camera. Kiểm tra capsule cũng loại được đoạn hẹp hơn đường kính boss. Các scene dùng NavMesh đã bake sẵn.

Hệ thống Boss Ambush giới hạn một boss mới trong mỗi scene, kể cả khi người chơi đi vào vùng encounter thứ hai. EnemyMovement, BossStrike, Hurtbox, Damageable và HealthSystem vẫn xử lý di chuyển và sát thương. Encounter đã hạ được ghi nhận theo scene và mã encounter trong WorldTravelState. Dữ liệu này tồn tại khi tải lại hoặc chuyển scene trong cùng phiên và được xóa theo luồng bắt đầu lượt chơi mới hiện có.

## Rig và animation

| Model | Generic Avatar và skin | Clip và hướng chuyển động |
| --- | --- | --- |
| Orc | Avatar hợp lệ, 34 xương, root `spine`. 2.170 đỉnh sau import, tổng weight 1 trên mỗi đỉnh; sai lệch bind pose tối đa gần 0,000001 m. Bounds cao khoảng 1,91 m. | Idle, Walk, Run, Attack, Block, Hit, Death. Đòn Attack retarget từ `1H_Melee_Attack_Slice_Horizontal`. |
| WereWolf | Avatar hợp lệ, 60 xương, root `spine.006`. 3.380 đỉnh sau import, tổng weight 1 trên mỗi đỉnh; sai lệch bind pose tối đa gần 0,000002 m. Bounds cao khoảng 2,07 m. | Idle, Walk, Run, Attack, Block, Hit, Death. Đòn Attack retarget từ `1H_Melee_Attack_Slice_Diagonal`. Hai xương gót lá được căn lại trên bản xuất để giữ đúng bind pose trong Unity. |

Clip nguồn nằm trong KayKit Skeletons CC0 đã có sẵn. Cả hai controller dùng animation in-place. Unity Animation Preview đã lấy mẫu mesh biến dạng và chuyển trạng thái trên hai rig; Play Mode kiểm tra tiếp chuyển động truy đuổi và chiến đấu. Tốc độ agent được hiệu chỉnh theo bước chân; còn trượt nhẹ khi chạy nhanh hoặc đổi hướng. WereWolf dùng clip đánh chéo tương thích với rig và chuyển động vồ từ controller gameplay.

## Thay đổi

- Thêm `Assets/_Project/Art/Characters/Bosses/RigValidation/{Orc,WereWolf}_RigValidation.fbx`.
- Thêm `Assets/_Project/Art/Characters/Bosses/AnimationValidation/{Orc,WereWolf}/`, mỗi thư mục có bảy clip và một `Boss.controller`.
- Thêm `Assets/_Project/Prefabs/Bosses/Ambush/{Orc,WereWolf}_Ambush.prefab` và `Assets/_Project/Settings/Bosses/Ambush/{Orc,WereWolf}_Strike.asset`.
- Mở rộng `Assets/_Project/Scripts/Boss/Ambush/BossAmbush.cs` để phân quyền spawn và ghi hoàn thành; bổ sung tùy chọn báo hiệu, vồ và lùi trong `AmbushBoss.cs`; bổ sung trạng thái encounter vào `Assets/_Project/Scripts/SceneManagement/WorldTravelState.cs`.
- Thêm riêng các đối tượng encounter và điểm spawn vào hai scene mục tiêu. Toàn bộ block YAML có sẵn trong hai scene được đối chiếu nguyên byte. So sánh byte các prefab boss Phase 2C, NavMesh và scene được bảo vệ. Thư mục dự án không có Git metadata để chạy Git diff.

## Kiểm thử

Unity 6000.6.11f1 biên dịch và chạy Play Mode trên bản sao dự án trước khi chép lại đúng các file đã kiểm tra. Tổng cộng bốn boss đã chạy trong Play Mode. Kịch bản dùng input bàn phím mô phỏng, camera thật trong scene, NavMesh và collider thật. Một số phép kiểm tra gọi điểm bắt đầu kỹ năng hiện có để đo riêng đường sát thương, cửa sổ đòn và kết quả phòng thủ.

| Lượt | Kết quả |
| --- | --- |
| Ashen Village — Orc | 50 kiểm tra đạt. Báo hiệu trước đòn quét, truy đuổi, đòn trúng một lần, vật cản chặn đòn, sáu vũ khí giảm HP, Dead và dọn xác, chặn encounter thứ hai khi còn boss, tải lại vẫn giữ trạng thái đã hạ. |
| Whispering Forest — WereWolf | 48 kiểm tra đạt. Vồ và lùi trong Play Mode, truy đuổi, đòn trúng một lần, vật cản chặn đòn, sáu vũ khí giảm HP, Dead và dọn xác, chặn encounter thứ hai khi còn boss, tải lại vẫn giữ trạng thái đã hạ. |
| Ashen Village — Skell_Warrior | 46 kiểm tra hồi quy đạt. Spawn khuất, PathComplete với năm góc, tấn công, nhận sát thương, Death, điều hướng sang chương còn lại. |
| Whispering Forest — Minotaur | 41 kiểm tra hồi quy đạt. Spawn khuất, PathComplete với ba góc, khe hẹp không lọt capsule, tấn công, nhận sát thương, Death, điều hướng sang chương còn lại. |

Kiểm tra chung xác nhận Block và Perfect Parry, phím 1–6, HP/Mana, panel Webcam tiếng Việt, cinematic chặn spawn, hai vòng audio đang chạy và chỉ một HUD/AudioListener. Camera vật lý, thao tác thủ công bằng người chơi và chất lượng âm thanh qua tai nghe chưa được kiểm tra. Các tuyến đã thử đi qua được; phạm vi kiểm tra tập trung quanh khu giao chiến được chọn.

Một lượt WereWolf ban đầu đo trạng thái Death và panel quá sớm. Lượt cuối đợi cập nhật Animator/UI rồi kiểm tra hết kịch bản, giữ nguyên mã gameplay giữa hai lượt. Bản sao Unity ghi ngoại lệ Quick Search của Editor khi lập chỉ mục; kịch bản Play Mode không ghi lỗi gameplay.

Bằng chứng lưu trong `Logs/Phase2D_Wave1/`, gồm bốn log đã lọc và hai ảnh thực tế từ Game View.

Đợt 1 kết thúc với hai encounter phục kích trên mỗi scene. Đợt 2 chờ phê duyệt.
