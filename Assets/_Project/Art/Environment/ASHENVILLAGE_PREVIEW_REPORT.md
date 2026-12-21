# SHADOW ARENA — PHASE 06.2 · AshenVillage Environment Preview

[Scene AshenVillage_EnvironmentPreview](../../Scenes/AshenVillage_EnvironmentPreview.unity) · Unity **6000.6.11f1** · **URP 17.6.0**.

Preview dùng **RPG Poly Pack - Lite 1.2.0** đã import tại `Assets/RPGPP_LT/`. Quét được 90 prefab nguồn. Preview dùng **50 prefab khác nhau, 398 instance** cho phần môi trường. Mọi hình học môi trường xuất phát từ pack này. Kael, Goblin Scout, Skeleton Warrior và Shadow Wolf dùng các prefab gameplay hiện có của SHADOW ARENA.

## Bố cục và nguồn prefab

| Khu vực | Bố cục | Các prefab chính |
| --- | --- | --- |
| **Village Entrance** | Cổng gỗ ghép từ gỗ khúc và đá, hai chậu than làm mốc đường. Hàng rào và cây định khung, để hở lối chính qua cổng. | `log_wood_01`, `fence_wood_02a`, `fence_wood_02b`, `banner_01a`, `banner_01b`, `terrain_path_01a`, `terrain_path_01b`, `tree_pine_01`. |
| **Village Center** | Hai dãy nhà gỗ bao quanh giếng, xe kéo, thùng và mái quầy bỏ lại. Đường chính đi giữa cụm nhà và nối sân chiến đấu. | `building_01`, `building_02`, `building_04`, `building_05`, `well_01`, `wagon_01`, `barrel_01`, `barrel_02`, `crate_02`, `awning_standing_01b`, `wood_path_01a`, `wood_path_01b`. |
| **Abandoned District** | Nhánh đường về phía tây dẫn vào các nhà thưa, mái che nghiêng, xe lật, hàng rào gãy, gỗ và đá ven đường. | `building_02`, `building_03`, `shed_wood_01`, `wagon_01`, `fence_wood_02b`, `fence_wood_02c`, `log_wood_02a`, `log_wood_02b`, `rock_01`, `rock_02`, `rock_03`. |
| **Combat Area** | Khoảng chiến đấu thông thoáng khoảng **18 × 16 m**, hàng rào và đá ở mép, ánh sáng theo cửa vào và hậu cảnh. Ba kẻ địch dùng NavMesh riêng của preview. | `terrain_sand_01`, `fence_wood_01a`, `fence_wood_01b`, `fence_wood_02c`, `rock_01`, `rock_02`, `rock_03`, `tree_pine_01`. |

Các tên rút gọn trong bảng bỏ tiền tố `rpgpp_lt_`. Phần cuối báo cáo liệt kê tên đầy đủ và đường dẫn đã xác minh cho tất cả prefab sử dụng.

## Hình ảnh, tỷ lệ và va chạm

