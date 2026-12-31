using System;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>마지막 사진을 본 뒤 퍼즐이 사라진 렌즈 안에 붉은 글을 한 글자씩 떠올렸다가 번지듯 지운다. 맨 끝의 자리에서 들끓던 기호가 한 글자씩 제 글자가 된다. 시간은 EvidencePuzzle이 흘려보낸다.</summary>
    internal sealed class RedMessage : MonoBehaviour
    {
        [Header("눈 안의 글")]
        [SerializeField] private TMP_Text _text;
        [Tooltip("맨 끝 글자와 그 뒤의 자리에서 들끓는 기호를 보여 줄 칸. 글의 자식으로 두고 앞에서부터 차례로 옅어진다")]
        [SerializeField] private TMP_Text[] _slots;
        [SerializeField] private string _symbols = "01#%&@$§‡¶";
        [Tooltip("글자 하나가 나오기 전에 기호가 바뀌는 횟수")]
        [SerializeField, Min(1)] private int _symbolTurns = 8;
        [Tooltip("제 글자에 대한 기호의 가장 어두운 밝기. 바뀔 때마다 여기서 1 사이로 튄다")]
        [SerializeField, Range(0f, 1f)] private float _symbolLevel = .7f;
        [Tooltip("기호가 바뀔 때마다 제자리에서 벗어나는 거리")]
        [SerializeField, Min(0f)] private float _shake = 2.5f;
        [Tooltip("기호가 바뀔 때마다 기울어지는 각도")]
        [SerializeField, Range(0f, 45f)] private float _tilt = 14f;
        [Tooltip("기호가 바뀔 때마다 고르는 크기의 가장 작은 배율과 가장 큰 배율")]
        [SerializeField] private Vector2 _sizes = new Vector2(1.05f, 1.6f);
        [Tooltip("제 글자가 나타나는 순간의 색. 글의 원래 색으로 가라앉는다")]
        [SerializeField] private Color _flash = new Color(1f, .42f, .36f);
        private Vector2[] _offsets;
        private int[] _turns;

        [Header("연출 시간")]
        [Tooltip("빈 렌즈가 드러난 뒤 첫 글자가 나오기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _silenceSeconds = .7f;
        [Tooltip("글자 하나가 기호로 뒤섞이다가 제 글자가 되기까지의 시간(초)")]
        [SerializeField, Min(.01f)] private float _scrambleSeconds = .16f;
        [Tooltip("띄어쓰기와 문장 부호가 차지하는 시간(초)")]
        [SerializeField, Min(0f)] private float _plainSeconds = .09f;
        [Tooltip("밝게 나타난 글자가 원래 색으로 가라앉는 시간(초)")]
        [SerializeField, Min(.01f)] private float _settleSeconds = .22f;
        [Tooltip("한 문장이 끝나고 다음 문장이 나오기까지 쉬는 시간(초)")]
        [SerializeField, Min(0f)] private float _linePause = .9f;
        [Tooltip("다 나온 글이 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = 3f;
        [SerializeField, Min(.01f)] private float _leaveSeconds = 1.1f;
        [Tooltip("사라지는 동안 글이 커지는 정도")]
        [SerializeField, Range(0f, .5f)] private float _swell = .06f;

        [Header("소리")]
        [Tooltip("글을 보는 동안 깔리는 소리 전체에 곱하는 배율")]
        [SerializeField, Range(0f, 1f)] private float _soundLevel = .06f;
        [Tooltip("사진을 거두는 동안 깔리는 소리가 가라앉는 시간(초)")]
        [SerializeField, Min(0f)] private float _quietSeconds = .64f;
        private Func<string> _source;
        private float _elapsed;
        private float _writeSeconds;

        private float WrittenAt => _silenceSeconds + _writeSeconds;
        private float LeaveAt => WrittenAt + _holdSeconds;

        /// <summary>보여 줄 글이 기다리거나 나오는 중인지</summary>
        internal bool Active => _source != null;
        internal bool Playing { get; private set; }
        internal bool Done => _elapsed >= LeaveAt + _leaveSeconds;

        /// <summary>마지막 사진을 본 뒤 보여 줄 글을 현재 언어로 돌려주는 source를 맡아 둔다. 비우면 글이 나오지 않는다.</summary>
        internal void Prepare(Func<string> source) => _source = source;

        /// <summary>글이 나오기 전에 깔리는 소리를 거의 들리지 않게 가라앉힌다.</summary>
        internal void Quiet() => GameSound.HushLoops(_soundLevel, _quietSeconds);

        /// <summary>맡아 둔 글을 처음부터 떠올리기 시작한다.</summary>
        internal void Begin()
        {
            gameObject.SetActive(true);
            Playing = true;
            _elapsed = _writeSeconds = 0f;
            _offsets = new Vector2[_slots.Length];
            _turns = new int[_slots.Length];
            for (int i = 0; i < _turns.Length; i++) _turns[i] = -1;
            Show();
        }

        /// <summary>지난 시간 delta만큼 연출을 진행한다.</summary>
        internal void Advance(float delta)
        {
            _elapsed += delta;
            Show();
        }

        /// <summary>글이 나오는 중이면 한 번에 다 보여 주고, 다 나왔으면 사라지게 한다.</summary>
        internal void Continue()
        {
            if (_elapsed < WrittenAt) _elapsed = WrittenAt;
            else if (_elapsed < LeaveAt) _elapsed = LeaveAt;
        }

        /// <summary>글을 감추고 맡아 둔 글을 버린다.</summary>
        internal void Clear()
        {
            _source = null;
            Playing = false;
            // 글이 나오는 중에 씬이 닫히면 이 오브젝트가 먼저 없어졌을 수 있다.
            if (this) gameObject.SetActive(false);
        }

        /// <summary>지난 시간에 맞춰 글의 크기와 나온 글자의 색을 바꾸고, 지금 나올 글자와 그 뒤의 자리에 기호를 보인다. 글이 다 나오는 데 걸리는 시간을 _writeSeconds에 저장한다.</summary>
        private void Show()
        {
            // 보는 도중 언어를 바꿔도 이어지게 글을 늘 현재 언어로 읽는다.
            _text.text = _source();
            // 사라지기 시작하는 때는 글의 길이로 정해지므로 앞 프레임에서 잰 길이를 쓴다.
            float left = _writeSeconds > 0f ? Mathf.Clamp01((_elapsed - LeaveAt) / _leaveSeconds) : 0f;
            _text.rectTransform.localScale = Vector3.one * (1f + _swell * left * left);
            // 기호가 바뀌어도 줄이 흔들리지 않게, 완성된 글로 자리를 잡고 아직 안 나온 글자만 감춘다.
            _text.ForceMeshUpdate();
            TMP_TextInfo info = _text.textInfo;
            float time = _elapsed - _silenceSeconds;
            float at = 0f;
            float lineAt = 0f;
            int used = 0;
            int row = 0;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo letter = info.characterInfo[i];
                bool scrambles = char.IsLetterOrDigit(letter.character);
                float shownAt = scrambles ? at + _scrambleSeconds : at;
                // 다음 문장의 자리는 쉬는 동안 비워 두고, 자동으로 바뀐 다음 줄에는 그 줄 차례가 될 때까지 기호를 놓지 않는다.
                if (scrambles && time >= lineAt && time < shownAt && used < _slots.Length && (used == 0 || letter.lineNumber == row))
                {
                    row = letter.lineNumber;
                    ShowSymbol(used++, letter, time);
                }
                Tint(info, letter, (time - shownAt) / _settleSeconds, left);
                at = letter.character == '\n' ? at + _linePause : scrambles ? shownAt : at + _plainSeconds;
                if (letter.character == '\n') lineAt = at;
            }
            for (int i = 0; i < _slots.Length; i++) _slots[i].enabled = i < used;
            _text.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
            _writeSeconds = at + _settleSeconds;
        }

        /// <summary>index번째 기호 칸을 글자 letter의 자리에 놓는다. 글이 나온 지 time초에 맞춰 바뀔 차례가 되면 기호를 새로 골라 위치, 기울기, 크기, 밝기를 튀게 하고 차례를 저장한다.</summary>
        private void ShowSymbol(int index, TMP_CharacterInfo letter, float time)
        {
            TMP_Text slot = _slots[index];
            // 칸마다 조금씩 어긋나게 바뀌어 한꺼번에 깜빡이지 않게 한다.
            int turn = Mathf.FloorToInt(time / _scrambleSeconds * _symbolTurns + (float)index / _slots.Length);
            if (turn != _turns[index])
            {
                _turns[index] = turn;
                slot.text = PickSymbol();
                _offsets[index] = UnityEngine.Random.insideUnitCircle * _shake;
                slot.rectTransform.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-_tilt, _tilt));
                slot.rectTransform.localScale = Vector3.one * UnityEngine.Random.Range(_sizes.x, _sizes.y);
                Color color = _text.color * UnityEngine.Random.Range(_symbolLevel, 1f);
                color.a = _text.color.a * Mathf.GammaToLinearSpace(1f - (float)index / _slots.Length);
                slot.color = color;
            }
            slot.rectTransform.localPosition = new Vector3((letter.origin + letter.xAdvance) * .5f, letter.baseLine, 0f) + (Vector3)_offsets[index];
        }

        /// <summary>지금 어느 칸에도 없는 기호 하나를 골라 반환한다. 모두 쓰고 있으면 아무 기호나 반환한다.</summary>
        private string PickSymbol()
        {
            int first = UnityEngine.Random.Range(0, _symbols.Length);
            for (int i = 0; i < _symbols.Length; i++)
            {
                string symbol = _symbols[(first + i) % _symbols.Length].ToString();
                if (!Array.Exists(_slots, slot => slot.text == symbol)) return symbol;
            }
            return _symbols[first].ToString();
        }

        /// <summary>글 info의 글자 letter를 나타난 뒤의 진행률 age에 맞춰 밝은 색에서 원래 색으로 바꾸고, 사라진 정도 left만큼 옅게 한다. age가 음수면 감춘다.</summary>
        private void Tint(TMP_TextInfo info, TMP_CharacterInfo letter, float age, float left)
        {
            if (!letter.isVisible) return;
            Color32 color = Color.Lerp(_flash, _text.color, Mathf.SmoothStep(0f, 1f, age));
            color.a = age < 0f ? (byte)0 : (byte)(255f * _text.color.a * Mathf.GammaToLinearSpace(1f - left));
            Color32[] colors = info.meshInfo[letter.materialReferenceIndex].colors32;
            for (int corner = 0; corner < 4; corner++) colors[letter.vertexIndex + corner] = color;
        }
    }
}
