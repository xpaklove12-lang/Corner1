using System;
using System.Collections.Generic;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 주운 파편 이름을 화면 옆 여백에 띄워 천천히 떠다니게 한다. 글 칸은 씬에 미리 만들어 둔 TextMeshPro이고, 쪽마다 위에서부터 차곡차곡 쌓인다.
    /// 이름은 그 파편 구슬의 색을 밝게 한 색이다. 문에 끼워 쓴 단서 이름은 연하고 투명해지고, 조합 재료로 합쳐진 단서 이름은 사라지며 그 자리에 합친 구슬 이름이 뜬다.
    /// 고르는 입력은 SideClueBrowser가 맡고, 이 컴포넌트는 고른 이름의 강조, 흔들림, 문으로 날아가기만 그린다. 디렉터의 옆 파편 글 옵션이 켜진 씬에서만 보인다.
    /// 조합 화면이 게임 시간을 멈추므로 실제 시간으로 움직인다.
    /// </summary>
    public class SideClueText : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private EyeMazeDirector _director;
        [Tooltip("미로를 그리는 카메라. 이름이 주운 자리에서 나타나도록 위치를 계산하는 데 쓴다")]
        [SerializeField] private Camera _camera;
        [SerializeField] private CanvasGroup _group;
        [Tooltip("이름 칸. 주운 순서대로 앞에서부터 쓴다. 앵커가 왼쪽이면 왼쪽, 오른쪽이면 오른쪽에 쌓이고, 쪽마다 첫 칸의 놓인 자리가 그 쪽 맨 위다. 나머지 칸은 놓인 x만 쓴다")]
        [SerializeField] private TMP_Text[] _slots = new TMP_Text[0];

        [Header("색")]
        [Tooltip("구슬 색을 흰색 쪽으로 섞는 정도. 어두운 구슬 색도 읽히게 한다")]
        [SerializeField, Range(0f, 1f)] private float _nameWhiten = 0.35f;
        [Tooltip("아직 쓰지 않은 이름의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _nameAlpha = 0.95f;
        [Tooltip("문에 끼워 쓴 이름 색. 연하고 투명하게 둔다")]
        [SerializeField] private Color _usedColor = new Color(0.6f, 0.6f, 0.6f, 0.3f);
        [Tooltip("글 색이 바뀌는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _colorSeconds = 0.6f;

        [Header("쌓기")]
        [Tooltip("같은 쪽에 쌓이는 이름 사이의 간격(픽셀)")]
        [SerializeField, Min(0f)] private float _rowGap = 22f;
        [Tooltip("이름이 사라지거나 생겨 자리가 바뀔 때 새 자리로 따라가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _slideSeconds = 0.2f;

        [Header("움직임")]
        [Tooltip("주운 자리에서 떠다닐 자리까지 흘러가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _appearSeconds = 1.5f;
        [Tooltip("합쳐진 단서 이름이 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _vanishSeconds = 0.8f;
        [Tooltip("제자리에서 안쪽(눈 쪽)으로 흘러가는 좌우 폭(픽셀)")]
        [SerializeField, Min(0f)] private float _swayX = 60f;
        [Tooltip("위아래로 떠다니는 폭(픽셀)")]
        [SerializeField, Min(0f)] private float _swayY = 6f;
        [Tooltip("좌우로 한 번 흘러갔다 돌아오는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _swaySeconds = 9f;
        [Tooltip("숨기거나 다시 보일 때 전체가 흐려지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _groupFadeSeconds = 0.25f;

        [Header("고르기")]
        [Tooltip("고르는 동안 고른 이름의 크기 배율")]
        [SerializeField, Min(1f)] private float _selectedScale = 1.15f;
        [Tooltip("고르는 동안 고르지 않은 이름의 진하기 배율")]
        [SerializeField, Range(0f, 1f)] private float _otherAlpha = 0.4f;
        [Tooltip("쓸 수 없는 이름이 흔들리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _shakeSeconds = 0.35f;
        [Tooltip("흔들리는 최대 거리(픽셀)")]
        [SerializeField, Min(0f)] private float _shakeDistance = 10f;
        [Tooltip("합치려고 든 이름이 맥동하는 크기 폭")]
        [SerializeField, Min(0f)] private float _heldPulse = 0.08f;

        [Header("문에 끼우기")]
        [Tooltip("이름이 문까지 날아가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _flySeconds = 0.7f;
        [Tooltip("문에 닿을 때의 크기 배율")]
        [SerializeField, Range(0f, 1f)] private float _flyEndScale = 0.3f;

        // 칸마다 놓인 자리, 맡은 단서, 나타나기 시작한 시각, 나타난 자리, 흐려지기 시작한 시각, 사라지기 시작한 시각(음수면 아직)
        private Vector2[] _homes;
        private string[] _flags;
        private float[] _shownAt;
        private Vector2[] _from;
        private float[] _usedAt;
        private float[] _vanishAt;
        // 칸마다 지금 세로 자리와 쌓을 때의 목표 세로 자리
        private float[] _y;
        private float[] _targetY;
        // 문으로 날아가는 칸, 출발 자리, 도착 자리, 시작 시각, 다 날아간 뒤 부를 일
        private int _flySlot = -1;
        private Vector2 _flyFrom;
        private Vector2 _flyTo;
        private float _flyAt;
        private Action _flyDone;
        private bool _subscribed;
        // 고르는 중인지, 고른 단서, 합치려고 든 단서, 흔들 단서와 흔들기 시작한 시각
        private bool _browsing;
        private string _selected;
        private string _held;
        private string _shakeFlag;
        private float _shakeAt;
        private readonly List<string> _selectable = new List<string>();

        void Awake()
        {
            int n = _slots.Length;
            _homes = new Vector2[n];
            _flags = new string[n];
            _shownAt = new float[n];
            _from = new Vector2[n];
            _usedAt = new float[n];
            _vanishAt = new float[n];
            _y = new float[n];
            _targetY = new float[n];
            for (int i = 0; i < n; i++)
            {
                _homes[i] = _slots[i].rectTransform.anchoredPosition;
                // 파편을 줍기 전에는 이름 칸이 보이지 않는다.
                _slots[i].enabled = false;
            }
            _group.alpha = 0f;
        }

        void Start()
        {
            _director.Inventory.ClueAdded += OnClueAdded;
            _subscribed = true;
        }

        void OnDestroy()
        {
            if (_subscribed) _director.Inventory.ClueAdded -= OnClueAdded;
        }

        void Update()
        {
            if (!_director.SideFragmentText)
            {
                _group.alpha = 0f;
                return;
            }
            // 고르는 동안과 이름이 문으로 날아가는 동안에는 다른 화면 조건과 관계없이 보인다.
            bool show = _browsing || _flySlot >= 0 || CanShow();
            _group.alpha = Mathf.MoveTowards(_group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime / _groupFadeSeconds);
            float now = Time.unscaledTime;
            for (int i = 0; i < _slots.Length; i++)
                if (_flags[i] != null) SyncSlot(i, now);
            Stack(true);
            Stack(false);
            float follow = 1f - Mathf.Exp(-Time.unscaledDeltaTime / _slideSeconds);
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_flags[i] == null) continue;
                _y[i] = float.IsNaN(_y[i]) ? _targetY[i] : Mathf.Lerp(_y[i], _targetY[i], follow);
                if (i == _flySlot) DrawFlight(now);
                else DrawSlot(i, now);
            }
        }

        /// <summary>
        /// 걷는 중이라 옆 이름을 보일 때인지 판단한다. 대화 칸에 혼잣말이 떠 있는 동안에는 숨기지 않는다. 고르는 동안은 이 판단과 관계없이 보인다.
        /// 디렉터의 모드와 연출 상태를 사용하며, 보일 때면 true를 반환한다.
        /// </summary>
        private bool CanShow()
        {
            return _director.MazeStage && _director.CurrentMode == EyeMazeDirector.Mode.Gaze
                && !_director.Keys.View.Pending && !_director.Judge.AbyssPulling && !_director.Gates.IsRevealing
                && !_director.Combine.IsCombining && !_director.Inquiry.Conclusion.Active && !ModalInput.Blocks(Modal.Encounter);
        }

        /// <summary>
        /// 단서 칸에 새로 들어온 단서의 이름을 띄운다. 합친 구슬이면 합쳐진 재료 이름 칸을 이어받고, 아니면 빈 칸을 쓴다. 이미 띄운 단서거나 빈 칸이 없으면 넘어간다.
        /// flag와 디렉터의 단서 칸, 옆 파편 글 옵션을 사용하며, 칸의 글, 표시 상태, 맡은 단서와 시작 위치를 바꾼다.
        /// </summary>
        private void OnClueAdded(string flag)
        {
            if (!_director.SideFragmentText || string.IsNullOrEmpty(flag) || Array.IndexOf(_flags, flag) >= 0) return;
            ClueInventory inventory = _director.Inventory;
            int slot = -1;
            // 합친 구슬은 재료 이름 자리에서 나타나게 해 합쳐진 것이 보이게 한다.
            for (int i = 0; i < _flags.Length && slot < 0; i++)
                if (_flags[i] != null && inventory.IsCombinedAway(_flags[i])) slot = i;
            Vector2 from;
            if (slot >= 0) from = _slots[slot].rectTransform.anchoredPosition;
            else
            {
                slot = Array.IndexOf(_flags, null);
                if (slot < 0) return;
                MemoryFragment f = inventory.ClueFragment(flag);
                from = f != null ? WorldToSlot(_slots[slot].rectTransform, f.transform.position) : _homes[slot];
            }
            _flags[slot] = flag;
            _shownAt[slot] = Time.unscaledTime;
            _usedAt[slot] = -1f;
            _vanishAt[slot] = -1f;
            _from[slot] = from;
            // 처음 자리는 다음 쌓기에서 정해지므로 그 자리로 바로 놓아 위아래로 미끄러지지 않게 한다.
            _y[slot] = float.NaN;
            _slots[slot].text = inventory.ClueTitle(flag);
            _slots[slot].color = Color.clear;
            _slots[slot].enabled = true;
        }

        /// <summary>
        /// 칸이 맡은 단서의 지금 상태를 반영한다. 리셋으로 단서가 없어졌으면 바로 비우고, 합쳐졌으면 사라지기 시작하고, 문에 끼워 썼으면 흐려지기 시작한다.
        /// i(칸 번호), now와 디렉터의 단서 칸을 사용하며, 칸의 맡은 단서, 흐려짐과 사라짐 시각, 표시 상태를 바꾼다.
        /// </summary>
        private void SyncSlot(int i, float now)
        {
            ClueInventory inventory = _director.Inventory;
            string flag = _flags[i];
            MemoryFragment f = inventory.ClueFragment(flag);
            bool gone = f != null ? !f.Collected : !inventory.IsMade(flag);
            if (gone || (_vanishAt[i] >= 0f && now - _vanishAt[i] >= _vanishSeconds))
            {
                Clear(i);
                return;
            }
            if (_vanishAt[i] < 0f && inventory.IsCombinedAway(flag)) _vanishAt[i] = now;
            else if (_usedAt[i] < 0f && inventory.IsConsumed(flag)) _usedAt[i] = now;
        }

        /// <summary>
        /// 한쪽의 이름을 칸 순서대로 위에서부터 쌓아 목표 세로 자리를 정하고, 칸 높이를 글 높이에 맞춘다. 쪽의 맨 위는 그 쪽 첫 칸의 놓인 자리다.
        /// left(왼쪽인지), 칸의 앵커와 놓인 자리, 글 높이와 크기 배율, _rowGap을 사용하며, 칸 크기와 _targetY를 바꾼다.
        /// </summary>
        private void Stack(bool left)
        {
            float y = float.NaN;
            for (int i = 0; i < _slots.Length; i++)
            {
                RectTransform rt = _slots[i].rectTransform;
                if ((rt.anchorMin.x < 0.5f) != left) continue;
                if (float.IsNaN(y)) y = _homes[i].y;
                if (_flags[i] == null) continue;
                float height = _slots[i].preferredHeight;
                if (!Mathf.Approximately(rt.sizeDelta.y, height)) rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
                _targetY[i] = y;
                // 고른 이름은 키워 그리므로 그만큼 아래 이름을 더 내린다.
                y -= height * rt.localScale.y + _rowGap;
            }
        }

        /// <summary>
        /// 칸의 이름을 주운 자리에서 떠다닐 자리로 옮기고 그 둘레를 흔들며, 색과 투명도, 크기를 지금 상태에 맞춘다.
        /// i(칸 번호), now와 움직임·색·고르기 설정값, 구슬 색을 사용하며, 칸의 자리, 색, 크기를 바꾼다.
        /// </summary>
        private void DrawSlot(int i, float now)
        {
            float k = Mathf.SmoothStep(0f, 1f, (now - _shownAt[i]) / _appearSeconds);
            // 칸마다 박자를 어긋나게 해 함께 움직이지 않게 한다. 좌우는 제자리에서 안쪽으로만 흘러가 화면 밖으로 나가지 않는다.
            float w = (now / _swaySeconds) * Mathf.PI * 2f + i * 1.7f;
            float inward = _slots[i].rectTransform.anchorMin.x < 0.5f ? 1f : -1f;
            Vector2 drift = new Vector2((0.5f - 0.5f * Mathf.Cos(w)) * _swayX * inward, Mathf.Sin(w * 1.3f + i) * _swayY);
            float shake = _flags[i] == _shakeFlag ? Mathf.Clamp01(1f - (now - _shakeAt) / _shakeSeconds) : 0f;
            drift.x += Mathf.Sin(shake * Mathf.PI * 8f) * _shakeDistance * shake;
            _slots[i].rectTransform.anchoredPosition = Vector2.Lerp(_from[i], new Vector2(_homes[i].x, _y[i]) + drift, k);

            bool held = _browsing && _held != null && _flags[i] == _held;
            bool selected = _browsing && _flags[i] == _selected && !held;
            Color c = NameColor(_flags[i]);
            if (_usedAt[i] >= 0f) c = Color.Lerp(c, _usedColor, Mathf.Clamp01((now - _usedAt[i]) / _colorSeconds));
            if (_browsing && !selected && !held) c.a *= _otherAlpha;
            c.a *= k;
            if (_vanishAt[i] >= 0f) c.a *= 1f - Mathf.Clamp01((now - _vanishAt[i]) / _vanishSeconds);
            _slots[i].color = c;
            // 합치려고 든 이름은 밝게 남아 천천히 맥동한다.
            float scale = selected ? _selectedScale : held ? 1f + _heldPulse * (0.5f + 0.5f * Mathf.Sin(now * Mathf.PI * 2f)) : 1f;
            _slots[i].rectTransform.localScale = Vector3.one * scale;
        }

        /// <summary>
        /// 문으로 날아가는 이름을 그린다. 출발 자리에서 문 자리로 가며 작아지고 투명해지고, 다 날아가면 알린 뒤 흐린 이름으로 제자리에 돌아오게 한다.
        /// now와 날아가기 상태, 설정값을 사용하며, 칸의 자리, 색, 크기와 날아가기 상태, 다시 나타나기 시작 시각과 자리를 바꾼다.
        /// </summary>
        private void DrawFlight(float now)
        {
            int i = _flySlot;
            float t = Mathf.Clamp01((now - _flyAt) / _flySeconds);
            float e = t * t;
            RectTransform rt = _slots[i].rectTransform;
            rt.anchoredPosition = Vector2.Lerp(_flyFrom, _flyTo, e);
            rt.localScale = Vector3.one * Mathf.Lerp(1f, _flyEndScale, e);
            Color c = NameColor(_flags[i]);
            c.a *= 1f - Mathf.SmoothStep(0.6f, 1f, t);
            _slots[i].color = c;
            if (t < 1f) return;
            _flySlot = -1;
            // 문에 닿은 자리에서 다시 나타나 흐린 이름으로 제자리에 돌아온다.
            _from[i] = _flyTo;
            _shownAt[i] = now;
            Action done = _flyDone;
            _flyDone = null;
            done?.Invoke();
        }

        /// <summary>
        /// 단서 이름을 월드 위치(문)로 날려 작아지며 사라지게 하고, 다 날아가면 done을 부른다. 띄우지 않은 단서면 done을 바로 부른다.
        /// flag, world(문 가운데 월드 위치), done을 사용하며, 날아가기 상태를 바꾼다.
        /// </summary>
        public void FlyInto(string flag, Vector3 world, Action done)
        {
            int slot = Array.IndexOf(_flags, flag);
            if (slot < 0)
            {
                done?.Invoke();
                return;
            }
            _flySlot = slot;
            _flyFrom = _slots[slot].rectTransform.anchoredPosition;
            _flyTo = WorldToSlot(_slots[slot].rectTransform, world);
            _flyAt = Time.unscaledTime;
            _flyDone = done;
        }

        /// <summary>
        /// 단서 이름의 색을 정한다. 그 단서 구슬의 색을 _nameWhiten만큼 흰색 쪽으로 섞고 진하기를 _nameAlpha로 둔다.
        /// flag와 디렉터의 단서 칸, 색 설정값을 사용하며, 이름 색을 반환한다.
        /// </summary>
        public Color NameColor(string flag)
        {
            Color c = Color.Lerp(_director.Inventory.ClueColor(flag), Color.white, _nameWhiten);
            c.a = _nameAlpha;
            return c;
        }

        /// <summary>
        /// 고를 수 있는 단서를 칸 순서대로 모은다. 아직 쓰지 않았고 사라지는 중이 아닌 단서만 넣는다.
        /// 칸이 맡은 단서와 디렉터의 단서 칸을 사용하며, 다시 채운 목록을 반환한다.
        /// </summary>
        public IReadOnlyList<string> Selectable()
        {
            _selectable.Clear();
            ClueInventory inventory = _director.Inventory;
            for (int i = 0; i < _flags.Length; i++)
            {
                string flag = _flags[i];
                if (flag == null || _vanishAt[i] >= 0f || inventory.IsConsumed(flag)) continue;
                _selectable.Add(flag);
            }
            return _selectable;
        }

        /// <summary>
        /// 단서 이름 칸의 RectTransform을 찾는다. 조합 화면이 구슬을 이 자리에서 날려 보낼 때와 마우스로 고를 때 쓴다.
        /// flag를 사용하며, 칸의 RectTransform을 반환하고 띄우지 않은 단서면 null을 반환한다.
        /// </summary>
        public RectTransform RectOf(string flag)
        {
            int slot = Array.IndexOf(_flags, flag);
            return slot >= 0 ? _slots[slot].rectTransform : null;
        }

        /// <summary>
        /// 고르는 중인지와 고른 단서, 합치려고 든 단서를 정한다. 고르는 동안에는 다른 화면 조건과 관계없이 이름을 보인다.
        /// browsing, selected, held(없으면 null)를 사용하며, 강조 상태를 바꾼다.
        /// </summary>
        public void SetBrowse(bool browsing, string selected, string held)
        {
            _browsing = browsing;
            _selected = selected;
            _held = held;
        }

        /// <summary>
        /// 단서 이름을 좌우로 흔들어 지금은 쓸 수 없다고 알린다.
        /// flag를 사용하며, 흔들 단서와 시각을 바꾼다.
        /// </summary>
        public void Shake(string flag)
        {
            _shakeFlag = flag;
            _shakeAt = Time.unscaledTime;
        }

        /// <summary>
        /// 칸을 비우고 놓인 자리로 되돌린다.
        /// i(칸 번호)를 사용하며, 칸의 맡은 단서, 글, 표시 상태, 자리, 크기를 바꾼다.
        /// </summary>
        private void Clear(int i)
        {
            if (i == _flySlot) _flySlot = -1;
            _flags[i] = null;
            _slots[i].enabled = false;
            _slots[i].text = "";
            _slots[i].rectTransform.anchoredPosition = _homes[i];
            _slots[i].rectTransform.localScale = Vector3.one;
        }

        /// <summary>
        /// 미로 속 월드 위치를 글 칸 부모 기준 anchoredPosition으로 바꾼다. 미로 카메라의 화면 비율 위치를 최상위 캔버스 위에 그대로 옮긴다.
        /// slot(글 칸), world(월드 위치), _camera와 최상위 캔버스 크기를 사용하며, 글 칸의 anchoredPosition 값을 반환한다.
        /// </summary>
        private Vector2 WorldToSlot(RectTransform slot, Vector3 world)
        {
            Vector2 viewport = _camera.WorldToViewportPoint(world);
            RectTransform root = (RectTransform)slot.GetComponentInParent<Canvas>().rootCanvas.transform;
            Rect r = root.rect;
            Vector3 point = root.TransformPoint(new Vector3(r.x + r.width * viewport.x, r.y + r.height * viewport.y, 0f));
            RectTransform parent = (RectTransform)slot.parent;
            Vector2 local = parent.InverseTransformPoint(point);
            // anchoredPosition은 앵커 기준이므로 부모 안에서의 앵커 자리를 뺀다.
            Vector2 anchor = Vector2.Lerp(slot.anchorMin, slot.anchorMax, 0.5f);
            Vector2 anchorPos = parent.rect.min + Vector2.Scale(parent.rect.size, anchor);
            return local - anchorPos;
        }
    }
}
