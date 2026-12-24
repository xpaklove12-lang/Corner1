using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

using TMPro;

using Shape = EyeMaze.CrtCursorSet.Shape;

namespace EyeMaze
{
    /// <summary>단말의 최상단 입력 대상과 진행 중인 조작에 맞춰 마우스 커서를 교체한다.</summary>
    public sealed class CrtPointer : MonoBehaviour
    {
        [Header("모니터 포인터")]
        [SerializeField, Range(1, 3)] private int _pixelScale = 2;
        private CrtRaycaster _input;
        private CrtDisplay _display;
        private DesktopWorkspace _workspace;
        private CaseMessenger _messenger;
        private CrtCursorSet _cursors;
        private GameObject _dragSource;

        internal bool OverDeskTarget { private get; set; }

        void OnEnable()
        {
            _input = GetComponent<CrtRaycaster>();
            _display = GetComponent<CrtDisplay>();
            _cursors = new CrtCursorSet(_pixelScale);
        }

        void LateUpdate()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame)
                _dragSource = null;
            if (!_input.isActiveAndEnabled && OverDeskTarget && Application.isFocused && !OptionsWindow.BlocksInput)
            {
                _cursors.Show(Shape.Point);
                return;
            }
            if (!_input.isActiveAndEnabled || mouse == null || !Application.isFocused || OptionsWindow.BlocksInput ||
                !TryTarget(mouse, out Vector2 point, out GameObject target))
            {
                _cursors.Show(Shape.Default);
                return;
            }

            // 바탕 화면은 시작할 때 모니터 아래로 옮겨진다. 처음 진입할 때 닫힌 메신저까지 찾는다.
            if (_workspace == null) _workspace = GetComponentInChildren<DesktopWorkspace>(true);
            if (_messenger == null) _messenger = GetComponentInChildren<CaseMessenger>(true);
            Shape shape = ResolveShape(target, point);
            _cursors.Show(FitsGlass(_cursors.ScreenPixels(shape, point)) ? shape : Shape.Default);
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) ResetPointer();
        }

        void OnDisable()
        {
            ResetPointer();
            _cursors.Release();
        }

        /// <summary>아이콘이나 제목줄에서 실제 끌기가 시작되면 data의 입력을 받은 모니터에 끌기 대상을 기록한다.</summary>
        internal static void BeginDrag(PointerEventData data)
        {
            if (data.pointerPressRaycast.module is CrtRaycaster raycaster &&
                raycaster.TryGetComponent(out CrtPointer pointer))
                pointer._dragSource = data.pointerDrag;
        }

        /// <summary>mouse가 모니터 위에 있는지 확인하고 화면 위치 point와 맨 앞 요소 target을 반환한다.</summary>
        private bool TryTarget(Mouse mouse, out Vector2 point, out GameObject target)
        {
            target = null;
            point = mouse.position.ReadValue();
            if (!new Rect(0f, 0f, Screen.width, Screen.height).Contains(point)) return false;
            if (!_display.TryPixel(point, out _)) return false;
            if (EventSystem.current.currentInputModule is InputSystemUIInputModule input)
            {
                RaycastResult hit = input.GetLastRaycastResult(mouse.deviceId);
                if (hit.module != null && hit.module != _input) return false;
                target = hit.gameObject;
            }
            return true;
        }

        /// <summary>커서의 모든 불투명 화면 픽셀 dots가 게임 화면과 CRT 유리 안에 있는지 반환한다.</summary>
        private bool FitsGlass(Vector2[] dots)
        {
            foreach (Vector2 point in dots)
                if (!new Rect(0f, 0f, Screen.width, Screen.height).Contains(point) ||
                    !_display.TryPixel(point, out _)) return false;
            return true;
        }

        /// <summary>끌기와 전송 상태, 화면 위치 point에 있는 대상 target의 조작 가능 여부에 맞는 커서 모양을 반환한다.</summary>
        private Shape ResolveShape(GameObject target, Vector2 point)
        {
            _display.TryPixel(point, out Vector2 pixel);
            if (_dragSource != null && _dragSource.activeInHierarchy)
                return _dragSource.TryGetComponent(out DesktopResizer dragged) ? dragged.CursorAt(pixel, _input.eventCamera) : Shape.Grip;
            if (_messenger != null && _messenger.Transferring) return Shape.Wait;

            if (target == null) return Shape.Arrow;
            if (target.TryGetComponent(out DesktopResizer edge)) return edge.CursorAt(pixel, _input.eventCamera);
            CaseChatLog log = target.GetComponentInParent<CaseChatLog>();
            if (log != null && log.OnFile(pixel, _input.eventCamera)) return Shape.Point;
            Selectable control = target.GetComponentInParent<Selectable>();
            if (control == null || !control.isActiveAndEnabled || !control.IsInteractable()) return Shape.Arrow;
            if (control is CrtDocumentField) return Shape.Text;
            if (control is TMP_InputField field) return field.readOnly ? Shape.Arrow : Shape.Text;
            if (!(control is Button button) || _workspace == null || button == _workspace.BackgroundButton)
                return Shape.Arrow;
            return Shape.Point;
        }

        /// <summary>포커스를 잃거나 단말이 꺼지면 끌기 대상을 지우고 기본 마우스 커서를 복원한다.</summary>
        private void ResetPointer()
        {
            _dragSource = null;
            _cursors.Show(Shape.Default);
        }
    }
}
