# SHADOW ARENA · PHASE 07.5 · Hand tracking và điều khiển Kael

Phạm vi là `AshenVillage_EnvironmentPreview` và `WhisperingForest`.

## Backend và dữ liệu

Dự án đã có một bộ nhận diện landmark cục bộ. `WebCamTexture` cung cấp ảnh, plugin `libShadowArenaHandVision.dylib` chạy Apple Vision/AVFoundation. Audit không tìm thấy MediaPipe trong Assets hoặc Packages. Lượt này dùng lại plugin macOS 12+ arm64/x86_64 và giữ đường camera, permissions và inference hiện có. Vision thuộc Apple SDK, dùng theo Xcode and Apple SDKs Agreement. Đường xử lý nằm trên máy và không gửi hình lên cloud. Đã thử Unity 6.6 Editor trên macOS. Chưa xây bản Player ở lượt này. Windows dùng bàn phím và chuột vì dự án chưa có backend tracking cho Windows. [Apple Vision](https://developer.apple.com/documentation/vision/vndetecthumanhandposerequest) · [Giấy phép Xcode và Apple SDK](https://www.apple.com/legal/sla/docs/xcode.pdf).

Mỗi bàn tay cung cấp 21 joint với tọa độ ảnh chuẩn hóa X/Y, confidence từng điểm, handedness và tuổi mẫu. Apple Vision API hiện tại xuất điểm 2D, nên **Z từng khớp chưa khả dụng**. Shadow Slash sử dụng tăng kích thước biểu kiến của lòng bàn tay để nhận diện động tác đẩy. HUD dùng wrist và bốn điểm cho mỗi ngón, lọc confidence thấp, làm mượt tọa độ rồi vẽ các đường nối theo hình ảnh webcam đã xoay/căn lại. Vision nhận tối đa hai bàn tay, chọn mẫu tin cậy cho từng vai trò trái/phải. Điểm rời khung hình hoặc dưới ngưỡng sẽ mất hiệu lực theo timeout 0,30 s.

## Cách sử dụng

1. Mở một trong hai scene và bấm Play. Bấm **C** hoặc nút webcam trên HUD. Nếu đang khóa trỏ, bấm **T** hoặc nút giữa chuột để hiện trỏ.
2. Mở **Controls**. **Webcam Debug** vẽ lên hình ảnh camera và giữ gameplay bàn phím/chuột. **Webcam Hand Control** chọn tay làm nguồn gameplay. **Keyboard & Mouse** trả input về chuột và bàn phím. **Show landmarks** bật thêm lớp chẩn đoán trong khi dùng Hand Control. HUD hiển thị bên tay, số joint tin cậy trên 21, confidence, FPS nhận diện, độ trễ, cử chỉ và lệnh hiện tại.
3. Dùng **Calibrate left · movement** và **Calibrate right · combat** riêng. Cho lòng bàn tay mở ở giữa khoảng một giây, rồi đưa tay sang trái, phải, lên và xuống trong gần ba giây. Chọn **Low**, **Medium** hoặc **High** rồi bấm **Back to game**.
4. **Tay trái** mở để di chuyển theo vị trí trên preview. Ở giữa là vùng chết, đưa xa hơn để chạy, có thể đi chéo. Hướng đi dùng mặt phẳng camera của Kael. Chỉ giơ ngón trỏ trái và giữ trên mục tiêu khoảng 0,20 s để chọn qua camera raycast. HUD hiện tên và HP. Kael xoay dần về phía mục tiêu khi đứng, rồi ưu tiên hướng đó lúc ra đòn. Mục tiêu bị bỏ chọn khi chết.
5. **Tay phải** nắm để Block, mở để thả. Vung ngang trái/phải để Light và lặp cử chỉ đúng cửa sổ nối combo cho Light 1 → 2 → 3. Vung nhanh dùng Heavy. Đẩy lòng bàn tay về ống kính dùng Shadow Slash. Giơ và giữ lòng bàn tay để yêu cầu Shadow Burst. Burst vẫn đòi đủ ba nhịp kiếm gây sát thương.
6. Khi mất tay, input tương ứng dừng và Block tự nhả. Khi camera lỗi hoặc tắt, hệ thống trở về Keyboard & Mouse. Cả hai tay cần profile riêng để gửi lệnh. Có thể xem preview và skeleton ngay cả khi chưa hiệu chỉnh.

## Kiểm thử

Unity 6000.6.11f1 Play Mode ghi nhận 77 kiểm tra tự động đạt.

| Loại | AshenVillage Environment Preview | WhisperingForest |
| --- | --- | --- |
| Camera vật lý | Camera MacBook Air 640×480. 21/21 điểm tay trái được vẽ, confidence 84%, 15,0 FPS và 12 ms trong lượt cuối. Một lượt camera trước đó cũng trả 21/21 điểm nhãn tay phải. | Camera MacBook Air 640×480. 21/21 điểm tay trái được vẽ, confidence 68%, 15,0 FPS và 12 ms trong lượt cuối. |
| Video trực tiếp → movement | Xác nhận Kael di chuyển thực trong Play Mode khi luồng camera thật đẩy trục di chuyển khác 0. | Xác nhận cùng đường camera thật → hand input → CharacterController. |
| Tự động trong Play Mode | Hai chế độ HUD, trả keyboard, dead zone, đi chéo/chạy, CharacterController dịch chuyển và dừng sau timeout. Raycast trúng collider mục tiêu, Kael xoay và tự bỏ chọn khi mục tiêu chết. | Cùng bộ kiểm tra. |
| Landmark tổng hợp | Hai hướng vung tay, vung nhanh, một sự kiện cho một swipe, Block/thả/mất tay, combo Light 1/2/3, Slash và gating Burst qua hệ thống thực. | Cùng bộ kiểm tra. |

**Human Gesture Tests.** Tách riêng với camera vật lý và landmark tổng hợp. Lượt đo camera thật khởi tạo tâm hiệu chỉnh từ một mẫu lòng bàn tay trái thật, sau đó để video thật điều khiển Kael. Hai scene ghi nhận movement khác 0 và CharacterController dịch chuyển. Chưa có người chơi thực hiện toàn bộ quy trình hiệu chỉnh và các cử chỉ theo kịch bản để xác nhận độ tiện dụng hoặc handedness so với bàn tay họ chủ động giơ.

FPS là tần số nhận kết quả inference, không phải FPS Game View. Độ trễ là thời gian từ lúc Unity nhận frame để đưa vào bộ xử lý đến khi áp dụng kết quả trong gameplay/HUD, chưa đo độ trễ của cảm biến hoặc màn hình. Lượt Play Mode tự động dùng bước thời gian gameplay cố định, nên khoảng cách dịch chuyển chỉ dùng để xác nhận có movement, không dùng để suy ra tốc độ thực. Camera thật và landmark tổng hợp được chạy thành các bước riêng. Dữ liệu tổng hợp chỉ xuất hiện trong bộ kiểm thử trên bản sao, không được đưa vào runtime bàn giao.

## File cập nhật

- `WebcamCombatControl.cs` và `HandGestureRecognizer.cs` quản lý ba chế độ, hai vai trò tay, hiệu chỉnh, lọc confidence, chuyển đổi chuyển động và an toàn khi mất tracking.
- `WebcamControlPanel.cs` và `HandLandmarkOverlay.cs` hiển thị video, skeleton, trạng thái, FPS, độ trễ và lệnh.
- `KaelInput.cs`, `CombatInputHandler.cs` và `CombatTargeting.cs` nối input tay vào movement, combo, skill và raycast đã có.
- Bản kê SHA-256 đối chiếu các scene, prefab, plugin native, asset damage/cooldown và code ngoài phạm vi với bản trước khi đổi.

**Nghiệm thu còn mở.** Z từng khớp cần backend có hỗ trợ depth. Luồng điều khiển từ camera thật đã được xác minh cho di chuyển. Cần một phiên có người chơi để xác nhận từng cử chỉ chiến đấu, chọn mục tiêu và hiệu chỉnh bằng HUD từ đầu đến cuối.

[Log kiểm thử](../../../../Logs/Phase07_5_HandTrackingCharacterControl_Validation.log) · [Backup trước khi sửa](../../../../Backups/HandControl_Phase07_5_20261215_110650/SHA256SUMS.txt).
