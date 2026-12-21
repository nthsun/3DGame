# PHASE 09B — Audio System & Gameplay Sound Integration

## Phạm vi và nguồn clip

Tích hợp trong `AshenVillage_EnvironmentPreview` và `WhisperingForest`. Mỗi scene chỉ thêm một root `Scene Audio` tham chiếu cùng AudioBank. Main Camera tiếp tục dùng AudioListener hiện có. Scene khác, PS nguồn, file cấu hình Unity, kiến trúc input, webcam, slot, môi trường, prefab nhân vật, mesh, rig, animation và luật chiến đấu được giữ nguyên.

**41 WAV trong [Clips](../../Audio/Clips/) được tự tổng hợp cho phase này.** Bộ này gồm 37 cue mono và bốn loop stereo, PCM 32 kHz. Trình tạo dùng dao động, nhiễu với seed cố định và bộ lọc, không chứa sample, nhạc, thu âm hoặc asset lấy từ bên ngoài. [Mã tạo âm thanh](../../../../Tools/Audio/generate_phase09b.py)

Chưa có hồ sơ gói cục bộ thiết lập quyền sử dụng cho từng clip PS đã đề xuất. Trang Zombie Toys hiện hành đề cập Unity Companion License nhưng các bản cục bộ không kèm notice cho audio. Đợt này không sao chép clip hoặc mixer PS. Những file cần xác nhận trước khi dùng gồm `Player GunShot.wav`, `Gunfire_02.wav`, `wpn_gas_attack_01.wav`, `wpn_gas_hit_02.wav`, `wpn_ice_attack_01.wav` và các clip freeze/hit, `wpn_elec_attack_01.wav` và các clip elec hit, `wpn_goo_attack_02.wav`, `wpn_goo_hit_02.wav`, `Whip_01.wav`, `Impact_01.wav`, `Male_Hurt`, `Male_Death`, `Laserfire_01/02.wav`, `Background Music.mp3` và `music_rev1_loop_01.wav`. [Zombie Toys](https://assetstore.unity.com/packages/templates/tutorials/zombie-toys-chapter-1-20-certification-courseware-243482), [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license)

## Routing và điều khiển

[ShadowArena.mixer](../../Audio/ShadowArena.mixer) route `Music`, `Ambience`, `SFX`, `UI` vào `Master`. Các nhóm có volume parameter riêng. Khi chơi, mở **Audio** ở mép trên HUD, dùng phương thức mở khóa con trỏ hiện tại để thao tác năm thanh. Mixer giữ mức âm lượng trong phiên hiện tại. [ShadowArenaAudio.asset](../../Audio/ShadowArenaAudio.asset) liên kết các clip và mixer.

Mỗi scene có 16 nguồn 3D dùng lại cho SFX, ba nguồn 2D cho UI, một nguồn 2D cho nhạc và một nguồn 2D cho ambience. Cue mới bỏ qua khi pool tương ứng đầy. Audio component dừng nguồn khi bị vô hiệu hóa hoặc khi unload. Chỉ scene đang active chạy hai loop. Không có singleton GameObject hay Listener mới. Hai loop nhạc lần lượt dài khoảng 19,935 giây, hai ambience dài khoảng 11,935 giây. Đã kiểm tra waveform, biên nối và peak WAV. Peak cao nhất là Rifle ở 0,740 trên thang full scale.

## Sự kiện gắn cue

| Sự kiện | Cách phát |
|---|---|
| Ancient Sword | Swing thường và Heavy riêng khi animation đòn đã được combat chấp nhận. Impact chỉ ở tiếp xúc có kết quả Hit hoặc Killed và sát thương dương. |
| Rifle | Một cue khi release hợp lệ, từ muzzle nếu đang gắn súng. Tiếng va chạm riêng nếu ray thật sự gặp collider. |
| Stink | Cast khi release. Impact một lần khi projectile va chạm hoặc vùng nổ gây sát thương nếu projectile chưa có tiếp xúc. |
| Frost | Cast khi release. Freeze một lần nếu một mục tiêu thực sự nhận slow theo logic hiện có. |
| Lightning | Cast khi ray phát. Hit tại điểm có sát thương. |
| Slime | Cast và splash tại tiếp xúc vật lý. DoT tiếp tục chạy theo luật cũ và không tự tạo loop audio. |
| Magic và Shadow Skills | Magic chỉ phát khi release sau khi đã vượt kiểm tra mana/cooldown. Shadow Slash, Shadow Step và Shadow Burst có cue riêng. |
| Phòng thủ và thương tích | Block, Perfect Parry, Kael Hurt và Death chọn duy nhất một cue dựa trên kết quả thực tế. Enemy Attack vào mốc bắt đầu đòn, Hurt theo Impact có sát thương, Death qua `EnemyHealth.Died`. Goblin, Skeleton và Wolf có bộ cue riêng. |
| Locomotion | Bước theo khoảng cách CharacterController thực sự đi trên mặt đất. Jump tại mốc bật nhảy, Landing khi tiếp đất sau rơi đủ nhanh. |
| UI và nền | Chọn slot thành công phát một cue. Click/submit nút HUD, kể cả Controls, dùng nhóm UI và không phát theo nhịp refresh. Mỗi scene có nhạc và ambience riêng. |

## File đã tạo và sửa

- Tạo `AudioBank.cs` và `SceneAudio.cs` trong `Assets/_Project/Scripts/Audio`.
- Sửa `KaelCombatEffects.cs`, `KaelMotor.cs`, `EnemyCombat.cs`, `EnemyController.cs`, `PsArsenal.cs` để nối các điểm phát. `CombatTargeting.cs` dùng kiểm tra UI hiện có để thao tác slider không kích hoạt combat khi con trỏ đang mở.
- Tạo mixer, AudioBank và 41 WAV trong `Assets/_Project/Audio`. Backup trước chỉnh sửa nằm tại `Backups/Phase09B_Audio_20261215_162709/`.

## Nghiệm thu trong Unity 6000.6.11f1

| Nhóm kiểm thử | AshenVillage Environment Preview | WhisperingForest |
|---|---|---|
| Mixer và background | Một Listener, 21 source đúng group, một loop nhạc và một loop ambience, cả năm volume parameter nhận giá trị | Cùng kết quả |
| Sword và Rifle | Chuột trái mô phỏng tạo một swing, đòn trượt không phát hit. Đường xử lý tiếp xúc phát một Sword impact. Rifle tap phát một cue; giữ nút phát theo các lần release riêng | Cùng kết quả |
| Stink, Frost, Lightning, Slime | Cast và hit/freeze/splash hợp lệ phát một lần. Stink và Frost trượt không phát hit hoặc freeze | Cùng kết quả |
| Magic, phòng thủ và enemy | Magic hợp lệ phát một lần, thiếu mana bị từ chối và không phát thêm. Block và Parry có kết quả và clip khác nhau. Enemy Attack, Hurt và Death đều phát; gọi lại damage sau chết không phát thêm Death | Cùng kết quả |
| Phím, HUD và vòng đời | Bước đi, Jump, Landing, đổi slot và click Controls phát đúng cue. Tắt component dừng toàn bộ nguồn; bật lại chỉ phục hồi hai loop | Cùng kết quả. Chuyển sang AshenVillage Preview trong cùng Play Mode dỡ bộ phát cũ và không nhân bản Listener hoặc loop |
| Tín hiệu đầu ra | AudioListener ghi nhận peak khoảng 0,169 full scale, không clipping trong mẫu đo | Peak khoảng 0,166 full scale, không clipping trong mẫu đo |

Kiểm thử chạy trong Unity Play Mode có audio engine trên bản sao, dùng input mô phỏng cho di chuyển, nhảy, kiếm, súng và đổi slot. Các ca va chạm, Magic, Block/Parry và Death dùng fixture gọi đường xử lý gameplay để kiểm tra điều kiện phát chính xác. Đo tín hiệu và kiểm tra clip đang phát bằng công cụ tự động. Chưa có phiên nghe chủ quan trên loa/tai nghe, kiểm tra toàn bộ đường đi bằng người chơi, hoặc build Windows. Các cue tổng hợp có thể thay bằng bản thu âm sau khi có quyền sử dụng; Boss Music nằm ngoài phạm vi.

Unity biên dịch thành công. Không thấy exception gameplay/audio trong hai lượt cuối. Editor trên bản sao vẫn ghi exception QuickSearch đã xuất hiện trước thay đổi này. Log nghiệm thu nằm tại `/private/tmp/shadow-audio09.iL757M/phase09-Village-final.log` và `/private/tmp/shadow-audio09.iL757M/phase09-Forest-final.log`.
