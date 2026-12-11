using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 내담자가 동요하는 동안 내담자 그림 위에 표정 그림을 디졸브로 겹친다. 동요가 시작되고 잠시 뒤 놀란 얼굴이 나타나고, 실패 엔딩에서 내담자가 말을 꺼내면 들킨 얼굴로 바뀐다.
    /// 놀란 그림과 들킨 그림의 윤곽이 각각 아래 그림을 다 덮어야 아래 그림이 비쳐 나오지 않는다.
    /// </summary>
    public class PanicFace : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("동요하는지를 알려 주는 눈의 동요")]
        [SerializeField] private EyePanic _panic;
        [Tooltip("실패 엔딩에서 내담자가 말을 꺼냈는지를 알려 주는 내담자와의 대화")]
        [SerializeField] private ClientTalk _talk;
        [Tooltip("표정 그림이 덮을 내담자 그림. 색과 진하기를 따라간다")]
        [SerializeField] private SpriteRenderer _face;
        [Tooltip("동요가 시작되고 잠시 뒤 내담자 그림 위에 겹칠 놀란 그림")]
        [SerializeField] private SpriteRenderer _shock;
        [Tooltip("놀란 그림 위에 겹칠 들킨 그림")]
        [SerializeField] private SpriteRenderer _caught;

        [Header("움직임")]
        [Tooltip("동요가 시작된 뒤 놀란 그림이 나타나기 시작할 때까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _shockDelay = 2f;
        [Tooltip("놀란 그림이 나타나기 시작해 다 나타나기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _shockSeconds = 1.5f;
        [Tooltip("놀란 그림에서 들킨 그림으로 다 바뀌기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _caughtSeconds = 1.2f;

        // 동요가 시작된 뒤 지난 시간(초)과 놀란 그림, 들킨 그림이 나타난 정도(0~1)
        private float _t;
        private float _shockShown;
        private float _caughtShown;

        void Awake()
        {
            Paint();
        }

        void LateUpdate()
        {
            if (_panic.IsActive)
            {
                _t += Time.deltaTime;
                if (_t >= _shockDelay) _shockShown = Mathf.MoveTowards(_shockShown, 1f, Time.deltaTime / _shockSeconds);
                if (_talk.HasSpokenInEnding) _caughtShown = Mathf.MoveTowards(_caughtShown, 1f, Time.deltaTime / _caughtSeconds);
            }
            else if (_t <= 0f) return;
            // 동요가 멈춰도 내담자 그림이 사라질 때까지는 지금 얼굴로 함께 사라진다.
            else if (!_face.enabled)
            {
                _t = 0f;
                _shockShown = 0f;
                _caughtShown = 0f;
            }
            Paint();
        }

        /// <summary>
        /// 나타난 정도를 놀란 그림과 들킨 그림에 칠한다.
        /// _shockShown과 _caughtShown을 사용하며, 두 그림의 색과 보이는지를 바꾼다.
        /// </summary>
        private void Paint()
        {
            PaintOver(_shock, _shockShown);
            PaintOver(_caught, _caughtShown);
        }

        /// <summary>
        /// 겹친 그림 하나를 내담자 그림의 색에 진하기를 곱해 칠한다. 나타나지 않았으면 그리지 않는다.
        /// target, shown(0~1), 내담자 그림의 색과 보이는지를 사용하며, target의 색과 보이는지를 바꾼다.
        /// </summary>
        private void PaintOver(SpriteRenderer target, float shown)
        {
            Color color = _face.color;
            color.a *= Mathf.SmoothStep(0f, 1f, shown);
            target.color = color;
            target.enabled = _face.enabled && color.a > 0f;
        }
    }
}
