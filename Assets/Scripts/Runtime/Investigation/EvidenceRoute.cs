using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>컴퓨터에 전송된 기록별로 현장 사진과 추적한 동선을 모니터에 함께 표시한다.</summary>
    public sealed class EvidenceRoute : MonoBehaviour
    {
        [Serializable]
        private sealed class Shot
        {
            [SerializeField] private Texture2D _photo;
            [SerializeField] private Vector2 _center;
            [SerializeField, Range(1f, 4f)] private float _zoom = 1f;
            [SerializeField] private string _credit;

            internal Texture2D Photo => _photo;
            internal Vector2 Center => _center;
            internal float Zoom => _zoom;
            internal string Credit => _credit;
        }

        [Serializable]
        private sealed class Frame
        {
            [SerializeField] private string _flag;
            [SerializeField] private Shot[] _photos;
            [SerializeField] private Vector2 _point;
            [SerializeField] private GameObject _label;

            internal string Flag => _flag;
            internal Shot[] Photos => _photos;
            internal Vector2 Point => _point;
            internal GameObject Label => _label;
        }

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
        [SerializeField] private Frame[] _frames;
        [SerializeField] private string _destination;
        [SerializeField, Min(.1f)] private float _scanSeconds = .9f;
        [SerializeField, Min(.1f)] private float _traceSeconds = .65f;

        [Header("기록 및 출처")]
        [SerializeField] private Button _info;
        [SerializeField] private GameObject _switch;
        [SerializeField] private TMP_Text _switchText;
        [SerializeField] private GameObject _creditPanel;
        [SerializeField] private TMP_Text _credit;
        private Vector2[] _points;
        private string _shown;
        private int _index = -1;
        private int _slot;
        private int _requested;
        private float _elapsed;
        private bool _zoomed;
        private bool _restored;

        internal int CurrentSlot => _slot;
        internal RectTransform PhotoArea => _lens.rectTransform;

        void Awake()
        {
            _info.interactable = false;
            _points = new Vector2[_frames.Length];
            int index = 0;
            for (int i = 0; i < _frames.Length; i++)
            {
                _points[i] = _frames[i].Point;
                foreach (Shot shot in _frames[i].Photos) FillThumbnail(_prints[index++], shot);
            }
        }

        /// <summary>받은 순서 index의 사진을 중심과 배율까지 맞춰 다른 화면의 사진 칸 target에 넣는다.</summary>
        internal void Project(RawImage target, int index)
        {
            int count = _frames[0].Photos.Length;
            FillThumbnail(target, _frames[index / count].Photos[index % count]);
        }

        /// <summary>판독한 shot의 사진과 중심 및 배율을 축소 사진 target에 적용한다.</summary>
        private void FillThumbnail(RawImage target, Shot shot)
        {
            target.texture = shot.Photo;
            target.color = new Color(shot.Center.x, shot.Center.y, 1f / shot.Zoom, 1f);
        }

        void LateUpdate()
        {
            string flag = _reader.DisplayFlag;
            if (flag != _shown) Display(flag);
            if (_index < 0 || string.IsNullOrEmpty(_shown)) return;
            _elapsed += Time.unscaledDeltaTime;
            float scan = Mathf.Clamp01(_elapsed / _scanSeconds);
            Shot current = _frames[_index].Photos[_slot];
            // 모니터의 사진 셰이더에 중심, 표시할 폭의 비율, 주사 진행률을 전달한다.
            _lens.color = new Color(current.Center.x, current.Center.y, (_zoomed ? .5f : 1f) / current.Zoom, scan);
            float trace = Mathf.Clamp01((_elapsed - _scanSeconds) / _traceSeconds);
            if (_map.isActiveAndEnabled) _map.Trace(_points, -1, trace);
            if (_largeMap.isActiveAndEnabled) _largeMap.Trace(_points, -1, 1f);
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
            for (int i = 0; i < _thumbs.Length; i++)
            {
                FillThumbnail(_thumbs[i], _frames[_index].Photos[i]);
                _thumbs[i].transform.parent.gameObject.SetActive(i < received);
            }
            ShowPhoto(incoming ? received - 1 : _requested);
            _requested = 0;
            _restored = false;
            _search.ShowGroup(flag);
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
        internal int PhotoIndex(string flag) => Array.FindIndex(_frames, item => item.Flag == flag);

        /// <summary>번호 slot의 사진과 출처를 큰 창에 표시하고 해당 축소 사진을 강조한다.</summary>
        public void SelectPhoto(int slot)
        {
            if (_search.Mapping) _search.ToggleMap();
            ShowPhoto(slot);
            _search.Refresh();
        }

        /// <summary>현재 보기 방식을 유지하며 slot에 해당하는 사진, 출처와 선택 테두리를 갱신한다.</summary>
        private void ShowPhoto(int slot)
        {
            _slot = slot;
            Shot shot = _frames[_index].Photos[slot];
            _lens.texture = shot.Photo;
            _credit.text = shot.Credit;
            _zoomed = false;
            _creditPanel.SetActive(false);
            _switchText.text = Strings.Get("case.zoom");
            for (int i = 0; i < _borders.Length; i++)
                _borders[i].color = slot == i ? new Color32(0, 44, 149, 255) : new Color32(165, 170, 177, 255);
        }

        /// <summary>사진을 보는 중인지 enabled로 받아 출처와 확대 조작을 허용하거나 잠근다.</summary>
        internal void SetPhotoTools(bool enabled)
        {
            _sheet.SetActive(_search.Mapping && _reader.SiteFound);
            _info.interactable = enabled;
            _switch.SetActive(enabled);
            _creditPanel.SetActive(false);
        }

        /// <summary>현재 사진의 중심을 유지하며 배율을 두 배와 기본값 사이에서 전환하고 단추 이름을 갱신한다.</summary>
        public void ToggleZoom()
        {
            _creditPanel.SetActive(false);
            _zoomed = !_zoomed;
            _switchText.text = Strings.Get(_zoomed ? "case.fit" : "case.zoom");
        }

        /// <summary>사진 정보 단추를 누르면 현재 사진의 촬영자와 이용 조건을 표시하거나 숨긴다.</summary>
        public void ToggleCredit()
        {
            _creditPanel.SetActive(!_creditPanel.activeSelf);
        }
    }
}
