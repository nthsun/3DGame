# SHADOW ARENA — Kiểm kê tài nguyên môi trường

Ngày kiểm tra 12/12/2026 · Unity **6000.6.11f1** · URP **17.6.0** · cấu hình **PC** đang hoạt động trong Editor.

**Kết luận.** Chưa có bộ môi trường bên thứ ba nào được nhập vào thư mục `Assets`. Hình học môi trường hiện nằm trực tiếp trong các scene, phần lớn dựng từ primitive và material màu. Boss Arena còn dùng hai model mẫu từ package Unity. Hai tệp trong [Research](Research/ENVIRONMENT_ASSET_CATALOG.md) chỉ là danh mục lựa chọn. Không có bản demo của các bộ được liệt kê trong catalog.

## 1. Kiểm kê toàn bộ Assets

Đếm tệp nguồn theo định dạng, bỏ qua `.meta`. Material nhúng trong FBX và GameObject đặt trong scene được thống kê riêng.

| Phạm vi | FBX | OBJ / GLB / glTF | Prefab | Material .mat | Texture nguồn | Scene |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Toàn bộ `Assets` | 27 | 0 | 9 | 16 | 7 PNG | 4 |
| Môi trường nhập từ bên thứ ba trong `Assets` | 0 | 0 | 0 | 0 | 0 | 0 |
| Môi trường do dự án dựng trong `Assets` | 0 | 0 | 0 | 7 | 0 | 3 scene SHADOW ARENA |
| Foundation Test · `SampleScene` | 0 | 0 | 0 | 0 riêng | 0 | 1 |
| Mẫu Unity được scene tham chiếu từ `Packages` | 2 | 0 | 0 tệp độc lập | 1 tệp dùng chung | 0 map trên các material mẫu được quan sát | 0 trong `Assets` |

- **27 FBX và 9 prefab** đều thuộc nhân vật, vũ khí, giáp, prefab preview hoặc prefab gameplay. Một số model được đặt làm đạo cụ trong scene. Chúng vẫn là tài nguyên nhân vật theo nguồn và công dụng chính.
- **7 PNG** gồm 5 texture nhân vật, 1 ảnh preview nhân vật và 1 biểu tượng URP. `Assets/_Project/Art/Environment` có 2 tài liệu nghiên cứu tại thời điểm quét, 0 mô hình, prefab, material hoặc texture môi trường.
- **7 material môi trường** gồm `Foundation Stone`, `Foundation Slate`, `Foundation Ember`, `Arena_Basalt`, `Arena_Ember`, `Arena_Slate` và `Arena_Tarnished_Brass`. `Boss_Warning.mat` là material thứ tám có thể thấy trong Arena, dành cho tín hiệu combat, nên được tính riêng.
- **Tài nguyên liên quan** gồm hai asset NavMesh đã bake cho AshenVillage và Boss Arena, 2 URP Pipeline Asset, 2 Renderer Data, 2 Volume Profile và 1 URP Global Settings dùng chung. Không có tệp TerrainData hoặc shader môi trường độc lập trong `Assets`.

## 2. Các nhóm đang dùng và kết quả mở scene

Số renderer môi trường dưới đây tính theo các nhánh bố cục được nêu. Số renderer toàn scene bao gồm cả nhân vật và hiệu ứng.

