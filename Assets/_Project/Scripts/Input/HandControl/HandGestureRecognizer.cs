using UnityEngine;

namespace ShadowArena.Input
{
    internal enum HandGesture { None, SwipeRight, SwipeLeft, FastSwing, Push, Raised }
    internal enum HandSensitivity { Low, Medium, High }

    internal sealed class HandGestureRecognizer
    {
        private static readonly int[] FingerBase = { 5, 9, 13, 17 };
        private const float CenterSeconds = 1.05f;
        private const float RangeSeconds = 2.8f;

        private HandSide preferred;
        private Vector2 position;
        private Vector2 displacement;
        private float palm;
        private float lastSample = float.NegativeInfinity;
        private float cooldownUntil;
        private float fistFrom = -1f;
        private float openFrom = -1f;
        private float raisedFrom = -1f;
        private bool swipeArmed = true;
        private bool pushArmed = true;
        private bool raisedSent;
        private int quietFrames;
        private float calibrationStart = -1f;
        private Vector2 centerSum;
        private float scaleSum;
        private int centerSamples;
        private Vector2 min;
        private Vector2 max;
        private float peak;
        private bool indexLatched;
        private float pointedAt = -1f;
        private bool openPalm;
        private bool fistPose;
        private string calibrationStatus = "Calibration required";
        private readonly Vector2[] joints = new Vector2[21];
        private readonly float[] jointConfidence = new float[21];
        private int rangeSamples;

        public bool HasTracking { get; private set; }
        public bool Block { get; private set; }
        public bool Pointing { get; private set; }
        public bool SelectTarget { get; private set; }
        public Vector2 Pointer => joints[8];
        public Vector2 Joint(int index) => joints[index];
        public float JointConfidence(int index) => jointConfidence[index];
        public int ReliableJoints(float threshold)
        {
            int count = 0;
            if (HasTracking)
                foreach (float confidence in jointConfidence)
                    if (confidence >= threshold) count++;
            return count;
        }

        internal string DiagnosticPose => !HasTracking ? "none" :
            Pointing ? "index point" : fistPose ? "fist" : openPalm ? "open palm" : "unclassified";

        internal string MovementDiagnosticReason(HandSensitivity sensitivity, float deadZone)
        {
            if (!HasTracking) return "left hand not tracked";
            if (Profile == null) return "left calibration missing or incomplete";
            if (Pointing) return "left hand in targeting pose";
            if (!openPalm) return "left pose is not an open palm";
            return Movement(sensitivity, deadZone) == Vector2.zero ? "inside movement dead zone" : "hand vector emitted";
        }

        public Vector2 Movement(HandSensitivity sensitivity, float deadZone)
        {
            if (!HasTracking || !openPalm || Pointing || Profile == null) return Vector2.zero;
            Vector2 offset = position - Profile.Center;
            float reach = Mathf.Max(.09f, Profile.Reach * .5f * SensitivityFactor(sensitivity));
            float normalized = offset.magnitude / reach;
            if (normalized <= deadZone) return Vector2.zero;
            return offset.normalized * Mathf.Clamp01((normalized - deadZone) / (1f - deadZone));
        }
        public string Hand { get; private set; } = "—";
        public float Confidence { get; private set; }
        public string CalibrationStatus => Profile != null ? "Calibrated" : calibrationStatus;
        public Calibration Profile { get; set; }

        public sealed class Calibration
        {
            public Vector2 Center;
            public float Palm;
            public float Reach;
            public float Speed;
        }

        public void BeginCalibration(float now)
        {
            Profile = null;
            ResetTracking();
            calibrationStart = now;
            centerSum = Vector2.zero;
            scaleSum = 0f;
            centerSamples = rangeSamples = 0;
            min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            max = -min;
            peak = 0f;
            calibrationStatus = "Hold an open palm at screen center";
        }

        public void CancelCalibration()
        {
            calibrationStart = -1f;
            calibrationStatus = "Calibration required";
        }

        public bool Expire(float now, float timeout)
        {
            if (!HasTracking || now - lastSample < timeout) return false;
            ResetTracking();
            return true;
        }

