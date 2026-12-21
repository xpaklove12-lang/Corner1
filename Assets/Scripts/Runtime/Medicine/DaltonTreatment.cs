using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>달튼의 제조 완료와 주입 완료에 맞춰 상담실 대사를 이어 준다.</summary>
    internal sealed class DaltonTreatment : MonoBehaviour
    {
        [Header("달튼 상담")]
        [SerializeField] private MedicineBoard _board;
        [SerializeField] private PortInjection _injection;
        [SerializeField] private TextAsset _dialogueCsv;
        private GameFlow _flow;
        private DialogueScript _script;

        void Start()
        {
            _flow = FindFirstObjectByType<GameFlow>();
            if (_flow == null) return;
            _script = DialogueScript.Get(_dialogueCsv);
            _board.Manufactured += AskWhere;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DaltonStep step = DaltonJump.Target;
            if (step < DaltonStep.Mix) return;
            DaltonJump.Clear();
            _board.JumpToTreatment(step == DaltonStep.Mix);
            if (step == DaltonStep.Injection) BeginInjection();
            if (step == DaltonStep.AfterInjection) AfterInjection();
            if (step == DaltonStep.Record) PowerOn();
#endif
        }

        void OnDestroy()
        {
            _board.Manufactured -= AskWhere;
        }

        /// <summary>제조가 끝나면 칩 안내 대화를 교체하고 목 뒤에 꽂아 달라는 답을 넘길 때 주입 화면을 연다.</summary>
        private void AskWhere() => Speak("medicine:port", BeginInjection);

        /// <summary>주입기를 연결할 수 있게 하고 약품이 모두 들어가면 달튼의 다음 대화를 연다.</summary>
        private void BeginInjection() => _injection.Begin(AfterInjection);

        /// <summary>전량 주입 후 달튼의 첫마디부터 컴퓨터를 켜 주겠다는 말까지 표시한다.</summary>
        private void AfterInjection() => Speak("medicine:relief", PowerOn);

        /// <summary>상담실 모니터를 켜고 전원 서술부터 기록 부탁과 작별까지 대화를 이어 간다.</summary>
        private void PowerOn()
        {
            MonitorPower monitor = FindFirstObjectByType<MonitorPower>();
            if (monitor != null) monitor.PowerOn();
            Speak("medicine:power", _flow.EndDaltonTreatment);
        }

        /// <summary>trigger 장면에서 서술과 두 화자를 구별해 순서대로 표시하고 마지막 줄을 닫을 때 done을 호출한다.</summary>
        private void Speak(string trigger, Action done)
        {
            DialogueScript.Node scene = _script.FindTrigger(trigger);
            var speakers = new List<string>(scene.SituationLines.Count);
            foreach (string line in scene.SituationLines)
            {
                if (!ClientSession.IsSpokenLine(line)) speakers.Add("");
                else speakers.Add(_script.IsThought(line) ? DialogueScript.PlayerSpeaker : "달튼");
            }
            _flow.Conversation.ShowLines(speakers, null, scene.SituationLines, done);
        }
    }
}
