using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>컴퓨터에 전송된 기록별로 현장 사진과 추적한 동선을 모니터에 함께 표시한다.</summary>
    public sealed class EvidenceRoute : MonoBehaviour
    {
        private const float EMPTY_SCAN = .01f;
        private const float LONGEST_STEP = .05f;
        private const float FIRST_LIGHT = .12f;

        [Header("사진 대조")]
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private RawImage _lens;
        [SerializeField] private RouteMap _map;
        [SerializeField] private RouteMap _largeMap;
        [SerializeField] private PhotoInvestigation _search;
        [SerializeField] private RawImage[] _thumbs;
        [SerializeField] private Image[] _borders;
        [SerializeField] private GameObject _sheet;
        [SerializeField] private RawImage[] _prints;
        [SerializeField] private string _destination;
        // 어긋난 줄이 맞물리며 사진이 나타나는 값 추가
        [Tooltip("어긋난 숫자 줄이 제자리로 미끄러지기 시작하는 때(초). 어둠에서 사진 창이 드러날 때부터 잰다")]
        [SerializeField, Min(.02f)] private float _travelAt = .08f;
        [Tooltip("맨 위의 줄과 맨 아래의 줄이 제자리에 맞물리는 때(초). 맨 아래 줄이 맞물릴 때 방도 다 밝아진다")]
        [SerializeField] private Vector2 _lockSeconds = new Vector2(.5f, .62f);
        [Tooltip("맞물린 줄이 옅게 밝았다가 가라앉는 시간(초)")]
        [SerializeField, Min(.02f)] private float _settleSeconds = .12f;
        [Tooltip("줄이 옆으로 어긋나는 폭과 맞물릴 때의 번쩍임, 처음 숫자의 밝기를 함께 조절하는 세기")]
        [SerializeField, Range(.1f, 1f)] private float _slideStrength = .7f;
        [SerializeField, Min(.1f)] private float _traceSeconds = .65f;
        private CaseDay _loaded;
        private Vector2[] _points;
        private string _shown;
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
        /// <summary>어둠에서 드러난 뒤 사진이 다 되살아나기까지의 시간(초)</summary>
        internal float DecodeSeconds => _lockSeconds.y + _settleSeconds;

        void Awake()
        {
            // 작은 사진과 재질을 함께 쓰므로 큰 사진만 숫자로 보이게 따로 만든다.
            _lensMaterial = new Material(_lens.material);
            _lens.material = _lensMaterial;
            LoadCase();
        }

        void OnDestroy() => Destroy(_lensMaterial);

        /// <summary>지금 보는 사건의 사진 자리와 사진 일람을 채운다.</summary>
        private void LoadCase()
        {
            _loaded = _reader.Day;
            _points = new Vector2[Frames.Length];
            int index = 0;
            int total = _reader.Day.PhotoTotal;
            for (int i = 0; i < Frames.Length; i++)
            {
                _points[i] = Frames[i].Point;
                foreach (CaseDay.Shot shot in Frames[i].Photos) FillThumbnail(_prints[index++], shot);
            }
            // 사진 수가 눈마다 다르므로 이 눈의 사진이 있는 칸만 보인다.
            for (int i = 0; i < _prints.Length; i++) _prints[i].transform.parent.gameObject.SetActive(i < total);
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
            target.texture = shot.Photo;
            target.color = new Color(shot.Center.x, shot.Center.y, 1f / shot.Zoom, 1f);
        }

        void LateUpdate()
        {
            // 다음 날로 넘어가는 동안에는 날짜가 먼저 바뀌므로 채워 둔 사건이 아니면 그리지 않는다.
            if (_reader.Day != _loaded) return;
            string flag = _reader.DisplayFlag;
            if (flag == null && _shown != null) LookAway();
            else if (flag != _shown) Display(flag);
            if (_index < 0 || string.IsNullOrEmpty(_shown)) return;
            // 사진 창이 눈에 보일 때부터 숫자를 사진으로 푼다. 어둠이 걷히는 시계와 같은 폭으로 센다.
            float before = _elapsed;
            if (_reader.PhotoInView) _elapsed += Mathf.Min(Time.unscaledDeltaTime, LONGEST_STEP);
            // 새로 받은 사진의 줄이 미끄러지기 시작할 때 맞춰지는 소리를 한 번 낸다.
            if (_arrived >= 0 && before < _travelAt && _elapsed >= _travelAt) GameSound.Play(SoundCue.PhotoAlign);
            if (_following == null) ShowDecoding(_elapsed);
            float trace = Mathf.Clamp01((_elapsed - DecodeSeconds) / _traceSeconds);
            if (_map.isActiveAndEnabled) _map.Trace(_points, -1, trace);
            if (_largeMap.isActiveAndEnabled) _largeMap.Trace(_points, -1, 1f);
        }

        /// <summary>사진 창에서 눈을 떼면 보던 사진과 지도는 모니터에 남겨 두고, 다시 볼 때 기록을 새로 고르게 한다. 떠난 동안에도 후보 검색이 이어지므로 보던 사진 묶음은 그대로 둔다.</summary>
        private void LookAway()
        {
            _shown = null;
            // 판독 연출 중에 떠나도 사진은 다 나온 모습으로 남긴다.
            ShowDecoding(DecodeSeconds);
        }

        /// <summary>
        /// 드러난 뒤 seconds초가 지난 순간의 사진 칸을 그린다. 옆으로 어긋난 숫자 줄이 제자리에 맞물리며 사진이 되고, 새로 받은 작은 사진도 그때 위에서부터 드러난다.
        /// 큰 사진의 재질과 작은 사진의 불투명도, 받았다는 글의 표시를 바꾼다.
        /// </summary>
        private void ShowDecoding(float seconds)
        {
            bool done = seconds >= DecodeSeconds;
            // 푸는 동안 앞서 받은 사진을 누르면 그 사진은 숫자 없이 보인다.
            if (done || _slot != _arrived) PhotoDigits.Clear(_lensMaterial);
            else
            {
                float bright = Mathf.Lerp(_slideStrength, 1f, PhotoDigits.Rise(_travelAt, _lockSeconds.y, seconds));
                Vector2 snap = new Vector2(_travelAt, _settleSeconds);
                PhotoDigits.Align(_lensMaterial, seconds, _lockSeconds, snap, _slideStrength, bright * PhotoDigits.Rise(0f, .1f, seconds));
            }
            _reader.ShowReceipt(_arrived < 0 || done);
            if (_arrived < 0) return;
            Color thumb = _thumbs[_arrived].color;
            // 불투명도가 0이면 칸이 아예 그려지지 않아 바탕색이 드러나므로 빈 칸으로 남을 만큼만 둔다.
            thumb.a = Mathf.Max(EMPTY_SCAN, PhotoDigits.Rise(_lockSeconds.y, DecodeSeconds, seconds));
            _thumbs[_arrived].color = thumb;
        }

        // 줄이 맞물리는 동안 방이 밝아지는 정도를 알려 주는 메서드 추가
        /// <summary>
        /// 드러난 뒤 seconds초에 사진 칸 둘레가 얼마나 밝아야 하는지 0에서 1로 반환한다. 희미하게 드러났다가 줄이 맞물려 가는 동안 함께 밝아져 마지막 줄과 같은 때에 다 밝아진다.
        /// </summary>
        internal float LightAt(float seconds)
        {
            return FIRST_LIGHT * PhotoDigits.Rise(0f, .12f, seconds) + (1f - FIRST_LIGHT) * PhotoDigits.Rise(_travelAt, _lockSeconds.y, seconds);
        }

        /// <summary>표시할 기록 flag에 연결된 사진을 찾고 해당 위치까지의 경로와 판독 연출을 준비한다.</summary>
        private void Display(string flag)
        {
            bool incoming = _shown == null && _reader.Reading && !_restored;
            _following = null;
            _shown = flag;
            _index = flag == _destination ? _reader.LastGroup : PhotoIndex(flag);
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
                foreach (RawImage thumb in _thumbs) thumb.transform.parent.gameObject.SetActive(false);
                _arrived = -1;
                _reader.ShowReceipt(true);
                _search.ShowGroup(flag);
                return;
            }
            _arrived = incoming ? received - 1 : -1;
            _elapsed = incoming ? 0f : DecodeSeconds + _traceSeconds;
            FillThumbnails(Frames[_index], received);
            ShowPhoto(incoming ? received - 1 : Mathf.Clamp(_requested, 0, received - 1));
            _requested = 0;
            _restored = false;
            _search.ShowGroup(flag);
        }

        /// <summary>기록 frame의 사진을 축소 사진 칸에 넣고 앞에서부터 received장만 보인다.</summary>
        private void FillThumbnails(CaseDay.Frame frame, int received)
        {
            for (int i = 0; i < _thumbs.Length; i++)
            {
                if (i < received) FillThumbnail(_thumbs[i], frame.Photos[i]);
                _thumbs[i].transform.parent.gameObject.SetActive(i < received);
            }
        }

        /// <summary>공유 지도에서 대조하는 사건 day의 사진 index를 원본과 축소판에 함께 표시하고 사용자의 선택은 유지한다.</summary>
        internal void Follow(CaseDay day, int index)
        {
            CaseDay.Frame frame = day.Frames[index / day.PhotosPerGroup];
            int slot = index % day.PhotosPerGroup;
            if (_following == frame.Photos[slot]) return;
            _following = frame.Photos[slot];
            _elapsed = DecodeSeconds;
            _arrived = -1;
            ShowDecoding(_elapsed);
            FillThumbnail(_lens, _following);
            FillThumbnails(frame, day.PhotosPerGroup);
            MarkThumbnail(slot);
        }

        /// <summary>공유 지도 대조 표시를 끝내고 현재 눈에서 선택했던 원본과 받은 사진 목록을 복원한다.</summary>
        internal void Unfollow()
        {
            if (_following == null) return;
            _following = null;
            FillThumbnail(_lens, Frames[_index].Photos[_slot]);
            FillThumbnails(Frames[_index], _search.ReceivedIn(_index));
            MarkThumbnail(_slot);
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

        /// <summary>현재 보기 방식을 유지하며 slot에 해당하는 사진과 선택 테두리를 갱신한다.</summary>
        internal void ShowPhoto(int slot)
        {
            _slot = slot;
            FillThumbnail(_lens, Frames[_index].Photos[slot]);
            MarkThumbnail(slot);
        }

        /// <summary>번호 slot의 축소 사진 테두리만 강조한다.</summary>
        private void MarkThumbnail(int slot)
        {
            for (int i = 0; i < _borders.Length; i++)
                _borders[i].color = slot == i ? new Color32(0, 44, 149, 255) : new Color32(165, 170, 177, 255);
        }

        /// <summary>시신을 찾은 뒤 출동 기록을 볼 때만 사진 일람을 표시한다. 사진을 볼 때는 조사 글과 지도를 가리지 않게 끈다.</summary>
        internal void SetPhotoTools()
        {
            _sheet.SetActive(_search.Mapping && _reader.SiteFound && _search.ShowsRecord);
        }
    }
}
