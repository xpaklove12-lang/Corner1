using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 추리 문의 정답을 고른 뒤 결론 구슬 연출의 상태와, 문 열림 연출 뒤로 미뤄 둔 정답 반응을 맡는다.
    /// 플래그, 동공, 장면 이동 같은 결과 반영은 디렉터가 한다.
    /// </summary>
    public class GateConclusion : IConclusionView
    {
        private readonly List<string> _clues = new List<string>();
        private string _deferredResponse;
        private string _deferredNotes;
        private string _deferredGoto;

        /// <summary>결론 구슬 연출을 보여 주는 중인지</summary>
        public bool Active { get; private set; }

        /// <summary>하나로 합쳐지는 단서들</summary>
        public IReadOnlyList<string> Clues => _clues;

        /// <summary>고른 정답</summary>
        public DialogueScript.Choice Choice { get; private set; }

        /// <summary>결론 구슬이 박힐 문</summary>
        public MazeGate Gate { get; private set; }

        /// <summary>정답을 고르기 전에 열려 있던 문</summary>
        public HashSet<MazeGate> OpenBefore { get; private set; }

        /// <summary>빨간 문 질문에서 시작한 결론이면 그 질문 장면. 끝나면 결론 구슬을 넣는 장면으로 넘어간다</summary>
        public DialogueScript.Node AbyssNode { get; private set; }

        /// <summary>결론 구슬 아래에 새겨지는 결론 문장. 고른 정답의 글이다</summary>
        public string Text => Choice != null ? Choice.Text : "";

        /// <summary>결론 구슬이 날아가 박힐 문의 월드 위치</summary>
        public Vector3 GateWorld => Gate != null ? Gate.WorldCenter : Vector3.zero;

        /// <summary>빨간 문 질문에서 시작한 결론 연출인지</summary>
        public bool ToAbyss => AbyssNode != null;

        /// <summary>문 열림 연출 뒤에 보일 정답 반응이 남아 있는지</summary>
        public bool HasDeferredResponse => _deferredResponse != null;

        /// <summary>
        /// 결론 구슬 연출을 시작한다.
        /// clues(합쳐질 단서), choice(고른 정답), gate(박힐 문), openBefore(고르기 전에 열린 문)를 사용하며, 연출 상태를 바꾼다.
        /// </summary>
        public void Begin(IEnumerable<string> clues, DialogueScript.Choice choice, MazeGate gate, HashSet<MazeGate> openBefore)
        {
            _clues.Clear();
            _clues.AddRange(clues);
            Choice = choice;
            Gate = gate;
            OpenBefore = openBefore;
            Active = true;
        }

        /// <summary>
        /// 이 결론이 빨간 문 질문에서 시작했음을 기록한다.
        /// node(빨간 문 질문 장면)를 사용하며, AbyssNode를 바꾼다.
        /// </summary>
        public void MarkAbyss(DialogueScript.Node node) => AbyssNode = node;

        /// <summary>
        /// 결론 구슬 연출 상태를 비운다.
        /// 입력값은 없으며, 진행 여부, 단서, 정답, 문, 열려 있던 문, 빨간 문 질문 장면을 바꾼다.
        /// </summary>
        public void Clear()
        {
            Active = false;
            _clues.Clear();
            Choice = null;
            Gate = null;
            OpenBefore = null;
            AbyssNode = null;
        }

        /// <summary>
        /// 결론 구슬의 색을 구한다. 합쳐지는 단서들의 색을 고르게 섞는다.
        /// 단서 목록과 clueColor(단서 색을 구하는 함수)를 사용하며, 섞은 색(단서가 없으면 흰색)을 반환한다.
        /// </summary>
        public Color MixColor(Func<string, Color> clueColor)
        {
            Color sum = Color.clear;
            foreach (string f in _clues) sum += clueColor(f);
            Color c = _clues.Count > 0 ? sum / _clues.Count : Color.white;
            c.a = 1f;
            return c;
        }

        /// <summary>
        /// 문 열림 연출 뒤에 보일 정답 반응을 미뤄 둔다.
        /// response, notes(마지막 줄 뒤 안내), gotoId를 사용하며, 미뤄 둔 반응을 바꾼다.
        /// </summary>
        public void Defer(string response, string notes, string gotoId)
        {
            _deferredResponse = response;
            _deferredNotes = notes;
            _deferredGoto = gotoId;
        }

        /// <summary>
        /// 미뤄 둔 정답 반응을 꺼내고 비운다.
        /// 미뤄 둔 반응을 사용하며, response, notes, gotoId로 돌려주고 미뤄 둔 반응을 비운다.
        /// </summary>
        public void TakeDeferred(out string response, out string notes, out string gotoId)
        {
            response = _deferredResponse;
            notes = _deferredNotes;
            gotoId = _deferredGoto;
            ClearDeferred();
        }

        /// <summary>
        /// 미뤄 둔 정답 반응을 버린다.
        /// 입력값은 없으며, 미뤄 둔 반응을 비운다.
        /// </summary>
        public void ClearDeferred()
        {
            _deferredResponse = null;
            _deferredNotes = null;
            _deferredGoto = null;
        }
    }
}
