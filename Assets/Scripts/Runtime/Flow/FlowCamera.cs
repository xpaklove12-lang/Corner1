using UnityEngine;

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
