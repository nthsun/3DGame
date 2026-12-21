# PHASE 08.5A — Kiểm kê và tích hợp PS Hand Tracking

## Hệ thống nguồn đã xác minh

PS tại `/Users/nguyenthihoa/Downloads/PS` chứa `HandTracking/hand_tracking.py`, `requirements.txt`, `hand_landmarker.task`, `Assets/Scripts/HandGesture/HandGestureController.cs` và `HandGestureBridge.cs`. Script nguồn là điểm mở camera, còn các lớp C# nguồn phục vụ Player PS. Lịch sử Terminal có `python HandTracking/hand_tracking.py` và lệnh tuyệt đối dưới đây:

```bash
python3 /Users/nguyenthihoa/Downloads/PS/HandTracking/hand_tracking.py
```

Trong môi trường Anaconda đã kiểm tra, interpreter là `/opt/anaconda3/bin/python3`, Python **3.14.6**, OpenCV **5.1.0**, MediaPipe **1.3.0**, NumPy **2.4.6**. `requirements.txt` ghim `opencv-contrib-python==5.1.0.95`, `mediapipe==1.3.0` và `numpy==2.4.6`. Cả `opencv-python` và `opencv-contrib-python` cùng xuất hiện trong metadata môi trường, còn `import cv2` hoạt động với cấu hình đang có. Lượt này giữ môi trường nguyên trạng.

Model cục bộ là MediaPipe Hand Landmarker **float16/1**, file `hand_landmarker.task` có SHA-256 `fbc2a30080c3c557093b5ddfc334698132eb341044ccee322ccf8bcf3607cde1`. OpenCV dùng `VideoCapture(0)`, yêu cầu **1280×720**, lật ảnh ngang và chuyển BGR sang RGB. MediaPipe chạy chế độ VIDEO với timestamp đơn điệu, một bàn tay, các ngưỡng phát hiện, hiện diện và theo dõi đều là **0,5**. 1280×720 là độ phân giải yêu cầu của mã nguồn, không phải số đo phần cứng trong phase này.

| Cử chỉ nguồn | Gói gửi sang Unity | Hành động hiện tại trên Kael |
|---|---|---|
| Mở lòng bàn tay | `h/v` từ landmark 9, tâm 0,5, dead zone 0,15 | Di chuyển theo camera qua KaelInput và KaelMotor |
| Nắm tay | `fire=true` | Giữ tấn công theo slot đang chọn, qua CombatInputHandler |
| Chỉ ngón trỏ | `skill=true` | Cạnh nhấn mới yêu cầu Magic theo luật mana và combat hiện có |
| Cử chỉ khác hoặc không có tay | Trục 0, cờ false | Dừng chuyển động và nhả lệnh đánh |

Bộ phân loại so sánh trục Y ở đầu ngón và khớp PIP của bốn ngón, dùng chính thuật toán PS. TCP **127.0.0.1:5055** truyền JSON theo dòng, đúng bốn trường, ví dụ:

```json
{"h":0.4,"v":-0.2,"fire":false,"skill":false}
```

## Cách chạy với SHADOW ARENA

1. Mở `AshenVillage_EnvironmentPreview` hoặc `WhisperingForest` và vào Play Mode.
2. Trong Game View, nhấn **F6** hoặc chọn nút PS Webcam. Unity bắt đầu nghe trên loopback và giải phóng camera native nếu đang dùng.
3. Chạy lệnh dưới đây. Launcher dùng script và model ngay trong PS. Có thể dùng `PS_HAND_PYTHON` để chỉ định interpreter sẵn có hoặc `--source` nếu PS ở đường dẫn khác.
4. Sau khi cửa sổ OpenCV mở, đưa focus về Game View và đóng bảng Controls để cho phép input. Khi dừng, nhấn `q` trong cửa sổ OpenCV hoặc Ctrl+C tại Terminal. Tắt listener bằng F6.

