using System.Collections.Generic;
using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 눈 속 조각과 결론을 설명하는 아래 대화창. 플래그를 받아 Flags.csv의 글을 이름 칸 없이 문장마다 한 장씩 본문에 한 글자씩 보인다.
    /// 스페이스, Enter, 마우스 왼쪽으로 글을 끝까지 보이고 한 번 더 누르면 다음 장을 쓰거나, 마지막 장이면 닫는다. 다 내려간 대화창은 끈다.
    /// 마음의 목소리와 조각 조합이 함께 쓰고, 내담자와의 대화는 Say로 이름과 글을 바로 넘겨 줄마다 대화창을 올린 채 이어 쓴다.
    /// </summary>
    public class FragmentDialogue : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("조각의 제목과 설명을 읽는 플래그 표")]
        [SerializeField] private TextAsset _flagsCsv;
        [Tooltip("아래에서 올라오는 대화창")]
        [SerializeField] private RisingPanel _panel;
        [Tooltip("설명을 한 글자씩 쓰는 본문")]
        [SerializeField] private Text _message;
        [Tooltip("제목을 보이는 이름 칸")]
        [SerializeField] private GameObject _nameBox;
        [Tooltip("이름 칸의 글")]
        [SerializeField] private TMP_Text _nameLabel;

        private Typewriter _messageTyper;
        private Canvas _canvas;
        // Say로 연 대화창인지, 넘겨도 대화창을 내리지 않고 다음 줄을 기다리는지, 넘기기를 받는지
        private bool _holdPanel;
        private bool _awaitSubmit = true;
        // 대화창에 글을 쓴 프레임. 글을 쓰게 한 누름(선택지 고르기 등)이 바로 글을 넘기지 않게 그 프레임의 누름은 무시한다.
        private int _writtenFrame = -1;
        // Open으로 연 조각 설명을 문장마다 나눈 장들과 지금 보이는 장
        private readonly List<string> _pages = new List<string>();
        private int _page;

        /// <summary>대화창이 열려 있어 넘기기를 기다리는지</summary>
        public bool IsOpen { get; private set; }

        void Awake()
        {
            _messageTyper = _message.GetComponent<Typewriter>();
            _canvas = _panel.GetComponentInParent<Canvas>().rootCanvas;
            Flags.LoadDefinitions(_flagsCsv);
            // 내려간 대화창도 이름 칸이 판 위로 나와 보이므로, 열 때만 켠다.
            _panel.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (IsOpen && Time.frameCount != _writtenFrame && SubmitPressed())
            {
                // 글이 다 나오기 전에 누르면 끝까지 보이고, 다 나온 뒤에 누르면 다음 장을 쓰거나 닫는다. Say로 연 줄은 대화창을 올린 채 다음 줄을 기다린다.
                if (_messageTyper.IsTyping) _messageTyper.Complete();
                else if (_page + 1 < _pages.Count) WritePage(_page + 1);
                else if (_awaitSubmit && _holdPanel) IsOpen = false;
                else if (_awaitSubmit) Close();
            }
            GameObject box = _panel.gameObject;
            if (!IsOpen && box.activeSelf && _panel.IsLowered) box.SetActive(false);
        }

        /// <summary>
        /// 대화창을 올리고 플래그의 글을 문장마다 한 장씩 본문에 쓴다. 조각 설명은 누가 하는 말이 아니므로 이름 칸은 숨긴다.
        /// flag와 Flags의 글을 사용하며, IsOpen, 대화창, 이름 칸, _pages, 본문을 바꾼다.
        /// </summary>
        public void Open(string flag)
        {
            _holdPanel = false;
            _awaitSubmit = true;
            _nameBox.SetActive(false);
            _pages.Clear();
            string text = Flags.TextOf(flag) ?? "";
            // 원래 상담의 파편 글처럼 문장 끝과 줄바꿈마다 나눈다. 문장 끝 뒤에 닫는 따옴표가 붙어도 그 뒤에서 나눈다.
            foreach (string line in Regex.Split(text.Trim(), @"(?<=[.!?…][""”]?)\s+|\n+"))
                if (line.Trim().Length > 0) _pages.Add(line.Trim());
            if (_pages.Count == 0) _pages.Add("");
            _panel.gameObject.SetActive(true);
            WritePage(0);
            _panel.SetShown(true);
            IsOpen = true;
        }

        /// <summary>
        /// 조각 설명의 한 장을 본문에 한 글자씩 쓴다.
        /// page와 _pages를 사용하며, _page, 본문, _writtenFrame을 바꾼다.
        /// </summary>
        private void WritePage(int page)
        {
            _page = page;
            Typewriter.SetText(_message, _pages[page]);
            _writtenFrame = Time.frameCount;
        }

        /// <summary>
        /// 대화창을 올리고 이름과 글을 바로 쓴다. 이름이 비면 이름 칸을 숨긴다. 넘겨도 대화창은 내리지 않고 IsOpen만 끄므로, 다음 줄을 이어 쓰거나 Close로 내린다.
        /// awaitSubmit이 거짓이면 넘기기로 글을 끝까지 보이기만 하고 IsOpen은 그대로 둔다(선택지를 함께 보일 때).
        /// speaker, text, awaitSubmit을 사용하며, IsOpen, 대화창, 이름 칸, 본문, 넘기기 방식을 바꾼다.
        /// </summary>
        public void Say(string speaker, string text, bool awaitSubmit)
        {
            _holdPanel = true;
            _awaitSubmit = awaitSubmit;
            _pages.Clear();
            _nameBox.SetActive(!string.IsNullOrEmpty(speaker));
            _nameLabel.text = speaker ?? "";
            _panel.gameObject.SetActive(true);
            Typewriter.SetText(_message, text ?? "");
            _writtenFrame = Time.frameCount;
            _panel.SetShown(true);
            IsOpen = true;
        }

        /// <summary>본문 글이 아직 한 글자씩 나오는 중인지</summary>
        public bool IsTyping => _messageTyper.IsTyping;

        /// <summary>
        /// 대화창을 내린다. 다 내려가면 LateUpdate에서 끈다. Say로 연 대화창은 넘긴 뒤에도 올라 있으므로 IsOpen과 상관없이 내린다.
        /// 입력값은 없으며, IsOpen, 넘기기 방식, 대화창을 바꾼다.
        /// </summary>
        public void Close()
        {
            if (!IsOpen && !_holdPanel) return;
            _panel.SetShown(false);
            IsOpen = false;
            _holdPanel = false;
            _awaitSubmit = true;
            _pages.Clear();
        }

        /// <summary>
        /// 대화창을 내리는 장면 없이 바로 끈다. 장면을 건너뛸 때 쓴다.
        /// 입력값은 없으며, IsOpen과 대화창의 보이는지를 바꾼다.
        /// </summary>
        public void HideNow()
        {
            if (IsOpen || _holdPanel) _panel.SetShown(false);
            IsOpen = false;
            _holdPanel = false;
            _awaitSubmit = true;
            _pages.Clear();
            _panel.gameObject.SetActive(false);
        }

        /// <summary>
        /// 떠 있는 대화창(이름 칸 포함)의 위쪽 끝을 화면 좌표로 찾는다. 다른 화면 글이 대화창에 가리지 않게 비켜 설 때 쓴다.
        /// _panel, _nameBox의 자리와 대화창 캔버스의 카메라를 사용하며, 대화창이 켜져 있으면 true를 반환하고 화면 y를 top에 넣는다.
        /// </summary>
        public bool TryGetScreenTop(out float top)
        {
            top = 0f;
            if (!_panel.gameObject.activeInHierarchy) return false;
            Camera cam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            top = ScreenTopOf((RectTransform)_panel.transform, cam);
            if (_nameBox.activeSelf) top = Mathf.Max(top, ScreenTopOf((RectTransform)_nameBox.transform, cam));
            return true;
        }

        /// <summary>
        /// 칸의 네 모서리 중 가장 높은 화면 y를 찾는다.
        /// rect와 캔버스 카메라 cam을 사용하며, 화면 y를 반환한다.
        /// </summary>
        private static float ScreenTopOf(RectTransform rect, Camera cam)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            float top = float.MinValue;
            foreach (Vector3 corner in corners) top = Mathf.Max(top, RectTransformUtility.WorldToScreenPoint(cam, corner).y);
            return top;
        }

        /// <summary>
        /// 넘기기 입력이 이번 프레임에 들어왔는지 본다. 스페이스, Enter, 마우스 왼쪽 누름을 받는다.
        /// Keyboard.current와 Mouse.current를 사용하며, 눌렸으면 true를 반환한다.
        /// </summary>
        private static bool SubmitPressed()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool key = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            return key || (mouse != null && mouse.leftButton.wasPressedThisFrame);
        }
    }
}
