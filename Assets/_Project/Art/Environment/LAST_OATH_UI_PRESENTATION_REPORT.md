# SHADOW ARENA — The Last Oath

## Kiểm kê trước khi triển khai

| Thành phần hiện có | Điều chỉnh hoặc bổ sung | File liên quan | Rủi ro đã kiểm tra |
| --- | --- | --- | --- |
| MainMenu, AshenVillage production, BossArena_FallenKnight, SampleScene, AshenVillage_EnvironmentPreview và WhisperingForest có trong danh sách build. MainMenu hiện chuyển đến AshenVillage production. | Gắn luồng mở đầu vào HUD của hai scene được duyệt. | Hai scene được duyệt và LastOathIntro.cs | Tạo trùng camera, HUD hoặc làm đổi tuyến vào production. |
| Mỗi scene mục tiêu có một UIDocument dùng FoundationPanel, UI Toolkit và Input System. HUD được tạo từ CombatHud, LevelMission, WebcamControlPanel, CombatTargeting và SceneAudio. | Dùng chung UI Toolkit root cho menu, phụ đề, thẻ chương và briefing. | LastOathIntro.cs, LastOath.uss, CombatHud.cs, LevelMission.cs, WebcamControlPanel.cs | Input gameplay bị lọt qua menu hoặc không hoạt động sau Start Mission. |
| PsArsenal giữ lựa chọn vũ khí, Mana, phím 1–6, Numpad và trạng thái webcam PS. KaelInput, CombatInputHandler và WebcamCombatControl xử lý nguồn điều khiển. | Đổi sáu nút chữ thành nút hình ảnh cùng callback chọn slot. Giữ mã định danh nút để SceneAudio tiếp tục xử lý âm UI và equip theo cơ chế cũ. | PsArsenal.cs, CombatHud.cs, LastOath.uss | Nút UI, phím số, và trạng thái slot không đồng bộ. |
| HealthSystem, PlayerCombatController và CombatFeedback cấp dữ liệu HP, Block, Parry và kết quả đòn. LevelMission đọc tiến trình từ WorldTravelState trong phiên chơi. | Cập nhật bố cục, giữ nguồn dữ liệu. Đọc thông tin đến scene trước khi LevelMission tiếp tục luồng hiện có. | CombatHud.cs, LevelMission.cs, WorldTravelState.cs | Mất HP hoặc checkpoint khi đi qua cổng. |
| Có camera orbit của Kael, cảnh làng và rừng low-poly, light và fog hiện có, animation nhân vật và nhạc/ambience từ Phase 09B.1. Kiểm kê thấy timelinefoundation đi kèm engine. | Dùng camera dựng cảnh trực tiếp, ảnh chụp thật từ hai khu vực cho thẻ chương, phông serif hệ điều hành và sáu icon vẽ riêng. Dùng lại bảng Audio cho Settings. | LastOathIntro.cs và Art/UI/Resources/LastOath | Thay đổi camera gameplay, animation, ánh sáng hoặc nguồn phát. |

## Luồng chơi

Mở **AshenVillage_EnvironmentPreview** hoặc **WhisperingForest** trong Unity rồi nhấn **Play**. **New Game** dẫn tới năm cảnh quay tại Cinder Gate và Ashen Village. Cảnh quay dài khoảng 24,5 giây, có phụ đề, fade giữa các góc nhìn và **Skip Cinematic**. Chọn chương, bấm **View Mission**, đọc mục tiêu hiện tại và bấm **Start Mission**. Khi tới một khu vực qua luồng chuyển màn có dữ liệu hành trình, màn briefing xuất hiện trực tiếp và bàn giao dữ liệu về nhiệm vụ, HP cho LevelMission.

Hai chương có thể chọn. Dữ liệu lưu trong phiên hiện tại hỗ trợ điểm kiểm soát và tiến trình nhiệm vụ. Tùy chọn Continue trên màn mở đầu cần hệ thống lưu lâu dài, hiện chưa có trong phạm vi đã kiểm kê. **Settings** dùng lại bảng âm lượng năm nhóm của SceneAudio. **Quit** gọi lệnh thoát của Unity trong Player.

HUD dùng các icon Ancient Sword, Rifle, Stink, Frost, Lightning và Slime. Viền vàng theo slot hiện tại và hàng phím 1–6 vẫn dùng được. Để nhấp icon khi camera đang khóa chuột, nhấn **T** để chuyển sang con trỏ. Thanh HP, Mana, trạng thái phòng thủ, kỹ năng, mục tiêu nhiệm vụ, Webcam, PS Webcam và thông báo chiến đấu lấy dữ liệu từ các component hiện có.

## Tệp bàn giao

