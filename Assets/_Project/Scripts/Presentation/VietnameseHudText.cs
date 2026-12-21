using ShadowArena.Combat;

namespace ShadowArena.Presentation
{
    internal static class VietnameseHudText
    {
        internal static string Combat(CombatState state) => state switch
        {
            CombatState.Ready => "Sẵn sàng",
            CombatState.Attacking => "Đang tấn công",
            CombatState.Blocking => "Đang đỡ đòn",
            CombatState.Dodging => "Đang né",
            CombatState.HitStun => "Choáng",
            CombatState.Dead => "Đã gục ngã",
            _ => "—"
        };

        internal static string Enemy(string name) => name.Replace('_', ' ')
            .Replace("Goblin Scout", "Trinh sát Goblin")
            .Replace("Skeleton Warrior", "Chiến binh xương")
            .Replace("Shadow Wolf", "Sói bóng tối");

        internal static string Camera(string status)
        {
            if (status.StartsWith("Camera Error · ", System.StringComparison.Ordinal))
                return "Lỗi camera · " + Camera(status["Camera Error · ".Length..]);
            if (status.StartsWith("Hand Detected · ", System.StringComparison.Ordinal))
                return "Đã nhận diện tay · " + status["Hand Detected · ".Length..].Replace(" observed", " tay");
            return status switch
            {
                "CAMERA ERROR" => "LỖI CAMERA",
                "WEBCAM OFF" => "WEBCAM ĐANG TẮT",
                "WEBCAM ON" => "WEBCAM ĐANG BẬT",
                "CAMERA INITIALIZING" => "ĐANG MỞ CAMERA",
                "HAND DETECTED" => "ĐÃ NHẬN DIỆN TAY",
                "TRACKING LOST" => "MẤT DẤU BÀN TAY",
                "Camera Off" => "Camera đang tắt",
                "Camera Ready" => "Camera đã sẵn sàng",
                "Initializing" => "Đang mở camera",
                "Initializing · Switching camera" => "Đang đổi camera",
                "Hand tracking off" => "Nhận diện tay đang tắt",
                "Tracking Lost" => "Mất dấu bàn tay",
                "Waiting for hand" => "Đang chờ bàn tay vào khung hình",
                "Waiting for a camera sample" => "Đang chờ khung hình từ camera",
                "Hand left frame or landmarks lost confidence" => "Tay đã ra khỏi khung hình hoặc các khớp tay bị che khuất",
                "No hand in view. Light your palm and keep the wrist in frame." => "Chưa thấy tay. Chiếu sáng lòng bàn tay và giữ cổ tay trong khung hình.",
                "Hand visible. Keep wrist and fingertips in frame for reliable landmarks." => "Đã thấy tay. Giữ cổ tay và đầu ngón tay trong khung hình.",
                "Hand tracking unavailable." => "Không thể nhận diện bàn tay.",
                "Hand tracking requires macOS 12 or later." => "Nhận diện tay yêu cầu macOS 12 trở lên.",
                "Camera reserved by PS Hand Tracking, or camera lock unavailable. Close the Terminal tracker and retry." =>
                    "Camera đang được PS sử dụng hoặc không thể cấp quyền dùng riêng. Tắt trình nhận diện trong Terminal rồi thử lại.",
                "Turn off PS input (F6) and close its Terminal camera before using Unity Webcam." =>
                    "Tắt điều khiển PS bằng F6 và dừng camera trong Terminal trước khi dùng webcam Unity.",
                "Allow camera access in the macOS prompt. Check System Settings → Privacy & Security → Camera." =>
                    "Hãy cấp quyền camera khi macOS hỏi. Kiểm tra Cài đặt hệ thống → Quyền riêng tư & Bảo mật → Camera.",
                "Camera access denied or restricted. Allow Unity in macOS System Settings → Privacy & Security → Camera, then try again." =>
                    "Camera chưa được cấp quyền. Cho phép Unity trong Cài đặt hệ thống → Quyền riêng tư & Bảo mật → Camera rồi thử lại.",
                "No camera detected. Connect a webcam and try again." => "Không tìm thấy camera. Kết nối webcam rồi thử lại.",
                "Camera disconnected. Reconnect it and try again." => "Camera đã ngắt kết nối. Cắm lại rồi thử lại.",
                "No frames received. Check the connection or close other apps using the camera." =>
                    "Không nhận được hình ảnh. Kiểm tra kết nối hoặc đóng ứng dụng khác đang dùng camera.",
                _ => status
            };
        }

        internal static string Gesture(string text) => text
            .Replace("Swipe right · Light", "Vung phải · đánh nhẹ")
            .Replace("Swipe left · Light", "Vung trái · đánh nhẹ")
            .Replace("Fast swing · Heavy", "Vung nhanh · đánh mạnh")
            .Replace("Palm push · Shadow Slash", "Đẩy tay · Chém bóng")
            .Replace("Raised palm · Shadow Burst", "Giơ tay · Bùng nổ bóng tối")
            .Replace("Fist · Block", "Nắm tay · đỡ đòn");

        internal static string Command(string text) => Gesture(text)
            .Replace("Input · ", "Lệnh · ").Replace("Keyboard & Mouse", "Bàn phím và chuột")
            .Replace("Paused", "Tạm dừng").Replace("Block", "Đỡ đòn").Replace("Target", "Chọn mục tiêu")
            .Replace("Stop", "Dừng").Replace("Run ", "Chạy ").Replace("Walk ", "Đi ");

        internal static string Calibration(string text) => text
            .Replace("Left · ", "Tay trái · ").Replace("Right · ", "Tay phải · ")
            .Replace("Hold an open palm at screen center", "Giữ bàn tay mở ở giữa khung hình")
            .Replace("Move open hand left, right, up and down", "Đưa bàn tay mở sang trái, phải, lên và xuống")
            .Replace("Calibration incomplete · try again", "Hiệu chỉnh chưa xong · thử lại")
            .Replace("Calibration required", "Cần hiệu chỉnh").Replace("Calibrated", "Đã hiệu chỉnh");

        internal static string Target(string status) =>
            status switch { "off" => "Tắt", "Pointer" => "Con trỏ", "Reticle" => "Tâm ngắm", _ => Enemy(status).Replace(" HP", " Máu") };

        internal static string Feedback(string message) => Enemy(message).Replace(" HP", " Máu")
            .Replace("PERFECT PARRY", "ĐỠ ĐÒN HOÀN HẢO")
            .Replace("BLOCK  ", "ĐỠ ĐÒN  ")
            .Replace("DODGE · no damage", "NÉ ĐÒN · không mất máu")
            .Replace("HIT  ", "TRÚNG ĐÒN  ")
            .Replace(" · defeated", " · đã bị hạ")
            .Replace("KAEL DEFEATED · press R to reset practice", "KAEL ĐÃ GỤC NGÃ · nhấn [F / X] để trở lại")
            .Replace("KAEL DEFEATED", "KAEL ĐÃ GỤC NGÃ")
            .Replace("Heavy attack", "Đánh mạnh")
            .Replace("Light combo", "Liên kích nhẹ")
            .Replace("Magic needs mana", "Không đủ Mana để thi triển")
            .Replace("Shadow Slash", "Chém bóng")
            .Replace("Shadow Step", "Lướt bóng")
            .Replace("Shadow Burst", "Bùng nổ bóng tối");
    }
}
