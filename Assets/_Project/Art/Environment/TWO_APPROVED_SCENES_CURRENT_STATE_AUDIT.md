# SHADOW ARENA — Kiểm tra hiện trạng hai scene được duyệt

## Phạm vi và cách đọc kết quả

Kiểm kê trực tiếp `AshenVillage_EnvironmentPreview.unity` và `WhisperingForest.unity`. Dùng Unity 6000.6.11f1 và URP 17.6 trên bản sao tạm để quét hierarchy, tham chiếu serialized và chạy Play Mode tự động chỉ trong hai scene này. Phân biệt kết quả lượt hiện tại, ghi nhận từ mã và tài liệu kiểm thử cũ. Toàn bộ thao tác với đối tượng kiểm thử, camera và fixture ở bản sao diễn ra trong Play Mode. Không lưu scene.

Workspace không có Git metadata. Sáu file sửa dở từ lượt trước được nhận diện bằng bản sao trước khi sửa. Không hoàn tác hay thay đổi những file đó trong lượt audit. SHA-256 trước và sau kiểm tra khớp cho tất cả scene trong `Assets/_Project/Scenes` và sáu file đã nhận diện. Báo cáo này là file duy nhất được ghi vào dự án trong lượt audit.

## 1. Hierarchy, reference và gameplay

| Hạng mục | AshenVillage_EnvironmentPreview | WhisperingForest |
| --- | --- | --- |
| Hierarchy đã mở trong Unity | **14 root, 1.384 GameObject**, gồm môi trường, HUD, camera, Scene Audio, encounter thường và hai director phục kích | **15 root, 1.176 GameObject**, gồm môi trường, HUD, camera, Scene Audio, encounter thường và hai director phục kích |
| Tham chiếu serialized | **0 Missing Script, 0 tham chiếu Object có ID tồn tại nhưng không resolve** trong lượt quét component, gồm cả đối tượng inactive | **0 Missing Script, 0 tham chiếu Object có ID tồn tại nhưng không resolve** theo cùng phép quét |
| Môi trường và điểm vào | Cinder Gate, Village Center, Abandoned District, Combat Area. Có Ashen Wayfarer Ward, vị trí hồi sinh và Cinder Waygate. | Briar Gate, Ancient Trail, Howling Glade, Shrine, Broken Sepulchre. Có Wayfarer’s Ward, vị trí hồi sinh, cổng thắng và cổng cũ ở Briar Gate. |
| NavMesh | Có **1.013 đỉnh** từ triangulation runtime. NavMesh của preview đi qua prefab môi trường `Preview_EnvironmentSupport`, không nằm ở trường NavMeshData của scene. Hai encounter spawn và truy đuổi được trong lượt test. | Có **4.125 đỉnh** runtime. `EnemyNavigationSurface` tham chiếu `WhisperingForest_NavMesh.asset`. Hai encounter spawn và truy đuổi được trong lượt test. |
| Camera và lighting | Một Main Camera và một AudioListener hoạt động. Dusk lighting, fog 0,0128, skybox đã gán. Camera dùng renderer mặc định, HDR và hậu kỳ tắt. | Một Main Camera và một AudioListener hoạt động. Blue-hour lighting, fog 0,024, skybox đã gán. Camera dùng renderer mặc định, HDR và hậu kỳ tắt. |
| UI và âm thanh | Một UIDocument. Mở qua màn giới thiệu nhiệm vụ bằng action UI. HUD có sáu icon, nút webcam, HP/Mana **100/100**, nhạc và ambience cùng chạy. | Kết quả runtime tương đương, dùng nhạc và ambience riêng của rừng. |
| Luồng chương và checkpoint | `LevelMission` có 7 mục tiêu. Cửa thắng đưa sang WhisperingForest. Có Ward, hồi sinh và điều kiện mở cửa. | `LevelMission` có 10 mục tiêu. Cửa thắng đưa về AshenVillage_EnvironmentPreview. **Cổng cũ ở Briar Gate vẫn dẫn đến `AshenVillage.unity` production**, ngoài cặp scene được duyệt. |
| Điều khiển | Kael có CharacterController, KaelInput, KaelMotor, camera orbit và tuyến Keyboard & Mouse/Webcam. Chưa chạy người chơi thủ công từ đầu đến cuối. | Cùng kiến trúc. Đã thấy HUD webcam trong Play Mode. Chưa thử webcam vật lý hay cử chỉ trong lượt audit. |

Phép quét tham chiếu không coi field tùy chọn có ID 0 là lỗi. Hai lượt Play Mode xác nhận tải màn và bấm bắt đầu nhiệm vụ. Nhánh checkpoint, thắng và chuyển chương được đối chiếu mã và [kết quả Phase 07 trước đó](PHASE_07_TWO_LEVELS_COMPLETION_REPORT.md). Chưa chạy lại toàn bộ 7/7 và 10/10 mục tiêu trong lượt này. Hai vòng audio xác nhận nguồn đang phát. Chất lượng nghe và cân bằng âm lượng chưa được thử thủ công.

