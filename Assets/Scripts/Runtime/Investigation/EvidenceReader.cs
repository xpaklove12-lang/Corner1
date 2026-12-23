using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>퍼즐에서 수신한 기억과 조합 결과를 컴퓨터에 보관하고 수사 기록 창에 표시한다.</summary>
    public sealed class EvidenceReader : MonoBehaviour
    {
        private enum View { Closed, Fragment }

        [Header("기억 조각")]
        [SerializeField] private TextAsset _definitions;
        [SerializeField] private PupilVoice _voice;
        [SerializeField] private FragmentFusion _fusion;
        [SerializeField] private ClueBrowser _browser;

        [Header("판독 결과 창")]
        [SerializeField] private CaseDesktop _desktop;
        [SerializeField] private PhotoInvestigation _search;
        [SerializeField] private GameObject _empty;
        [SerializeField] private GameObject _details;
        [SerializeField] private TMP_Text _caption;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private TMP_Text _action;
        [SerializeField] private TMP_Text _status;
        private View _view;
        private int _stage;
        private int _step;
        private int _changedFrame;

        internal bool Dispatched => _fusion.Made.Count > 0;
        internal bool Browsing => _browser.IsOpen;
        internal bool Reading => _view != View.Closed;
        internal string DisplayFlag => _browser.SelectedFlag;
        internal int FileCount => _voice.Collected.Count + _fusion.Made.Count;

        void Awake()
        {
            Flags.LoadDefinitions(_definitions);
        }

        void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null) return;
            if (_desktop.AtDesk)
            {
                if (keys.tabKey.wasPressedThisFrame || (Reading && (keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame)))
                    OpenResult();
                return;
            }
            if (!_desktop.ViewingPhotos) return;
            if (keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame) _browser.NextFile(-1);
            if (keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame) _browser.NextFile(1);
            if (keys.spaceKey.wasPressedThisFrame) Confirm();
        }

        /// <summary>책상이나 판독기에서 현재 수신 자료를 바탕 화면의 사진 창으로 연다.</summary>
        internal void OpenResult() => _desktop.OpenPhotos();

        /// <summary>수신 상태와 보관한 단서를 읽어 사진 창의 파일 탭, 상태 표시줄과 진행 단추를 복원한다.</summary>
        internal void ShowFiles()
        {
            _browser.SetOpen(true);
            if (_view == View.Fragment) _browser.SelectFile(_stage);
            _empty.SetActive(FileCount == 0);
            _details.SetActive(FileCount > 0);
            _changedFrame = Time.frameCount;
            _title.text = Strings.Get("case.photos") + "  -  03-1111";
            _caption.text = Strings.Get(Reading ? "case.recover" : "case.archive");
            if (FileCount == 0) _body.text = "";
            _search.Refresh();
        }

        /// <summary>현재 기록의 확인 단계에 따라 계속, 조합 또는 닫기 단추를 복원한다.</summary>
        internal void RestoreAction()
        {
            ShowAction(_view == View.Fragment ? "case.save" : "case.closeResult");
        }

        /// <summary>key에 해당하는 문구를 사진 창의 진행 단추에 표시한다.</summary>
        internal void ShowAction(string key) => _action.text = Strings.Get(key);

        /// <summary>사진 창이 닫히면 단서 선택을 해제하고 다음 판 대기 상태는 보존한다.</summary>
        internal void HideFiles() => _browser.SetOpen(false);

        /// <summary>수집 순서 index로 조각이나 결론 파일의 식별자를 반환한다.</summary>
        internal string FileAt(int index) => index < _voice.Collected.Count
            ? _voice.Collected[index] : _fusion.Made[index - _voice.Collected.Count];

        /// <summary>퍼즐이 풀린 순간 판 번호 stage에 해당하는 자료를 컴퓨터 기록과 전송 목록에 등록한다.</summary>
        internal void Receive(int stage) => _voice.CollectStage(stage);

        /// <summary>수신한 판 번호 stage의 자료를 찾아 컴퓨터에 판독 결과를 표시한다.</summary>
        internal void Begin(int stage)
        {
            _stage = stage;
            _step = _fusion.StepEndingAt(stage);
            _view = View.Fragment;
            _status.text = Strings.Get("case.recover");
            // 판독 결과가 컴퓨터에 도착하는 순간의 소리를 낸다.
            GameSound.Play(SoundCue.EvidenceArrive);
            OpenResult();
        }

        /// <summary>지도에서 누른 촬영점의 판 번호 stage에 해당하는 기록을 표시한다.</summary>
        internal void SelectGroup(int stage) => _browser.SelectFile(stage);

        /// <summary>강연수와 대화를 마치고 파견 버튼을 누르면 조합 결과를 출동 기록으로 추가한다.</summary>
        internal void LogDispatch() => _fusion.MarkMade(_step);

        /// <summary>사진 세 장의 판독이 끝나면 다음 판을 연다. 마지막에는 중첩 구역을 확정하고 수사팀에 전달한다.</summary>
        public void Confirm()
        {
            if (!_desktop.ViewingPhotos || _changedFrame == Time.frameCount) return;
            _changedFrame = Time.frameCount;
            if (!_search.CanContinue()) return;
            bool dispatch = Reading && _step >= 0 && !Dispatched;
            _view = View.Closed;
            // 범행지를 넘기면 판독과 대조 동안 깔리던 음악을 줄여 끈다.
            if (dispatch) InvestigationAmbience.EndMusic();
            if (dispatch) _desktop.Dispatch(_search.District);
            else _desktop.Close();
        }
    }
}
