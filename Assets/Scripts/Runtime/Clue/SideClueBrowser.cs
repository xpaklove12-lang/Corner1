using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 화면에 떠 있는 파편 이름을 키(누른 방향의 화면 이웃)와 마우스로 고르고, 고른 파편의 설명을 그 이름 곁에 펼친다. 문 화면에 연결하면 문 화면이 가운데 구슬 줄 대신 이 고르기를 쓴다.
    /// 화면을 열고 닫는 것과 끼우기·합치기는 DoorScreen이 맡고, 이 컴포넌트는 고른 단서, 그 강조, 곁 설명만 맡는다.
    /// </summary>
    public class SideClueBrowser : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private SideClueText _side;
        [Header("곁 설명")]
        [Tooltip("고른 이름 곁에 펼치는 설명 글. 이름 칸과 같은 부모에 두고 피벗은 가운데로 둔다")]
        [SerializeField] private TMP_Text _description;
        [Tooltip("설명 글의 너비(픽셀)")]
        [SerializeField, Min(1f)] private float _descWidth = 420f;
        [Tooltip("이름과 설명 사이의 간격(픽셀)")]
        [SerializeField, Min(0f)] private float _descGap = 6f;
        [Tooltip("설명 뒤에 까는 반투명 검정 바탕. 설명 글과 같은 부모에 두고 설명 글보다 앞에 둔다")]
        [SerializeField] private RectTransform _descBackdrop;
        [Tooltip("설명 글 둘레로 바탕이 더 나오는 크기(픽셀)")]
        [SerializeField, Min(0f)] private float _descPadding = 14f;
        [Tooltip("이름에서 눈 반대쪽 옆으로 가는 설명 자리에 주는 감점. 클수록 설명이 눈 쪽으로 간다")]
        [SerializeField, Min(0f)] private float _awayPenalty = 25f;
        [Tooltip("설명 자리를 고를 때 흰자를 가리는 것을 얼마나 싫어하는지. 낮을수록 눈과 겹쳐도 이름 바로 곁에 둔다")]
        [SerializeField, Range(0f, 1f)] private float _eyeCoverWeight = 0.08f;
        [Tooltip("조작 안내의 글 색")]
        [SerializeField] private Color _keysColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        [Tooltip("틀린 까닭이나 조각이라는 안내의 글 색")]
        [SerializeField] private Color _noticeColor = new Color(0.95f, 0.6f, 0.55f, 1f);

        private string _selected;
        private bool _descriptionWanted;

        /// <summary>지금 고른 단서. 고를 이름이 없으면 null</summary>
        public string Selected => _selected;

        /// <summary>고른 단서 이름 칸. 구슬이 날아갈 출발 자리로 쓴다</summary>
        public RectTransform SelectedRect => _side.RectOf(_selected);

        /// <summary>
        /// 고르기를 시작하며 가장 최근에 뜬 이름을 고른다.
        /// 옆 이름의 고를 수 있는 단서를 사용하며, _selected와 옆 이름 강조를 바꾼다.
        /// </summary>
        public void Begin()
        {
            _selected = null;
            Step(null, false);
        }

        /// <summary>
        /// 고르기를 끝내고 옆 이름 강조를 끈다.
        /// 입력값은 없으며, _selected와 옆 이름 강조를 바꾼다.
        /// </summary>
        public void End()
        {
            _selected = null;
            _side.SetBrowse(false, null, null);
            HideCaption();
        }

        void Awake()
        {
            _description.enabled = false;
            _descBackdrop.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            // 설명은 이름이 떠다니는 대로 따라가야 하므로 이름이 움직인 뒤에 놓는다.
            TMP_Text nameText = _descriptionWanted && _selected != null ? _side.TextOf(_selected) : null;
            if (nameText == null || string.IsNullOrEmpty(_description.text))
            {
                _description.enabled = false;
                _descBackdrop.gameObject.SetActive(false);
                return;
            }
            _description.enabled = true;
            _descBackdrop.gameObject.SetActive(true);
            RectTransform name = nameText.rectTransform;
            RectTransform rect = _description.rectTransform;
            float height = _description.GetPreferredValues(_description.text, _descWidth, 0f).y;
            rect.sizeDelta = new Vector2(_descWidth, height);
            // 설명은 기울이지 않고 가로로 펴, 기울어진 이름의 위아래 끝에서 눈 바깥쪽으로 떨어뜨린다.
            rect.localRotation = Quaternion.identity;
            float radians = Mathf.DeltaAngle(0f, name.localEulerAngles.z) * Mathf.Deg2Rad;
            float nameHalf = (nameText.renderedHeight * Mathf.Abs(Mathf.Cos(radians)) + nameText.renderedWidth * Mathf.Abs(Mathf.Sin(radians))) * 0.5f * name.localScale.y;
            float side = _side.IsUpper(_selected) ? 1f : -1f;
            float offset = nameHalf + height * 0.5f + _descGap;
            float halfWidth = (nameText.renderedWidth * Mathf.Abs(Mathf.Cos(radians)) + nameText.renderedHeight * Mathf.Abs(Mathf.Sin(radians))) * 0.5f * name.localScale.x;
            float across = halfWidth + _descWidth * 0.5f + _descGap;
            // 이름 칸과 설명 칸은 앵커가 달라(왼쪽 이름은 왼쪽, 오른쪽 이름은 오른쪽 기준) 부모 기준 자리로 맞춰 설명 칸의 앵커 기준으로 바꾼다.
            RectTransform parent = (RectTransform)rect.parent;
            Vector2 anchorPos = parent.rect.min + Vector2.Scale(parent.rect.size, Vector2.Lerp(rect.anchorMin, rect.anchorMax, 0.5f));
            Vector2 origin = (Vector2)name.localPosition - anchorPos;
            // 눈 쪽(왼쪽 이름이면 오른쪽, 오른쪽 이름이면 왼쪽)이 가로 안쪽이다.
            float inward = name.anchorMin.x < 0.5f ? 1f : -1f;
            Vector2 size = rect.sizeDelta;
            Vector2 best = origin;
            float bestScore = float.MaxValue;
            // 이름 바깥쪽, 반대쪽, 옆, 대각선 자리들 가운데 화면 안에 들어오고 눈과 다른 이름을 가장 덜 가리는 자리를 고른다.
            // 화면 밖으로 나가 밀려나야 하는 자리는 크게 감점해, 한쪽 가장자리에 붙는 대신 반대 방향 자리로 옮긴다.
            float diagonal = Mathf.Min(across, _descWidth * 0.5f);
            for (int i = 0; i < 10; i++)
            {
                Vector2 delta;
                switch (i)
                {
                    case 0: delta = new Vector2(0f, side * offset); break;
                    case 1: delta = new Vector2(0f, -side * offset); break;
                    case 2: delta = new Vector2(across, 0f); break;
                    case 3: delta = new Vector2(-across, 0f); break;
                    case 4: delta = new Vector2(diagonal, side * offset); break;
                    case 5: delta = new Vector2(-diagonal, side * offset); break;
                    case 6: delta = new Vector2(diagonal, -side * offset); break;
                    case 7: delta = new Vector2(-diagonal, -side * offset); break;
                    case 8: delta = new Vector2(across, side * offset * 0.5f); break;
                    default: delta = new Vector2(-across, side * offset * 0.5f); break;
                }
                Vector2 candidate = origin + delta;
                Vector2 kept = _side.KeepOnScreen(rect, candidate, _descWidth * 0.5f);
                // 눈을 덮어도 되므로 눈 반대쪽 옆으로 가는 자리는 감점해 설명이 눈 쪽으로 가게 한다.
                float away = delta.x * inward < 0f ? _awayPenalty : 0f;
                float score = _side.CoverScore(kept, size, rect, _selected, _eyeCoverWeight) + (kept - candidate).magnitude * 0.5f + away + i * 0.01f;
                if (score >= bestScore) continue;
                bestScore = score;
                best = kept;
            }
            rect.anchoredPosition = best;
            // 바탕은 설명 글보다 조금 크게 같은 자리에 깐다.
            _descBackdrop.anchorMin = rect.anchorMin;
            _descBackdrop.anchorMax = rect.anchorMax;
            _descBackdrop.pivot = rect.pivot;
            _descBackdrop.sizeDelta = size + new Vector2(_descPadding * 2f, _descPadding * 2f);
            _descBackdrop.anchoredPosition = best;
        }

        /// <summary>
        /// 고른 단서의 글 칸을 알려 준다. 문 앞에서 맞는 구슬 이름을 문으로 날릴 출발 자리로 쓴다.
        /// flag를 사용하며, 글 칸의 RectTransform을 반환하고 띄우지 않은 단서면 null을 반환한다.
        /// </summary>
        public RectTransform RectOf(string flag) => _side.RectOf(flag);

        /// <summary>
        /// 고른 이름 곁(눈 바깥쪽)에 설명을 펼친다. 안내가 있으면 설명 앞 줄에 안내 색으로, 조작 안내는 설명 끝 작은 글로 적는다.
        /// body(설명), notice(없으면 빈 글), keys(조작 안내, 없으면 빈 글)를 사용하며, 설명 글과 펼칠지 여부를 바꾼다.
        /// </summary>
        public void ShowCaption(string body, string notice, string keys)
        {
            _descriptionWanted = true;
            string text = string.IsNullOrEmpty(notice) ? body
                : "<color=#" + ColorUtility.ToHtmlStringRGB(_noticeColor) + ">" + notice + "</color>\n" + body;
            if (!string.IsNullOrEmpty(keys)) text += "\n<size=85%><color=#" + ColorUtility.ToHtmlStringRGB(_keysColor) + ">" + keys + "</color></size>";
            if (_description.text != text) _description.text = text;
        }

        /// <summary>
        /// 곁 설명을 접는다.
        /// 입력값은 없으며, 설명을 펼칠지 여부를 바꾼다.
        /// </summary>
        public void HideCaption() => _descriptionWanted = false;

        /// <summary>
        /// 고른 이름을 옮긴다. A D, W S, 방향키는 칸 순서대로 앞뒤로 옮기고, 마우스를 움직여 이름 위에 올리면 그 이름을 고른다. 고른 이름이 사라졌으면 가장 최근 이름을 고른다.
        /// held(합치려고 든 단서, 건너뛴다), input(키와 마우스를 받을지)와 옆 이름 목록을 사용하며, _selected와 옆 이름 강조를 바꾸고 고른 이름이 바뀌었으면 true를 반환한다.
        /// </summary>
        public bool Step(string held, bool input)
        {
            string before = _selected;
            IReadOnlyList<string> list = _side.Selectable();
            int count = list.Count;
            if (count == 0)
            {
                _selected = null;
                _side.SetBrowse(true, null, held);
                return before != null;
            }
            int index = IndexOf(list, _selected);
            Vector2 direction = Vector2.zero;
            Keyboard kb = Keyboard.current;
            if (input && kb != null)
            {
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) direction.x -= 1f;
                if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) direction.x += 1f;
                if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) direction.y += 1f;
                if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) direction.y -= 1f;
            }
            // 이름이 눈 둘레에 흩어져 있으므로 누른 방향 쪽의 화면 이웃으로 옮긴다. 아직 고른 이름이 없으면 가장 최근 이름을 고른다.
            if (index < 0) index = count - 1;
            else if (direction != Vector2.zero) index = Neighbor(list, index, direction, held);
            // 든 단서는 상대로 고를 수 없어 건너뛴다.
            if (count > 1 && list[index] == held) index = (index + 1) % count;
            if (input) index = HoverSelect(list, index);
            _selected = list[index];
            _side.SetBrowse(true, _selected, held);
            return _selected != before;
        }

        /// <summary>
        /// 고른 이름을 흔들어 지금은 쓸 수 없다고 알린다.
        /// _selected를 사용하며, 옆 이름의 흔들림을 바꾼다.
        /// </summary>
        public void Shake() => _side.Shake(_selected);

        /// <summary>
        /// 누른 방향 쪽의 화면 이웃 이름을 찾는다. 그 방향으로 가깝고 어긋남이 적은 이름을 고르고, 그 방향에 이름이 없으면 반대쪽 끝으로 돌아간다.
        /// list, index(지금 고른 자리), direction(누른 방향), held(건너뛸 단서)와 이름 칸의 화면 자리를 사용하며, 고른 자리 번호를 반환한다.
        /// </summary>
        private int Neighbor(IReadOnlyList<string> list, int index, Vector2 direction, string held)
        {
            Vector2 origin = _side.RectOf(list[index]).position;
            int best = -1;
            float bestScore = float.MaxValue;
            int wrap = -1;
            float wrapAlong = float.MaxValue;
            for (int i = 0; i < list.Count; i++)
            {
                if (i == index || list[i] == held) continue;
                Vector2 delta = (Vector2)_side.RectOf(list[i]).position - origin;
                float along = Vector2.Dot(delta, direction.normalized);
                float across = Mathf.Abs(delta.x * direction.normalized.y - delta.y * direction.normalized.x);
                if (along > 0f)
                {
                    float score = along + across * 2f;
                    if (score < bestScore) { bestScore = score; best = i; }
                }
                else if (along < wrapAlong) { wrapAlong = along; wrap = i; }
            }
            return best >= 0 ? best : wrap >= 0 ? wrap : index;
        }

        /// <summary>
        /// 마우스를 움직여 이름 위에 올리면 그 이름을 고른다.
        /// list, index와 마우스 자리를 사용하며, 고른 자리 번호를 반환한다.
        /// </summary>
        private int HoverSelect(IReadOnlyList<string> list, int index)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || mouse.delta.ReadValue().sqrMagnitude < 0.01f) return index;
            Vector2 point = mouse.position.ReadValue();
            Canvas canvas = _side.GetComponentInParent<Canvas>().rootCanvas;
            Camera canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            for (int i = 0; i < list.Count; i++)
            {
                RectTransform rect = _side.RectOf(list[i]);
                if (rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, point, canvasCamera)) return i;
            }
            return index;
        }

        /// <summary>
        /// 목록에서 단서의 자리를 찾는다.
        /// list와 flag를 사용하며, 자리 번호를 반환하고 없으면 -1을 반환한다.
        /// </summary>
        private static int IndexOf(IReadOnlyList<string> list, string flag)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] == flag) return i;
            return -1;
        }
    }
}
