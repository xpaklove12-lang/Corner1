using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>상담이나 캐릭터 없이 고리 회전과 광선 판정을 관리한다.</summary>
    internal sealed class IrisDial
    {
        internal const float GOAL = 0.91f;
        private const float OUTER = 0.68f;
        private const float INNER = 0.43f;
        internal const float HALF_WIDTH = 0.25f;

        private readonly float[] _turns;

        internal IrisBeamStage Stage { get; }
        internal IrisBeamPath[] Rays { get; }
        internal bool[] Lit { get; }
        internal int Selected { get; private set; }
        internal int RayCount { get; private set; }
        internal bool Complete => Array.IndexOf(Lit, false) < 0;
        internal float Step => 360f / Stage.Layout.Sectors;

        /// <summary>stage의 시작 회전값과 표적 수로 판과 광선 버퍼를 초기화한다.</summary>
        internal IrisDial(IrisBeamStage stage)
        {
            Stage = stage;
            Lit = new bool[stage.Goals.Length];
            Rays = new IrisBeamPath[stage.Layout.NodeCount * (stage.HasPrism ? 4 : 1)];
            _turns = new float[stage.Layout.RingCount];
            for (int i = 0; i < _turns.Length; i++)
                _turns[i] = stage.Layout.Ring(i).StartTurn;
            Rotate(0);
        }

        /// <summary>바깥부터 센 ring의 현재 칸 회전량을 반환한다.</summary>
        internal float ShownTurn(int ring) => _turns[ring];

        /// <summary>ring 번호에 맞는 고리의 중심 반지름을 그림 반폭 단위로 반환한다.</summary>
        internal float RingMidRadius(int ring) => Mathf.Lerp(OUTER, INNER, ring / (float)(_turns.Length - 1));

        /// <summary>ring을 판의 범위 안으로 제한해 현재 고리를 바꾼다.</summary>
        internal void Select(int ring) => Selected = Mathf.Clamp(ring, 0, _turns.Length - 1);

        /// <summary>정규화한 거리 radius가 고리 영역 안이면 가장 가까운 고리를 선택하고 true를 반환한다.</summary>
        internal bool Pick(float radius)
        {
            float spacing = (OUTER - INNER) / (_turns.Length - 1);
            if (radius < INNER - spacing / 2 || radius > OUTER + spacing / 2) return false;
            Select(Mathf.RoundToInt((OUTER - radius) / spacing));
            return true;
        }

        /// <summary>선택 고리를 steps칸 돌린 뒤 직선과 굴절광, 눈물 분광의 표적을 다시 계산한다.</summary>
        internal void Rotate(float steps)
        {
            _turns[Selected] = Mathf.Repeat(_turns[Selected] + steps, Stage.Layout.Sectors);
            Array.Clear(Lit, 0, Lit.Length);
            RayCount = 0;
            for (int ring = 0; ring < Stage.Layout.NodeCount; ring++)
            {
                IrisBeamPath ray = Stage.Trace(this, ring, HALF_WIDTH, GOAL, true);
                Record(ray);
                if (!ray.Split) continue;
                for (int i = 0; i < 3; i++)
                    Record(Stage.TraceBranch(this, ray, i, HALF_WIDTH, GOAL));
            }
        }

        /// <summary>ray의 경로를 그릴 목록에 넣고 도달한 표적을 켠다.</summary>
        private void Record(IrisBeamPath ray)
        {
            Rays[RayCount++] = ray;
            if (ray.Target >= 0) Lit[ray.Target] = true;
        }
    }
}
