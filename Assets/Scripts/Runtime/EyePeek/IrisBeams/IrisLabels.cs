using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>진행 중인 빛 연결 문제와 필요한 조작을 공용 문구로 표시한다.</summary>
    public sealed class IrisLabels : MonoBehaviour
    {
        [Header("진행과 조작")]
        [SerializeField] private TextMeshProUGUI _stage;
        [SerializeField] private TextMeshProUGUI _prompt;
        [SerializeField] private TextMeshProUGUI _keys;

        private (int, bool, string) _last;

#if UNITY_EDITOR
        private sealed class PreviewText : ITextPreprocessor
        {
            private readonly string _value;

            /// <summary>현재 판의 안내 value를 label의 화면 표시용으로만 연결하고 다시 그리게 한다.</summary>
            internal PreviewText(TextMeshProUGUI label, string value)
            {
                _value = value;
                label.textPreprocessor = this;
                label.ForceMeshUpdate();
            }

            /// <summary>씬에 저장된 text를 그대로 두고 미리보기 문구를 반환한다.</summary>
            public string PreprocessText(string text) => _value;
        }

        /// <summary>시작 판 stage와 총 판 수 total, 굴절 여부 hasDeflector에 맞는 편집용 문구를 표시한다.</summary>
        internal void Preview(int stage, int total, bool hasDeflector)
        {
            new PreviewText(_stage, Strings.Get("iris.beam", ("current", stage + 1), ("total", total)));
            new PreviewText(_prompt, Strings.Get(hasDeflector ? "iris.beamBend" : "iris.beamAim"));
            new PreviewText(_keys, Strings.Get("iris.beamKeys"));
        }

        void Awake()
        {
            _stage.textPreprocessor = null;
            _prompt.textPreprocessor = null;
            _keys.textPreprocessor = null;
        }
#endif

        /// <summary>판 전환의 표시 비율 alpha로 번호와 안내, 조작키를 함께 숨기거나 다시 드러낸다.</summary>
        internal void SetVisibility(float alpha)
        {
            _stage.canvasRenderer.SetAlpha(alpha);
            _prompt.canvasRenderer.SetAlpha(alpha);
            _keys.canvasRenderer.SetAlpha(alpha);
        }

        /// <summary>문제 번호 stage, 총 개수 total, 성공 여부 solved와 굴절 벽 유무 hasDeflector로 현재 언어의 안내를 갱신한다.</summary>
        internal void Show(int stage, int total, bool solved, bool hasDeflector)
        {
            var state = (stage, solved, Loc.Current);
            if (state == _last) return;
            _last = state;
            _stage.text = Strings.Get("iris.beam", ("current", stage + 1), ("total", total));
            _prompt.text = Strings.Get(solved ? "iris.opened" : hasDeflector ? "iris.beamBend" : "iris.beamAim");
            _keys.text = solved ? (stage + 1 == total ? Strings.Get("iris.again") : "") : Strings.Get("iris.beamKeys");
        }
    }
}
