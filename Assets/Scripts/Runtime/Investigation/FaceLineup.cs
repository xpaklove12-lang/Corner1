using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>경찰 자료 검색에서 나온 닮은 얼굴들 가운데 같은 사람을 눌러 찾게 하는 화면. 틀린 얼굴은 흐려지고, 맞는 얼굴은 커진 뒤 창에 알린다.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class FaceLineup : MonoBehaviour
    {
        private const int NONE = -1;
        // 프레임이 길어도 과정을 건너뛰지 않게 한 번에 흐르는 시간을 제한한다.
        private const float LONGEST_STEP = 0.05f;

        [Header("얼굴")]
        [Tooltip("보이는 순서대로 놓은 얼굴 단추. 단추 색의 Disabled가 틀린 얼굴의 색이다")]
        [SerializeField] private Button[] _faces;
        [Tooltip("맞는 얼굴의 순서. 1부터 센다")]
        [SerializeField, Min(1)] private int _answer = 1;
        private int _found = NONE;

        [Header("맞는 얼굴을 찾은 뒤")]
        [Tooltip("커진 얼굴이 놓일 자리와 크기")]
        [SerializeField] private RectTransform _closeup;
        [Tooltip("얼굴이 커지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _growSeconds = 0.5f;
        [Tooltip("커진 얼굴을 보여 주고 기사로 넘어가기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = 1f;
        private float _elapsed;
        private Vector2 _startPosition;
        private Vector2 _startSize;

        /// <summary>틀린 얼굴을 누르거나 커진 얼굴을 다 보여 주어 상태가 바뀌었을 때 알린다.</summary>
        internal event Action Changed;

        /// <summary>틀린 얼굴을 한 번이라도 눌렀는지</summary>
        internal bool Missed { get; private set; }
        /// <summary>맞는 얼굴을 찾아 다 보여 주었는지</summary>
        internal bool Done { get; private set; }

        void Awake()
        {
            for (int i = 0; i < _faces.Length; i++)
            {
                int face = i;
                _faces[i].onClick.AddListener(() => Pick(face));
            }
        }

        void Update()
        {
            if (_found == NONE || Done) return;
            _elapsed += Mathf.Min(Time.unscaledDeltaTime, LONGEST_STEP);
            float grown = Mathf.SmoothStep(0f, 1f, _elapsed / _growSeconds);
            RectTransform face = (RectTransform)_faces[_found].transform;
            face.anchoredPosition = Vector2.Lerp(_startPosition, _closeup.anchoredPosition, grown);
            face.sizeDelta = Vector2.Lerp(_startSize, _closeup.sizeDelta, grown);
            if (_elapsed < _growSeconds + _holdSeconds) return;
            Done = true;
            Changed?.Invoke();
        }

        /// <summary>번호 face(0부터)인 얼굴을 고른다. 맞으면 다른 얼굴을 누르지 못하게 하고 키우기 시작하며, 틀리면 그 얼굴만 흐리게 잠근다.</summary>
        private void Pick(int face)
        {
            if (face != _answer - 1)
            {
                _faces[face].interactable = false;
                Missed = true;
                GameSound.Play(SoundCue.LookupFail);
                Changed?.Invoke();
                return;
            }
            _found = face;
            RectTransform rect = (RectTransform)_faces[face].transform;
            _startPosition = rect.anchoredPosition;
            _startSize = rect.sizeDelta;
            rect.SetAsLastSibling();
            GetComponent<CanvasGroup>().blocksRaycasts = false;
            GameSound.Play(SoundCue.LookupDone);
        }
    }
}
