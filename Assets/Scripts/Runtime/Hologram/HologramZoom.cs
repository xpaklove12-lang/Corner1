using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 모니터 확대의 카메라 움직임을 맡는다. 방 안 화면 자리로 다가가고 돌아오며, 끝 무렵에 확대 테두리를 겹친다.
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
        private readonly float _zoomSeconds;
        private readonly float _zoomScreenFill;
        private readonly float _bezelFadeFrom;
        private readonly Vector3[] _corners = new Vector3[4];

        private Phase _phase;
        private float _t;
        private Vector3 _camFromPos;
        private float _camFromSize;
        private Vector3 _camToPos;
        private float _camToSize;

        /// <summary>확대가 끝나 화면 입력을 받을 수 있는지</summary>
        public bool IsFullyOpen => _phase == Phase.Open;

        /// <summary>
        /// 카메라, 화면 자리, 확대 설정을 받아 만든다.
        /// flow, roomScreen, zoomGroup, zoomSeconds, zoomScreenFill, bezelFadeFrom을 사용하며, 확대 화면을 끈다.
        /// </summary>
        public HologramZoom(GameFlow flow, RectTransform roomScreen, CanvasGroup zoomGroup, float zoomSeconds, float zoomScreenFill, float bezelFadeFrom)
        {
            _flow = flow;
            _roomScreen = roomScreen;
            _zoomGroup = zoomGroup;
            _zoomSeconds = zoomSeconds;
            _zoomScreenFill = zoomScreenFill;
            _bezelFadeFrom = bezelFadeFrom;
            Hide();
        }

        /// <summary>
        /// 지금 카메라 자리에서 모니터로 다가가기 시작한다.
        /// 흐름의 카메라와 _roomScreen을 사용하며, 카메라의 출발과 목표, 확대 단계, 확대 화면 켜짐을 바꾼다.
        /// </summary>
        public void Begin()
        {
            Camera cam = _flow.Cam;
            _camFromPos = cam.transform.position;
            _camFromSize = cam.orthographicSize;
            _roomScreen.GetWorldCorners(_corners);
            Vector3 center = (_corners[0] + _corners[2]) * 0.5f;
            _camToPos = new Vector3(center.x, center.y, _camFromPos.z);
            _camToSize = (_corners[1].y - _corners[0].y) / _zoomScreenFill * 0.5f;
            _phase = Phase.Opening;
            _t = 0f;
            _zoomGroup.alpha = 0f;
            _zoomGroup.gameObject.SetActive(true);
        }

        /// <summary>
        /// 방 화면으로 돌아가기 시작한다.
        /// 입력값은 없으며, 확대 단계를 바꾼다.
        /// </summary>
        public void BeginClose() => _phase = Phase.Closing;

        /// <summary>
        /// 다가가거나 돌아오는 움직임을 한 프레임 진행한다.
        /// dt와 확대 단계를 사용하며, 카메라와 확대 단계를 바꾸고 다 돌아왔으면 true를 반환한다.
        /// </summary>
        public bool Tick(float dt)
        {
            if (_phase == Phase.Opening)
            {
                _t = Mathf.Min(1f, _t + dt / _zoomSeconds);
                Apply(_t);
                if (_t >= 1f) _phase = Phase.Open;
            }
            else if (_phase == Phase.Closing)
            {
                _t = Mathf.Max(0f, _t - dt / _zoomSeconds);
                Apply(_t);
                return _t <= 0f;
            }
            return false;
        }

        /// <summary>
        /// 카메라를 출발 자리로 되돌리고 확대를 끝낸다.
        /// 카메라의 출발 자리를 사용하며, 카메라, 확대 단계, 확대 화면 켜짐을 바꾼다.
        /// </summary>
        public void Restore()
        {
            Camera cam = _flow.Cam;
            cam.transform.position = _camFromPos;
            cam.orthographicSize = _camFromSize;
            Hide();
        }

        /// <summary>
        /// 확대 화면을 끄고 닫힌 단계로 둔다.
        /// 입력값은 없으며, 확대 단계와 _zoomGroup을 바꾼다.
        /// </summary>
        private void Hide()
        {
            _phase = Phase.Closed;
            _zoomGroup.alpha = 0f;
            _zoomGroup.gameObject.SetActive(false);
        }

        /// <summary>
        /// 다가간 정도에 맞춰 카메라 자리와 크기를 정하고, 끝 무렵에 확대 테두리를 겹친다.
        /// t(0 방 화면, 1 확대 끝)를 사용하며, 카메라와 _zoomGroup의 투명도를 바꾼다.
        /// </summary>
        private void Apply(float t)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            Camera cam = _flow.Cam;
            cam.transform.position = Vector3.Lerp(_camFromPos, _camToPos, e);
            // 배율이 고르게 커지도록 크기의 역수를 섞는다.
            cam.orthographicSize = 1f / Mathf.Lerp(1f / _camFromSize, 1f / _camToSize, e);
            _zoomGroup.alpha = Mathf.InverseLerp(_bezelFadeFrom, 1f, e);
        }
    }
}
