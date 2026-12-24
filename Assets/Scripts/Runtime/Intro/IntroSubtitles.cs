using System;

using UnityEngine.Localization;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 인트로 장면의 시간에 맞춰 연설 자막을 보인다. 글은 Game 표에서 읽고, 나오는 시각은 인스펙터에서 정한다.
    /// </summary>
    public class IntroSubtitles : MonoBehaviour
    {
        /// <summary>자막 한 줄의 글 key와 보이는 시간</summary>
        [Serializable]
        private class Line
        {
            [Tooltip("Game 표의 key. 글은 대사 편집기의 UI 문서에서 고친다")]
            [SerializeField] private LocalizedString _text;
            public LocalizedString Text => _text;
            [Tooltip("자막이 나오는 시각(초)")]
            [Min(0f)] public float Start;
            [Tooltip("자막이 사라지는 시각(초)")]
            [Min(0f)] public float End;
        }

        [Header("연결")]
        [Tooltip("시간을 읽을 인트로 타임라인")]
        [SerializeField] private SteppedTimeline _timeline;
        [Tooltip("자막 글 뒤의 판. 자막이 없을 때 끈다")]
        [SerializeField] private GameObject _plate;
        [Tooltip("자막 글")]
        [SerializeField] private TMP_Text _label;

        [Header("자막")]
        [Tooltip("자막 줄. 시간이 겹치면 위에 있는 줄을 보인다")]
        [SerializeField] private Line[] _lines;

        private int _shown = -1;

        void OnEnable()
        {
            Loc.LanguageChanged += ShowLine;
            ShowLine();
        }

        void OnDisable() => Loc.LanguageChanged -= ShowLine;

        void Update()
        {
            int index = LineAt(_timeline.CurrentTime);
            if (index == _shown) return;
            _shown = index;
            ShowLine();
        }

        /// <summary>
        /// time에 보일 자막 줄을 찾는다.
        /// time과 _lines를 사용하며, 줄 번호 또는 (없으면) -1을 반환한다.
        /// </summary>
        private int LineAt(float time) => Array.FindIndex(_lines, l => time >= l.Start && time < l.End);

        /// <summary>
        /// 지금 줄의 현재 언어 글을 보인다. 줄이 없거나 글이 비어 있으면 판을 끈다.
        /// _shown과 _lines를 사용하며, _label의 글과 _plate의 켜짐을 바꾼다.
        /// </summary>
        private void ShowLine()
        {
            string text = _shown < 0 ? "" : _lines[_shown].Text.GetLocalizedString();
            _label.text = text;
            _plate.SetActive(text.Length > 0);
        }
    }
}
