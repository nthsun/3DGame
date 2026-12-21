# Shadow Arena — Phase 2B Animation Retargeting & Validation

**Kết quả:** Skell_Warrior và Minotaur đạt kiểm tra animation độc lập trong Unity 6000.6.11f1. Mỗi model có bảy clip Generic in-place và một Animator Controller riêng. Kiểm tra thực hiện bằng Animation Preview trên bản sao tạm, với mesh được bake và render qua các khung hình. Controller được xác minh bằng cách cập nhật trực tiếp Animator trong Editor.

## Nguồn và xử lý retarget

Nguồn clip là FBX [Skeleton_Warrior của KayKit](../../Monsters/Skeleton_Warrior.fbx) với [giấy phép CC0](../../Imported/KayKit/Skeletons_LICENSE.txt). Unity đọc được các clip 30 FPS và xương gốc `Rig/root`, với `hips` dưới root. FBX nguồn dùng Generic. Bảy clip được chọn có tốc độ root trung bình Unity báo bằng 0. Các clip vẫn có dịch chuyển cục bộ ở hông, rõ nhất khi tấn công, trúng đòn và chết.

Dùng bind matrices để đối chiếu trục xương nguồn và đích, sau đó bake xoay và chuyển động hông lên hierarchy của từng model. Chỉnh tiếp đất cho Walk và giữ tư thế phòng thủ ở cuối Block. Clip giữ thời lượng gốc, lấy mẫu 30 FPS. Idle, Walk và Run khép vòng. Các clip in-place có chuyển động hông cục bộ để giữ trọng lượng cơ thể. GameObject gốc đứng yên với Animator Apply Root Motion tắt.

| Trạng thái | Nguồn chung | Thời lượng |
|---|---|---:|
| Idle | Idle | 1,067 giây |
| Walk | Walking_A | 1,067 giây |
| Run | Running_B | 1,067 giây |
| Block | Block, giữ tư thế đỡ ở cuối | 1,067 giây |
| Hit | Hit_A | 0,667 giây |
| Death | Death_A | 0,800 giây |
| Attack của Skell_Warrior | 1H_Melee_Attack_Slice_Diagonal | 1,000 giây |
| Attack của Minotaur | 2H_Melee_Attack_Chop | 1,633 giây |

## Skell_Warrior

- Generic Avatar, **38 xương**, xương gốc skin **spine**. Rig nguồn ở [FBX đã kiểm chứng Phase 2A](../RigValidation/Skell_Warrior_RigValidation.fbx).
- Đã xem các pha đi, chạy, ra đòn, trúng đòn, phòng thủ và nằm sau Death trên mesh. Đòn chém chéo có pha lấy đà và vung ra phía trước. Tốc độ tay phải đạt đỉnh gần **0,43 giây** trong preview. Đây là mốc quan sát animation.
- Tại tốc độ mô phỏng **1,65 đơn vị/giây** khi đi và **3,67 đơn vị/giây** khi chạy, vận tốc dư trung bình của chân trong các mẫu trụ lần lượt là **0,03 và 0,42 đơn vị/giây**. Đầu và cuối vòng lặp khớp ở hai chân. Dư chuyển động khi chạy cần được cân chỉnh tiếp theo tốc độ di chuyển thực tế ở phase sau.
- Các tệp mới gồm bảy clip trong thư mục Skell_Warrior và [Boss.controller](Skell_Warrior/Boss.controller).

## Minotaur

- FBX mới có **34 xương** và Generic Avatar hợp lệ, xương gốc skin **spine.006**. Bản xuất áp dụng Mirror và đưa scale đồng đều 1,2664 từ object vào mesh để node có scale 1. Unity đo bounds X × Y × Z **2,6725 × 1,9868 × 0,6362**, giữ kích thước nguồn đã đo. Cả **2.578 đỉnh nhập** có tổng skin weights bằng 1. Sai lệch bind pose lớn nhất khoảng **0,0000007 đơn vị**. [Minotaur_RigValidation.fbx](../RigValidation/Minotaur_RigValidation.fbx)
- Đã xem các pha giơ tay, bổ xuống và hồi đòn trên mesh. Tốc độ tay phải đạt đỉnh gần **0,73 giây**. Các mẫu preview quanh đòn bổ cho thấy thân và tay biến dạng theo rig mà không phát hiện gãy khớp hay co kéo bất thường.
- Tại tốc độ mô phỏng **1,97 đơn vị/giây** khi đi và **2,96 đơn vị/giây** khi chạy, vận tốc dư trung bình của chân trong các mẫu trụ lần lượt là **0,20 và 0,31 đơn vị/giây**. Đầu và cuối vòng lặp khớp ở hai chân.
- Các tệp mới gồm FBX và metadata, bảy clip trong thư mục Minotaur và [Boss.controller](Minotaur/Boss.controller).

## Controller và phạm vi nghiệm thu

Cả hai controller có `MoveSpeed` dạng float chuẩn hóa, `Blocking` dạng bool và trigger `Attack`, `Hit`, `Death`. Idle, Walk và Run chuyển theo `MoveSpeed`. Block đã được xác minh giữ tư thế cuối và thoát khi nhả `Blocking`. Attack bị ngắt bởi Hit và Death được ưu tiên. Death giữ trạng thái cuối khi gửi lại trigger Attack hoặc Hit. Các bài đo xác nhận mesh hữu hạn, chân hoặc thân không xuyên sàn đáng kể ở các frame đã lấy mẫu, và GameObject gốc không dịch chuyển. Phép thử Run ghi pha nhấc khỏi sàn tối đa 0,23 đơn vị.

Đối chiếu dự án chỉ thấy các asset rig, clip, controller, metadata và báo cáo mới. Tốc độ chân khi gắn agent, timing hitbox, điều hướng và tương tác combat thuộc nghiệm thu của phase sau.
