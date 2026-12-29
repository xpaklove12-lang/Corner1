using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>수사 단말 작업 표시줄에서 창 최소화와 복원 단추를 관리한다.</summary>
    public sealed class DesktopTaskbar : MonoBehaviour
    {
        [Header("모든 창 최소화 / 이전 화면으로")]
        [SerializeField] private Button _showDesktop;
        [SerializeField] private TaskbarHint _desktopHint;
        [SerializeField] private Image _windowIcon;
        [SerializeField] private Sprite _restoreIcon;
        private readonly LocalizedString _show = new("Desktop", "case.showDesktop");
        private readonly LocalizedString _restore = new("Desktop", "case.restoreWindows");
        private bool _restoring;

        internal Button ShowDesktop => _showDesktop;

        /// <summary>복원할 창이 있는지 restore로 받아 다음 동작이 달라졌을 때 화살표와 안내를 바꾼다.</summary>
        internal void UpdateDesktopButton(bool restore)
        {
            if (_restoring == restore) return;
            RefreshLabels(restore);
        }

        /// <summary>복원 여부 restore에 따라 화살표를 고르고 현재 언어로 동작을 안내한다.</summary>
        internal void RefreshLabels(bool restore)
        {
            _restoring = restore;
            _windowIcon.overrideSprite = restore ? _restoreIcon : null;
            _desktopHint.SetAction((restore ? _restore : _show).GetLocalizedString(), restore);
        }
    }
}
