using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>책상 손님과 그 사람의 기록 정보 짝.</summary>
    [Serializable]
    public class HologramGuest
    {
        [SerializeField] private Client _guest;
        [SerializeField] private HologramProfile _profile;

        public Client Guest => _guest;
        public HologramProfile Profile { get => _profile; internal set => _profile = value; }
    }

    /// <summary>사람 고르는 줄의 칸 하나. 만난 사람이 둘 이상일 때 만난 사람 수만큼 켠다.</summary>
    [Serializable]
    public class HologramPersonTab
    {
        [SerializeField] private RectTransform _root;
        [SerializeField] private Image _face;
        [SerializeField] private Text _label;
        [SerializeField] private Image _underline;

        public RectTransform Root => _root;
        public Image Face => _face;
        public Text Label => _label;
        public Image Underline => _underline;
    }

    /// <summary>기록 목록의 상담 칸 하나. 뿌리를 머리말 잉크 위 끝에 두고, 머리말, 오른쪽 상태 글, 본문, 아래 구분선을 담는다.</summary>
    [Serializable]
    public class HologramRecordBlock
    {
        [SerializeField] private RectTransform _root;
        [SerializeField] private Text _title;
        [SerializeField] private Text _status;
        [Tooltip("본문 줄들의 뿌리. 첫 줄 잉크 위 끝에 둔다")]
        [SerializeField] private RectTransform _bodyRow;
        [SerializeField] private Text _body;
        [SerializeField] private RectTransform _divider;

        public RectTransform Root => _root;
        public Text Title => _title;
        public Text Status => _status;
        public RectTransform BodyRow => _bodyRow;
        public Text Body => _body;
        public RectTransform Divider => _divider;
    }

    /// <summary>기록을 쓰는 동안 밝기가 바뀌는 고정 요소 하나와 볼 때, 쓸 때의 색.</summary>
    [Serializable]
    public class HologramTone
    {
        [SerializeField] private Graphic _target;
        [SerializeField] private Color _view = Color.white;
        [SerializeField] private Color _write = Color.white;

        /// <summary>
        /// 요소의 색을 볼 때의 색과 쓸 때의 색 사이로 맞춘다.
        /// amount(0이면 볼 때, 1이면 쓸 때), _view, _write를 사용하며, _target의 색을 바꾼다.
        /// </summary>
        public void Apply(float amount)
        {
            // 쓰기 덮개가 서서히 걷히도록 두 색 사이를 섞는다.
            Color c = Color.Lerp(_view, _write, amount);
            if (_target.color != c) _target.color = c;
        }
    }

    /// <summary>상담 기록 화면 클래스들이 함께 쓰는 UI 보조.</summary>
    public static class HologramView
    {
        /// <summary>
        /// 오브젝트의 켜짐이 다를 때만 바꾼다.
        /// target과 on을 사용하며, target의 켜짐을 바꾼다.
        /// </summary>
        public static void SetActive(GameObject target, bool on)
        {
            if (target.activeSelf != on) target.SetActive(on);
        }
    }
}