        public void ResetTracking()
        {
            HasTracking = false;
            Block = false;
            openPalm = Pointing = SelectTarget = indexLatched = false;
            pointedAt = -1f;
            preferred = HandSide.Unknown;
            Confidence = 0f;
            Hand = "—";
            lastSample = float.NegativeInfinity;
            fistFrom = openFrom = raisedFrom = -1f;
            displacement = Vector2.zero;
            quietFrames = 0;
            swipeArmed = pushArmed = true;
            raisedSent = false;
        }

        public HandGesture Process(HandPose[] poses, float now, float confidence, HandSensitivity sensitivity, float delay,
            HandSide role, bool combat)
        {
            SelectTarget = false;
            HandPose best = null;
            float quality = 0f;
            float rank = 0f;
            foreach (HandPose pose in poses)
            {
                if (pose.Side != role) continue;
                float q = Mathf.Min(pose.Confidence(0), pose.Confidence(5), pose.Confidence(9), pose.Confidence(17));
                Vector2 wrist = pose.Joint(0);
                if (q < confidence || wrist.x < .045f || wrist.x > .955f || wrist.y < .045f || wrist.y > .955f) continue;
                float score = q + (HasTracking && pose.Side == preferred ? 1f : 0f);
                if (score <= rank) continue;
                best = pose;
                quality = q;
                rank = score;
            }
            if (best == null) return HandGesture.None;

            Vector2 center = (best.Joint(0) + best.Joint(9)) * .5f;
            float size = Vector2.Distance(best.Joint(0), best.Joint(9));
            if (size < .035f) return HandGesture.None;
            bool fresh = !HasTracking || preferred != best.Side || now - lastSample > .32f;
            if (fresh) ResetTracking();
            float dt = fresh ? .08f : Mathf.Clamp(now - lastSample, .025f, .25f);
            Vector2 old = fresh ? center : position;
            float oldPalm = fresh ? size : palm;
            float smoothing = 1f - Mathf.Exp(-dt / .060f);
            position = Vector2.Lerp(old, center, smoothing);
            palm = Mathf.Lerp(oldPalm, size, smoothing);
            Vector2 velocity = (position - old) / dt;
            displacement = displacement * Mathf.Pow(.35f, dt * 5f) + position - old;
            Confidence = quality;
            preferred = best.Side;
            Hand = best.Side.ToString();
            HasTracking = true;
            lastSample = now;
            for (int index = 0; index < joints.Length; index++)
            {
                float certainty = best.Confidence(index);
                if (fresh || jointConfidence[index] < confidence * .65f)
                    joints[index] = best.Joint(index);
                else if (certainty >= confidence * .65f)
                    joints[index] = Vector2.Lerp(joints[index], best.Joint(index), smoothing);
                jointConfidence[index] = certainty;
            }
            ReadFingers(best, confidence, size, out bool fist, out bool open, out bool point);
            openPalm = open;
            fistPose = fist;

            if (calibrationStart >= 0f)
            {
                Calibrate(now, open, velocity);
                return HandGesture.None;
            }

            if (Profile == null) return HandGesture.None;
            if (!combat)
            {
                UpdatePointing(now, point);
                return HandGesture.None;
            }
            if (fresh) return HandGesture.None;

            UpdateGuard(now, fist, open);
            if (fist || Block) return HandGesture.None;

            float factor = SensitivityFactor(sensitivity);
            float speed = Profile.Speed * factor;
            if (velocity.magnitude < speed * .34f)
            {
                if (++quietFrames >= 2) swipeArmed = true;
            }
            else quietFrames = 0;

            if (palm < Profile.Palm * 1.13f) pushArmed = true;

            float raise = Mathf.Clamp(Profile.Reach * .46f, .13f, .23f);
            if (!open || position.y < Profile.Center.y + raise * .70f)
            {
                raisedFrom = -1f;
                raisedSent = false;
            }
            else if (position.y >= Profile.Center.y + raise && velocity.magnitude < .47f && raisedFrom < 0f)
                raisedFrom = now;
            else if (velocity.magnitude >= .55f)
                raisedFrom = -1f;

            if (now < cooldownUntil) return HandGesture.None;
            if (!raisedSent && raisedFrom >= 0f && now - raisedFrom >= .64f)
            {
                raisedSent = true;
                return Fire(HandGesture.Raised, now, delay);
            }

            float growth = (palm - oldPalm) / (dt * Mathf.Max(.035f, oldPalm));
            if (pushArmed && open && palm >= Profile.Palm * (1f + .24f * factor) && growth > .60f * factor &&
                velocity.magnitude < .68f * factor)
            {
                pushArmed = false;
                return Fire(HandGesture.Push, now, delay);
            }

            float horizontal = Mathf.Abs(velocity.x);
            if (swipeArmed && horizontal >= speed && horizontal > Mathf.Abs(velocity.y) * 1.5f &&
                Mathf.Abs(displacement.x) >= Mathf.Clamp(Profile.Reach * .16f * factor, .042f, .105f) &&
                Mathf.Sign(displacement.x) == Mathf.Sign(velocity.x))
            {
                swipeArmed = false;
                var gesture = horizontal >= speed * 1.78f ? HandGesture.FastSwing :
                    velocity.x > 0 ? HandGesture.SwipeRight : HandGesture.SwipeLeft;
                return Fire(gesture, now, delay);
            }
            return HandGesture.None;
        }

