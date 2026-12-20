using System;

using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 책상에 앉은 1인칭 상담실 화면.
    /// 마우스 위치에 따라 레이어를 조금씩 움직이고, 창밖 우주를 천천히 흘리고, 호출받은 손님이 들어와 앉는 모습을 보여 준다.
    /// 시작 대화 중의 카메라 자리와, 거짓말 순간에 주변이 어두워지는 연출, 눈으로 들어갈 때의 목표 자리를 GameFlow에 알려 준다.
    /// </summary>
    public class DeskView : MonoBehaviour
    {
        /// <summary>마우스를 따라 움직이는 레이어 하나. 가까운 것일수록 비중을 크게 준다.</summary>
        [Serializable]
        private class ParallaxLayer
        {
            [SerializeField] private Transform _target;
            [Tooltip("움직이는 비중 (0이면 고정, 1이면 최대 이동량만큼)")]
            [SerializeField, Range(0f, 1f)] private float _weight = 0.5f;

            [NonSerialized] private Vector3 _base;
            [NonSerialized] private bool _saved;

            /// <summary>
            /// 씬에 놓인 위치를 기준으로 레이어를 옮긴다.
            /// shift(최대 이동량이 곱해진 이동값)와 _weight를 사용하며, _target의 localPosition을 바꾼다.
            /// </summary>
            public void Apply(Vector2 shift)
            {
                if (_target == null) return;
                if (!_saved) { _base = _target.localPosition; _saved = true; }
                _target.localPosition = _base + (Vector3)(shift * _weight);
            }
        }

        /// <summary>마우스로 가리키고 고를 수 있는 대상과 그 영역.</summary>
        [Serializable]
        private class Hotspot
        {
            [SerializeField] private FieldInteractable _target;
            [Tooltip("마우스가 이 그림 영역 안에 있으면 대상을 가리킨 것으로 본다")]
            [SerializeField] private Renderer _area;

            public FieldInteractable Target => _target;

            /// <summary>
            /// 마우스 광선이 대상 그림 면에서 영역 안을 지나는지 확인한다.
            /// ray를 사용하며, 영역 안이면 true를 반환한다.
            /// </summary>
            public bool Contains(Ray ray)
            {
                if (_area == null || Mathf.Approximately(ray.direction.z, 0f)) return false;
                Bounds b = _area.bounds;
                // 원근 카메라에서는 그림마다 깊이가 달라 그 그림의 면에서 마우스 자리를 잰다.
                Vector3 p = ray.GetPoint((b.center.z - ray.origin.z) / ray.direction.z);
                return p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y && p.y <= b.max.y;
            }
        }

        [Header("연결")]
        [Tooltip("마우스 위치를 월드 좌표로 바꿀 카메라")]
        [SerializeField] private Camera _camera;

        [Header("원근 카메라")]
        [Tooltip("지정하면 책상 화면이 보이는 동안 메인 카메라가 이 카메라의 위치, 시야각, 배경, 후처리를 따른다. Camera 컴포넌트는 꺼 둔다. 비우면 원래 카메라 그대로다")]
        [SerializeField] private Camera _viewCamera;
        [Tooltip("책상 화면 카메라가 쓸 렌더러 번호 (Render Pipeline Asset의 렌더러 목록 순서)")]
        [SerializeField] private int _viewRendererIndex = 1;
        [Tooltip("원근 카메라일 때 마우스가 화면 끝에 있으면 카메라가 옮겨 가는 거리 (가로, 세로). 이때 패럴랙스 레이어는 움직이지 않는다")]
        [SerializeField] private Vector2 _viewCameraShift = new Vector2(0.15f, 0.08f);

        [Header("패럴랙스")]
        [SerializeField] private ParallaxLayer[] _layers = new ParallaxLayer[0];
        [Tooltip("마우스가 화면 끝에 있을 때 비중 1인 레이어가 움직이는 거리 (가로, 세로)")]
        [SerializeField] private Vector2 _maxShift = new Vector2(0.4f, 0.2f);
        [Tooltip("마우스를 따라가는 빠르기 (클수록 바로 따라감)")]
        [SerializeField] private float _followSpeed = 4f;

        [Header("창밖 우주")]
        [Tooltip("왼쪽으로 흐르는 별 묶음. 같은 그림 두 장을 가로로 이어 붙여 둔다")]
        [SerializeField] private Transform _spaceDrift;
        [Tooltip("초당 흐르는 거리")]
        [SerializeField] private float _driftSpeed = 0.08f;
        [Tooltip("별 그림 한 장의 가로 길이. 이만큼 흐르면 처음 자리로 돌아간다")]
        [SerializeField] private float _driftWrap = 8.667f;

        [Header("손님")]
        [Tooltip("호출하면 들어와 맞은편에 앉는 사람. 이 오브젝트 위치를 얼굴 자리로 쓴다")]
        [SerializeField] private Client _guest;
        [Tooltip("맞은편에 앉은 손님 그림")]
        [SerializeField] private SpriteRenderer _guestSprite;
        [Tooltip("손님 그림의 눈 자리. 미로로 들어갈 때 이곳으로 줌인한다")]
        [SerializeField] private Transform _guestEye;

        [Header("손님 표정")]
        [SerializeField] private Sprite _neutralFace;
        [SerializeField] private Sprite _relievedFace;
        [SerializeField] private Sprite _sadFace;
        private bool _hasExpressions;

        [Header("입장과 퇴장")]
        [Tooltip("들어올 때 출발하는 자리 (앉은 자리 기준, 문 쪽)")]
        [SerializeField] private Vector3 _enterOffset = new Vector3(2.5f, 0f, 0f);
        [Tooltip("들어와 앉기까지 걸리는 시간 (초)")]
        [SerializeField] private float _enterDuration = 0.8f;

        [Header("주인공의 생각")]
        [Tooltip("대화 칸에 주인공의 생각이나 혼잣말이 떠 있는 동안 손님 그림의 밝기 (1이면 그대로)")]
        [SerializeField, Range(0f, 1f)] private float _thoughtBrightness = 0.45f;
        [Tooltip("손님 그림이 어두워지고 밝아지는 데 걸리는 시간 (초)")]
        [SerializeField] private float _thoughtFadeSeconds = 0.2f;

        [Header("대화 카메라")]
        [Tooltip("시작 대화 중 카메라 자리 (책상 화면 기준). 손님 얼굴이 대화 칸 위에 오게 맞춘다")]
        [SerializeField] private Vector2 _talkCamOffset = new Vector2(0f, -0.4f);
        [Tooltip("시작 대화 중 카메라 크기 (orthographicSize)")]
        [SerializeField] private float _talkCamSize = 4.5f;
        [Tooltip("시작 대화로 넘어갈 때와 대화 중 카메라가 대화 자리로 다가가는 빠르기. 클수록 빨리 붙는다")]
        [SerializeField] private float _talkCamFollowSpeed = 6f;

        [Header("거짓말 순간")]
        [Tooltip("주변을 어둡게 하는 그림. 가운데가 비어 있고 가장자리가 검다")]
        [SerializeField] private SpriteRenderer _vignette;
        [Tooltip("가장 어두워졌을 때의 불투명도")]
        [SerializeField, Range(0f, 1f)] private float _slowDarkness = 0.85f;
        [Tooltip("다 어두워지기까지 걸리는 시간 (초)")]
        [SerializeField] private float _slowDarkenSeconds = 1.5f;
        [Tooltip("얼굴로 다가가 멈추는 카메라 크기 (orthographicSize)")]
        [SerializeField] private float _slowPushSize = 3.4f;
        [Tooltip("얼굴로 다가가는 데 걸리는 시간 (초)")]
        [SerializeField] private float _slowPushSeconds = 4f;
        [Tooltip("눈으로 들어갈 때 마지막 카메라 크기 (orthographicSize)")]
        [SerializeField] private float _diveSize = 0.12f;

        [Header("고를 수 있는 것")]
        [Tooltip("앞에 있을수록 먼저 고른다. 마우스로 가리킨 것이 없으면 쓸 수 있는 첫 대상을 고른다")]
        [SerializeField] private Hotspot[] _hotspots = new Hotspot[0];

        private Vector2 _look;
        private Vector3 _driftBase;
        private Vector3 _guestBase;
        private Color _guestColor;
        private Color _vignetteColor;
        private bool _guestInit;
        private bool _guestWasPresent;
        private bool _seatedPending;
        // 손님이 나가는 중인지와 다 나갔다는 알림 대기 추가
        private bool _guestLeaving;
        private bool _leftPending;
        private float _guestT = 1f;
        private float _lieT;
        private float _guestBrightness = 1f;

        public Camera ViewCamera => _viewCamera;
        public int ViewRendererIndex => _viewRendererIndex;
        /// <summary>원근 카메라가 마우스 시선을 따라 템플릿 자리에서 옮겨 갈 거리 (카메라 기준 가로, 세로)</summary>
        public Vector3 ViewCameraOffset => Vector2.Scale(_look, _viewCameraShift);
        public Vector3 TalkCamPosition => transform.position + (Vector3)_talkCamOffset;
        public float TalkCamSize => _talkCamSize;
        public float TalkCamFollowSpeed => _talkCamFollowSpeed;
        public Vector3 FacePosition => _guest.transform.position;
        public Vector3 GuestEyePosition => _guestEye.position;
        public float DiveSize => _diveSize;

        /// <summary>거짓말 순간 연출이 얼굴로 얼마나 다가갔는지 (0~1)</summary>
        public float LiePush => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_lieT / Mathf.Max(0.01f, _slowPushSeconds)));
        public float SlowPushSize => _slowPushSize;
        /// <summary>손님이 방을 나가는 중이거나, 다 나갔는데 아직 혼자 남은 시간이 시작되지 않았는지</summary>
        public bool GuestLeaving => _guestLeaving || _leftPending;

        private bool GuestSeated => _guestT >= 1f;

        void Start()
        {
            if (_spaceDrift != null) _driftBase = _spaceDrift.localPosition;
            _hasExpressions = _neutralFace != null && _guestSprite.sprite == _neutralFace;
            _guestBase = _guestSprite.transform.localPosition;
            _guestColor = _guestSprite.color;
            if (_vignette != null)
            {
                _vignetteColor = _vignette.color;
                SetVignette(0f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            UpdateParallax(dt);
            if (_spaceDrift != null)
            {
                float wrap = Mathf.Max(0.01f, _driftWrap);
                _spaceDrift.localPosition = _driftBase + Vector3.left * Mathf.Repeat(Time.time * _driftSpeed, wrap);
            }
            UpdateGuest(dt);
        }

        /// <summary>
        /// 지금 고를 대상을 정한다. 마우스로 가리킨 대상이 있으면 그것을, 없으면 쓸 수 있는 첫 대상을 고른다.
        /// 마우스 위치와 _hotspots를 사용하며, 고른 대상(없으면 null)을 반환하고 가리킨 대상을 이번 프레임에 눌렀는지 clicked로 알린다.
        /// </summary>
        public FieldInteractable Pick(out bool clicked)
        {
            clicked = false;
            Mouse mouse = Mouse.current;
            if (mouse != null && _camera != null)
            {
                Ray ray = MouseRay(mouse);
                foreach (Hotspot h in _hotspots)
                {
                    if (!CanPick(h.Target) || !h.Contains(ray)) continue;
                    clicked = mouse.leftButton.wasPressedThisFrame;
                    return h.Target;
                }
            }
            foreach (Hotspot h in _hotspots)
                if (CanPick(h.Target)) return h.Target;
            return null;
        }

        /// <summary>
        /// 손님이 막 자리에 앉았으면 그 손님을 한 번만 돌려준다.
        /// _seatedPending을 사용하며, 앉은 손님(없으면 null)을 반환하고 대기 표시를 지운다.
        /// </summary>
        public Client TakeSeatedGuest()
        {
            if (!_seatedPending) return null;
            _seatedPending = false;
            return _guest;
        }

        // 손님이 다 나갔는지 알려 주는 메서드 추가
        /// <summary>
        /// 손님이 방을 다 나갔으면 그 손님을 한 번만 돌려준다.
        /// _leftPending을 사용하며, 나간 손님(없으면 null)을 반환하고 대기 표시를 지운다.
        /// </summary>
        public Client TakeLeftGuest()
        {
            if (!_leftPending) return null;
            _leftPending = false;
            return _guest;
        }

        /// <summary>
        /// 거짓말 순간 연출을 한 프레임 진행하거나 되돌린다. 켜져 있으면 주변이 서서히 어두워지고, 꺼지면 바로 밝아진다.
        /// on, dt, _slowDarkness, _slowDarkenSeconds를 사용하며, _lieT와 어둠 그림의 투명도를 바꾼다.
        /// </summary>
        public void UpdateLieMoment(bool on, float dt)
        {
            _lieT = on ? _lieT + dt : 0f;
            float dark = on ? Mathf.Clamp01(_lieT / Mathf.Max(0.01f, _slowDarkenSeconds)) * _slowDarkness : 0f;
            SetVignette(dark);
        }

        /// <summary>
        /// 대사에서 변경한 emotion과 현재 손님의 기본 그림이 일치하는 표정 세트를 사용한다.
        /// 해당 손님의 그림만 교체하며 별도 퇴장 그림이나 다른 손님은 그대로 둔다.
        /// </summary>
        public void ShowExpression(ClientEmotion? emotion)
        {
            if (!_hasExpressions || !emotion.HasValue) return;
            Sprite face = emotion.Value switch
            {
                ClientEmotion.Relieved => _relievedFace,
                ClientEmotion.Sad or ClientEmotion.Anxious => _sadFace,
                _ => _neutralFace
            };
            if (face != null && _guestSprite.sprite != face) _guestSprite.sprite = face;
        }

        /// <summary>
        /// 주인공의 생각이 대화 칸에 떠 있는지에 맞춰 손님 그림의 밝기를 옮긴다. 생각 중이면 어두워지고, 아니면 원래 밝기로 돌아온다.
        /// thinking, dt, _thoughtBrightness, _thoughtFadeSeconds를 사용하며, _guestBrightness를 바꾼다.
        /// </summary>
        public void UpdateThought(bool thinking, float dt)
        {
            float target = thinking ? _thoughtBrightness : 1f;
            float speed = (1f - _thoughtBrightness) / Mathf.Max(0.01f, _thoughtFadeSeconds);
            _guestBrightness = Mathf.MoveTowards(_guestBrightness, target, speed * dt);
        }

        /// <summary>
        /// 어둠 그림의 불투명도를 정한다.
        /// alpha를 사용하며, _vignette의 색을 바꾼다.
        /// </summary>
        private void SetVignette(float alpha)
        {
            if (_vignette == null) return;
            Color c = _vignetteColor;
            c.a = alpha;
            if (_vignette.color != c) _vignette.color = c;
        }

        /// <summary>
        /// 대상을 지금 고를 수 있는지 확인한다. 들어오는 중인 손님은 앉을 때까지, 상담이 끝난 손님은 더는 고를 수 없다.
        /// target과 손님 등장 상태, 상담이 끝났는지를 사용하며, 고를 수 있으면 true를 반환한다.
        /// </summary>
        private bool CanPick(FieldInteractable target)
        {
            if (target == null || !target.Available) return false;
            if (target is Client client && client.Resolved) return false;
            return target != _guest || GuestSeated;
        }

        /// <summary>
        /// 마우스의 화면 위치에서 카메라가 보는 방향으로 나가는 광선을 만든다. 카메라가 낮은 해상도 텍스처에 그려도 화면 비율로 계산한다.
        /// mouse와 _camera를 사용하며, 월드 광선을 반환한다.
        /// </summary>
        private Ray MouseRay(Mouse mouse)
        {
            // 창 전체가 아니라 게임을 그리는 16:9 칸 기준으로 마우스 자리를 잰다.
            Vector2 f = CameraAspectFit.ScreenToFrame01(mouse.position.ReadValue());
            return _camera.ViewportPointToRay(new Vector3(f.x, f.y, 0f));
        }

        /// <summary>
        /// 마우스 위치를 따라 시선 값을 부드럽게 옮기고 레이어마다 비중만큼 움직인다. 원근 카메라를 쓰면 레이어는 놓인 자리에 둔다.
        /// dt, 마우스 위치, _maxShift, _followSpeed, _viewCamera를 사용하며, _look과 각 레이어 위치를 바꾼다.
        /// </summary>
        private void UpdateParallax(float dt)
        {
            Vector2 target = Vector2.zero;
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                // 둘러보는 정도도 16:9 칸 가장자리를 끝으로 잰다.
                Vector2 f = CameraAspectFit.ScreenToFrame01(mouse.position.ReadValue());
                target.x = Mathf.Clamp(f.x * 2f - 1f, -1f, 1f);
                target.y = Mathf.Clamp(f.y * 2f - 1f, -1f, 1f);
            }
            _look = Vector2.Lerp(_look, target, 1f - Mathf.Exp(-_followSpeed * dt));
            // 고개를 돌린 쪽의 반대로 장면이 밀리므로 부호를 뒤집는다.
            // 원근 카메라를 쓰면 카메라가 시선을 따라 움직이므로 레이어는 놓인 자리에 둔다.
            Vector2 shift = _viewCamera != null ? Vector2.zero : -Vector2.Scale(_look, _maxShift);
            foreach (ParallaxLayer layer in _layers) layer.Apply(shift);
        }

        /// <summary>
        /// 손님이 방에 있는지에 맞춰 그림을 켜고, 막 들어왔으면 문 쪽에서 자리로 옮기며 서서히 보이게 한다.
        /// 방을 떠나면 들어올 때의 거리와 시간을 거꾸로 써서 문 쪽으로 밀려나며 사라지고, 다 사라지면 나감 대기 표시를 켠다. 손님이 지정되지 않은 씬이면 그림을 끈다.
        /// dt, _guest.Present, _enterOffset, _enterDuration, _guestBrightness를 사용하며, 손님 그림의 위치와 색, _guestT, 앉음·나감 대기 표시를 바꾼다.
        /// </summary>
        private void UpdateGuest(float dt)
        {
            // 손님 없이 혼자 있는 방에서는 손님 그림을 끄고 더 다루지 않는다.
            if (_guest == null)
            {
                if (_guestSprite.enabled) _guestSprite.enabled = false;
                return;
            }
            bool present = _guest.Present;
            // 첫 프레임에는 이미 앉아 있던 손님을 들어오는 중으로 보지 않는다.
            if (!_guestInit) { _guestInit = true; _guestWasPresent = present; }
            if (present && !_guestWasPresent)
            {
                _guestT = 0f;
                _guestLeaving = false;
                // 손님이 들어오기 시작하면 옷 스치고 의자에 앉는 소리를 낸다.
                GameSound.Play(SoundCue.ChairSit);
            }
            // 손님이 방을 떠나면 나가는 연출을 시작하도록 추가
            if (!present && _guestWasPresent) _guestLeaving = true;
            _guestWasPresent = present;

            // 나가는 동안에도 그림을 보이도록 조건 추가
            bool visible = present || _guestLeaving;
            if (_guestSprite.enabled != visible) _guestSprite.enabled = visible;
            if (!visible) return;
            if (_guestLeaving)
            {
                // 들어올 때의 시간을 거꾸로 써서 문 쪽으로 밀려나며 사라지는 처리 추가
                _guestT = Mathf.Max(0f, _guestT - dt / Mathf.Max(0.01f, _enterDuration));
                if (_guestT <= 0f)
                {
                    _guestLeaving = false;
                    _leftPending = true;
                    _guestSprite.enabled = false;
                    return;
                }
            }
            else if (_guestT < 1f)
            {
                _guestT = Mathf.Min(1f, _guestT + dt / Mathf.Max(0.01f, _enterDuration));
                if (_guestT >= 1f) _seatedPending = true;
            }
            float e = Mathf.SmoothStep(0f, 1f, _guestT);
            _guestSprite.transform.localPosition = _guestBase + _enterOffset * (1f - e);
            Color c = _guestColor;
            // 주인공의 생각이 떠 있는 동안에는 손님 그림을 어둡게 한다.
            c.r *= _guestBrightness;
            c.g *= _guestBrightness;
            c.b *= _guestBrightness;
            c.a *= e;
            _guestSprite.color = c;
        }
    }
}
