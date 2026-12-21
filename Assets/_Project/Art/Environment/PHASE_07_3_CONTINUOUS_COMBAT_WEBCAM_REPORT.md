# SHADOW ARENA · PHASE 07.3 · Continuous Combat và Webcam Hand Control

## Phạm vi và cách dùng

Hai scene cập nhật là [AshenVillage_EnvironmentPreview](../../Scenes/AshenVillage_EnvironmentPreview.unity) và [WhisperingForest](../../Scenes/WhisperingForest.unity). Mở một scene và bấm Play. Giữ chuột trái để lặp Light 1 → 2 → 3. Giữ chuột phải để lặp Heavy. F8 mở Combat controls. Chọn camera, bật Webcam Hand Control, cấp quyền macOS nếu được hỏi và chọn Calibrate. Giữ lòng bàn tay mở ở tâm rồi di chuyển sang trái, phải và lên cao theo hướng dẫn. F8 hoặc Back to game đóng Settings. Tab bật/tắt chọn mục tiêu. WASD và chuột giữ di chuyển và orbit. E và Left Alt lần lượt dùng Shadow Step và Dodge trong chế độ webcam.

Audit xác nhận hai scene dùng chung Kael_Player, Animator, SwordHitbox, CombatInputHandler, PlayerCombatController, VFX, HealthSystem, EnemyController và HUD từ PHASE 07 và 07.2. Trước phase này chuột chỉ bắt cạnh nhấn. Bản sao lưu lưu scene và code cũ trước khi sửa.

## Nhịp combat

| Hạng mục | Mặc định |
| --- | --- |
| Light 1 → 2 → 3 | 0,65 / 0,70 / 0,77 giây. Chuyển từng đòn qua BeginAttack, khởi tạo hitbox và VFX đúng một lần. Giữ LMB thì nối đòn. Thả nút không tự mở chuỗi mới. |
| Light interval và recovery | Khoảng tối thiểu giữa hai lần bắt đầu là 0,60 giây. Các clip hiện tại dài hơn giá trị này. Sau Light 3 nghỉ ít nhất 0,27 giây. Từ Light 1 đến Light 1 kế tiếp khoảng 2,39 giây. |
| Buffer | Một cạnh nhấn hợp lệ từ 0,12 giây trước ComboStart tới ComboEnd được lưu cho đúng một đòn nối. Heavy có thể lưu một lần khi gần cuối đòn hoặc gần hết recovery. |
| Heavy | Clip 1,14 giây, recovery cũ 0,34 giây, khoảng tối thiểu giữa hai lần bắt đầu là 1,55 giây. Hai nút cùng giữ ưu tiên Heavy. Thả RMB dừng yêu cầu lặp. |
| State và cancel | Đòn đang chạy kết thúc theo luật animation hiện có. Mặc định Block, Dodge hoặc yêu cầu Jump ngăn nối combo tại ranh giới. HitStun và Death giữ hành vi ngắt cũ. Đổi nguồn input hoặc mở Settings xóa buffer cũ. |
| Inspector | Continuous Attacks, Light Attack Interval, Combo Buffer Window, Combo Recovery, Heavy Repeat Interval và Defense Prevents Combo trên instance PlayerCombatController. |

Giữ damage Light 22 / 26 / 32, Heavy 55, Shadow Slash 35 và Shadow Burst 68. Cooldown Q/E/R giữ 5 / 4 / 12 giây. Burst vẫn cần ba nhịp kiếm gây sát thương. HP, hit window, kiểm tra tường, parry, i-frame, VFX và thông số enemy giữ nguyên.

## Webcam, hiệu chỉnh và gesture