- Hai lớp ánh sáng tạo tông chiều tối. Directional Light ấm tạo bóng dài trên đường, ánh viền lạnh giữ hình khối của Kael và quái rõ hơn. Fog theo khoảng cách tách lớp mái, rừng và núi. Chậu than phối từ gỗ, bát kim loại và đá của pack, dùng Light và emission. Giếng nhận ánh xanh nhẹ để tạo điểm nhìn đối lập với ánh cam. Volume của preview giảm bão hòa, tăng tương phản nhẹ và thêm bloom vào vùng phát sáng.
- Material tint là bản dẫn xuất từ atlas URP của pack và được sử dụng trên instance trong preview. Skybox thủ tục dùng shader có sẵn của Unity. Các material phụ trợ, Volume Profile và NavMesh được đóng gói trong [Preview_EnvironmentSupport.prefab](AshenVillagePreview/Preview_EnvironmentSupport.prefab). Camera là bản sao camera hiện có, dùng cùng orbit script và thông số điều khiển. Instance preview dùng chế độ Skybox và bật post-processing để render ánh sáng của scene.
- Nhà gỗ giữ tỷ lệ prefab gần nguyên bản, nhân tỉ lệ các mẫu từ **0,80 đến 0,96**. Các mái trong scene cao khoảng **5,13–9,63 m**. Mốc thiết kế của Kael là **1,85 m**, còn CharacterController trong prefab thực tế là **1,83 m**. Nhà là ngoại thất đóng; ảnh dùng để đối chiếu mặt đứng và mái, chưa xác minh nội thất.
- Bổ sung **77 BoxCollider** cho nền đi được, nhà, hàng rào, cổng, giếng, xe, đá lớn và các vật cản chính. **13 CapsuleCollider** khớp thân cây gần tuyến chơi. Đường đất và đá vụn thấp dùng chung mặt nền va chạm. Cỏ, lá, cụm đá li ti và props nhỏ chỉ để trang trí. Preview dùng BoxCollider/CapsuleCollider và giữ mesh gốc của cả pack.
- Các giới hạn mỹ thuật còn lại đến từ atlas low-poly và thiếu mesh nhà hư hỏng riêng. Khu đổ nát dùng mái nghiêng, ván rơi, xe lật và biến thể tối màu ở cấp instance. Không có mesh LOD nguồn trong pack nên scene chưa thêm LODGroup. Chưa đo hiệu năng trên Windows.

## Kiểm thử

**PASS trong Unity là kết quả của scene preview.** Scene mở được, không phát hiện Missing Script, Missing Reference hoặc shader lỗi. WASD đi qua cổng, Shift chạy đến trung tâm, Space nhảy và tiếp đất. CharacterController bị chặn tại nhà, giếng, xe kéo và hàng rào. Camera xoay bằng chuột, giữ khoảng cách 4,2 m ở điểm kiểm tra trung tâm và giữ đủ khoảng xoay ở lối vào sân chiến đấu. NavMesh có đường từ cổng tới sân. Ba kẻ địch phát hiện và truy đuổi Kael; đòn đánh của Goblin gây sát thương qua hệ thống combat hiện có.

Lượt Play Mode không ghi lỗi gameplay. Unity Editor trên bản sao có ngoại lệ lập chỉ mục Quick Search và bài kiểm thử vẫn hoàn tất. [Log dựng scene](/tmp/shadow-arena-preview.82kx4X/preview-build.log) · [Log Play Mode](/tmp/shadow-arena-preview.82kx4X/preview-play.log)

## Ảnh kiểm chứng

Bốn ảnh Game View được render từ camera Kael trong Play Mode. Ảnh tổng quan dùng camera Scene View với mật độ sương chỉ giảm trong lúc chụp để nhìn được bố cục từ trên cao.

- [01 · Village Entrance](AshenVillagePreview/Evidence/01_ENTRANCE_GAMEPLAY.png)
- [02 · Village Center](AshenVillagePreview/Evidence/02_VILLAGE_CENTER_GAMEPLAY.png)
- [03 · Abandoned District](AshenVillagePreview/Evidence/03_ABANDONED_DISTRICT_GAMEPLAY.png)
- [04 · Combat Area](AshenVillagePreview/Evidence/04_COMBAT_YARD_GAMEPLAY.png)
- [05 · Scene View toàn cảnh](AshenVillagePreview/Evidence/05_SCENE_VIEW_OVERVIEW.png)

Preview được mở trực tiếp trong Unity Editor để chơi thử. Danh sách Build Settings vẫn dùng các scene đã đăng ký của dự án.

## Danh sách prefab nguồn đã dùng

### Kiến trúc

- [rpgpp_lt_building_01](../../../RPGPP_LT/Prefabs/Buildings/Bld_closed/rpgpp_lt_building_01.prefab) ×1
- [rpgpp_lt_building_02](../../../RPGPP_LT/Prefabs/Buildings/Bld_closed/rpgpp_lt_building_02.prefab) ×2
- [rpgpp_lt_building_03](../../../RPGPP_LT/Prefabs/Buildings/Bld_closed/rpgpp_lt_building_03.prefab) ×1
- [rpgpp_lt_building_04](../../../RPGPP_LT/Prefabs/Buildings/Bld_closed/rpgpp_lt_building_04.prefab) ×2
- [rpgpp_lt_building_05](../../../RPGPP_LT/Prefabs/Buildings/Bld_closed/rpgpp_lt_building_05.prefab) ×1