        private HandGesture Fire(HandGesture gesture, float now, float delay)
        {
            cooldownUntil = now + delay;
            return gesture;
        }

        private void UpdateGuard(float now, bool fist, bool open)
        {
            if (fist)
            {
                openFrom = -1f;
                if (fistFrom < 0f) fistFrom = now;
                if (now - fistFrom >= .12f) Block = true;
                return;
            }

            fistFrom = -1f;
            if (openFrom < 0f) openFrom = now;
            if (now - openFrom >= (open ? .075f : .20f)) Block = false;
        }

        private static float SensitivityFactor(HandSensitivity sensitivity) =>
            sensitivity == HandSensitivity.Low ? 1.24f : sensitivity == HandSensitivity.High ? .80f : 1f;

        private void UpdatePointing(float now, bool point)
        {
            Pointing = point;
            if (!point)
            {
                indexLatched = false;
                pointedAt = -1f;
                return;
            }
            if (pointedAt < 0f) pointedAt = now;
            if (indexLatched || now - pointedAt < .20f) return;
            indexLatched = SelectTarget = true;
        }

        private static void ReadFingers(HandPose pose, float confidence, float scale, out bool fist, out bool open, out bool point)
        {
            Vector2 wrist = pose.Joint(0);
            int extended = 0;
            int curled = 0;
            bool indexExtended = false;
            foreach (int joint in FingerBase)
            {
                if (pose.Confidence(joint + 1) < confidence *.8f || pose.Confidence(joint + 3) < confidence *.8f) continue;
                Vector2 tip = pose.Joint(joint + 3);
                float tipDistance = Vector2.Distance(tip, wrist);
                float middleDistance = Vector2.Distance(pose.Joint(joint + 1), wrist);
                if (tipDistance > middleDistance + scale * .24f)
                {
                    extended++;
                    indexExtended |= joint == 5;
                }
                else if (tipDistance <= middleDistance + scale *.09f) curled++;
            }
            open = extended >= 3;
            fist = curled >= 3;
            point = indexExtended && curled == 3;
        }

        private void Calibrate(float now, bool open, Vector2 velocity)
        {
            float elapsed = now - calibrationStart;
            if (elapsed < CenterSeconds)
            {
                if (open)
                {
                    centerSum += position;
                    scaleSum += palm;
                    centerSamples++;
                }
                return;
            }

            if (elapsed < CenterSeconds + RangeSeconds)
            {
                calibrationStatus = "Move open hand left, right, up and down";
                if (open)
                {
                    min = Vector2.Min(min, position);
                    max = Vector2.Max(max, position);
                    peak = Mathf.Max(peak, Mathf.Abs(velocity.x));
                    rangeSamples++;
                }
                return;
            }

            calibrationStart = -1f;
            if (centerSamples < 5 || rangeSamples < 10 || max.x - min.x < .12f)
            {
                calibrationStatus = "Calibration incomplete · try again";
                return;
            }
            Profile = new Calibration
            {
                Center = centerSum / centerSamples,
                Palm = scaleSum / centerSamples,
                Reach = Mathf.Clamp(Mathf.Max(max.x-min.x, max.y-min.y), .20f, .78f),
                Speed = Mathf.Clamp(peak * .56f, .66f, 2.25f)
            };
        }
    }
}
