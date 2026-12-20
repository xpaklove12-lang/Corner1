using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 대화에서 고른 답의 감정을 우선하고 지정하기 전에는 서술을 따라 내담자의 표정을 바꾼다.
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

        [Header("미로 문답 표정")]
        [SerializeField] private ClientTalk _talk;
        [SerializeField] private Sprite _caughtSprite;
        [SerializeField] private Sprite _shockSprite;
        [SerializeField] private Sprite _tiredSprite;
        private Sprite _target;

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
        // 다음 표정이 나타난 정도
        private float _shown;

        void Awake()
        {
            _target = _calmSprite = _face.sprite;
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
            Sprite next = _smiling ? _smileSprite : _calmSprite;
            if (_talk != null && _talk.Expression.HasValue && (_talk.IsPlaying || visible))
            {
                next = _talk.Expression.Value switch
                {
                    ClientEmotion.Guarded => _caughtSprite,
                    ClientEmotion.Anxious => _shockSprite,
                    ClientEmotion.Sad => _tiredSprite,
                    ClientEmotion.Relieved => _smileSprite,
                    _ => _calmSprite
                };
            }
            if (next == null) next = _calmSprite;
            if (next != _target)
            {
                if (_shown > 0.5f) _face.sprite = _target;
                _target = next;
                _shown = 0f;
            }
            if (_face.sprite != _target)
                _shown = visible ? Mathf.MoveTowards(_shown, 1f, Time.deltaTime / _dissolveSeconds) : 1f;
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
        /// 현재 그림과 목표 그림, 진행률을 사용해 덧그림을 서서히 나타낸다.
        /// 전환을 마치면 본 그림의 스프라이트와 재질을 확정하고 덧그림을 끈다.
        /// </summary>
        private void Apply()
        {
            if (_shown >= 1f)
            {
                _face.sprite = _target;
                _shown = 0f;
            }
            if (_calmMaterial != null)
            {
                _face.sharedMaterial = _face.sprite == _calmSprite ? _calmMaterial : _faceMaterial;
                _overlay.sharedMaterial = _target == _calmSprite ? _calmMaterial : _overlayMaterial;
            }
            _overlay.enabled = _face.enabled && _shown > 0f;
            if (!_overlay.enabled) return;
            _overlay.sprite = _target;
            Color color = _face.color;
            color.a *= Mathf.SmoothStep(0f, 1f, _shown);
            _overlay.color = color;
        }

        /// <summary>대사 line에 표정 단서 words 중 하나라도 포함됐으면 true를 반환한다.</summary>
        private static bool ContainsAny(string line, string[] words) =>
            Array.Exists(words, word => line.Contains(word));
    }
}
