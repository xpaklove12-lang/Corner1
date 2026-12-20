using System;

using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>모인 기억의 두 장면을 대조한다. 일치한 근거를 확인한 뒤 별도 화면에서 결론을 고른다.</summary>
    public sealed class MemoryComparison : MonoBehaviour
    {
        private enum View { Pair, Matched, Judgment, Review }

        [Serializable]
        private sealed class Pair
        {
            [SerializeField] private string _result;
            [SerializeField] private string _textKey;
            [SerializeField, Range(0, 2)] private int _left;
            [SerializeField, Range(0, 2)] private int _right;
            [SerializeField, Range(0, 2)] private int _judgment;

            public string Result => _result;
            public string TextKey => _textKey;
            public int Left => _left;
            public int Right => _right;
            public int Judgment => _judgment;
        }

        private const int ROWS = 3;
        private static readonly string[] _suffixes = { "a", "b", "c", "d", "e", "f" };

        [Header("기억 대조 순서")]
        [SerializeField] private Pair[] _pairs;
        [Header("화면")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _prompt;
        [SerializeField] private TMP_Text _leftTitle;
        [SerializeField] private TMP_Text _rightTitle;
        [SerializeField] private TMP_Text[] _moments;
        [SerializeField] private GameObject _divider;
        [SerializeField] private TMP_Text[] _answers;
        [SerializeField, Min(0f)] private float _matchedSeconds = 1.1f;
        [SerializeField] private TMP_Text _feedback;
        [SerializeField] private TMP_Text _controls;
        [SerializeField] private Color _chosen = new Color32(140, 214, 250, 255);
        [SerializeField] private Color _idle = new Color32(194, 191, 185, 255);
        [Header("근거를 따라가는 기억 구슬")]
        [SerializeField] private float _edgeInset = 18f;
        [SerializeField, Min(0.01f)] private float _travelSeconds = 0.22f;
        private int _index;
        private int _cursor;
        private int _left;
        private int _right;
        private Vector2 _mouse;
        private View _view;
        private float _remaining;
        private int _answer;

        /// <summary>대조 중인 구슬의 column과 이전 위치를 받아 선택한 행을 따르거나 합체 궤적으로 돌아가는 위치를 반환한다.</summary>
        public Vector2 FollowMoment(int column, Vector2 previous, Vector2 spiral, float elapsed)
        {
            if (column > 1 || _index < 0) return spiral;
            if (!_panel.activeSelf)
                return Vector2.Lerp(previous, spiral, Mathf.Clamp01(elapsed / _travelSeconds));

            TMP_Text target;
            if (_view == View.Judgment) target = _answers[_answer];
            else if (_view != View.Pair) target = _moments[column * ROWS + 1];
            else
            {
                int choice = column == 0 ? _left : _right;
                if (_cursor / ROWS == column) choice = _cursor % ROWS;
                target = choice >= 0 ? _moments[column * ROWS + choice] : column == 0 ? _leftTitle : _rightTitle;
            }
            RectTransform panel = (RectTransform)_panel.transform;
            float x = (column == 0 ? -1f : 1f) * (panel.rect.width * 0.5f - _edgeInset);
            Vector2 goal = panel.anchoredPosition + new Vector2(x, target.rectTransform.anchoredPosition.y);
            return Vector2.Lerp(previous, goal, 1f - Mathf.Exp(-4f * Time.deltaTime / _travelSeconds));
        }

        /// <summary>조합 결과 result에 해당하는 첫 대조를 준비하고 화면을 연다. 설정이 없으면 기존 합체를 사용한다.</summary>
        public void Begin(string result)
        {
            _index = Array.FindIndex(_pairs, pair => pair.Result == result);
            if (_index < 0) return;
            _panel.SetActive(true);
            _mouse = Mouse.current?.position.ReadValue() ?? Vector2.zero;
            ShowPair();
        }

        /// <summary>단계 view에 맞춰 두 열과 가운데 판단 보기 중 현재 읽을 화면만 표시한다.</summary>
        private void ShowView(View view)
        {
            _view = view;
            bool judging = view == View.Judgment;
            _divider.SetActive(!judging);
            _leftTitle.gameObject.SetActive(!judging);
            _rightTitle.gameObject.SetActive(!judging);
            for (int i = 0; i < _moments.Length; i++)
                _moments[i].gameObject.SetActive(view == View.Pair || (!judging && i % ROWS == 1));
            foreach (TMP_Text answer in _answers) answer.gameObject.SetActive(judging);
        }

        /// <summary>현재 차례의 문구를 읽어 두 열을 채우고 선택을 지운다.</summary>
        private void ShowPair()
        {
            ShowView(View.Pair);
            _answer = 0;
            _cursor = 0;
            _left = _right = -1;
            string key = _pairs[_index].TextKey;
            _prompt.text = Strings.Get(key + "prompt");
            _leftTitle.text = Strings.Get(key + "left");
            _rightTitle.text = Strings.Get(key + "right");
            _controls.text = Strings.Get("compare.keys");
            _feedback.text = _pairs[_index].Result == "fac_key_lost_people"
                ? Strings.Get(Flags.IsOn("fac_asked_fault") ? "compare.fault" : "compare.alone")
                : Strings.Get("compare.pair");
            Draw();
        }

        /// <summary>두 근거와 다시 보기 여부를 받아 고른 장면만 표시하고 자동 전환 대기 시간을 설정한다.</summary>
        private void ShowMatched(bool review)
        {
            ShowView(review ? View.Review : View.Matched);
            _remaining = _matchedSeconds;
            _prompt.text = Strings.Get("compare.evidence");
            _controls.text = review ? Strings.Get("compare.reviewKeys") : "";
            _feedback.text = review ? "" : Strings.Get("compare.caution");
            string key = _pairs[_index].TextKey;
            for (int column = 0; column < 2; column++)
            {
                TMP_Text label = _moments[column * ROWS + 1];
                label.text = Strings.Get(key + _suffixes[column == 0 ? _left : ROWS + _right]);
                label.color = _chosen;
            }
        }

        /// <summary>현재 문제의 판단 문구와 세 보기를 표시하고 마지막으로 가리킨 답을 강조한다.</summary>
        private void ShowJudgment()
        {
            ShowView(View.Judgment);
            _prompt.text = Strings.Get("compare.inference");
            _controls.text = Strings.Get("compare.judgeKeys");
            _feedback.text = Strings.Get(_pairs[_index].TextKey + "ask");
            Draw();
        }

        /// <summary>마우스 또는 방향 입력으로 선택한 근거를 비교한다. 같은 결과의 모든 대조가 끝나면 true를 반환한다.</summary>
        public bool Read(bool space)
        {
            if (!_panel.activeSelf) return space;
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool review = kb != null && kb.vKey.wasPressedThisFrame;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool submit = space || (kb != null && kb.enterKey.wasPressedThisFrame);
            if (_view == View.Matched)
            {
                _remaining -= Time.deltaTime;
                if (_remaining <= 0f || submit || click) ShowJudgment();
                return false;
            }
            if (_view == View.Review)
            {
                if (review || submit || click) ShowJudgment();
                return false;
            }
            bool judging = _view == View.Judgment;
            Camera canvasCamera = _prompt.canvas.rootCanvas.worldCamera;
            if (judging && (review || (click && RectTransformUtility.RectangleContainsScreenPoint(
                _controls.rectTransform, mouse.position.ReadValue(), canvasCamera))))
            {
                ShowMatched(true);
                return false;
            }

            TMP_Text[] visible = judging ? _answers : _moments;
            int old = judging ? _answer : _cursor;
            int index = old;
            if (mouse != null)
            {
                Vector2 pos = mouse.position.ReadValue();
                if (pos != _mouse || click)
                {
                    _mouse = pos;
                    for (int i = 0; i < visible.Length; i++)
                    {
                        if (!RectTransformUtility.RectangleContainsScreenPoint(visible[i].rectTransform, pos, canvasCamera)) continue;
                        index = i;
                        submit |= click;
                        break;
                    }
                }
            }
            Pair pair = _pairs[_index];
            if (kb != null)
            {
                if (!judging && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)) index %= ROWS;
                if (!judging && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)) index = index % ROWS + ROWS;
                int row = index % ROWS;
                if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) index += (row + ROWS - 1) % ROWS - row;
                if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) index += (row + 1) % ROWS - row;
                if (kb.hKey.wasPressedThisFrame) _feedback.text = Strings.Get(pair.TextKey + (judging ? "guide" : index < ROWS ? "hintL" : "hintR"));
            }
            if (judging)
            {
                _answer = index;
                if (old != index) Draw();
                return submit && Judge(pair);
            }
            _cursor = index;
            if (submit)
            {
                if (_cursor < ROWS) _left = _left == _cursor ? -1 : _cursor;
                else _right = _right == _cursor - ROWS ? -1 : _cursor - ROWS;
                if (_left >= 0 && _right >= 0)
                {
                    Compare(pair);
                    return false;
                }
                if (_left >= 0 && _cursor < ROWS) _cursor += ROWS;
                else if (_right >= 0 && _cursor >= ROWS) _cursor -= ROWS;
                GameSound.Play(SoundCue.OrbSeat);
            }
            if (submit || old != _cursor) Draw();
            return false;
        }

        /// <summary>선택한 두 장면과 pair의 근거를 대조한다. 틀린 장면은 이유와 함께 돌려보내고 둘 다 맞으면 판단으로 넘어간다.</summary>
        private void Compare(Pair pair)
        {
            bool leftWrong = _left != pair.Left;
            bool rightWrong = _right != pair.Right;
            if (leftWrong || rightWrong)
            {
                _cursor = leftWrong ? _left : ROWS + _right;
                _feedback.text = Strings.Get(pair.TextKey + "why." + _suffixes[_cursor]);
                if (leftWrong) _left = -1;
                if (rightWrong) _right = -1;
                GameSound.Play(SoundCue.OrbWrong);
            }
            else
            {
                GameSound.Play(SoundCue.OrbSeat);
                ShowMatched(false);
                return;
            }
            Draw();
        }

        /// <summary>현재 커서의 해석을 pair와 비교한다. 틀리면 반례를 보여 주고 마지막 판단이 맞을 때만 합체를 허용한다.</summary>
        private bool Judge(Pair pair)
        {
            int answer = _answer;
            if (answer != pair.Judgment)
            {
                _feedback.text = Strings.Get(pair.TextKey + "rebut." + answer);
                GameSound.Play(SoundCue.OrbWrong);
                return false;
            }
            if (_index + 1 < _pairs.Length && _pairs[_index + 1].Result == pair.Result)
            {
                _index++;
                GameSound.Play(SoundCue.OrbSeat);
                ShowPair();
                return false;
            }
            Close();
            return true;
        }

        /// <summary>선택한 행과 커서 위치로 기억 문구의 강조색과 표시를 갱신한다.</summary>
        private void Draw()
        {
            string key = _pairs[_index].TextKey;
            bool judging = _view == View.Judgment;
            TMP_Text[] visible = judging ? _answers : _moments;
            for (int i = 0; i < visible.Length; i++)
            {
                bool chosen = !judging && (i < ROWS ? i == _left : i - ROWS == _right);
                bool focused = i == (judging ? _answer : _cursor);
                visible[i].color = chosen ? _chosen : focused ? Color.white : _idle;
                string label = Strings.Get(key + (judging ? "answer." + i : _suffixes[i]));
                visible[i].text = (chosen ? "●  " : "○  ") + (focused ? "<u>" + label + "</u>" : label);
            }
        }

        /// <summary>조합 종료나 중단 시 대조 화면을 숨긴다.</summary>
        public void Close() => _panel.SetActive(false);
    }
}
