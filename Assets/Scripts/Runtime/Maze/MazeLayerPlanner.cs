using System.Collections.Generic;
using System.Linq;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 눈 미로 한 층의 구조를 미리 계획한다. 홍채 무늬 벽 자리와 막히는 단계, 깊이 우선 탐색으로 뚫을 벽, 바깥 문과 동공 입구 칸이다.
    /// 정해 둔 구조 씨앗이 있는 층은 파편을 정한 순서대로만 지나갈 수 있는 구조 중에서 고른다. 벽 오브젝트는 IrisMaze가 계획대로 짓는다.
    /// </summary>
    public class MazeLayerPlanner
    {
        // 깊이 하나를 한 미로로 만들 때 시험해 보는 구조 수. 그중 길이 가장 긴 것을 고른다.
        private const int DEPTH_PLAN_TRIES = 24;

        /// <summary>
        /// 한 층의 구조 계획. 뚫린 벽 자리와 바깥 문 칸, 동공 입구 칸을 담는다. 문이 없는 쪽은 -1이다.
        /// </summary>
        public sealed class LayerPlan
        {
            public readonly HashSet<(MazeWall.Kind, int, int)> Open = new HashSet<(MazeWall.Kind, int, int)>();
            public int Gate = -1;
            public int Pupil = -1;
        }

        private readonly IrisMaze _maze;
        // 손님의 홍채 무늬 장 목록. 파편을 읽을 때마다 한 장씩 숨은 벽으로 막힌다.
        private readonly List<IrisPatternSheet> _patternSheets = new List<IrisPatternSheet>();
        // 정해 둔 구조 씨앗 중 하나로만 만들 층과 그 씨앗 목록, 지켜야 할 파편 칸 순서, 빨간 문 앞 파편 순번
        private readonly List<int> _layerSeedPool = new List<int>();
        private readonly List<Vector2Int> _poolOrder = new List<Vector2Int>();
        private int _pooledLayer = -1;
        private int _poolAbyssGateAfter = -1;
        private int _complexityStages;
        // 마지막으로 알린 무늬 경고. 벽을 다시 만들 때마다 같은 경고를 반복하지 않는다.
        private string _lastPatternWarning = "";

        /// <summary>
        /// 계획할 미로를 받아 만든다.
        /// maze(고리, 칸, 층 모양과 씨앗을 읽을 미로)를 사용하며, 계획할 대상을 정한다.
        /// </summary>
        public MazeLayerPlanner(IrisMaze maze) => _maze = maze;

        /// <summary>정해 둔 구조 씨앗으로 만드는 층. 없으면 -1이다</summary>
        public int PooledLayer => _pooledLayer;

        /// <summary>무늬 장이 모두 막히기까지의 단계 수. 0이면 무늬를 쓰지 않는다.</summary>
        public int ComplexityStages { get => _complexityStages; set => _complexityStages = Mathf.Max(0, value); }

        /// <summary>
        /// 홍채 무늬 장 목록을 정한다. 다음 계획부터 무늬 벽으로 쓴다.
        /// sheets를 사용하며, 무늬 장 목록을 바꾼다.
        /// </summary>
        public void SetPatternSheets(IEnumerable<IrisPatternSheet> sheets)
        {
            _patternSheets.Clear();
            if (sheets != null) _patternSheets.AddRange(sheets.Where(sheet => sheet != null));
        }

        /// <summary>
        /// 층의 첫 고리와 끝 고리를 구한다.
        /// layer를 사용하며, r0과 r1을 돌려준다.
        /// </summary>
        public void RingsOf(int layer, out int r0, out int r1)
        {
            r0 = layer * _maze.RingsPerLayer;
            r1 = Mathf.Min(_maze.Rings - 1, r0 + _maze.RingsPerLayer - 1);
        }

        /// <summary>
        /// 정해 둔 구조 씨앗 목록을 그 층에 쓰게 한다. 그 층을 새로 만들 때마다 목록 중 지금 설정에서도 순서를 지키는 것 하나로만 만든다.
        /// layer, seeds(비우면 무작위), orderedCells(지켜야 할 파편 칸 순서), abyssGateAfter를 사용하며, 씨앗 목록과 순서 칸을 바꾼다. 순서 칸이 없거나 그 층 밖이면 무작위로 만든다.
        /// </summary>
        public void SetSeedPool(int layer, IReadOnlyList<int> seeds, IReadOnlyList<Vector2Int> orderedCells, int abyssGateAfter)
        {
            _layerSeedPool.Clear();
            _poolOrder.Clear();
            _pooledLayer = -1;
            _poolAbyssGateAfter = abyssGateAfter;
            if (seeds == null || seeds.Count == 0) return;
            RingsOf(layer, out int r0, out int r1);
            if (orderedCells == null || orderedCells.Any(c => c.x < r0 || c.x > r1))
            {
                Debug.LogWarning($"[미로] {layer}층 순서 파편을 그 층에서 찾지 못해 구조 씨앗을 쓰지 않고 무작위로 만든다.", _maze);
                return;
            }
            // 빨간 문 앞 파편이 순서 목록에 없으면 빨간 문 자리는 따지지 않고 파편 순서만 지킨다.
            if (abyssGateAfter < -1 || abyssGateAfter >= orderedCells.Count)
            {
                Debug.LogWarning($"[미로] 빨간 문 앞 파편이 순서 목록에 없어 빨간 문 자리는 따지지 않는다.", _maze);
                _poolAbyssGateAfter = -1;
            }
            _layerSeedPool.AddRange(seeds);
            _poolOrder.AddRange(orderedCells);
            _pooledLayer = layer;
        }

        /// <summary>
        /// 층 구조 씨앗 firstSeed부터 tries개를 시험해, 입구에서 orderedCells 순서대로만 닿을 수 있는 구조를 모은다.
        /// 숨은 벽은 모두 열린 것으로 보고 따진다. abyssGateAfter(0 이상)를 주면 그 번째 칸을 지나야 동공 입구에 닿는 구조만 고른다.
        /// layer, orderedCells(고리, 칸), abyssGateAfter, firstSeed, tries와 지금 무늬 장 설정을 사용하며, 맞는 씨앗과 그 구조의 입구 칸 목록을 반환한다.
        /// </summary>
        public List<(int seed, int gate)> FindOrderedSeeds(int layer, IReadOnlyList<Vector2Int> orderedCells, int abyssGateAfter, int firstSeed, int tries)
        {
            var found = new List<(int seed, int gate)>();
            RingsOf(layer, out int r0, out int r1);
            // 바깥 문이 없는 층은 입구를 정할 수 없어 따지지 않는다.
            if (r0 <= 0 || r0 > _maze.Rings - 1) return found;
            List<(MazeWall.Kind, int, int)> keys = LayerWallKeys(r0, r1);
            Dictionary<(MazeWall.Kind, int, int), int> pattern = PlanPattern(new HashSet<(MazeWall.Kind, int, int)>(keys), layer, r0, r1, new List<string>());
            for (int i = 0; i < tries; i++)
            {
                LayerPlan plan = PlanLayer(firstSeed + i, r0, r1, keys, pattern);
                if (KeepsVisitOrder(plan, r0, r1, pattern, orderedCells, abyssGateAfter)) found.Add((firstSeed + i, plan.Gate));
            }
            return found;
        }

        /// <summary>
        /// 층을 지을 계획을 만든다. 벽 자리, 무늬 벽과 막히는 단계를 정하고, 구조 씨앗을 골라 뚫을 벽과 문 칸을 정한다.
        /// layerIndex, r0, r1, keepGateRing, keepGateSector(문을 같은 자리에 둘 고리와 칸), warnings(무늬에서 뺀 벽을 적을 목록)를 사용하며,
        /// 층 구조 계획을 반환하고 keys(벽 자리)와 pattern(무늬 벽 자리별 막히는 단계)을 돌려준다.
        /// </summary>
        public LayerPlan Plan(int layerIndex, int r0, int r1, int keepGateRing, int keepGateSector, List<string> warnings,
            out List<(MazeWall.Kind, int, int)> keys, out Dictionary<(MazeWall.Kind, int, int), int> pattern)
        {
            keys = LayerWallKeys(r0, r1);
            pattern = PlanPattern(new HashSet<(MazeWall.Kind, int, int)>(keys), layerIndex, r0, r1, warnings);
            return PlanLayer(PickLayerSeed(layerIndex, r0, r1, keys, pattern, keepGateRing, keepGateSector), r0, r1, keys, pattern);
        }

        /// <summary>
        /// 깊이 하나(여러 층의 고리)를 한 미로로 계획한다. 구조를 여러 번 만들어 보고, 입구에서 가장 안쪽 고리까지 길이 가장 긴 구조를 고른다.
        /// 입구는 entrance 칸(음수면 가장 바깥 고리 전체)이고, 동공 쪽 문 칸(Pupil)은 입구에서 길로 가장 먼 가장 안쪽 고리 칸이다.
        /// depth, r0, r1(깊이의 첫, 끝 고리), entrance, warnings와 미로 씨앗, 무늬 장을 사용하며, 구조 계획을 반환하고 keys와 pattern을 돌려준다.
        /// </summary>
        public LayerPlan PlanDepth(int depth, int r0, int r1, int entrance, List<string> warnings,
            out List<(MazeWall.Kind, int, int)> keys, out Dictionary<(MazeWall.Kind, int, int), int> pattern)
        {
            keys = LayerWallKeys(r0, r1);
            pattern = PlanPattern(new HashSet<(MazeWall.Kind, int, int)>(keys), depth, r0, r1, warnings);
            int baseSeed = _maze.Seed * 31 + depth * 13 + 5;
            LayerPlan best = null;
            int bestLength = -1;
            for (int i = 0; i < DEPTH_PLAN_TRIES; i++)
            {
                LayerPlan plan = PlanLayer(baseSeed + i * 101, r0, r1, keys, pattern);
                int[,] dist = PathDistances(plan, r0, r1, entrance);
                int far = 0;
                for (int s = 1; s < _maze.Sectors; s++)
                    if (dist[r1 - r0, s] > dist[r1 - r0, far]) far = s;
                plan.Gate = entrance;
                plan.Pupil = far;
                if (dist[r1 - r0, far] <= bestLength) continue;
                bestLength = dist[r1 - r0, far];
                best = plan;
            }
            return best;
        }

        /// <summary>
        /// 구조 계획에서 입구부터 각 칸까지 뚫린 벽으로만 가는 걸음 수를 구한다. 숨은 벽 자리는 막힌 것으로 본다.
        /// plan, r0, r1, entrance(음수면 가장 바깥 고리의 모든 칸에서 출발)를 사용하며, 칸마다 걸음 수(닿지 못하면 -1)를 담은 표를 반환한다.
        /// </summary>
        private int[,] PathDistances(LayerPlan plan, int r0, int r1, int entrance)
        {
            int sectors = _maze.Sectors;
            var dist = new int[r1 - r0 + 1, sectors];
            for (int r = 0; r <= r1 - r0; r++)
                for (int s = 0; s < sectors; s++) dist[r, s] = -1;
            var queue = new Queue<(int r, int s)>();
            for (int s = 0; s < sectors; s++)
            {
                if (entrance >= 0 && s != entrance) continue;
                dist[0, s] = 0;
                queue.Enqueue((r0, s));
            }
            var nbrs = new List<(int r, int s, (MazeWall.Kind, int, int) key)>();
            while (queue.Count > 0)
            {
                (int r, int s) cur = queue.Dequeue();
                CollectNeighbors(cur, r0, r1, nbrs);
                foreach ((int r, int s, (MazeWall.Kind, int, int) key) n in nbrs)
                {
                    if (dist[n.r - r0, n.s] >= 0 || !plan.Open.Contains(n.key)) continue;
                    dist[n.r - r0, n.s] = dist[cur.r - r0, cur.s] + 1;
                    queue.Enqueue((n.r, n.s));
                }
            }
            return dist;
        }

        /// <summary>
        /// 무늬 장에서 뺀 벽을 콘솔에 알린다. 지난번과 같은 내용이면 다시 알리지 않는다.
        /// warnings와 _lastPatternWarning을 사용하며, _lastPatternWarning을 바꾼다.
        /// </summary>
        public void ReportWarnings(List<string> warnings)
        {
            string text = string.Join("\n", warnings);
            if (text == _lastPatternWarning) return;
            _lastPatternWarning = text;
            if (text.Length > 0) Debug.LogWarning($"[홍채 무늬] {text}", _maze);
        }

        /// <summary>
        /// 문을 같은 자리에 둬야 하는 깜빡임에서, 구조 씨앗을 쓰는 층을 지금 구조 그대로 둬야 하는지 판단한다.
        /// 순서를 지키는 구조는 남아 있지만 방금 연 문 자리에 입구가 있는 구조가 없으면, 그 문이 있는 지금 구조를 둔다.
        /// keepLayer, keepGateRing, keepGateSector, 씨앗 목록, 지금 지어진 벽을 사용하며, 그대로 둬야 하면 true를 반환한다.
        /// </summary>
        public bool KeepsPooledLayer(int keepLayer, int keepGateRing, int keepGateSector)
        {
            if (_pooledLayer < 0 || _pooledLayer == keepLayer || keepGateRing < 0 || _layerSeedPool.Count == 0) return false;
            RingsOf(_pooledLayer, out int r0, out int r1);
            bool fixGate = r0 > 0 && keepGateRing == r0 - 1;
            bool fixPupil = r1 == _maze.Rings - 1 && keepGateRing == r1;
            if (!fixGate && !fixPupil) return false;
            MazeLayer layer = _maze.GetLayer(_pooledLayer);
            if (layer == null || layer.transform.Find(MazeLayer.WALL_CONTAINER_NAME) == null) return false;
            List<(MazeWall.Kind, int, int)> keys = LayerWallKeys(r0, r1);
            Dictionary<(MazeWall.Kind, int, int), int> pattern = PlanPattern(new HashSet<(MazeWall.Kind, int, int)>(keys), _pooledLayer, r0, r1, new List<string>());
            if (PooledCandidates(r0, r1, keys, pattern, keepGateRing, keepGateSector, out bool orderUsable).Count > 0 || !orderUsable) return false;
            // 문 자리를 빼면 순서를 지키는 구조가 남아 있을 때만 지금 구조를 둔다. 모두 깨졌으면 무작위로 만든다.
            return PooledCandidates(r0, r1, keys, pattern, -1, -1, out _).Count > 0;
        }

        /// <summary>
        /// 층 안 벽 자리를 만드는 순서대로 모은다. 고리마다 칸 사이 벽, 그 다음 안쪽 원호 벽 순이다.
        /// r0, r1(층의 첫, 끝 고리)과 칸 수를 사용하며, 벽 자리 목록을 반환한다.
        /// </summary>
        private List<(MazeWall.Kind, int, int)> LayerWallKeys(int r0, int r1)
        {
            var keys = new List<(MazeWall.Kind, int, int)>();
            for (int r = r0; r <= r1; r++)
            {
                for (int s = 0; s < _maze.Sectors; s++)
                {
                    keys.Add((MazeWall.Kind.Radial, r, s));
                    if (r < r1) keys.Add((MazeWall.Kind.Arc, r, s));
                }
            }
            return keys;
        }

        /// <summary>
        /// 이 층에 들어가는 홍채 무늬 벽 자리와 막히는 단계를 정한다. 장 순서대로 벽을 더하되, 더하면 층 안 칸이 끊기는 벽은 빼고 warnings에 적는다.
        /// 장 i는 1 + i * 단계 수 / 장 수 단계에 막혀, 장이 단계 수로 고르게 나뉜다.
        /// walls(층 안 벽 자리), layerIndex, r0, r1, 무늬 장, 단계 수를 사용하며, 벽 자리별 막히는 단계를 반환한다.
        /// </summary>
        private Dictionary<(MazeWall.Kind, int, int), int> PlanPattern(HashSet<(MazeWall.Kind, int, int)> walls, int layerIndex, int r0, int r1, List<string> warnings)
        {
            var pattern = new Dictionary<(MazeWall.Kind, int, int), int>();
            if (_complexityStages <= 0 || _patternSheets.Count == 0) return pattern;
            var keys = new List<(MazeWall.Kind kind, int ring, int sector)>();
            var closed = new HashSet<(MazeWall.Kind, int, int)>();
            for (int i = 0; i < _patternSheets.Count; i++)
            {
                int stage = 1 + i * _complexityStages / _patternSheets.Count;
                keys.Clear();
                _patternSheets[i].CollectWalls(_maze.Sectors, keys);
                int dropped = 0;
                foreach ((MazeWall.Kind kind, int ring, int sector) k in keys)
                {
                    // 다른 층의 벽은 이 층의 무늬가 아니다.
                    if (k.ring < r0 || k.ring > r1) continue;
                    var key = (k.kind, k.ring, k.sector);
                    // 층 안에 없는 자리는 층 경계 원호뿐이다. 경계는 문 자리라 무늬로 쓰지 않는다.
                    if (!walls.Contains(key)) { dropped++; continue; }
                    if (pattern.ContainsKey(key)) continue;
                    closed.Add(key);
                    if (!IsLayerConnected(r0, r1, closed)) { closed.Remove(key); dropped++; continue; }
                    pattern[key] = stage;
                }
                if (dropped > 0) warnings.Add($"'{_patternSheets[i].Name}' 장의 벽 {dropped}개를 {layerIndex}층에서 뺐다 (층 경계 원호이거나, 막으면 칸이 갇힘).");
            }
            return pattern;
        }

        /// <summary>
        /// closed 자리가 모두 막혀도 층 안의 모든 칸이 이어져 있는지 확인한다.
        /// r0, r1(층의 첫, 끝 고리)과 closed를 사용하며, 이어져 있으면 true를 반환한다.
        /// </summary>
        private bool IsLayerConnected(int r0, int r1, HashSet<(MazeWall.Kind, int, int)> closed)
        {
            int sectors = _maze.Sectors;
            int cellCount = (r1 - r0 + 1) * sectors;
            bool[] seen = new bool[cellCount];
            var queue = new Queue<(int r, int s)>();
            var nbrs = new List<(int r, int s, (MazeWall.Kind, int, int) key)>();
            seen[0] = true;
            queue.Enqueue((r0, 0));
            int reached = 1;
            while (queue.Count > 0)
            {
                CollectNeighbors(queue.Dequeue(), r0, r1, nbrs);
                foreach ((int r, int s, (MazeWall.Kind, int, int) key) n in nbrs)
                {
                    int index = (n.r - r0) * sectors + n.s;
                    if (seen[index] || closed.Contains(n.key)) continue;
                    seen[index] = true;
                    reached++;
                    queue.Enqueue((n.r, n.s));
                }
            }
            return reached == cellCount;
        }

        /// <summary>
        /// 층 구조 씨앗으로 뚫을 벽 자리와 문 칸을 정한다. 무작위 깊이 우선 탐색으로 모든 칸을 잇고, 일부 벽을 더 뚫어 돌아가는 길을 만든다.
        /// layerSeed, r0, r1, keys(벽 자리 목록), pattern(무늬 벽 자리), 더 뚫는 비율을 사용하며, 층 구조 계획을 반환한다.
        /// </summary>
        private LayerPlan PlanLayer(int layerSeed, int r0, int r1, List<(MazeWall.Kind, int, int)> keys, Dictionary<(MazeWall.Kind, int, int), int> pattern)
        {
            int sectors = _maze.Sectors;
            var plan = new LayerPlan();
            var rng = new System.Random(layerSeed);
            bool[,] vis = new bool[r1 - r0 + 1, sectors];
            var stack = new Stack<(int r, int s)>();
            var start = (r: r0, s: rng.Next(sectors));
            vis[start.r - r0, start.s] = true;
            stack.Push(start);
            var nbrs = new List<(int r, int s, (MazeWall.Kind, int, int) key)>();
            while (stack.Count > 0)
            {
                (int r, int s) cur = stack.Peek();
                CollectNeighbors(cur, r0, r1, nbrs);
                // 무늬 벽 자리는 뚫지 않는다. 무늬는 층이 끊기지 않게 골라 두었으므로 모든 칸에 닿는다.
                nbrs.RemoveAll(n => vis[n.r - r0, n.s] || pattern.ContainsKey(n.key));
                if (nbrs.Count == 0) { stack.Pop(); continue; }
                (int r, int s, (MazeWall.Kind, int, int) key) n = nbrs[rng.Next(nbrs.Count)];
                plan.Open.Add(n.key);
                vis[n.r - r0, n.s] = true;
                stack.Push((n.r, n.s));
            }
            foreach ((MazeWall.Kind, int, int) k in keys)
                if (!plan.Open.Contains(k) && !pattern.ContainsKey(k) && rng.NextDouble() < _maze.LoopChance) plan.Open.Add(k);
            if (r0 > 0) plan.Gate = rng.Next(sectors);
            if (r1 == _maze.Rings - 1) plan.Pupil = rng.Next(sectors);
            return plan;
        }

        /// <summary>
        /// 층을 만들 구조 씨앗을 고른다. 정해 둔 씨앗 목록이 있는 층이면 그중 하나를, 아니면 미로 씨앗에서 나온 값을 쓴다.
        /// 지금 벽 설정과 파편 자리에서 순서를 지키는 구조만 고르고, 문을 같은 자리에 둬야 하면 그 자리에 문이 있는 구조만 고른다.
        /// layerIndex, r0, r1, keys, pattern, keepGateRing, keepGateSector, 미로 씨앗, 씨앗 목록, 순서 칸을 사용하며, 층 구조 씨앗을 반환한다.
        /// </summary>
        private int PickLayerSeed(int layerIndex, int r0, int r1, List<(MazeWall.Kind, int, int)> keys, Dictionary<(MazeWall.Kind, int, int), int> pattern, int keepGateRing, int keepGateSector)
        {
            int baseSeed = _maze.Seed * 31 + layerIndex * 7 + 1;
            if (layerIndex != _pooledLayer || _layerSeedPool.Count == 0) return baseSeed;
            List<int> candidates = PooledCandidates(r0, r1, keys, pattern, keepGateRing, keepGateSector, out bool orderUsable);
            if (candidates.Count == 0)
            {
                string why = orderUsable ? "지금 설정에서 순서를 지키는 구조가 없어" : "순서 파편 칸이 지금 미로 칸 수 밖이라";
                Debug.LogWarning($"[미로] {layerIndex}층 구조 씨앗 중 {why} 무작위로 만든다. 편집기 메뉴로 구조를 다시 고른다.", _maze);
                return baseSeed;
            }
            return candidates[((baseSeed % candidates.Count) + candidates.Count) % candidates.Count];
        }

        /// <summary>
        /// 정해 둔 구조 씨앗 중 지금 벽 설정과 파편 자리에서 순서를 지키고, 문을 같은 자리에 둬야 하면 그 자리에 문이 있는 것을 모은다.
        /// r0, r1, keys, pattern, keepGateRing, keepGateSector, 씨앗 목록, 순서 칸을 사용하며, 맞는 씨앗 목록을 반환하고
        /// 순서 칸이 지금 칸 수 안에 있어 따질 수 있었는지를 orderUsable로 돌려준다.
        /// </summary>
        private List<int> PooledCandidates(int r0, int r1, List<(MazeWall.Kind, int, int)> keys, Dictionary<(MazeWall.Kind, int, int), int> pattern, int keepGateRing, int keepGateSector, out bool orderUsable)
        {
            var candidates = new List<int>();
            // 상담을 불러온 뒤 칸 수가 바뀌면 저장한 칸 번호가 미로 밖일 수 있어 따지지 않는다.
            orderUsable = _poolOrder.All(c => c.x >= r0 && c.x <= r1 && c.y >= 0 && c.y < _maze.Sectors);
            if (!orderUsable) return candidates;
            bool fixGate = r0 > 0 && keepGateRing == r0 - 1;
            bool fixPupil = r1 == _maze.Rings - 1 && keepGateRing == r1;
            foreach (int seed in _layerSeedPool)
            {
                LayerPlan plan = PlanLayer(seed, r0, r1, keys, pattern);
                // 씨앗을 고른 뒤 벽 설정이나 파편 자리가 바뀌었으면 순서가 깨진 씨앗은 쓰지 않는다.
                if (!KeepsVisitOrder(plan, r0, r1, pattern, _poolOrder, _poolAbyssGateAfter)) continue;
                if (fixGate && plan.Gate != keepGateSector) continue;
                if (fixPupil && plan.Pupil != keepGateSector) continue;
                candidates.Add(seed);
            }
            return candidates;
        }

        /// <summary>
        /// 구조 계획에서 입구부터 orderedCells 순서대로만 닿을 수 있는지 판단한다. 각 칸을 막았을 때 그 뒤 칸들에 닿지 못해야 한다.
        /// plan, r0, r1, pattern(열린 것으로 보는 숨은 벽 자리), orderedCells, abyssGateAfter를 사용하며, 순서가 지켜지면 true를 반환한다.
        /// </summary>
        private bool KeepsVisitOrder(LayerPlan plan, int r0, int r1, Dictionary<(MazeWall.Kind, int, int), int> pattern, IReadOnlyList<Vector2Int> orderedCells, int abyssGateAfter)
        {
            var entrance = (r: r0, s: plan.Gate);
            for (int i = 0; i < orderedCells.Count; i++)
            {
                var blocked = (r: orderedCells[i].x, s: orderedCells[i].y);
                bool[,] reach = ReachInLayer(plan, r0, r1, pattern, entrance, blocked);
                for (int j = i + 1; j < orderedCells.Count; j++)
                    if (reach[orderedCells[j].x - r0, orderedCells[j].y]) return false;
                if (i == abyssGateAfter && plan.Pupil >= 0 && reach[r1 - r0, plan.Pupil]) return false;
            }
            return true;
        }

        /// <summary>
        /// 층 안에서 from 칸부터 blocked 칸을 지나지 않고 닿는 칸을 찾는다. 뚫린 벽과 숨은 벽 자리는 지날 수 있다.
        /// plan, r0, r1, pattern, from, blocked를 사용하며, 칸마다 닿는지를 담은 표를 반환한다.
        /// </summary>
        private bool[,] ReachInLayer(LayerPlan plan, int r0, int r1, Dictionary<(MazeWall.Kind, int, int), int> pattern, (int r, int s) from, (int r, int s) blocked)
        {
            bool[,] seen = new bool[r1 - r0 + 1, _maze.Sectors];
            if (from == blocked) return seen;
            var queue = new Queue<(int r, int s)>();
            var nbrs = new List<(int r, int s, (MazeWall.Kind, int, int) key)>();
            seen[from.r - r0, from.s] = true;
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                CollectNeighbors(queue.Dequeue(), r0, r1, nbrs);
                foreach ((int r, int s, (MazeWall.Kind, int, int) key) n in nbrs)
                {
                    if (seen[n.r - r0, n.s] || (n.r, n.s) == blocked) continue;
                    if (!plan.Open.Contains(n.key) && !pattern.ContainsKey(n.key)) continue;
                    seen[n.r - r0, n.s] = true;
                    queue.Enqueue((n.r, n.s));
                }
            }
            return seen;
        }

        /// <summary>
        /// 층 안 칸 cur의 이웃 칸과 그 사이 벽의 키를 모은다. 같은 고리의 양옆과 같은 층 안의 안쪽, 바깥쪽 칸이다.
        /// cur, r0, r1(층의 첫, 끝 고리)을 사용하며, nbrs를 다시 채운다.
        /// </summary>
        private void CollectNeighbors((int r, int s) cur, int r0, int r1, List<(int r, int s, (MazeWall.Kind, int, int) key)> nbrs)
        {
            nbrs.Clear();
            int sp = _maze.Mod(cur.s + 1);
            int sm = _maze.Mod(cur.s - 1);
            nbrs.Add((cur.r, sp, (MazeWall.Kind.Radial, cur.r, cur.s)));
            nbrs.Add((cur.r, sm, (MazeWall.Kind.Radial, cur.r, sm)));
            if (cur.r < r1) nbrs.Add((cur.r + 1, cur.s, (MazeWall.Kind.Arc, cur.r, cur.s)));
            if (cur.r > r0) nbrs.Add((cur.r - 1, cur.s, (MazeWall.Kind.Arc, cur.r - 1, cur.s)));
        }
    }
}
