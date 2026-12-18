using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 대화 칸에 웃는다는 줄이 나오면 내담자 그림을 웃는 그림으로 디졸브하고, 웃음을 거두는 줄이 나오면 원래 그림으로 되돌린다.
    /// 두 그림은 크기와 윤곽이 같아야 한다. 덧그림이 원래 그림 위에서 짙어지고, 다 짙어지면 원래 그림을 바꾼 뒤 덧그림을 끈다.
    /// </summary>
    [DefaultExecutionOrder(-1)]
    public class SmileDissolve : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("지금 대화 칸에 보이는 글을 아는 컴포넌트. IDialogueHost를 구현해야 한다(상담 씬은 디렉터, 눈 실험은 조각 설명 대화)")]
        [SerializeField] private MonoBehaviour _host;
        [Tooltip("표정을 바꿀 내담자 그림. 씬에 저장된 스프라이트가 평상시 표정이다")]
        [SerializeField] private SpriteRenderer _face;
        [Tooltip("디졸브하는 동안 내담자 그림 바로 위에 겹쳐 그릴 그림")]
        [SerializeField] private SpriteRenderer _overlay;
        [Tooltip("웃는 표정의 스프라이트")]
        [SerializeField] private Sprite _smileSprite;
        [Tooltip("평상시 그림에만 사용할 재질. 비워 두면 각 그림의 기존 재질을 유지한다.")]
        [SerializeField] private Material _calmMaterial;
        private Material _faceMaterial;
        private Material _overlayMaterial;

        [Header("글")]
        [Tooltip("서술이나 말에 이 중 하나가 있으면 웃는 표정이 된다")]
        [SerializeField] private string[] _smileWords = { "웃는다", "바로 그 앞에", "웃으며" };
        [Tooltip("서술이나 말에 이 중 하나가 있으면 평상시 표정으로 돌아온다. 그 전까지는 웃는 표정이 이어진다")]
        [SerializeField] private string[] _calmWords = { "웃음이", "입술을", "입을 다문다", "숨을 길게", "돌아본다" };

        [Header("움직임")]
        [Tooltip("표정이 다 바뀌기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _dissolveSeconds = 1f;

        private readonly DialogueView _view = new DialogueView();
        private Sprite _calmSprite;
        private string _line = "";
        private bool _smiling;
        // 웃는 표정이 나타난 정도 (0~1)
        private float _shown;

        void Awake()
        {
            _calmSprite = _face.sprite;
            if (_calmMaterial != null)
            {
                _faceMaterial = _face.sharedMaterial;
                _overlayMaterial = _overlay.sharedMaterial;
                _face.sharedMaterial = _calmMaterial;
            }
            Apply();
        }

        void LateUpdate()
        {
            ReadLine();
            bool visible = _face.enabled && _face.color.a > 0f;
            // 대화가 끝나 그림이 사라지면 다음 대화는 평상시 표정에서 시작한다.
            if (!visible && _line.Length == 0) _smiling = false;
            float target = _smiling ? 1f : 0f;
            // 보이지 않는 동안에는 바로 바꿔, 웃는 줄로 시작하는 대화는 처음부터 웃는 얼굴로 나타난다.
            _shown = visible ? Mathf.MoveTowards(_shown, target, Time.deltaTime / _dissolveSeconds) : target;
            Apply();
        }

        /// <summary>
        /// 대화 칸의 글이 바뀌었으면 새 줄을 읽어 웃는지를 정한다. 정해 둔 낱말이 없는 줄에서는 지금 표정을 잇는다.
        /// _host가 채운 글, _smileWords, _calmWords를 사용하며, _line과 _smiling을 바꾼다.
        /// </summary>
        private void ReadLine()
        {
            _view.Clear();
            ((IDialogueHost)_host).FillView(_view);
            string line = _view.Message ?? "";
            if (line == _line) return;
            _line = line;
            if (ContainsAny(line, _smileWords)) _smiling = true;
            else if (ContainsAny(line, _calmWords)) _smiling = false;
        }

        /// <summary>
        /// 웃는 표정이 나타난 정도를 두 그림에 칠한다. 바뀌는 중이 아니면 덧그림은 그리지 않는다.
        /// _shown, 두 표정과 내담자 그림의 색을 사용하며, 두 그림의 스프라이트, 평상시 재질, 색과 보이는지를 바꾼다.
        /// </summary>
        private void Apply()
        {
            Sprite previous = _face.sprite;
            if (_shown <= 0f) _face.sprite = _calmSprite;
            else if (_shown >= 1f) _face.sprite = _smileSprite;
            bool toSmile = _face.sprite == _calmSprite;
            if (_calmMaterial != null && previous != _face.sprite)
            {
                _face.sharedMaterial = toSmile ? _calmMaterial : _faceMaterial;
                _overlay.sharedMaterial = toSmile ? _overlayMaterial : _calmMaterial;
            }
            bool changing = _shown > 0f && _shown < 1f;
            _overlay.enabled = changing && _face.enabled;
            if (!changing) return;
            _overlay.sprite = toSmile ? _smileSprite : _calmSprite;
            Color color = _face.color;
            color.a *= Mathf.SmoothStep(0f, 1f, toSmile ? _shown : 1f - _shown);
            _overlay.color = color;
        }

        /// <summary>
        /// 글에 낱말 중 하나라도 들어 있는지 본다.
        /// line과 words를 사용하며, 있으면 true를 반환한다.
        /// </summary>
        private static bool ContainsAny(string line, string[] words) =>
            Array.Exists(words, word => line.Contains(word));
    }
}