File liên quan gồm [LevelMission.cs](../../Scripts/SceneManagement/LevelMission.cs), [LastOathIntro.cs](../../Scripts/Presentation/LastOathIntro.cs), [CombatHud.cs](../../Scripts/Combat/CombatHud.cs), [SceneAudio.cs](../../Scripts/Audio/SceneAudio.cs), [KaelInput.cs](../../Scripts/Input/KaelInput.cs) và [WebcamCombatControl.cs](../../Scripts/Input/HandControl/WebcamCombatControl.cs).

## 2. Bốn encounter boss

| Scene và director | Prefab hiện dùng | Hành vi theo cấu hình | Play Mode lượt này |
| --- | --- | --- | --- |
| Ashen Village · `Boss Ambush Prototype` | [Skell_Warrior_Ambush.prefab](../../Prefabs/Bosses/Ambush/Skell_Warrior_Ambush.prefab) | 140 HP, chém chéo, có Guard | Spawn tại **(−13,88, 0,04, −15,17)**, di chuyển **12,63 m**, vào Attack. Nhận đòn thử, vào Death, agent tắt, xác được dọn. |
| Ashen Village · `Boss Ambush Orc` | [Orc_Ambush.prefab](../../Prefabs/Bosses/Ambush/Orc_Ambush.prefab) | 175 HP, đòn quét có báo hiệu bằng đổi màu, không phát Guard qua AI | Spawn **(15,50, 0,04, 17,00)**, di chuyển **13,86 m**. Vào Attack, nhận đòn, Death và dọn xác. |
| Whispering Forest · `Boss Ambush Prototype` | [Minotaur_Ambush.prefab](../../Prefabs/Bosses/Ambush/Minotaur_Ambush.prefab) | 180 HP, đòn bổ hai tay, không có lunge trong cấu hình hiện tại | Spawn **(−10,75, 0,31, 8,56)**, di chuyển **11,69 m**. Vào Attack, nhận đòn, Death và dọn xác. |
| Whispering Forest · `Boss Ambush WereWolf` | [WereWolf_Ambush.prefab](../../Prefabs/Bosses/Ambush/WereWolf_Ambush.prefab) | 155 HP, bước vồ và rút nếu có tuyến, không phát Guard qua AI | Spawn **(−18,95, 0,82, 17,65)**, di chuyển **12,46 m**. Vào Attack, nhận đòn, Death và dọn xác. |

Mỗi director có bốn ứng viên, lọc theo khoảng cách với Kael, frustum/che khuất camera, không gian capsule và đường NavMesh hoàn chỉnh trước khi spawn. Bài test đặt Kael/camera ở tư thế lặp lại được rồi để director tự chọn ứng viên. Đo pursuit tới khi Animator vào Attack, sau đó dùng `Damageable.Receive` để thử Hit/Death. Lượt này đo **vào Attack**, không dùng kết quả đó để xác nhận đòn boss đã chạm Kael. Block/Perfect Parry từ đòn boss, động tác vồ/rút lui và hành vi không sinh trùng đã có bằng chứng từ [Phase 2D](PHASE_2D_WAVE_1_BOSS_ENCOUNTERS_REPORT.md). Lượt này xác nhận dọn boss và không spawn lại trong cửa sổ kiểm tra ngắn sau đó; đợt trước đã kiểm tra giữ trạng thái khi reload trong cùng phiên với Orc và WereWolf.

`BossAmbush` ghi encounter bị hạ vào `WorldTravelState.DefeatedAmbushes` theo scene và mã encounter. Trạng thái sống trong phiên chơi. Một tình huống cần kiểm tra thêm: nếu boss bị dọn vì mất đường và đã rời tầm thấy, `spawned` của director vẫn giữ trong vòng đời scene dù chưa ghi đã tiêu diệt. Đây là nhánh xác nhận từ code, chưa tái hiện trong Play Mode. [BossAmbush.cs](../../Scripts/Boss/Ambush/BossAmbush.cs) · [AmbushBoss.cs](../../Scripts/Boss/Ambush/AmbushBoss.cs) · [BossStrike.cs](../../Scripts/Boss/BossStrike.cs) · [WorldTravelState.cs](../../Scripts/SceneManagement/WorldTravelState.cs).

## 3. BossPresentation.animator

