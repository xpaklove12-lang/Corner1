using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>바탕 화면의 창 하나와 작업 표시줄에 놓인 그 창의 단추</summary>
    public sealed class DesktopWindow : MonoBehaviour
    {
        [Header("제목 줄")]
        [SerializeField] private Image _titleBar;
        [Tooltip("창과 작업 단추에 같은 제목을 표시할 때만 연결한다")]
        [SerializeField] private TMP_Text _caption;
        private DesktopTitleBar _controls;

        [Header("작업 표시줄")]
        [SerializeField] private GameObject _task;
        [SerializeField] private Image _taskFrame;
        [SerializeField] private TMP_Text _taskName;
        [SerializeField] private Sprite _pressedFrame;
        [SerializeField] private Sprite _raisedFrame;

        internal bool IsOpen => _task.activeSelf;
        internal bool IsShown => gameObject.activeSelf;

        /// <summary>작업 표시줄에서 이 창의 단추를 눌렀을 때 알린다.</summary>
        internal event Action<DesktopWindow> TaskPressed;

        /// <summary>창이 열리기 전에 제목 표시줄의 조작부를 찾아 단말 desktop의 창 동작에 연결한다.</summary>
        internal void Bind(CaseDesktop desktop)
        {
            _controls = _titleBar.GetComponent<DesktopTitleBar>();
            _controls.Bind(desktop);
        }

        /// <summary>작업 표시줄의 단추를 누르면 바탕 화면에 이 창을 알린다.</summary>
        public void PressTask() => TaskPressed?.Invoke(this);

        /// <summary>작업 단추에 title을 적고 창을 보인다. 새로 연 창의 단추는 맨 오른쪽에 놓는다.</summary>
        internal void Open(string title)
        {
            if (!IsOpen) _task.transform.SetAsLastSibling();
            _task.SetActive(true);
            RefreshTitle(title);
            gameObject.SetActive(true);
        }

        /// <summary>작업 단추에 title을 적고, 이름이 잘리지 않게 단추 너비를 글과 양옆 여백에 맞춘다.</summary>
        private void NameTask(string title)
        {
            _taskName.text = title;
            float margin = -_taskName.rectTransform.sizeDelta.x;
            _task.GetComponent<LayoutElement>().preferredWidth = Mathf.Ceil(_taskName.preferredWidth + margin);
        }

        /// <summary>현재 언어의 title로 열린 창의 작업 단추와 연결된 제목을 갱신한다.</summary>
        internal void RefreshTitle(string title)
        {
            if (!IsOpen) return;
            NameTask(title);
            SetCaption(title);
        }

        /// <summary>작업 표시줄 이름은 유지하면서 창의 제목만 title로 갱신한다.</summary>
        internal void SetCaption(string title)
        {
            if (_caption != null) _caption.text = title;
        }

        /// <summary>최소화한 창을 다시 보인다.</summary>
        internal void Restore() => gameObject.SetActive(true);

        /// <summary>창을 숨기고 작업 단추는 남긴다.</summary>
        internal void Minimize() => gameObject.SetActive(false);

        /// <summary>최대화한 창만 이전 크기로 되돌리고 제목 표시줄 그림도 복원한다.</summary>
        internal void RestoreSize() => _controls.RestoreSize();

        /// <summary>최대화를 풀고 창의 기본 자리와 크기를 바탕 화면의 영역 area로 바꾼다. 사용자가 바꾼 크기는 이름 key로 따로 저장한다.</summary>
        internal void Reshape(Rect area, string key)
        {
            RestoreSize();
            GetComponentInChildren<DesktopResizer>(true).Reshape(area, key);
        }

        /// <summary>창과 작업 단추를 모두 없앤다.</summary>
        internal void Close()
        {
            RestoreSize();
            gameObject.SetActive(false);
            _task.SetActive(false);
        }

        /// <summary>맨 앞 창인지 front에 따라 제목 줄의 색과 작업 단추의 눌린 모양을 바꾼다.</summary>
        internal void SetFront(bool front)
        {
            _titleBar.overrideSprite = front ? null : _controls.BackTitle;
            _taskFrame.sprite = front ? _pressedFrame : _raisedFrame;
        }
    }
}