```bash
cd /Users/nguyenthihoa/3DGame
bash Tools/PSHandTracking/run.sh
```

Xác minh thư viện và load model mà không mở camera:

```bash
bash Tools/PSHandTracking/run.sh --check
```

## Tích hợp và phạm vi

- `Tools/PSHandTracking/run.sh` và `launch.py` mở entry point PS bằng interpreter đã kiểm tra. Launcher kiểm tra model cục bộ trước khi chạy và kết nối listener trước khi xin mở camera. Nếu mất kết nối, nó thoát để giải phóng camera. Script, model, requirements và các thư viện tiếp tục nằm tại nguồn; không sao chép hoặc cài lại.
- `PsHandInput.cs` tiếp tục xử lý wire format 5055 và cung cấp trạng thái client. `PsArsenal.cs`, `KaelInput.cs` và `CombatInputHandler.cs` trao quyền input cho PS khi có mẫu mới. Sau 0,35 giây không có mẫu hoặc khi socket đóng, quay lại chuột/phím, xóa lệnh đệm và yêu cầu nhả chuột đang giữ hoặc có mẫu trung tính trước khi đánh lại từ nguồn tương ứng. Mẫu vẫn có thể đến khi mất focus hoặc mở Controls, nhưng gameplay tạm ngừng tiếp nhận.
- `WebcamCombatControl.cs` giữ Apple Vision và quản lý lựa chọn nguồn. `HandCameraLease.cs` và launcher dùng chung khóa advisory macOS, kể cả khoảng thời gian giữa lúc đóng listener và Python giải phóng thiết bị. Dùng launcher khi kết nối với SHADOW ARENA để tham gia cơ chế khóa. Lệnh PS gốc ở trên phục vụ đối chiếu và chạy PS riêng.
- Giao thức PS không chứa ảnh, landmark hoặc confidence. Preview PS nằm trong cửa sổ OpenCV. Preview trong Game View vẫn thuộc backend Apple Vision và không hiển thị video PS.
- Hai scene đã có component cần thiết nên không cần sửa file scene. PS, scene ngoài phạm vi, rig, animation, sáu slot, sát thương và combat state giữ nguyên. Backup mã cũ tại `Backups/Phase08_5A_PS_Hand_Tracking_20261215_160431/`.

## Kiểm thử

| Phép thử | AshenVillage Environment Preview | Whispering Forest |
|---|---|---|
| Unity biên dịch, Python gửi JSON mẫu, KaelInput và KaelMotor nhận vector | Đạt | Đạt |
| Bàn phím hoạt động khi chờ và sau timeout, các slot Rifle, Lightning và Slime chọn được | Đạt | Đạt |
| Controls tạm dừng input, `fire` vào combat, không đánh lặp do giữ chuột khi đứt luồng | Đạt | Đạt |
| Cạnh nhấn `skill=true` đi qua combat, kích hoạt Magic và tiêu mana | Đạt | Đạt |
| EOF, bật/tắt F6, yêu cầu mẫu trung tính khi tái kết nối | Đạt | Đạt |
| Khóa macOS giữa Unity và Python mà không mở camera | Đạt | Đạt |

`run.sh --check` nạp được model. Kiểm thử stub riêng chạy đúng entry point PS với camera index 0 mô phỏng không khả dụng, in `Cannot open webcam!` và đóng TCP. Log Unity có exception QuickSearch của Editor trên bản sao tạm đã xuất hiện ở các phase trước. Không có lỗi biên dịch trong các ca kiểm thử.

Chưa có thiết bị để xác minh quyền camera, khung hình thật, landmark thật hoặc thao tác bằng tay thật. Không có kiểm thử webcam vật lý hoặc Manual Gameplay Verification trong phase này. Các log kiểm thử tự động nằm trong `/private/tmp/shadow-arena-phase08.ky1Zui/` với tiền tố `phase085-`.
