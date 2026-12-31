using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>경찰 자료 검색에서 찾은 눈 사진을 상황실에 보내는 컴퓨터 창. 한 장을 보내기 시작하면 나머지도 이어서 가고, 창을 닫아도 멈추지 않는다.</summary>
    [RequireComponent(typeof(DesktopWindow), typeof(DoorPressure))]
    public sealed class SubmissionWindow : MonoBehaviour
    {
        private const int NONE = -1;
        private const float LONGEST_STEP = 0.05f;

        /// <summary>보낼 사진 하나의 칸</summary>
        [Serializable]
        private sealed class Cell
        {
            [SerializeField] private RawImage _picture;
            [SerializeField] private TMP_Text _label;
            [SerializeField] private Button _send;
            [SerializeField] private TMP_Text _sendLabel;
            [Tooltip("보낸 만큼 오른쪽으로 늘어나는 막대")]
            [SerializeField] private RectTransform _fill;

            internal RawImage Picture => _picture;
            internal TMP_Text Label => _label;
            internal Button Send => _send;
            internal TMP_Text SendLabel => _sendLabel;
            internal RectTransform Fill => _fill;
            internal bool Sent { get; set; }
        }

        [Header("현지화 문구")]
        [Tooltip("칸의 이름. {0}에 몇 번째 눈인지가 들어간다")]
        [SerializeField] private LocalizedString _textSlot;
        [SerializeField] private LocalizedString _textSend;
        [SerializeField] private LocalizedString _textSending;
        [SerializeField] private LocalizedString _textSent;
        [SerializeField] private LocalizedString _textGuide;
        [SerializeField] private LocalizedString _textDone;

        [Header("보낼 사진")]
        [SerializeField] private Cell[] _cells;
        [SerializeField] private TMP_Text _status;
        private IReadOnlyList<(int eye, CaseDay.Shot shot)> _photos;

        [Header("보내기")]
        [Tooltip("사진 한 장을 보내는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _sendSeconds = 4f;
        [Tooltip("마지막 사진을 보내는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _lastSeconds = 22.5f;
        [Tooltip("문을 충분히 두드리기 전까지 마지막 막대가 멈춰 기다리는 자리")]
        [SerializeField, Range(0f, 1f)] private float _lastHold = 0.97f;
        private int _sending = NONE;
        private int _sentCount;
        private float _progress;

        private DoorPressure Door => GetComponent<DoorPressure>();
        internal DesktopWindow Window => GetComponent<DesktopWindow>();
        /// <summary>보낼 사진을 받아 창을 쓸 수 있는지</summary>
        internal bool Ready => _photos != null;

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable() => Loc.LanguageChanged -= Refresh;

        /// <summary>연락할 말이 담긴 archive와 눈 순서대로 놓은 사진 photos를 받아 보낼 준비를 한다. 다 보내고 한서진이 오면 complete를 실행한다.</summary>
        internal void Begin(ArchiveCase archive, IReadOnlyList<(int eye, CaseDay.Shot shot)> photos, Action complete)
        {
            _photos = photos;
            for (int i = 0; i < _cells.Length; i++)
            {
                int cell = i;
                _cells[i].Send.onClick.AddListener(() => Send(cell));
            }
            Door.Begin(archive, complete);
        }

        /// <summary>창 표시와 무관하게 보내던 사진을 이어서 보내고 문밖의 일을 진행한다.</summary>
        internal void Tick()
        {
            if (!Ready) return;
            if (_sending != NONE) Advance();
            Door.Tick();
        }

        /// <summary>번호 cell의 사진을 보내기 시작한다. 보내는 칸과 막대를 처음 상태로 바꾼다.</summary>
        private void Send(int cell)
        {
            _sending = cell;
            _progress = 0f;
            Refresh();
        }

        /// <summary>보내는 사진의 막대를 채우고, 다 차면 보낸 것으로 남긴 뒤 아직 보내지 않은 앞 칸을 이어서 보낸다. 마지막 사진은 화면을 점점 어둡게 하고, 문을 충분히 두드릴 때까지 끝나지 않는다.</summary>
        private void Advance()
        {
            bool last = _sentCount == _photos.Count - 1;
            _progress += Mathf.Min(Time.unscaledDeltaTime, LONGEST_STEP) / (last ? _lastSeconds : _sendSeconds);
            if (last && !Door.MayFinish) _progress = Mathf.Min(_progress, _lastHold);
            ShowProgress(_cells[_sending], _progress);
            if (last) Door.Darken(_progress);
            if (_progress < 1f) return;
            _cells[_sending].Sent = true;
            _sentCount++;
            if (last)
            {
                _sending = NONE;
                Door.Release();
                Refresh();
                return;
            }
            Door.NoteSent(_sentCount);
            Send(Array.FindIndex(_cells, cell => !cell.Sent));
        }

        /// <summary>칸 cell의 막대를 progress 비율만큼 채운다.</summary>
        private static void ShowProgress(Cell cell, float progress) => cell.Fill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);

        /// <summary>보낸 사진과 보내는 사진에 맞춰 칸의 사진, 막대, 단추와 안내를 현재 언어로 갱신한다.</summary>
        private void Refresh()
        {
            if (!Ready) return;
            for (int i = 0; i < _cells.Length; i++)
            {
                Cell cell = _cells[i];
                (int eye, CaseDay.Shot shot) = _photos[i];
                cell.Picture.texture = PicturePrinter.Of(shot.Photo);
                // 사진 재질은 색을 보여 줄 자리와 배율로 읽는다.
                cell.Picture.color = new Color(shot.Center.x, shot.Center.y, 1f / shot.Zoom, 1f);
                cell.Label.text = string.Format(_textSlot.GetLocalizedString(), eye);
                cell.Send.interactable = !cell.Sent && _sending == NONE;
                cell.SendLabel.text = (cell.Sent ? _textSent : _sending == i ? _textSending : _textSend).GetLocalizedString();
                ShowProgress(cell, cell.Sent ? 1f : _sending == i ? _progress : 0f);
            }
            _status.text = (_sentCount == _photos.Count ? _textDone : _textGuide).GetLocalizedString();
        }
    }
}
