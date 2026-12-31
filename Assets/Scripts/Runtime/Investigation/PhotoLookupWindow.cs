using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>오늘 받은 눈 사진 한 장을 칸에 넣어 1년 전의 신문 기사를 찾는 컴퓨터 창. 한 번 찾아본 사진은 결과를 바로 보인다.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class PhotoLookupWindow : MonoBehaviour
    {
        private const int NONE = -1;
        // 프레임이 길어도 과정을 건너뛰지 않게 한 번에 흐르는 시간을 제한한다.
        private const float LONGEST_STEP = 0.05f;

        [Header("현지화 문구")]
        [Tooltip("검색하기 전의 안내")]
        [SerializeField] private LocalizedString _textGuide;
        [Tooltip("이어지는 기사가 없을 때의 안내")]
        [SerializeField] private LocalizedString _textNone;

        [Header("눈 사진")]
        [SerializeField] private EvidenceReader _reader;
        [Tooltip("찾을 사진을 넣는 칸")]
        [SerializeField] private RectTransform _slot;
        [Tooltip("하루에 받는 눈 사진 수만큼 둔다")]
        [SerializeField] private RecordPhoto[] _photos;
        [SerializeField] private Button _search;
        // 오늘 맡은 눈의 사진과 그 사진이 나온 눈, 그 눈에서의 순서
        private readonly List<(CaseDay day, CaseDay.Shot shot, int order)> _shots = new List<(CaseDay, CaseDay.Shot, int)>();
        private readonly HashSet<int> _searched = new HashSet<int>();
        private int _placed = NONE;

        [Header("넘어가는 신문")]
        [SerializeField] private RawImage _page;
        [Tooltip("차례로 되풀이해 넘기는 신문")]
        [SerializeField] private Texture2D[] _pages = new Texture2D[0];
        [Tooltip("멈추기까지 넘기는 신문의 수")]
        [SerializeField, Min(1)] private int _turns = 10;
        [Tooltip("처음과 마지막 신문이 머무는 시간(초). 점점 느려진다")]
        [SerializeField] private Vector2 _turnSeconds = new Vector2(0.07f, 0.28f);
        private bool _searching;
        private int _turned;
        private float _untilTurn;

        [Header("찾은 기사")]
        [SerializeField] private GameObject _article;
        [SerializeField] private TMP_Text _date;
        [SerializeField] private TMP_Text _headline;
        [SerializeField] private TMP_Text _lead;
        [SerializeField] private TMP_Text _body;
        [Tooltip("기사가 없을 때 종이 가운데에 나오는 안내")]
        [SerializeField] private TMP_Text _notice;

        internal DesktopWindow Window => GetComponent<DesktopWindow>();
        private PressArticle Found => _placed != NONE && !_searching && _searched.Contains(_placed) ? _shots[_placed].shot.Article : null;

        void Awake()
        {
            for (int i = 0; i < _reader.CaseCount; i++)
            {
                CaseDay day = _reader.CaseAt(i);
                CaseDay.Shot[] shots = day.Frames.SelectMany(frame => frame.Photos).Take(day.PhotoTotal).ToArray();
                for (int order = 0; order < shots.Length; order++) _shots.Add((day, shots[order], order));
            }
            foreach (RecordPhoto photo in _photos)
            {
                photo.Clicked += Toggle;
                photo.Dropped += Drop;
            }
            _search.onClick.AddListener(Search);
        }

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            _reader.PhotoReceived += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= Refresh;
            _reader.PhotoReceived -= Refresh;
        }

        void Update()
        {
            if (!_searching) return;
            _untilTurn -= Mathf.Min(Time.unscaledDeltaTime, LONGEST_STEP);
            if (_untilTurn > 0f) return;
            _turned++;
            _untilTurn = Mathf.Lerp(_turnSeconds.x, _turnSeconds.y, (float)_turned / _turns);
            if (_turned >= _turns) Finish();
            else GameSound.Play(SoundCue.PhotoTurn);
            Refresh();
        }

        /// <summary>누른 사진 photo가 칸에 있으면 빼고, 없으면 칸에 넣는다.</summary>
        private void Toggle(RecordPhoto photo)
        {
            int index = Array.IndexOf(_photos, photo);
            Put(index == _placed ? NONE : index);
        }

        /// <summary>끌던 사진 photo를 칸 위에 놓으면 넣는다. 칸 밖에 놓으면 처음 자리로 돌려놓고, 넣었던 사진이면 칸을 비운다.</summary>
        private void Drop(RecordPhoto photo)
        {
            int index = Array.IndexOf(_photos, photo);
            if (photo.IsOver(_slot)) Put(index);
            else Put(index == _placed ? NONE : _placed);
        }

        /// <summary>사진 index를 칸에 넣고 있던 사진은 뺀다. NONE이면 칸을 비운다. 신문을 넘기는 동안에는 자리만 되돌린다.</summary>
        private void Put(int index)
        {
            if (!_searching && index != _placed)
            {
                _placed = index;
                GameSound.Play(SoundCue.PhotoTurn);
            }
            Refresh();
        }

        /// <summary>칸에 넣은 사진으로 신문을 넘기기 시작한다.</summary>
        private void Search()
        {
            _searching = true;
            _turned = 0;
            _untilTurn = _turnSeconds.x;
            GameSound.Play(SoundCue.LookupStart);
            Refresh();
        }

        /// <summary>신문을 멈추고 칸의 사진을 찾아본 사진으로 기억한다. 기사가 있는지에 따라 다른 소리를 낸다.</summary>
        private void Finish()
        {
            _searching = false;
            _searched.Add(_placed);
            GameSound.Play(Found ? SoundCue.LookupDone : SoundCue.LookupFail);
        }

        /// <summary>받은 사진과 검색 상태에 맞춰 사진의 자리, 종이의 내용과 단추를 현재 언어로 갱신한다.</summary>
        private void Refresh()
        {
            for (int i = 0; i < _photos.Length; i++)
            {
                bool shown = i < _shots.Count && _shots[i].order < _reader.PhotosOf(_shots[i].day);
                _photos[i].gameObject.SetActive(shown);
                if (!shown) continue;
                _photos[i].Show(_shots[i].shot);
                _photos[i].Place(i == _placed ? _slot : null);
            }
            bool done = _placed != NONE && _searched.Contains(_placed);
            _search.interactable = _placed != NONE && !_searching && !done;
            _page.gameObject.SetActive(_searching);
            if (_searching) _page.texture = _pages[_turned % _pages.Length];

            PressArticle article = Found;
            _article.SetActive(article);
            _notice.gameObject.SetActive(!article && !_searching);
            _notice.text = (done ? _textNone : _textGuide).GetLocalizedString();
            if (!article) return;
            _date.text = article.Date.GetLocalizedString();
            _headline.text = article.Headline.GetLocalizedString();
            _lead.text = article.Lead.GetLocalizedString();
            _body.text = article.Body.GetLocalizedString();
        }
    }
}
