using UnityEngine;

using UnityEngine.Rendering.Universal;

namespace EyeMaze
{
    /// <summary>
    /// 필드와 만남 화면을 오가는 카메라 움직임을 맡는다. 자리와 크기 정하기, 필드 따라가기, 사람이나 눈으로 다가가기,
    /// 책상 화면 대화 자리 따라가기, 문이 열리는 연출에서 문 쪽으로 다가가기다. 카메라가 없는 씬에서는 아무것도 하지 않는다.
    /// </summary>
    public class FlowCamera
    {
        private readonly Camera _cam;
        // 다가가기를 시작한 자리와 크기
        private Vector3 _zoomFrom;
        private float _zoomFromSize;
        // 문이 열리는 연출로 카메라를 눈 화면 자리에서 옮겼는지
        private bool _gateCamMoved;
        // 책상 화면 원근 카메라를 쓰는 중인지와, 쓰기 전 원래 카메라 설정
        private bool _deskView;
        private bool _savedOrthographic;
        private float _savedSize;
        private float _savedFov;
        private float _savedNear;
        private float _savedFar;
        private float _savedZ;
        private CameraClearFlags _savedClear;
        private bool _savedPostProcessing;
        private AntialiasingMode _savedAntialiasing;

        /// <summary>
        /// 움직일 카메라를 받아 만든다.
        /// cam(없을 수 있음)을 사용하며, 움직일 카메라를 정한다.
        /// </summary>
        public FlowCamera(Camera cam) => _cam = cam;

        /// <summary>
        /// 카메라 위치와 크기를 정한다.
        /// pos, size를 사용하며, 카메라 Transform과 orthographicSize를 바꾼다.
        /// </summary>
        public void Place(Vector3 pos, float size)
        {
            if (_cam == null) return;
            _cam.transform.position = new Vector3(pos.x, pos.y, _cam.transform.position.z);
            _cam.orthographicSize = size;
        }

        /// <summary>
        /// 카메라 배경색을 정한다.
        /// color를 사용하며, 카메라 배경색을 바꾼다.
        /// </summary>
        public void SetBackground(Color color)
        {
            if (_cam != null) _cam.backgroundColor = color;
        }

