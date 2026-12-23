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
        private const int ATTACHMENT = 11;

        [Header("장비")]
        [SerializeField] private CaseDesktop _desktop;
        [SerializeField] private CanvasGroup _controls;
        [SerializeField] private GameObject _display;
        [SerializeField] private GameObject _preview;
        [SerializeField] private GameObject _previewTask;
        [SerializeField] private TMP_Text _previewMessage;

        [Header("인계 대화")]
        [SerializeField] private CaseMessageFeed _feed;
        [SerializeField] private TMP_Text _lastReply;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private TMP_Text _draft;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _advance;
        [SerializeField] private TMP_Text _action;
        [SerializeField] private TMP_Text _state;
        private int _sent;
        private int _page;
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
        [SerializeField, Min(.1f)] private float _receiveSeconds = 1.2f;
        private float _elapsed;

        private bool Receiving => _sent == ATTACHMENT && !_typing && _elapsed < _receiveSeconds;
        internal bool ProfileReceived => _sent == ATTACHMENT && _arrived.Length > 0;
        internal bool Pending => !_display.activeSelf;

        /// <summary>첫 접속 전 책상 화면과 인계 창에 같은 연락 문구와 수신 파일명을 준비한다.</summary>
        internal void Prepare()
        {
            _filename.text = Strings.Get(CONTACT + ".file");
            _profileName.text = Strings.Get("case.profile");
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
            _feed.Enqueue(Strings.Get(CONTACT + ".line" + _sent), line =>
            {
                _arrived += (_arrived.Length == 0 ? "" : "\n") + line;
                ShowPage();
            }, () =>
            {
                _typing = false;
                ShowPage();
            });
        }

        /// <summary>전송 중인 수정체의 수신 시간을 누적하고 최소화 상태에서도 완료된 파일을 열 수 있게 한다.</summary>
        internal void TickTransfer()
        {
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

        /// <summary>인계를 끝내고 통신 창을 처음 열 때 강연수의 메시지와 실제로 보낸 고정 답장을 시간순으로 반환한다.</summary>
        internal static IEnumerable<string> CompletedMessages()
        {
            string sender = Strings.Get(CONTACT) + " > ";
            for (int page = 0; page <= ATTACHMENT; page++)
            {
                foreach (string line in Strings.Get(CONTACT + ".line" + page).Split('\n'))
                    yield return sender + line;
                if (page < ATTACHMENT)
                    yield return Strings.Get("case.me") + " " + Strings.Get(CONTACT + ".reply" + page);
            }
            yield return Strings.Get("case.saved") + "   " + Strings.Get("case.profile");
            yield return Strings.Get("case.saved") + "   " + Strings.Get(CONTACT + ".file");
        }

        /// <summary>현재 대화 쪽과 전송 완료 위치를 비교해 지난 답장, 수신 내용, 파일 및 실행 단추를 갱신한다.</summary>
        private void ShowPage()
        {
            bool history = _page < _sent;
            bool waiting = !history && _typing;
            bool file = _page == ATTACHMENT && !waiting;
            _lastReply.text = _page == 0 ? Strings.Get("case.brief.connect") :
                Strings.Get("case.me") + "  " + Strings.Get("case.brief.reply" + (_page - 1));
            _message.text = history ? Strings.Get(CONTACT + ".line" + _page) : _arrived;
            _previewMessage.text = _arrived.Length == 0 ? Strings.Get(_started ? "case.typing" : "case.invite") : _arrived;
            _draft.text = waiting ? "" : file ? Strings.Get("case.brief.target") : Strings.Get(CONTACT + ".reply" + _page);
            _action.text = Strings.Get(history ? "case.brief.next" : !file ? "case.brief.send" :
                Receiving ? "case.receiving" : "case.view");
            _state.text = Strings.Get(history ? "case.brief.history" : waiting ? "case.typing" : !file ? "case.brief.enter" :
                Receiving ? "case.receiving" : "case.brief.open");
            _profile.gameObject.SetActive(!history && ProfileReceived);
            _openLens.interactable = file && !Receiving;
            _file.SetActive(file);
            _previous.interactable = _page > 0;
            _advance.interactable = history || (!waiting && !Receiving);
        }

        /// <summary>신임 수사관이 이미 답한 이전 대화로 이동하고 전송 위치는 그대로 둔다.</summary>
        public void Previous()
        {
            if (_page == 0 || !isActiveAndEnabled) return;
            _page--;
            ShowPage();
        }

        /// <summary>입력 한 번에 지난 대화를 한 쪽 넘기거나 답장을 전송한다. 받은 파일을 열면 렌즈와 장비 조작을 켠다.</summary>
        public void Advance()
        {
            if (!isActiveAndEnabled || !_advance.interactable || Time.frameCount == _handledFrame) return;
            _handledFrame = Time.frameCount;
            if (_page == ATTACHMENT)
            {
                _preview.SetActive(false);
                _previewTask.SetActive(false);
                _display.SetActive(true);
                _controls.blocksRaycasts = true;
                _desktop.Open(-1);
                return;
            }
            _page++;
            if (_page <= _sent) ShowPage();
            else
            {
                _sent = _page;
                // 답장을 보내는 소리를 낸다.
                GameSound.Play(SoundCue.ChatSend);
                ReceivePage();
            }
        }
    }
}
