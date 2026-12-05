using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 깊이 옵션을 켠 미로에서 동공에 닿았을 때 다음 깊이로 파고드는 장면을 맡는다.
    /// 카메라가 동공으로 빨려 들어가듯 다가가며 지금 미로가 흐려지고, 깊이가 하나 오른 뒤 카메라가 물러나는 동안 새 미로가 동공에서 자라나며 나타난다.
    /// </summary>
    public class EyeMazeDive : MonoBehaviour
    {
        [Header("빨려 들어가기")]
        [Tooltip("미로와 눈을 그리는 카메라. 비워 두면 카메라 대신 미로를 키운다")]
        [SerializeField] private Camera _camera;
        [Tooltip("동공으로 빨려 들어가는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _zoomSeconds = 0.9f;
        [Tooltip("다 빨려 들어갔을 때 보이는 크기 배율")]
        [SerializeField, Min(1f)] private float _zoomScale = 8f;
        [Tooltip("빨려 들어가는 동안 지금 미로가 흐려지기 시작하는 시점(0~1)")]
        [SerializeField, Range(0f, 1f)] private float _fadeOutFrom = 0.3f;

        [Header("다음 미로")]
        [Tooltip("다음 깊이의 미로가 동공에서 자라나 원래 크기가 되는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _growSeconds = 1.1f;
        [Tooltip("다음 깊이의 미로가 자라나기 시작할 때 크기 배율")]
        [SerializeField, Range(0.01f, 1f)] private float _growFromScale = 0.08f;
        [Tooltip("자라나는 시간 중 카메라가 원래 자리로 물러나는 데 쓰는 비율(0~1)")]
        [SerializeField, Range(0.05f, 1f)] private float _cameraReturnPortion = 0.45f;

        // 만남 상태. 디렉터가 Bind로 넘긴다.
        private IGazeContext _context;
        // 장면 경과 시간(음수면 재생 중 아님), 다음 미로가 자라나는 단계인지
        private float _t = -1f;
        private bool _growing;
        // 장면을 시작할 때의 미로 크기, 카메라 자리와 크기, 시선이 들어온 칸
        private Vector3 _baseScale = Vector3.one;
        private Vector3 _camHome;
        private float _camHomeSize;
        private int _sector;

        /// <summary>파고드는 장면이 재생 중인지</summary>
        public bool IsPlaying => _t >= 0f;

        /// <summary>다음 깊이의 미로가 다 나타나 장면이 끝났다</summary>
        public event Action Finished;

        private IrisMaze Maze => _context.Maze;
        private GazeCursor Cursor => _context.Cursor;

        /// <summary>
        /// 이 컴포넌트가 읽을 만남 상태를 정한다. 디렉터가 켜질 때 부른다.
        /// context를 사용하며, _context를 바꾼다.
        /// </summary>
        public void Bind(IGazeContext context) => _context = context;

        /// <summary>
        /// 다음 깊이로 파고드는 장면을 시작한다. 이미 재생 중이거나 더 들어갈 깊이가 없으면 시작하지 않는다.
        /// 미로의 지금 크기, 카메라의 자리와 크기, 시선의 칸을 사용하며, 장면 상태를 바꾸고 시선을 감춘다.
        /// </summary>
        public void Begin()
        {
            if (IsPlaying || Maze == null || !Maze.HasDeeperDepth) return;
            _baseScale = Maze.transform.localScale;
            if (_camera != null)
            {
                _camHome = _camera.transform.position;
                _camHomeSize = _camera.orthographicSize;
            }
            _sector = Cursor != null ? Cursor.Sector : 0;
            if (Cursor != null) Cursor.Visible = false;
            _growing = false;
            _t = 0f;
        }

        /// <summary>
        /// 장면을 한 프레임 진행한다. 빨려 들어가는 동안 동공으로 다가가며 미로가 흐려지고, 다 들어가면 깊이를 올려 시선을 새 깊이의 가장 바깥 칸에 둔 뒤
        /// 카메라가 물러나는 동안 새 미로를 작은 크기에서 원래 크기로 키우며 나타낸다.
        /// dt와 Inspector의 시간, 배율을 사용하며, 카메라나 미로 크기, 깊이, 깊이 흐림, 시선 위치와 표시를 바꾸고 끝나면 Finished를 알린다.
        /// </summary>
        public void Tick(float dt)
        {
            if (!IsPlaying) return;
            _t += dt;
            if (!_growing)
            {
                float p = Mathf.Clamp01(_t / _zoomSeconds);
                // 처음엔 천천히, 끝으로 갈수록 빨리 빨려 들어간다.
                ApplyZoom(p * p * p);
                Maze.DepthFade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_fadeOutFrom, 1f, p));
                if (p < 1f) return;
                Maze.Depth = Maze.Depth + 1;
                if (Cursor != null) Cursor.SnapTo(Maze.DepthFirstRing, _sector);
                _growing = true;
                _t = 0f;
            }
            float g = Mathf.Clamp01(_t / _growSeconds);
            // 빠르게 자라다가 원래 크기에 부드럽게 멈춘다.
            float grow = 1f - (1f - g) * (1f - g) * (1f - g);
            float back = Mathf.Clamp01(g / _cameraReturnPortion);
            ApplyZoom(1f - (1f - (1f - back) * (1f - back)));
            SetMazeScale(Mathf.Lerp(_growFromScale, 1f, grow));
            Maze.DepthFade = g;
            if (g < 1f) return;
            End();
            Finished?.Invoke();
        }

        /// <summary>
        /// 재생 중인 장면을 멈추고 카메라와 미로 크기, 흐림, 시선 표시를 되돌린다. 처음부터 다시 할 때 부른다.
        /// 입력값은 없으며, 재생 중이 아니면 아무것도 하지 않는다. 카메라 자리와 크기, 미로 크기, 깊이 흐림, 시선 표시, 장면 상태를 바꾼다.
        /// </summary>
        public void Stop()
        {
            if (!IsPlaying) return;
            End();
        }

        /// <summary>
        /// 장면을 끝낸 상태로 둔다. 카메라를 원래 자리와 크기로, 미로를 원래 크기로, 깊이 흐림을 1로 되돌리고 시선을 보인다.
        /// 기억한 카메라와 미로 값을 사용하며, 카메라 자리와 크기, 미로 크기, 깊이 흐림, 시선 표시, _t를 바꾼다.
        /// </summary>
        private void End()
        {
            ApplyZoom(0f);
            SetMazeScale(1f);
            Maze.DepthFade = 1f;
            if (Cursor != null) Cursor.Visible = true;
            _t = -1f;
        }

        /// <summary>
        /// 동공으로 다가간 정도를 화면에 반영한다. 카메라가 있으면 동공 쪽으로 옮기며 좁게 보고, 없으면 미로를 키운다.
        /// amount(0이면 원래, 1이면 다 들어감), _zoomScale, 기억한 카메라 값, 동공 자리(미로 중심)를 사용하며, 카메라 자리와 크기 또는 미로 크기를 바꾼다.
        /// </summary>
        private void ApplyZoom(float amount)
        {
            float scale = Mathf.Lerp(1f, _zoomScale, amount);
            if (_camera == null)
            {
                SetMazeScale(scale);
                return;
            }
            Vector3 focus = Maze.transform.position;
            Vector3 pos = Vector3.Lerp(_camHome, new Vector3(focus.x, focus.y, _camHome.z), amount);
            _camera.transform.position = pos;
            _camera.orthographicSize = _camHomeSize / scale;
        }

        /// <summary>
        /// 장면을 시작할 때의 미로 크기에 배율을 곱해 미로 크기를 정한다. 동공은 미로 크기를 따라간다.
        /// m(배율)과 _baseScale을 사용하며, 미로의 localScale을 바꾼다.
        /// </summary>
        private void SetMazeScale(float m)
        {
            Maze.transform.localScale = new Vector3(_baseScale.x * m, _baseScale.y * m, _baseScale.z);
        }
    }
}
