# SHADOW ARENA — PHASE 06.1 · Medieval Village Asset Validation

Ngày kiểm tra 12/12/2026 · Unity **6000.6.11f1** · **URP 17.6.0** · profile **PC**.

**Kết luận PHASE 06.1 · FAIL.** `Medieval Village - Stylized Exterior Pack` của **npcslayer0928**, mã Asset Store **421084**, chưa có trong `Assets`. Tệp vừa import thuộc **RPG Poly Pack - Lite 1.2.0** của **Gigel3d**, mã **148410**. Gói Lite đã import thành công và có thể dùng làm nguồn đạo cụ hoặc blockout. Kết quả kỹ thuật của gói Lite chỉ áp dụng cho đúng gói đó. [Medieval Village · mã 421084](https://assetstore.unity.com/packages/3d/environments/fantasy/medieval-village-stylized-exterior-pack-421084) · [RPG Poly Pack Lite · mã 148410](https://assetstore.unity.com/packages/3d/environments/landscapes/rpg-poly-pack-lite-148410)

## A. Xác định import và demo

Thư mục nhập thực tế là `Assets/RPGPP_LT/`. Trường `AssetOrigin` trong [metadata demo](../../../RPGPP_LT/Scene/MainLevel.unity.meta) và [metadata prefab nhà](../../../RPGPP_LT/Prefabs/Buildings/Bld_closed/rpgpp_lt_building_01.prefab.meta) cho cùng tên, mã và phiên bản. Quét các metadata import trong toàn bộ `Assets` tìm được 191 bản ghi cho mã 148410 và 0 cho mã 421084. Log Editor của dự án ghi các lần import của `RPGPP_LT`. Thư mục này không có README, PDF, thư mục Documentation, script C# hoặc Shader Graph riêng.

| Demo hoặc tài liệu | Kết quả |
| --- | --- |
| `Demo_River_Village` | Không có trong project, chưa thể mở hoặc đánh giá. |
| `Demo_Main_Street` | Không có trong project, chưa thể mở hoặc đánh giá. |
| `Demo_Kit_Street` | Không có trong project, chưa thể mở hoặc đánh giá. |
| `Overview_All_Assets` | Không có trong project, chưa thể mở hoặc đánh giá. |
| README và tài liệu của gói 421084 | Không có bản cục bộ để đọc. Listing công bố có tài liệu thiết lập và script demo. |
| [MainLevel.unity](../../../RPGPP_LT/Scene/MainLevel.unity) | Demo duy nhất của gói 148410. Mở và kiểm tra được trên bản sao. |

## B. Kiểm tra kỹ thuật gói thực tế

| Hạng mục | Kết quả trên Unity Editor |
| --- | --- |
| Model và prefab | 90 FBX và 90 prefab. 5 nhà ngoại thất trong `Prefabs/Buildings/Bld_closed`. Các nhóm còn lại là thiên nhiên, props và cấu kiện ngoài trời. |
| Material và shader | `rpgpp_lt_mat_a` và `rpgpp_lt_cloud_a` dùng **Universal Render Pipeline/Lit**. `rpgpp_lt_sky_a` dùng **Universal Render Pipeline/Unlit**. Cả ba có tag `UniversalPipeline`, shader được Editor báo hỗ trợ và không có lỗi compile shader ở lần kiểm tra. |
| Texture | Atlas chung `rpgpp_lt_tex_a.tga` 256 × 256, texture trời `rpgpp_lt_sky_a.tga` 32 × 128 và cubemap `ReflectionProbe-0.exr` 128 × 128. Các map atlas/trời tải được. Material mây dùng thông số shader trực tiếp và không có map gán. |
| LOD và Collider | **0/90 prefab có LODGroup, 0/90 có Collider**, kể cả cả 5 nhà. `MainLevel` cũng không có Collider hay LODGroup. Nhà, hàng rào, đường và đạo cụ còn cần collision phù hợp nếu được dùng cho AshenVillage có gameplay. Kiểm tra LOD cho nhà/cây ở các cụm lớn sau khi chốt mật độ. |
| Demo | 406 Transform, 379 renderer, 1 Light và 1 Global Volume, gồm các hiệu ứng URP như điều chỉnh màu, bloom và tonemapping. `MainLevel` dùng mesh để dựng địa hình, không có Unity Terrain. |
| Console và dependency | Lượt quét Unity trên bản sao chạy thành công. Không phát hiện Missing Script, tham chiếu hỏng, slot material mất hoặc lỗi biên dịch C#. Dependency của demo nằm trong Render Pipelines Core/URP đã có sẵn. Không có script riêng trong gói 148410 để xung đột với Player, Enemy AI, Combat hoặc Boss. Với gói 421084, script `VillageMood`, `VillageAnimal`, `VillageFlyCamera` chỉ được ghi nhận theo listing, chưa thể kiểm tra trong project. |

## C. Hình ảnh và tỷ lệ

Render camera của `MainLevel` trong Play Mode bằng Unity/Metal trên bản sao. Demo đọc rõ ở góc nhìn ngang, với mái tam giác, tường gỗ, núi và cây thông tạo các lớp xa gần. Nắng ban ngày, trời xanh và cỏ xanh làm khung cảnh thiên về làng phiêu lưu hơn Dark Fantasy. Phong cách low-poly khớp dáng của Kael và các địch hiện tại. Chi tiết mặt gỗ và cỏ ở cự ly gần còn đơn giản, còn silhouette mái, cổng và cây ở trung cảnh có thể dùng tốt để dựng bố cục AshenVillage.

Đo bounds ở prefab gốc cho thấy 5 mẫu nhà cao khoảng **6,41–10,70 m** tính đến mái. So với chiều cao tham chiếu 1,85 m của Kael, cụm nhà cao khoảng **3,5–5,8 lần**. Prefab [Kael_Player](../../Prefabs/Kael_Player.prefab) thực tế có CharacterController cao **1,83 m**. Các số đo nhà là bounds toàn công trình, chưa xác minh chiều cao thông thủy cửa hoặc khoảng trống trong nhà.

![Render Play Mode của RPG Poly Pack Lite với Kael cạnh nhà 05](Research/RPG_POLY_LITE_KAEL_SCALE.png)

Kael cạnh mẫu nhà `rpgpp_lt_building_05`, cao **9,94 m** theo bounds. Để ảnh nhìn rõ tỷ lệ, mình đặt instance Kael trên mặt nền và tạm ẩn vật cản tiền cảnh trong bộ nhớ của bản sao. [Góc camera mặc định của MainLevel](/tmp/shadow-arena-village-validation.zF01GV/RPG_POLY_LITE_MAINLEVEL.png)

## D. Mẫu đáng xem cho AshenVillage

Các prefab dưới đây đều thuộc **RPG Poly Pack - Lite**. Đề xuất chỉ dựa trên phần đã kiểm tra trong project.

| Vai trò | Prefab ưu tiên và cách dùng |
| --- | --- |
| Tuyến nhà dân | [building_02](../../../RPGPP_LT/Prefabs/Buildings/Bld_closed/rpgpp_lt_building_02.prefab) cao 6,41 m, phù hợp làm nhà dân thấp hơn. Dùng [building_03](../../../RPGPP_LT/Prefabs/Buildings/Bld_closed/rpgpp_lt_building_03.prefab) hoặc [building_05](../../../RPGPP_LT/Prefabs/Buildings/Bld_closed/rpgpp_lt_building_05.prefab) làm mốc từ xa. |
| Điểm nhấn quảng trường | [well_01](../../../RPGPP_LT/Prefabs/Props/Misc/rpgpp_lt_well_01.prefab) và [wagon_01](../../../RPGPP_LT/Prefabs/Props/Misc/rpgpp_lt_wagon_01.prefab) cho một điểm dừng dễ nhận ra khi nhìn từ vai Kael. |
| Mép đường và sân nhà | [fence_wood_02a](../../../RPGPP_LT/Prefabs/Exterior/Wood_path/rpgpp_lt_fence_wood_02a.prefab), [shed_wood_01](../../../RPGPP_LT/Prefabs/Exterior/Wood_path/rpgpp_lt_shed_wood_01.prefab) và [wood_path_01a](../../../RPGPP_LT/Prefabs/Exterior/Wood_path/rpgpp_lt_wood_path_01a.prefab). Đặt va chạm theo mép tuyến đi khi được duyệt triển khai. |
| Bối cảnh chuyển tiếp | [rock_02](../../../RPGPP_LT/Prefabs/Nature/Rocks/rpgpp_lt_rock_02.prefab) và [tree_pine_01](../../../RPGPP_LT/Prefabs/Nature/Vegetation/Trees/rpgpp_lt_tree_pine_01.prefab) cho lớp trung cảnh. Bổ sung cây gãy, cành chết và bụi khô khi thử bảng màu Dark Fantasy. |

**Thành phần cần bổ sung cho Dark Fantasy.** Biến thể nhà cháy hoặc sập, gạch/đá vỡ và gỗ ám khói để kể chuyện bằng môi trường. Bề mặt cận cảnh cần vật liệu đất ẩm hoặc đá mòn vì atlas 256 × 256 dùng chung cho cả bộ. Dùng sương lạnh ở trung/hậu cảnh, 2–3 điểm đèn ấm ở cổng và giếng, giảm bão hòa trời và cỏ. Giữ lối đi và địch đủ tương phản để dễ đọc khi chiến đấu. Gói Lite phù hợp để thử silhouette, lớp cảnh và bố cục. Mức chi tiết cho môi trường chính thức cần được duyệt bằng đúng gói 421084 hoặc một gói nền tương đương.

## E. Điều kiện để kiểm định lại

Sau khi gói có mã **421084** thực sự xuất hiện trong project, dùng tên tác giả và mã sản phẩm để đối chiếu trước khi mở demo. Khi đó mới có thể đọc README cục bộ, kiểm thử shader của gói, mở cả bốn scene, đo nhà cạnh Kael và kết luận PASS cho PHASE 06.1. Lượt kiểm tra hiện tại giới hạn ở bản sao dự án và cảnh render tạm trong bộ nhớ.

## Bằng chứng và giới hạn

- [Log kiểm tra Unity](/tmp/shadow-arena-village-validation.zF01GV/village-inspection.log) · [Số đo prefab và thành phần pack](/tmp/shadow-arena-village-validation.zF01GV/village-inventory.tsv) · [Log lượt render Play Mode](/tmp/shadow-arena-village-validation.zF01GV/village-view-final.log)
- Log lượt render có `ArgumentOutOfRangeException` trong trình lập chỉ mục Quick Search của Unity Editor. Render Play Mode vẫn hoàn tất. Nguồn stack trace là `UnityEditor.Search`, ngoài script của asset.
- Phạm vi kiểm thử là Editor trên macOS. Kết quả chưa bao gồm build Windows, thử hiệu năng hoặc vật lý gameplay trên pack chưa có Collider.
