using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>강연수와의 범행지 확인, 출동 지시와 보도 직후의 대화를 내부망에서 진행한다.</summary>
    public sealed class DispatchReport : MonoBehaviour, ICanvasRaycastFilter
    {
        private enum Step { Check, Deploy, OnAir, FollowUp, Finish }

        [Header("대화와 출동")]
        [SerializeField] private CaseMessenger _messenger;
        [SerializeField] private CaseChatLog _log;
        [SerializeField] private CaseBulletins _news;
        [SerializeField] private TMP_Text _reply;
        [SerializeField] private TMP_Text _action;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Button _button;
        [SerializeField, Min(.1f)] private float _inputDelay = .15f;
        private string _district;
        private Step _step;
        private float _next;
        private int _handledFrame = -1;

        void Update()
        {
            if (_handledFrame == Time.frameCount) return;
            Keyboard keys = Keyboard.current;
            bool enter = keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame);
            if (enter && _messenger.RevealIncoming())
            {
                _handledFrame = Time.frameCount;
                return;
            }
            if (_step == Step.OnAir || Time.unscaledTime < _next) return;
            _button.interactable = true;
            if (enter) Advance();
        }

        /// <summary>화면 좌표 point와 카메라 camera로 대화 스크롤을 제외한 영역만 보고 창이 입력을 막도록 판정한다.</summary>
        public bool IsRaycastLocationValid(Vector2 point, Camera camera) => !_log.Contains(point, camera);

        /// <summary>지도에서 확정한 district를 보고하고 강연수의 출동 전 확인 메시지를 표시한다.</summary>
        internal void Begin(string district)
        {
            _district = district;
            gameObject.SetActive(true);
            _messenger.Append(CaseChatLog.Outgoing(Line("report")));
            Analyst(Line("check"), () => Prompt(Step.Check, "agree", "send"));
        }

        /// <summary>현재 구역을 대사 key의 빈칸에 넣은 내부망 문구를 반환한다.</summary>
        private string Line(string key) => string.Format(Strings.Get("case.operation." + key), _district);

        /// <summary>대사 text를 수신하는 동안 응답을 잠그고 마지막 메시지 뒤에 complete로 다음 지시를 연다.</summary>
        private void Analyst(string text, System.Action complete)
        {
            _button.interactable = false;
            _next = float.PositiveInfinity;
            _reply.text = "";
            _action.text = Strings.Get("case.chatReceiving");
            _status.text = Strings.Get("case.chatWaiting");
            _messenger.ReceiveLines(text, complete);
        }

        /// <summary>단계 step에 맞는 답장 reply와 버튼 action을 설정하고 연속 입력을 잠시 막는다.</summary>
        private void Prompt(Step step, string reply, string action)
        {
            _step = step;
            _reply.text = Line(reply);
            _action.text = Line(action);
            _status.text = Line(step == Step.FollowUp || step == Step.Finish ? "after" : "before");
            _next = Time.unscaledTime + _inputDelay;
            _button.interactable = false;
        }

        /// <summary>현재 답장을 보내고 다음 대화나 출동 보도로 진행한다. 파견은 한 번만 실행한다.</summary>
        public void Advance()
        {
            if (_handledFrame == Time.frameCount || _step == Step.OnAir || Time.unscaledTime < _next) return;
            _handledFrame = Time.frameCount;
            _log.Latest();
            _messenger.Append(CaseChatLog.Outgoing(_reply.text));
            switch (_step)
            {
                case Step.Check:
                    Analyst(Line("standby"), () => Prompt(Step.Deploy, "order", "deploy"));
                    break;
                case Step.Deploy:
                    _messenger.Dispatch(_district);
                    Analyst(Line("sent"), () =>
                    {
                        Prompt(Step.OnAir, "waiting", "sentLabel");
                        _news.Play();
                    });
                    break;
                case Step.FollowUp:
                    Analyst(Line("link"), () => Prompt(Step.Finish, "request", "send"));
                    break;
                case Step.Finish:
                    Analyst(Line("answer"), () => gameObject.SetActive(false));
                    break;
            }
        }

        /// <summary>마지막 기사가 끝난 뒤 강연수의 새 연락과 실종 사건에 대한 답장을 같은 대화창에 표시한다.</summary>
        internal void ReturnToChat()
        {
            Analyst(Line("missed") + "\n" + Line("missing"), () => Prompt(Step.FollowUp, "relation", "send"));
        }
    }
}
