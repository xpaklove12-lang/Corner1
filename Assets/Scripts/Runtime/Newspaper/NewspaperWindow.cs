using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 책상의 신문을 크게 펼쳐 읽는 창. 새 신문부터 한 장씩 보이고 좌우로 넘긴다. Esc나 신문 바깥을 누르면 닫힌다.
    /// 게임 흐름이 입력을 읽기 전에 창이 열려 있다고 알리도록 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class NewspaperWindow : MonoBehaviour
    {
        /// <summary>신문 한 장.</summary>
        [Serializable]
        private class Paper
        {
            [SerializeField, SceneText] private string _headline;
            [SerializeField, SceneText] private string _body;
            [SerializeField] private Sprite _photo;
            [Tooltip("투입구로 오는 신문인지. 켜면 투입구에서 꺼낸 뒤에 더미에 놓이고, 끄면 처음부터 있다")]
            [SerializeField] private bool _comesBySlot;

            /// <summary>현재 언어로 바꾼 제목</summary>
            public string Headline => Strings.Scene(_headline);
            /// <summary>현재 언어로 바꾼 기사</summary>
            public string Body => Strings.Scene(_body);
            public Sprite Photo => _photo;
            /// <summary>지금 책상에 놓여 있는 신문인지</summary>
            public bool IsOut => !_comesBySlot || ParcelProgress.Paper == ParcelProgress.PaperStage.Taken;
        }

        [Header("연결")]
        [Tooltip("창 전체. 열려 있는 동안 뒤의 화면을 누르지 못하게 막는다")]
        [SerializeField] private CanvasGroup _root;
        [SerializeField] private TMP_Text _headline;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private Image _photo;
        [Tooltip("몇 번째 신문인지 적는 글")]
        [SerializeField] private TMP_Text _page;
        [SerializeField] private TMP_Text _closeHint;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;
        [Tooltip("신문 바깥의 어두운 곳. 누르면 닫힌다")]
        [SerializeField] private Button _outside;

        [Header("신문")]
        [Tooltip("새 신문부터 차례로 둔다. 펼치면 맨 앞의 신문이 보인다")]
        [SerializeField] private Paper[] _papers = new Paper[0];

        [Header("문구")]
        [Tooltip("닫는 방법 안내")]
        [SerializeField, SceneText] private string _closeLabel;

        [Header("시간 (초)")]
        [Tooltip("창이 나타나고 사라지는 시간")]
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.2f;

        [Header("소리")]
        [SerializeField] private SoundCue _openSound = SoundCue.PanelOpen;
        [SerializeField] private SoundCue _turnSound = SoundCue.CursorMove;
        [SerializeField] private SoundCue _closeSound = SoundCue.PanelClose;

        private readonly List<Paper> _shown = new List<Paper>();
        private bool _open;
        private int _index;

        /// <summary>신문이 펼쳐져 있는지</summary>
        public bool IsOpen => _open;

        void Awake()
        {
            _previous.onClick.AddListener(() => Turn(-1));
            _next.onClick.AddListener(() => Turn(1));
            _outside.onClick.AddListener(Close);
            _closeHint.text = Strings.Scene(_closeLabel);
            _root.alpha = 0f;
            _root.interactable = false;
            _root.blocksRaycasts = false;
        }

        void OnDisable()
        {
            if (_open) ModalInput.Clear(Modal.Call);
        }

        void Update()
        {
            _root.alpha = Mathf.MoveTowards(_root.alpha, _open ? 1f : 0f, Time.deltaTime / _fadeSeconds);
            if (!_open || ModalInput.Blocks(Modal.Encounter)) return;
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) Close();
            else if ((keyboard != null && (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)) || (pad != null && pad.dpad.left.wasPressedThisFrame)) Turn(-1);
            else if ((keyboard != null && (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)) || (pad != null && pad.dpad.right.wasPressedThisFrame)) Turn(1);
        }

        /// <summary>
        /// 창을 열고 지금 놓여 있는 신문 가운데 맨 앞의 것을 보인다.
        /// _papers를 사용하며, 보일 신문 목록과 창의 상태, 입력을 막는 창 목록을 바꾼다.
        /// </summary>
        public void Open()
        {
            _shown.Clear();
            foreach (Paper paper in _papers)
                if (paper.IsOut) _shown.Add(paper);
            _open = true;
            _root.interactable = true;
            _root.blocksRaycasts = true;
            ModalInput.Open(Modal.Call);
            GameSound.Play(_openSound);
            Show(0);
        }

        /// <summary>
        /// 창을 닫고 게임 입력을 돌려준다.
        /// 입력값은 없으며, 창의 상태와 입력을 막는 창 목록을 바꾼다.
        /// </summary>
        private void Close()
        {
            _open = false;
            _root.interactable = false;
            _root.blocksRaycasts = false;
            ModalInput.Close(Modal.Call);
            GameSound.Play(_closeSound);
        }

        /// <summary>
        /// 신문을 앞뒤로 한 장 넘긴다. 더 넘길 신문이 없으면 그대로 둔다.
        /// step(넘기는 방향)을 사용하며, 보이는 신문을 바꾼다.
        /// </summary>
        private void Turn(int step)
        {
            int index = _index + step;
            if (index < 0 || index >= _shown.Count) return;
            GameSound.Play(_turnSound);
            Show(index);
        }

        /// <summary>
        /// 신문 한 장의 제목, 기사, 사진을 보인다.
        /// index를 사용하며, _index와 화면의 글, 사진, 넘기기 버튼을 바꾼다.
        /// </summary>
        private void Show(int index)
        {
            _index = index;
            Paper paper = _shown[index];
            _headline.text = paper.Headline;
            _body.text = paper.Body;
            _photo.sprite = paper.Photo;
            _page.text = $"{index + 1} / {_shown.Count}";
            _previous.gameObject.SetActive(index > 0);
            _next.gameObject.SetActive(index < _shown.Count - 1);
        }
    }
}