- **Nguyên nhân lịch sử đã xác định.** `Fallen_Knight.prefab` từng trỏ trường `BossPresentation.animator` tới local fileID `5324941972479775671`, kế thừa Animator qua fileID `4926216585559841394` của `KnightCharacter_ArtPreview.prefab` (GUID `6f1a210435b7f4ee3827234ebf78ed07`). Unity ở lượt trước mở prefab và không tìm thấy Animator nào dưới model. FBX `KnightCharacter.fbx` cấu hình Generic nhưng `avatarSetup: 0`. Trường serialized đã có ID nhưng không resolve, và `FallenKnight.Update` gọi `BossPresentation.SetSpeed` mỗi frame, gây lỗi lặp. [Log lỗi lịch sử](../../../../Logs/AshenVillage_Phase06.4_Validation.log).
- **Trạng thái file khi bắt đầu audit.** Lượt trước đã gắn Animator tại `Fallen_Knight/Knight Visual Pose/KnightCharacter_ArtPreview/KnightCharacter` qua prefab, nối fileID mới `5274783332391228107` và controller `Fallen_Knight` gốc. Animator mới giữ root motion tắt và không gán Avatar. `BossPresentation.cs` đã có fallback trong nhánh armor, chỉ lấy Animator phù hợp khi xác định được ứng viên duy nhất, và ghi cảnh báo có tên object khi thiếu. Lượt trước xác nhận instance bắt đúng model, Sweep thực sự làm đổi pose xương và Locomotion chạy; bài kiểm tra Guard của lượt đó chưa đạt. Chưa đủ bằng chứng để đóng lỗi hồi quy Fallen Knight Arena.
- **Phạm vi tới hai scene.** Toàn bộ quét asset chỉ thấy `BossPresentation` gắn ở prefab Fallen Knight. Bốn boss trong hai scene dùng `AmbushBoss` với Animator Generic của riêng từng prefab. Cả hai scene ghi nhận **0 BossPresentation ở runtime** và không tái hiện lỗi đó. Không mở BossArena trong lượt Play Mode này.

File đã có thay đổi **trước audit**, đối chiếu với backup lượt trước: [Fallen_Knight.prefab](../../Prefabs/Bosses/Fallen_Knight.prefab), [BossPresentation.cs](../../Scripts/Boss/BossPresentation.cs), [KaelCombatEffects.cs](../../Scripts/Combat/KaelCombatEffects.cs), [BladeRibbon.cs](../../Scripts/Combat/BladeRibbon.cs), [SwordHitbox.cs](../../Scripts/Combat/SwordHitbox.cs), [PlayerCombatController.cs](../../Scripts/Combat/PlayerCombatController.cs). KaelCombatEffects chỉ được tìm thấy gắn ở hai scene đã duyệt. Hai class SwordHitbox và PlayerCombatController dùng chung; đường phản hồi chạm bề mặt mới có callback khi có KaelCombatEffects. Cần đánh giá lại phạm vi ảnh hưởng nếu chỉnh thêm.

## 4. Vũ khí, combat và VFX hiện có

Chọn qua phím số hàng chính/numpad 1–6 hoặc nút HUD, đi vào cùng `PsArsenal.SelectSlot`. Hai bộ HUD đã có đúng sáu icon. Lượt audit kiểm tra lần lượt lựa chọn và đường phát đòn runtime bằng fixture, gọi điểm phát đòn hiện hữu để đo riêng va chạm và HP. Kiểm tra phím vật lý hoặc webcam không thuộc kết quả lượt này.

| Slot và tên | Animation, tấn công và VFX hiện có | Kết quả Play Mode hiện tại và phần còn thiếu |
| --- | --- | --- |
| **1 Ancient Sword · Kiếm** | Ba clip Light và một clip Heavy. Kiếm gốc, Blade Base/Tip, hitbox capsule, ribbon. Code từ lượt trước đã có aura bạc xanh, Heavy charge, ribbon có các lõi khác nhau, afterimage cho Light 3/Heavy, phản hồi bề mặt, xung Heavy và arc Block. | Cả hai scene có charge khi đòn được chấp nhận. Đánh hụt không có impact, chạm tường phát đúng một sự kiện bề mặt và mục tiêu phía sau giữ HP. Đòn hợp lệ gây **55 HP mất một lần**, có xung, hủy đòn dọn aura và echo đang chờ. Cần xem lại nhịp charge/trail, Light 1–3 và afterimage bằng Game View khi chơi. |
| **2 Rifle · Súng** | Pose Light 1, RifleVisual gắn socket tay phải và điểm Muzzle. Raycast, tracer, flash hạt, audio. | Rifle hiện trên Kael. Đòn thử gây **20** damage. Khi bắt đầu Heavy trong slot Rifle, Rifle ẩn và Heavy vẫn dùng đòn kiếm. Charge vàng cam và trình bày riêng cho hit/tường chưa nâng cấp. |
| **3 Stink · Độc** | Pose Light 1, đạn theo cung, vùng ảnh hưởng và vòng khí hiện hữu. | Đòn thử gây **25** damage. Chưa có trạng thái poison tồn tại riêng trong đường code này. Phần trình bày sau nên bám vùng tác động hoặc damage đã xác nhận, tránh gắn nhãn debuff mới. |
| **4 Frost · Băng** | Pose Light 1, hình quạt có trace, có slow qua `EnemyMovement.ApplyPsFrost` khi mục tiêu hợp lệ. | Đòn thử gây **8** damage. Fixture dùng Damageable, không có EnemyMovement, nên chưa xác nhận slow và hiệu ứng bám mục tiêu trong lượt này. |
| **5 Lightning · Sét** | Pose Light 1, raycast và beam tím hai lớp, có âm thanh khi gây damage. | Đòn thử gây **20** damage. Chưa nâng cấp vòng điện cổ tay, nhánh phụ và xung riêng. |
| **6 Slime · Slime** | Pose Light 1, projectile, trail, splash và tối đa bốn tick DOT trên mục tiêu còn hợp lệ. | Đòn thử đo **32** damage tổng gồm 8 lúc chạm và 4 × 6 DOT. Cần tách hình ảnh DOT khỏi splash/impact trong đợt VFX sau. |

