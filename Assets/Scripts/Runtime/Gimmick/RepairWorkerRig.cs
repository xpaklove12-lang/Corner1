using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 멈춘 수리 목록 게임에서 망치질하는 사람을 망치에 맞춰 그린다. 몸은 망치를 따라 옆으로 옮겨 가고, 위팔과 아래팔 두 마디로 손이 망치 손잡이 끝을 쥔다.
    /// 망치를 던진 뒤에는 손이 내려가고 고개를 떨군다. 몸과 팔, 머리는 프리팹에 저장된 UI다.
    /// </summary>
    public class RepairWorkerRig
    {
        /// <summary>사람을 그릴 때 쓰는 Inspector 값</summary>
        public struct Pose
        {
            /// <summary>망치 손잡이 끝에서 몸 기준점까지의 가로 거리(px)</summary>
            public float GapX;
            /// <summary>몸이 망치를 따라 옮겨 가는 빠르기</summary>
            public float Follow;
            /// <summary>몸 기준점에서 어깨까지(px)</summary>
            public Vector2 Shoulder;
            public float UpperArmLength;
            public float ForeArmLength;
            public bool ElbowClockwise;
            /// <summary>망치를 던진 뒤 고개를 떨구는 각도</summary>
            public float HeadDropAngle;
            /// <summary>망치를 던진 뒤 손이 내려가 머무는 자리(어깨 기준, px)</summary>
            public Vector2 RestHand;
        }

        private readonly RectTransform _body;
        private readonly RectTransform _upperArm;
        private readonly RectTransform _foreArm;
        private readonly RectTransform _head;

        /// <summary>
        /// 사람 UI를 받아 만든다.
        /// body(몸), upperArm, foreArm, head를 사용하며, 그릴 UI를 정한다.
        /// </summary>
        public RepairWorkerRig(RectTransform body, RectTransform upperArm, RectTransform foreArm, RectTransform head)
        {
            _body = body;
            _upperArm = upperArm;
            _foreArm = foreArm;
            _head = head;
        }

        /// <summary>
        /// 망치를 쥔 사람을 그린다. 몸은 망치를 따라 옮겨 가되, 망치가 갑자기 멀리 옮겨 가도 손이 손잡이에서 떨어지지 않게 팔이 닿는 거리 안으로 당긴다.
        /// dt, snap(바로 맞출지), grip(망치 손잡이 끝 자리), p(그리기 값)를 사용하며, 몸 자리와 팔을 바꾼다.
        /// </summary>
        public void Hold(float dt, bool snap, Vector2 grip, in Pose p)
        {
            Vector2 body = _body.anchoredPosition;
            float target = grip.x + p.GapX;
            body.x = snap ? target : Mathf.Lerp(body.x, target, 1f - Mathf.Exp(-p.Follow * dt));
            float reach = p.UpperArmLength + p.ForeArmLength - 1f;
            float dy = grip.y - (body.y + p.Shoulder.y);
            float dxMax = Mathf.Sqrt(Mathf.Max(0f, reach * reach - dy * dy));
            body.x = Mathf.Clamp(body.x, grip.x - dxMax - p.Shoulder.x, grip.x + dxMax - p.Shoulder.x);
            _body.anchoredPosition = body;
            PlaceArm(body + p.Shoulder, grip, p);
        }

        /// <summary>
        /// 망치를 던진 뒤 던진 손이 천천히 내려가고 고개가 떨어진다. 몸은 그 자리에 둔다.
        /// t(0~1, 던진 뒤 지난 비율), throwFrom(던진 순간의 손 자리), p(그리기 값)를 사용하며, 팔과 머리 각도를 바꾼다.
        /// </summary>
        public void Slump(float t, Vector2 throwFrom, in Pose p)
        {
            Vector2 shoulder = _body.anchoredPosition + p.Shoulder;
            Vector2 hand = Vector2.Lerp(throwFrom, shoulder + p.RestHand, t);
            _head.localEulerAngles = new Vector3(0f, 0f, p.HeadDropAngle * t);
            PlaceArm(shoulder, hand, p);
        }

        /// <summary>
        /// 어깨에서 손까지 위팔과 아래팔 두 마디로 잇는다. 닿지 않으면 손 쪽으로 쭉 뻗는다.
        /// shoulder, hand, p(두 팔의 관절 사이 길이와 팔꿈치 굽는 쪽)를 사용하며, 위팔과 아래팔의 자리와 각도를 바꾼다.
        /// </summary>
        private void PlaceArm(Vector2 shoulder, Vector2 hand, in Pose p)
        {
            float a = p.UpperArmLength;
            float b = p.ForeArmLength;
            Vector2 d = hand - shoulder;
            float dist = Mathf.Clamp(d.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.01f);
            float baseAngle = Mathf.Atan2(d.y, d.x);
            float bend = Mathf.Acos(Mathf.Clamp((a * a + dist * dist - b * b) / (2f * a * dist), -1f, 1f)) * (p.ElbowClockwise ? -1f : 1f);
            float upper = baseAngle + bend;
            Vector2 elbow = shoulder + new Vector2(Mathf.Cos(upper), Mathf.Sin(upper)) * a;
            Vector2 fore = hand - elbow;
            _upperArm.anchoredPosition = shoulder;
            _upperArm.localEulerAngles = new Vector3(0f, 0f, upper * Mathf.Rad2Deg);
            _foreArm.anchoredPosition = elbow;
            _foreArm.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(fore.y, fore.x) * Mathf.Rad2Deg);
        }
    }
}
