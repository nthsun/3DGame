# SHADOW ARENA · PHASE 07.4.2 · Bật webcam trực tiếp trong Game View

Áp dụng cho `AshenVillage_EnvironmentPreview` và `WhisperingForest`.

## Cách dùng

- Nhấn **C** trong Game View để bật. Nhấn **C** lần nữa để tắt. Khi trỏ đang khóa để orbit, bấm **nút giữa chuột** hoặc **T** để hiện trỏ, rồi bấm nút webcam trên HUD. Nhấn **T** để trở về orbit.
- Nút hiển thị `WEBCAM OFF`, `CAMERA INITIALIZING`, `WEBCAM ON`, `HAND DETECTED`, `TRACKING LOST` hoặc `CAMERA ERROR`. Có thể bấm vào trạng thái đang hiện để tắt, hoặc bấm `CAMERA ERROR` để thử lại.
- HUD hiển thị tên thiết bị, hình ảnh, trạng thái nhận diện và độ tin cậy khi có tay. **Hide preview** ẩn ảnh trong khi camera tiếp tục gửi frame cho bộ nhận diện. **Show preview** hiện lại cùng luồng video. **Controls** mở lựa chọn thiết bị và hiệu chỉnh.
- Khi macOS hỏi quyền, chọn cho phép. Nếu đã từ chối, vào **System Settings → Privacy & Security → Camera**, cấp quyền cho Unity rồi thử lại. HUD chỉ báo `Camera Ready` sau khi WebCamTexture đang chạy và nhận được frame hợp lệ. Khi tắt hoặc gặp lỗi thiết bị, hệ thống dừng và giải phóng WebCamTexture.

## Kiểm tra trước thay đổi

Hai scene dùng một `WebcamCombatControl`, một `WebcamControlPanel` và một UIDocument HUD hiện có cho webcam. `WebcamCombatControl` chạy WebCamTexture và gửi frame sang Apple Vision. `HandGestureRecognizer` tiếp tục nhận diện cử chỉ và xử lý timeout. Nút cũ đã tồn tại trong HUD, nhưng hướng dẫn phụ thuộc F8/F9 và con trỏ thường bị khóa khi bắt đầu chơi.

Input Actions có binding mặc định `C → Crouch`, nhưng các script gameplay hiện tại của hai scene không dùng action Crouch. Phím C đọc cạnh nhấn và chỉ hoạt động khi Game View có focus. Các lần thử dùng `Camera.pixelHeight` để đặt con trỏ đúng vùng render của Game View, vì kích thước mà công cụ Editor báo có thể khác vùng này. [Unity Application.isFocused](https://docs.unity.cn/ScriptReference/Application-isFocused.html) · [Unity 6.6 Runtime UI event system and input handling](https://docs.unity.cn/6000.6/Documentation/Manual/UIE-Runtime-Event-System.html).

## Kết quả

66 kiểm tra đạt trong Unity 6000.6.11f1 Play Mode.

| Kiểm tra | AshenVillage Environment Preview | WhisperingForest |
| --- | --- | --- |
| Click HUD bằng chuột mô phỏng | Bật, tắt, mở Controls, ẩn và hiện lại preview. | Bật, tắt, mở Controls, ẩn và hiện lại preview. |
| Phím C mô phỏng | Bật/tắt đúng một lần mỗi lần nhấn. Giữ phím không lặp. C được bỏ qua khi Scene View có focus. | Cùng kết quả. |
| Camera vật lý | Camera MacBook Air 640×480 lên HUD. Ẩn preview vẫn nhận frame mới trên cùng stream. | Cùng thiết bị và kết quả. |
| Nhận diện từ stream vật lý | Hand Detected · Left · 62 % | Hand Detected · Left · 74 % |
| Ngắt camera | Chủ động dừng stream vật lý bằng WebCamTexture.Stop. HUD báo lỗi, dọn preview và click kết nối lại được. | Cùng kết quả. |
| Quyền macOS | Bài kiểm thử gọi nhánh xử lý quyền bị từ chối và xác nhận hướng dẫn hiện trên HUD. | Cùng kết quả. |

Thao tác click và C là input mô phỏng trong Unity Editor Play Mode. Khung hình và tín hiệu tay trong bảng đến từ webcam vật lý. Chưa thu hồi quyền camera thật trong System Settings, tháo thiết bị vật lý, thực hiện trọn bộ cử chỉ trước webcam hay thử bản build Player ở lượt này.

## File

- `WebcamCombatControl.cs` thêm C, kiểm tra focus, mở khóa con trỏ bằng nút giữa, trạng thái nút và thông báo quyền/thiết bị.
- `WebcamControlPanel.cs` cập nhật nút HUD có thể click, thông tin camera và lệnh ẩn/hiện preview.
- Đối chiếu SHA-256 cho thấy scene, prefab và script combat/targeting/AI/Animator giữ đúng nội dung trước lượt này. Hai HUD instance dùng các script cập nhật sẵn có.

[Log Play Mode](../../../../Logs/Phase07_4_2_WebcamDirect_Validation.log) · [Backup và checksum](../../../../Backups/WebcamDirect_Phase07_4_2_20261215_105115/SHA256SUMS.txt).
