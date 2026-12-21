# SHADOW ARENA — PHASE 06.4.1 · Điều tra tham chiếu Animator của BossPresentation

## Kết luận

**Đã xác nhận lỗi mất tham chiếu serialized trên instance prefab trong Play Mode.** Trường `animator` của `BossPresentation` trên GameObject `Fallen_Knight` có fileID trong YAML, nhưng runtime không có một Animator hợp lệ để gọi. Scene kế thừa trường này từ prefab Boss. Chuỗi tham chiếu đi qua một Animator kế thừa từ model import `KnightCharacter.fbx`. Lỗi xuất hiện trong lượt PHASE 06.4 sử dụng các metadata import cập nhật. Chưa đủ bằng chứng để quy nguyên nhân riêng cho giá trị `avatarSetup` hoặc xác định chính xác Animator bị mất hay đổi local fileID.

## Lỗi và đối tượng liên quan

- Instance bị lỗi nằm dưới `Fallen Knight Encounter/Fallen_Knight` trong `BossArena_FallenKnight`. Animator dự kiến đến từ visual lồng dưới `Knight Visual Pose/KnightCharacter_ArtPreview/KnightCharacter`.
- [BossPresentation.cs dòng 17](../../Scripts/Boss/BossPresentation.cs#L17) khai báo `[SerializeField] private Animator animator;`. Ba trường serialized còn lại là `warningLine`, `corruptionGlow` và `armorPose`. Log chỉ đích danh `animator`.
- Unity đã tải đấu trường và thực thi `FallenKnight.Update()` dòng 142, gọi `BossPresentation.SetSpeed()` dòng 26 rồi ném `UnassignedReferenceException` trong `Animator.SetFloat`. Đây là lỗi tham chiếu serialized biểu hiện ở runtime. Code đã biên dịch và thực thi. Log cũng xác nhận phím Esc vẫn quay về MainMenu. [Log chuyển scene và stack trace](../../../../Logs/AshenVillage_Phase06.4_Validation.log#L94) · [FallenKnight.cs](../../Scripts/Boss/FallenKnight.cs#L142).

## Chuỗi GUID và fileID

| Asset hoặc đối tượng | GUID của asset | fileID và ý nghĩa |
| --- | --- | --- |
| [BossArena_FallenKnight.unity](../../Scenes/BossArena_FallenKnight.unity#L4156) | `651d5deb8d6b24f7685bf571bd9f2097` | `1328402626` là PrefabInstance của `Fallen_Knight`. Scene override vị trí, hướng, tên và target. Không có override `animator` hay mục loại bỏ component trong instance. |
| [Fallen_Knight.prefab](../../Prefabs/Bosses/Fallen_Knight.prefab#L378) | `d3cb149cda07e4a0ba0a3570a77e5129` | GameObject gốc `6371045468455097910`; component `BossPresentation` `8561402096236494628`; trường `animator` trỏ tới `5324941972479775671`. |
| [BossPresentation.cs](../../Scripts/Boss/BossPresentation.cs) | `0b10f79554c5b4a97b90a45cedfff48b` | `11500000` là MonoScript trong trường `m_Script` của component. |
| [Animator trong Fallen_Knight.prefab](../../Prefabs/Bosses/Fallen_Knight.prefab#L659) | `d3cb149cda07e4a0ba0a3570a77e5129` | `5324941972479775671` là bản ghi `!u!95 stripped`, liên kết đến source object `4926216585559841394` của instance visual `988699962862143941`. |
| [KnightCharacter_ArtPreview.prefab](../Characters/Bosses/Quaternius/KnightCharacter_ArtPreview.prefab#L35) | `6f1a210435b7f4ee3827234ebf78ed07` | `4926216585559841394` là ID nguồn được prefab Boss kỳ vọng và dùng cho override `m_Controller`, `m_CullingMode`. Visual không khai báo Animator bằng đối tượng YAML riêng. Instance model `1528965801215666147` kế thừa từ FBX. |
| [KnightCharacter.fbx](../Characters/Bosses/Quaternius/KnightCharacter.fbx) | `ded89f63a88e84a2a957863de030c173` | `100100000` là fileID tại `m_SourcePrefab` trong visual. Model GameObject nguồn có fileID `919132149155446097`. Chưa xác minh fileID hiện hành của Animator và Avatar trong kết quả import FBX. |
| [Fallen_Knight.controller](../../Settings/Bosses/Fallen_Knight.controller#L146) | `211201856680c4f6ea15668f36aaca39` | `9100000` tồn tại trong asset và khớp override trên Animator của prefab Boss. Log chưa cho thấy Controller hoặc clip là đối tượng bị mất. |

Prefab Boss chỉ override Controller và chế độ culling của Animator nguồn. Không có override `m_Avatar` trong liên kết này. Kiểm kê nhân vật trước đó ghi nhận model có rig Generic, Avatar `KnightCharacterAvatar` và 12 clip. Đó là bằng chứng lịch sử về model, chưa xác nhận Avatar đang được gán và hợp lệ trong kết quả import hiện tại. Tham chiếu bị lỗi trong log được khai báo kiểu `Animator`. [Kiểm kê nhân vật](../Characters/CHARACTER_INSPECTION.md#L36) · [Override Controller](../../Prefabs/Bosses/Fallen_Knight.prefab#L569).

## Đối chiếu backup và import

- Đối chiếu SHA-256 của sáu tệp trong manifest và `ProjectSettings/NavMeshAreas.asset`. Cả bản sao lưu và tệp tương ứng trong dự án hiện tại đều khớp. Manifest lưu scene AshenVillage, NavMesh, baker và các metadata tương ứng. Nó không chứa scene Boss, prefab Boss, prefab visual hoặc metadata FBX của Boss. Vì vậy backup này không cung cấp bản đối chiếu trực tiếp cho các tệp Boss, cũng không tự chứng minh trạng thái lỗi trước PHASE 06.4. [Manifest backup](../../../../Backups/AshenVillage_Phase06.4_20261212_234834/BACKUP_MANIFEST.json) · [Checksum NavMeshAreas](../../../../Backups/AshenVillage_Phase06.4_20261212_234834/NAVMESH_SETTINGS_SHA256.txt).
- Báo cáo PHASE 06.4 ghi nhận lượt Play Mode với metadata tại mốc sao lưu đã hoàn tất. Lượt sau, khi đưa ba metadata import hiện tại vào bản sao, đã tái hiện lỗi. Đây là mốc sớm nhất xác định được từ bằng chứng đang có. Log lưu trong dự án là trích đoạn lượt lỗi, nên thông tin về lượt đầu dựa trên báo cáo PHASE 06.4. Không có log độc lập ở đây để kết luận lỗi chưa từng xảy ra trước phase. [Báo cáo PHASE 06.4](ASHENVILLAGE_PRODUCTION_INTEGRATION_REPORT.md#L63).
- Metadata FBX hiện tại giữ GUID `ded89f63a88e84a2a957863de030c173`, `importAnimation: 1`, `animationType: 2`, `avatarSetup: 0`. Báo cáo trước ghi nhận `avatarSetup` đổi từ `1` sang `0`. Trong lượt tái hiện, ba file `CHARACTER_PREVIEW.png.meta`, `shield_badge.fbx.meta` và `KnightCharacter.fbx.meta` được thay cùng lúc trên bản sao. Kiểm tra YAML của scene, prefab Boss và prefab visual xác định liên kết trực tiếp đến `KnightCharacter.fbx`, không tìm thấy hai GUID metadata kia trong ba tài sản này. Vì cả ba đã được thay chung, bằng chứng liên kết lỗi với trạng thái import đã thay đổi, nhưng chưa cô lập một file hoặc một thiết lập. [Metadata FBX hiện tại](../Characters/Bosses/Quaternius/KnightCharacter.fbx.meta#L87).
- YAML hiện tại vẫn lưu giá trị `animator`, GUID liên quan đều ánh xạ tới đúng một file `.meta`, và instance đấu trường không xóa Animator. Báo cáo PHASE 06.4 ghi nhận prefab Boss và scene đấu trường giữ nguyên trong lượt tái hiện. Bằng chứng hiện có chưa xác nhận chính xác quá trình import đã làm mất Animator, đổi ID đối tượng kế thừa hay gặp một dạng lỗi phân giải khác.

## Phương án sửa sau khi được duyệt

1. Trên bản sao, kiểm tra Animator thực tế trên model import, visual prefab, prefab Boss và instance đấu trường. Ghi GUID, local fileID, Avatar, Controller, khả năng phân giải của `BossPresentation.animator` và các clip cần dùng. Nếu có cấu hình trước lỗi từ nguồn đáng tin cậy, thử thay đổi riêng từng thiết lập import và chỉ reimport `KnightCharacter.fbx` để cô lập nguyên nhân.
2. Nếu khôi phục thiết lập import đã được xác minh tái lập đúng Animator, Avatar và các clip, giới hạn sửa ở `Assets/_Project/Art/Characters/Bosses/Quaternius/KnightCharacter.fbx.meta`. Kiểm tra tác động tới các nơi đang dùng chung model hoặc clip, gồm mẫu art trong AshenVillage và cấu hình đòn Boss.
3. Nếu kết quả import có Animator hợp lệ nhưng local fileID hoặc chuỗi kế thừa đã đổi, liên kết lại trường `animator` và override Controller trong `Assets/_Project/Prefabs/Bosses/Fallen_Knight.prefab` qua Prefab Mode. Chỉ xem xét sửa `KnightCharacter_ArtPreview.prefab` nếu xác nhận liên kết hỏng ở chính prefab visual. Giữ cùng Controller, Avatar và clip đã kiểm chứng. Thêm kiểm tra tham chiếu nếu cần báo lỗi rõ hơn, nhưng vẫn phải khôi phục binding trước khi nghiệm thu.
4. Mở thẳng đấu trường và kiểm tra lại luồng MainMenu → AshenVillage → BossArena_FallenKnight → MainMenu. Xác nhận Animator, Avatar và các trạng thái di chuyển, tấn công, chuyển phase, chết hoạt động và Console không có ngoại lệ. Phương án hiện tại ưu tiên sửa import hoặc prefab, vì instance trong scene kế thừa trường bị lỗi.

## Phạm vi thực hiện

Điều tra bằng cách đọc tệp serialized, metadata, log và checksum. Không lưu scene, không chạy reimport và không chỉnh sửa các tệp đã có. Đối chiếu SHA-256 trước và sau trên các tệp hiện hữu trong `Assets`, `Packages`, `ProjectSettings`, `Backups` và `Logs`. Báo cáo này là tệp duy nhất được thêm trong lượt điều tra. Công việc dừng ở PHASE 06.4.1.
