# Shadow Arena — Phase 2A Rig Validation

**Kết quả bàn giao:** Skell_Warrior đã xuất FBX và có Generic Avatar hợp lệ trong Unity. Minotaur đạt kiểm tra rig và biến dạng trong Blender. Phase 2A dừng trước phần phục kích vì chưa có clip chiến đấu đã được kiểm chứng trên rig mới.

## Nguồn và kết quả Blender

Mở bản tạm của `Monsters Pack Master.blend` bằng Blender 5.0.1. Tệp chứa các mesh rigged riêng với các mesh dùng để trình bày và có 0 Action. Đo kích thước mesh đã qua modifier ở tư thế rest theo trục Blender X ngang, Y sâu, Z cao.

| Mẫu | Xương / root | Skin weights | Kích thước ngang × sâu × cao |
|---|---|---|---|
| Skell_Warrior | 38 / `spine` | 747/747 đỉnh nguồn có ảnh hưởng từ xương deform | 1.7054 × 0.3535 × 1.8553 |
| Minotaur | 34 / `spine.006` | 346/346 đỉnh nguồn có ảnh hưởng từ xương deform, 642 đỉnh sau Mirror | 2.6725 × 0.6362 × 1.9868 |
| WereWolf, khảo sát cho prototype rừng | 60 / `spine.006` | 424/424 đỉnh nguồn có ảnh hưởng từ xương deform, 787 đỉnh sau Mirror | 2.7632 × 0.7337 × 2.0723 |

Skell_Warrior và Minotaur đều có chuỗi thân, vai, tay, đùi, cẳng chân và bàn chân nối từ root. So sánh mặt lưới rest với mặt lưới chỉ tắt Armature cho sai lệch tối đa dưới 0,000001 đơn vị trên cả hai mẫu. Xoay riêng tay trên trái và đùi trái 23° cho biến dạng trên các vùng tương ứng. Minotaur có 66 và 159 đỉnh đánh giá dịch chuyển trong hai phép thử, với độ dịch chuyển cực đại 0,405 và 0,386. Các phép xoay dùng để kiểm tra skinning và diễn ra trong bộ nhớ.

## FBX và kết quả Unity

Xuất mesh `skell_war` và armature `Skell Warrior Rig` thành [Skell_Warrior_RigValidation.fbx](Skell_Warrior_RigValidation.fbx). Bản xuất đặt chân tại gốc sàn, giữ tỷ lệ nguồn và dùng material URP cùng atlas gốc qua [ModelImporter metadata](Skell_Warrior_RigValidation.fbx.meta). Lượt xuất đầu tạo scale node 100 do cách ghi đơn vị FBX. Bản bàn giao ghi đơn vị ở cấp FBX và đã kiểm tra lại với scale node (1, 1, 1).

Unity 6000.6.11f1 trên bản sao xác nhận Generic Avatar hợp lệ, 38 xương được resolve, một bind matrix cho mỗi xương và 3.102 đỉnh Unity có tổng weights bằng 1 sau import. Sai lệch bind pose tối đa là 0,0000005 đơn vị. Bounds Unity theo X × Y × Z là 1.7054 × 1.8553 × 0.3535 và chân ở Y = 0. Xoay 23° trên `upper_arm.L` làm 394 đỉnh dịch chuyển, cực đại 0,2707. Thử `thigh.L` cho 422 đỉnh dịch chuyển, cực đại 0,3985. FBX có 0 clip và phục vụ xác minh rig.

Số đo phía trên là kích thước mesh tại rest pose. Bán kính va chạm, khoảng trống khi xoay và khả năng vượt đoạn hẹp cần được đo trên prefab boss có collider và animation.

## Animation và điểm dừng

[Dữ liệu KayKit Skeletons CC0](../../Imported/KayKit/Skeletons_LICENSE.txt) có sẵn trong dự án. Unity xác nhận FBX KayKit có Idle, Walking_A, Running_A, các đòn cận chiến, Hit_A/Hit_B, Block và Death_A/Death_B. Rig KayKit dùng các tên và đường dẫn như `root/hips` và `upperarm.l`. Rig mới dùng `spine` và `upper_arm.L`. Các clip Generic cần retarget và bake sang đúng hierarchy của boss trước khi dùng. [Universal Animation Library 2 của Quaternius](https://quaternius.com/packs/universalanimationlibrary2.html) có phần miễn phí CC0 dùng rig humanoid làm nguồn retarget. Với WereWolf, các khớp bàn tay và tư thế tấn công cần được kiểm tra hoặc keyframe riêng.

Chưa tích hợp clip và chưa có prefab boss, director hay spawn point. Chưa chạy Play Mode để nghiệm thu di chuyển, combat, dọn dẹp hoặc hồi quy. Dữ liệu NavMesh từ kiểm kê trước gồm 445 tam giác và 7/7 tuyến chính PathComplete cho AshenVillage preview, 1.819 tam giác và 10/10 tuyến chính PathComplete cho WhisperingForest. Hai scene, các scene bảo vệ, FBX nguồn và dữ liệu NavMesh đã được đối chiếu byte với bản sao từ buổi kiểm kê. Các tệp bàn giao gồm FBX, metadata Unity và báo cáo này.
