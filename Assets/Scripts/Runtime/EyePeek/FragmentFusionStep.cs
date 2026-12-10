using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 조각 조합 한 번. 재료 조각 플래그들을 눈 테두리에서 발사해 합치면 결론 구슬이 나오고 결론 문장이 새겨진다.
    /// 재료가 앞 조합의 결론이면 동공에서, 아니면 그 조각의 파편 칸에서 나온다. 결론 뒤에 내담자와 나눌 대화 장면을 정할 수 있다.
    /// </summary>
    [Serializable]
    public class FragmentFusionStep
    {
        [Tooltip("합칠 조각들의 플래그. 눈 테두리에 같은 간격으로 놓인다")]
        [SerializeField] private string[] _inputs;
        [Tooltip("합치는 동안 화면 위쪽에 띄우는 내담자에 대한 의문. 결론 문장이 새겨지기 시작하면 사라진다. 비우면 띄우지 않는다")]
        [SerializeField, SceneText] private string _question;
        [Tooltip("합쳐서 나오는 결론 구슬의 플래그. 다음 조합의 재료로 쓸 때 이 이름을 쓴다")]
        [SerializeField] private string _result;
        [Tooltip("합쳐진 구슬 아래에 한 글자씩 새기는 결론 문장")]
        [SerializeField, SceneText] private string _conclusion;
        [Tooltip("결론 문장을 넘긴 뒤 내담자와 나누는 대화의 첫 장면 id(대화 CSV의 scene). 비우면 대화 없이 넘어간다")]
        [SerializeField] private string _talkScene;
        [Tooltip("그 대화 동안 눈 둘레에 떠다니는 지금 내담자의 심정. 비우면 합친 조각들의 마음의 목소리가 떠다닌다. 마음의 목소리 글 칸 수까지만 보인다")]
        [SerializeField, SceneText] private string[] _talkThoughts;

        /// <summary>합칠 조각들의 플래그</summary>
        public IReadOnlyList<string> Inputs => _inputs;
        /// <summary>합치는 동안 띄우는 의문 (씬 문구 key 또는 원문). 비어 있을 수 있다</summary>
        public string Question => _question ?? "";
        /// <summary>결론 구슬의 플래그</summary>
        public string Result => _result;
        /// <summary>결론 문장 (씬 문구 key 또는 원문)</summary>
        public string Conclusion => _conclusion;
        /// <summary>결론 뒤 내담자와 나누는 대화의 첫 장면 id. 비어 있으면 대화가 없다</summary>
        public string TalkScene => _talkScene;
        /// <summary>대화 동안 떠다니는 지금 내담자의 심정 (씬 문구 key 또는 원문). 비어 있을 수 있다</summary>
        public IReadOnlyList<string> TalkThoughts => _talkThoughts ?? Array.Empty<string>();
    }
}