| Nhóm thực tế | Thành phần kiểm chứng | Phong cách, thế mạnh và hạn chế |
| --- | --- | --- |
| [AshenVillage](../../Scenes/AshenVillage.unity) · Foundation Village | `Village Layout` có 6 renderer gồm nền, đường, hai footprint nhà và hai trụ cổng. Toàn scene có 70 renderer, 1 đèn, 0 Terrain, 0 LODGroup. Có NavMesh. Sương cảnh đang tắt. | Hình khối giản lược tương đồng với Kael, Goblin và Skeleton. Bố cục dùng được để kiểm tra tầm nhìn và combat. Thiếu mái nhà, mặt đứng, props làng và lớp cây trung/hậu cảnh, nên khó tạo chiều sâu hoặc mở rộng thành làng hoàn chỉnh. |
| [BossArena_FallenKnight](../../Scenes/BossArena_FallenKnight.unity) · Arena Architecture | `Arena Layout` có 6 renderer gồm sàn, bục và 4 vách. `Arena Pillars and Braziers` có 40 renderer từ 8 cụm lặp, mỗi cụm gồm chân, cột, đai, bát lửa và than. Toàn scene có 86 renderer, 9 đèn, 0 Terrain, 0 LODGroup. Có NavMesh và fog. | Hợp với Fallen Knight về hình khối stylized, dùng lại được cho bệ, đèn chậu và không gian nghi lễ. Cột lặp và bề mặt phẳng thiếu hoa văn, đá vỡ, lớp cao độ và ngôn ngữ kiến trúc. Phù hợp làm bố cục arena hơn là thư viện lâu đài hay hầm mộ. |
| [MainMenu](../../Scenes/MainMenu.unity) · Foundation Stage | 3 renderer môi trường gồm sàn đá, bệ và khối nhấn phát sáng. Dùng `Foundation Stone` và `Foundation Ember`. | Đủ cho sân khấu mở đầu và bệ đơn giản. Phạm vi sử dụng rộng chỉ ở mức blockout. |
| [SampleScene](../../../Scenes/SampleScene.unity) · Test Environment | 4 renderer môi trường gồm sàn và ba chướng ngại vật. Dùng material Lit từ URP và `Foundation Slate`. | Scene test kích thước và va chạm. Có thể tái sử dụng cách đặt vật cản trong thử nghiệm, giá trị mỹ thuật thấp. |
| Mẫu từ Unity Render Pipelines Core/URP | `BackgroundMesh.fbx` và `SamplesFixture.fbx` đang được Boss Arena tham chiếu. `SamplesFixture` có hai material nhúng `Steel` và `Emissive`. `BackgroundMesh` dùng `Lit.mat` của URP. | Dùng được để tham khảo hình nền hoặc thiết lập ánh sáng. Đây là nội dung mẫu theo package, ít phù hợp làm kiến trúc Dark Fantasy tái sử dụng. |

Cả bốn scene mở được trong Unity Editor và đều nằm trong danh sách scene bật cho build. Không có scene riêng cho WhisperingForest, HollowCatacombs, EmberFortress hoặc ShadowRealm trong ảnh chụp kiểm kê này.

## 3. Kiểm tra kỹ thuật