Trên cả hai scene, fixture tạo yêu cầu damage trực diện và nhận đúng hai kết quả riêng **Perfect Parry** và **Block** cùng renderer tương ứng. Cùng nguồn sát thương với nhau, Perfect Parry giữ HP, Block giảm HP. Mana HUD đọc 100 lúc bắt đầu. Lượt này chưa thực hiện Magic G để đo lại chi phí mana; [log Phase 2D](../../../../Logs/Phase2D_Wave1/) có phép đo mana trước/sau cast. Magic G và Q/E/R là kỹ năng riêng ngoài sáu slot. Không có bằng chứng VFX tự gây sát thương; kết quả đo đi qua SwordHitbox hoặc PsArsenal và Damageable. [PsArsenal.cs](../../Scripts/PSGameplay/PsArsenal.cs) · [PsCombatVisuals.cs](../../Scripts/PSGameplay/PsCombatVisuals.cs) · [CombatInputHandler.cs](../../Scripts/Combat/CombatInputHandler.cs).

## 5. Ưu tiên nếu được duyệt tiếp

1. **P1 — Chốt phạm vi và hồi quy.** Dùng bản sao trước lượt sửa làm mốc. Xem xét riêng hai thay đổi dùng chung của Fallen Knight vì lỗi lịch sử nằm ngoài cặp scene. Trong hai scene, tập trung rà khác biệt SwordHitbox/PlayerCombatController và kiểm thử lại đòn bị ngắt do nguồn input đổi, cắt ngang bằng Hit/Death và va tường ở nhiều góc. Không sửa Boss Arena để xử lý một lỗi trong hai scene.
2. **P2 — Boss và luồng màn.** Thử boss thực sự trúng Kael, Guard của Skell_Warrior, Parry cùng từng boss, đường hẹp và nhánh mất đường rồi biến mất. Chạy nhiệm vụ từ đầu đến cuối, checkpoint và chuyển hai chiều. Cổng cũ ở WhisperingForest là điểm duy nhất cần quyết định nếu luồng phát hành thử phải luôn nằm trong cặp scene.
3. **P3 — Hoàn thiện kiếm trước khi tăng phạm vi VFX.** Duyệt hình ảnh Ancient Sword trong Game View và đo overdraw. Sau khi xác nhận, nâng Rifle, Stink, Frost, Lightning và Slime từ các điểm cast/hit hiện tại. Boss signature là một đợt riêng. Giữ đúng model, rig, clip, slot, input, balance và audio nền.
4. **P4 — Kiểm thử bàn giao.** Dùng Keyboard & Mouse và webcam vật lý riêng, đo clip âm thanh bằng nghe thử, kiểm tra HUD ở các tỷ lệ màn hình và tải lại từng scene. Chỉ báo đạt cho chức năng có bằng chứng thực tế.

## 6. Phạm vi bằng chứng và dừng

Có hai lượt kiểm tra Play Mode tự động trên bản sao. Lượt hierarchy/encounter ghi **0 lỗi gameplay** cho hai scene. Lượt combat cuối xác nhận **47 kiểm tra**, gồm kết quả combat hai scene và kiểm tra Console. Unity Editor có ngoại lệ Quick Search trong bản sao khi lập chỉ mục. Lượt thử fixture đầu tiên cũng ghi lỗi do chương trình kiểm tra tự vô hiệu hóa CharacterController trong lúc KaelMotor còn chạy; lượt cuối đã sửa fixture tạm và chạy lại toàn bộ. Không có lượt chơi thủ công, webcam vật lý, nghe audio hay kiểm tra lại toàn bộ Boss Arena trong giai đoạn này.

**Dừng sau Giai đoạn 1. Chờ phê duyệt trước khi sửa code, prefab, material, asset hoặc scene.**
