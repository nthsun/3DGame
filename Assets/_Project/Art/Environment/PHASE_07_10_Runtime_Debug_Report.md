# PHASE 07.10 — Runtime Debug Tools

Công cụ chẩn đoán được gắn vào HUD hiện có của `AshenVillage_EnvironmentPreview` và `WhisperingForest`. Nó theo dõi Kael và ba loại địch `Goblin_Scout`, `Skeleton_Warrior`, `Shadow_Wolf`. Hai scene dùng các script đã cập nhật. Scene, prefab, thiết lập combat, AI, animation, VFX và camera giữ nguyên dữ liệu theo đối chiếu checksum.

## Bật và sử dụng

1. Mở một trong hai scene và bấm Play. Click vào Game View rồi nhấn **F7** để bật/tắt **Runtime Diagnostics**. Nút tương đương nằm trong **Controls**. Debug khởi đầu ở trạng thái tắt. Có thể đóng Controls để tiếp tục chơi và giữ debug trên HUD.
2. Bật webcam bằng **C**, chọn **Webcam Hand Control** để thử di chuyển. **Runtime Diagnostics** là bảng theo dõi độc lập với chế độ **Webcam Debug** vốn duy trì input bàn phím và chuột.
3. Đọc lần lượt trạng thái camera và số bàn tay Vision trả ở mẫu cuối, tracking/confidence/profile/tư thế riêng từng tay, điều kiện di chuyển tay trái, `HandMove`, `KaelInput` và `KaelMotor`. Bảng hiện lý do đầu tiên chặn ở từng tầng, trạng thái focus/Controls và frame motor thực sự lấy mẫu. Dịch chuyển yêu cầu, dịch chuyển thực tế và `CollisionFlags` giúp phân biệt input đã tới motor với bị vật cản giữ lại.
4. Mở **Console** và lọc `Runtime Debug`. Tóm tắt một đòn được ghi khi đòn hoàn tất hoặc bị ngắt. Dòng tóm tắt mang scene, thời điểm unscaled, frame và mã đòn. Dòng mục tiêu ghi tên, mã instance Unity, khoảng cách, phe, kết quả, HP trước/sau và damage đã trừ. Unity 6000.6 dùng `EntityId` cho đối tượng runtime. [Tài liệu Unity 6.6 về EntityId](https://docs.unity.com/en-us/engine/6000.6/manual/scripting/get-started/instanceid-to-entityid-migration).

### Diễn giải kết quả combat

| Bản ghi | Ý nghĩa |
| --- | --- |
| `No active hitbox` | Đòn chưa chạy truy vấn hitbox. Xem lý do kết thúc. Shadow Step là kỹ năng di chuyển. |
| `Missed` | Đã chạy truy vấn nhưng trượt, ngoài tầm kiếm hoặc ngoài hình nón của kỹ năng. Nếu chưa có mục tiêu hợp lệ, bản ghi để trống danh tính mục tiêu. |
| `Ignored` | Collider thiếu Hurtbox hợp lệ, mục tiêu cùng phe, trung lập, đã chết hoặc bị loại bởi kiểm tra đối tượng. |
| `Blocked` | Hình học chặn đòn hoặc mục tiêu đỡ đòn. Đọc damage thực tế để phân biệt chặn hoàn toàn với giảm damage. |
| `Hit` / `Killed` | Đọc HP trước/sau, kết quả `Changed`, `EnemyHealth` đã nhận `Changed` và/hoặc `Resolved`, cùng trạng thái AI trước/sau. Khi HP về 0 hoặc AI đã Dead, bản ghi thêm collider còn hoạt động và trạng thái `NavMeshAgent`. |
| Yêu cầu damage không trả về | Đã bắt đầu xử lý hit nhưng chưa nhận kết quả. Debug ghi các mốc đã đi qua ở frame sau, trong khi lỗi gameplay gốc vẫn xuất hiện trong Console. |

Số overlap là tổng collider thô từ các truy vấn thực sự của đòn, có thể gặp lại cùng collider qua nhiều mẫu. Chi tiết mục tiêu được gộp trong bản ghi đòn. Các actor ngoài phạm vi chỉ xuất hiện trong số đếm tổng hợp. HUD cập nhật theo frame khi bật. Console ghi chuyển trạng thái input tối đa bốn lần mỗi giây và ghi theo từng đòn combat.

## File đã thay đổi

| File | Điểm quan sát được thêm |
| --- | --- |
| `Scripts/Input/HandControl/WebcamCombatControl.cs` | Trạng thái camera/mode và lý do chặn vector tay. |
| `Scripts/Input/HandControl/HandGestureRecognizer.cs` | Tư thế tay và lý do lọc di chuyển. |
| `Scripts/Input/HandControl/WebcamControlPanel.cs` | HUD debug và nút bật/tắt, cùng phím F7. |
| `Scripts/Character/KaelMotor.cs` | Bản sao vector `KaelInput` tại thời điểm motor đọc, vector sau clamp và kết quả di chuyển. |
| `Scripts/Combat/PlayerCombatController.cs` | Đánh dấu bắt đầu, kết thúc hoặc ngắt từng swing. |
| `Scripts/Combat/SwordHitbox.cs` | Quan sát truy vấn thực tế, nguyên nhân loại mục tiêu và kết quả `Receive()`. |
| `Scripts/Combat/KaelShadowSkills.cs` | Quan sát cast, truy vấn Slash/Burst và lý do Step không gây damage. |
| `Scripts/Combat/HealthSystem.cs` | Ghi phát `Changed` cho hit đang theo dõi. |
| `Scripts/Enemy/EnemyHealth.cs` | Ghi việc nhận sự kiện HP và `Resolved`. |

File mới dưới `Assets/_Project`: `Scripts/Core/RuntimeDiagnostics.cs` và metadata Unity, cùng báo cáo này. Bộ kiểm thử nằm trong bản sao cô lập.

## Kiểm thử

- **Compile:** Unity 6000.6.11f1 biên dịch và vào Play Mode trên bản sao.
- **Cả hai scene:** 52 kiểm tra đạt. Điều khiển qua Input System mô phỏng, đòn chạy qua các component và truy vấn vật lý của game trong Play Mode.
- **Gameplay:** Cùng một đòn Light trên Goblin trừ **22 HP** khi debug tắt và khi bật. Xác nhận tường chặn, mục tiêu cùng phe bị bỏ qua, Guard giảm sát thương, trượt trống, Heavy, Shadow Slash và đòn kết liễu từng loại địch. Ba fixture kết liễu được đưa về 1 HP trước đòn đánh, sau đó HP về 0, AI Dead, collider và agent tắt. F7 tắt debug cũng dừng ghi log cho đòn tiếp theo.
- **Webcam vật lý:** Camera MacBook Air thật gửi hình 640×480 trong cả hai scene. HUD hiển thị được luồng ảnh, trạng thái Connected/Disconnected, lý do mode bàn phím không phát vector tay và lý do Controls chặn input trong Hand Control. Lượt cuối không ghi nhận bàn tay trong cửa sổ đo. Một lượt Play Mode trước đó của cùng công cụ ghi nhận bàn tay thật ở WhisperingForest. Các lượt này chưa xác nhận di chuyển bằng cử chỉ tay thật.
- **Còn mở:** Chưa xác định nguyên nhân lỗi gameplay của phiên người chơi cụ thể. Camera thật được kiểm tra độc lập với input mô phỏng. Chưa nghiệm thu di chuyển bằng tay đã hiệu chỉnh hoặc thao tác chiến đấu bằng cử chỉ trong lượt này. Chưa chạy bản build standalone.

### Mẫu log từ Play Mode

```text
[0710 HUD] AshenVillage_EnvironmentPreview · Runtime diagnostics [F7] | Disconnected / KeyboardMouse / Camera Off | Focus True · Controls closed | Vision observations (last frame): 0 · Left movement gate: left hand not tracked | Left · untracked · 0 % · profile missing · none | Right · untracked · 0 % · profile missing · none | HandMove (0.00, 0.00) · KaelInput (0.00, +1.00) · KaelMotor (0.00, +1.00) | Gesture — | Motor frame 173 · planar world delta requested (0.000, 0.056) · actual (0.000, 0.056) m · Below | No attacks recorded. · details in Console
[Runtime Debug · Combat] AshenVillage_EnvironmentPreview · #6 t=2.030s frame=591 · Light Light 1 · Killed
Goblin_Scout(Clone) #29370:2816 · t=2.069s · Killed · Hurtbox true · 0.96 m · Player → Enemy · HP 1→0 · actual damage=1 · Changed=dispatched · EnemyHealth Changed=True/Resolved=True · AI Attack→Dead · entered Dead=True · colliders active=0/1 · NavMeshAgent=disabled
```

PHASE 07.10 — IMPLEMENT DEBUG INSTRUMENTATION ONLY.
