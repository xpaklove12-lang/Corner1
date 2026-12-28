using System.Collections.Generic;

using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>강연수와의 시설 확인과 출동 지시, 시신 발견이나 헛걸음 보고를 내부망에서 진행한다.</summary>
    public sealed class DispatchReport : MonoBehaviour, ICanvasRaycastFilter
    {
        private enum Step { Check, Deploy, Depart, Search, Found, Empty }

        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textChatReceiving;
        [SerializeField] private LocalizedString _textChatWaiting;
        [SerializeField] private LocalizedString _textOperationReport;
        [SerializeField] private LocalizedString _textOperationCheck;
        [SerializeField] private LocalizedString _textOperationAgree;
        [SerializeField] private LocalizedString _textOperationSend;
        [SerializeField] private LocalizedString _textOperationStandby;
        [SerializeField] private LocalizedString _textOperationOrder;
        [SerializeField] private LocalizedString _textOperationDeploy;
        [SerializeField] private LocalizedString _textOperationReconsider;
        [SerializeField] private LocalizedString _textOperationAwait;
        [SerializeField] private LocalizedString _textOperationDeparted;
        [SerializeField] private LocalizedString _textOperationFound;
        [SerializeField] private LocalizedString _textOperationAutopsy;
        [SerializeField] private LocalizedString _textOperationEmpty;
        [SerializeField] private LocalizedString _textOperationRetry;
        [SerializeField] private LocalizedString _textOperationPhotos;
        [SerializeField] private LocalizedString _textOperationRemoved;

        [Header("대화와 출동")]
        [SerializeField] private CaseMessenger _messenger;
        [SerializeField] private CaseChatLog _log;
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private TMP_Text _reply;
        [SerializeField] private TMP_Text _action;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Button _button;
        [Tooltip("출동을 지시하기 전에 지도로 돌아가는 단추")]
        [SerializeField] private Button _reconsider;
        [SerializeField, Min(.1f)] private float _inputDelay = .15f;

        [Header("출동 결과")]
        [Tooltip("출동을 요청한 뒤 현장 장면으로 넘어가기 전에 보고 대기 안내를 보여 주는 시간(초)")]
        [SerializeField, Min(0f)] private float _departSeconds = 1.6f;
        // 출동을 기다리는 동안 방의 소리를 줄이는 정도
        [Tooltip("출동을 요청한 뒤 위의 시간에 걸쳐 방에 깔린 소리를 줄여 두는 배율. 1이면 그대로 둔다")]
        [SerializeField, Range(0f, 1f)] private float _departSoundLevel = .2f;
        [SerializeField] private FoundCutscene _foundScene;
        [SerializeField] private FoundCutscene _emptyScene;
        [Tooltip("출동 기회가 다 떨어졌을 때 강연수의 마지막 말 뒤에 나오는 장면")]
        [SerializeField] private RemovalCutscene _removalScene;
        [SerializeField] private GameOverWindow _gameOver;
        private string _district;
        private LocalizedString _facility;
        private LocalizedString _replyKey;
        private LocalizedString _actionKey;
        private Step _step;
        private bool _found;
        // 마지막으로 출동을 지시한 사건의 번호
        private string _caseNumber;
        // 위치를 다시 정하기로 하고 아직 다시 보고하지 않은 사건들.
        private readonly HashSet<CaseDay> _reconsidered = new HashSet<CaseDay>();
        private float _next;
        // 현장 장면으로 넘어가기까지 남은 시간
        private float _departLeft;
        private int _handledFrame = -1;

        void OnEnable()
        {
            Loc.LanguageChanged += RefreshLanguage;
            RefreshLanguage();
        }

        void OnDisable() => Loc.LanguageChanged -= RefreshLanguage;

        /// <summary>저장한 답장과 동작 키로 출동 단계의 안내를 다시 표시하고 입력 대기 시간은 유지한다.</summary>
        private void RefreshLanguage()
        {
            _reply.text = _replyKey == null ? "" : Line(_replyKey);
            _action.text = _replyKey == null ? _textChatReceiving.GetLocalizedString() : Line(_actionKey);
            _status.text = _replyKey == null ? _textChatWaiting.GetLocalizedString() : Line(_reader.Day.BeforeDispatch);
        }

        void Update()
        {
            if (OptionsWindow.BlocksInput) return;
            if (_step == Step.Search)
            {
                if (!_foundScene.IsPlaying && !_emptyScene.IsPlaying) Conclude();
                return;
            }
            if (_step == Step.Depart)
            {
                _departLeft -= Time.unscaledDeltaTime;
                if (_departLeft <= 0f) Search();
                return;
            }
            if (_handledFrame == Time.frameCount) return;
            // 대화 중에도 다른 창을 볼 수 있으므로 내부망 창이 맨 앞일 때만 Enter를 받는다.
            bool enter = _messenger.InFront && GameInputManager.TryConsumeConfirm();
            if (enter && _messenger.RevealIncoming())
            {
                _handledFrame = Time.frameCount;
                return;
            }
            if (Time.unscaledTime < _next) return;
            _button.interactable = true;
            _reconsider.interactable = true;
            if (enter) Advance();
        }

        /// <summary>화면 좌표 point와 카메라 camera로 대화 스크롤을 제외한 영역만 보고 창이 입력을 막도록 판정한다.</summary>
        public bool IsRaycastLocationValid(Vector2 point, Camera camera) => !_log.Contains(point, camera);

        /// <summary>지도에서 확정한 district의 시설을 보고하고 강연수의 확인 메시지를 표시한다. 위치를 다시 정하고 온 보고면 근거를 묻지 않고 출동 여부부터 묻는다.</summary>
        internal void Begin(string district)
        {
            _district = district;
            _facility = _reader.MapCase.Identity.FacilityAt(district);
            _step = Step.Check;
            gameObject.SetActive(true);
            _reader.KeepReportTime();
            _messenger.AppendReply(_textOperationReport, _facility, ClockCue.REPORT, _reader.MapPhotoCount);
            if (_reconsidered.Remove(_reader.MapCase)) AskDeploy();
            else Analyst(_textOperationCheck, ClockCue.CHECK, () => Prompt(Step.Check, _textOperationAgree, _textOperationSend));
        }

        /// <summary>강연수가 현재 시설로 출동시킬지 묻고, 메시지가 끝나면 출동 지시를 고를 수 있게 한다.</summary>
        private void AskDeploy() => Analyst(_textOperationStandby, ClockCue.STANDBY, () => Prompt(Step.Deploy, _textOperationOrder, _textOperationDeploy));

        /// <summary>출동을 지시하기 전에 번복하는 답장을 남기고, 고른 후보가 보이는 지도로 돌아간다. 출동 횟수는 줄지 않는다.</summary>
        public void Reconsider()
        {
            if (_handledFrame == Time.frameCount || (_step != Step.Check && _step != Step.Deploy) || Time.unscaledTime < _next) return;
            _handledFrame = Time.frameCount;
            _reconsidered.Add(_reader.MapCase);
            _messenger.AppendReply(_textOperationReconsider, _facility, ClockCue.RECONSIDER);
            // 답장을 보내는 소리를 낸다.
            GameSound.Play(SoundCue.ChatSend);
            _messenger.EndReport();
            _reader.Resume();
        }

        /// <summary>선택한 시설명을 대사 key의 빈칸에 넣은 내부망 문구를 반환한다.</summary>
        private string Line(LocalizedString key)
        {
            CaseDay day = _reader.Day;
            var time = _reader.ClockOf(day);
            if (key == _replyKey)
            {
                if (_step == Step.Deploy && day.StageTime(CaseStage.Dispatch) > time) time = day.StageTime(CaseStage.Dispatch);
                else time = day.ClockAt(ReplyCue, time);
            }
            return string.Format(day.Text(key, time), _facility.GetLocalizedString());
        }

        private string ReplyCue => _step switch
        {
            Step.Check => ClockCue.AGREE,
            Step.Found => ClockCue.AUTOPSY,
            Step.Empty => ClockCue.RETRY,
            _ => null
        };

        /// <summary>시각 지점 cue의 대사 key를 수신하는 동안 응답을 잠그고 마지막 메시지 뒤에 complete로 다음 지시를 연다.</summary>
        private void Analyst(LocalizedString key, string cue, System.Action complete)
        {
            _button.interactable = false;
            _reconsider.gameObject.SetActive(false);
            _next = float.PositiveInfinity;
            _replyKey = null;
            RefreshLanguage();
            _messenger.ReceiveLines(key, complete, _facility, cue);
        }

        /// <summary>단계 step에 맞는 답장 reply와 버튼 action을 설정하고 연속 입력을 잠시 막는다.</summary>
        private void Prompt(Step step, LocalizedString reply, LocalizedString action)
        {
            _step = step;
            _replyKey = reply;
            _actionKey = action;
            RefreshLanguage();
            _next = Time.unscaledTime + _inputDelay;
            _button.interactable = false;
            _reconsider.interactable = false;
            _reconsider.gameObject.SetActive(step == Step.Check || step == Step.Deploy);
        }

        /// <summary>현재 답장을 보내고 다음 대화, 출동, 검안 정보 수신이나 사진 재검토로 진행한다.</summary>
        public void Advance()
        {
            if (_handledFrame == Time.frameCount || _step == Step.Search || _step == Step.Depart || Time.unscaledTime < _next) return;
            _handledFrame = Time.frameCount;
            _log.Latest();
            if (_step == Step.Deploy) _reader.AdvanceClock(_reader.Day, CaseStage.Dispatch);
            _messenger.AppendReply(_replyKey, _facility, ReplyCue);
            // 답장을 보내는 소리를 낸다.
            GameSound.Play(SoundCue.ChatSend);
            switch (_step)
            {
                case Step.Check:
                    AskDeploy();
                    break;
                case Step.Deploy:
                    Depart();
                    break;
                case Step.Found:
                    _messenger.EndReport();
                    _messenger.OfferAutopsy();
                    break;
                case Step.Empty:
                    ReturnToPhotos();
                    break;
            }
        }

        /// <summary>파견 요청 직후 추가 입력을 막고 방에 깔린 소리를 줄이며, 설정한 대기 시간 동안 내부망에 현장 보고 대기 안내를 표시한다.</summary>
        private void Depart()
        {
            _step = Step.Depart;
            _button.interactable = false;
            _reconsider.gameObject.SetActive(false);
            _departLeft = _departSeconds;
            // 현장으로 넘어가기 전에 방에 깔린 소리부터 서서히 줄인다.
            GameSound.HushLoops(_departSoundLevel, _departSeconds);
            _replyKey = _textOperationAwait;
            _actionKey = _textOperationDeparted;
            RefreshLanguage();
            _messenger.BringToFront();
        }

        /// <summary>고른 후보의 수색 결과를 정하고, 결과 보고가 보이게 내부망 창을 앞에 둔 뒤 고른 장소와 결과에 맞는 현장 장면을 재생한다.</summary>
        private void Search()
        {
            _reader.ApplyCue(_reader.Day, ClockCue.SEARCH);
            _caseNumber = _reader.Day.Number;
            _found = _reader.Search();
            if (_found) _district = _reader.Site;
            _messenger.BringToFront();
            (_found ? _foundScene : _emptyScene).Play(_district);
            _step = Step.Search;
        }

        /// <summary>현장 장면이 끝나면 수색 결과를 보고받는다. 남은 기회가 없으면 출동을 지시한 사건의 수사기록철을 빼앗기는 장면을 거쳐 게임오버 창을 연다.</summary>
        private void Conclude()
        {
            _step = _found ? Step.Found : Step.Empty;
            LocalizedString found = _reader.MapCase.FoundReport;
            if (_found) Analyst(found.IsEmpty ? _textOperationFound : found, ClockCue.FOUND, () => Prompt(Step.Found, _textOperationAutopsy, _textOperationSend));
            else if (_reader.AttemptsLeft > 0)
            {
                Analyst(_textOperationEmpty, ClockCue.EMPTY, () => Prompt(Step.Empty, _textOperationRetry, _textOperationPhotos));
                _reader.PrepareRetry(RetryFromMap);
            }
            else Analyst(_textOperationRemoved, ClockCue.REMOVED, () => Dismiss(_caseNumber, ReturnToPhotos));
        }

        /// <summary>사건 번호 number의 수사기록철을 빼앗기는 장면을 재생한 뒤 게임오버 창을 연다. 다시 하기를 누르면 retry를 실행한다.</summary>
        internal void Dismiss(string number, System.Action retry) => _removalScene.Play(number, () => _gameOver.Open(retry));

        /// <summary>새 후보를 고르면 남은 헛걸음 보고를 마저 표시하고 이전 시설에 대한 답장을 남긴 뒤 출동 대화를 닫는다.</summary>
        private void RetryFromMap()
        {
            _messenger.RevealIncoming();
            _messenger.AppendReply(_textOperationRetry, _facility, ClockCue.RETRY);
            GameSound.Play(SoundCue.ChatSend);
            _messenger.EndReport();
        }

        /// <summary>출동 대화를 닫고 사진과 지도 대조를 다시 연다. 수사에서 제외된 뒤이면 첫 보고부터 주고받은 글도 지운다.</summary>
        private void ReturnToPhotos()
        {
            _messenger.EndReport();
            if (_reader.Reopen()) _messenger.EraseReport();
        }
    }
}
