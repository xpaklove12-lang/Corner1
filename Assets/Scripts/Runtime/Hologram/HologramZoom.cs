using UnityEngine;
using UnityEngine.Rendering;

namespace EyeMaze
{
    /// <summary>
    /// 모니터 확대의 카메라 움직임을 맡는다. 짧은 암전을 사이에 두고 방 안 화면 자리로 다가가고 돌아오며, 다 다가간 끝에 확대 테두리를 겹친다.
    /// </summary>
    public class HologramZoom
    {
        /// <summary>모니터 확대 단계.</summary>
        private enum Phase
        {
            Closed,
            Opening,
            Open,
            Closing,
        }

        private readonly GameFlow _flow;
        private readonly RectTransform _roomScreen;
        private readonly CanvasGroup _zoomGroup;
        private readonly CanvasGroup _blackGroup;
        // 확대하는 동안 화면 휨을 펴는 후처리 추가
        private readonly Volume _flatVolume;
        private readonly float _dimSeconds;
        private readonly float _blackSeconds;
        private readonly float _brightenSeconds;
        private readonly float _progressBeforeBlack;
        private readonly float _progressAfterBlack;
        private readonly float _zoomScreenFill;
        private readonly float _bezelSeconds;
        private readonly Vector3[] _corners = new Vector3[4];

        private Phase _phase;
        private float _time;
        private Vector3 _camFromPos;
        private float _camFromSize;
        private float _camToSize;
        private Vector3 _fixedPoint;
        // 원근 카메라 확대에 쓰는 원래 투영, 끝 배율, 화면 고정점 추가
        private bool _perspective;
        private Matrix4x4 _baseProjection;
        private float _screenScale;
        private Vector2 _screenFixedPoint;

        /// <summary>확대가 끝나 화면 입력을 받을 수 있는지</summary>
        public bool IsFullyOpen => _phase == Phase.Open;

        /// <summary>어두워짐, 완전 암전, 밝아짐을 합친 한 방향 움직임 시간 (초)</summary>
        private float TotalSeconds => _dimSeconds + _blackSeconds + _brightenSeconds;

        /// <summary>
        /// 카메라, 화면 자리, 검은 막, 암전 시간표와 확대 설정을 받아 만든다.
        /// flow, roomScreen, zoomGroup, blackGroup, flatVolume, 각 구간 시간, 암전 앞뒤 진행, zoomScreenFill, bezelSeconds를 사용하며, 확대 화면과 검은 막을 끈다.
        /// </summary>
        public HologramZoom(GameFlow flow, RectTransform roomScreen, CanvasGroup zoomGroup, CanvasGroup blackGroup, Volume flatVolume,
            float dimSeconds, float blackSeconds, float brightenSeconds, float progressBeforeBlack, float progressAfterBlack,
            float zoomScreenFill, float bezelSeconds)
        {
            _flow = flow;
            _roomScreen = roomScreen;
            _zoomGroup = zoomGroup;
            _blackGroup = blackGroup;
            _flatVolume = flatVolume;
            _dimSeconds = dimSeconds;
            _blackSeconds = blackSeconds;
            _brightenSeconds = brightenSeconds;
            _progressBeforeBlack = progressBeforeBlack;
            _progressAfterBlack = progressAfterBlack;
            _zoomScreenFill = zoomScreenFill;
            _bezelSeconds = bezelSeconds;
            Hide();
        }