### Cổng, hàng rào, đường gỗ

- [rpgpp_lt_awning_standing_01b](../../../RPGPP_LT/Prefabs/Exterior/Wood_path/rpgpp_lt_awning_standing_01b.prefab) ×1
- [rpgpp_lt_fence_wood_01a](../../../RPGPP_LT/Prefabs/Exterior/Wood_path/rpgpp_lt_fence_wood_01a.prefab) ×7
- [rpgpp_lt_fence_wood_01b](../../../RPGPP_LT/Prefabs/Exterior/Wood_path/rpgpp_lt_fence_wood_01b.prefab) ×10
- [rpgpp_lt_fence_wood_02a](../../../RPGPP_LT/Prefabs/Exterior/Wood_path/rpgpp_lt_fence_wood_02a.prefab) ×6
- [rpgpp_lt_fence_wood_02b](../../../RPGPP_LT/Prefabs/Exterior/Wood_path/rpgpp_lt_fence_wood_02b.prefab) ×6
- [rpgpp_lt_fence_wood_02c](../../../RPGPP_LT/Prefabs/Exterior/Wood_path/rpgpp_lt_fence_wood_02c.prefab) ×11
- [rpgpp_lt_shed_wood_01](../../../RPGPP_LT/Prefabs/Exterior/Wood_path/rpgpp_lt_shed_wood_01.prefab) ×1
- [rpgpp_lt_wood_path_01a](../../../RPGPP_LT/Prefabs/Exterior/Wood_path/rpgpp_lt_wood_path_01a.prefab) ×1
- [rpgpp_lt_wood_path_01b](../../../RPGPP_LT/Prefabs/Exterior/Wood_path/rpgpp_lt_wood_path_01b.prefab) ×1

### Cây và thảm thấp

- [rpgpp_lt_bush_01](../../../RPGPP_LT/Prefabs/Nature/Vegetation/Bushes/rpgpp_lt_bush_01.prefab) ×27
- [rpgpp_lt_grass_small_01a](../../../RPGPP_LT/Prefabs/Nature/Vegetation/Grass/rpgpp_lt_grass_small_01a.prefab) ×32
- [rpgpp_lt_grass_small_01b](../../../RPGPP_LT/Prefabs/Nature/Vegetation/Grass/rpgpp_lt_grass_small_01b.prefab) ×31
- [rpgpp_lt_plant_01](../../../RPGPP_LT/Prefabs/Nature/Vegetation/Plants/rpgpp_lt_plant_01.prefab) ×28
- [rpgpp_lt_plant_02](../../../RPGPP_LT/Prefabs/Nature/Vegetation/Plants/rpgpp_lt_plant_02.prefab) ×27
- [rpgpp_lt_tree_01](../../../RPGPP_LT/Prefabs/Nature/Vegetation/Trees/rpgpp_lt_tree_01.prefab) ×6
- [rpgpp_lt_tree_02](../../../RPGPP_LT/Prefabs/Nature/Vegetation/Trees/rpgpp_lt_tree_02.prefab) ×3
- [rpgpp_lt_tree_pine_01](../../../RPGPP_LT/Prefabs/Nature/Vegetation/Trees/rpgpp_lt_tree_pine_01.prefab) ×43

### Đá, nền và địa hình

