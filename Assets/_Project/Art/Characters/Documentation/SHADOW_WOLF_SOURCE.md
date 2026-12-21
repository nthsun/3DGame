# Nguồn model Shadow Wolf

Shadow Wolf dùng `Wolf.fbx` do Quaternius phát hành trong **Animated animales low poly**, tập **Animal Pack Vol.2**. Asset miễn phí theo CC0 1.0 Universal, cho phép dùng thương mại và chỉnh sửa, không bắt buộc ghi công. [Trang phát hành của Quaternius](https://opengameart.org/content/animated-animales-low-poly) · [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/)

- Tệp trong gói là `Animal Pack Vol.2 by @Quaternius/FBX/Wolf.fbx`.
- Tệp trong Unity là `Assets/_Project/Art/Characters/Monsters/Quaternius/Wolf.fbx`.
- SHA-256 của FBX là `84a55b60ff741c1e7c0e725f9c7b659ef27ad4b658784642c09d191ba9636f0f`.
- Unity nhập rig Generic từ FBX và dùng các clip `WolfArmature|Idle` và `WolfArmature|Walking`. AshenVillage dùng prefab `Shadow_Wolf`, có material URP riêng và chỉnh tỷ lệ, hướng theo rig nguồn.
- Wolf dùng clip đi nhanh kết hợp chuyển động lao tới cho đòn vồ. Phản ứng trúng đòn và ngã chết dùng chuyển động của pivot model cùng màu phản hồi. Bộ nguồn thiếu clip chạy, vồ, trúng đòn và chết riêng.
