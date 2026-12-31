using System;

using UnityEngine;
using UnityEngine.Localization;

using TMPro;

namespace EyeMaze
{
    /// <summary>확대한 사진 위에 두 가로선을 놓아 찍힌 사람의 키를 재게 한다. 머리끝과 발끝을 맞추면 높이를 아는 물건을 옆에 쌓아 보이고 결과를 적는다.</summary>
    public sealed class HeightRuler : MonoBehaviour
    {
        [Header("현지화 문구")]
        [Tooltip("두 선을 맞추는 동안 나오는 안내")]
        [SerializeField] private LocalizedString _textGuide;

        [Header("재는 선")]
        [SerializeField] private HeightLine _head;
        [SerializeField] private HeightLine _feet;
        [SerializeField] private TMP_Text _note;

        [Header("쌓이는 테두리")]
        [Tooltip("높이를 아는 물건의 테두리. 아래부터 차례로 쌓이고 머리끝을 넘는 것은 잘린다")]
        [SerializeField] private RectTransform[] _boxes;
        [SerializeField, Min(0f)] private float _stackSeconds = 0.4f;
        [SerializeField, Min(0f)] private float _letterSeconds = 0.04f;

        private CaseDay.Figure _figure;
        private Action _complete;
        private float _elapsed;
        private int _stacked;
        private bool _measuring;

        void Awake()
        {
            _head.Snapped += CheckLines;
            _feet.Snapped += CheckLines;
        }

        void Update()
        {
            if (!_measuring || !_head.Fixed || !_feet.Fixed) return;
            _elapsed += Time.unscaledDeltaTime;
            if (_stacked < _boxes.Length)
            {
                if (_elapsed < _stackSeconds) return;
                _elapsed = 0f;
                _boxes[_stacked++].gameObject.SetActive(true);
                GameSound.Play(SoundCue.ScopeRingStep);
                if (_stacked == _boxes.Length) _note.text = _figure.Result.GetLocalizedString();
                _note.maxVisibleCharacters = 0;
                return;
            }
            _note.maxVisibleCharacters = _letterSeconds > 0f ? Mathf.FloorToInt(_elapsed / _letterSeconds) : int.MaxValue;
            if (_note.maxVisibleCharacters < _note.text.Length) return;
            _measuring = false;
            GameSound.Play(SoundCue.LookupDone);
            _complete();
        }

        /// <summary>사진 속 사람 figure를 재는 화면을 연다. measured가 참이면 잰 결과를 바로 보이고, 아니면 선을 끌게 한 뒤 다 재면 complete를 실행한다. 잴 사람이 없는 사진이면 숨긴다.</summary>
        internal void Show(CaseDay.Figure figure, bool measured, Action complete)
        {
            gameObject.SetActive(figure.Exists);
            if (!figure.Exists) return;
            _figure = figure;
            _complete = complete;
            _measuring = !measured;
            _elapsed = 0f;
            _stacked = measured ? _boxes.Length : 0;
            PlaceBoxes(measured);
            if (measured)
            {
                _head.Settle(figure.Head);
                _feet.Settle(figure.Feet);
            }
            else
            {
                _head.Begin(figure.Head);
                _feet.Begin(figure.Feet);
            }
            _note.maxVisibleCharacters = int.MaxValue;
            _note.text = (measured ? figure.Result : _textGuide).GetLocalizedString();
        }

        /// <summary>선 하나가 맞으면 소리를 내고 테두리를 쌓기까지의 시간을 다시 잰다.</summary>
        private void CheckLines()
        {
            GameSound.Play(SoundCue.ScopeTargetLit);
            _elapsed = 0f;
        }

        /// <summary>_figure의 물건 자리에서 위로 같은 테두리를 쌓을 자리를 정하고 shown에 따라 보이거나 숨긴다.</summary>
        private void PlaceBoxes(bool shown)
        {
            Rect marker = _figure.Marker;
            for (int i = 0; i < _boxes.Length; i++)
            {
                float bottom = marker.yMin + marker.height * i;
                _boxes[i].anchorMin = new Vector2(marker.xMin, bottom);
                _boxes[i].anchorMax = new Vector2(marker.xMax, Mathf.Min(bottom + marker.height, _figure.Head));
                _boxes[i].offsetMin = _boxes[i].offsetMax = Vector2.zero;
                _boxes[i].gameObject.SetActive(shown);
            }
        }
    }
}