- [rpgpp_lt_mountain_01](../../../RPGPP_LT/Prefabs/Nature/Terrain/rpgpp_lt_mountain_01.prefab) ×5
- [rpgpp_lt_rock_01](../../../RPGPP_LT/Prefabs/Nature/Rocks/rpgpp_lt_rock_01.prefab) ×2
- [rpgpp_lt_rock_02](../../../RPGPP_LT/Prefabs/Nature/Rocks/rpgpp_lt_rock_02.prefab) ×4
- [rpgpp_lt_rock_03](../../../RPGPP_LT/Prefabs/Nature/Rocks/rpgpp_lt_rock_03.prefab) ×12
- [rpgpp_lt_rock_small_01](../../../RPGPP_LT/Prefabs/Nature/Rocks/rpgpp_lt_rock_small_01.prefab) ×25
- [rpgpp_lt_rocks_tiny_01](../../../RPGPP_LT/Prefabs/Nature/Rocks/rpgpp_lt_rocks_tiny_01.prefab) ×33
- [rpgpp_lt_terrain_grass_01](../../../RPGPP_LT/Prefabs/Nature/Terrain/rpgpp_lt_terrain_grass_01.prefab) ×1
- [rpgpp_lt_terrain_grass_02](../../../RPGPP_LT/Prefabs/Nature/Terrain/rpgpp_lt_terrain_grass_02.prefab) ×2
- [rpgpp_lt_terrain_path_01a](../../../RPGPP_LT/Prefabs/Nature/Terrain/rpgpp_lt_terrain_path_01a.prefab) ×4
- [rpgpp_lt_terrain_path_01b](../../../RPGPP_LT/Prefabs/Nature/Terrain/rpgpp_lt_terrain_path_01b.prefab) ×4
- [rpgpp_lt_terrain_sand_01](../../../RPGPP_LT/Prefabs/Nature/Terrain/rpgpp_lt_terrain_sand_01.prefab) ×2

### Đạo cụ

- [rpgpp_lt_banner_01a](../../../RPGPP_LT/Prefabs/Props/Banners/rpgpp_lt_banner_01a.prefab) ×1
- [rpgpp_lt_banner_01b](../../../RPGPP_LT/Prefabs/Props/Banners/rpgpp_lt_banner_01b.prefab) ×1
- [rpgpp_lt_barrel_01](../../../RPGPP_LT/Prefabs/Props/Containers/rpgpp_lt_barrel_01.prefab) ×1
- [rpgpp_lt_barrel_02](../../../RPGPP_LT/Prefabs/Props/Containers/rpgpp_lt_barrel_02.prefab) ×2
- [rpgpp_lt_bench_wood_01](../../../RPGPP_LT/Prefabs/Props/Benches/rpgpp_lt_bench_wood_01.prefab) ×1
- [rpgpp_lt_bowl_metal_01](../../../RPGPP_LT/Prefabs/Props/Containers/rpgpp_lt_bowl_metal_01.prefab) ×10
- [rpgpp_lt_bucket_01](../../../RPGPP_LT/Prefabs/Props/Containers/rpgpp_lt_bucket_01.prefab) ×1
- [rpgpp_lt_crate_02](../../../RPGPP_LT/Prefabs/Props/Containers/rpgpp_lt_crate_02.prefab) ×1
- [rpgpp_lt_crate_03](../../../RPGPP_LT/Prefabs/Props/Containers/rpgpp_lt_crate_03.prefab) ×1
- [rpgpp_lt_log_wood_01](../../../RPGPP_LT/Prefabs/Props/Wood/rpgpp_lt_log_wood_01.prefab) ×13
- [rpgpp_lt_log_wood_02a](../../../RPGPP_LT/Prefabs/Props/Wood/rpgpp_lt_log_wood_02a.prefab) ×1
- [rpgpp_lt_log_wood_02b](../../../RPGPP_LT/Prefabs/Props/Wood/rpgpp_lt_log_wood_02b.prefab) ×1
- [rpgpp_lt_sack_open_01](../../../RPGPP_LT/Prefabs/Props/Containers/rpgpp_lt_sack_open_01.prefab) ×1
- [rpgpp_lt_stones_01](../../../RPGPP_LT/Prefabs/Props/Misc/rpgpp_lt_stones_01.prefab) ×17
- [rpgpp_lt_table_01](../../../RPGPP_LT/Prefabs/Props/Tables/rpgpp_lt_table_01.prefab) ×1
- [rpgpp_lt_wagon_01](../../../RPGPP_LT/Prefabs/Props/Misc/rpgpp_lt_wagon_01.prefab) ×2
- [rpgpp_lt_well_01](../../../RPGPP_LT/Prefabs/Props/Misc/rpgpp_lt_well_01.prefab) ×1
