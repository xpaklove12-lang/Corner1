using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 명단을 검색하는 동안 줄에서 안 맞는 사람을 걸러 내는 연출. 지금까지의 값에 맞는 사람만 이름순으로 훑다가 멈추고, 이번 값을 위에서부터 견주어 안 맞는 줄을 빼고 남은 줄을 위로 모은다.
    /// 줄에 나오는 사람은 모두 실제 명단에서 걸러진 사람이고, 마지막에 남은 줄이 그대로 검색 결과다.
    /// </summary>
    [Serializable]
    public class EyeReaderSieve
    {
        private const int MIXED_KEEP = 3;

        [Tooltip("훑는 동안 명단이 한 줄씩 올라가는 간격(초)")]
        [SerializeField, Min(0.01f)] private float _scanInterval = 0.09f;
        [Tooltip("가루가 닿기 이만큼 전에 훑기를 멈춰 줄을 읽을 수 있게 한다(초)")]
        [SerializeField, Min(0f)] private float _settleSeconds = 0.3f;
        [Tooltip("위에서부터 한 줄씩 맞는지 가려지는 간격(초)")]
        [SerializeField, Min(0.01f)] private float _judgeInterval = 0.06f;
        [Tooltip("다 가려진 뒤 안 맞는 줄이 빠지기까지 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = 0.2f;
        [Tooltip("안 맞는 줄이 사라지고 남은 줄이 위로 모이는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _closeSeconds = 0.25f;
        [Tooltip("맞는 줄의 바탕")]
        [SerializeField] private Color _keptBack = new Color(1f, 1f, 1f, 0.16f);
        [Tooltip("맞는 줄의 글자색")]
        [SerializeField] private Color _keptInk = Color.white;
        [Tooltip("안 맞는 줄의 글자색")]
        [SerializeField] private Color _droppedInk = new Color(0.86f, 0.89f, 0.9f, 0.18f);

        private PassengerManifest _manifest;
        private EyeReaderRow[] _rows;
        // 줄마다 원래 놓인 자리
        private Vector2[] _homes;
        private bool _active;
        // 지금까지 들어간 값에 모두 맞는 사람들. 이름순이다.
        private readonly List<PassengerManifest.Passenger> _pool = new List<PassengerManifest.Passenger>();
        // 지금 줄에 나와 있는 사람들. 위에서부터다.
        private readonly List<PassengerManifest.Passenger> _shown = new List<PassengerManifest.Passenger>();
        // 이번에 견줄 카테고리와 값
        private int _category;
        private int _option;
        private int _top;
        private float _scanTimer;
        private bool _settled;
        // 마지막 값인지. 남는 줄이 결과로 이어지도록 이름순의 맨 앞에서 멈춘다.
        private bool _last;
        private float _time;

        private float JudgeSeconds => _shown.Count * _judgeInterval + _holdSeconds;

        /// <summary>가루가 닿은 뒤 이번 값으로 거르기가 진행된 정도 (0~1)</summary>
        public float Progress => Mathf.Clamp01(_time / (JudgeSeconds + _closeSeconds));

        /// <summary>
        /// 두 사람을 이름순으로 견준다. 훑는 순서와 검색 결과의 순서가 같아야 남은 줄이 그대로 결과가 된다.
        /// a와 b를 사용하며, a가 앞이면 음수, 뒤면 양수를 반환한다.
        /// </summary>
        public static int ByName(PassengerManifest.Passenger a, PassengerManifest.Passenger b) =>
            string.Compare(Strings.Name(a.Name), Strings.Name(b.Name), StringComparison.CurrentCulture);

        /// <summary>
        /// 명단 전체를 이름순으로 놓고 검색을 시작한다.
        /// manifest(실종자 명단)와 rows(명단의 줄)를 사용하며, _pool과 줄의 원래 자리를 바꾼다.
        /// </summary>
        public void Begin(PassengerManifest manifest, EyeReaderRow[] rows)
        {
            _manifest = manifest;
            _rows = rows;
            if (_homes == null)
            {
                _homes = new Vector2[rows.Length];
                for (int i = 0; i < rows.Length; i++) _homes[i] = rows[i].Area.anchoredPosition;
            }
            _pool.Clear();
            _pool.AddRange(manifest.Passengers);
            _pool.Sort(ByName);
            _top = 0;
            _active = true;
        }

        /// <summary>
        /// 이번에 견줄 값을 받고, 지금까지의 값에 맞는 사람들을 다시 훑기 시작한다.
        /// category(카테고리 번호)와 option(값 번호), last(마지막 값인지)를 사용하며, 훑기 상태와 줄의 내용을 바꾼다.
        /// </summary>
        public void Load(int category, int option, bool last)
        {
            _last = last;
            _category = category;
            _option = option;
            _time = 0f;
            _scanTimer = 0f;
            _settled = false;
            WriteScan();
        }

        /// <summary>
        /// 가루가 날아가는 동안 명단을 이름순으로 한 줄씩 올린다. 가루가 닿을 때가 되면 견줄 사람들을 놓고 멈춘다.
        /// dt와 left(가루가 닿기까지 남은 시간)를 사용하며, _top과 줄의 내용을 바꾼다.
        /// </summary>
        public void Scan(float dt, float left)
        {
            if (_settled) return;
            if (left <= _settleSeconds)
            {
                Settle();
                return;
            }
            _scanTimer += dt;
            if (_scanTimer < _scanInterval || _pool.Count <= _rows.Length) return;
            _scanTimer = 0f;
            _top = (_top + 1) % _pool.Count;
            WriteScan();
        }

        /// <summary>
        /// 가루가 닿은 뒤 줄을 위에서부터 가리고, 안 맞는 줄을 뺀 다음 남은 줄을 위로 모은다.
        /// dt와 움직임 설정을 사용하며, _time과 줄의 색, 자리를 바꾼다. 다 모였으면 _pool을 맞는 사람으로 좁히고 true를 반환한다.
        /// </summary>
        public bool Judge(float dt)
        {
            if (!_settled) Settle();
            _time += dt;
            float close = Mathf.Clamp01((_time - JudgeSeconds) / _closeSeconds);
            // 빠지는 줄과 겹치지 않게 앞의 절반은 사라지기만 하고, 나머지 절반에 모인다.
            float fade = Mathf.Clamp01(1f - close * 2f);
            float slide = Mathf.SmoothStep(0f, 1f, close * 2f - 1f);
            int kept = 0;
            for (int i = 0; i < _shown.Count && _time >= i * _judgeInterval; i++)
            {
                if (Fits(_shown[i]))
                {
                    _rows[i].Paint(_keptBack, _keptInk);
                    _rows[i].Area.anchoredPosition = Vector2.Lerp(_homes[i], _homes[kept], slide);
                    kept++;
                    continue;
                }
                Color ink = _droppedInk;
                ink.a *= fade;
                _rows[i].Paint(Color.clear, ink);
            }
            if (close < 1f) return false;

            _pool.RemoveAll(person => !Fits(person));
            _shown.RemoveAll(person => !Fits(person));
            RestoreRows();
            WriteRows();
            return true;
        }

        /// <summary>
        /// 연출을 끝내고 줄을 원래 자리로 돌려놓는다. 도중에 멈출 때도 부른다.
        /// 입력값은 없으며, 줄의 자리와 _active를 바꾼다.
        /// </summary>
        public void End()
        {
            if (!_active) return;
            _active = false;
            RestoreRows();
        }

        /// <summary>
        /// 이번 값에 맞는 사람인지 본다.
        /// person과 _category, _option을 사용하며, 맞으면 true를 반환한다.
        /// </summary>
        private bool Fits(PassengerManifest.Passenger person) => _manifest.Matches(person, _category, _option);

        /// <summary>
        /// 견줄 사람들을 줄에 놓는다. 이번 값에 맞는 사람이 줄에 다 들어가면 모두 놓고, 남는 줄은 안 맞는 사람으로 채워 걸러지는 모습이 보이게 한다.
        /// _pool과 _top, 줄의 수, _last를 사용하며, _shown과 줄의 내용을 바꾼다.
        /// </summary>
        private void Settle()
        {
            _settled = true;
            if (_last) _top = 0;
            int fits = 0;
            foreach (PassengerManifest.Passenger person in _pool)
                if (Fits(person)) fits++;
            int others = _pool.Count - fits;
            int keep = fits <= _rows.Length ? fits : Mathf.Max(MIXED_KEEP, _rows.Length - others);
            int drop = Mathf.Min(others, _rows.Length - keep);

            _shown.Clear();
            for (int i = 0; i < _pool.Count; i++)
            {
                PassengerManifest.Passenger person = _pool[(_top + i) % _pool.Count];
                if (Fits(person) ? keep-- > 0 : drop-- > 0) _shown.Add(person);
            }
            _shown.Sort(ByName);
            WriteRows();
        }

        /// <summary>
        /// 훑는 자리부터 줄 수만큼의 사람을 줄에 쓴다.
        /// _pool과 _top을 사용하며, _shown과 줄의 내용을 바꾼다.
        /// </summary>
        private void WriteScan()
        {
            _shown.Clear();
            // 줄에 다 들어가는 수면 훑지 않고 그대로 놓는다.
            int top = _pool.Count <= _rows.Length ? 0 : _top % _pool.Count;
            for (int i = 0; i < _rows.Length && i < _pool.Count; i++) _shown.Add(_pool[(top + i) % _pool.Count]);
            WriteRows();
        }

        /// <summary>
        /// 줄마다 사람을 쓰고, 남는 줄은 비운다.
        /// _shown을 사용하며, 줄의 글과 표시 여부를 바꾼다.
        /// </summary>
        private void WriteRows()
        {
            for (int i = 0; i < _rows.Length; i++) _rows[i].Show(i < _shown.Count ? _shown[i] : null, "");
        }

        /// <summary>
        /// 줄을 모두 원래 자리로 돌려놓는다.
        /// _homes를 사용하며, 줄의 자리를 바꾼다.
        /// </summary>
        private void RestoreRows()
        {
            for (int i = 0; i < _rows.Length; i++) _rows[i].Area.anchoredPosition = _homes[i];
        }
    }
}