- **Missing reference.** Dò tất cả scene, 9 prefab và các model FBX, kiểm tra component mất script, prefab mất nguồn, slot material rỗng và các tham chiếu đối tượng đã serialize. Không phát hiện lỗi trong nhóm kiểm tra này. Đối chiếu GUID ngoài tài nguyên tích hợp sẵn cũng không phát hiện tham chiếu thất lạc.
- **URP và texture.** Đọc 53 đối tượng material gồm 16 tệp `.mat` trong `Assets`, 33 material nhúng được gặp khi nạp model/renderers trong `Assets` và 4 material được tham chiếu từ package. Shader ghi tag `UniversalPipeline`, được Editor báo hỗ trợ và không báo lỗi shader trong lượt kiểm tra này. 7 material môi trường của dự án dùng URP/Lit theo màu và thông số bề mặt, hiện không có map texture gán ngoài. Đây là thiếu dữ liệu mỹ thuật, không phải texture bị mất đường dẫn.
- **AshenVillage · Ground.** `Village Layout/Ground` đang dùng [mage_texture.mat](../Characters/Materials/mage_texture.mat). Tham chiếu hợp lệ nhưng dùng atlas của Mage cho mặt đất. Khi được duyệt làm môi trường, nên ưu tiên một material mặt đất chuyên dụng có tỉ lệ UV phù hợp.
- **Boss Arena · Arena Floor.** Sàn tham chiếu material `Brown` nhúng trong [Sword.fbx](../Characters/Weapons/Quaternius/Sword.fbx). Có thể tái dùng `Arena_Basalt` làm màu nền tạm thời ở bước duyệt sau. Việc làm bề mặt đá có họa tiết vẫn cần nguồn texture hoặc gói môi trường.
- **Boss Arena · `BackgroundMesh` chồng sàn.** Render Unity/Metal cho thấy mảng loang có răng cưa trên sàn. Ở cùng góc camera, vệt loang biến mất khi tạm ẩn riêng `BackgroundMesh` trong bộ nhớ của bản sao. Đây là xung đột hiển thị giữa hai bề mặt. Có thể xử lý bằng cách tách bề mặt nền khỏi sàn khi chỉnh scene được duyệt. [Ảnh hiện trạng](/tmp/shadow-arena-environment-audit.zhnnSd/BossArena_FallenKnight_audit.png) · [Ảnh đối chiếu](/tmp/shadow-arena-environment-audit.zhnnSd/BossArena_FallenKnight_without_backdrop.png)
- **Boss Arena · North Boundary.** Vách phía bắc đang dùng `Hidden/Shader Graphs/UITKBasicTemplate` từ `Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/GraphTemplates`. Unity nạp được trong Editor, nhưng đây là phụ thuộc vào template UI của package Editor. Khả năng đóng gói trên Windows chưa được xác minh. Ba vách còn lại đã có material đá `Arena_Slate` dùng URP/Lit.
- **Trùng lặp.** Không có cụm tệp nguồn trùng byte theo SHA-256 hoặc GUID trùng trong `Assets`. Bát lửa và cột lặp trong Arena là instance/hình học cùng kiểu được bố trí nhiều lần. Material khác màu cùng dùng URP/Lit là các biến thể, không phải tệp trùng. Kết quả không đánh đồng hai mesh gần giống về hình dạng nếu chúng có nội dung file khác nhau.
- **Phạm vi xác minh.** Kiểm tra bằng Unity Editor trên bản sao, gồm đọc scene, prefab, dependency và material. Chưa đo hiệu năng, shader variant hoặc bản build Windows. Log import có cảnh báo animation của một số FBX nhân vật, ngoài phạm vi môi trường.
- **Bằng chứng kiểm tra.** [Log Unity](/tmp/shadow-arena-environment-audit.zhnnSd/unity-audit.log) · [Bảng kiểm kê TSV](/tmp/shadow-arena-environment-audit.zhnnSd/asset-probe.tsv) · [Ảnh AshenVillage](/tmp/shadow-arena-environment-audit.zhnnSd/AshenVillage_audit.png)

## 4. Phương án theo khu vực

