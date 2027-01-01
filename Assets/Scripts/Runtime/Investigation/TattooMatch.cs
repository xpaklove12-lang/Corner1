using System;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>눈 주인의 기사에서 시신의 문신을 누르면 기사 사진을 그 문신까지 확대하고, 눈 사진의 문신과 나란히 놓고, 본뜬 선을 옮겨 겹쳐 같은 문신인지 보여 주는 화면.</summary>
    public sealed class TattooMatch : MonoBehaviour
    {
        // 프레임이 길어도 과정을 건너뛰지 않게 한 번에 흐르는 시간을 제한한다.
        private const float LONGEST_STEP = 0.05f;

        /// <summary>대조가 진행된 정도</summary>
        private enum Step { Waiting, Zooming, Opening, Matching, Same, Named, Done }

        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textMatching;
        [SerializeField] private LocalizedString _textSame;

        [Header("대조")]
        [Tooltip("기사 사진 속 문신 위에 놓은 보이지 않는 단추")]
        [SerializeField] private Button _tattoo;
        [Tooltip("기사 사진을 덮고 두 문신을 나란히 보이는 묶음")]
        [SerializeField] private CanvasGroup _view;
        [Tooltip("대조 묶음 안의 눈 사진. 묶음이 다 떠오른 뒤에 켠다")]
        [SerializeField] private GameObject _eye;
        [Tooltip("문신을 본뜬 선")]
        [SerializeField] private RectTransform _trace;
        [SerializeField] private Image _traceImage;
        [Tooltip("본뜬 선이 놓일 자리. 기사의 문신에 맞춘다")]
        [SerializeField] private RectTransform _from;
        [Tooltip("본뜬 선을 옮길 자리. 눈 사진의 문신에 맞춘다")]
        [SerializeField] private RectTransform _to;

        [Header("기사 사진 확대")]
        [Tooltip("문신을 누르면 확대할 기사 사진")]
        [SerializeField] private RawImage _photo;
        [Tooltip("다 확대했을 때 보이는 사진의 범위. 이때 사진 속 문신이 나란히 놓일 기사의 문신과 같은 자리, 같은 크기가 되게 맞춘다")]
        [SerializeField] private Rect _zoomedView = new Rect(0.4297f, 0.1957f, 0.2486f, 0.249f);
        private Rect _wholeView;

        [Header("시간(초)")]
        [Tooltip("기사 사진을 문신까지 확대하는 시간")]
        [SerializeField, Min(0.01f)] private float _zoomSeconds = 1.4f;
        [Tooltip("확대한 사진 위에 대조 묶음이 떠오르는 시간. 그 뒤에 눈 사진이 나온다")]
        [SerializeField, Min(0.01f)] private float _openSeconds = 0.5f;
        [Tooltip("기사의 문신을 본뜨는 시간")]
        [SerializeField, Min(0.01f)] private float _drawSeconds = 1f;
        [Tooltip("본뜬 선을 눈 사진으로 옮기는 시간")]
        [SerializeField, Min(0.01f)] private float _moveSeconds = 1.4f;
        [Tooltip("같은 문신이라고 알린 뒤 눈 주인을 적을 때까지의 시간")]
        [SerializeField, Min(0f)] private float _sameSeconds = 1.6f;
        [Tooltip("눈 주인을 적은 뒤 신원 기록표가 뜰 때까지의 시간")]
        [SerializeField, Min(0f)] private float _nameSeconds = 2f;
        private Step _step;
        private float _elapsed;

        /// <summary>안내할 글이 바뀌면 알린다.</summary>
        internal event Action Changed;
        /// <summary>눈 주인을 적고 잠시 보여 준 뒤 한 번 알린다.</summary>
        internal event Action Finished;

        /// <summary>문신을 눌러 대조를 시작했는지</summary>
        internal bool Started => _step != Step.Waiting;
        /// <summary>대조가 진행되는 중인지</summary>
        internal bool Busy => _step != Step.Waiting && _step != Step.Done;

        void Awake()
        {
            _wholeView = _photo.uvRect;
            _view.gameObject.SetActive(false);
            _tattoo.onClick.AddListener(Begin);
        }

        void Update()
        {
            if (!Busy) return;
            _elapsed += Mathf.Min(PauseClock.DeltaTime, LONGEST_STEP);
            switch (_step)
            {
                case Step.Zooming:
                    ZoomPhoto();
                    if (_elapsed >= _zoomSeconds) Open();
                    break;
                case Step.Opening:
                    _view.alpha = Mathf.Clamp01(_elapsed / _openSeconds);
                    if (_elapsed < _openSeconds) break;
                    _eye.SetActive(true);
                    Enter(Step.Matching, SoundCue.LookupStart);
                    break;
                case Step.Matching:
                    MoveTrace();
                    if (_elapsed >= _drawSeconds + _moveSeconds) Enter(Step.Same, SoundCue.LookupDone);
                    break;
                case Step.Same:
                    if (_elapsed >= _sameSeconds) Enter(Step.Named, SoundCue.SurveyWrite);
                    break;
                case Step.Named:
                    if (_elapsed < _nameSeconds) break;
                    _step = Step.Done;
                    Finished?.Invoke();
                    break;
            }
        }

        /// <summary>문신을 누른 뒤 대조가 진행된 정도에 맞는 안내를 현재 언어로 반환한다. 눈 주인을 적을 때는 사건 자료 identity의 글과 이름을 쓴다.</summary>
        internal string StatusFor(IdentityCase identity)
        {
            if (_step <= Step.Matching) return _textMatching.GetLocalizedString();
            string same = _textSame.GetLocalizedString();
            return _step == Step.Same ? same : same + "\n" + identity.OwnerNote.GetLocalizedString(identity.OwnerName);
        }

        /// <summary>문신을 누르면 기사 사진을 확대하기 시작한다. 한 번 시작하면 다시 누를 수 없다.</summary>
        private void Begin()
        {
            _tattoo.interactable = false;
            Enter(Step.Zooming, SoundCue.PhotoTurn);
        }

        /// <summary>흐른 시간 _elapsed에 맞춰 _photo에 보이는 범위를 사진 전체에서 _zoomedView까지 좁힌다.</summary>
        private void ZoomPhoto()
        {
            float zoomed = Mathf.SmoothStep(0f, 1f, _elapsed / _zoomSeconds);
            // 커지는 빠르기가 고르게 보이도록 배율을 곱으로 늘린다.
            float width = _wholeView.width * Mathf.Pow(_zoomedView.width / _wholeView.width, zoomed);
            float closed = Mathf.InverseLerp(_wholeView.width, _zoomedView.width, width);
            _photo.uvRect = new Rect(Vector2.Lerp(_wholeView.position, _zoomedView.position, closed),
                Vector2.Lerp(_wholeView.size, _zoomedView.size, closed));
        }

        /// <summary>확대한 사진 위에 기사의 문신이 놓인 _view를 투명한 채로 켜고 떠오르게 한다. 본뜬 선과 눈 사진은 아직 보이지 않는다.</summary>
        private void Open()
        {
            _step = Step.Opening;
            _elapsed = 0f;
            MoveTrace();
            _view.alpha = 0f;
            // 눈 사진은 투명도를 따르지 않으므로 함께 떠오르게 하지 않고 나중에 켠다.
            _eye.SetActive(false);
            _view.gameObject.SetActive(true);
        }

        /// <summary>대조를 다음 단계 step으로 넘기고 소리 cue를 낸 뒤 안내가 바뀌었음을 알린다.</summary>
        private void Enter(Step step, SoundCue cue)
        {
            _step = step;
            _elapsed = 0f;
            GameSound.Play(cue);
            Changed?.Invoke();
        }

        /// <summary>흐른 시간 _elapsed에 맞춰 선을 왼쪽부터 그린 뒤, 기사의 자리 _from에서 눈 사진의 자리 _to로 옮긴다.</summary>
        private void MoveTrace()
        {
            _traceImage.fillAmount = Mathf.Clamp01(_elapsed / _drawSeconds);
            float moved = Mathf.SmoothStep(0f, 1f, (_elapsed - _drawSeconds) / _moveSeconds);
            _trace.anchoredPosition = Vector2.Lerp(_from.anchoredPosition, _to.anchoredPosition, moved);
            _trace.sizeDelta = Vector2.Lerp(_from.sizeDelta, _to.sizeDelta, moved);
            _trace.localRotation = Quaternion.Slerp(_from.localRotation, _to.localRotation, moved);
        }
    }
}
