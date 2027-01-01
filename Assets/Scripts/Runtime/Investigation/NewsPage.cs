using System;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>여러 기사가 실린 신문 한 면. 사진을 누르면 그 기사를 크게 보이고, 크게 본 사진에서 찾는 것이 아닌 곳을 누르면 빨간 X를 보인다.</summary>
    public sealed class NewsPage : MonoBehaviour
    {
        private const int NONE = -1;

        /// <summary>면에 실린 기사 하나</summary>
        [Serializable]
        private sealed class Article
        {
            [Tooltip("면에서 이 기사의 사진을 누르는 단추")]
            [SerializeField] private Button _open;
            [Tooltip("크게 보이는 기사")]
            [SerializeField] private GameObject _large;
            [Tooltip("크게 본 사진. 찾는 것이 아닌 곳을 누르면 X가 나온다")]
            [SerializeField] private NewsPhoto _photo;

            internal Button Open => _open;
            internal GameObject Large => _large;
            internal NewsPhoto Photo => _photo;
        }

        [Header("현지화 문구")]
        [Tooltip("면 전체를 볼 때의 안내. {0}에 찾는 것이 들어간다")]
        [SerializeField] private LocalizedString _textPage;
        [Tooltip("기사 하나를 크게 볼 때의 안내. {0}에 찾는 것이 들어간다")]
        [SerializeField] private LocalizedString _textArticle;

        [Header("기사")]
        [Tooltip("기사가 모두 보이는 면. 기사를 크게 보는 동안 숨긴다")]
        [SerializeField] private GameObject _overview;
        [SerializeField] private Article[] _articles = new Article[0];
        [Tooltip("크게 본 기사를 닫고 면으로 돌아가는 단추")]
        [SerializeField] private Button _back;
        [Tooltip("틀린 곳을 눌렀을 때 그 자리에 나오는 X")]
        [SerializeField] private WrongMark _wrong;
        // 크게 보는 기사의 순서
        private int _reading = NONE;

        /// <summary>찾을 것을 다 찾아 사진을 눌러도 X를 보이지 않는지</summary>
        internal bool Solved { get; set; }

        /// <summary>보이는 기사나 안내할 글이 바뀌면 알린다.</summary>
        internal event Action Changed;

        void Awake()
        {
            for (int i = 0; i < _articles.Length; i++)
            {
                int article = i;
                _articles[i].Open.onClick.AddListener(() => Read(article));
                _articles[i].Photo.Missed += Miss;
            }
            _back.onClick.AddListener(() => Read(NONE));
            Show();
        }

        void OnEnable() => _back.gameObject.SetActive(true);

        void OnDisable() => _back.gameObject.SetActive(false);

        /// <summary>기사를 크게 보는 중이고 usable이 참일 때만 면으로 돌아가는 단추를 누를 수 있게 한다.</summary>
        internal void AllowBack(bool usable) => _back.interactable = usable && _reading != NONE;

        /// <summary>면이나 크게 본 기사에 맞는 안내를 찾는 것의 이름 subject를 넣어 현재 언어로 반환한다.</summary>
        internal string StatusFor(string subject) =>
            string.Format((_reading == NONE ? _textPage : _textArticle).GetLocalizedString(), subject);

        /// <summary>크게 보던 기사를 닫고 X를 숨겨, 다음에 나올 때 면 전체부터 보이게 한다.</summary>
        internal void Close()
        {
            _reading = NONE;
            _wrong.Hide();
            Show();
        }

        /// <summary>찾는 것이 아닌 곳을 누르면 월드 좌표 point에 X를 보인다. 다 찾은 뒤에는 아무 일도 하지 않는다.</summary>
        private void Miss(Vector3 point)
        {
            if (!Solved) _wrong.ShowAt(point);
        }

        /// <summary>article 순서의 기사를 크게 보인다. NONE이면 면 전체로 돌아간다.</summary>
        internal void Read(int article)
        {
            _reading = article;
            _wrong.Hide();
            GameSound.Play(SoundCue.PhotoTurn);
            Show();
            Changed?.Invoke();
        }

        /// <summary>_reading에 맞춰 면과 크게 본 기사를 켜고 끈다.</summary>
        private void Show()
        {
            _overview.SetActive(_reading == NONE);
            for (int i = 0; i < _articles.Length; i++)
                _articles[i].Large.SetActive(i == _reading);
        }
    }
}
