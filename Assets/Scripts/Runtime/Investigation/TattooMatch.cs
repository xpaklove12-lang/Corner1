using System;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>눈 주인의 기사에서 시신의 문신을 누르면 눈 사진의 문신과 나란히 놓고, 본뜬 선을 옮겨 겹쳐 같은 문신인지 보여 주는 화면.</summary>
    public sealed class TattooMatch : MonoBehaviour
    {
        // 프레임이 길어도 과정을 건너뛰지 않게 한 번에 흐르는 시간을 제한한다.
        private const float LONGEST_STEP = 0.05f;

        /// <summary>대조가 진행된 정도</summary>
        private enum Step { Waiting, Matching, Same, Named, Done }

        [Header("현지화 문구")]
        [Tooltip("문신을 누르기 전의 안내")]
        [SerializeField] private LocalizedString _textGuide;
        [SerializeField] private LocalizedString _textMatching;
        [SerializeField] private LocalizedString _textSame;

        [Header("대조")]
        [Tooltip("기사 사진 속 문신 위에 놓은 보이지 않는 단추")]
        [SerializeField] private Button _tattoo;
        [Tooltip("기사 사진을 덮고 두 문신을 나란히 보이는 묶음")]
        [SerializeField] private GameObject _view;
        [Tooltip("문신을 본뜬 선")]
        [SerializeField] private RectTransform _trace;
        [SerializeField] private Image _traceImage;
        [Tooltip("본뜬 선이 놓일 자리. 기사의 문신에 맞춘다")]
        [SerializeField] private RectTransform _from;
        [Tooltip("본뜬 선을 옮길 자리. 눈 사진의 문신에 맞춘다")]
        [SerializeField] private RectTransform _to;

        [Header("시간(초)")]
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

        /// <summary>대조가 진행되는 중인지</summary>
        internal bool Busy => _step != Step.Waiting && _step != Step.Done;

        void Awake()
        {
            _view.SetActive(false);
            _tattoo.onClick.AddListener(Begin);
        }

        void Update()
        {
            if (!Busy) return;
            _elapsed += Mathf.Min(PauseClock.DeltaTime, LONGEST_STEP);
            switch (_step)
            {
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

        /// <summary>대조가 진행된 정도에 맞는 안내를 현재 언어로 반환한다. 눈 주인을 적을 때는 사건 자료 identity의 글과 이름을 쓴다.</summary>
        internal string StatusFor(IdentityCase identity)
        {
            if (_step == Step.Waiting) return _textGuide.GetLocalizedString();
            if (_step == Step.Matching) return _textMatching.GetLocalizedString();
            string same = _textSame.GetLocalizedString();
            return _step == Step.Same ? same : same + "\n" + identity.OwnerNote.GetLocalizedString(identity.OwnerName);
        }

        /// <summary>문신을 누르면 두 문신을 나란히 보이고 본뜨기를 시작한다. 한 번 시작하면 다시 누를 수 없다.</summary>
        private void Begin()
        {
            _tattoo.interactable = false;
            _view.SetActive(true);
            _elapsed = 0f;
            MoveTrace();
            Enter(Step.Matching, SoundCue.LookupStart);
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
