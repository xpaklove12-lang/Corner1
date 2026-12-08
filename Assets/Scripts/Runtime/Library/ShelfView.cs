using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 책상 화면과 책장 앞 사이를 오간다. 책장을 클릭하면 다가가고 돌아가기를 누르면 돌아온다.
    /// 책 고르기는 책장 앞에서만 켠다. 책장 앞에서 화면은 고정된다.
    /// </summary>
    public class ShelfView : MonoBehaviour
    {
        [Header("구도")]
        [SerializeField] private Camera _camera;
        [Tooltip("책상 구도와 화면 설정을 가져올 책상 화면")]
        [SerializeField] private DeskView _deskView;
        [Tooltip("책장 앞 카메라의 위치와 방향")]
        [SerializeField] private Transform _shelfPoint;
        [SerializeField] private float _moveSeconds = 1.2f;

        [Header("연결")]
        [SerializeField] private Collider _shelfArea;
        [SerializeField] private BookPicker _picker;
        [SerializeField] private LibraryPanel _panel;
        [SerializeField] private OpenBook _openBook;
        [SerializeField] private Button _backButton;

        private Vector3 _fromPosition;
        private Quaternion _fromRotation;
        private Vector3 _deskPosition;
        private Quaternion _deskRotation;
        private float _progress = 1f;
        private bool _atShelf;

        void Start()
        {
            new FlowCamera(_camera).SetDeskView(_deskView.ViewCamera, _deskView.ViewRendererIndex, Vector3.zero);
            _deskPosition = _camera.transform.position;
            _deskRotation = _camera.transform.rotation;
            _backButton.GetComponentInChildren<TMP_Text>().text = Strings.Get("book.back");
            _backButton.onClick.AddListener(() => Move(false));
            _picker.enabled = false;
        }

        void Update()
        {
            bool arrived = _progress >= 1f;
            _backButton.gameObject.SetActive(_atShelf && arrived && !_panel.IsOpen && !_openBook.IsOpen);

            if (!arrived)
            {
                _progress = Mathf.Min(1f, _progress + Time.deltaTime / _moveSeconds);
                float t = Mathf.SmoothStep(0f, 1f, _progress);
                Vector3 position = _atShelf ? _shelfPoint.position : _deskPosition;
                Quaternion rotation = _atShelf ? _shelfPoint.rotation : _deskRotation;
                _camera.transform.SetPositionAndRotation(
                    Vector3.Lerp(_fromPosition, position, t), Quaternion.Slerp(_fromRotation, rotation, t));
                if (_progress >= 1f && _atShelf) _picker.enabled = true;
                return;
            }

            Mouse mouse = Mouse.current;
            if (_atShelf || _panel.IsOpen || _openBook.IsOpen || mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            if (EventSystem.current.IsPointerOverGameObject()) return;
            if (_shelfArea.Raycast(_camera.ScreenPointToRay(mouse.position.ReadValue()), out _, float.MaxValue)) Move(true);
        }

        /// <summary>
        /// 책장 앞이나 책상으로 이동을 시작한다.
        /// toShelf를 사용하며, 이동 상태를 바꾸고 책 고르기를 끈다.
        /// </summary>
        private void Move(bool toShelf)
        {
            _atShelf = toShelf;
            _progress = 0f;
            _fromPosition = _camera.transform.position;
            _fromRotation = _camera.transform.rotation;
            _picker.enabled = false;
        }
    }
}
