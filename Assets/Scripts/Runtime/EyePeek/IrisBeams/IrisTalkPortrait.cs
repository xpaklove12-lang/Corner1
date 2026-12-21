using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>빛 퍼즐에서 문답을 주고받는 동안 눈을 감추고 양옆이 잘리지 않는 달튼 원화를 보여 준다.</summary>
    [Serializable]
    internal sealed class IrisTalkPortrait
    {
        [Header("문답 중의 달튼")]
        [SerializeField] private SpriteRenderer _body;
        [SerializeField] private DaltonPortrait _expressions;
        [SerializeField] private Transform _eye;
        [SerializeField] private Vector3 _position;
        [SerializeField, Min(0.01f)] private float _scale = 0.5f;
        [SerializeField] private Color _color = Color.white;
        [SerializeField, Range(0f, 1f)] private float _choiceBrightness = 0.62f;

        private readonly List<Renderer> _hidden = new List<Renderer>();
        private DialogueScript _script;
        private Vector3 _restPosition;
        private Vector3 _restScale;
        private Color _restColor;
        private Sprite _restSprite;
        private MaterialPropertyBlock _restInk;

        /// <summary>눈과 maze의 그림을 숨기고 달튼의 배경 구도를 저장한 뒤 script에서 memory에 지정한 첫 표정을 보여 준다.</summary>
        internal void Show(RingMaze maze, DialogueScript script, string memory)
        {
            if (_body == null) return;
            _script = script;
            _restPosition = _body.transform.localPosition;
            _restScale = _body.transform.localScale;
            _restColor = _body.color;
            _restSprite = _body.sprite;
            _restInk ??= new MaterialPropertyBlock();
            _body.GetPropertyBlock(_restInk);

            HideRenderers(_eye);
            HideRenderers(maze.transform);
            _body.transform.localPosition = _position;
            _body.transform.localScale = Vector3.one * _scale;
            _body.color = new Color(_color.r * _choiceBrightness, _color.g * _choiceBrightness,
                _color.b * _choiceBrightness, _color.a);
            FollowLine(memory);
        }

        /// <summary>root 아래에서 그리도록 설정된 렌더러만 기록하고 퍼즐 진행 상태를 유지한 채 출력을 멈춘다.</summary>
        private void HideRenderers(Transform root)
        {
            if (root == null) return;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.forceRenderingOff) continue;
                renderer.forceRenderingOff = true;
                _hidden.Add(renderer);
            }
        }

        /// <summary>질문을 고르면 선택지 아래에서 어둡게 보이던 달튼을 문답용 밝기로 되돌린다.</summary>
        internal void EndChoice()
        {
            if (_script != null) _body.color = _color;
        }

        /// <summary>문답 중인 경우 line의 표정 지시를 적용하고 지시가 없으면 이전 표정을 유지한다.</summary>
        internal void FollowLine(string line)
        {
            if (_script != null) _expressions.ShowPose(_script.PoseFor(line));
        }

        /// <summary>문답이 끝나면 숨겼던 렌더러를 되살리고 달튼을 원래 자리, 배율, 색과 표정으로 복구한다.</summary>
        internal void Restore()
        {
            if (_script == null) return;
            _script = null;
            foreach (Renderer renderer in _hidden)
                if (renderer != null) renderer.forceRenderingOff = false;
            _hidden.Clear();
            if (_body == null) return;
            _body.transform.localPosition = _restPosition;
            _body.transform.localScale = _restScale;
            _body.color = _restColor;
            _body.sprite = _restSprite;
            _body.SetPropertyBlock(_restInk);
        }
    }
}
