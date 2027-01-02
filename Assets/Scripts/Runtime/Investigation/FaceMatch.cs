using System;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>오늘의 눈으로 찾은 첫 기사에서 눈 주인의 얼굴을 누르면 기사 사진을 그 얼굴까지 확대하고, 거울 속 얼굴과 나란히 놓아 같은 사람인지 보여 주는 화면.</summary>
    public sealed class FaceMatch : MonoBehaviour
    {
        // 프레임이 길어도 과정을 건너뛰지 않게 한 번에 흐르는 시간을 제한한다.
        private const float LONGEST_STEP = 0.05f;

        /// <summary>대조가 진행된 정도</summary>
        private enum Step { Waiting, Zooming, Opening, Matching, Same, Done }

        [Header("현지화 문구")]
        [Tooltip("얼굴을 누르기 전과, 다른 신문에서 그 얼굴의 기사를 펴기 전의 안내")]
        [SerializeField] private LocalizedString _textChoose;
        [SerializeField] private LocalizedString _textMatching;
        [SerializeField] private LocalizedString _textSame;

        [Header("대조")]
        [Tooltip("기사 사진 속 얼굴 위에 놓은 보이지 않는 단추")]
        [SerializeField] private Button _face;
        [Tooltip("기사 사진을 덮고 두 얼굴을 나란히 보이는 묶음")]
        [SerializeField] private CanvasGroup _view;
        [Tooltip("대조 묶음 안의 눈 사진. 묶음이 다 떠오른 뒤에 켠다")]
        [SerializeField] private GameObject _eye;

        [Header("기사 사진 확대")]
        [Tooltip("얼굴을 누르면 확대할 기사 사진")]
        [SerializeField] private RawImage _photo;
        [Tooltip("다 확대했을 때 보이는 사진의 범위. 이때 사진 속 얼굴이 나란히 놓일 기사의 얼굴과 같은 자리, 같은 크기가 되게 맞춘다")]
        [SerializeField] private Rect _zoomedView = new Rect(0.3167f, 0.44f, 0.366f, 0.366f);
        private Rect _wholeView;

        [Header("시간(초)")]
        [Tooltip("기사 사진을 얼굴까지 확대하는 시간")]
        [SerializeField, Min(0.01f)] private float _zoomSeconds = 0.7f;
        [Tooltip("확대한 사진 위에 대조 묶음이 떠오르는 시간. 그 뒤에 눈 사진이 나온다")]
        [SerializeField, Min(0.01f)] private float _openSeconds = 0.5f;
        [Tooltip("두 얼굴을 나란히 놓고 대조하는 시간")]
        [SerializeField, Min(0f)] private float _matchSeconds = 1.4f;
        [Tooltip("같은 사람이라고 알린 뒤 기사로 돌아갈 때까지의 시간")]
        [SerializeField, Min(0f)] private float _sameSeconds = 1.8f;
        private Step _step;
        private float _elapsed;

        /// <summary>안내할 글이나 대조를 마쳤는지가 바뀌면 알린다.</summary>
        internal event Action Changed;

        /// <summary>대조가 진행되는 중인지</summary>
        internal bool Busy => _step != Step.Waiting && _step != Step.Done;
        /// <summary>같은 사람임을 확인하고 기사로 돌아왔는지</summary>
        internal bool Done => _step == Step.Done;

        void Awake()
        {
            _wholeView = _photo.uvRect;
            _view.gameObject.SetActive(false);
            _face.onClick.AddListener(Begin);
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
                    if (_elapsed >= _matchSeconds) Enter(Step.Same, SoundCue.LookupDone);
                    break;
                case Step.Same:
                    if (_elapsed < _sameSeconds) break;
                    _view.gameObject.SetActive(false);
                    _photo.uvRect = _wholeView;
                    Enter(Step.Done, SoundCue.PhotoTurn);
                    break;
            }
        }

        /// <summary>대조가 진행된 정도 _step에 맞는 안내를 현재 언어로 반환한다.</summary>
        internal string Status() =>
            (_step is Step.Waiting or Step.Done ? _textChoose : _step < Step.Same ? _textMatching : _textSame).GetLocalizedString();

        /// <summary>얼굴을 누르면 기사 사진을 확대하기 시작한다. 한 번 시작하면 다시 누를 수 없다.</summary>
        private void Begin()
        {
            _face.interactable = false;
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

        /// <summary>확대한 사진 위에 기사의 얼굴이 놓인 _view를 투명한 채로 켜고 떠오르게 한다. 눈 사진은 아직 보이지 않는다.</summary>
        private void Open()
        {
            _step = Step.Opening;
            _elapsed = 0f;
            _view.alpha = 0f;
            // 눈 사진은 투명도를 따르지 않으므로 함께 떠오르게 하지 않고 나중에 켠다.
            _eye.SetActive(false);
            _view.gameObject.SetActive(true);
        }

        /// <summary>대조를 다음 단계 step으로 넘기고 소리 cue를 낸 뒤 상태가 바뀌었음을 알린다.</summary>
        private void Enter(Step step, SoundCue cue)
        {
            _step = step;
            _elapsed = 0f;
            GameSound.Play(cue);
            Changed?.Invoke();
        }
    }
}
