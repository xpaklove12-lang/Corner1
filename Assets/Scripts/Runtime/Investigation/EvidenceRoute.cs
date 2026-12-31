using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>컴퓨터에 전송된 기록별로 현장 사진과 추적한 동선을 모니터에 함께 표시한다.</summary>
    public sealed class EvidenceRoute : MonoBehaviour
    {
        private const float LONGEST_STEP = .05f;

        [Header("사진 대조")]
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private RawImage _lens;
        [SerializeField] private RouteMap _map;
        [SerializeField] private RouteMap _largeMap;
        [SerializeField] private PhotoInvestigation _search;
        [Tooltip("렌즈에서 사라진 연출을 거꾸로 돌려 사진이 생겨나는 시간")]
        [SerializeField] private PhotoDigits _digits = new PhotoDigits();
        [SerializeField, Min(.1f)] private float _traceSeconds = .65f;
        private CaseDay _loaded;
        private Vector2[] _points;
        private string _shown;
        private int _displayedCount;
        private int _index = -1;
        private int _slot;
        private int _requested;
        private float _elapsed;
        private bool _restored;
        private Material _lensMaterial;
        private int _arrived = -1;
        private CaseDay.Shot _following;

        private CaseDay.Frame[] Frames => _reader.Day.Frames;
        internal int CurrentSlot => _restored ? _requested : _slot;
        internal RectTransform PhotoArea => _lens.rectTransform;
        /// <summary>새로 받은 사진이 숫자에서 생겨나는 중인지</summary>
        internal bool Forming => _arrived >= 0 && _shown != null && _elapsed < _digits.Seconds && _reader.PhotoInView;

        void Awake()
        {
            // 다른 창과 재질을 함께 쓰므로 원본만 숫자로 보이게 따로 만든다.
            _lensMaterial = new Material(_lens.material);
            _lens.material = _lensMaterial;
            LoadCase();
        }

        void OnDestroy() => Destroy(_lensMaterial);

        /// <summary>지금 보는 사건의 사진별 지도 좌표를 준비한다.</summary>
        private void LoadCase()
        {
            _loaded = _reader.Day;
            _points = new Vector2[Frames.Length];
            for (int i = 0; i < Frames.Length; i++) _points[i] = Frames[i].Point;
        }

        /// <summary>바꾼 눈의 사진을 읽고 보던 기록의 표시를 비운다. 기록을 다시 고르면 그 눈의 사진이 나온다.</summary>
        internal void ShowCase()
        {
            LoadCase();
            _slot = 0;
            _requested = 0;
            _restored = false;
            Display(null);
        }

        /// <summary>받은 순서 index의 사진을 중심과 배율까지 맞춰 다른 화면의 사진 칸 target에 넣는다.</summary>
        internal void Project(RawImage target, int index)
        {
            int count = _reader.Day.PhotosPerGroup;
            FillThumbnail(target, Frames[index / count].Photos[index % count]);
        }

        /// <summary>판독한 shot의 사진과 중심 및 배율을 사진 칸 target에 적용한다.</summary>
        private void FillThumbnail(RawImage target, CaseDay.Shot shot)
        {
            // 사진 속 글자를 지금 언어로 얹은 사진을 건다.
            target.texture = PicturePrinter.Of(shot.Photo);
            target.color = new Color(shot.Center.x, shot.Center.y, 1f / shot.Zoom, 1f);
        }

        void LateUpdate()
        {
            // 다음 날로 넘어가는 동안에는 날짜가 먼저 바뀌므로 채워 둔 사건이 아니면 그리지 않는다.
            if (_reader.Day != _loaded) return;
            string flag = _reader.DisplayFlag;
            if (flag == null && _shown != null) LookAway();
            else if (flag != _shown || (flag != null && _displayedCount != _reader.PhotoCount)) Display(flag);
            if (_index < 0 || string.IsNullOrEmpty(_shown)) return;
            // 카메라가 도착해 사진 창이 눈에 보일 때부터 숫자를 사진으로 모은다.
            float before = _elapsed;
            if (_reader.PhotoInView) _elapsed += Mathf.Min(Time.unscaledDeltaTime, LONGEST_STEP);
            // 칸을 채운 숫자가 사진으로 바뀌기 시작할 때 맞춰지는 소리를 한 번 낸다.
            float turnsAt = _digits.Seconds - _digits.CoveredAt;
            if (_arrived >= 0 && before < turnsAt && _elapsed >= turnsAt) GameSound.Play(SoundCue.PhotoAlign);
            if (_following == null) ShowDecoding(_elapsed);
            float trace = Mathf.Clamp01((_elapsed - _digits.Seconds) / _traceSeconds);
            if (_map.isActiveAndEnabled) _map.Trace(_points, -1, trace);
            if (_largeMap.isActiveAndEnabled) _largeMap.Trace(_points, -1, 1f);
        }

        /// <summary>사진 창에서 눈을 떼면 보던 사진과 지도는 모니터에 남겨 두고, 다시 볼 때 기록을 새로 고르게 한다. 떠난 동안에도 후보 검색이 이어지므로 보던 사진 묶음은 그대로 둔다.</summary>
        private void LookAway()
        {
            _shown = null;
            // 판독 연출 중에 떠나도 사진은 다 나온 모습으로 남긴다.
            ShowDecoding(_digits.Seconds);
        }

        /// <summary>
        /// 카메라가 도착한 뒤 seconds초가 지난 순간의 사진 칸을 그린다. 렌즈에서 사라진 연출을 거꾸로 돌려 숫자가 모여 사진이 되게 하고,
        /// 사진의 재질, 받았다는 글의 표시를 바꾼다.
        /// </summary>
        private void ShowDecoding(float seconds)
        {
            bool done = seconds >= _digits.Seconds;
            // 푸는 동안 앞서 받은 사진을 누르면 그 사진은 숫자 없이 보인다.
            if (done || _slot != _arrived) PhotoDigits.Clear(_lensMaterial);
            else _digits.Show(_lensMaterial, _digits.Seconds - seconds);
            _reader.ShowReceipt(_arrived < 0 || done);
        }

        /// <summary>표시할 기록 flag에 연결된 사진을 찾고 해당 위치까지의 경로와 판독 연출을 준비한다.</summary>
        private void Display(string flag)
        {
            // 같은 묶음에 새 사진이 들어오면 기록 이름이 그대로여도 최신 사진으로 이동한다.
            bool incoming = (_shown == null || _displayedCount < _reader.PhotoCount) && _reader.Reading && !_restored;
            _displayedCount = _reader.PhotoCount;
            _following = null;
            _shown = flag;
            _index = PhotoIndex(flag);
            int received = _index < 0 ? 0 : _search.ReceivedIn(_index);
            if (_index >= 0 && received == 0)
            {
                _index = -1;
                flag = null;
            }
            _lens.gameObject.SetActive(_index >= 0);
            _map.gameObject.SetActive(_index >= 0);
            if (_index < 0)
            {
                _arrived = -1;
                _reader.ShowReceipt(true);
                _search.ShowGroup(flag);
                return;
            }
            _arrived = incoming ? received - 1 : -1;
            _elapsed = incoming ? 0f : _digits.Seconds + _traceSeconds;
            if (incoming)
            {
                CaseDay.Shot shot = Frames[_index].Photos[_arrived];
                _digits.Find(shot.Looks, shot.Center);
            }
            ShowPhoto(incoming ? received - 1 : Mathf.Clamp(_requested, 0, received - 1));
            _requested = 0;
            _restored = false;
            _search.ShowGroup(flag);
        }

        /// <summary>공유 지도에서 대조하는 사건 day의 사진 index를 원본에 표시하고 사용자의 선택은 유지한다.</summary>
        internal void Follow(CaseDay day, int index)
        {
            CaseDay.Frame frame = day.Frames[index / day.PhotosPerGroup];
            int slot = index % day.PhotosPerGroup;
            if (_following == frame.Photos[slot]) return;
            _following = frame.Photos[slot];
            _elapsed = _digits.Seconds;
            _arrived = -1;
            ShowDecoding(_elapsed);
            FillThumbnail(_lens, _following);
        }

        /// <summary>공유 지도 대조 표시를 끝내고 현재 눈에서 선택했던 원본을 복원한다.</summary>
        internal void Unfollow()
        {
            if (_following == null) return;
            _following = null;
            FillThumbnail(_lens, Frames[_index].Photos[_slot]);
        }

        /// <summary>다시 여는 기록에 사진 번호 slot을 수신 연출 없이 적용하도록 예약한다.</summary>
        internal void Restore(int slot)
        {
            _requested = slot;
            _restored = true;
        }

        /// <summary>지정한 판 stage의 사진 slot을 표시한다. 다른 기록을 보고 있으면 사진 번호를 기억하고 해당 판을 연다.</summary>
        internal void OpenPhoto(int stage, int slot)
        {
            if (PhotoIndex(_shown) != stage)
            {
                _requested = slot;
                _reader.SelectGroup(stage);
                return;
            }
            ShowPhoto(slot);
            _search.Refresh();
        }

        /// <summary>단서 flag가 연결된 사진 묶음의 번호를 반환한다. 결론이나 빈 기록이면 음수다.</summary>
        internal int PhotoIndex(string flag) => Array.FindIndex(Frames, item => item.Flag == flag);

        /// <summary>번호 slot의 사진과 조사 글을 바꾸고 대조 중인 지도와 후보 선택은 유지한다.</summary>
        public void SelectPhoto(int slot)
        {
            if (_following != null || _index < 0 || slot >= _search.ReceivedIn(_index)) return;
            if (_search.Mapping && _reader.SiteFound) _search.SetMap(false);
            OpenPhoto(_index, slot);
        }

        /// <summary>현재 보기 방식을 유지하며 slot에 해당하는 사진을 갱신한다.</summary>
        internal void ShowPhoto(int slot)
        {
            _slot = slot;
            FillThumbnail(_lens, Frames[_index].Photos[slot]);
        }

    }
}
