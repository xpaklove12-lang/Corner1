using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 마우스가 가리키는 책을 찾아 제목을 보이고, 왼쪽 클릭은 읽기, 오른쪽 클릭은 고르기로 넘긴다.
    /// </summary>
    public class BookPicker : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private Camera _camera;
        [SerializeField] private LibraryCase _case;
        [SerializeField] private LibraryPanel _panel;
        [SerializeField] private OpenBook _openBook;
        [SerializeField] private TMP_Text _titleLabel;

        private MemoryBook _hovered;

        void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            MemoryBook book = null;
            if (!_panel.IsOpen && !_openBook.IsOpen && !EventSystem.current.IsPointerOverGameObject()
                && Physics.Raycast(_camera.ScreenPointToRay(mouse.position.ReadValue()), out RaycastHit hit)
                && hit.collider.TryGetComponent(out MemoryBook found))
                book = found;

            if (book != _hovered)
            {
                if (_hovered != null) _hovered.SetHovered(false);
                if (book != null) book.SetHovered(true);
                _hovered = book;
            }
            _titleLabel.text = book == null ? ""
                : book.IsRead ? Flags.TitleOf(book.Flag) + "\n<size=70%>" + Strings.Get("book.hint") + "</size>"
                : Flags.TitleOf(book.Flag);

            if (book == null) return;
            if (mouse.leftButton.wasReleasedThisFrame) _case.Read(book);
            else if (mouse.rightButton.wasPressedThisFrame && book.IsRead) book.SetSelected(!book.IsSelected);
        }
    }
}