        /// <summary>
        /// 지금 카메라 자리에서 모니터로 다가가기 시작한다.
        /// 흐름의 카메라와 _roomScreen을 사용하며, 원근 카메라면 원래 투영, 끝 배율, 화면 고정점을, 아니면 카메라의 출발 자리와 크기, 끝 크기, 확대 고정점을 바꾸고 확대 단계와 확대 화면 켜짐을 바꾼다.
        /// </summary>
        public void Begin()
        {
            Camera cam = _flow.Cam;
            _perspective = !cam.orthographic;
            _roomScreen.GetWorldCorners(_corners);
            if (_perspective) BeginPerspective(cam);
            else
            {
                _camFromPos = cam.transform.position;
                _camFromSize = cam.orthographicSize;
                Vector3 center = (_corners[0] + _corners[2]) * 0.5f;
                Vector3 camToPos = new Vector3(center.x, center.y, _camFromPos.z);
                _camToSize = (_corners[1].y - _corners[0].y) / _zoomScreenFill * 0.5f;
                // 모니터 화면 사각형이 모양 그대로 끝 사각형까지 커지는 고정점을 구한다. 이 점은 확대하는 동안 화면에서 움직이지 않는다.
                float scale = _camFromSize / _camToSize;
                _fixedPoint = (camToPos * scale - _camFromPos) / (scale - 1f);
            }
            _phase = Phase.Opening;
            _time = 0f;
            _zoomGroup.alpha = 0f;
            _zoomGroup.gameObject.SetActive(true);
        }

        // 원근 카메라의 확대 끝을 화면 좌표로 구하는 메서드 추가
        /// <summary>
        /// 모니터 화면이 화면 가운데로 와서 정한 높이 비율을 채우는 끝 배율과 고정점을 화면 좌표(-1~1)로 구한다.
        /// cam, _corners, _zoomScreenFill을 사용하며, _baseProjection, _screenScale, _screenFixedPoint를 바꾼다.
        /// </summary>
        private void BeginPerspective(Camera cam)
        {
            cam.ResetProjectionMatrix();
            _baseProjection = cam.projectionMatrix;
            Vector3 bottomLeft = cam.WorldToViewportPoint(_corners[0]);
            Vector3 topLeft = cam.WorldToViewportPoint(_corners[1]);
            Vector3 topRight = cam.WorldToViewportPoint(_corners[2]);
            Vector2 center = new Vector2(bottomLeft.x + topRight.x - 1f, bottomLeft.y + topRight.y - 1f);
            // 끝 배율이 1이면 고정점이 0으로 나뉘므로 1보다 조금 크게 둠
            _screenScale = Mathf.Max(1.001f, _zoomScreenFill / (topLeft.y - bottomLeft.y));
            _screenFixedPoint = center * (_screenScale / (_screenScale - 1f));
        }

        /// <summary>
        /// 방 화면으로 돌아가기 시작한다.
        /// 입력값은 없으며, 확대 단계를 바꾼다.
        /// </summary>
        public void BeginClose() => _phase = Phase.Closing;

        /// <summary>
        /// 다가가거나 돌아오는 움직임을 한 프레임 진행한다. 돌아올 때는 연 시간표를 거꾸로 지난다.
        /// 한 프레임이 길어 완전 암전 구간을 건너뛰게 되면 그 구간에 한 번 멈춰 까만 프레임을 남긴다.
        /// dt와 확대 단계를 사용하며, 카메라, 검은 막, 확대 단계를 바꾸고 다 돌아왔으면 true를 반환한다.
        /// </summary>
        public bool Tick(float dt)
        {
            float blackEnd = _dimSeconds + _blackSeconds;
            if (_phase == Phase.Opening)
            {
                float next = Mathf.Min(TotalSeconds, _time + dt);
                // 긴 프레임이 완전 암전 구간을 건너뛰면 그 구간 끝 시각에 멈추게 함(끝 시각도 완전히 까맣고 덜 밀린다)
                if (_time < _dimSeconds && next > blackEnd) next = blackEnd;
                _time = next;
                Apply(_time);
                if (_time >= TotalSeconds) _phase = Phase.Open;
            }
            else if (_phase == Phase.Closing)
            {
                float next = Mathf.Max(0f, _time - dt);
                // 닫을 때도 긴 프레임이 완전 암전 구간을 건너뛰면 그 구간에 멈추게 함
                if (_time >= blackEnd && next < _dimSeconds) next = _dimSeconds;
                _time = next;
                Apply(_time);
                return _time <= 0f;
            }
            return false;
        }

        /// <summary>
        /// 카메라를 출발 상태로 되돌리고 확대를 끝낸다.
        /// 카메라의 출발 자리나 원래 투영을 사용하며, 카메라, 확대 단계, 확대 화면과 검은 막을 바꾼다.
        /// </summary>
        public void Restore()
        {
            Camera cam = _flow.Cam;
            // 원근 카메라는 투영만 되돌림
            if (_perspective) cam.ResetProjectionMatrix();
            else
            {
                cam.transform.position = _camFromPos;
                cam.orthographicSize = _camFromSize;
            }
            Hide();
        }

