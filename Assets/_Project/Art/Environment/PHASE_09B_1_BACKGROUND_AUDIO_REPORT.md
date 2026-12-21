# PHASE 09B.1 — Background Audio & SFX

## Chẩn đoán trước khi sửa

Hai scene có một AudioListener trên Main Camera, AudioBank và SceneAudio đã được gán. Play Mode trước chỉnh sửa xác nhận Music và Ambience đã bắt đầu. Mixer mặc định trả 0 dB cho cả năm bus. Gain nguồn Music và Ambience là 0,48 và 0,52. Tất cả SFX 3D bắt đầu suy hao ở 2,2 m dù camera ở sau Kael. Đỉnh Rifle đo riêng khoảng 0,176 full scale, so với khoảng 0,097 của swing kiếm. Nhạc ở đoạn vào màn chỉ xấp xỉ −35 dBFS RMS.

Các phép đo xác nhận chênh lệch về độ hiện diện giữa các cue và nhạc nền nhỏ. Bản kiểm tra vẫn có tín hiệu PCM cho Music, Ambience và cue ngoài Rifle, nên chưa tái hiện được tình trạng im hoàn toàn trên thiết lập phát của người chơi. Không tìm thấy AudioClip hoặc MixerGroup bị thiếu.

## Thay đổi

- [SceneAudio.cs](../../Scripts/Audio/SceneAudio.cs) tăng Min Distance của SFX ngoài Rifle lên 4 m. Rifle và RifleImpact giữ 2,2 m. Rolloff logarithmic và Max Distance 28 m giữ nguyên. Nhạc, ambience và UI vẫn là 2D.
- Gain Music/Ambience là **0,72/0,76** ở AshenVillage Preview và **0,63/0,66** ở WhisperingForest. Đòn được chấp nhận làm hạ nhạc khoảng 2,6 dB và ambience khoảng 1,1 dB trong một khoảng ngắn rồi trả dần về mức nền. Mixer Master/Music/Ambience/SFX/UI và thanh chỉnh năm nhóm giữ nguyên.
- Bộ phát kiểm tra mỗi giây để phục hồi loop đã dừng trong scene active. Loop đang chạy tiếp tục như cũ. Khi đổi scene, bộ phát cũ dừng và được dọn sạch.
- Cập nhật đúng bốn WAV: VillageMusic, VillageAmbience, ForestMusic và ForestAmbience. Mỗi loop là stereo PCM 32 kHz, dài 31,935 giây và có crossfade tại điểm nối. Làng có gió nhẹ, gió rít từng đợt, tiếng gỗ cọt kẹt tổng hợp và nhạc chậm. Rừng có gió, lá xào xạc, lớp âm trầm bí ẩn và hòa âm căng hơn.
- [Trình tổng hợp 09B.1](../../../../Tools/Audio/generate_phase09b1_background.py) tái tạo bốn file. Nguồn là dao động, nhiễu định hình phổ và hòa âm tự tạo. Không dùng sample bên ngoài, audio PS hoặc gói trả phí. 37 cue SFX/UI tự tổng hợp ở PHASE 09B tiếp tục được dùng qua AudioBank.
- Không thay đổi scene, prefab, Mixer, luật combat, giá trị gameplay, input hoặc webcam. Backup ở Backups/Phase09B_1_Background_Audio_20261215_171715/.

## Kết quả kiểm thử

Các phép thử đo PCM trực tiếp từ AudioListener trong Unity Play Mode và đếm cue từ AudioSource. Phím và chuột được mô phỏng cho bước đi, nhảy, swing và Rifle. Các ca va chạm, phòng thủ và chết dùng fixture gọi đường xử lý gameplay hiện có. Chế độ PS nhận JSON mẫu, không dùng webcam thật.

| Phép thử | AshenVillage Environment Preview | WhisperingForest |
|---|---|---|
| Music RMS trước → sau | −35,45 → −22,83 dBFS | −35,17 → −23,47 dBFS |
| Ambience RMS trước → sau | −30,06 → −27,76 dBFS | −30,96 → −26,75 dBFS |
| Swing thường RMS trước → sau | −31,98 → −26,71 dBFS | −32,01 → −27,43 dBFS |
| Đỉnh hỗn hợp đo sau sửa | 0,612 full scale, không clipping trong mẫu | 0,556 full scale, không clipping trong mẫu |
| Sword, Rifle | Swing và hit hợp lệ phát một lần trong từng phép thử. Đánh trượt không có impact. Một click Rifle phát một tiếng. | Cùng kết quả |
| Stink, Frost, Lightning, Slime | Cast và hit/freeze/splash đạt. Stink và Frost trượt không phát hit/freeze. | Cùng kết quả |
| Magic, Block, Perfect Parry | Magic hợp lệ phát một lần, thiếu mana không phát thêm. Block và Parry phát cue riêng theo kết quả sát thương. | Cùng kết quả |
| Kael và enemy | Footstep, Jump, Landing, Kael Hurt/Death, Goblin Hurt/Death đạt. Gọi lại sát thương sau khi Goblin chết không tạo thêm cue Death. | Cùng kết quả |
| Vòng đời và input | Một Listener, 21 nguồn, hai loop. Dừng thử loop nhạc, hệ thống phục hồi một lần. Rifle phát qua JSON mô phỏng ở chế độ PS rồi trả về Keyboard & Mouse. | Cùng kết quả. Chuyển sang AshenVillage Preview dỡ bộ phát cũ, không nhân đôi Listener hoặc loop. |

RMS là số đo trên cửa sổ đầu scene. Không thấy Missing AudioClip, lỗi AudioSource hoặc lỗi biên dịch trong phép thử âm thanh. Bản sao Editor có exception QuickSearch cùng loại với log 09B. Chưa nghe thử trên thiết bị phát của người dùng. Boss SFX nằm ngoài hai scene. Bản thu gió, lá, gỗ và Foley theo từng bề mặt có thể thay cue tổng hợp khi có gói đã xác minh quyền sử dụng.

## Bằng chứng

- [Game View AshenVillage Preview](Evidence/Phase09B_1/AshenVillage_EnvironmentPreview_GameView.png) · [Log âm thanh](Evidence/Phase09B_1/AshenVillage_Audio_Test.txt)
- [Game View WhisperingForest](Evidence/Phase09B_1/WhisperingForest_GameView.png) · [Log âm thanh](Evidence/Phase09B_1/WhisperingForest_Audio_Test.txt)
