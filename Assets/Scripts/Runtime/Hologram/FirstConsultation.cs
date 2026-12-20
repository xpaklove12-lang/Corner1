using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>첫 기록의 소견 선택, 작성자 조회와 수면장치 담당자 호출을 순서대로 처리한다.</summary>
    public sealed class FirstConsultation : MonoBehaviour
    {
        private enum Page { None, Lookup, Profile, Wake, Note, Writing, Author, Identity, Manual, Directory, Manager, Calling, Called, Complete }

        [Header("상담 연결")]
        [SerializeField] private HologramProfile _client;
        [SerializeField] private HologramProfile _manager;
        [SerializeField] private MonitorCallButton _call;
        [SerializeField, Min(0.1f)] private float _confirmationSeconds = 1.2f;

        [Header("기록 화면")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private TMP_Text _primary;
        [SerializeField] private TMP_Text _secondary;
        [SerializeField] private TMP_Text _keys;
        private Page _page;
        private int _focus;
        private string _first;
        private string _second;
        private Vector2 _mouse;
        private float _until;
        private bool _profileRead;

        /// <summary>
        /// 상담 전 조회를 연다. 이전 열람 상태를 초기화하고 책상 컴퓨터의 첫 메뉴를 표시한다.
        /// </summary>
        public void BeginLookup()
        {
            _profileRead = false;
            Show(Page.Lookup);
        }

        /// <summary>
        /// 현재 조회 화면과 선택한 항목을 사용해 개인 정보나 기상 기록을 연다.
        /// 자기 정보를 읽고 대화로 돌아가기로 했을 때만 패널을 닫고 true를 반환한다.
        /// </summary>
        private bool ReadLookup()
        {
            if (_page == Page.Lookup || (_page == Page.Profile && _focus == 1))
                Show(_focus == 0 ? Page.Profile : Page.Wake);
            else if (!_profileRead)
                Show(Page.Profile);
            else
            {
                _page = Page.None;
                _panel.SetActive(false);
                return true;
            }
            return false;
        }

        private bool Choosing => _page == Page.Note || _page == Page.Lookup || _page == Page.Profile;
        public bool LookingUp => _page == Page.Lookup || _page == Page.Profile || _page == Page.Wake;
        public bool Active => _page != Page.None && _page != Page.Writing && _page != Page.Complete;

        /// <summary>profile이 지정된 첫 손님이고 첫 상담일 때만 기록 후 호출 절차를 사용한다.</summary>
        public bool Accepts(HologramProfile profile) =>
            profile != null && profile == _client && HologramRecords.Consulted(profile) == 0;

        /// <summary>첫 기록의 중단 여부와 실제 마지막 질문을 읽어 선택 가능한 두 소견을 준비한다.</summary>
        public void Begin()
        {
            bool failed = HologramRecords.SlotFailed(_client, 0);
            _first = failed ? "notes.unconfirmed" : "notes.scar";
            _second = failed ? "notes.leave" : Flags.IsOn("fac_invited_back") ? "notes.again" : "notes.lighter";
            _page = Page.Note;
        }

        /// <summary>저장한 첫 상담의 본문과 소견을 다시 보여 주고 작성자 확인을 기다린다.</summary>
        public void ShowAuthor() => Show(Page.Author);

        /// <summary>호출 확인 뒤 한 번만 도착을 알리고 대기 상태로 돌아간다.</summary>
        public bool ConsumeArrival()
        {
            if (_page != Page.Complete) return false;
            _page = Page.None;
            return true;
        }

        /// <summary>화면 page의 본문과 다음 행동을 채우고 첫 번째 항목에 초점을 둔다.</summary>
        private void Show(Page page)
        {
            _page = page;
            _panel.SetActive(true);
            _focus = 0;
            _mouse = Mouse.current?.position.ReadValue() ?? Vector2.zero;
            _secondary.gameObject.SetActive(Choosing);
            _primary.gameObject.SetActive(page < Page.Calling);
            _primary.color = Color.white;
            _keys.text = page >= Page.Calling ? "" : Strings.Get(Choosing ? "notes.keys" : "notes.confirm");
            switch (page)
            {
                case Page.Lookup:
                    _title.text = Strings.Get("lookup.title");
                    _body.text = Strings.Get("lookup.prompt");
                    _first = "lookup.profile";
                    _second = "lookup.wake";
                    break;
                case Page.Profile:
                    _profileRead = true;
                    _title.text = Strings.Get("lookup.profile");
                    _body.text = Strings.Get("lookup.details");
                    _first = "lookup.back";
                    _second = "lookup.wake";
                    break;
                case Page.Wake:
                    _title.text = Strings.Get("lookup.wake");
                    _body.text = Strings.Get("lookup.source");
                    _primary.text = Strings.Get(_profileRead ? "lookup.back" : "lookup.profile");
                    break;
                case Page.Note:
                    _title.text = Strings.Get("notes.head");
                    _body.text = _client.SlotText(0) + "\n\n" + Strings.Get("notes.pick");
                    break;
                case Page.Author:
                    _title.text = _client.DisplayName + "   /   " + Strings.Get("holo.record_title") + "   ·   " + Strings.Get("holo.saved");
                    _body.text = _client.SlotText(0) + "\n\n" + Strings.Get("notes.saved");
                    _primary.text = Strings.Get("notes.author");
                    break;
                case Page.Identity:
                    _title.text = Strings.Get("notes.identity");
                    _body.text = Strings.Get("notes.unknown");
                    _primary.text = Strings.Get("notes.manual");
                    break;
                case Page.Manual:
                    _title.text = Strings.Get("notes.manual");
                    _body.text = Strings.Get("notes.reason") + "\n\n" + Strings.Get("notes.thought");
                    _primary.text = Strings.Get("notes.lookup");
                    break;
                case Page.Directory:
                    _title.text = Strings.Get("notes.roster");
                    _body.text = Strings.Get("notes.list");
                    _primary.text = Strings.Get("notes.sleep");
                    break;
                case Page.Manager:
                    _title.text = _manager.InfoText();
                    _body.text = Strings.Get("notes.job");
                    _primary.text = Strings.Get("holo.call");
                    break;
                case Page.Calling:
                case Page.Called:
                    _title.text = _manager.InfoText();
                    _body.text = Strings.Get(page == Page.Calling ? "holo.calling" : "holo.called");
                    break;
            }
            Highlight();
        }

        /// <summary>마우스와 키 입력으로 현재 단계를 진행하고 호출 확인 후 확대 화면을 닫을 때만 true를 반환한다.</summary>
        public bool Read()
        {
            if (!_panel.activeSelf)
            {
                Show(_page);
                return false;
            }
            if (_page == Page.Calling)
            {
                if (_call.CallingDone(_manager))
                {
                    GameSound.Play(SoundCue.RecordReturn);
                    Show(Page.Called);
                    _until = Time.unscaledTime + _confirmationSeconds;
                }
                return false;
            }
            if (_page == Page.Called)
            {
                if (Time.unscaledTime < _until) return false;
                _page = Page.Complete;
                _panel.SetActive(false);
                return true;
            }

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool submit = kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
            int old = _focus;
            if (Choosing && kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ||
                kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)) _focus = 1 - _focus;
            if (mouse != null)
            {
                Vector2 pos = mouse.position.ReadValue();
                bool clicked = mouse.leftButton.wasPressedThisFrame;
                if (pos != _mouse || clicked)
                {
                    _mouse = pos;
                    bool first = RectTransformUtility.RectangleContainsScreenPoint(_primary.rectTransform, pos);
                    bool second = Choosing && RectTransformUtility.RectangleContainsScreenPoint(_secondary.rectTransform, pos);
                    if (first || second)
                    {
                        _focus = first ? 0 : 1;
                        submit |= clicked;
                    }
                }
            }
            if (old != _focus) Highlight();
            if (!submit) return false;
            GameSound.Play(SoundCue.Select);
            if (LookingUp) return ReadLookup();
            if (Choosing)
            {
                HologramRecords.ChooseNote(_client, _focus == 0 ? _first : _second);
                _panel.SetActive(false);
                _page = Page.Writing;
            }
            else if (_page == Page.Manager)
            {
                _call.Press(_manager);
                Show(Page.Calling);
            }
            else Show(_page + 1);
            return false;
        }

        /// <summary>두 소견의 문구와 현재 초점을 사용해 선택 표식을 바꾼다.</summary>
        private void Highlight()
        {
            if (!Choosing) return;
            _primary.text = (_focus == 0 ? "●  " : "○  ") + Strings.Get(_first);
            _secondary.text = (_focus == 1 ? "●  " : "○  ") + Strings.Get(_second);
            _primary.color = _focus == 0 ? Color.white : Color.gray;
            _secondary.color = _focus == 1 ? Color.white : Color.gray;
        }
    }
}
