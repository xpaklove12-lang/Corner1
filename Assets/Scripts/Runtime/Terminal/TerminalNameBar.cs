using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 명단과 기록 쪽 아래의 이름 칸. 두 쪽에서 누른 이름이 적히고, 보내기를 누르면 그 이름을 판독기로 보내 판정받는다.
    /// 판독기의 눈이 바뀌면 적은 이름을 지우고, 주인을 맞힌 눈이면 그 이름을 보인 채 보낼 수 없다.
    /// </summary>
    public class TerminalNameBar : MonoBehaviour
    {
        private const int NONE = -1;

        [Header("연결")]
        [Tooltip("이름을 보낼 눈이 든 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("이름 칸 전체. 이름을 고르는 쪽을 볼 때만 보인다")]
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private Button _send;
        [SerializeField] private TMP_Text _sendText;

        [Header("문구")]
        [Tooltip("이름 줄. {name}이 적은 이름으로 바뀐다")]
        [SerializeField, SceneText] private string _nameLabel;
        [Tooltip("아직 이름을 적지 않았을 때의 글")]
        [SerializeField, SceneText] private string _unknownName;
        [SerializeField, SceneText] private string _sendLabel;
        [Tooltip("시신을 먼저 찾아야 하는 눈에서, 아직 시신을 조사하지 않았을 때 이름 줄에 나오는 글")]
        [SerializeField, SceneText] private string _needsBodyText;

        [Header("색")]
        [Tooltip("보낼 수 있을 때의 버튼 바탕")]
        [SerializeField] private Color _readyBack = new Color(0.72f, 0.855f, 0.925f);
        [SerializeField] private Color _readyInk = Color.black;
        [Tooltip("보낼 이름이 없을 때의 버튼 바탕")]
        [SerializeField] private Color _idleBack = new Color(0.12f, 0.12f, 0.12f);
        [SerializeField] private Color _idleInk = new Color(0.4f, 0.4f, 0.4f);

        private int _eye = NONE;
        // 이름 줄에 시신을 먼저 찾아야 한다고 쓴 상태인지
        private bool _needsBody;

        /// <summary>보내기를 눌렀을 때. 적은 이름을 넘긴다</summary>
        public event Action<string> Sent;

        /// <summary>적은 이름(명단의 원래 이름). 없으면 null이다</summary>
        public string Name { get; private set; }

        /// <summary>적은 이름을 누를 수 있는 때인지. 터미널이 쪽을 다 펼쳐 보이는 동안만 켠다</summary>
        public bool AcceptsInput { get; set; }

        /// <summary>이름을 적을 수 있는지. 판독기에 눈이 있고 아직 주인을 맞히지 않았을 때다</summary>
        public bool CanWrite => _reader.HasEye && !_reader.SelectedApproved;

        private bool CanSend => AcceptsInput && CanWrite && !NeedsBody && Name != null;

        /// <summary>판독기의 눈이 시신을 먼저 찾아 조사해야 이름을 보낼 수 있는 때인지</summary>
        private bool NeedsBody => _reader.HasEye && _reader.SelectedNeedsBody;

        void Awake()
        {
            _send.onClick.AddListener(Send);
            Loc.LanguageChanged += Refresh;
        }

        void OnDestroy() => Loc.LanguageChanged -= Refresh;

        void LateUpdate()
        {
            int eye = _reader.HasEye ? _reader.Selected : NONE;
            if (eye != _eye)
            {
                // 앞의 눈에 적던 이름이 새 눈으로 넘어가지 않게 한다.
                _eye = eye;
                Name = null;
                Refresh();
            }
            if (NeedsBody != _needsBody) Refresh();
            _send.interactable = CanSend;
            _send.image.color = CanSend ? _readyBack : _idleBack;
            _sendText.color = CanSend ? _readyInk : _idleInk;
        }

        /// <summary>
        /// 이름 칸을 보이거나 숨긴다.
        /// on을 사용하며, 이름 칸이 보이는지와 글을 바꾼다.
        /// </summary>
        public void SetShown(bool on)
        {
            _group.alpha = on ? 1f : 0f;
            _group.interactable = on;
            _group.blocksRaycasts = on;
            if (on) Refresh();
        }

        /// <summary>
        /// 누른 이름을 적는다. 이미 적은 이름이면 지운다. 이름을 적을 수 없으면 무시한다.
        /// person(명단의 원래 이름)을 사용하며, Name과 화면 글을 바꾼다.
        /// </summary>
        public void Write(string person)
        {
            if (!CanWrite) return;
            Name = person == Name ? null : person;
            GameSound.Play(SoundCue.Select);
            Refresh();
        }

        /// <summary>
        /// 적은 이름을 지운다.
        /// 입력값은 없으며, Name과 화면 글을 바꾼다.
        /// </summary>
        public void Clear()
        {
            Name = null;
            Refresh();
        }

        /// <summary>
        /// 적은 이름을 판독기로 보낸다고 알린다.
        /// Name을 사용하며, Sent를 부른다.
        /// </summary>
        private void Send()
        {
            if (!CanSend) return;
            GameSound.Play(SoundCue.Select);
            Sent?.Invoke(Name);
        }

        /// <summary>
        /// 이름 줄과 버튼 글을 지금 언어로 쓴다. 주인을 맞힌 눈이면 그 이름을, 시신을 먼저 찾아야 하면 그렇다고 쓴다.
        /// 판독기의 눈과 Name, NeedsBody를 사용하며, 화면 글과 _needsBody를 바꾼다.
        /// </summary>
        private void Refresh()
        {
            string person = _reader.HasEye && _reader.SelectedApproved ? _reader.SelectedOwner : Name;
            _needsBody = NeedsBody;
            _nameText.text = _needsBody ? Strings.Scene(_needsBodyText) : Strings.Fill(Strings.Scene(_nameLabel), "name", person != null ? Strings.Name(person) : Strings.Scene(_unknownName));
            _sendText.text = Strings.Scene(_sendLabel);
        }
    }
}
