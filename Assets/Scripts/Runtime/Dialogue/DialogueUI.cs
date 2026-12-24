using System.Collections.Generic;
using System;

using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Serialization;
using UnityEngine.UI;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>대화 칸, 이름 칸, 선택지와 상황 창을 IDialogueHost(상담은 디렉터)가 주는 내용에 맞춘다. 에디트 모드에서는 미리보기를 켰을 때만 갱신된다.</summary>
    [ExecuteAlways]
    public class DialogueUI : MonoBehaviour
    {
        [Header("번역")]
        [SerializeField] private LocalizedString _lockedChoice = new LocalizedString();
        [SerializeField] private LocalizedString _choiceFormat = new LocalizedString();

        [Header("연결")]
        [Tooltip("보일 내용을 주고 고른 선택지를 받는 컴포넌트. IDialogueHost를 구현해야 한다(상담 씬은 디렉터)")]
        [SerializeField, FormerlySerializedAs("_director"), FormerlySerializedAs("director")] private MonoBehaviour _host;
        [Tooltip("상황 글이 바뀌면 화면 가운데에 띄우는 창")]
        [SerializeField] private SituationPopupUI _situationPopup;
        [Tooltip("대화 칸을 화면 아래에서 올리고 내리는 움직임")]
        [SerializeField] private RisingPanel _dialoguePanel;
        [Header("에디트 모드")]
        [Tooltip("켜면 에디트 모드에서도 보일 내용을 UI에 보여 준다. 켜 둔 채 저장하면 대화 칸과 선택지의 글, 배치가 씬에 함께 저장된다")]
        [SerializeField] private bool _previewInEditor;

        [Header("글")]
        [SerializeField, FormerlySerializedAs("message")] private Text _message;
        [Tooltip("주인공의 서술, 생각, 행동 줄 앞에 붙는 표시. 다른 인물의 말 줄에는 붙지 않는다")]
        [SerializeField, FormerlySerializedAs("messagePrefix")] private string _messagePrefix = "";

        [Header("말과 독백 구분")]
        [Tooltip("켜면 책상 화면과 미로의 다른 인물 말 줄에 이름 칸을 띄우고 따옴표와 줄 앞 표시를 떼며, 책상 화면의 주인공 줄은 독백 색 기울임으로 보인다")]
        [SerializeField] private bool _markSpeech;
        [Tooltip("손님이 말하는 줄에서만 켜는 이름 칸. Play 중에만 켜고 끈다")]
        [SerializeField] private GameObject _nameBox;
        [Tooltip("이름 칸 안에 말하는 사람의 이름을 쓰는 글")]
        [SerializeField] private TMP_Text _nameLabel;
        [Tooltip("독백 줄의 글자색")]
        [SerializeField] private Color _thoughtColor = new Color(0.68f, 0.68f, 0.68f, 1f);

        // 상대의 말 줄에 맞춰 판 자리를 옮기는 컴포넌트 참조
        [Header("판 자리")]
        [Tooltip("상대의 말이면 판을 머리 옆으로, 서술과 행동이면 아래로, 미로 화면이면 얼굴 칸 오른쪽으로 옮기는 컴포넌트")]
        [SerializeField] private DialoguePlatePlacement _platePlacement;
        [Tooltip("켜면 미로 화면의 대화 판은 아래에서 올라오지 않고 제자리에서 나타나고 사라진다. 책상 화면의 판은 그대로 올라온다")]
        [SerializeField] private bool _mazePlateInPlace = true;

        [Header("선택지")]
        [SerializeField, FormerlySerializedAs("optionButtons")] private Button[] _optionButtons = new Button[3];
        [SerializeField, FormerlySerializedAs("optionLabels")] private Text[] _optionLabels = new Text[3];
        // 빨간 문 질문의 답 끝에 보일 구슬 아이콘 추가
        [Tooltip("선택지마다 글 끝에 보일 구슬 아이콘. 선택지 글(Text)의 자식으로 두고 앵커를 왼쪽 가운데에 둔다. 빨간 문 질문의 답에만 보인다")]
        [SerializeField] private KeyGraphic[] _optionOrbs = new KeyGraphic[3];
        [Tooltip("선택지 글 끝과 구슬 아이콘 사이 간격(캔버스 단위)")]
        [SerializeField] private float _optionOrbGap = 12f;
        [Tooltip("공통 선택지 버튼. 시작 대화에서는 '처음 이야기로', 미로 스테이지의 대화에서는 '다시 미로로'가 된다")]
        [SerializeField] private Button _returnButton;
        [SerializeField] private Text _returnLabel;
        [Tooltip("선택지 버튼만 따로 담는 창. 지정하면 고를 선택지가 있을 때만 켠다. 비우면 대화 칸 안의 선택지를 그대로 쓴다")]
        [SerializeField] private GameObject _choiceWindow;
        [Tooltip("선택지 창의 CanvasGroup. 판이 다 올라오기 전에는 선택지를 투명하게 하고 누를 수 없게 한다")]
        [SerializeField] private CanvasGroup _choiceGroup;
        [Tooltip("선택지 글 앞에 번호(1. 2. ...)를 붙일지. 꺼도 숫자키로 고르는 것은 그대로 된다")]
        [SerializeField] private bool _showChoiceNumbers = true;
        [Tooltip("고른 선택지의 바탕에 가로로 흐르는 연기 머티리얼")]
        [SerializeField] private Material _selectedChoiceGlow;
        [Tooltip("판 안 선택지가 판 글이 다 찍힌 뒤 위에서부터 한 줄씩 나타나는 간격(초). 줄마다 CanvasGroup이 있어야 한다")]
        [SerializeField] private float _inPlateChoiceInterval = 0.08f;
        [Tooltip("판 안 선택지 한 줄이 투명에서 다 보이기까지 걸리는 시간(초)")]
        [SerializeField] private float _inPlateChoiceFadeSeconds = 0.12f;
        // 선택지 창이 부드럽게 나타나는 시간 값 추가
        [Tooltip("판 밖 선택지 창이 나타나기 전에 쉬는 시간(초)")]
        [SerializeField, Min(0f)] private float _choiceFadeDelaySeconds = 0.12f;
        [Tooltip("판 밖 선택지 창이 투명에서 다 보이기까지 걸리는 시간(초). 다 보인 뒤에 선택지 줄이 나타난다")]
        [SerializeField, Min(0f)] private float _choiceFadeSeconds = 0.12f;
        [Tooltip("판 밖 선택지 줄 사이의 간격(초). 0이면 모든 줄이 한 번에 나타난다")]
        [SerializeField, Min(0f)] private float _choiceRowInterval;
        [Tooltip("판 밖 선택지 한 줄이 투명에서 다 보이기까지 걸리는 시간(초). 모든 줄이 다 보인 뒤에 고를 수 있다")]
        [SerializeField, Min(0f)] private float _choiceRowFadeSeconds = 0.15f;
        [NonSerialized] private float _choiceShownAt = -1f;
        // 위아래로 고를 수 있는 버튼과 그 목록을 구분하는 장면 표시.
        [NonSerialized] private readonly List<Button> _cursorButtons = new List<Button>();
        [NonSerialized] private string _cursorKey;
        // 같은 장면에서 선택이 잠시 비었다가 돌아올 때 다시 고를 줄 번호
        [NonSerialized] private int _cursorIndex;
        private Graphic _glowingChoice;
        private Material _choiceBaseMaterial;
        // 글이 마지막으로 찍히고 있던 프레임
        [NonSerialized] private int _typingFrame = -1;
        // 지난 프레임에 고른 선택지 버튼과 선택지 첫 줄이 보였는지. 바뀔 때만 소리를 내려고 기억한다.
        [NonSerialized] private Button _cursorSelected;
        [NonSerialized] private bool _choiceWindowShown;
        // 선택지가 모두 다 나타나 고를 수 있는지
        [NonSerialized] private bool _choicesReady;
        // 판 안 선택지가 나타나기 시작한 실제 시간(없으면 -1), 판 글을 찍는 컴포넌트, 위에서부터 줄 세우기에 쓰는 보이는 줄 목록
        [NonSerialized] private float _choiceRevealStart = -1f;
        [NonSerialized] private Typewriter _messageTyper;
        [NonSerialized] private readonly List<Button> _revealRows = new List<Button>();
        // 대화 칸 글과 상황 창 글이 바뀔 때 앞 줄 소리를 끊으려고 지난 프레임의 글 추가
        [NonSerialized] private string _shownLineKey;
        // 대화 칸이 다 올라와 글이 보인 줄만 연출에 알리려고 마지막으로 알린 줄 추가
        [NonSerialized] private string _fxLineKey;
        // 매 프레임 IDialogueHost가 채우는 보일 내용
        [NonSerialized] private readonly DialogueView _view = new DialogueView();

        private IDialogueHost Host => _host as IDialogueHost;

        // 신뢰와 부담감을 없애며 부담감 막대와 신뢰도 막대 설정을 지움

        // 깜빡임 전체 화면 페이드 필드 제거

        void Awake()
        {
            _messageTyper = _message.GetComponent<Typewriter>();
            // 줄 버튼 클릭은 Play를 시작할 때 한 번만 연결한다.
            if (!Application.isPlaying) return;
            // 선택지 버튼은 프리팹이 씬의 대화 진행을 몰라도 되도록 여기서 연결한다.
            for (int i = 0; i < _optionButtons.Length; i++)
            {
                int idx = i;
                _optionButtons[i].onClick.AddListener(() => { if (Host.AcceptInput && !DialogueHide.SubmitIsHide) Host.ChooseOption(idx); });
            }
            // 대화 칸을 내리는 Enter는 선택으로 치지 않음
            _returnButton.onClick.AddListener(() => { if (!DialogueHide.SubmitIsHide) Host.ChooseCommonChoice(); });
        }

        void OnValidate()
        {
            // 오브젝트를 끌어 넣으면 첫 컴포넌트가 들어가므로, 그 오브젝트에서 IDialogueHost를 구현한 컴포넌트를 찾아 넣는다.
            if (_host == null || _host is IDialogueHost) return;
            _host = _host.GetComponent<IDialogueHost>() as MonoBehaviour;
            if (_host == null) Debug.LogWarning("DialogueUI의 연결 칸에는 IDialogueHost를 구현한 컴포넌트를 넣어야 한다.", this);
        }

        // 화면이 꺼지면 대화 칸 내림 상태를 비움
        void OnDisable()
        {
            SetChoiceGlow(null);
            DialogueHide.Clear();
        }

        void Update()
        {
            // 에디트 모드에서 씬을 열기만 해도 UI 값이 바뀌어 저장되지 않도록, 미리보기를 켰을 때만 갱신한다.
            if (!Application.isPlaying && !_previewInEditor) return;
            IDialogueHost host = Host;
            if (host == null) return;
            _view.Clear();
            host.FillView(_view);
            string sit = _view.Situation ?? "";
            bool situationWasOpen = ModalInput.IsOpen(Modal.Situation);
            // 공용 문구 속 이름과 대명사를 지금 손님에 맞춘다.
            sit = host.Personalize(sit);
            bool deskTalk = _view.DeskTalk;
            _situationPopup.Present(sit, _view.PopupSituation ? sit : null);
            // 기다릴 때 상황 글로 상황 창이 열린 순간 그 줄에 정한 소리를 낸다.
            if (_view.IdleSituation && !situationWasOpen && ModalInput.IsOpen(Modal.Situation)) GameSound.NoteSceneLine(EndingScript.Idle);

            IReadOnlyList<DialogueRunner.ChoiceView> choices = _view.Choices;
            EnsureButtons(choices.Count);
            LayoutButtons(choices.Count);
            bool showReturn = _view.ShowCommonChoice;
            bool anyChoice = choices.Count > 0 || showReturn;
            if (_choiceWindow != null && _choiceWindow.activeSelf != anyChoice) _choiceWindow.SetActive(anyChoice);
            for (int i = 0; i < _optionButtons.Length; i++)
            {
                bool show = i < choices.Count;
                if (_optionButtons[i] != null && _optionButtons[i].gameObject.activeSelf != show)
                    _optionButtons[i].gameObject.SetActive(show);
                if (!show || i >= _optionLabels.Length) continue;
                DialogueRunner.ChoiceView c = choices[i];
                // 번호와 글을 잇는 순서도 언어별 글(ui.choice)이 정한다.
                Set(_optionLabels[i], ChoiceText(i + 1, c.Available ? c.Text : (_lockedChoice.IsEmpty ? "" : _lockedChoice.GetLocalizedString())));
                // 빨간 문 질문의 답이면 글 끝에 그 답이 쓰는 구슬을 보임
                if (i < _optionOrbs.Length && _optionOrbs[i] != null) PlaceOptionOrb(host, _optionOrbs[i], _optionLabels[i], c.OrbFlag);

            }

            // 부담감을 없애며 부담감 막대 채움과 깜빡일 때 막대를 가리던 것을 지움

            // 대화 칸을 내린 동안에는 공통 선택지 버튼도 숨김
            bool returnVisible = showReturn && !DialogueHide.IsHidden;
            if (_returnButton != null && _returnButton.gameObject.activeSelf != returnVisible)
                _returnButton.gameObject.SetActive(returnVisible);
            if (showReturn)
            {
                // 보이는 선택지 바로 다음 번호와 자리에 표시
                Set(_returnLabel, ChoiceText(choices.Count + 1, _view.CommonChoiceText));
                PlaceReturnButton(choices.Count);
            }

            // 보일 글이나 선택지가 있을 때만 대화 칸을 올리고, 다 올라온 뒤에 글을 찍는다.
            // 대화 칸이 올라와 있는 동안은 미로에서 움직일 수 없으므로 언제나 뒤의 눈을 어둡게 한다.
            string raw = _view.Message ?? "";
            // 따옴표로 시작하는 줄은 다른 인물의 말이고, 나머지는 주인공의 서술, 생각, 행동 줄이다.
            // 파편 조사 글은 따옴표가 있어도 누가 한 말인지 알 수 없으므로 서술로 본다.
            bool spoken = !string.IsNullOrEmpty(raw) && ClientSession.IsSpokenLine(raw) && !_view.InvestigationLine;
            bool speech = _markSpeech && spoken;
            // 줄 앞 표시는 주인공 줄에만 붙이고, 주인공 줄은 책상 화면과 미로 모두 독백 색으로 보이며 책상 화면에서만 기울임
            string text = host.Personalize(raw);
            if (!speech) text = Prefixed(text, _messagePrefix);
            string message = speech ? MarkSpeech(text, false, false) : _markSpeech ? MarkSpeech(text, true, deskTalk) : text;
            bool panelShown = message.Length > 0 || choices.Count > 0 || showReturn;
            // 글을 찍기 전에 판을 줄의 종류에 맞는 자리로 옮기고, 판이 내려갈 때는 자리를 두어 그 자리에서 내려가게 함
            // 미로에서 선택지를 판 안에 넣을 때 판 높이를 글에 맞추도록 보일 글도 넘김
            if (panelShown) _platePlacement.Place(_view.DeskScreen, speech, anyChoice, message);
            // 미로 화면의 판은 제자리에 나타나, 판 안 선택지를 볼 때 시선이 위에서 아래로만 움직이게 한다.
            // 잠긴 문 글처럼 글만 먼저 뜨고 다음 프레임에 선택지가 붙는 판도 같은 방식으로 나타나도록 선택지 유무로 가르지 않는다.
            bool inPlateChoices = anyChoice && _platePlacement.ChoicesInPlate;
            _dialoguePanel.SetShown(panelShown, _view.DeskScreen || !_mazePlateInPlace);
            Set(_message, _dialoguePanel.IsRaised ? message : "");
            // 넘김 표시는 글이 다 찍힌 뒤에 보이고, 선택지가 나올 줄에서는 숨김
            _platePlacement.ShowAdvanceMark(!_platePlacement.ChoicesInPlate && !_messageTyper.IsTyping && !(anyChoice && !_view.ReadingResponse));
            // 선택지는 판이 다 올라오고 판 글이 다 찍힌 뒤에 보인다.
            // 상담실 대화 칸은 Enter로 내리고 올림. 내린 동안에는 선택지도 숨김
            if (Application.isPlaying)
            {
                DialogueHide.Tick(deskTalk && panelShown, _dialoguePanel.IsRaised && !ModalInput.Blocks(Modal.Encounter | Modal.Call));
                _dialoguePanel.Concealed = DialogueHide.IsHidden;
            }
            // 상대의 말이 다 찍히고 내렸던 판이 다 올라온 뒤에 선택지를 보임
            bool choicesVisible = anyChoice && !DialogueHide.IsHidden && _dialoguePanel.IsRaised && !_dialoguePanel.IsConcealMoving && !_messageTyper.IsTyping;
            // 첫 줄이 나타나기 시작하는 순간 창 소리를 내고, 모든 줄이 다 나타난 뒤에 고를 수 있다.
            bool choicesSeen = choicesVisible;
            bool choicesReady = choicesVisible;
            if (Application.isPlaying)
            {
                // 판 밖 선택지는 창이 먼저 나타난 뒤 줄이, 판 안 선택지는 줄만 차례로 나타남
                float groupAlpha = ShowChoiceGroup(choicesVisible, !inPlateChoices);
                float lead = inPlateChoices ? _inPlateChoiceInterval : _choiceFadeDelaySeconds + _choiceFadeSeconds;
                float interval = inPlateChoices ? _inPlateChoiceInterval : _choiceRowInterval;
                float rowFade = inPlateChoices ? _inPlateChoiceFadeSeconds : _choiceRowFadeSeconds;
                choicesReady = RevealChoiceRows(choicesVisible, lead, interval, rowFade, out bool firstRowShown) && choicesVisible;
                choicesSeen = choicesVisible && (inPlateChoices ? firstRowShown : groupAlpha > 0f);
                // 판이 나타나는 동안 한마디 시간이 줄지 않게 알린다. 보일 글이 없으면 막지 않는다.
                host.ReportView(!panelShown || _dialoguePanel.IsRaised, choicesReady);
            }
            // 씬에 켜 둔 채 저장된 창을 처음 끌 때는 소리를 내지 않는다.
            if (_choiceWindow != null && choicesSeen != _choiceWindowShown) GameSound.Play(choicesSeen ? SoundCue.PanelOpen : SoundCue.PanelClose);
            _choiceWindowShown = choicesSeen;
            if (choicesReady && !_choicesReady) PlayMetrics.ChoiceShown();
            _choicesReady = choicesReady;
            // 대화 칸 글이나 상황 창 글이 바뀌면 앞 줄에서 낸 소리를 끊도록 알림 추가
            string lineKey = raw + "\n\u0001" + (ModalInput.IsOpen(Modal.Situation) ? sit : "");
            if (Application.isPlaying && lineKey != _shownLineKey)
            {
                _shownLineKey = lineKey;
                GameSound.NoteDialogueTextChanged();
            }
            // 바뀐 줄의 원래 글로 그 줄에 붙은 연출을 재생하도록 알림 추가. 대화 칸이 올라오는 동안은 글이 비어 있어 다 올라온 뒤에 알린다.
            if (Application.isPlaying && lineKey != _fxLineKey && (raw.Length == 0 || _dialoguePanel.IsRaised))
            {
                _fxLineKey = lineKey;
                GameFx.NoteLine(raw, ModalInput.IsOpen(Modal.Situation) ? _view.Situation : "");
            }
            if (_markSpeech && Application.isPlaying)
                UpdateNameBox(speech && _dialoguePanel.IsRaised, _view.SpeakerName);
            UpdateChoiceCursor(host, choices.Count, showReturn);
        }

        /// <summary>
        /// 선택지 창을 켜 둔 채 보이거나 숨기고, 숨은 동안 클릭을 막는다. 창을 끄지 않으므로 판 안 선택지 높이는 계속 잴 수 있다.
        /// fade이면 잠깐 쉰 뒤 서서히 보이고 다 보이기 전에는 클릭을 막는다. 숨길 때는 바로 숨긴다.
        /// visible, fade, 쉬는 시간과 나타나는 시간을 사용하며, _choiceShownAt과 _choiceGroup의 투명도, 상호작용, 레이캐스트 막기를 바꾸고 지금 투명도를 반환한다.
        /// </summary>
        private float ShowChoiceGroup(bool visible, bool fade)
        {
            if (!visible) _choiceShownAt = -1f;
            else if (_choiceShownAt < 0f) _choiceShownAt = Time.unscaledTime;
            float alpha = visible ? 1f : 0f;
            if (visible && fade)
            {
                float elapsed = Time.unscaledTime - _choiceShownAt - _choiceFadeDelaySeconds;
                alpha = elapsed < 0f ? 0f : _choiceFadeSeconds <= 0f ? 1f : Mathf.SmoothStep(0f, 1f, elapsed / _choiceFadeSeconds);
            }
            bool clickable = alpha >= 1f;
            if (_choiceGroup.alpha != alpha) _choiceGroup.alpha = alpha;
            if (_choiceGroup.interactable != visible) _choiceGroup.interactable = visible;
            if (_choiceGroup.blocksRaycasts != clickable) _choiceGroup.blocksRaycasts = clickable;
            return alpha;
        }

        /// <summary>
        /// 선택지를 lead 뒤부터 위에서 interval 간격으로 한 줄씩 fade 동안 나타나게 한다. interval이 0이면 모든 줄이 함께 나타나고, visible이 아니면 모든 줄을 다 보인 상태로 둔다.
        /// visible, lead, interval, fade, 보이는 선택지 버튼과 공통 선택지 버튼의 줄 순서를 사용하며, _choiceRevealStart와 줄마다 CanvasGroup의 투명도, 레이캐스트 막기를 바꾼다.
        /// 모든 줄이 다 나타났는지를 반환하고, 첫 줄이 나타나기 시작했는지를 firstRowShown으로 돌려준다.
        /// </summary>
        private bool RevealChoiceRows(bool visible, float lead, float interval, float fade, out bool firstRowShown)
        {
            if (!visible) _choiceRevealStart = -1f;
            else if (_choiceRevealStart < 0f) _choiceRevealStart = Time.unscaledTime;
            float elapsed = visible ? Time.unscaledTime - _choiceRevealStart : float.MaxValue;
            fade = Mathf.Max(0.01f, fade);
            _revealRows.Clear();
            foreach (Button b in _optionButtons)
                if (b.gameObject.activeSelf) _revealRows.Add(b);
            if (_returnButton.gameObject.activeSelf) _revealRows.Add(_returnButton);
            // 세로 묶음은 형제 순서대로 위에서 아래로 놓이므로 그 순서로 차례를 매긴다.
            _revealRows.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
            // 첫 줄은 lead 뒤에 나타나기 시작하고, 마지막 줄이 다 보여야 모든 줄이 나타난 것이다.
            firstRowShown = _revealRows.Count > 0 && elapsed > lead;
            bool allShown = elapsed >= lead + Mathf.Max(0, _revealRows.Count - 1) * interval + fade;
            for (int i = 0; i < _revealRows.Count; i++)
            {
                CanvasGroup row = _revealRows[i].GetComponent<CanvasGroup>();
                float alpha = Mathf.Clamp01((elapsed - lead - i * interval) / fade);
                if (row.alpha != alpha) row.alpha = alpha;
                // 먼저 보인 줄도 모든 줄이 다 나타나기 전에는 누를 수 없어 키보드, 숫자 키와 같은 때부터 고른다.
                if (row.blocksRaycasts != allShown) row.blocksRaycasts = allShown;
            }
            return allShown;
        }

        /// <summary>
        /// Play 중 보이는 선택지 버튼을 위아래로 고를 수 있게 잇고, 고른 버튼을 EventSystem의 선택으로 유지한다.
        /// 위아래 옮기기는 여기서 키를 직접 받고, Enter와 패드 A는 EventSystem의 UI 액션이 처리하며, Space는 여기서 고른 버튼의 클릭을 부른다.
        /// host, 선택지 구분 키, count와 showReturn을 사용하며 EventSystem의 선택, 커서와 선택지 바탕의 글로우를 바꾼다.
        /// </summary>
        private void UpdateChoiceCursor(IDialogueHost host, int count, bool showReturn)
        {
            EventSystem es = EventSystem.current;
            if (!Application.isPlaying || es == null) return;
            _cursorButtons.Clear();
            for (int i = 0; i < count && i < _optionButtons.Length; i++)
            {
                if (_optionButtons[i] == null) continue;
                _cursorButtons.Add(_optionButtons[i]);
            }
            if (showReturn && _returnButton != null)
                _cursorButtons.Add(_returnButton);
            if (_cursorButtons.Count == 0)
            {
                _cursorKey = null;
                SetChoiceGlow(null);
                return;
            }
            GameObject selected = es.currentSelectedGameObject;
            Button current = _cursorButtons.Find(b => b.gameObject == selected);
            // 다른 창이 입력을 막거나 만남 화면이 입력을 받지 않는 동안에는 선택을 비워 Space와 Enter가 선택지를 고르지 않게 한다.
            // 상담 기록 홀로그램 큰 창이 열려 있을 때도 막는다.
            if (!host.AcceptInput || ModalInput.Blocks(Modal.Encounter))
            {
                if (current != null) es.SetSelectedGameObject(null);
                SetChoiceGlow(null);
                return;
            }
            // 글이 찍히는 동안과 다 찍힌 그 프레임에는 선택을 비워 Space, Enter, 패드 A가 선택지를 고르지 않게 한다.
            // 찍히는 중의 Space는 글을 다 보여 주는 데만 쓴다. Enter와 패드 A는 GameFlow가 같은 일을 한다.
            string key = _view.ChoiceKey + ":" + _cursorButtons.Count;
            if (Typewriter.AnyTyping) _typingFrame = Time.frameCount;
            if (_typingFrame >= Time.frameCount - 1)
            {
                if (current != null) es.SetSelectedGameObject(null);
                Keyboard typingKb = Keyboard.current;
                if (typingKb != null && typingKb.spaceKey.wasPressedThisFrame && Typewriter.AnyTyping) Typewriter.SkipAll();
                // 이미 고르던 장면이면 선택은 비운 채로 위아래 키만 직접 받아 기억한 줄을 옮긴다. 선택이 비어 있어 고르기는 막힌다.
                if (key == _cursorKey && _choicesReady)
                {
                    MoveCursorIndex();
                    SetChoiceGlow(_cursorButtons[_cursorIndex]);
                }
                else SetChoiceGlow(null);
                return;
            }
            // 선택지가 모두 다 나타나기 전에도 선택을 비운다. 판 안 선택지는 글이 다 찍힌 뒤에 나타나므로 찍히는 중의 Space는 위에서 먼저 받는다.
            if (!_choicesReady)
            {
                if (current != null) es.SetSelectedGameObject(null);
                SetChoiceGlow(null);
                return;
            }
            bool newScene = key != _cursorKey;
            if (newScene)
            {
                // 새 장면은 첫 줄부터 고른다.
                LinkCursorNavigation();
                _cursorIndex = 0;
                _cursorKey = key;
            }
            // 마우스로 가리켜 선택이 옮겨졌으면 그 줄을 따르고, 선택이 비어 있으면 기억한 줄을 쓴다.
            else if (current != null) _cursorIndex = _cursorButtons.IndexOf(current);
            _cursorIndex = Mathf.Clamp(_cursorIndex, 0, _cursorButtons.Count - 1);
            // 위아래 옮기기는 EventSystem의 Navigate 대신 여기서 키를 직접 받아, 다른 장치 입력이 옮기기 값을 덮어쓰지 않게 한다.
            // 선택이 비었다가 돌아오는 프레임에도 키를 받아, 빠르게 오갈 때 누름이 묻히지 않게 한다.
            int step = newScene ? 0 : ReadCursorStep();
            if (step != 0 && _cursorButtons.Count > 1)
                _cursorIndex = (_cursorIndex + step + _cursorButtons.Count) % _cursorButtons.Count;
            Button target = _cursorButtons[_cursorIndex];
            if (selected != target.gameObject) es.SetSelectedGameObject(target.gameObject);
            // 키나 마우스로 고른 선택지가 바뀌면 커서 소리를 낸다. 장면이 바뀌어 첫 줄로 돌아갈 때는 내지 않는다.
            if (!newScene && target != _cursorSelected) GameSound.Play(SoundCue.CursorMove);
            current = target;
            _cursorSelected = current;
            _cursorIndex = _cursorButtons.IndexOf(current);
            SetChoiceGlow(current);
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame && _view.SpaceChooses)
                current.onClick.Invoke();
        }

        /// <summary>
        /// 이번 프레임에 눌린 위아래 키를 읽는다. W/S, 방향키, 패드 십자키와 왼쪽 스틱을 본다.
        /// Keyboard.current, Gamepad.current를 사용하며, 위는 -1, 아래는 1, 없으면 0을 반환한다.
        /// </summary>
        private static int ReadCursorStep()
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool up = (kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame))
                      || (pad != null && (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame));
            bool down = (kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame))
                        || (pad != null && (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame));
            if (up == down) return 0;
            return up ? -1 : 1;
        }

        /// <summary>
        /// EventSystem 선택이 비어 있는 동안 위아래 키로 기억한 줄을 옮긴다. 끝에서는 반대쪽 끝으로 돈다.
        /// ReadCursorStep, _cursorButtons를 사용하며, _cursorIndex와 _cursorSelected를 바꾸고 옮기면 커서 소리를 낸다.
        /// </summary>
        private void MoveCursorIndex()
        {
            int step = ReadCursorStep();
            int n = _cursorButtons.Count;
            _cursorIndex = Mathf.Clamp(_cursorIndex, 0, n - 1);
            if (step == 0 || n < 2) return;
            _cursorIndex = (_cursorIndex + step + n) % n;
            _cursorSelected = _cursorButtons[_cursorIndex];
            GameSound.Play(SoundCue.CursorMove);
        }

        /// <summary>
        /// 보이는 선택지 버튼의 EventSystem 내비게이션을 끈다. 위아래 옮기기는 UpdateChoiceCursor가 직접 받으므로 두 번 옮겨지지 않게 한다.
        /// _cursorButtons를 사용하며, 각 버튼의 navigation을 바꾼다.
        /// </summary>
        private void LinkCursorNavigation()
        {
            Navigation none = new Navigation { mode = Navigation.Mode.None };
            foreach (Button button in _cursorButtons) button.navigation = none;
        }

        /// <summary>
        /// 선택지 버튼에 쓸 글을 만든다. 번호를 붙이면 언어별 글(ui.choice)이 번호와 글을 잇는 순서를 정한다.
        /// n(화면 번호), text, _showChoiceNumbers를 사용하며, 라벨에 쓸 글을 반환한다.
        /// </summary>
        private string ChoiceText(int n, string text)
        {
            return _showChoiceNumbers ? (_choiceFormat.IsEmpty ? "" : _choiceFormat.GetLocalizedString(n, text)) : text;
        }

        /// <summary>
        /// 이전 선택지의 머티리얼을 복구하고 고른 선택지의 바탕에 글로우를 적용한다.
        /// selected와 _selectedChoiceGlow를 사용하며, 강조하는 그래픽과 그 머티리얼을 바꾼다.
        /// </summary>
        private void SetChoiceGlow(Button selected)
        {
            Graphic next = selected != null && _selectedChoiceGlow != null ? selected.targetGraphic : null;
            if (next == _glowingChoice) return;

            if (_glowingChoice != null) _glowingChoice.material = _choiceBaseMaterial;
            _glowingChoice = next;
            _choiceBaseMaterial = null;
            if (next == null) return;

            _choiceBaseMaterial = next.material;
            next.material = _selectedChoiceGlow;
        }

        // 부담감을 없애며 마음 읽기 중 휴식 신호 안내 줄을 만들던 처리를 지움

        /// <summary>
        /// 선택지 글 끝에 그 답이 쓰는 구슬 아이콘을 놓는다. 구슬이 없는 답이면 아이콘을 숨긴다.
        /// host, orb, label, flag(답이 쓰는 구슬, 없으면 null)와 _optionOrbGap을 사용하며, 아이콘의 표시, 무늬, 색, 자리를 바꾼다.
        /// </summary>
        private void PlaceOptionOrb(IDialogueHost host, KeyGraphic orb, Text label, string flag)
        {
            bool show = !string.IsNullOrEmpty(flag);
            if (orb.gameObject.activeSelf != show) orb.gameObject.SetActive(show);
            if (!show) return;
            host.PaintOrb(orb, flag);
            // 글이 칸보다 길면 칸 오른쪽 끝을 넘지 않게 한다.
            float width = Mathf.Min(label.preferredWidth, label.rectTransform.rect.width);
            Vector2 pos = new Vector2(width + _optionOrbGap + orb.rectTransform.rect.width * 0.5f, orb.rectTransform.anchoredPosition.y);
            if (orb.rectTransform.anchoredPosition != pos) orb.rectTransform.anchoredPosition = pos;
        }

        // 신뢰를 없애며 신뢰도 막대의 핸들, 채움, 색을 맞추던 처리를 지움

        /// <summary>
        /// 선택지가 버튼보다 많으면(예: 선택지 3개 + 뒤로가기) Play 중에 마지막 버튼을 복제해 늘린다.
        /// 복제한 버튼은 씬에 저장되지 않는다. count를 사용하며, _optionButtons와 _optionLabels를 늘린다.
        /// </summary>
        private void EnsureButtons(int count)
        {
            if (!Application.isPlaying || count <= _optionButtons.Length || _optionButtons.Length == 0) return;
            Button last = _optionButtons[_optionButtons.Length - 1];
            if (last == null) return;
            if (_glowingChoice != null && _glowingChoice == last.targetGraphic) SetChoiceGlow(null);
            if (_bandMax < 0f) RememberBand();
            var buttons = new List<Button>(_optionButtons);
            var labels = new List<Text>(_optionLabels);
            // 복제한 버튼의 구슬 아이콘도 함께 늘림
            var orbs = new List<KeyGraphic>(_optionOrbs);
            while (buttons.Count < count)
            {
                int idx = buttons.Count;
                Button b = Instantiate(last, last.transform.parent);
                b.name = $"선택지 {idx + 1}";
                // 복제하면 원래 버튼의 클릭 연결(ChooseOption2)까지 따라오므로 새로 건다.
                b.onClick = new Button.ButtonClickedEvent();
                b.onClick.AddListener(() => { if (Host != null && Host.AcceptInput && !DialogueHide.SubmitIsHide) Host.ChooseOption(idx); });
                buttons.Add(b);
                labels.Add(b.GetComponentInChildren<Text>(true));
                orbs.Add(b.GetComponentInChildren<KeyGraphic>(true));
            }
            _optionButtons = buttons.ToArray();
            _optionLabels = labels.ToArray();
            _optionOrbs = orbs.ToArray();
        }

        // 원래 버튼들이 차지하던 세로 범위 (anchor y). 보이는 버튼 수에 맞춰 이 안을 나눠 쓴다.
        [System.NonSerialized] private float _bandMin = -1f, _bandMax = -1f, _bandGap;
        [System.NonSerialized] private int _laidOut = -1;
        // 공통 선택지 버튼의 씬 저장 자리 기억
        [System.NonSerialized] private bool _returnAnchorSaved;
        [System.NonSerialized] private Vector2 _returnAnchorMin;
        [System.NonSerialized] private Vector2 _returnAnchorMax;

        /// <summary>
        /// 원래 버튼들이 차지하던 세로 범위와 간격을 기억한다.
        /// _optionButtons를 사용하며, _bandMin/_bandMax/_bandGap을 쓴다.
        /// </summary>
        private void RememberBand()
        {
            _bandMin = 1f; _bandMax = 0f;
            float h = 0f;
            int n = 0;
            foreach (Button b in _optionButtons)
            {
                if (b == null) continue;
                var rt = (RectTransform)b.transform;
                _bandMin = Mathf.Min(_bandMin, rt.anchorMin.y);
                _bandMax = Mathf.Max(_bandMax, rt.anchorMax.y);
                h += rt.anchorMax.y - rt.anchorMin.y;
                n++;
            }
            _bandGap = n > 1 ? Mathf.Max(0f, (_bandMax - _bandMin - h) / (n - 1)) : 0f;
        }

        /// <summary>
        /// Play 중에 공통 선택지 버튼을 보이는 선택지 바로 다음 칸에 놓는다. 다음 칸이 없으면 씬에 저장된 자리로 돌아간다.
        /// 보이는 선택지 수 count를 사용하며, _returnButton의 anchor를 바꾼다.
        /// </summary>
        private void PlaceReturnButton(int count)
        {
            if (!Application.isPlaying) return;
            var rt = (RectTransform)_returnButton.transform;
            if (!_returnAnchorSaved)
            {
                _returnAnchorSaved = true;
                _returnAnchorMin = rt.anchorMin;
                _returnAnchorMax = rt.anchorMax;
            }
            // 선택지를 다시 배치한 뒤에는 다음 버튼 자리가 예전 배치라 겹치므로 씬 저장 자리를 씀
            bool hasSlot = _laidOut < 0 && count < _optionButtons.Length;
            RectTransform slot = hasSlot ? (RectTransform)_optionButtons[count].transform : null;
            rt.anchorMin = hasSlot ? slot.anchorMin : _returnAnchorMin;
            rt.anchorMax = hasSlot ? slot.anchorMax : _returnAnchorMax;
        }

        /// <summary>
        /// Play 중에 버튼이 원래보다 많아졌을 때만, 보이는 버튼 수에 맞춰 세로로 고르게 다시 놓는다.
        /// count를 사용하며, 버튼들의 anchor를 바꾼다.
        /// </summary>
        private void LayoutButtons(int count)
        {
            if (!Application.isPlaying || _bandMax < 0f || count == _laidOut || count <= 0) return;
            _laidOut = count;
            float slot = (_bandMax - _bandMin - _bandGap * (count - 1)) / count;
            for (int i = 0; i < count && i < _optionButtons.Length; i++)
            {
                if (_optionButtons[i] == null) continue;
                var rt = (RectTransform)_optionButtons[i].transform;
                float top = _bandMax - i * (slot + _bandGap);
                rt.anchorMin = new Vector2(rt.anchorMin.x, top - slot);
                rt.anchorMax = new Vector2(rt.anchorMax.x, top);
            }
        }

        /// <summary>
        /// 빈 줄이 아닌 각 문단 앞에 표시를 붙인다.
        /// text, prefix를 사용하며, 표시가 붙은 글을 반환한다.
        /// </summary>
        private static string Prefixed(string text, string prefix)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (string.IsNullOrEmpty(prefix)) return text;
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                bool startsParagraph = i == 0 || lines[i - 1].Trim().Length == 0;
                if (lines[i].Trim().Length > 0 && startsParagraph) lines[i] = prefix + lines[i];
                else if (lines[i].Trim().Length > 0) lines[i] = new string(' ', prefix.Length) + lines[i];
            }
            return string.Join("\n", lines);
        }

        /// <summary>
        /// 대화 칸 글을 말과 독백에 맞는 모양으로 바꾼다. 말이면 각 줄의 큰따옴표를 떼고, 독백이면 _thoughtColor로 칠하며 italic이면 기울인다.
        /// text, thought(독백인지), italic(독백을 기울일지)을 사용하며, 바꾼 글을 반환한다.
        /// </summary>
        private string MarkSpeech(string text, bool thought, bool italic)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (!thought) return Unquote(text);
            string colored = $"<color=#{ColorUtility.ToHtmlStringRGBA(_thoughtColor)}>{text}</color>";
            return italic ? $"<i>{colored}</i>" : colored;
        }

        /// <summary>
        /// 여러 줄 글에서 상대의 말을 감싼 큰따옴표를 뗀다. 대화 칸, 대화 기록 창, 필드 글 상자가 상대의 말을 같은 모양으로 보이게 쓴다.
        /// 따옴표 한 쌍이 여러 줄에 걸치면 연 줄의 여는 따옴표와 닫는 줄의 닫는 따옴표를 뗀다.
        /// “로 연 말은 ”로만 닫혀, 그 안에 "로 감싼 인용은 그대로 남는다.
        /// text를 사용하며, 따옴표를 뗀 글을 반환한다. 따옴표 밖의 줄은 그대로 둔다.
        /// </summary>
        public static string Unquote(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string[] lines = text.Split('\n');
            char opener = '\0';
            for (int i = 0; i < lines.Length; i++)
            {
                string s = lines[i].Trim();
                if (opener == '\0' && s.Length > 0 && (s[0] == '"' || s[0] == '“'))
                {
                    opener = s[0];
                    s = s.Substring(1);
                }
                if (opener == '\0') continue;
                char last = s.Length > 0 ? s[s.Length - 1] : '\0';
                if (last == '”' || (opener == '"' && last == '"'))
                {
                    s = s.Substring(0, s.Length - 1);
                    opener = '\0';
                }
                lines[i] = s;
            }
            return string.Join("\n", lines);
        }

        /// <summary>
        /// 이름 칸을 켜거나 끄고, 켜면 지금 손님의 이름을 쓴다.
        /// show와 speaker(원래 이름, 자기소개 전이면 ???)를 사용하며, _nameBox의 활성 상태와 _nameLabel의 글을 바꾼다.
        /// </summary>
        private void UpdateNameBox(bool show, string speaker)
        {
            if (_nameBox.activeSelf != show) _nameBox.SetActive(show);
            if (!show) return;
            string name = speaker;
            if (_nameLabel.text != name) _nameLabel.text = name;
        }

        /// <summary>
        /// Text에 글을 쓴다. Typewriter가 있으면 한 글자씩 찍는다.
        /// t, s를 사용하며, Text의 글을 바꾼다.
        /// </summary>
        private static void Set(Text t, string s) => Typewriter.SetText(t, s ?? "");
    }
}
