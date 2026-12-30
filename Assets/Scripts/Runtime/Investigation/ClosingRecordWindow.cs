using System;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>작년의 종결 기록에서 잘못 적힌 곳을 눌러 고치고 저장하는 컴퓨터 창. 고친 곳은 옛 글에 줄이 그어지고 새 글이 적힌다.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class ClosingRecordWindow : MonoBehaviour
    {
        /// <summary>고칠 수 있는 곳 하나의 단추와 옛 글의 줄, 새 글</summary>
        [Serializable]
        private sealed class Correction
        {
            [SerializeField] private Button _button;
            [Tooltip("옛 글 위에 왼쪽부터 그어지는 줄")]
            [SerializeField] private Image _strike;
            [SerializeField] private TMP_Text _written;
            [SerializeField] private LocalizedString _text;
            // 고치기 시작한 뒤 지난 시간. 음수면 아직 고치지 않았다
            private float _elapsed = -1f;
            private int _shown;

            private bool Begun => _elapsed >= 0f;

            internal Button Button => _button;
            /// <summary>새 글까지 모두 적혔는지</summary>
            internal bool Done { get; private set; }

            /// <summary>옛 글을 더 누르지 못하게 하고 줄을 긋기 시작한다.</summary>
            internal void Begin()
            {
                _elapsed = 0f;
                _button.interactable = false;
            }

            /// <summary>잠금 여부 locked에 맞춰 아직 고치지 않은 옛 글을 누를 수 있게 하거나 막는다.</summary>
            internal void Lock(bool locked) => _button.interactable = !locked && !Begun;

            /// <summary>새 글을 현재 언어로 바꾸고 지금까지 적힌 만큼만 보인다.</summary>
            internal void RefreshText()
            {
                _written.text = _text.GetLocalizedString();
                _written.maxVisibleCharacters = Done ? int.MaxValue : _shown;
            }

            /// <summary>지난 시간 delta만큼 줄을 strikeSeconds 동안 긋고, 이어서 새 글을 letterSeconds마다 한 글자씩 적는다. 이번에 다 적었으면 참을 반환한다.</summary>
            internal bool Tick(float delta, float strikeSeconds, float letterSeconds)
            {
                if (Done || !Begun) return false;
                _elapsed += delta;
                _strike.fillAmount = Mathf.Clamp01(_elapsed / strikeSeconds);
                int letters = Mathf.Clamp(Mathf.FloorToInt((_elapsed - strikeSeconds) / letterSeconds), 0, _written.text.Length);
                if (letters == _shown) return false;
                _shown = letters;
                GameSound.Play(SoundCue.SurveyWrite);
                Done = _shown == _written.text.Length;
                RefreshText();
                return Done;
            }
        }

        [Header("현지화 문구")]
        [Tooltip("안구 기록을 먼저 채워야 할 때의 안내")]
        [SerializeField] private LocalizedString _textLocked;
        [Tooltip("고칠 곳이 남았을 때의 안내")]
        [SerializeField] private LocalizedString _textGuide;
        [Tooltip("모두 고쳤을 때의 안내")]
        [SerializeField] private LocalizedString _textReady;
        [SerializeField] private LocalizedString _textSaved;

        [Header("기록")]
        [SerializeField] private CaseMessenger _messenger;
        [SerializeField] private Correction[] _corrections;
        [SerializeField, Min(0.01f)] private float _strikeSeconds = 0.35f;
        [Tooltip("새 글을 한 글자 적는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _letterSeconds = 0.16f;

        [Header("저장")]
        [SerializeField] private TMP_Text _status;
        [Tooltip("모두 고친 뒤에 나오는 단추")]
        [SerializeField] private Button _save;
        private bool _saved;
        // 안구 기록을 다 채울 때까지 고치지 못한다
        private bool _locked = true;

        internal DesktopWindow Window => GetComponent<DesktopWindow>();
        private bool AllDone => Array.TrueForAll(_corrections, correction => correction.Done);

        void Awake()
        {
            foreach (Correction correction in _corrections) correction.Button.onClick.AddListener(correction.Begin);
            _save.onClick.AddListener(Save);
        }

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable() => Loc.LanguageChanged -= Refresh;

        void Update()
        {
            foreach (Correction correction in _corrections)
                if (correction.Tick(Time.unscaledDeltaTime, _strikeSeconds, _letterSeconds)) Refresh();
        }

        /// <summary>안구 기록을 다 채운 뒤 잘못 적힌 곳을 고칠 수 있게 한다.</summary>
        internal void Unlock()
        {
            _locked = false;
            if (isActiveAndEnabled) Refresh();
        }

        /// <summary>잠금과 고친 정도, 저장 여부에 맞춰 새 글과 안내를 현재 언어로 적고, 모두 고쳤으면 저장 단추를 보인다.</summary>
        private void Refresh()
        {
            foreach (Correction correction in _corrections)
            {
                correction.RefreshText();
                correction.Lock(_locked);
            }
            _status.text = (_locked ? _textLocked : _saved ? _textSaved : AllDone ? _textReady : _textGuide).GetLocalizedString();
            _save.gameObject.SetActive(AllDone && !_saved);
        }

        /// <summary>고친 기록을 한 번만 저장하고 게시판과 마지막 연락으로 넘긴다.</summary>
        private void Save()
        {
            if (_saved) return;
            _saved = true;
            GameSound.Play(SoundCue.IdentityPress);
            Refresh();
            _messenger.FinishRecord();
        }
    }
}
