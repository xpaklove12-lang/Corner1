using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>강연수와의 구역 확인과 출동 지시, 시신 발견이나 헛걸음 보고를 내부망에서 진행한다.</summary>
    public sealed class DispatchReport : MonoBehaviour
    {
        private enum Step { Check, Deploy, Search, Found, Empty }

        [Header("대화와 출동")]
        [SerializeField] private CaseMessenger _messenger;
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private TMP_Text _reply;
        [SerializeField] private TMP_Text _action;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Button _button;
        [SerializeField, Min(.1f)] private float _inputDelay = .55f;

        [Header("출동 결과")]
        [SerializeField] private FoundCutscene _foundScene;
        [SerializeField] private FoundCutscene _emptyScene;
        [SerializeField] private GameOverWindow _gameOver;
        private string _district;
        private Step _step;
        private bool _found;
        private float _next;

        void Update()
        {
            if (_step == Step.Search)
            {
                if (!_foundScene.IsPlaying && !_emptyScene.IsPlaying) Conclude();
                return;
            }
            if (Time.unscaledTime < _next) return;
            _button.interactable = true;
            Keyboard keys = Keyboard.current;
            if (keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame))
                Advance();
        }

        /// <summary>지도에서 확정한 district를 보고하고 강연수의 출동 전 확인 메시지를 표시한다.</summary>
        internal void Begin(string district)
        {
            _district = district;
            _step = Step.Check;
            gameObject.SetActive(true);
            _messenger.Append(Strings.Get("case.me") + " " + Line("report"));
            Analyst("check", () => Prompt(Step.Check, "agree", "send"));
        }

        /// <summary>현재 구역을 대사 key의 빈칸에 넣은 내부망 문구를 반환한다.</summary>
        private string Line(string key) => string.Format(Strings.Get("case.operation." + key), _district);

        /// <summary>대사 key를 수신하는 동안 응답을 잠그고 마지막 메시지 뒤에 complete로 다음 지시를 연다.</summary>
        private void Analyst(string key, System.Action complete)
        {
            _button.interactable = false;
            _next = float.PositiveInfinity;
            _reply.text = "";
            _action.text = Line("send");
            _status.text = Strings.Get("case.typing");
            _messenger.ReceiveLines(Line(key), complete);
        }

        /// <summary>단계 step에 맞는 답장 reply와 버튼 action을 설정하고 연속 입력을 잠시 막는다.</summary>
        private void Prompt(Step step, string reply, string action)
        {
            _step = step;
            _reply.text = Line(reply);
            _action.text = Line(action);
            _status.text = Line("before");
            _next = Time.unscaledTime + _inputDelay;
            _button.interactable = false;
        }

        /// <summary>현재 답장을 보내고 다음 대화, 출동, 검안서 수신이나 사진 재검토로 진행한다.</summary>
        public void Advance()
        {
            if (_step == Step.Search || Time.unscaledTime < _next) return;
            _messenger.Append(Strings.Get("case.me") + " " + _reply.text);
            switch (_step)
            {
                case Step.Check:
                    Analyst("standby", () => Prompt(Step.Deploy, "order", "deploy"));
                    break;
                case Step.Deploy:
                    _messenger.Dispatch(_district);
                    Analyst("sent", Search);
                    break;
                case Step.Found:
                    gameObject.SetActive(false);
                    _messenger.OfferAutopsy();
                    break;
                case Step.Empty:
                    ReturnToPhotos();
                    break;
            }
        }

        /// <summary>지정한 범위의 수색 결과를 정하고 결과에 맞는 현장 장면을 재생한다.</summary>
        private void Search()
        {
            _found = _reader.Search();
            if (_found) _district = _reader.Site;
            (_found ? _foundScene : _emptyScene).Play();
            _step = Step.Search;
        }

        /// <summary>현장 장면이 끝나면 수색 결과를 보고받는다. 남은 기회가 없으면 게임오버 창을 연다.</summary>
        private void Conclude()
        {
            _step = _found ? Step.Found : Step.Empty;
            if (_found) Analyst("found", () => Prompt(Step.Found, "autopsy", "send"));
            else if (_reader.AttemptsLeft > 0) Analyst("empty", () => Prompt(Step.Empty, "retry", "photos"));
            else Analyst("removed", () => _gameOver.Open(ReturnToPhotos));
        }

        /// <summary>출동 대화를 닫고 사진과 지도 대조를 다시 연다.</summary>
        private void ReturnToPhotos()
        {
            gameObject.SetActive(false);
            _reader.Reopen();
        }
    }
}
