using System;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>마지막 판을 맞춘 뒤 퍼즐이 사라진 렌즈 안에 붉은 글을 한 글자씩 떠올렸다가 번지듯 지운다. 시간은 EvidencePuzzle이 흘려보낸다.</summary>
    internal sealed class RedMessage : MonoBehaviour
    {
        [Header("눈 안의 글")]
        [SerializeField] private TMP_Text _text;

        [Header("연출 시간")]
        [Tooltip("빛이 사라진 뒤 첫 글자가 나오기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _silenceSeconds = .7f;
        [SerializeField, Min(.01f)] private float _letterSeconds = .09f;
        [Tooltip("글자 하나가 옅게 나타나 다 진해지는 시간(초)")]
        [SerializeField, Min(.01f)] private float _soakSeconds = .35f;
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
        private Func<string> _source;
        private float _elapsed;
        private float _writeSeconds;

        private float WrittenAt => _silenceSeconds + _writeSeconds;
        private float LeaveAt => WrittenAt + _holdSeconds;

        /// <summary>보여 줄 글이 기다리거나 나오는 중인지</summary>
        internal bool Active => _source != null;
        internal bool Playing { get; private set; }
        internal bool Done => _elapsed >= LeaveAt + _leaveSeconds;

        /// <summary>빛이 사라지면 보여 줄 글을 현재 언어로 돌려주는 source를 맡아 둔다. 비우면 글이 나오지 않는다.</summary>
        internal void Prepare(Func<string> source) => _source = source;

        /// <summary>글이 나오기 전에 seconds초에 걸쳐 깔리는 소리를 거의 들리지 않게 가라앉힌다.</summary>
        internal void Quiet(float seconds) => GameSound.HushLoops(_soundLevel, seconds);

        /// <summary>맡아 둔 글을 처음부터 떠올리기 시작한다.</summary>
        internal void Begin()
        {
            gameObject.SetActive(true);
            Playing = true;
            _elapsed = _writeSeconds = 0f;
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

        /// <summary>지난 시간에 맞춰 글의 크기와 글자마다 나타나고 사라진 정도를 바꾼다. 글이 다 나오는 데 걸리는 시간을 _writeSeconds에 저장한다.</summary>
        private void Show()
        {
            // 보는 도중 언어를 바꿔도 이어지게 글을 늘 현재 언어로 읽는다.
            _text.text = _source();
            // 사라지기 시작하는 때는 글의 길이로 정해지므로 앞 프레임에서 잰 길이를 쓴다.
            float left = _writeSeconds > 0f ? Mathf.Clamp01((_elapsed - LeaveAt) / _leaveSeconds) : 0f;
            _text.rectTransform.localScale = Vector3.one * (1f + _swell * left * left);
            _text.ForceMeshUpdate();
            TMP_TextInfo info = _text.textInfo;
            float at = 0f;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo letter = info.characterInfo[i];
                float shown = Mathf.SmoothStep(0f, 1f, (_elapsed - _silenceSeconds - at) / _soakSeconds);
                MemoryGlimpse.FadeLetter(info, letter, Mathf.GammaToLinearSpace(shown * (1f - left)));
                at += letter.character == '\n' ? _linePause : _letterSeconds;
            }
            _text.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
            _writeSeconds = at + _soakSeconds;
        }
    }
}
