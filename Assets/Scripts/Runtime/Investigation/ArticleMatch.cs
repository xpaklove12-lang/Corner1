using System;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>크게 본 기사의 사진에서 눈에 찍힌 것과 같은 물건을 누르면 테두리를 두르고 맞췄다고 알리는 부품</summary>
    public sealed class ArticleMatch : MonoBehaviour
    {
        [Header("현지화 문구")]
        [Tooltip("같은 물건을 누른 뒤의 안내")]
        [SerializeField] private LocalizedString _textSame;

        [Header("대조")]
        [Tooltip("기사 사진 속 물건 위에 놓은 보이지 않는 단추")]
        [SerializeField] private Button _target;
        [Tooltip("누른 물건에 두르는 테두리")]
        [SerializeField] private GameObject _frame;
        [Tooltip("같은 물건이라고 알린 뒤 다음 연락으로 넘어갈 때까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _sameSeconds = 1.6f;
        private float _left = float.PositiveInfinity;

        /// <summary>같은 물건을 누르면 알린다.</summary>
        internal event Action Changed;
        /// <summary>같은 물건이라고 알리고 잠시 지나면 한 번 알린다.</summary>
        internal event Action Finished;

        /// <summary>같은 물건을 눌렀는지</summary>
        internal bool Matched { get; private set; }

        void Awake()
        {
            _frame.SetActive(false);
            _target.onClick.AddListener(Match);
        }

        void Update()
        {
            _left -= PauseClock.DeltaTime;
            if (_left > 0f) return;
            _left = float.PositiveInfinity;
            Finished?.Invoke();
        }

        /// <summary>같은 물건을 누른 뒤의 안내를 현재 언어로 반환한다.</summary>
        internal string Status() => _textSame.GetLocalizedString();

        /// <summary>_frame을 두르고 Matched를 켠 뒤 다음으로 넘어갈 시간을 재기 시작한다. 다시 누를 수 없다.</summary>
        private void Match()
        {
            Matched = true;
            _target.interactable = false;
            _frame.SetActive(true);
            _left = _sameSeconds;
            GameSound.Play(SoundCue.LookupDone);
            Changed?.Invoke();
        }
    }
}
