using System.Collections.Generic;

using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>사람 정보와 사람 고르는 줄을 그리는 데 쓰는 UI 묶음. MonitorUI의 Inspector 값을 담아 넘긴다.</summary>
    public struct HologramProfileLayout
    {
        public GameObject PersonPanel;
        public GameObject RecordPanel;
        public Image Photo;
        public Sprite UnknownPhoto;
        public Sprite UnknownAvatar;
        public Text Summary;
        public Text Name;
        public Text Info;
        public Text RecordCount;
        public Text PersonIndex;
        public GameObject ViewControls;
        public HologramTone[] Tones;
        public HologramPersonTab[] Tabs;
        public Font TabFont;
        public Font TabSelectedFont;
        public Color TabColor;
        public Color TabSelectedColor;
        public RectTransform ZoomScreen;
        public Camera ScreenCamera;
    }

    /// <summary>
    /// 고른 사람의 사진, 이름, 기본 정보, 기록 수와 사람 고르는 줄을 그리고, 마우스 아래의 사람 칸을 찾는다.
    /// </summary>
    public class HologramProfileView
    {
        private readonly MonitorUI _monitor;
        // 기본 정보 줄에서 항목 사이에 넣는 글.
        private const string INFO_JOIN = "    ·    ";

        private readonly HologramProfileLayout _ui;

        /// <summary>
        /// 사람 정보 UI를 받아 만든다.
        /// ui를 사용하며, _ui에 담는다.
        /// </summary>
        public HologramProfileView(MonitorUI monitor, HologramProfileLayout ui)
        {
            _monitor = monitor;
            _ui = ui;
        }

        /// <summary>
        /// 사람 정보 묶음의 켜짐과 사람 고르는 줄을 그린다. 고른 사람이 없으면 묶음을 끈다.
        /// selected, writing, roster(넘겨 보는 사람 목록)를 사용하며, 묶음과 사람 칸의 켜짐과 모습을 바꾼다.
        /// </summary>
        public void DrawFrame(HologramProfile selected, bool writing, IReadOnlyList<HologramProfile> roster)
        {
            bool any = selected != null;
            HologramView.SetActive(_ui.PersonPanel, any);
            HologramView.SetActive(_ui.RecordPanel, any);
            if (_ui.PersonIndex.enabled != any) _ui.PersonIndex.enabled = any;
            HologramView.SetActive(_ui.ViewControls, !writing);
            DrawTabs(selected, roster);
        }

        /// <summary>
        /// 고른 사람의 정보를 그린다.
        /// p, writeBlend(쓰는 동안 색으로 섞는 정도 0~1), done(다 쓴 칸 수), consults(상담 수), roster(넘겨 보는 사람 목록)를 사용하며, 사진, 이름, 기본 정보, 기록 수, 순번, 밝기를 바꾼다.
        /// </summary>
        public void DrawPerson(HologramProfile p, float writeBlend, int done, int consults, IReadOnlyList<HologramProfile> roster)
        {
            // 쓰기 덮개가 서서히 깔리고 걷히도록 쓰는 동안 색을 섞는 정도로 받는다.
            foreach (HologramTone tone in _ui.Tones) tone.Apply(writeBlend);
            // 만나지 않은 사람은 사진이 있어도 보이지 않는다.
            _ui.Photo.sprite = p.Photo != null && HologramRecords.HasMet(p) ? p.Photo : _ui.UnknownPhoto;
            _ui.Name.text = HologramRecordText.NameOf(p);
            _ui.Info.text = string.Join(INFO_JOIN, p.InfoText().Split('\n'));
            _ui.Summary.text = (_monitor.SummaryFormat.IsEmpty ? "" : _monitor.SummaryFormat.GetLocalizedString(Mathf.Max(consults, done), done));
            _ui.RecordCount.text = done.ToString();
            int index = 0;
            for (int i = 0; i < roster.Count; i++)
                if (roster[i] == p) index = i;
            _ui.PersonIndex.text = $"{index + 1} / {Mathf.Max(1, roster.Count)}";
        }

        /// <summary>
        /// 마우스 아래에 있는 사람 칸을 찾는다. 사람 칸은 렌더 텍스처 위에 있으므로 확대 화면 안의 자리를 프로그램 화면 좌표로 바꿔 판정한다.
        /// mouse, _zoomScreen, _screenCamera, 켜진 사람 칸을 사용하며, 칸 순서(없으면 -1)를 반환한다.
        /// </summary>
        public int TabUnderMouse(Mouse mouse)
        {
            if (mouse == null) return -1;
            // 확대 화면도 16:9 틀 카메라로 그려지므로 그 캔버스의 카메라로 자리를 바꾼다.
            Camera zoomCamera = _ui.ZoomScreen.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_ui.ZoomScreen, mouse.position.ReadValue(), zoomCamera, out Vector2 local)) return -1;
            Rect r = _ui.ZoomScreen.rect;
            Vector2 uv = new Vector2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height);
            if (uv.x < 0f || uv.x > 1f || uv.y < 0f || uv.y > 1f) return -1;
            Vector2 screenPoint = new Vector2(uv.x * _ui.ScreenCamera.pixelWidth, uv.y * _ui.ScreenCamera.pixelHeight);
            for (int i = 0; i < _ui.Tabs.Length; i++)
            {
                if (!_ui.Tabs[i].Root.gameObject.activeSelf) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(_ui.Tabs[i].Root, screenPoint, _ui.ScreenCamera)) return i;
            }
            return -1;
        }

        /// <summary>
        /// 사람 고르는 줄을 그린다. 넘겨 보는 사람이 둘 이상일 때만 그 수만큼 칸을 켜고, 고른 사람 칸에 밑줄을 긋는다.
        /// roster(넘겨 보는 사람 목록)와 selected를 사용하며, 사람 칸의 켜짐, 얼굴, 이름, 글꼴, 색, 밑줄을 바꾼다.
        /// </summary>
        private void DrawTabs(HologramProfile selected, IReadOnlyList<HologramProfile> roster)
        {
            for (int i = 0; i < _ui.Tabs.Length; i++)
            {
                HologramPersonTab tab = _ui.Tabs[i];
                // 넘겨 볼 사람이 한 명이면 큰 이름이 곧 그 사람이므로 고르는 줄을 두지 않는다.
                bool on = selected != null && roster.Count > 1 && i < roster.Count;
                HologramView.SetActive(tab.Root.gameObject, on);
                if (!on) continue;
                bool chosen = roster[i] == selected;
                tab.Face.sprite = roster[i].Avatar != null && HologramRecords.HasMet(roster[i]) ? roster[i].Avatar : _ui.UnknownAvatar;
                tab.Label.text = HologramRecordText.NameOf(roster[i]);
                tab.Label.font = chosen ? _ui.TabSelectedFont : _ui.TabFont;
                tab.Label.color = chosen ? _ui.TabSelectedColor : _ui.TabColor;
                HologramView.SetActive(tab.Underline.gameObject, chosen);
            }
        }
    }
}
