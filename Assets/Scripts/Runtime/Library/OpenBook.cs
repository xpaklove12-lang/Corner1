using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 화면 가운데에서 양쪽으로 펼쳐지는 책. 왼쪽 면에 제목, 오른쪽 면에 기억 글을 보인다.
    /// </summary>
    public class OpenBook : MonoBehaviour
    {
        [Header("책")]
        [SerializeField] private RectTransform _book;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private Button _closeButton;

        [Header("펼치기")]
        [Tooltip("책이 눈앞으로 오는 동안 기다리는 시간(초)")]
        [SerializeField] private float _delaySeconds = 0.35f;
        [SerializeField] private float _unfoldSeconds = 0.35f;

        private Action _onClosed;
        private float _wait;
        private float _progress;
        private bool _closing;

        public bool IsOpen => _onClosed != null;

        /// <summary>
        /// 책을 펼치기 시작한다.
        /// title, body, closeLabel, onClosed(다 접은 뒤 할 일)를 사용하며, 책의 글과 펼침 상태를 바꾼다.
        /// </summary>
        public void Show(string title, string body, string closeLabel, Action onClosed)
        {
            _title.text = title;
            _body.text = body;
            _closeButton.GetComponentInChildren<TMP_Text>().text = closeLabel;
            _onClosed = onClosed;
            _wait = _delaySeconds;
            _progress = 0f;
            _closing = false;
        }

        void Awake()
        {
            _closeButton.onClick.AddListener(() => _closing = true);
            _book.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!IsOpen) return;
            if (_wait > 0f)
            {
                _wait -= Time.deltaTime;
                return;
            }

            _book.gameObject.SetActive(true);
            _progress = Mathf.MoveTowards(_progress, _closing ? 0f : 1f, Time.deltaTime / _unfoldSeconds);
            // 가운데 접힌 선을 기준으로 가로 폭을 늘려 펼쳐지는 것처럼 보인다.
            _book.localScale = new Vector3(Mathf.SmoothStep(0.04f, 1f, _progress), 1f, 1f);
            if (!_closing || _progress > 0f) return;

            _book.gameObject.SetActive(false);
            Action done = _onClosed;
            _onClosed = null;
            done();
        }
    }
}
