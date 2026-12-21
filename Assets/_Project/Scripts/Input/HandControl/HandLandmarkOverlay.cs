using UnityEngine;
using UnityEngine.UIElements;

namespace ShadowArena.Input
{
    internal sealed class HandLandmarkOverlay : VisualElement
    {
        private static readonly int[] Parent = { -1, 0, 1, 2, 3, 0, 5, 6, 7, 0, 9, 10, 11, 0, 13, 14, 15, 0, 17, 18, 19 };
        private const float VisibleConfidence = .35f;
        private readonly WebcamCombatControl control;

        internal Rect VideoRect { get; set; }
        internal int DrawnJoints { get; private set; }

        internal HandLandmarkOverlay(WebcamCombatControl control)
        {
            this.control = control;
            name = "hand-landmark-overlay";
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = style.top = style.right = style.bottom = 0;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            DrawnJoints = 0;
            var painter = context.painter2D;
            DrawHand(painter, control.LeftHand, new Color(.35f, .94f, .97f));
            DrawHand(painter, control.RightHand, new Color(1f, .70f, .33f));
        }

        private void DrawHand(Painter2D painter, HandGestureRecognizer hand, Color color)
        {
            if (!hand.HasTracking) return;
            painter.strokeColor = color;
            painter.lineWidth = 1.6f;
            for (int index = 1; index < Parent.Length; index++)
            {
                int parent = Parent[index];
                if (hand.JointConfidence(index) < VisibleConfidence || hand.JointConfidence(parent) < VisibleConfidence) continue;
                painter.BeginPath();
                painter.MoveTo(Project(hand.Joint(parent)));
                painter.LineTo(Project(hand.Joint(index)));
                painter.Stroke();
            }

            painter.fillColor = color;
            for (int index = 0; index < Parent.Length; index++)
            {
                if (hand.JointConfidence(index) < VisibleConfidence) continue;
                Vector2 point = Project(hand.Joint(index));
                const float radius = 2.6f;
                painter.BeginPath();
                painter.MoveTo(point + Vector2.up * radius);
                painter.LineTo(point + Vector2.right * radius);
                painter.LineTo(point + Vector2.down * radius);
                painter.LineTo(point + Vector2.left * radius);
                painter.ClosePath();
                painter.Fill();
                DrawnJoints++;
            }
        }

        private Vector2 Project(Vector2 point) =>
            new(VideoRect.x + point.x * VideoRect.width, VideoRect.y + (1f - point.y) * VideoRect.height);
    }
}
