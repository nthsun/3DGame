# Shadow Arena — Phase 2C Boss Ambush Prototype

**Kết quả nghiệm thu:** Hai encounter đã chạy trong Play Mode trên bản sao Unity 6000.6.11f1. Vệ Binh Cốt Giáp xuất hiện ở AshenVillage_EnvironmentPreview. Ngưu Đầu Phá Trận xuất hiện ở WhisperingForest.

## Boss và thông số

| Thông số | Vệ Binh Cốt Giáp / Skell_Warrior | Ngưu Đầu Phá Trận / Minotaur |
|---|---|---|
| Prefab | [Skell_Warrior_Ambush](../../Prefabs/Bosses/Ambush/Skell_Warrior_Ambush.prefab) | [Minotaur_Ambush](../../Prefabs/Bosses/Ambush/Minotaur_Ambush.prefab) |
| Khu kích hoạt, tâm X/Y/Z | Lối sau Cinder Gate (0, 0.09, −17) | Howling Glade (2.1, 0.30, 12) |
| Điểm đầu trong lượt kiểm tra | (−13.88, 0.04, −15.17), sau khi chiếu lên NavMesh | (−10.75, 0.31, 8.56), sau khi chiếu lên NavMesh |
| Agent type, bán kính và chiều cao | Type 0, 0,40 m, 1,76 m | Type 0, 0,64 m, 1,87 m |
| Capsule collider và Hurtbox | Ø0,80 × 1,76 m | Ø1,28 × 1,87 m |
| HP boss và sát thương mỗi đòn | 140 HP, 16 sát thương cơ sở | 180 HP, 24 sát thương cơ sở |
| Tầm đánh và cửa sổ tiếp xúc | 1,58 m, 0,42–0,54 giây | 1,85 m, 0,72–0,85 giây |
| Tốc độ Walk / Run tham chiếu | 1,65 / 3,67 m/s | 1,97 / 2,96 m/s |
| Phòng thủ của boss | Đỡ đòn hướng trước trong tư thế Block | Tập trung vào đòn bổ và nhịp hồi |

Prefab giữ Generic rig và controller riêng đã nghiệm thu ở Phase 2B. Capsule được chọn theo thân và khả năng đi qua lối hẹp. Phần hiển thị dùng bounds riêng để kiểm tra camera. Hurtbox dùng collider rắn đó và tham chiếu trực tiếp Damageable của boss. Agent điều khiển vị trí, Animator chạy in-place. Hệ số phát Walk/Run dựa trên tốc độ thực đo và giới hạn từ 0,65 đến 1,2. Attack, Hit và Death chạy ở tốc độ 1.

## Spawn và điều hướng

Mỗi scene có một root `Boss Ambush Prototype`, một tâm kích hoạt và bốn `Spawn Candidate` dùng chung cho một lần phục kích trong vòng đời scene. Director đợi Kael vào vùng kích hoạt trong lúc chơi, chiếu ứng viên lên NavMesh và kiểm tra khoảng cách tối thiểu 8 m, hình thể, tầm nhìn camera và đường đi đầy đủ. Lần dò bị bỏ qua nếu mọi điểm đều bị loại. Cinematic và bảng điều khiển Webcam chặn spawn.

Boss tái dùng EnemyMovement, EnemyDetection, BossStrike và BossAttackDefinition. Đích được kiểm tra theo chu kỳ 0,45 giây. Trước khi dùng một đường, hệ thống kiểm tra PathComplete và quét capsule dọc từng đoạn. Bước di chuyển thực tế cũng được quét. Khi đường bị chặn, boss dừng tại vị trí hợp lệ và thử lại. Đòn đánh dừng agent, lấy thời điểm tiếp xúc từ tiến độ Attack và dùng phép kiểm tra hướng, tầm và vật che có sẵn trong BossStrike. Khi HealthSystem về 0, boss chơi Death, tắt collider/agent và được dọn sau 2,5 giây.

