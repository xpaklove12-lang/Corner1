using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>어두운 사진을 스캔해 얼굴 특징을 읽고, 수배 전단에서 특징이 다른 사람을 지워 용의자를 보고하는 컴퓨터 창.</summary>
    [RequireComponent(typeof(DesktopWindow))]
    public sealed class WantedWindow : MonoBehaviour
    {
        /// <summary>수배 전단에 실린 사람 한 칸</summary>
        [Serializable]
        private sealed class Card
        {
            [SerializeField] private Button _button;
            [Tooltip("지우면 흐려지는 윤곽과 글")]
            [SerializeField] private CanvasGroup _body;
            [SerializeField] private TMP_Text _name;
            [SerializeField] private TMP_Text _record;
            [SerializeField] private TMP_Text _traits;
            [Tooltip("지운 사람에게 긋는 줄")]
            [SerializeField] private GameObject _strike;

            /// <summary>이름 name, 나이와 죄명 record, 특징 traits를 칸에 적는다.</summary>
            internal void Write(string name, string record, string traits)
            {
                _name.text = name;
                _record.text = record;
                _traits.text = traits;
            }

            /// <summary>지웠는지 crossed에 따라 줄을 긋고 칸을 alpha만큼 흐리게 한다. usable이면 누를 수 있다.</summary>
            internal void Mark(bool crossed, float alpha, bool usable)
            {
                _strike.SetActive(crossed);
                _body.alpha = crossed ? alpha : 1f;
                _button.interactable = usable;
            }
        }

        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textScan;
        [SerializeField] private LocalizedString _textScanning;
        [SerializeField] private LocalizedString _textGuide;
        [Tooltip("{0}은 남은 사람 수")]
        [SerializeField] private LocalizedString _textLeft;
        [SerializeField] private LocalizedString _textDone;
        [Tooltip("강연수에게 보내는 보고. {0}은 남긴 사람들의 이름")]
        [SerializeField] private LocalizedString _textReply;
        [Tooltip("{0}은 나이, {1}은 죄명")]
        [SerializeField] private LocalizedString _textRecord;

        [Header("사건")]
        [SerializeField] private WantedList _list;
        [SerializeField] private CaseMessenger _messenger;
        [SerializeField] private IdentityWindow _identity;

        [Header("어두운 사진")]
        [SerializeField] private RawImage _photo;
        [Tooltip("사진을 위에서 아래로 훑는 가로줄")]
        [SerializeField] private RectTransform _scanLine;
        [SerializeField] private Button _scan;
        [SerializeField] private TMP_Text _scanLabel;
        [SerializeField] private TMP_Text _results;
        [Tooltip("가로줄이 사진을 다 훑는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _scanSeconds = 3f;

        [Header("수배 전단")]
        [Tooltip("전단에 실린 순서대로 놓은 칸")]
        [SerializeField] private Card[] _cards;
        [Tooltip("지운 칸의 투명도")]
        [SerializeField, Range(0f, 1f)] private float _crossedAlpha = 0.4f;

        [Header("보고")]
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Button _report;
        [Tooltip("보고를 마치면 보고 단추 대신 나오는, 하루를 마치는 단추. 마지막 날에는 나오지 않는다")]
        [SerializeField] private GameObject _finishDay;

        private readonly HashSet<int> _crossed = new HashSet<int>();
        private float _elapsed;
        private bool _scanning;
        private bool _scanned;
        private int _shown;
        // 보고를 보내고 강연수의 답을 기다리는 중인지
        private bool _waiting;

        internal DesktopWindow Window => GetComponent<DesktopWindow>();
        /// <summary>맞는 사람만 남겨 보고를 마쳤는지</summary>
        internal bool Solved { get; private set; }

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= Refresh;
            // 훑는 도중에 창을 내리면 다시 열 때 다 나온 결과를 보인다.
            if (_scanning) EndScan();
        }

        void Update()
        {
            if (!_scanning) return;
            _elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(_elapsed / _scanSeconds);
            PlaceLine(progress);
            int shown = Mathf.FloorToInt(progress * _list.Features.Length);
            if (shown == _shown) return;
            _shown = shown;
            if (progress >= 1f) EndScan();
            GameSound.Play(_scanned ? SoundCue.LookupDone : SoundCue.DeskClick);
            Refresh();
        }

        /// <summary>자동 스캔 단추를 누르면 사진을 훑기 시작한다. 스캔 상태를 바꾸고 조회를 시작하는 소리를 낸다.</summary>
        public void Scan()
        {
            _scanning = true;
            _elapsed = 0f;
            _shown = 0;
            PlaceLine(0f);
            GameSound.Play(SoundCue.LookupStart);
            Refresh();
        }

        /// <summary>전단 번호 index의 사람을 지우거나, 이미 지웠으면 되돌린다.</summary>
        public void ToggleSuspect(int index)
        {
            if (!_crossed.Remove(index)) _crossed.Add(index);
            Refresh();
        }

        /// <summary>남긴 사람들을 강연수에게 보고하고 답이 올 때까지 창을 잠근다. 맞게 남겼으면 답을 받은 뒤 보고를 마친 상태가 된다.</summary>
        public void Report()
        {
            List<int> left = Left();
            LocalizedString answer = _list.Judge(left, out bool solved);
            _waiting = true;
            Refresh();
            _messenger.ReportWanted(
                () => string.Format(_textReply.GetLocalizedString(), string.Join(", ", left.Select(NameOf))),
                answer, () => ReceiveAnswer(solved));
        }

        /// <summary>오늘 업무 마치기 단추를 누르면 신원 확인 창과 같은 방법으로 다음 날로 넘어간다.</summary>
        public void FinishDay() => _identity.FinishDay();

        /// <summary>강연수의 답을 받으면 창의 잠금을 풀고, 맞는 보고였는지 solved에 따라 하루를 마칠 수 있게 한다.</summary>
        private void ReceiveAnswer(bool solved)
        {
            _waiting = false;
            Solved = solved;
            if (isActiveAndEnabled) Refresh();
            _identity.ShowCase();
        }

        /// <summary>스캔을 마친 상태로 바꾸고 모든 결과를 보이게 한다.</summary>
        private void EndScan()
        {
            _scanning = false;
            _scanned = true;
            _shown = _list.Features.Length;
        }

        /// <summary>지우지 않은 사람들의 전단 번호를 순서대로 반환한다.</summary>
        private List<int> Left() => Enumerable.Range(0, _list.Suspects.Length).Where(index => !_crossed.Contains(index)).ToList();

        /// <summary>전단 번호 index의 이름을 현재 언어로 반환한다.</summary>
        private string NameOf(int index) => _list.Suspects[index].Name.GetLocalizedString();

        /// <summary>훑은 비율 progress에 맞춰 가로줄을 사진의 위에서 아래로 옮긴다.</summary>
        private void PlaceLine(float progress)
        {
            _scanLine.anchorMin = new Vector2(0f, 1f - progress);
            _scanLine.anchorMax = new Vector2(1f, 1f - progress);
        }

        /// <summary>스캔 결과, 지운 사람, 보고 상태에 맞춰 창의 모든 칸과 안내를 현재 언어로 갱신한다.</summary>
        private void Refresh()
        {
            _photo.texture = _list.Photo;
            _scanLine.gameObject.SetActive(_scanning);
            _scan.interactable = !_scanning && !_scanned;
            _scanLabel.text = (_scanning ? _textScanning : _textScan).GetLocalizedString();
            _results.text = string.Join("\n", _list.Features.Take(_shown).Select(feature => feature.Scan.GetLocalizedString()));
            for (int i = 0; i < _cards.Length; i++)
            {
                WantedList.Suspect suspect = _list.Suspects[i];
                _cards[i].Write(NameOf(i),
                    string.Format(_textRecord.GetLocalizedString(), suspect.Age, suspect.Charge.GetLocalizedString()), _list.TraitsOf(i));
                _cards[i].Mark(_crossed.Contains(i), _crossedAlpha, !_waiting && !Solved);
            }
            int left = _list.Suspects.Length - _crossed.Count;
            _status.text = Solved ? _textDone.GetLocalizedString()
                : _scanned ? string.Format(_textLeft.GetLocalizedString(), left) : _textGuide.GetLocalizedString();
            bool dayOver = Solved && _identity.DayOver;
            _report.gameObject.SetActive(!dayOver);
            _report.interactable = _scanned && !_waiting && !Solved && left > 0;
            _finishDay.SetActive(dayOver);
        }
    }
}
