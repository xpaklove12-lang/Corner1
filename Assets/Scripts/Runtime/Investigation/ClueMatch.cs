using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>신문 한 면의 여러 기사 사진에서 까마귀 폴더의 단서와 같은 곳을 하나씩 누르게 하고, 다 누르면 얼굴이 실린 기사로 돌아와 이름을 드러낸 뒤 남은 단서를 그 사람의 기록으로 맞추는 면</summary>
    public sealed class ClueMatch : MonoBehaviour
    {
        private const int NONE = -1;

        /// <summary>단서 하나와 사진에서 그 단서가 보이는 자리</summary>
        [Serializable]
        private sealed class Spot
        {
            [Tooltip("까마귀 폴더에서 이 단서의 순서. 1부터 센다")]
            [SerializeField, Min(1)] private int _clue = 1;
            [Tooltip("사진의 그 자리에 놓는 보이지 않는 단추")]
            [SerializeField] private Button _button;
            [Tooltip("맞춘 뒤 그 자리에 남는 테두리")]
            [SerializeField] private GameObject _frame;

            internal int Clue => _clue - 1;
            internal Button Button => _button;
            internal GameObject Frame => _frame;
        }

        [Header("현지화 문구")]
        [Tooltip("단서를 맞춘 뒤의 안내. {0}에 방금 맞춘 단서가, {1}에 맞춘 수가, {2}에 모든 단서의 수가 들어간다")]
        [SerializeField] private LocalizedString _textMatched;

        [Header("신문 면")]
        [SerializeField] private CrowSearch _cards;
        [Tooltip("단서가 나뉘어 실린 면. 하나도 맞추지 않았을 때의 안내도 여기서 정한다")]
        [SerializeField] private NewsPage _page;
        [Tooltip("단서를 다 맞추면 돌아와 얼굴과 이름을 보일 기사의 순서. 1부터 센다")]
        [SerializeField, Min(1)] private int _faceArticle = 1;
        [Tooltip("이름이 드러나기 전까지 이름을 가리는 글")]
        [SerializeField] private RedactedText[] _redacted = new RedactedText[0];
        [SerializeField] private WrongMark _wrong;

        [Header("단서의 자리")]
        [Tooltip("플레이어가 누르는 자리")]
        [SerializeField] private Spot[] _spots = new Spot[0];
        [Tooltip("사진으로는 알 수 없어 이름이 나온 뒤 그 사람의 기록으로 맞는 단서의 순서. 1부터 센다")]
        [SerializeField, Min(1)] private int _lastClue = 1;
        [Tooltip("그때 나오는 기록")]
        [SerializeField] private GameObject _lastRecord;
        [Tooltip("마지막 자리를 누르고 이름이 나오기까지, 이름이 나오고 기록이 맞기까지, 그 뒤 끝나기까지 각각의 시간(초)")]
        [SerializeField, Min(0f)] private float _lastSeconds = 1.6f;
        private readonly HashSet<int> _matched = new HashSet<int>();
        private int _latest = NONE;
        private float _wait;

        private int Total => _spots.Length + 1;
        private bool Done { get; set; }
        /// <summary>누를 곳을 다 찾았지만 남은 단서까지 맞추는 과정이 끝나지 않았는지</summary>
        internal bool Busy => _matched.Count >= _spots.Length && !Done;
        /// <summary>누를 곳을 다 찾아 이름이 드러났는지</summary>
        internal bool Named { get; private set; }

        /// <summary>맞춘 단서가 늘어나면 알린다.</summary>
        internal event Action Changed;
        /// <summary>누를 곳을 다 찾아 이름이 드러나면 알린다.</summary>
        internal event Action Revealed;
        /// <summary>단서가 모두 맞으면 알린다.</summary>
        internal event Action Finished;

        void Awake()
        {
            foreach (Spot spot in _spots) spot.Button.onClick.AddListener(() => Match(spot.Clue));
        }

        void OnEnable() => Refresh();

        void Update()
        {
            if (Done || _matched.Count < _spots.Length) return;
            _wait -= PauseClock.DeltaTime;
            if (_wait > 0f) return;
            if (!Named)
            {
                Named = true;
                _wait = _lastSeconds;
                _page.Read(_faceArticle - 1);
                Refresh();
                Revealed?.Invoke();
                return;
            }
            if (_matched.Count < Total)
            {
                Match(_lastClue - 1);
                return;
            }
            Done = true;
            Finished?.Invoke();
        }

        /// <summary>맞춘 정도에 맞는 안내를 현재 언어로 반환한다.</summary>
        internal string Status() => _latest == NONE ? _page.StatusFor("")
            : string.Format(_textMatched.GetLocalizedString(), _cards.NameOf(_latest), _matched.Count, Total);

        /// <summary>폴더 번호 clue인 단서를 맞춘 것으로 적고 사진의 자리와 단서 그림에 표시를 남긴다.</summary>
        private void Match(int clue)
        {
            _matched.Add(clue);
            _latest = clue;
            _wait = _lastSeconds;
            _page.Solved = _matched.Count >= _spots.Length;
            _wrong.Hide();
            _cards.Check(clue);
            GameSound.Play(SoundCue.LookupDone);
            Refresh();
            Changed?.Invoke();
        }

        /// <summary>_matched에 든 단서의 테두리를 보이고 그 자리는 더 누르지 못하게 한다. 이름이 드러난 뒤에는 테두리를 숨기고 가린 이름을 보인다.</summary>
        private void Refresh()
        {
            foreach (Spot spot in _spots)
            {
                bool matched = _matched.Contains(spot.Clue);
                spot.Button.gameObject.SetActive(!matched);
                spot.Frame.SetActive(matched && !Named);
            }
            foreach (RedactedText text in _redacted) text.Show(Named);
            _lastRecord.SetActive(_matched.Contains(_lastClue - 1));
        }
    }
}
