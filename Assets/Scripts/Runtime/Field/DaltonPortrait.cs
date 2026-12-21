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

            public string Key => _key;
            public Sprite Sprite => _sprite;
            public Vector4 Eyes => _eyes;
            public Vector2 Radius => _radius;
        }

        private static readonly int EYES = Shader.PropertyToID("_Eyes");
        private static readonly int RADIUS = Shader.PropertyToID("_Radius");

        [Header("달튼의 첫 상담")]
        [SerializeField] private EyeMazeDirector _director;
        [SerializeField] private SpriteRenderer _body;
        [SerializeField] private SpriteRenderer _head;
        [SerializeField] private Pose[] _poses;

        private MaterialPropertyBlock _ink;
        private string _lastLine;

        void Awake()
        {
            _ink = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            string line = _director.Messages.Text;
            if (line == _lastLine) return;
            _lastLine = line;
            string key = _director.Client.Script?.PoseFor(line);
            if (string.IsNullOrEmpty(key)) return;
            foreach (Pose pose in _poses)
            {
                if (pose.Key != key) continue;
                _body.sprite = pose.Sprite;
                _head.GetPropertyBlock(_ink);
                _ink.SetVector(EYES, pose.Eyes);
                _ink.SetVector(RADIUS, pose.Radius);
                _head.SetPropertyBlock(_ink);
                return;
            }
        }
    }
}
