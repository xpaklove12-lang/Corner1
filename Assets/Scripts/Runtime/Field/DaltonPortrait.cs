using System;

using UnityEngine;

namespace EyeMaze
{
    [DefaultExecutionOrder(-1)]
    public sealed class DaltonPortrait : MonoBehaviour
    {
        [Serializable]
        private sealed class Pose
        {
            [SerializeField] private string _key;
            [SerializeField] private Sprite _sprite;
            [Tooltip("원화 왼쪽 위 기준으로 두 눈 중심의 X, Y 좌표를 차례로 지정한다.")]
            [SerializeField] private Vector4 _eyes;
            [Tooltip("눈동자 반경을 픽셀로 지정한다. 감은 눈과 흰 눈은 0으로 둔다.")]
            [SerializeField] private Vector2 _radius;
            [Tooltip("화면 왼쪽 눈의 양 끝점. 원화 왼쪽 위에서 잰 X, Y 두 쌍이다.")]
            [SerializeField] private Vector4 _leftLid;
            [Tooltip("화면 오른쪽 눈의 양 끝점. 기울어진 얼굴도 화면 왼쪽 점부터 지정한다.")]
            [SerializeField] private Vector4 _rightLid;
            [Tooltip("양 끝점을 이은 선에서 위아래 눈꺼풀까지의 거리. 왼쪽 위, 아래, 오른쪽 위, 아래 순서다.")]
            [SerializeField] private Vector4 _lidArcs;
            [Tooltip("정면 기본 표정에서 눈을 다 감았을 때 감은 눈 원화를 쓴다.")]
            [SerializeField] private bool _useClosedEyes;

            public string Key => _key;
            public Sprite Sprite => _sprite;
            public Vector4 Eyes => _eyes;
            public Vector4 Radius => new Vector4(_radius.x, _radius.y, _useClosedEyes ? 1f : 0f, 0f);
            public Vector4 LeftLid => _leftLid;
            public Vector4 RightLid => _rightLid;
            public Vector4 LidArcs => _lidArcs;
        }

        private static readonly int EYES = Shader.PropertyToID("_Eyes");
        private static readonly int RADIUS = Shader.PropertyToID("_Radius");
        private static readonly int LEFT_LID = Shader.PropertyToID("_LeftLid");
        private static readonly int RIGHT_LID = Shader.PropertyToID("_RightLid");
        private static readonly int LID_ARCS = Shader.PropertyToID("_LidArcs");

        [Header("달튼의 첫 상담")]
        [SerializeField] private EyeMazeDirector _director;
        [SerializeField] private SpriteRenderer _body;
        [SerializeField] private SpriteRenderer _head;
        [SerializeField] private Pose[] _poses;
        [Header("공허한 표정")]
        [Tooltip("정면 원화에서 힘이 빠진 눈꺼풀이 내려오는 비율. 평소 깜빡임은 이 위치에서 이어진다.")]
        [SerializeField, Range(0f, 0.6f)] private float _hollowLid = 0.39f;

        private MaterialPropertyBlock _ink;
        private string _lastLine;

        void Awake()
        {
            _ink = new MaterialPropertyBlock();
            if (SceneTransition.ReturningToDesk) ShowPose("Hollow");
        }

        void LateUpdate()
        {
            // 눈 속 문답은 상담실 디렉터 없이 대본에서 직접 표정을 받는다.
            if (_director == null) return;
            string line = string.IsNullOrEmpty(_director.DeskFieldLine) ? _director.Messages.Text : _director.DeskFieldLine;
            if (line == _lastLine) return;
            _lastLine = line;
            string key = _director.Client.Script?.PoseFor(line);
            ShowPose(key);
        }

        /// <summary>대사나 상담실 복귀로 받은 key에 맞춰 달튼의 원화와 양쪽 눈꺼풀 정보를 함께 바꾼다.</summary>
        internal void ShowPose(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            bool hollow = key == "Hollow";
            if (hollow) key = "Default";
            foreach (Pose pose in _poses)
            {
                if (pose.Key != key) continue;
                _body.sprite = pose.Sprite;
                _head.GetPropertyBlock(_ink);
                _ink.SetVector(EYES, pose.Eyes);
                Vector4 radius = pose.Radius;
                if (hollow) radius.w = _hollowLid;
                _ink.SetVector(RADIUS, radius);
                _ink.SetVector(LEFT_LID, pose.LeftLid);
                _ink.SetVector(RIGHT_LID, pose.RightLid);
                _ink.SetVector(LID_ARCS, pose.LidArcs);
                _head.SetPropertyBlock(_ink);
                return;
            }
        }
    }
}