        /// <summary>
        /// 확대 화면과 검은 막을 끄고 닫힌 단계로 둔다.
        /// 입력값은 없으며, 확대 단계, _zoomGroup, _blackGroup, _flatVolume을 바꾼다.
        /// </summary>
        private void Hide()
        {
            _phase = Phase.Closed;
            _zoomGroup.alpha = 0f;
            _zoomGroup.gameObject.SetActive(false);
            _blackGroup.alpha = 0f;
            _flatVolume.weight = 0f;
        }

        /// <summary>
        /// 시간표의 한 시각에 맞춰 카메라 자리와 크기, 검은 막, 확대 테두리를 정한다.
        /// time(0 방 화면, TotalSeconds 확대 끝)을 사용하며, 카메라, _flatVolume의 세기, _blackGroup, _zoomGroup의 투명도를 바꾼다.
        /// </summary>
        private void Apply(float time)
        {
            float progress;
            float dark;
            float blackEnd = _dimSeconds + _blackSeconds;
            if (time < _dimSeconds)
            {
                // 어두워지는 동안에는 천천히 출발해 조금만 다가간다.
                float u = time / _dimSeconds;
                progress = _progressBeforeBlack * u * u;
                dark = Mathf.SmoothStep(0f, 1f, u);
            }
            else if (time < blackEnd)
            {
                // 완전히 까만 동안 확대의 가운데 구간을 건너뛴다.
                progress = _progressAfterBlack;
                dark = 1f;
            }
            else
            {
                // 다시 밝아지는 동안 이미 움직이던 확대가 감속하며 내려앉는다.
                float u = Mathf.Clamp01((time - blackEnd) / _brightenSeconds);
                float rest = 1f - u;
                progress = Mathf.Lerp(_progressAfterBlack, 1f, 1f - rest * rest * rest);
                dark = 1f - Mathf.SmoothStep(0f, 1f, u);
            }

            // 배율은 로그로 섞고, 카메라는 고정점에서 배율에 반비례해 다가가 모니터가 방향을 꺾지 않고 커지게 한다.
            // 화면 휨은 확대 화면과 어긋나므로 까만 동안 펴고, 돌아올 때도 까만 동안 되돌림
            _flatVolume.weight = time < _dimSeconds ? 0f : 1f;
            Camera cam = _flow.Cam;
            // 원근 카메라는 자리를 옮기지 않고 그리는 화면을 고정점 중심으로 키움
            if (_perspective)
            {
                float zoom = Mathf.Pow(_screenScale, progress);
                Matrix4x4 crop = Matrix4x4.identity;
                crop.m00 = zoom;
                crop.m11 = zoom;
                crop.m03 = (1f - zoom) * _screenFixedPoint.x;
                crop.m13 = (1f - zoom) * _screenFixedPoint.y;
                cam.projectionMatrix = crop * _baseProjection;
            }
            else
            {
                float size = _camFromSize * Mathf.Pow(_camToSize / _camFromSize, progress);
                cam.orthographicSize = size;
                cam.transform.position = _fixedPoint + (_camFromPos - _fixedPoint) * (size / _camFromSize);
            }
            // 리니어 색 공간에서 검은 막 투명도를 보이는 어둠에 맞게 바꿈
            // 리니어 색 공간에서는 검은 막이 투명도만큼 어둡게 보이지 않으므로, 보이는 밝기가 시간표의 어둠을 따르도록 바꿔 넣는다.
            float visible = 1f - dark;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) visible = Mathf.GammaToLinearSpace(visible);
            _blackGroup.alpha = 1f - visible;
            // 확대 테두리는 움직임이 거의 끝난 마지막 구간에만 겹쳐 두 화면이 함께 보이지 않게 한다.
            _zoomGroup.alpha = Mathf.InverseLerp(TotalSeconds - _bezelSeconds, TotalSeconds, time);
        }
    }
}