Backend dùng framework Apple Vision VNDetectHumanHandPoseRequest qua một dylib tự viết. Plugin universal arm64/x86_64 dùng API hệ thống macOS 12+, chỉ import vào macOS Editor/Standalone. Unity xử lý frame cục bộ trên một tác vụ suy luận mỗi lúc. Game không ghi video và không gửi frame lên mạng. Không dùng MediaPipe, package ngoài hoặc asset trả phí. Apple Vision và công cụ build thuộc điều khoản Apple SDK, chỉ dylib cầu nối của dự án được đóng vào ứng dụng. Windows và các nền tảng khác dùng Keyboard & Mouse. [Apple Vision](https://developer.apple.com/documentation/vision/vndetecthumanhandposerequest?language=objc) · [Xcode và Apple SDKs](https://www.apple.com/legal/sla/docs/xcode.pdf) · [Unity 6.6 Native Plug-ins](https://docs.unity.cn/6000.6/Documentation/Manual/plug-ins-for-desktop.html).

| Cử chỉ | Lệnh |
| --- | --- |
| Vung sang phải hoặc sang trái | Một yêu cầu Light. Kiểm tra hướng ngang, biên độ và vận tốc. |
| Vung nhanh vượt ngưỡng cao | Một yêu cầu Heavy. Debounce cho tới khi tay chậm lại. |
| Nắm/mở bàn tay | Giữ hoặc thả Block. Nắm ổn định khoảng 0,12 giây. |
| Đẩy lòng bàn tay tới ống kính | Shadow Slash. Dùng thay đổi kích thước lòng bàn tay khi cổ tay ít dịch chuyển làm tín hiệu tiến gần. |
| Giơ lòng bàn tay mở và giữ | Yêu cầu Shadow Burst sau khoảng 0,64 giây. Combat vẫn kiểm tra ba nhịp kiếm và cooldown. |
| Mất tracking hoặc confidence thấp | Dừng lệnh, thả Block trong timeout mặc định 0,30 giây. Mẫu đầu khi bắt lại tay không phát đòn. |
| Camera mất luồng hoặc thiết bị | Webcam dừng và Keyboard & Mouse tiếp quản. |

Calibration lấy tâm và kích thước tay ở trạng thái tĩnh khoảng 1,05 giây, rồi lấy biên độ và vận tốc trong khoảng 2,8 giây. Có Low, Medium và High. Ngưỡng confidence mặc định 0,52, cooldown gesture 0,38 giây, có smoothing theo thời gian frame. Vision đọc 21 landmark và trả nhãn thuận tay. Hướng vung ánh xạ theo camera plane lệch tối đa 16°. Lock-on ưu tiên xoay Kael theo mục tiêu thấy được trong 11 m trước khi ra đòn, giữ camera collision và orbit.

Settings hiển thị Control Mode, Camera, Hand Tracking, confidence, gesture, attack state và calibration. Chế độ đầu tiên là Keyboard & Mouse, camera tắt. Người chơi bật hoặc tắt camera bằng nút trong Settings. Khi webcam có frame, gesture thay chuột trái/phải và Q/R. Camera đã được chọn có thể tiếp tục giữa hai scene trong cùng phiên.

## Kiểm thử

| Loại kiểm thử | AshenVillage preview | WhisperingForest |
| --- | --- | --- |
| Unity Play Mode, bàn phím/chuột ảo | PASS tap LMB đúng một lần, giữ 5 giây bắt đầu 7 đòn theo 1–2–3, thả nút dừng lượt mới, RMB lặp đúng 1,55 giây, không tấn công kép hoặc đánh khi chết. | PASS cùng nhóm kiểm tra. Giữ LMB qua lần đổi scene vẫn nhận input ở scene mới. |
| Damage và input | PASS mỗi đòn trong chuỗi sinh đúng một lượng damage. Buffer cạnh nhấn sớm hoạt động. F8 tạm ngừng input chiến đấu. Tab chọn và bỏ đối tượng nhìn thấy. Pulse gesture mô phỏng đi vào đúng luồng, không đánh trùng chuột. | PASS cùng nhóm kiểm tra, Burst bị từ chối khi thiếu ba nhịp. |
| Camera vật lý trong Unity Editor | Camera MacBook Air gửi frame 640×480 sau opt-in và quyền macOS. Một mẫu camera không dàn dựng trả một pose. Chưa có chuỗi cử chỉ trực tiếp được hướng dẫn và xác nhận. | Cùng camera gửi frame 640×480 và hiện preview. Mẫu kiểm tra không thấy tay. |
| Mất camera và quay lại Keyboard & Mouse | PASS dừng stream camera thật bằng phần mềm, chờ tự fallback rồi đánh chuột được. | PASS cùng kịch bản. |
| Hồi quy | Không Missing Script/Reference hoặc lỗi gameplay; Goblin, Skeleton, Wolf qua ma trận Hit, Stagger và Death. | Cùng kết quả, Edit Mode FoundationTests 4/4. |

**Landmark mô phỏng:** Đã kiểm tra calibration, vung hai hướng, vung nhanh, debounce, nắm/mở, đẩy, giơ tay, confidence thấp, mất tracking và bắt lại tay. Kiểm tra gameplay kiểm soát các sự kiện với thiết bị ảo; không phải thao tác bàn phím/chuột của người chơi.

**Ảnh và video offline:** Apple Vision chạy trên ảnh bàn tay và trả ít nhất 17 điểm có độ tin cậy trên 0,30. Video QA H.264 tạo bằng cách dịch ảnh public domain, có đoạn trắng ở đầu và cuối. Vision trả 0 tay ở các frame trắng và vị trí X cổ tay chuyển khoảng 0,18 đến 0,44 ở đoạn có tay. Đây là video tổng hợp từ ảnh tĩnh, chưa phải video quay nhiều cử chỉ. [Human Hand.JPG, Jason Auerbach, public domain](https://commons.wikimedia.org/wiki/File%3AHuman_Hand.JPG).

**Bản build:** Build macOS hai scene thành công bằng Unity 6000.6.11f1 với URP 17.6.0. App có mô tả quyền camera và dylib đã nhúng. Tiến trình macOS Player tải plugin và chạy Vision trên ảnh offline từ dòng lệnh. Chưa kiểm tra một lượt webcam trực tiếp trong ứng dụng standalone.

## Thay đổi và backup

- Hai scene mục tiêu thêm một WebcamCombatControl và một WebcamControlPanel trên các instance hiện có. Không tạo scene hoặc sửa prefab.
- [CombatInputHandler.cs](../../Scripts/Combat/CombatInputHandler.cs) phân kênh lệnh. [PlayerCombatController.cs](../../Scripts/Combat/PlayerCombatController.cs) thêm repeat, buffer và ưu tiên.
- [WebcamCombatControl.cs](../../Scripts/Input/HandControl/WebcamCombatControl.cs), [WebcamControlPanel.cs](../../Scripts/Input/HandControl/WebcamControlPanel.cs), [HandPose.cs](../../Scripts/Input/HandControl/HandPose.cs) và [HandGestureRecognizer.cs](../../Scripts/Input/HandControl/HandGestureRecognizer.cs).
- [libShadowArenaHandVision.dylib](../../Plugins/macOS/libShadowArenaHandVision.dylib), [HandVision.m](../../../../Tools/HandVision/HandVision.m), [build.sh](../../../../Tools/HandVision/build.sh). Có thể đặt SDKROOT khi cần chọn SDK tương thích trên máy build.
- [ProjectSettings.asset](../../../../ProjectSettings/ProjectSettings.asset) chỉ thêm mô tả quyền camera bắt buộc của macOS Player. Build list, URP, Input System, VFX, Animator, AshenVillage production, BossArena và BossPresentation giữ checksum cũ.
- [Backup scene và code](../../../../Backups/ContinuousCombatWebcam_20261215_000733/SHA256SUMS.txt) · [Backup thiết lập quyền camera](../../../../Backups/ContinuousCombatWebcam_20261215_000733/SHA256SUMS_CAMERA_SETTING.txt) · [Log kiểm thử](../../../../Logs/Phase07_3_ContinuousCombatWebcam_Validation.log).

## Ảnh Game View

Ảnh chụp trực tiếp từ Unity Game View. Khung webcam trong lượt thử thiếu sáng; ảnh cho thấy luồng và HUD đã mở, chưa minh họa một cử chỉ có chủ đích.

### AshenVillage

- [Giữ Light trong Play Mode](Evidence/Phase07_3/AshenVillage/01_ContinuousLight.png)
- [Combat controls · camera tắt](Evidence/Phase07_3/AshenVillage/02_CombatSettings.png)
- [Overlay camera thật đã kết nối](Evidence/Phase07_3/AshenVillage/03_LiveWebcam.png)

### WhisperingForest

- [Giữ Light trong Play Mode](Evidence/Phase07_3/WhisperingForest/01_ContinuousLight.png)
- [Combat controls · camera tắt](Evidence/Phase07_3/WhisperingForest/02_CombatSettings.png)
- [Overlay camera thật đã kết nối](Evidence/Phase07_3/WhisperingForest/03_LiveWebcam.png)

## Giới hạn

Chưa có lượt đủ các cử chỉ do người đứng trước webcam thực hiện. Test ngắt luồng dừng camera thật bằng phần mềm, chưa rút thiết bị vật lý. Ảnh gốc và ảnh lật trả vị trí cổ tay đối xứng nhưng Vision trả cùng nhãn Right ở mẫu này. Nhãn thuận tay dùng để theo dõi và hiển thị, phân loại vung lấy dấu vận tốc ngang. Đẩy tay dùng kích thước tay thay cho cảm biến độ sâu. Chưa có backend webcam Windows hoặc kiểm thử trên Windows. BossPresentation.animator giữ trong Technical Debt. Dừng sau PHASE 07.3.
