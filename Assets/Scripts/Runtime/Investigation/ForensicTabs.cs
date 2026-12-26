using System;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>메모장에서 한 검안 파일의 요약과 두 원문을 고르는 제목줄 단추를 관리한다.</summary>
    public sealed class ForensicTabs : MonoBehaviour
    {
        internal enum Page { Summary, Exam, Findings }

        [Serializable]
        private sealed class Tab
        {
            [SerializeField] private Button _button;
            [SerializeField] private TMP_Text _label;
            [SerializeField] private LocalizedString _name;

            /// <summary>단추를 누르면 해당 쪽 page를 열도록 메모장의 select를 연결한다.</summary>
            internal void Bind(Page page, Action<Page> select) => _button.onClick.AddListener(() => select(page));

            /// <summary>visible에 맞춰 단추를 보이고 선택한 쪽에만 눌린 그림 frame을 사용한다.</summary>
            internal void Show(bool visible, Sprite frame)
            {
                _button.gameObject.SetActive(visible);
                if (!visible) return;
                _button.image.overrideSprite = frame;
                _label.text = _name.GetLocalizedString();
                _label.fontStyle = frame != null ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        [Header("검안 파일")]
        [SerializeField] private Tab _summary;
        [SerializeField] private Tab _exam;
        [SerializeField] private Tab _findings;
        [SerializeField] private Sprite _pressedFrame;

        /// <summary>각 단추에 쪽을 바꿀 때 호출할 메모장 동작 select를 연결한다.</summary>
        internal void Bind(Action<Page> select)
        {
            _summary.Bind(Page.Summary, select);
            _exam.Bind(Page.Exam, select);
            _findings.Bind(Page.Findings, select);
        }

        /// <summary>선택한 쪽 page를 표시하고 검안 파일이 아니면 모든 단추를 숨긴다.</summary>
        internal void Show(Page? page)
        {
            _summary.Show(page.HasValue, page == Page.Summary ? _pressedFrame : null);
            _exam.Show(page.HasValue, page == Page.Exam ? _pressedFrame : null);
            _findings.Show(page.HasValue, page == Page.Findings ? _pressedFrame : null);
        }
    }
}