- Hai scene đã gắn thêm một component vào GameObject HUD hiện có. [AshenVillage_EnvironmentPreview](../../Scenes/AshenVillage_EnvironmentPreview.unity), [WhisperingForest](../../Scenes/WhisperingForest.unity).
- Script mới dựng luồng mở đầu, cinematic, chương và briefing. [LastOathIntro.cs](../../Scripts/Presentation/LastOathIntro.cs).
- Script HUD, menu vũ khí và bảng Webcam cập nhật bố cục. [CombatHud.cs](../../Scripts/Combat/CombatHud.cs), [PsArsenal.cs](../../Scripts/PSGameplay/PsArsenal.cs), [WebcamControlPanel.cs](../../Scripts/Input/HandControl/WebcamControlPanel.cs).
- Script mission và dữ liệu di chuyển bổ sung thông tin để hiển thị briefing. [LevelMission.cs](../../Scripts/SceneManagement/LevelMission.cs), [WorldTravelState.cs](../../Scripts/SceneManagement/WorldTravelState.cs).
- Art UI gồm stylesheet, sáu icon PNG, mask tối và hai ảnh đại diện chương cắt từ ảnh Game View Phase 07. [Thư mục LastOath](../UI/Resources/LastOath/).
- Bản sao các scene và script trước chỉnh sửa nằm tại Backups/LastOath_UI_20261215_235933.

## Kết quả kiểm thử trong Unity 6000.6.11f1

Chạy Unity Editor trên bản sao của dự án. Game View render cả hai scene bằng URP hiện có. Đối chiếu YAML với backup cho thấy mỗi scene khớp từng byte sau khi bỏ phần khai báo component LastOathIntro và dòng gắn component vào Village HUD hoặc Forest HUD.

| Hạng mục | AshenVillage Environment Preview | Whispering Forest |
| --- | --- | --- |
| Luồng mở đầu | New Game mở cinematic. Phụ đề và cảnh quay xuất hiện. Đã chờ cinematic tự kết thúc và thử Skip ở lượt khác. | New Game đi tới cinematic tại Cinder Gate. Chọn lại thẻ Forest mở briefing của Forest. |
| Briefing và gameplay | Start Mission khôi phục thời gian và điều khiển. Nhiệm vụ và HP 65 được giữ trong bài thử quay lại có dữ liệu đến scene. | Start Mission khôi phục thời gian và điều khiển. Mục tiêu và HP của Goblin xuất hiện trong HUD khi tới đoạn gặp địch. |
| Vũ khí và điều khiển | Sáu hình có texture. Phím mô phỏng 1–6 chọn đúng và nút UI đổi Sword/Rifle. Kael đi khi gửi W. | Sáu hình có texture. Phím mô phỏng 1–6 chọn đúng và nút UI đổi Sword/Rifle. Kael đi khi gửi W. |
| HP, Mana và phòng thủ | Thay đổi HP cập nhật HUD. Phím G thực sự tiêu Mana. Damageable trả kết quả Perfect Parry rồi Block. | Thay đổi HP cập nhật HUD. Phím G thực sự tiêu Mana. Damageable trả kết quả Perfect Parry rồi Block. |
| UI, âm thanh và Webcam | Một UIDocument, một AudioListener, một loop nhạc và một loop ambience. PS kích hoạt với gói TCP kiểm thử và trả về Keyboard & Mouse sau F6. | Một UIDocument, một AudioListener, một loop nhạc và một loop ambience. PS kích hoạt với gói TCP kiểm thử và trả về Keyboard & Mouse sau F6. |

Menu, HUD và camera được chạy trong Play Mode. Sự kiện điều hướng UI và phím đến từ bộ kiểm thử. Gói TCP mô phỏng xác minh đường nhận dữ liệu PS và trạng thái HUD. Webcam vật lý, cử chỉ người chơi, đầy đủ combo trong lúc chuyển slot và nút Quit trong bản build vẫn cần nghiệm thu riêng. Hai loop âm thanh được xác minh qua AudioSource đang phát trong Play Mode. Phần cân bằng âm lượng theo cảm nhận chưa được đánh giá lại.

Biên dịch hoàn tất. Log có ngoại lệ khởi động UnityEditor.Search trong Quick Search trên bản sao kiểm thử. Các bài Play Mode tiếp tục chạy sau lỗi này.

Chạy thêm một lượt với sự kiện con trỏ UI Toolkit mô phỏng. New Game, Skip Cinematic, chọn briefing, Start Mission và nút Rifle phản hồi đúng. Log các bài kiểm tra được lưu tại [hồi quy Play Mode](../../../../Logs/LastOath-regression.log) và [bố cục và con trỏ](../../../../Logs/LastOath-layout.log). Đây là kiểm thử tự động trong Game View trên bản sao, với sự kiện chuột và phím mô phỏng.

## Ảnh Game View

- [Màn mở đầu](Evidence/LastOathUI/01-Title.png) · [Toàn cảnh cinematic](Evidence/LastOathUI/02-Story.png) · [Cinder Gate](Evidence/LastOathUI/03-Story-Gate.png) · [Cận cảnh làng](Evidence/LastOathUI/04-Story-Village.png)
- [Chapter Select](Evidence/LastOathUI/05-Chapters.png) · [Briefing Ashen Village](Evidence/LastOathUI/06-Village-Briefing.png) · [Briefing Whispering Forest](Evidence/LastOathUI/08-Forest-Briefing.png)
- [HUD Ashen Village, 1280 × 720](Evidence/LastOathUI/07-Village-HUD.png) · [HUD Whispering Forest, 1280 × 800](Evidence/LastOathUI/09-Forest-HUD.png)
