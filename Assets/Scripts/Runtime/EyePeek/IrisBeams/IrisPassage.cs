using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>한 판의 표적에서 시작해 다음 판의 고리까지 이어지는 동공 전환을 그린다.</summary>
    internal sealed class IrisPassage
    {
        private readonly RingMaze _maze;
        private readonly List<(LineRenderer Line, Color Color)> _lines = new List<(LineRenderer, Color)>();
        private readonly IrisTargetStroke[] _strokes;
        private readonly float _radius;
        private readonly Color _light;
        private readonly Transform _opening;
        private readonly LineRenderer _shade;
        private readonly LineRenderer _rim;
        private readonly LineRenderer _halo;
        private readonly LineRenderer _echo;
        private Transform _next;

        /// <summary>maze의 drawing에서 targets를 분리해 curl과 width로 곡선을 준비한다. radius, light, glow와 order로 동공의 빛을 만든다.</summary>
        internal IrisPassage(RingMaze maze, Transform drawing, LineRenderer[] targets, float radius,
            Color light, Material glow, int order, float curl, float width)
        {
            _maze = maze;
            _radius = radius;
            _light = light;
            Capture(drawing, targets);
            _opening = new GameObject("동공 안으로").transform;
            _opening.SetParent(maze.transform, false);
            _strokes = new IrisTargetStroke[targets.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                LineRenderer trail = glow != null ? Stroke("표적 잔광", glow, order) : null;
                _strokes[i] = new IrisTargetStroke(targets[i], trail, curl, width);
            }
            _shade = Stroke("동공 안쪽", maze.LineMaterial, order - 2);
            _shade.numCapVertices = 96;
            Shapes.SetBlob(_shade, radius * 2f);
            _rim = Circle("동공 경계", maze.LineMaterial, order + 6);
            _echo = Circle("안쪽 경계", maze.LineMaterial, order + 5);
            if (glow != null) _halo = Circle("동공 빛", glow, order + 5);
        }

        /// <summary>판 drawing에서 전환에 쓸 targets 이외의 선과 원래 색을 기록한다.</summary>
        private void Capture(Transform drawing, LineRenderer[] targets)
        {
            _lines.Clear();
            foreach (var line in drawing.GetComponentsInChildren<LineRenderer>(true))
            {
                if (targets != null && Array.IndexOf(targets, line) >= 0) continue;
                _lines.Add((line, line.startColor));
            }
        }

        /// <summary>이름 title, 재질 material과 순서 order로 판이 바뀌어도 유지되는 월드 선을 만든다.</summary>
        private LineRenderer Stroke(string title, Material material, int order)
        {
            var piece = new GameObject(title);
            piece.transform.SetParent(_opening, false);
            var line = Shapes.Ensure(piece, material, 4);
            line.sortingOrder = order;
            line.numCornerVertices = 0;
            line.numCapVertices = 0;
            return line;
        }

        /// <summary>title, material과 order를 사용해 크기를 바꿔 그릴 단위 원을 반환한다.</summary>
        private LineRenderer Circle(string title, Material material, int order)
        {
            LineRenderer line = Stroke(title, material, order);
            Shapes.SetCircle(line, 1f, 144);
            return line;
        }

        /// <summary>고리 표시 비율 rings와 광선 표시 비율 beams를 원본 진하기에 곱해 판의 요소를 함께 감추거나 드러낸다.</summary>
        private void FadeBoard(float rings, float beams)
        {
            for (int step = 0; step < _maze.AppearSteps; step++)
            {
                float delay = _next == null ? 0f : 0.34f * step / (_maze.AppearSteps - 1);
                float alpha = Mathf.InverseLerp(delay, _next == null ? 1f : 0.66f + delay, rings);
                _maze.SetAppear(step, alpha, Mathf.Lerp(0.5f, 1f, alpha));
            }
            foreach (var item in _lines)
            {
                Color color = item.Color;
                color.a *= beams;
                Shapes.SetColor(item.Line, color);
            }
        }

        /// <summary>진행률 t로 표적 이외의 그림을 걷고 각 표적의 곡선을 시차를 줘서 동공까지 끌어당긴다.</summary>
        internal void Pull(float t)
        {
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.075f, 0.23f, t));
            FadeBoard(fade, fade * fade);
            for (int i = 0; i < _strokes.Length; i++)
            {
                float delay = 0.09f * i / Mathf.Max(1, _strokes.Length - 1);
                _strokes[i].Draw(Mathf.InverseLerp(0.18f + delay, 0.91f + delay, t));
            }
            float gathered = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.54f, 0.98f, t));
            DrawOpening(_radius, Color.Lerp(_light, Color.white, gathered), gathered, 0f);
        }

        /// <summary>획득 진행률 t로 동공 경계를 빛 속에 녹였다가 다음 판을 열기 직전에 복원한다.</summary>
        internal void Charge(float t)
        {
            float reveal = Mathf.SmoothStep(0f, 1f, t / 0.23f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.8f) / 0.2f));
            DrawOpening(_radius * (1f - 0.65f * reveal), Color.white, 1f - reveal, 0f);
        }

        /// <summary>다음 판의 그림 next를 기록하고 원래 크기에서 각 고리의 표시 상태를 먼저 저장한다.</summary>
        internal void PrepareNext(Transform next)
        {
            _next = next;
            Capture(next, null);
            FadeBoard(0f, 0f);
        }

        /// <summary>진행률 t에 따라 동공을 홍채까지 넓힌다. 다음 판이 있으면 그 안에서 함께 확대하고 끝에서 임시 그림을 지운다.</summary>
        internal void Expand(float t)
        {
            float zoom = 1f - Mathf.Pow(1f - t, 2.65f);
            float radius = Mathf.Lerp(_radius, _maze.MazeOuterRadius, zoom);
            float energy = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.27f, 0.97f, t));
            DrawOpening(radius, Color.Lerp(Color.white, _light, zoom), energy, t);
            if (_next != null)
            {
                _next.localScale = Vector3.one * (radius / _maze.MazeOuterRadius);
                FadeBoard(Mathf.SmoothStep(0f, 1f, t / 0.82f), Mathf.SmoothStep(0f, 1f, (t - 0.35f) / 0.57f));
                if (t >= 1f) _maze.EndAppear();
            }
            if (t >= 1f) UnityEngine.Object.Destroy(_opening.gameObject);
        }

        /// <summary>반경 radius의 동공을 color와 intensity로 밝히고 확장 진행률 spread만큼 안쪽 잔광을 뒤따르게 한다.</summary>
        private void DrawOpening(float radius, Color color, float intensity, float spread)
        {
            _shade.widthMultiplier = 2f * radius;
            Shapes.SetColor(_shade, new Color(0.015f, 0.026f, 0.04f, intensity * 0.78f));
            color.a = intensity;
            _rim.transform.localScale = Vector3.one * radius;
            _rim.widthMultiplier = Mathf.Lerp(0.018f, 0.064f, intensity);
            Shapes.SetColor(_rim, color);
            if (_halo != null)
            {
                _halo.transform.localScale = _rim.transform.localScale;
                _halo.widthMultiplier = 0.22f + intensity * 0.41f;
                color.a *= 0.74f;
                Shapes.SetColor(_halo, color);
            }
            float lag = Mathf.Sin(Mathf.PI * spread);
            _echo.transform.localScale = Vector3.one * (radius * (1f - 0.18f * lag));
            _echo.widthMultiplier = 0.017f;
            color.a = intensity * lag * 0.52f;
            Shapes.SetColor(_echo, color);
        }
    }
}
