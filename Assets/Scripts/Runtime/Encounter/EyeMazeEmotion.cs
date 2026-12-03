using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 만남 화면에서 손님의 감정과 그 감정의 눈 표현 전환을 맡는다.
    /// 디렉터가 매 프레임 Tick을 불러 진행하고, 선택지나 회상이 감정을 바꿀 때 Change를 부른다.
    /// </summary>
    public class EyeMazeEmotion : MonoBehaviour
    {
        // 손님에게 그 감정의 눈 표현이 없을 때 쓰는 기본 표현
        private static readonly EmotionLook DEFAULT_EMOTION_LOOK = new EmotionLook();

        [Header("감정")]
        [Tooltip("지금 손님의 감정. 상담을 시작하면 손님의 시작 감정이 되고, 선택지의 emotion 값으로 바뀐다")]
        [SerializeField] private ClientEmotion _emotion = ClientEmotion.Calm;
        [Tooltip("눈 표현이 바뀌는 시간(초)")]
        [SerializeField] private float _emotionEyeSeconds = 1f;
        [Tooltip("시선 피함으로 동공이 비켜날 수 있는 최대 거리")]
        [SerializeField] private float _gazeShiftMax = 0.05f;
        [Tooltip("평상시 홍채에 섞는 색. 감정별 눈 변화를 꺼 두어 늘 이 색을 쓴다")]
        [SerializeField] private Color _neutralIrisTint = new Color(0.5f, 0.52f, 0.58f, 0.3f);

        private Pupil _pupil;
        // 눈 표현 전환의 시작, 목표, 지금 값과 경과 시간(음수면 전환 중 아님)
        private readonly EmotionLook _lookFrom = new EmotionLook();
        private readonly EmotionLook _lookTo = new EmotionLook();
        private readonly EmotionLook _lookNow = new EmotionLook();
        private float _lookT = -1f;
        // 시선 피함 적용 비율
        private float _gazeShiftWeight = 1f;

        /// <summary>
        /// 감정을 바꾸고 눈 표현 전환을 시작한다.
        /// 전환 중에 다시 바뀌면 진행 중인 전환을 끝 상태로 건너뛴다. 같은 감정이거나 에디트 모드면 아무것도 하지 않는다.
        /// emotion과 c(지금 손님)를 사용하며, _emotion과 눈 표현 전환 상태를 바꾼다.
        /// </summary>
        public void Change(ClientEmotion emotion, ClientCase c)
        {
            if (!Application.isPlaying || emotion == _emotion) return;
            if (_lookT >= 0f)
            {
                _lookNow.CopyFrom(_lookTo);
                _lookT = -1f;
            }

            _emotion = emotion;
            _lookFrom.CopyFrom(_lookNow);
            _lookTo.CopyFrom(LookOf(emotion, c));
            _lookT = 0f;
        }

        /// <summary>
        /// 감정 전환을 한 프레임 진행하고 눈 표현을 눈 그림과 동공에 전달한다.
        /// 들여다보는 동안은 시선 피함을 0으로 두고, 대화로 돌아오면 _emotionEyeSeconds초에 걸쳐 되돌린다.
        /// dt, gazing(들여다보는 중인지), eye(눈 그림)를 사용하며, 전환 상태와 눈 그림, 동공의 감정 값을 바꾼다.
        /// </summary>
        public void Tick(float dt, bool gazing, EyeVisual eye)
        {
            // 감정 눈 표현에 쓸 동공을 처음 한 번 찾는다.
            if (eye != null && _pupil == null) _pupil = eye.GetComponentInChildren<Pupil>(true);
            float eyeSeconds = Mathf.Max(0.01f, _emotionEyeSeconds);
            if (_lookT >= 0f)
            {
                _lookT += dt;
                float t = Mathf.Clamp01(_lookT / eyeSeconds);
                _lookNow.Lerp(_lookFrom, _lookTo, Mathf.SmoothStep(0f, 1f, t));
                if (t >= 1f) _lookT = -1f;
            }
            _gazeShiftWeight = gazing ? 0f : Mathf.MoveTowards(_gazeShiftWeight, 1f, dt / eyeSeconds);
            ApplyLook(eye);
        }

        /// <summary>
        /// 감정을 평온으로 되돌리고, 눈 표현을 연출 없이 평상시 값으로 맞춘다.
        /// c(지금 손님)와 eye(눈 그림)를 사용하며, _emotion, 전환 상태, 눈 그림과 동공의 감정 값을 바꾼다.
        /// </summary>
        public void ResetLook(ClientCase c, EyeVisual eye)
        {
            // 감정별 눈 변화를 끄며 상담의 시작 감정 대신 늘 평온으로 시작함
            _emotion = ClientEmotion.Calm;
            _lookT = -1f;
            _gazeShiftWeight = 1f;
            _lookNow.CopyFrom(LookOf(_emotion, c));
            ApplyLook(eye);
        }

        /// <summary>
        /// 눈 그림과 동공의 감정 입력을 감정 효과 없는 평상시 값으로 둔다. 감정별 눈 변화를 꺼 두었기 때문이다.
        /// eye와 _neutralIrisTint를 사용하며, 눈 그림과 동공의 감정 값을 바꾼다.
        /// </summary>
        private void ApplyLook(EyeVisual eye)
        {
            if (eye == null || _pupil == null) return;
            // 감정별 눈 변화를 끄며 눈꺼풀, 홍채 색, 눈물, 동공 떨림, 시선 피함에 감정 효과 없는 값을 넣음
            eye.EmotionClosed = 0f;
            eye.EmotionTint = _neutralIrisTint;
            eye.EmotionTearLevel = 0f;
            _pupil.EmotionTrembleDistance = 0f;
            _pupil.EmotionTrembleSpeed = 0f;
            _pupil.EmotionShift = Vector2.zero;
        }

        /// <summary>
        /// 손님의 감정 눈 표현을 찾는다. 없으면 기본 표현을 쓴다.
        /// emotion과 c를 사용하며, 눈 표현을 반환한다.
        /// </summary>
        private static EmotionLook LookOf(ClientEmotion emotion, ClientCase c)
        {
            EmotionLook look = c != null ? c.LookOf(emotion) : null;
            return look ?? DEFAULT_EMOTION_LOOK;
        }
    }
}
