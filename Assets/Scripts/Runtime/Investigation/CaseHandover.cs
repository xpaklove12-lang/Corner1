using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>강연수의 인계 대화와 수정체 파일 수신을 마친 뒤 옵토그래퍼의 첫 판독을 허용한다.</summary>
    public sealed class CaseHandover : MonoBehaviour
    {
        internal const string CONTACT = "case.brief";

        [Header("장비")]
        [SerializeField] private CaseDesktop _desktop;
        [SerializeField] private CanvasGroup _controls;
        [SerializeField] private GameObject _display;
        [SerializeField] private GameObject _preview;
        [SerializeField] private GameObject _previewTask;
        [SerializeField] private TMP_Text _previewMessage;

        [Header("인계 대화")]
        [SerializeField] private CaseMessageFeed _feed;
        [SerializeField] private CaseChatLog _log;
        [SerializeField] private TMP_Text _headline;
        [SerializeField] private TMP_Text _draft;
        [SerializeField] private Button _advance;
        [SerializeField] private TMP_Text _action;
        [SerializeField] private TMP_Text _state;
        private readonly List<string> _history = new List<string>();
        private int _sent;
        private int _handledFrame = -1;
        private string _arrived = "";
        private bool _started;
        private bool _typing;

        [Header("수정체 데이터")]
        [SerializeField] private Button _profile;
        [SerializeField] private TMP_Text _profileName;
        [SerializeField] private Button _openLens;
        [SerializeField] private GameObject _file;
        [SerializeField] private TMP_Text _filename;
        [SerializeField] private Image _progress;
        [SerializeField, Min(0f)] private float _attachmentHeight = 84f;
        [SerializeField, Min(.1f)] private float _receiveSeconds = 1.2f;
        private float _elapsed;

        private CaseDay Day => _desktop.Day;
        private bool Receiving => _sent == Day.Replies && !_typing && _elapsed < _receiveSeconds;
        internal bool ProfileReceived => _sent == Day.Replies && _arrived.Length > 0;
        internal bool Pending => !_display.activeSelf;

        /// <summary>첫 접속 전 책상 화면과 인계 창에 같은 연락 문구와 수신 파일명을 준비한다.</summary>
        internal void Prepare()
        {
            _filename.text = Day.Text(CONTACT + ".file");
            _profileName.text = Day.Text("case.profile");
            ShowPage();
        }

        /// <summary>최초로 인계 창이 열릴 때만 첫 연락을 예약하고 이후에는 대화 위치를 유지한다.</summary>
        internal void Connect()
        {
            if (_started) return;
            _started = true;
            ReceivePage();
        }

        /// <summary>현재 답장 번호에 해당하는 강연수의 대사를 예약하고 마지막 줄을 받으면 입력을 허용한다.</summary>
        private void ReceivePage()
        {
            _typing = true;
            _arrived = "";
            ShowPage();
            _feed.Enqueue(CONTACT, Day.Text(CONTACT + ".line" + _sent), (line, duration) =>
            {
                _arrived += (_arrived.Length == 0 ? "" : "\n") + line;
                _history.Add(CaseChatLog.Incoming(Strings.Get(CONTACT), line));
                ShowPage();
                _log.Show(_history, footer: ProfileReceived ? _attachmentHeight : 0f,
                    incoming: line.Length, duration: duration);
            }, () =>
            {
                _typing = false;
                ShowPage();
            });
        }

        /// <summary>인계 대화의 입력 표시를 움직이고 최소화 중에도 수정체 파일의 수신 시간을 누적한다.</summary>
        internal void TickTransfer()
        {
            if (_typing && isActiveAndEnabled) _feed.AnimateDots(_draft);
            if (!Receiving) return;
            _elapsed += Time.unscaledDeltaTime;
            _progress.fillAmount = _elapsed / _receiveSeconds;
            if (!Receiving) ShowPage();
        }

        /// <summary>열린 인계 창에서 키보드 keys의 답장 또는 이전 쪽 입력을 한 번 처리한다.</summary>
        internal void HandleInput(Keyboard keys)
        {
            if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) Advance();
            else if (keys.leftArrowKey.wasPressedThisFrame) Previous();
        }

        /// <summary>인계를 끝내고 통신 창을 처음 열 때 강연수의 메시지와 실제로 보낸 고정 답장을 그날의 사건 day에서 찾아 시간순으로 반환한다.</summary>
        internal static IEnumerable<string> CompletedMessages(CaseDay day)
        {
            string sender = Strings.Get(CONTACT);
            for (int page = 0; page <= day.Replies; page++)
            {
                foreach (string line in day.Text(CONTACT + ".line" + page).Split('\n'))
                    yield return CaseChatLog.Incoming(sender, line);
                if (page < day.Replies)
                    yield return CaseChatLog.Outgoing(day.Text(CONTACT + ".reply" + page));
            }
            yield return Strings.Get("case.saved") + "   " + day.Text("case.profile");
            yield return Strings.Get("case.saved") + "   " + day.Text(CONTACT + ".file");
        }

        /// <summary>보낸 답장 수와 수신 상태로 인계 진행 안내, 다음 답장과 첨부 파일을 갱신한다.</summary>
        private void ShowPage()
        {
            bool file = _sent == Day.Replies && !_typing;
            _headline.text = Strings.Get("case.chatProgress");
            _previewMessage.text = _arrived.Length == 0 ? Strings.Get(_started ? "case.typing" : "case.invite") : _arrived;
            _draft.maxVisibleCharacters = int.MaxValue;
            _draft.text = Day.Text(_typing ? "case.typing" : file ? "case.brief.target" : CONTACT + ".reply" + _sent);
            _action.text = Strings.Get(_typing ? "case.chatReceiving" : !file ? "case.brief.send" :
                Receiving ? "case.receiving" : "case.view");
            _state.text = Strings.Get(_typing ? "case.chatWaiting" : !file ? "case.brief.enter" :
                Receiving ? "case.receiving" : "case.brief.open");
            _profile.gameObject.SetActive(ProfileReceived);
            _openLens.interactable = file && !Receiving;
            _file.SetActive(file);
            _advance.interactable = !_typing && !Receiving;
        }

        /// <summary>인계 진행은 유지하고 현재 기록에서 한 화면 앞의 대화로 이동한다.</summary>
        public void Previous() => _log.Previous();

        /// <summary>수신 중에는 남은 대화만 표시하고 다음 입력에서 준비된 답장을 보내거나 받은 파일을 연다.</summary>
        public void Advance()
        {
            if (!isActiveAndEnabled || Time.frameCount == _handledFrame) return;
            _handledFrame = Time.frameCount;
            if (_typing)
            {
                _feed.Reveal(CONTACT, _log);
                return;
            }
            if (!_advance.interactable) return;
            if (_sent == Day.Replies)
            {
                _preview.SetActive(false);
                _previewTask.SetActive(false);
                _display.SetActive(true);
                _controls.blocksRaycasts = true;
                _desktop.Open(-1);
                return;
            }
            _history.Add(CaseChatLog.Outgoing(_draft.text));
            _log.Show(_history, true);
            _sent++;
            // 답장을 보내는 소리를 낸다.
            GameSound.Play(SoundCue.ChatSend);
            ReceivePage();
        }
    }
}
