using System;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>크게 연 눈 사진에 까마귀가 찍혀 있으면 그 위에 펼쳐지고, 범인의 단서를 누르면 그 자리를 알리는 칸</summary>
    public sealed class ClueFinder : MonoBehaviour
    {
        [Header("현지화 문구")]
        [Tooltip("단서를 찾는 동안의 안내")]
        [SerializeField] private LocalizedString _textGuide;
        [Tooltip("단서를 찾은 뒤의 안내")]
        [SerializeField] private LocalizedString _textFound;

        [Header("사진")]
        [SerializeField] private TMP_Text _status;
        [Tooltip("까마귀가 찍힌 사진이 보이는 자리")]
        [SerializeField] private RawImage _picture;
        [Tooltip("단서가 아닌 곳을 누른 자리를 알리는 사진")]
        [SerializeField] private NewsPhoto _photo;
        [Tooltip("단서 자리에 놓는 보이지 않는 단추")]
        [SerializeField] private Button _spot;
        [Tooltip("누른 단서를 두르는 테두리")]
        [SerializeField] private RectTransform _frame;
        [SerializeField] private WrongMark _wrong;

        [Header("찾은 단서")]
        [Tooltip("단서를 두른 테두리를 보이는 시간(초). 이어서 폴더 창이 열린다")]
        [SerializeField, Min(0f)] private float _frameSeconds = 0.5f;
        private CaseDay.Shot _shot;
        private Action _complete;
        private bool _found;
        private float _wait;

        /// <summary>누른 단서의 가운데 월드 좌표</summary>
        internal Vector3 Place => _frame.TransformPoint(_frame.rect.center);

        void Awake()
        {
            _photo.Missed += Miss;
            _spot.onClick.AddListener(Find);
        }

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable() => Loc.LanguageChanged -= Refresh;

        void Update()
        {
            if (!_found) return;
            _wait -= PauseClock.DeltaTime;
            if (_wait > 0f) return;
            gameObject.SetActive(false);
            _complete();
        }

        /// <summary>waiting이 참이면 까마귀가 찍힌 사진 shot을 펼쳐 단서를 누르게 하고, 찾은 자리의 테두리를 다 보이면 complete를 실행한다. 아니면 숨긴다.</summary>
        internal void Show(CaseDay.Shot shot, bool waiting, Action complete)
        {
            gameObject.SetActive(waiting);
            if (!waiting) return;
            _shot = shot;
            _complete = complete;
            _found = false;
            _wrong.Hide();
        }

        /// <summary>단서가 아닌 곳을 누르면 월드 좌표 point에 X를 보인다. 이미 찾았으면 아무 일도 하지 않는다.</summary>
        private void Miss(Vector3 point)
        {
            if (!_found) _wrong.ShowAt(point);
        }

        /// <summary>단서를 찾은 것으로 적고 누른 자리에 테두리를 잠시 보인다.</summary>
        private void Find()
        {
            _found = true;
            _wait = _frameSeconds;
            _wrong.Hide();
            GameSound.Play(SoundCue.LookupDone);
            Refresh();
        }

        /// <summary>찾은 정도에 맞춰 사진의 테두리를 보이고 안내를 현재 언어로 갱신한다.</summary>
        private void Refresh()
        {
            CaseDay.Clue clue = _shot.Clue;
            _shot.Print(_picture);
            _spot.gameObject.SetActive(!_found);
            _frame.gameObject.SetActive(_found);
            Surround((RectTransform)_spot.transform, clue.Area);
            Surround(_frame, clue.Area);
            _status.text = (_found ? _textFound : _textGuide).GetLocalizedString();
        }

        /// <summary>사진 안의 비율로 적힌 범위 area에 target을 맞춘다.</summary>
        private static void Surround(RectTransform target, Rect area)
        {
            target.anchorMin = area.min;
            target.anchorMax = area.max;
        }
    }
}
