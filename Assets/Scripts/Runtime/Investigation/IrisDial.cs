using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>상담이나 캐릭터 없이 고리 회전과 광선 판정을 관리한다.</summary>
    internal sealed class IrisDial
    {
        internal const float GOAL = 0.93f;
        // 표적 반지름을 루트 2로 나눈 값. 8칸 판의 바깥 고리에서 옆 칸 표적으로 꺾인 빛이 눈 가운데와 이은 선에 수직이 된다.
        private const float OUTER = GOAL * 0.70710678f;
        private const float INNER = 0.36f;
        // 벽과 표적의 길이는 칸에 비례하되 이 칸 수의 크기를 넘지 않는다.
        private const float LARGEST_SECTORS = 12f;
        private const float HALF_WIDTH = 0.25f;
        private const float GOAL_SPAN = 0.56f;

        internal const float EMITTER_RADIUS = 0.18f * 1.22f / 3f;

        private readonly float[] _turns;
        private readonly int[] _goals;
        private readonly float[] _from;
        private readonly float[] _elapsed;
        private readonly bool[] _settled;
        // 직전 계산에서 켜져 있던 표적
        private readonly bool[] _before;
        // 고리를 잡고 있는 동안 직전 프레임에 켜져 있던 표적
        private readonly bool[] _touched;
        // 고리를 잡고 있는 동안 확인음을 냈고 그 뒤로 빛이 떠나지 않은 표적
        private readonly bool[] _rung;
        // 빛마다 마지막 구슬을 지난 뒤의 색
        private readonly IrisColor[] _shades;
        // 빛마다 물드는 소리를 이미 낸 색
        private readonly IrisColor[] _tinted;
        private int _bends;
        private bool _split;
        private bool _chimed;
        private bool _rushing;
        // 고리를 놓아 판이 풀린 시각
        private float _solvedAt = float.PositiveInfinity;
        // 맞춘 빛을 동공으로 모으기로 한 시각
        private float _gatheredAt = float.PositiveInfinity;

        internal bool Turning { get; private set; }

        internal IrisBeamStage Stage { get; }
        internal IrisBeamPath[] Rays { get; }
        /// <summary>색을 따지는 판에서 모든 빛을 색이 바뀌는 자리마다 끊은 토막</summary>
        internal List<IrisBeamPiece> Pieces { get; } = new List<IrisBeamPiece>();
        internal bool[] Lit { get; }
        internal int Selected { get; private set; }
        internal int RayCount { get; private set; }
        internal bool Complete => Array.IndexOf(Lit, false) < 0;
        /// <summary>고리를 놓아 판이 풀린 뒤 지난 시간(초). 풀리지 않았으면 0보다 작고, 돌리는 동안에는 모든 표적이 켜져도 그대로다.</summary>
        internal float SolvedAge => Time.unscaledTime - _solvedAt;
        internal float Step => 360f / Stage.Layout.Sectors;
        /// <summary>빛을 모으기로 한 뒤 지난 시간(초). 모으지 않는 판이면 0보다 작다.</summary>
        internal float GatherAge => Time.unscaledTime - _gatheredAt;

        /// <summary>지금 시각을 판이 풀린 시각으로 기록해 표적부터 민트색이 번지기 시작하게 한다.</summary>
        internal void Solve() => _solvedAt = Time.unscaledTime;

        /// <summary>지금 시각을 기록해 맞춘 빛이 동공으로 모이기 시작하게 한다.</summary>
        internal void Gather() => _gatheredAt = Time.unscaledTime;

        private float PieceScale => Mathf.Min(1f, Stage.Layout.Sectors / LARGEST_SECTORS);
        /// <summary>벽의 그림과 판정에 함께 쓰는, 칸 단위의 절반 길이</summary>
        internal float HalfWidth => HALF_WIDTH * PieceScale;
        /// <summary>칸 단위의 표적 그림 길이</summary>
        internal float GoalSpan => GOAL_SPAN * PieceScale;

        /// <summary>stage의 시작 회전값과 표적 수로 판과 광선 버퍼를 초기화한다.</summary>
        internal IrisDial(IrisBeamStage stage)
        {
            Stage = stage;
            Lit = new bool[stage.Goals.Length];
            Rays = new IrisBeamPath[stage.Layout.NodeCount * (stage.HasPrism ? 4 : 1)];
            _turns = new float[stage.Layout.RingCount];
            _goals = new int[_turns.Length];
            _from = new float[_turns.Length];
            _elapsed = new float[_turns.Length];
            _settled = new bool[Lit.Length];
            _before = new bool[Lit.Length];
            _touched = new bool[Lit.Length];
            _rung = new bool[Lit.Length];
            _shades = new IrisColor[stage.Layout.NodeCount];
            _tinted = new IrisColor[_shades.Length];
            for (int i = 0; i < _turns.Length; i++)
                _turns[i] = _goals[i] = stage.Layout.Ring(i).StartTurn;
            Trace();
            _split = Rays[0].Split;
            Tint(false);
            Settle(false);
        }

        /// <summary>바깥부터 센 ring의 현재 칸 회전량을 반환한다.</summary>
        internal float ShownTurn(int ring) => _turns[ring];

        /// <summary>ring 번호에 맞는 고리의 중심 반지름을 그림 반폭 단위로 반환한다.</summary>
        internal float RingMidRadius(int ring) => Mathf.Lerp(OUTER, INNER, ring / (float)(_turns.Length - 1));

        /// <summary>ring을 판의 범위 안으로 제한해 현재 고리를 바꾼다.</summary>
        internal void Select(int ring) => Selected = Mathf.Clamp(ring, 0, _turns.Length - 1);

        /// <summary>홍채 중심에서 잰 radius에 가장 가까운 고리 번호를 반환한다. 선택 범위 밖에서는 -1이다.</summary>
        internal int RingAt(float radius)
        {
            float best = EMITTER_RADIUS * 1.5f;
            int ring = -1;
            for (int i = 0; i < _turns.Length; i++)
            {
                float distance = Mathf.Abs(radius - RingMidRadius(i));
                if (distance > best) continue;
                best = distance;
                ring = i;
            }
            return ring;
        }

        /// <summary>선택한 고리에 steps만큼 목표 칸을 더하고 현재 보이는 위치에서 감속을 다시 시작한다.</summary>
        internal void Turn(int steps)
        {
            _from[Selected] = _turns[Selected];
            _goals[Selected] += steps;
            _elapsed[Selected] = 0f;
            Turning = true;
        }

        /// <summary>현재 판의 시작 배치에서 모든 표적이 켜지는 칸을 찾아 고리마다 가까운 방향으로 회전을 예약한다.</summary>
        internal void Align()
        {
            var probe = new IrisDial(Stage);
            int sectors = Stage.Layout.Sectors;
            int[] turns = new int[_turns.Length];
            while (true)
            {
                probe.Place(turns);
                if (probe.Complete) break;
                int ring = 0;
                while (ring < turns.Length && ++turns[ring] == sectors) turns[ring++] = 0;
                if (ring == turns.Length) return;
            }

            for (int ring = 0; ring < turns.Length; ring++)
            {
                int steps = Stage.Layout.Wrap(turns[ring] - _goals[ring]);
                if (steps == 0) continue;
                Select(ring);
                Turn(steps > sectors / 2 ? steps - sectors : steps);
            }
        }

        /// <summary>고리별 칸 회전량 turns로 모든 고리를 바로 옮기고 소리 없이 광선과 표적을 다시 계산한다.</summary>
        internal void Place(int[] turns)
        {
            for (int i = 0; i < _turns.Length; i++) _turns[i] = _goals[i] = turns[i];
            Turning = false;
            Trace();
            Tint(false);
        }

        /// <summary>경과 시간 delta와 회전 시간 seconds, 감속 지수 power로 움직이는 모든 고리를 갱신하고 광선을 다시 계산한다. 고리가 초당 speedLimit 칸 이상으로 도는 동안에는 새 표적을 켜지 않는다.</summary>
        internal void Advance(float delta, float seconds, float power, float speedLimit)
        {
            Turning = false;
            float fastest = 0f;
            for (int i = 0; i < _turns.Length; i++)
            {
                if (_turns[i] == _goals[i]) continue;
                _elapsed[i] += delta;
                float t = Mathf.Clamp01(_elapsed[i] / seconds);
                float eased = 1f - Mathf.Pow(1f - t, power);
                float shown = _turns[i];
                _turns[i] = t >= 1f ? _goals[i] : Mathf.LerpUnclamped(_from[i], _goals[i], eased);
                if (_turns[i] != _goals[i]) Turning = true;
                fastest = Mathf.Max(fastest, Mathf.Abs(_turns[i] - shown));
            }
            // 고리가 멈춘 프레임에는 속도와 상관없이 닿은 표적을 켠다.
            _rushing = Turning && fastest >= speedLimit * delta;
            Trace();
            // 빛이 갈라지기 시작한 순간에만 프리즘 소리를 낸다.
            if (!_split && Rays[0].Split) GameSound.Play(SoundCue.ScopePrismSplit);
            _split = Rays[0].Split;
            Tint(true);
        }

        /// <summary>
        /// 구슬을 지나 새 색이 된 빛이 있으면 play일 때 물드는 소리를 한 번 낸다. 고리가 빠르게 도는 동안 스친 색은 넘긴다.
        /// _shades와 _rushing을 사용하며, 소리를 낸 색을 _tinted에 저장한다.
        /// </summary>
        private void Tint(bool play)
        {
            bool dyed = false;
            for (int i = 0; i < _shades.Length; i++)
            {
                if (_shades[i] == _tinted[i]) continue;
                // 색이 빠진 빛은 바로 지워 두어 다시 물들 때 소리가 나게 한다.
                if (_shades[i] != IrisColor.White && _rushing) continue;
                dyed |= _shades[i] != IrisColor.White;
                _tinted[i] = _shades[i];
            }
            if (!dyed || !play) return;
            // 앞서 울리던 여운을 거두어 같은 음이 겹쳐 커지지 않게 한다.
            GameSound.Stop(SoundCue.ScopeTint);
            GameSound.Play(SoundCue.ScopeTint);
        }

        /// <summary>고리를 잡고 있는 동안 표적이 켜지는 순간마다 확인음을 volume 배율로 낸다. 켜진 표적과 소리 낸 표적을 _touched와 _rung에 기억한다. 빛이 떠난 표적은 다시 울리게 _settled에서 지운다.</summary>
        internal void Touch(float volume)
        {
            bool hit = false;
            for (int i = 0; i < Lit.Length; i++)
            {
                bool lit = Lit[i] && !_touched[i];
                hit |= lit;
                _rung[i] |= lit;
                _touched[i] = Lit[i];
                _settled[i] &= Lit[i];
            }
            if (!hit) return;
            // 이 표적과 함께 꺾인 빛은 놓을 때 굴절음을 다시 내지 않는다.
            _chimed = true;
            _bends = CountBends();
            Chime(volume);
        }

        /// <summary>울리고 있던 표적 확인음을 줄여 끊고 새 확인음을 volume 배율로 낸다. 최소 간격은 적용하지 않는다.</summary>
        private static void Chime(float volume)
        {
            GameSound.Stop(SoundCue.ScopeTargetChime);
            GameSound.Play(SoundCue.ScopeTargetChime, volume, true);
        }

        /// <summary>지금 광선 가운데 굴절 벽에서 꺾인 광선의 수를 반환한다.</summary>
        private int CountBends()
        {
            int bends = 0;
            for (int i = 0; i < RayCount; i++) if (Rays[i].Bend.HasValue) bends++;
            return bends;
        }

        /// <summary>정지한 광선의 굴절과 표적을 직전 결과와 비교하고 play가 켜져 있으면 새 연결음을 재생한다. 잡은 동안 이미 울린 표적에 맞춘 채 놓았으면 다시 내지 않는다. 다음에 잡을 때 견줄 표적 상태도 맞춘다.</summary>
        internal void Settle(bool play)
        {
            int bends = CountBends();
            bool hit = false;
            for (int i = 0; i < Lit.Length; i++) hit |= Lit[i] && !_settled[i] && !_rung[i];
            if (play)
            {
                if (bends > _bends) GameSound.Play(SoundCue.ScopeDeflect);
                // 마지막 표적도 켜지는 소리를 내고, 판 완성 소리가 그 뒤를 잇는다.
                if (hit) GameSound.Play(SoundCue.ScopeTargetLit);
                // 표적이 켜지는 순간을 놓치지 않게 또렷한 확인음을 낸다. 판이 완성되는 순간에는 완성 소리와 겹치지 않게 내지 않는다.
                if (hit && !Complete) Chime(1f);
            }
            _bends = bends;
            Array.Copy(Lit, _settled, Lit.Length);
            Array.Copy(Lit, _touched, Lit.Length);
            Array.Clear(_rung, 0, _rung.Length);
            _chimed = false;
        }

        /// <summary>고리별 표시 각도를 사용해 광선 경로와 점등된 표적 목록을 갱신한다.</summary>
        private void Trace()
        {
            Array.Copy(Lit, _before, Lit.Length);
            Array.Clear(Lit, 0, Lit.Length);
            Pieces.Clear();
            RayCount = 0;
            for (int emitter = 0; emitter < Stage.Layout.NodeCount; emitter++)
            {
                IrisBeamPath ray = Hold(Stage.Trace(this, emitter, HalfWidth, GOAL, true));
                if (Stage.UsesColor)
                {
                    ray = Stage.Dye(this, ray, HalfWidth, Pieces);
                    _shades[emitter] = Pieces[^1].Color;
                }
                Record(ray);
                if (!ray.Split) continue;
                for (int i = 0; i < 3; i++)
                    Record(Hold(Stage.TraceBranch(this, ray, i, HalfWidth, GOAL)));
            }
            // 놓은 뒤 고리가 미끄러지는 동안에도 빛이 떠난 표적과 굴절은 새로 닿을 때 다시 소리 나게 한다.
            for (int i = 0; i < Lit.Length; i++) _rung[i] &= Lit[i];
            if (_chimed) _bends = Mathf.Min(_bends, CountBends());
        }

        /// <summary>고리가 빠르게 도는 동안 꺼져 있던 표적에 닿은 ray를 표적에 닿지 않은 경로로 바꿔 반환한다.</summary>
        private IrisBeamPath Hold(IrisBeamPath ray)
        {
            bool held = _rushing && ray.Target >= 0 && !_before[ray.Target];
            return held ? new IrisBeamPath(ray.Origin, ray.End, -1, ray.Bend, ray.Split) : ray;
        }

        /// <summary>ray의 경로를 그릴 목록에 넣고 도달한 표적을 켠다.</summary>
        private void Record(IrisBeamPath ray)
        {
            Rays[RayCount++] = ray;
            if (ray.Target >= 0) Lit[ray.Target] = true;
        }
    }
}