Tại Ancient Trail, các tuyến NavMesh tới những điểm thử ban đầu hợp lệ đối với agent type 0, nhưng capsule Minotaur không vượt được các đoạn hẹp trong phép quét. Encounter cuối dùng Howling Glade. Minotaur đã chạy theo tuyến vòng qua cây với ba góc đường. Thử thêm khe 1 m trong Play Mode xác nhận capsule 1,28 m bị loại. NavMesh hiện có dùng chung từ các asset đã bake trước phase này.

## Kiểm thử Play Mode

| Hạng mục | AshenVillage_EnvironmentPreview | WhisperingForest |
|---|---|---|
| Spawn và đuổi | Spawn khuất camera, đúng NavMesh. Đường vòng qua vật cản có 5 góc. Boss thực sự chạy, đi bộ rồi dừng để vào Attack. | Spawn khuất camera, đúng NavMesh. Đường có 3 góc. Boss thực sự chạy và đi bộ qua cụm cây. Khe 1 m bị từ chối. |
| Va chạm và cửa sổ đánh | Capsule không chồng vật cản trong các lần lấy mẫu khi đuổi. Kael nhận một lần sát thương trong cú đánh thử. Tường chặn đòn. | Capsule không chồng vật cản trong các lần lấy mẫu khi đuổi. Kael nhận một lần sát thương trong cú đánh thử. Tường chặn đòn. |
| Phòng thủ và sát thương | Input mô phỏng đưa Kael vào Block. Cùng BossStrike trả Perfect Parry và Block trong các lượt đánh kiểm tra. Skell vào animation Block và giảm sát thương khi đỡ từ phía trước. | Input mô phỏng đưa Kael vào Block. Cùng BossStrike trả Perfect Parry và Block trong các lượt đánh kiểm tra. |
| Sáu vũ khí | Cả sáu phím trang bị phản hồi. Kiếm chạy overlap thật qua SwordHitbox. Rifle, Stink, Frost, Lightning và Slime dùng phương thức Release hiện có, trở về Damageable của boss. | Cả sáu phím trang bị phản hồi. Kiếm chạy overlap thật qua SwordHitbox. Năm vũ khí còn lại đi qua Release và Damageable như ở làng. |
| Death, HUD, audio và chuyển scene | Death chạy, collider/agent tắt, dọn xác, không spawn lần hai trong cùng lượt tải. Mana cập nhật. Cinematic chạy và có thể bỏ qua. Bảng Webcam tiếng Việt mở được. Hai loop audio phát, một listener và một UIDocument. Chuyển chương thành công. | Death chạy, collider/agent tắt, dọn xác, không spawn lần hai trong cùng lượt tải. Mana cập nhật. Briefing khôi phục điều khiển. Bảng Webcam tiếng Việt mở được. Hai loop audio phát, một listener và một UIDocument. Chuyển chương thành công. |

Các bài kiểm tra dùng đầu vào mô phỏng, camera và vị trí Kael được đặt có chủ đích trên bản sao. Các enemy cũ được cô lập trong phần đo boss để kiểm tra nhân quả. Phần Webcam xác nhận giao diện và lựa chọn bàn phím/chuột. Webcam vật lý, cân bằng giữa nhiều enemy cùng đánh và trượt chân khi người chơi đổi hướng tự do chưa được nghiệm thu. Hai log không ghi lỗi gameplay. Unity Editor phát một exception Quick Search khi khởi động bản sao. Trạng thái đã spawn thuộc vòng đời scene, nên tải lại scene tạo một lượt thử mới.

## Tệp bàn giao

- Script mới trong [Scripts/Boss/Ambush](../../Scripts/Boss/Ambush), gồm BossAmbush.cs, AmbushBoss.cs và AmbushClearance.cs.
- Hai prefab trong [Prefabs/Bosses/Ambush](../../Prefabs/Bosses/Ambush) và hai BossAttackDefinition trong [Settings/Bosses/Ambush](../../Settings/Bosses/Ambush).
- Hai scene được thêm riêng nhóm ambush. Kiểm tra byte cho thấy toàn bộ nội dung scene ban đầu nằm nguyên vị trí, cộng 13 bản ghi YAML và một mục root mới cho mỗi scene. MainMenu, AshenVillage production, BossArena_FallenKnight và các asset NavMesh được đối chiếu byte với bản sao.