| Khu vực | Tận dụng tốt nhất từ dự án | Thành phần còn thiếu | Asset đề xuất sau khi duyệt |
| --- | --- | --- | --- |
| **AshenVillage** | Dùng đường, cổng và footprint hiện tại làm mốc layout. Tận dụng `Foundation Slate` cho thử nghiệm. | Nhà gỗ/đá có mặt đứng và mái, nền PBR, tường đá thấp, xe kéo, thùng, hàng rào, đèn dọc đường, cây ở trung cảnh. | **Medieval Village - Stylized Exterior Pack** làm nền. Store ghi URP ở Unity 6000.6.5f1. Có nhà, xe, chợ và prefab để tạo tuyến làng, hợp tỷ lệ với đội hình hiện tại. [Trang sản phẩm](https://assetstore.unity.com/packages/3d/environments/fantasy/medieval-village-stylized-exterior-pack-421084) |
| **WhisperingForest** | Dùng bố cục mặt đất và vùng kiểm thử từ làng để đặt quy mô lối đi. Dùng ý tưởng fog từ Arena làm tham chiếu. | Cây chết xoắn, gốc và rễ lớn, đá phân lớp, lá mục, cây phát sáng và sương sát đất. | **Dark Fantasy Forest & Ruins - Low Poly Stylized Environment**. URP ở Unity 6000.3.22f1, có bối cảnh rừng chết và nhà thờ đổ. Sương sát đất trong demo dùng Full Screen Pass Renderer Feature, các model không có LOD theo tác giả. [Trang sản phẩm](https://assetstore.unity.com/packages/3d/environments/fantasy/dark-fantasy-forest-ruins-low-poly-stylized-environment-432248) |
| **HollowCatacombs** | Dùng cột, chân cột, bệ và bát lửa của Arena làm mẫu nhịp kiến trúc và tương phản sáng tối. | Vòm, hành lang, hốc chôn, quách, xương và tượng hợp chủ đề, bộ sàn/tường có kích thước modular. | **The Crypts - Stylized Dungeon Asset Pack URP**. URP ở Unity 6000.2.14f1. Bộ có thiết kế theo góc nhìn thứ ba. Decal cần Renderer Feature tương ứng. [Trang sản phẩm](https://assetstore.unity.com/packages/3d/environments/dungeons/the-crypts-stylized-dungeon-asset-pack-urp-370136) |
| **EmberFortress** | Tái dùng bát lửa, màu than, vật liệu đồng và ánh sáng ấm để thống nhất nhận diện với Arena. | Cổng lớn, tường thành gãy, tháp, cầu, vách bazan và vật liệu núi lửa. Dung nham chuyển động cần shader/VFX phù hợp. | **Gothic Horror Castle – Modular Kit URP** cho kiến trúc, bảng URP ở Unity 6000.6.0f1. **Stylized Textures Vol. 9 - Volcanic & Infernal** cho bề mặt. Catalog ghi gói Unity của bộ vật liệu dùng Built-in Standard, cần dựng material URP từ map nguồn khi dùng. [Lâu đài](https://assetstore.unity.com/packages/3d/environments/historic/gothic-horror-castle-modular-kit-urp-424130) · [Vật liệu](https://www.fab.com/listings/ccf4ab8a-43e7-4e30-9ab8-ec577305e16c) |
| **ShadowRealm** | Tận dụng phối ánh tím, fog và nhịp cột của Arena làm mẫu ánh sáng. | Nền đi được, cầu và cổng vỡ, đá đảo nổi có mặt dưới phù hợp, tinh thể có emission và hậu cảnh phân tầng. | **Ruined Gate - Modular Fantasy Environment with Ground Builder (URP)** cho cổng và nền, URP ở Unity 6000.5.6f1. **Floating Islands - Low Poly Stylized Modular Pack** của wErTT cho đá và tinh thể. Bộ bổ sung cần vật liệu URP và cân lại màu cho ăn khớp với Ruined Gate. [Ruined Gate](https://assetstore.unity.com/packages/3d/environments/fantasy/ruined-gate-modular-fantasy-environment-with-ground-builder-urp-430512) · [Floating Islands](https://www.fab.com/listings/dc0b2d37-3508-43ec-bf4d-f46e86119b26) |

Các phiên bản trên là thông tin từ listing. Trạng thái hoạt động của các gói đề xuất trong Unity 6000.6.11f1 của dự án cần được kiểm tra sau khi chọn và nhập. Xem [catalog ảnh và giấy phép](Research/ENVIRONMENT_ASSET_CATALOG.html) để so sánh mỹ thuật và lựa chọn ngân sách.

## 5. Có thể bỏ qua khi nhu cầu chỉ là thành phần đã có

| Nhu cầu hẹp | Thành phần tương đương đang có | Mức bao phủ |
| --- | --- | --- |
| Tải kit cột hoặc bệ trơn để dựng bố cục arena | 8 cụm cột và bục hiện tại | Đủ cho tỉ lệ, nhịp kiến trúc và blockout. Đá chạm, vòm và phế tích modular vẫn thiếu. |
| Tải pack chậu lửa tĩnh hoặc vật liệu phát sáng đơn giản | Bát lửa, `Arena_Ember`, `Foundation Ember` và đèn brazier | Đủ cho ánh sáng điểm và đạo cụ tĩnh. Khói, lửa động và tro bay là nhu cầu riêng. |
| Tải shader Lit hoặc pack sàn/tường một màu để chạy thử | URP/Lit, `Foundation Slate`, `Foundation Stone`, `Arena_Basalt`, `Arena_Slate` | Đủ để thử bố cục và va chạm. Bề mặt đá, gỗ, đất và dung nham có texture vẫn có giá trị. |
| Tải pack fog chỉ để có sương theo khoảng cách | Fog Exponential đang bật ở Boss Arena | Đủ để tạo chiều sâu cơ bản từ xa. Sương sát đất phân lớp và tia sáng thể tích là nhu cầu riêng. |

Các mục bỏ qua ở trên áp dụng cho từng công dụng. Chưa có bộ môi trường đầy đủ nào trong dự án trùng với bộ đề xuất. Ưu tiên chọn trước một gói nền cho AshenVillage hoặc WhisperingForest để chốt độ chi tiết và bảng màu. Các props cận cảnh, đá và cây nên theo cùng độ chi tiết với gói nền và hình khối hiện tại của Kael.
