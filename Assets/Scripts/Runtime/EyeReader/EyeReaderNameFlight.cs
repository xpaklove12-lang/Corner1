using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 창에서 누른 이름이 가루로 부서져 이름 라벨까지 날아가 다시 맺히는 연출. 가루가 닿는 만큼 라벨의 새 이름이 앞 글자부터 나타나고, 다 닿으면 라벨이 한 번 튄다.
    /// 이름을 지울 때는 라벨의 이름이 가루로 부서져 아래로 흩어진다. 가루는 날아가는 글 하나에 점 글자를 여럿 쓰고 글자마다 자리를 옮겨 그린다.
    /// 이름을 적는 창들이 라벨 글을 쓴 뒤에 덮도록 그 창들보다 늦게 돈다.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class EyeReaderNameFlight : MonoBehaviour
    {
        private const char DUST_GLYPH = '·';

        [Header("연결")]
        [Tooltip("가루를 그리는 글. 창 안 맨 뒤 자식으로 두어 다른 글 위에 그린다")]
        [SerializeField] private TMP_Text _flyer;
        [Tooltip("이름 라벨의 글")]
        [SerializeField] private TMP_Text _label;
        [Tooltip("가루가 다 닿을 때 튀는 라벨 칸")]
        [SerializeField] private RectTransform _box;

        [Header("가루")]
        [Tooltip("이름 하나가 부서지는 가루 수")]
        [SerializeField, Range(4, 60)] private int _dustCount = 24;
        [Tooltip("가루 한 알의 크기. 점 글자 크기에 곱한다")]
        [SerializeField, Min(0.1f)] private float _dustSize = 1.6f;

        [Header("부서지기")]
        [Tooltip("누른 이름 자리에서 가루가 생겨 퍼지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _breakSeconds = 0.1f;
        [Tooltip("부서질 때 가루가 이름 밖으로 퍼지는 거리. 창 좌표 단위다")]
        [SerializeField, Min(0f)] private float _breakSpread = 10f;

        [Header("날아가기")]
        [Tooltip("가루 한 알이 라벨까지 날아가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _flySeconds = 0.26f;
        [Tooltip("가루가 출발하는 시간 차의 최대(초)")]
        [SerializeField, Min(0f)] private float _staggerSeconds = 0.12f;
        [Tooltip("날아가는 길이 위로 휘는 높이. 창 좌표 단위다")]
        [SerializeField] private float _arcHeight = 60f;
        [Tooltip("가루마다 길이 옆으로 벌어지는 정도. 창 좌표 단위다")]
        [SerializeField, Min(0f)] private float _scatter = 40f;

        [Header("닿기")]
        [Tooltip("다 닿을 때 라벨 칸이 커지는 배율")]
        [SerializeField, Min(1f)] private float _pulseScale = 1.08f;
        [Tooltip("라벨 칸이 커졌다 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _pulseSeconds = 0.18f;

        [Header("지우기")]
        [Tooltip("지울 때 라벨의 이름이 가루로 흩어지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _vanishSeconds = 0.3f;
        [Tooltip("지울 때 가루가 떨어지는 거리. 창 좌표 단위다")]
        [SerializeField, Min(0f)] private float _vanishFall = 50f;

        private enum Phase { None, Flying, Vanishing }

        private Phase _phase;
        private float _timer;
        private float _pulse = 1f;
        // 연출하는 동안 라벨에 남겨 둘 글과, 그동안 창이 쓴 새 글
        private string _before;
        private string _after;
        // 날아오는 이름, 또는 지우는 이름
        private string _name;
        private Vector3[] _start = new Vector3[0];
        private Vector3[] _bend = new Vector3[0];
        private Vector3[] _end = new Vector3[0];
        private float[] _delay = new float[0];
        // 점 글자마다 가운데에서 네 꼭짓점까지의 거리
        private Vector3[] _corners = new Vector3[0];

        void Awake()
        {
            _flyer.enabled = false;
        }

        void LateUpdate()
        {
            TickPulse(Time.deltaTime);
            if (_phase == Phase.None) return;
            if (_label.text != _before && _label.text != _after) _after = _label.text;
            _timer += Time.deltaTime;
            if (_phase == Phase.Flying) TickFlying();
            else TickVanishing();
        }

        /// <summary>
        /// 누른 이름을 그 자리에서 가루로 부숴 라벨로 날려 보낸다. 하던 연출이 있으면 끝낸 것으로 치고 새로 시작한다.
        /// name(라벨에 적힐 이름)과 source(누른 이름이 놓인 네모)를 사용하며, 가루의 길과 연출 상태를 바꾼다.
        /// </summary>
        public void Fly(string name, RectTransform source)
        {
            Begin(Phase.Flying, name);
            Rect from = AreaIn(source);
            Rect to = LandingArea(name);
            for (int i = 0; i < _dustCount; i++)
            {
                _start[i] = PointIn(from);
                _end[i] = PointIn(to);
                Vector3 side = Vector3.Cross(_end[i] - _start[i], Vector3.forward).normalized;
                _bend[i] = (_start[i] + _end[i]) * 0.5f + Vector3.up * _arcHeight + side * Random.Range(-_scatter, _scatter);
                _delay[i] = Random.Range(0f, _staggerSeconds);
            }
        }

        /// <summary>
        /// 라벨의 이름을 가루로 부숴 아래로 흩어지게 한 뒤 새 글로 바꾼다.
        /// name(지우는 이름)과 지금 라벨의 글을 사용하며, 가루의 길과 연출 상태를 바꾼다.
        /// </summary>
        public void Vanish(string name)
        {
            Begin(Phase.Vanishing, name);
            Rect from = NameArea(_label, name);
            for (int i = 0; i < _dustCount; i++)
            {
                _start[i] = PointIn(from);
                _end[i] = _start[i] + new Vector3(Random.Range(-_scatter, _scatter) * 0.5f, -_vanishFall * Random.Range(0.5f, 1f), 0f);
                _bend[i] = (_start[i] + _end[i]) * 0.5f;
                _delay[i] = Random.Range(0f, _vanishSeconds * 0.3f);
            }
        }

        /// <summary>
        /// 새 연출을 시작한다. 하던 연출은 끝난 것으로 치고, 지금 라벨에 보이는 글을 연출 동안 남긴다. 가루로 쓸 점 글자를 날아가는 글에 쓴다.
        /// phase, name, _dustCount를 사용하며, _phase, _timer, _before, _after, _name, 가루 배열과 날아가는 글을 바꾼다.
        /// </summary>
        private void Begin(Phase phase, string name)
        {
            if (_phase != Phase.None && _after != null) _label.text = _after;
            _label.ForceMeshUpdate();
            _phase = phase;
            _timer = 0f;
            _before = _label.text;
            _after = null;
            _name = name;
            if (_start.Length != _dustCount)
            {
                _start = new Vector3[_dustCount];
                _bend = new Vector3[_dustCount];
                _end = new Vector3[_dustCount];
                _delay = new float[_dustCount];
            }
            _flyer.rectTransform.localScale = Vector3.one;
            _flyer.text = new string(DUST_GLYPH, _dustCount);
            _flyer.enabled = true;
            _flyer.ForceMeshUpdate();
            RememberCorners();
        }

        /// <summary>
        /// 가루가 부서져 날아가고, 닿은 만큼 라벨의 새 이름을 앞 글자부터 보인다. 다 닿으면 연출을 끝낸다.
        /// _timer, 가루의 길과 시간, _after를 사용하며, 가루 자리와 투명도, 라벨의 글과 글자 투명도를 바꾼다.
        /// </summary>
        private void TickFlying()
        {
            int arrived = 0;
            for (int i = 0; i < _dustCount; i++)
            {
                float flight = Mathf.Clamp01((_timer - _breakSeconds - _delay[i]) / _flySeconds);
                if (flight >= 1f)
                {
                    arrived++;
                    PlaceDust(i, _end[i], 0f);
                    continue;
                }
                if (flight <= 0f)
                {
                    // 부서지는 동안에는 이름 자리에서 생겨나 조금 퍼진다.
                    float born = Mathf.Clamp01(_timer / _breakSeconds);
                    Vector3 spread = (_start[i] - _bend[i]).normalized * -_breakSpread * born * 0.3f;
                    PlaceDust(i, _start[i] + spread, born);
                    continue;
                }
                float eased = flight * flight * (3f - 2f * flight);
                PlaceDust(i, Bezier(_start[i], _bend[i], _end[i], eased), 1f);
            }
            _flyer.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
            if (arrived == 0 || _after == null)
            {
                _label.text = _before;
                if (arrived < _dustCount) return;
            }
            if (arrived < _dustCount)
            {
                _label.text = _after;
                HideName(_label, _name, (float)arrived / _dustCount);
                return;
            }
            Land(true);
        }

        /// <summary>
        /// 라벨의 이름을 감추고 그 자리의 가루를 아래로 흩어 떨어뜨린다. 다 떨어지면 연출을 끝낸다.
        /// _timer, _vanishSeconds, 가루의 길을 사용하며, 가루 자리와 투명도, 라벨의 글과 글자 투명도를 바꾼다.
        /// </summary>
        private void TickVanishing()
        {
            float done = 0f;
            for (int i = 0; i < _dustCount; i++)
            {
                float fall = Mathf.Clamp01((_timer - _delay[i]) / (_vanishSeconds - _delay[i]));
                done = Mathf.Max(done, fall);
                PlaceDust(i, Vector3.Lerp(_start[i], _end[i], fall * fall), 1f - fall);
            }
            _flyer.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
            if (_timer < _vanishSeconds)
            {
                _label.text = _before;
                HideName(_label, _name, 0f);
                return;
            }
            Land(false);
        }

        /// <summary>
        /// 연출을 끝내고 라벨에 새 글을 다 보인다. 날아온 이름이면 라벨 칸을 튀게 한다.
        /// bounce와 _after를 사용하며, 라벨의 글, 가루, _pulse, _phase를 바꾼다.
        /// </summary>
        private void Land(bool bounce)
        {
            if (_after != null) _label.text = _after;
            _label.ForceMeshUpdate();
            if (bounce) _pulse = 0f;
            _flyer.enabled = false;
            _phase = Phase.None;
        }

        /// <summary>
        /// 점 글자마다 가운데에서 네 꼭짓점까지의 거리를 기억한다. 가루 크기를 곱해 둔다.
        /// 날아가는 글의 글자 자리와 _dustSize를 사용하며, _corners를 바꾼다.
        /// </summary>
        private void RememberCorners()
        {
            TMP_TextInfo info = _flyer.textInfo;
            _corners = new Vector3[_dustCount * 4];
            for (int i = 0; i < _dustCount && i < info.characterCount; i++)
            {
                TMP_CharacterInfo character = info.characterInfo[i];
                if (!character.isVisible) continue;
                Vector3[] vertices = info.meshInfo[character.materialReferenceIndex].vertices;
                Vector3 center = (vertices[character.vertexIndex] + vertices[character.vertexIndex + 2]) * 0.5f;
                for (int k = 0; k < 4; k++) _corners[i * 4 + k] = (vertices[character.vertexIndex + k] - center) * _dustSize;
            }
        }

        /// <summary>
        /// 가루 한 알을 날아가는 글 좌표의 한 점에 그린다.
        /// index(가루 번호), point, alpha와 _corners를 사용하며, 그 점 글자의 꼭짓점과 투명도를 바꾼다.
        /// </summary>
        private void PlaceDust(int index, Vector3 point, float alpha)
        {
            TMP_TextInfo info = _flyer.textInfo;
            if (index >= info.characterCount) return;
            TMP_CharacterInfo character = info.characterInfo[index];
            if (!character.isVisible) return;
            TMP_MeshInfo mesh = info.meshInfo[character.materialReferenceIndex];
            byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
            for (int k = 0; k < 4; k++)
            {
                mesh.vertices[character.vertexIndex + k] = point + _corners[index * 4 + k];
                mesh.colors32[character.vertexIndex + k].a = a;
            }
        }

        /// <summary>
        /// 라벨 칸을 한 번 커졌다 돌아오게 한다.
        /// dt, _pulse, _pulseSeconds, _pulseScale을 사용하며, _pulse와 라벨 칸의 크기를 바꾼다.
        /// </summary>
        private void TickPulse(float dt)
        {
            if (_pulse >= 1f) return;
            _pulse = Mathf.Min(1f, _pulse + dt / _pulseSeconds);
            _box.localScale = Vector3.one * Mathf.Lerp(1f, _pulseScale, Mathf.Sin(_pulse * Mathf.PI));
        }

        /// <summary>
        /// 다른 오브젝트의 네모를 날아가는 글의 좌표로 옮긴다.
        /// area를 사용하며, 날아가는 글 좌표의 네모를 반환한다.
        /// </summary>
        private Rect AreaIn(RectTransform area)
        {
            Rect rect = area.rect;
            Vector3 min = _flyer.rectTransform.InverseTransformPoint(area.TransformPoint(rect.min));
            Vector3 max = _flyer.rectTransform.InverseTransformPoint(area.TransformPoint(rect.max));
            return Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
        }

        /// <summary>
        /// 이름이 맺힐 자리를 정한다. 라벨 글의 오른쪽 끝, 지금 이름이 놓인 자리에 새 이름 너비만큼이다.
        /// name과 라벨 글의 크기를 사용하며, 날아가는 글 좌표의 네모를 반환한다.
        /// </summary>
        private Rect LandingArea(string name)
        {
            RectTransform label = _label.rectTransform;
            Bounds bounds = _label.textBounds;
            Vector2 size = _label.GetPreferredValues(name);
            float right = bounds.size.x > 0f ? bounds.max.x : label.rect.xMin + size.x;
            float y = label.rect.center.y;
            Vector3 min = _flyer.rectTransform.InverseTransformPoint(label.TransformPoint(new Vector3(right - size.x, y - size.y * 0.3f, 0f)));
            Vector3 max = _flyer.rectTransform.InverseTransformPoint(label.TransformPoint(new Vector3(right, y + size.y * 0.3f, 0f)));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>
        /// 글 속 이름이 놓인 네모를 날아가는 글의 좌표로 구한다. 이름이 없으면 글 전체의 네모다.
        /// text와 name을 사용하며, 날아가는 글 좌표의 네모를 반환한다.
        /// </summary>
        private Rect NameArea(TMP_Text text, string name)
        {
            TMP_TextInfo info = text.textInfo;
            int first = text.GetParsedText().LastIndexOf(name, System.StringComparison.Ordinal);
            if (first < 0 || first + name.Length > info.characterCount) return AreaIn(text.rectTransform);
            TMP_CharacterInfo a = info.characterInfo[first];
            TMP_CharacterInfo b = info.characterInfo[first + name.Length - 1];
            Vector3 min = _flyer.rectTransform.InverseTransformPoint(text.transform.TransformPoint(new Vector3(a.origin, a.descender)));
            Vector3 max = _flyer.rectTransform.InverseTransformPoint(text.transform.TransformPoint(new Vector3(b.xAdvance, a.ascender)));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>
        /// 글 속 이름의 뒷글자들을 감춘다. 보일 비율만큼 앞 글자부터 보이고 나머지는 투명하게 한다.
        /// text, name, shown(0~1)을 사용하며, 그 글의 글자 투명도를 바꾼다.
        /// </summary>
        private static void HideName(TMP_Text text, string name, float shown)
        {
            text.ForceMeshUpdate();
            int first = text.GetParsedText().LastIndexOf(name, System.StringComparison.Ordinal);
            if (first < 0) return;
            TMP_TextInfo info = text.textInfo;
            int visible = Mathf.CeilToInt(shown * name.Length);
            for (int i = first + visible; i < first + name.Length && i < info.characterCount; i++)
            {
                TMP_CharacterInfo character = info.characterInfo[i];
                if (!character.isVisible) continue;
                Color32[] colors = info.meshInfo[character.materialReferenceIndex].colors32;
                for (int k = 0; k < 4; k++) colors[character.vertexIndex + k].a = 0;
            }
            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }

        /// <summary>
        /// 세 점으로 정한 휜 길 위의 한 점을 구한다.
        /// a(출발), b(휘는 점), c(도착), t(0~1)를 사용하며, 점을 반환한다.
        /// </summary>
        private static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }

        /// <summary>
        /// 네모 안의 아무 점을 고른다.
        /// area를 사용하며, 점을 반환한다.
        /// </summary>
        private static Vector3 PointIn(Rect area) => new Vector3(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax), 0f);
    }
}
