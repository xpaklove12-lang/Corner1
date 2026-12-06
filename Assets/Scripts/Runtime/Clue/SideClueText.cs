using System;
using System.Collections.Generic;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 주운 파편 이름을 눈의 흰자 둘레에 띄워 기울인 채 천천히 떠다니게 한다. 글 칸은 씬에 미리 만들어 둔 TextMeshPro이고, 주운 순서대로 왼쪽과 오른쪽 눈꼬리 둘레에 번갈아 놓이고, 같은 쪽에서는 위쪽과 아래쪽 가장자리에 엇갈려 놓인다.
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
        [Tooltip("흰자를 그리는 눈. 이름이 이 눈의 흰자 둘레에 놓인다. 비우면 이름은 칸이 놓인 자리에서 떠다니기만 한다")]
        [SerializeField] private EyeVisual _eye;
        [SerializeField] private CanvasGroup _group;
        [Tooltip("이름 칸. 주운 순서대로 앞에서부터 쓴다. 가운데를 기준(피벗 0.5, 0.5)으로 놓이고 기울어진다")]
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

        [Header("흰자 둘레")]
        [Tooltip("흰자 가장자리에서 바깥쪽으로 떨어진 거리(픽셀)")]
        [SerializeField, Min(0f)] private float _ringOffset = 100f;
        [Tooltip("위쪽 가장자리에서 둘째 이름마다 바깥으로 더 띄우는 거리(픽셀). 이웃한 이름이 겹치지 않게 엇갈리게 한다")]
        [SerializeField, Min(0f)] private float _ringStagger = 70f;
        [Tooltip("눈꼬리 끝에서 첫 이름까지 비워 두는 비율(0은 눈꼬리 끝, 1은 반대쪽 끝)")]
        [SerializeField, Range(0f, 0.4f)] private float _edgeMargin = 0.04f;
        [Tooltip("같은 쪽에서 다음 이름이 가장자리를 따라 눈 안쪽으로 떨어진 비율")]
        [SerializeField, Range(0.01f, 0.3f)] private float _edgeStep = 0.09f;
        [Tooltip("이름이 화면 가장자리에서 떨어져 있어야 하는 거리(픽셀). 기울어진 이름이 화면 밖으로 나가지 않게 한다")]
        [SerializeField, Min(0f)] private float _screenMargin = 40f;
        [Tooltip("화면 아래 가장자리에서 더 떨어져 있어야 하는 거리(픽셀). 아래쪽에 조작 안내 글이 있거나 화면 틀이 가리는 만큼 둔다")]
        [SerializeField, Min(0f)] private float _bottomMargin = 110f;
        [Tooltip("가장자리 방향에 맞춰 기울어지는 최대 각도(도)")]
        [SerializeField, Min(0f)] private float _tiltMax = 35f;
        [Tooltip("떠다니며 기울기가 흔들리는 폭(도)")]
        [SerializeField, Min(0f)] private float _tiltSway = 3f;
        [Tooltip("이름이 사라지거나 생겨 자리가 바뀔 때 새 자리로 따라가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _slideSeconds = 0.2f;

        [Header("움직임")]
        [Tooltip("주운 자리에서 떠다닐 자리까지 흘러가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _appearSeconds = 1.5f;
        [Tooltip("합쳐진 단서 이름이 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _vanishSeconds = 0.8f;
        [Tooltip("제자리에서 흰자 바깥쪽으로 흘러가는 폭(픽셀)")]
        [SerializeField, Min(0f)] private float _swayX = 60f;
        [Tooltip("가장자리 방향으로 떠다니는 폭(픽셀)")]
        [SerializeField, Min(0f)] private float _swayY = 6f;
        [Tooltip("바깥쪽으로 한 번 흘러갔다 돌아오는 시간(초)")]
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
        // 칸마다 지금 자리와 기울기, 목표 자리와 기울기, 위쪽 가장자리에 놓였는지
        private Vector2[] _cur;
        private Vector2[] _target;
        private float[] _angle;
        private float[] _targetAngle;
        private bool[] _upper;
        // 문으로 날아가는 칸, 출발 자리, 도착 자리, 시작 시각, 다 날아간 뒤 부를 일
        private int _flySlot = -1;
        private Vector2 _flyFrom;
        private Vector2 _flyTo;
        private float _flyAt;
        private Action _flyDone;
        private bool _subscribed;
        // 흰자 둘레 점(칸 부모 기준)과 그 점을 모은 프레임
        private readonly List<Vector2> _eyePoly = new List<Vector2>();
        private int _eyePolyFrame = -1;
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
            _cur = new Vector2[n];
            _target = new Vector2[n];
            _angle = new float[n];
            _targetAngle = new float[n];
            _upper = new bool[n];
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
            Place();
            float follow = 1f - Mathf.Exp(-Time.unscaledDeltaTime / _slideSeconds);
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_flags[i] == null) continue;
                bool fresh = float.IsNaN(_cur[i].x);
                _cur[i] = fresh ? _target[i] : Vector2.Lerp(_cur[i], _target[i], follow);
                _angle[i] = fresh ? _targetAngle[i] : Mathf.Lerp(_angle[i], _targetAngle[i], follow);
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
            // 처음 자리는 다음 배치에서 정해지므로 그 자리로 바로 놓아 미끄러지지 않게 한다.
            _cur[slot] = new Vector2(float.NaN, 0f);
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
        /// 띄운 이름을 주운 순서대로 왼쪽과 오른쪽 눈꼬리 둘레에 번갈아 놓을 목표 자리와 기울기를 정하고, 칸 높이를 글 높이에 맞춘다.
        /// 같은 쪽에서는 첫 이름과 셋째 이후는 위쪽 가장자리에, 둘째는 아래쪽 가장자리에 놓고 눈꼬리에서 눈 안쪽으로 _edgeStep 단위로 떨어뜨린다.
        /// 눈의 흰자 가장자리와 _ringOffset, _edgeMargin, _tiltMax를 사용하며, 칸 크기와 _target, _targetAngle, _upper를 바꾼다. 눈이 없으면 칸이 놓인 자리를 목표로 한다.
        /// </summary>
        private void Place()
        {
            int order = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_flags[i] == null) continue;
                RectTransform rt = _slots[i].rectTransform;
                float height = _slots[i].preferredHeight;
                if (!Mathf.Approximately(rt.sizeDelta.y, height)) rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
                bool left = order % 2 == 0;
                int row = order / 2;
                // 아래쪽에는 자리가 좁아 쪽마다 눈꼬리에 가까운 한 줄만 쓰고, 나머지는 위쪽 가장자리에 넓게 놓는다.
                bool upper = row != 1;
                int upperIndex = row == 0 ? 0 : row - 1;
                order++;
                _upper[i] = upper;
                if (_eye == null)
                {
                    _target[i] = _homes[i];
                    _targetAngle[i] = 0f;
                    continue;
                }
                float along = Mathf.Min(0.5f, _edgeMargin + (upper ? upperIndex * _edgeStep * 2f : _edgeStep));
                float t = left ? along : 1f - along;
                Vector2 point = EdgePoint(rt, t, upper);
                Vector2 tangent = (EdgePoint(rt, Mathf.Min(1f, t + 0.03f), upper) - EdgePoint(rt, Mathf.Max(0f, t - 0.03f), upper)).normalized;
                // 바깥쪽은 눈 가운데에서 멀어지는 쪽의 수직 방향이다.
                Vector2 center = WorldToSlot(rt, _eye.transform.position);
                Vector2 normal = new Vector2(-tangent.y, tangent.x);
                if (Vector2.Dot(normal, point - center) < 0f) normal = -normal;
                _target[i] = KeepOnScreen(rt, point + normal * (_ringOffset + (upper && upperIndex % 2 == 1 ? _ringStagger : 0f)));
                _targetAngle[i] = Mathf.Clamp(Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg, -_tiltMax, _tiltMax);
            }
        }

        /// <summary>
        /// 같은 부모를 쓰는 칸 space를 anchored 자리에 size 크기로 놓았을 때 얼마나 가려지는지 점수로 센다.
        /// 칸을 격자로 나눈 점이 흰자 안에 있으면 eyeWeight점, 다른 이름 안에 있으면 1점, 고른 이름(own) 안에 있으면 3점이고 점수가 낮을수록 좋다.
        /// anchored, size, space(기준 칸), own(고른 단서), eyeWeight(눈을 가리는 정도의 무게)와 눈의 흰자, 띄운 이름들의 자리를 사용하며, 겹친 점수를 반환한다.
        /// </summary>
        public float CoverScore(Vector2 anchored, Vector2 size, RectTransform space, string own, float eyeWeight)
        {
            RectTransform parent = (RectTransform)space.parent;
            Vector2 anchor = Vector2.Lerp(space.anchorMin, space.anchorMax, 0.5f);
            Vector2 center = anchored + parent.rect.min + Vector2.Scale(parent.rect.size, anchor);
            BuildEyePolygon(space, parent);
            float score = 0f;
            for (int ix = 0; ix <= 8; ix++)
                for (int iy = 0; iy <= 4; iy++)
                {
                    Vector2 p = center + new Vector2((ix / 8f - 0.5f) * size.x, (iy / 4f - 0.5f) * size.y);
                    if (InsideEye(p)) score += eyeWeight;
                    for (int i = 0; i < _slots.Length; i++)
                    {
                        if (_flags[i] == null || !_slots[i].enabled) continue;
                        bool isOwn = _flags[i] == own;
                        RectTransform r = _slots[i].rectTransform;
                        Vector3 local = r.InverseTransformPoint(parent.TransformPoint(p));
                        Vector2 half = new Vector2(Mathf.Min(r.sizeDelta.x, _slots[i].renderedWidth), _slots[i].renderedHeight) * 0.5f + (isOwn ? Vector2.zero : new Vector2(6f, 6f));
                        if (Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y) score += isOwn ? 3f : 1f;
                    }
                }
            // 눈꼬리처럼 뾰족한 끝이 칸 안에 들어오는 경우도 센다.
            for (int i = 0; i < _eyePoly.Count; i++)
                if (Mathf.Abs(_eyePoly[i].x - center.x) <= size.x * 0.5f && Mathf.Abs(_eyePoly[i].y - center.y) <= size.y * 0.5f) score += eyeWeight * 4f;
            return score;
        }

        /// <summary>
        /// 흰자 둘레의 점들을 space의 부모 기준 좌표로 모은다. 같은 프레임에는 다시 모으지 않는다.
        /// space, parent와 눈의 흰자를 사용하며, _eyePoly를 바꾼다. 눈이 없으면 비운다.
        /// </summary>
        private void BuildEyePolygon(RectTransform space, RectTransform parent)
        {
            if (_eyePolyFrame == Time.frameCount) return;
            _eyePolyFrame = Time.frameCount;
            _eyePoly.Clear();
            if (_eye == null) return;
            const int STEPS = 24;
            for (int i = 0; i <= STEPS; i++) _eyePoly.Add(ParentLocal(space, parent, _eye.ScleraEdgeWorld(i / (float)STEPS, true)));
            for (int i = STEPS; i >= 0; i--) _eyePoly.Add(ParentLocal(space, parent, _eye.ScleraEdgeWorld(i / (float)STEPS, false)));
        }

        /// <summary>
        /// 점이 모아 둔 흰자 둘레 안에 있는지 판단한다.
        /// p(부모 기준 좌표)와 _eyePoly를 사용하며, 안이면 true를 반환한다.
        /// </summary>
        private bool InsideEye(Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = _eyePoly.Count - 1; i < _eyePoly.Count; j = i++)
                if ((_eyePoly[i].y > p.y) != (_eyePoly[j].y > p.y)
                    && p.x < (_eyePoly[j].x - _eyePoly[i].x) * (p.y - _eyePoly[i].y) / (_eyePoly[j].y - _eyePoly[i].y) + _eyePoly[i].x)
                    inside = !inside;
            return inside;
        }

        /// <summary>
        /// 미로 속 월드 위치를 칸 부모 기준 좌표로 바꾼다. WorldToSlot과 같은 계산에서 앵커 보정만 뺀 값이다.
        /// slot, parent, world와 미로 카메라, 최상위 캔버스 크기를 사용하며, 부모 기준 좌표를 반환한다.
        /// </summary>
        private Vector2 ParentLocal(RectTransform slot, RectTransform parent, Vector3 world)
        {
            Vector2 viewport = _camera.WorldToViewportPoint(world);
            RectTransform root = (RectTransform)slot.GetComponentInParent<Canvas>().rootCanvas.transform;
            Rect r = root.rect;
            Vector3 point = root.TransformPoint(new Vector3(r.x + r.width * viewport.x, r.y + r.height * viewport.y, 0f));
            return parent.InverseTransformPoint(point);
        }

        /// <summary>
        /// 글 칸의 목표 자리가 화면 안에 들어오도록 가장자리에서 _screenMargin만큼 안쪽으로 당긴다.
        /// slot(글 칸), position(글 칸 부모 기준 자리), halfWidth(가로 절반 크기, 이름은 글마다 달라 0), 최상위 캔버스 크기와 글 칸 높이를 사용하며, 당긴 자리를 반환한다.
        /// </summary>
        public Vector2 KeepOnScreen(RectTransform slot, Vector2 position, float halfWidth = 0f)
        {
            RectTransform root = (RectTransform)slot.GetComponentInParent<Canvas>().rootCanvas.transform;
            RectTransform parent = (RectTransform)slot.parent;
            Rect r = root.rect;
            Vector2 anchor = Vector2.Lerp(slot.anchorMin, slot.anchorMax, 0.5f);
            Vector2 anchorPos = parent.rect.min + Vector2.Scale(parent.rect.size, anchor);
            Vector2 min = (Vector2)parent.InverseTransformPoint(root.TransformPoint(r.min)) - anchorPos;
            Vector2 max = (Vector2)parent.InverseTransformPoint(root.TransformPoint(r.max)) - anchorPos;
            // 글 칸 높이의 절반과 여백만큼 안쪽에 둔다. 좌우는 글 폭이 글마다 달라 여백만 둔다.
            float halfHeight = slot.sizeDelta.y * 0.5f;
            position.x = Mathf.Clamp(position.x, min.x + _screenMargin + halfWidth, max.x - _screenMargin - halfWidth);
            position.y = Mathf.Clamp(position.y, min.y + _screenMargin + _bottomMargin + halfHeight, max.y - _screenMargin - halfHeight);
            return position;
        }

        /// <summary>
        /// 흰자 가장자리 위의 한 점을 글 칸 부모 기준 anchoredPosition으로 바꾼다.
        /// slot(글 칸), t(0~1, 왼쪽 눈꼬리에서 오른쪽 눈꼬리), upper(위쪽 가장자리인지)와 눈을 사용하며, 칸 기준 자리를 반환한다.
        /// </summary>
        private Vector2 EdgePoint(RectTransform slot, float t, bool upper) => WorldToSlot(slot, _eye.ScleraEdgeWorld(t, upper));

        /// <summary>
        /// 칸의 이름을 주운 자리에서 떠다닐 자리로 옮기고 그 둘레를 흔들며, 색과 투명도, 크기를 지금 상태에 맞춘다.
        /// i(칸 번호), now와 움직임·색·고르기 설정값, 구슬 색을 사용하며, 칸의 자리, 색, 크기를 바꾼다.
        /// </summary>
        private void DrawSlot(int i, float now)
        {
            float k = Mathf.SmoothStep(0f, 1f, (now - _shownAt[i]) / _appearSeconds);
            // 칸마다 박자를 어긋나게 해 함께 움직이지 않게 한다. 기울어진 방향 기준으로 바깥쪽과 가장자리 방향으로 흘러간다.
            float w = (now / _swaySeconds) * Mathf.PI * 2f + i * 1.7f;
            float angle = _angle[i] + Mathf.Sin(w * 0.8f + i) * _tiltSway;
            Quaternion tilt = Quaternion.Euler(0f, 0f, angle);
            Vector2 along = tilt * Vector3.right;
            Vector2 outward = (Vector2)(tilt * Vector3.up) * (_upper[i] ? 1f : -1f);
            Vector2 drift = outward * ((0.5f - 0.5f * Mathf.Cos(w)) * _swayX) + along * (Mathf.Sin(w * 1.3f + i) * _swayY);
            float shake = _flags[i] == _shakeFlag ? Mathf.Clamp01(1f - (now - _shakeAt) / _shakeSeconds) : 0f;
            drift.x += Mathf.Sin(shake * Mathf.PI * 8f) * _shakeDistance * shake;
            _slots[i].rectTransform.anchoredPosition = Vector2.Lerp(_from[i], _cur[i] + drift, k);
            _slots[i].rectTransform.localRotation = tilt;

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
        /// 단서 이름 글 칸을 찾는다. 곁 설명을 이름의 크기와 기울기에 맞춰 놓을 때 쓴다.
        /// flag를 사용하며, 글 칸을 반환하고 띄우지 않은 단서면 null을 반환한다.
        /// </summary>
        public TMP_Text TextOf(string flag)
        {
            int slot = Array.IndexOf(_flags, flag);
            return slot >= 0 ? _slots[slot] : null;
        }

        /// <summary>
        /// 단서 이름이 흰자 위쪽 가장자리에 놓였는지 알려 준다. 설명을 눈 바깥쪽(위쪽이면 위, 아래쪽이면 아래)에 펼칠 때 쓴다.
        /// flag를 사용하며, 위쪽이면 true를 반환하고 띄우지 않은 단서면 true를 반환한다.
        /// </summary>
        public bool IsUpper(string flag)
        {
            int slot = Array.IndexOf(_flags, flag);
            return slot < 0 || _upper[slot];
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
            _slots[i].rectTransform.localRotation = Quaternion.identity;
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
