using System.Collections.Generic;
using System;

using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>상담 호출로 넘어갈 씬 하나. 관리자와 그 관리자의 상담 씬 이름을 짝짓는다.</summary>
    [Serializable]
    public class CallTarget
    {
        [SerializeField] private HologramProfile _profile;
        [Tooltip("호출하면 넘어갈 상담 씬 이름. Build Settings에 있어야 넘어간다")]
        [SerializeField] private string _scene;

        public HologramProfile Profile => _profile;
        public string Scene => _scene;
    }

    /// <summary>
    /// 상담 기록 창의 관리자 화면에 있는 상담 호출 버튼을 맡는다. 누르면 "호출 중…"을 잠깐 보인 뒤, 상담 씬이 이어진 관리자면 "호출함", 아니면 "응답 없음"으로 남는다.
    /// 씬으로 넘어가는 일은 MonitorUI가 한다. 누가 호출됐는지는 이 씬 안에서만 기억한다.
    /// </summary>
    public class MonitorCallButton : MonoBehaviour
    {
        [Header("번역")]
        [SerializeField] private LocalizedString _callText = new LocalizedString();
        [SerializeField] private LocalizedString _callingText = new LocalizedString();
        [SerializeField] private LocalizedString _calledText = new LocalizedString();
        [SerializeField] private LocalizedString _noAnswer = new LocalizedString();

        [Header("연결")]
        [Tooltip("버튼 뿌리. 누르는 영역이고, 보일 때만 켠다")]
        [SerializeField] private RectTransform _root;
        [Tooltip("버튼 바탕. 상태와 마우스 위에 따라 색이 바뀐다")]
        [SerializeField] private Image _fill;
        [SerializeField] private Text _label;

        [Header("호출 씬")]
        [Tooltip("관리자마다 호출하면 넘어갈 상담 씬. 없거나 Build Settings에 없는 씬이면 응답 없음으로 남는다")]
        [SerializeField] private CallTarget[] _targets = new CallTarget[0];

        [Header("모습")]
        [SerializeField] private Color _color = new Color32(52, 52, 54, 255);
        [SerializeField] private Color _hoverColor = new Color32(86, 86, 88, 255);
        [Tooltip("호출 중과 호출한 뒤의 바탕 색")]
        [SerializeField] private Color _calledColor = new Color32(30, 30, 32, 255);
        [Tooltip("누른 뒤 \"호출 중…\"으로 머무는 시간 (초)")]
        [SerializeField, Min(0f)] private float _callingSeconds = 1.5f;

        private readonly Dictionary<HologramProfile, float> _calledAt = new Dictionary<HologramProfile, float>();

        /// <summary>버튼의 누르는 영역</summary>
        public RectTransform Root => _root;

        /// <summary>
        /// 아직 호출하지 않은 사람이면 호출을 시작한다.
        /// profile과 지금 시각을 사용하며, 호출한 사람과 시각을 기억한다. 새로 호출했으면 true를 반환한다.
        /// </summary>
        public bool Press(HologramProfile profile)
        {
            if (profile == null || _calledAt.ContainsKey(profile)) return false;
            _calledAt[profile] = Time.unscaledTime;
            return true;
        }

        /// <summary>
        /// 호출을 시작한 뒤 "호출 중…" 시간이 다 지났는지 본다.
        /// profile, 호출 기록, _callingSeconds를 사용하며, 지났으면 true를 반환한다.
        /// </summary>
        public bool CallingDone(HologramProfile profile)
        {
            return profile != null && _calledAt.TryGetValue(profile, out float at) && Time.unscaledTime - at >= _callingSeconds;
        }

        /// <summary>
        /// 관리자를 호출하면 넘어갈 상담 씬을 찾는다.
        /// profile과 _targets, Build Settings를 사용하며, 넘어갈 수 있는 씬 이름(없으면 null)을 반환한다.
        /// </summary>
        public string SceneOf(HologramProfile profile)
        {
            foreach (CallTarget t in _targets)
            {
                if (t.Profile != profile || string.IsNullOrEmpty(t.Scene)) continue;
                if (Application.CanStreamedLevelBeLoaded(t.Scene)) return t.Scene;
            }
            return null;
        }

        /// <summary>
        /// 버튼을 그린다. 보일 때만 켜고, 호출 전에는 "상담 호출", 누른 뒤 정한 시간 동안 "호출 중…", 그 뒤로는 상담 씬이 있으면 "호출함", 없으면 "응답 없음"을 보인다.
        /// profile, shown(보일지), hover(마우스가 위에 있는지), 호출 기록을 사용하며, 버튼의 켜짐, 글, 바탕 색을 바꾼다.
        /// </summary>
        public void Draw(HologramProfile profile, bool shown, bool hover)
        {
            HologramView.SetActive(_root.gameObject, shown);
            if (!shown) return;
            LocalizedString key = _callText;
            Color color = hover ? _hoverColor : _color;
            if (_calledAt.TryGetValue(profile, out float at))
            {
                if (Time.unscaledTime - at < _callingSeconds) key = _callingText;
                else key = SceneOf(profile) != null ? _calledText : _noAnswer;
                color = _calledColor;
            }
            _label.text = (key.IsEmpty ? "" : key.GetLocalizedString());
            if (_fill.color != color) _fill.color = color;
        }
    }
}