        /// <summary>
        /// 책상 화면 원근 카메라로 손님 눈 속에 빨려 들어가는 연출을 한다. SetDeskView 뒤에 부른다.
        /// target(눈 위치), sizeRatio(원래 카메라 기준 끝 크기 ÷ 처음 크기), e(0~1 진행도)를 사용하며, 카메라 회전과 시야각을 바꾼다.
        /// </summary>
        public void DiveDeskView(Vector3 target, float sizeRatio, float e)
        {
            if (_cam == null || !_deskView) return;
            // 눈 쪽으로 고개를 돌리며, 원래 카메라가 크기를 줄이던 비율만큼 시야를 좁힌다.
            Quaternion look = Quaternion.LookRotation(target - _cam.transform.position, Vector3.up);
            _cam.transform.rotation = Quaternion.Slerp(_cam.transform.rotation, look, e);
            float tanHalf = Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Lerp(1f, sizeRatio, e);
            _cam.fieldOfView = 2f * Mathf.Atan(tanHalf) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// 책상 화면 원근 카메라를 켜거나 끈다. 켜 있는 동안은 매 프레임 템플릿의 자리와 설정을 따른다.
        /// view(null이면 끔), rendererIndex, offset(템플릿 기준 카메라 이동 거리)을 사용하며, 켤 때 원래 설정을 기억했다가 끌 때 카메라 투영, 클리핑, 배경, Z, 렌더러, 후처리를 되돌린다.
        /// </summary>
        public void SetDeskView(Camera view, int rendererIndex, Vector3 offset)
        {
            if (_cam == null) return;
            var data = _cam.GetComponent<UniversalAdditionalCameraData>();
            if (view == null)
            {
                if (!_deskView) return;
                _deskView = false;
                _cam.orthographic = _savedOrthographic;
                _cam.orthographicSize = _savedSize;
                _cam.fieldOfView = _savedFov;
                _cam.nearClipPlane = _savedNear;
                _cam.farClipPlane = _savedFar;
                _cam.clearFlags = _savedClear;
                Vector3 p = _cam.transform.position;
                _cam.transform.SetPositionAndRotation(new Vector3(p.x, p.y, _savedZ), Quaternion.identity);
                if (data != null)
                {
                    data.SetRenderer(-1);
                    data.renderPostProcessing = _savedPostProcessing;
                    data.antialiasing = _savedAntialiasing;
                }
                return;
            }

            if (!_deskView)
            {
                _deskView = true;
                _savedOrthographic = _cam.orthographic;
                _savedSize = _cam.orthographicSize;
                _savedFov = _cam.fieldOfView;
                _savedNear = _cam.nearClipPlane;
                _savedFar = _cam.farClipPlane;
                _savedClear = _cam.clearFlags;
                _savedZ = _cam.transform.position.z;
                if (data != null)
                {
                    _savedPostProcessing = data.renderPostProcessing;
                    _savedAntialiasing = data.antialiasing;
                }
            }

            // 마우스 시선만큼 템플릿 자리에서 카메라 기준 방향으로 옮긴다.
            _cam.transform.SetPositionAndRotation(view.transform.position + view.transform.rotation * offset, view.transform.rotation);
            _cam.orthographic = view.orthographic;
            _cam.orthographicSize = view.orthographicSize;
            _cam.fieldOfView = view.fieldOfView;
            _cam.nearClipPlane = view.nearClipPlane;
            _cam.farClipPlane = view.farClipPlane;
            _cam.clearFlags = view.clearFlags;
            var viewData = view.GetComponent<UniversalAdditionalCameraData>();
            if (data != null)
            {
                data.SetRenderer(rendererIndex);
                if (viewData != null)
                {
                    data.renderPostProcessing = viewData.renderPostProcessing;
                    data.antialiasing = viewData.antialiasing;
                }
            }
        }

        /// <summary>
        /// 필드에서 카메라를 대상 자리로 부드럽게 따라가게 하고 크기를 맞춘다.
        /// target, size, dt를 사용하며, 카메라 위치와 크기를 바꾼다.
        /// </summary>
        public void Follow(Vector3 target, float size, float dt)
        {
            if (_cam == null) return;
            _cam.transform.position = Vector3.Lerp(_cam.transform.position, new Vector3(target.x, target.y, _cam.transform.position.z), 1f - Mathf.Exp(-6f * dt));
            _cam.orthographicSize = size;
        }

        /// <summary>
        /// 다가가기를 시작한다. 지금 자리와 크기를 출발점으로 기억한다.
        /// fallbackSize(카메라가 없을 때의 크기)를 사용하며, 출발 자리와 크기를 바꾼다.
        /// </summary>
        public void BeginZoom(float fallbackSize)
        {
            _zoomFrom = _cam != null ? _cam.transform.position : Vector3.zero;
            _zoomFromSize = _cam != null ? _cam.orthographicSize : fallbackSize;
        }

        /// <summary>
        /// 출발 자리에서 target으로 e만큼 다가간다.
        /// target, size(다 다가갔을 때의 크기), e(0~1)를 사용하며, 카메라 위치와 크기를 바꾼다.
        /// </summary>
        public void ZoomToward(Vector3 target, float size, float e)
        {
            if (_cam == null) return;
            _cam.transform.position = Vector3.Lerp(_zoomFrom, new Vector3(target.x, target.y, _zoomFrom.z), e);
            _cam.orthographicSize = Mathf.Lerp(_zoomFromSize, size, e);
        }

        /// <summary>
        /// 책상 화면의 시작 대화 중 카메라를 대화 자리로 부드럽게 옮긴다. 거짓말 순간에는 얼굴로 천천히 다가가며, 그때는 연출 곡선을 그대로 따른다.
        /// desk(대화 카메라 자리, 얼굴 자리, 다가간 정도)와 dt를 사용하며, 카메라 위치와 크기를 바꾼다.
        /// </summary>
        public void FollowDeskTalk(DeskView desk, float dt)
        {
            if (_cam == null) return;
            float push = desk.LiePush;
            Vector3 face = desk.FacePosition;
            Vector3 target = Vector3.Lerp(desk.TalkCamPosition, new Vector3(face.x, face.y, 0f), push);
            float size = Mathf.Lerp(desk.TalkCamSize, desk.SlowPushSize, push);
            float k = push > 0f ? 1f : 1f - Mathf.Exp(-desk.TalkCamFollowSpeed * dt);
            Vector3 p = _cam.transform.position;
            _cam.transform.position = Vector3.Lerp(p, new Vector3(target.x, target.y, p.z), k);
            _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, size, k);
        }

        /// <summary>
        /// 문이 열리는 연출 동안 카메라를 눈 화면 자리에서 열릴 문 쪽으로 옮기고 확대한다. 연출이 끝나면 눈 화면 자리로 돌려놓는다.
        /// eyePos, eyeSize(눈 화면 자리와 크기), closeUpSize, zoom(다가간 정도), target(문 자리)을 사용하며, 카메라 위치와 크기, 옮겼는지를 바꾼다.
        /// </summary>
        public void FollowGateReveal(Vector3 eyePos, float eyeSize, float closeUpSize, float zoom, Vector3 target)
        {
            if (_cam == null) return;
            if (zoom <= 0f && !_gateCamMoved) return;
            Place(Vector3.Lerp(eyePos, new Vector3(target.x, target.y, 0f), zoom), Mathf.Lerp(eyeSize, closeUpSize, zoom));
            _gateCamMoved = zoom > 0f;
        }
    }
}
