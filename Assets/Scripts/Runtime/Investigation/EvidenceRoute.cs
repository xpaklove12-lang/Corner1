using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>컴퓨터에 전송된 기록별로 현장 사진과 추적한 동선을 모니터에 함께 표시한다.</summary>
    public sealed class EvidenceRoute : MonoBehaviour
    {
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
        [SerializeField, Min(.1f)] private float _scanSeconds = .9f;
        [SerializeField, Min(.1f)] private float _traceSeconds = .65f;
        private Vector2[] _points;
        private string _shown;
        private int _index = -1;
        private int _slot;
        private int _requested;
        private float _elapsed;
        private bool _zoomed;
        private bool _restored;

        private CaseDay.Frame[] Frames => _reader.Day.Frames;
        internal int CurrentSlot => _slot;
        internal RectTransform PhotoArea => _lens.rectTransform;

        void Awake()
        {
            LoadCase();
        }

        /// <summary>지금 보는 사건의 사진 자리와 사진 일람을 채운다.</summary>
        private void LoadCase()
        {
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

        /// <summary>판독한 shot의 사진과 중심 및 배율을 축소 사진 target에 적용한다.</summary>
        private void FillThumbnail(RawImage target, CaseDay.Shot shot)
        {
            target.texture = shot.Photo;
            target.color = new Color(shot.Center.x, shot.Center.y, 1f / shot.Zoom, 1f);
        }

        void LateUpdate()
        {
            string flag = _reader.DisplayFlag;
            if (flag == null && _shown != null) LookAway();
            else if (flag != _shown) Display(flag);
            if (_index < 0 || string.IsNullOrEmpty(_shown)) return;
            _elapsed += Time.unscaledDeltaTime;
            float scan = Mathf.Clamp01(_elapsed / _scanSeconds);
            CaseDay.Shot current = Frames[_index].Photos[_slot];
            // 모니터의 사진 셰이더에 중심, 표시할 폭의 비율, 주사 진행률을 전달한다.
            _lens.color = new Color(current.Center.x, current.Center.y, (_zoomed ? .5f : 1f) / current.Zoom, scan);
            float trace = Mathf.Clamp01((_elapsed - _scanSeconds) / _traceSeconds);
            if (_map.isActiveAndEnabled) _map.Trace(_points, -1, trace);
            if (_largeMap.isActiveAndEnabled) _largeMap.Trace(_points, -1, 1f);
        }

        /// <summary>사진 창에서 눈을 떼면 보던 사진과 지도는 모니터에 남겨 두고, 다시 볼 때 기록을 새로 고르게 한다. 떠난 동안에도 후보 검색이 이어지므로 보던 사진 묶음은 그대로 둔다.</summary>
        private void LookAway()
        {
            _shown = null;
            // 판독 연출 중에 떠나도 사진은 다 나온 모습으로 남긴다.
            Color lens = _lens.color;
            lens.a = 1f;
            _lens.color = lens;
        }

        /// <summary>표시할 기록 flag에 연결된 사진을 찾고 해당 위치까지의 경로와 판독 연출을 준비한다.</summary>
        private void Display(string flag)
        {
            bool incoming = _shown == null && _reader.Reading && !_restored;
            _shown = flag;
            _zoomed = false;
            _index = flag == _destination ? _reader.LastGroup : PhotoIndex(flag);
            _lens.gameObject.SetActive(_index >= 0);
            _map.gameObject.SetActive(_index >= 0);
            if (_index < 0)
            {
                _search.ShowGroup(flag);
                return;
            }
            _elapsed = incoming ? 0f : _scanSeconds + _traceSeconds;
            int received = _search.ReceivedIn(_index);
            FillThumbnails(Frames[_index], received);
            ShowPhoto(incoming ? received - 1 : _requested);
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

        /// <summary>함께 쓰는 지도를 검색하는 동안 사건 day의 사진 번호 index를 축소 사진 칸에 보이고 강조한다.</summary>
        internal void Follow(CaseDay day, int index)
        {
            FillThumbnails(day.Frames[index / day.PhotosPerGroup], day.PhotosPerGroup);
            MarkThumbnail(index % day.PhotosPerGroup);
        }

        /// <summary>검색이 끝나면 축소 사진 칸을 지금 보는 눈의 사진과 고른 사진으로 되돌린다.</summary>
        internal void Unfollow()
        {
            if (_index < 0) return;
            FillThumbnails(Frames[_index], _search.ReceivedIn(_index));
            MarkThumbnail(_slot);
        }

        /// <summary>다시 여는 기록을 받은 연출 없이 보던 사진 번호 slot으로 열게 예약한다.</summary>
        internal void Restore(int slot)
        {
            _requested = slot;
            _restored = true;
        }

        /// <summary>지도에서 고른 판 stage와 사진 번호 slot을 연결하고 해당 사진을 큰 창에 연다.</summary>
        internal void OpenPhoto(int stage, int slot)
        {
            if (PhotoIndex(_shown) == stage) SelectPhoto(slot);
            else
            {
                _requested = slot;
                _reader.SelectGroup(stage);
            }
        }

        /// <summary>단서 flag가 연결된 사진 묶음의 번호를 반환한다. 결론이나 빈 기록이면 음수다.</summary>
        internal int PhotoIndex(string flag) => Array.FindIndex(Frames, item => item.Flag == flag);

        /// <summary>번호 slot의 사진과 조사 글을 바꾸고 대조 중인 지도와 후보 선택은 유지한다.</summary>
        public void SelectPhoto(int slot)
        {
            if (_search.Mapping && _reader.SiteFound) _search.ToggleMap();
            ShowPhoto(slot);
            _search.Refresh();
        }

        /// <summary>현재 보기 방식을 유지하며 slot에 해당하는 사진과 선택 테두리를 갱신한다.</summary>
        internal void ShowPhoto(int slot)
        {
            _slot = slot;
            CaseDay.Shot shot = Frames[_index].Photos[slot];
            _lens.texture = shot.Photo;
            _zoomed = false;
            MarkThumbnail(slot);
        }

        /// <summary>번호 slot의 축소 사진 테두리만 강조한다.</summary>
        private void MarkThumbnail(int slot)
        {
            for (int i = 0; i < _borders.Length; i++)
                _borders[i].color = slot == i ? new Color32(0, 44, 149, 255) : new Color32(165, 170, 177, 255);
        }

        /// <summary>지도와 수색 결과에 맞춰 사진 일람을 표시한다.</summary>
        internal void SetPhotoTools()
        {
            _sheet.SetActive(_search.Mapping && _reader.SiteFound);
        }

        /// <summary>현재 사진의 중심을 유지하며 배율을 두 배와 기본값 사이에서 전환한다.</summary>
        public void ToggleZoom()
        {
            _zoomed = !_zoomed;
        }
    }
}
