using System.Collections.Generic;
using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 눈 미로에서 지금까지 모은 기억 조각과 조합으로 얻은 결론을 Tab으로 열어 읽는 화면. 원래 상담의 파편 보기 화면(DoorView)을 보기 전용으로 쓴다.
    /// A/D로 고르고 Tab이나 Esc로 닫는다. 열린 동안에는 미로, 대화, 조합의 입력을 막는다. 이름과 설명은 Flags.csv의 글이다.
    /// </summary>
    public class ClueBrowser : MonoBehaviour
    {
        // 한글이 든 띄어쓰기 단위 낱말
        private const string HANGUL_WORD = @"[^\s<>]*[가-힣][^\s<>]*";

        [Header("연결")]
        [Tooltip("모은 조각을 알려 주는 마음의 목소리")]
        [SerializeField] private PupilVoice _voice;
        [Tooltip("조합으로 얻은 결론을 알려 주는 조합")]
        [SerializeField] private FragmentFusion _fusion;

        [Header("화면")]
        [Tooltip("열고 닫는 파편 보기 화면의 뿌리")]
        [SerializeField] private GameObject _root;
        [SerializeField] private RectTransform[] _slots = new RectTransform[0];
        [SerializeField] private KeyGraphic[] _orbs = new KeyGraphic[0];
        [Tooltip("구슬과 같은 순서의 외곽선. 고른 구슬의 것만 켠다")]
        [SerializeField] private OrbOutline[] _outlines = new OrbOutline[0];
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _description;
        [SerializeField] private TMP_Text _keys;
        [Tooltip("문 화면에서 쓰는 알림 글. 보기 전용이라 비워 둔다")]
        [SerializeField] private TMP_Text _notice;

        [Header("구슬")]
        [Tooltip("모은 조각 구슬의 색")]
        [SerializeField] private Color _fragmentColor = new Color(0.4f, 0.65f, 1f, 1f);
        [Tooltip("조합으로 얻은 결론 구슬의 색")]
        [SerializeField] private Color _conclusionColor = new Color(1f, 0.85f, 0.45f, 1f);
        [SerializeField, Min(1f)] private float _selectedScale = 1.5f;
        [SerializeField, Range(0f, 1f)] private float _otherAlpha = 0.3f;

        private bool _open;
        private int _index;
        private readonly List<string> _clues = new List<string>();

        /// <summary>단서 보기 화면이 열려 있는지</summary>
        public bool IsOpen => _open;

        void Awake()
        {
            _root.SetActive(false);
        }

        void OnDisable()
        {
            SetOpen(false);
        }

        void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            if (!_open)
            {
                if (kb.tabKey.wasPressedThisFrame && !ModalInput.Blocks(Modal.Encounter)) SetOpen(true);
                return;
            }
            if (kb.tabKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
            {
                if (kb.escapeKey.wasPressedThisFrame) EscapeKey.MarkUsed();
                SetOpen(false);
                return;
            }
            int before = _index;
            if (_clues.Count > 0 && !ModalInput.Blocks(Modal.DialogueLog | Modal.Settings))
            {
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) _index--;
                if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) _index++;
                _index = (_index + _clues.Count) % _clues.Count;
            }
            HoverSelect();
            if (_index != before) GameSound.Play(SoundCue.CursorMove);
            Refresh();
        }

        /// <summary>
        /// 화면을 열거나 닫는다. 열 때 단서 목록을 다시 모으고 가장 최근 단서를 고른다.
        /// open을 사용하며, _open, _index, _clues, 화면 표시, 단서 보기 입력 막기를 바꾼다.
        /// </summary>
        private void SetOpen(bool open)
        {
            if (_open == open) return;
            _open = open;
            GameSound.Play(open ? SoundCue.PanelOpen : SoundCue.PanelClose);
            _root.SetActive(open);
            if (open)
            {
                ModalInput.Open(Modal.Clues);
                Collect();
                _index = Mathf.Max(0, _clues.Count - 1);
                Refresh();
            }
            else ModalInput.Close(Modal.Clues);
        }

        /// <summary>
        /// 모은 조각(얻은 순서) 뒤에 조합으로 얻은 결론(얻은 순서)을 이어 단서 목록을 만든다. 구슬 칸 수까지만 담는다.
        /// 마음의 목소리의 모은 조각과 조합의 얻은 결론을 사용하며, _clues를 바꾼다.
        /// </summary>
        private void Collect()
        {
            _clues.Clear();
            foreach (string flag in _voice.Collected) if (_clues.Count < _slots.Length) _clues.Add(flag);
            foreach (string flag in _fusion.Made) if (_clues.Count < _slots.Length) _clues.Add(flag);
        }

        /// <summary>
        /// 구슬 줄, 이름, 설명, 조작 안내를 지금 고른 단서에 맞춘다.
        /// _clues와 _index, 구슬 설정을 사용하며, 화면의 표시와 글을 바꾼다.
        /// </summary>
        private void Refresh()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                bool show = i < _clues.Count;
                if (_slots[i].gameObject.activeSelf != show) _slots[i].gameObject.SetActive(show);
                if (!show) continue;
                string flag = _clues[i];
                KeyGraphic orb = _orbs[i];
                orb.Seed = KeyGraphic.SeedOf(flag);
                // 원래 파편 보기처럼 합쳐야 하는 조각은 그 몫만큼 쪼개진 구슬로 그린다.
                float portion = _fusion.PortionOf(flag);
                orb.Broken = portion < 1f;
                orb.Portion = portion;
                Color color = _voice.StageOf(flag) >= 0 ? _fragmentColor : _conclusionColor;
                if (i != _index) color.a *= _otherAlpha;
                if (orb.color != color) orb.color = color;
                orb.rectTransform.localScale = Vector3.one * (i == _index ? _selectedScale : 1f);
                orb.rectTransform.anchoredPosition = Vector2.zero;
                _outlines[i].enabled = i == _index;
            }
            SetText(_notice, "");
            if (_clues.Count == 0)
            {
                SetText(_name, Strings.Get("ui.fragments_none"));
                SetText(_description, "");
                SetText(_keys, Strings.Get("ui.door_keys_browse_whole"));
                return;
            }
            string selected = _clues[_index];
            SetText(_name, Flags.TitleOf(selected) ?? selected);
            SetText(_description, KeepWords(Flags.TextOf(selected) ?? ""));
            SetText(_keys, Strings.Get("ui.door_keys_browse_whole"));
        }

        /// <summary>
        /// 마우스를 움직여 구슬 위에 올리면 그 구슬을 고른다.
        /// _clues의 수와 마우스 자리를 사용하며, _index를 바꾼다.
        /// </summary>
        private void HoverSelect()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || mouse.delta.ReadValue() == Vector2.zero) return;
            Vector2 point = mouse.position.ReadValue();
            Camera canvasCamera = _slots[0].GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            for (int i = 0; i < _clues.Count; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(_slots[i], point, canvasCamera)) _index = i;
        }

        /// <summary>
        /// 줄이 낱말 중간에서 바뀌지 않도록 한글 낱말을 줄바꿈 금지 태그로 감싼다.
        /// text를 사용하며, 감싼 글을 반환한다.
        /// </summary>
        private static string KeepWords(string text) => string.IsNullOrEmpty(text) ? text : Regex.Replace(text, HANGUL_WORD, "<nobr>$0</nobr>");

        /// <summary>
        /// 글이 바뀔 때만 넣는다.
        /// label과 value를 사용하며, label의 글을 바꾼다.
        /// </summary>
        private static void SetText(TMP_Text label, string value)
        {
            if (label.text != value) label.text = value;
        }
    }
}
