using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>큰 창에서 사람을 고르는 칸 하나. 만난 사람 수만큼 켠다.</summary>
    [Serializable]
    public class HologramPersonTab
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _frame;
        [SerializeField] private Text _label;

        public Button Button => _button;
        public Image Frame => _frame;
        public Text Label => _label;
    }

    /// <summary>
    /// 상담 기록 홀로그램 큰 창의 얼굴, 이름, 기본 정보, 사람 칸, 조작 안내를 그리고, 여는 움직임에 맞춰 판을 펼친다.
    /// 기록 판은 HologramRecordBoard가 그린다. UI는 프리팹에 저장된 것을 받아 쓴다.
    /// </summary>
    public class HologramBigWindowView
    {
        private readonly Image _face;
        private readonly Text _name;
        private readonly Text[] _infoLabels;
        private readonly Text[] _infoValues;
        private readonly Text _hint;
        private readonly HologramPersonTab[] _tabs;
        private readonly HologramOpenPanel[] _panels;
        private readonly CanvasGroup[] _contentGroups;

        /// <summary>
        /// 큰 창 UI를 받아 만든다.
        /// face, name, infoLabels, infoValues, hint, tabs, panels(펼쳐지는 판), contentGroups(판이 다 펼쳐진 뒤 나타나는 묶음)를 사용하며, 다룰 UI를 정한다.
        /// </summary>
        public HologramBigWindowView(Image face, Text name, Text[] infoLabels, Text[] infoValues, Text hint,
            HologramPersonTab[] tabs, HologramOpenPanel[] panels, CanvasGroup[] contentGroups)
        {
            _face = face;
            _name = name;
            _infoLabels = infoLabels;
            _infoValues = infoValues;
            _hint = hint;
            _tabs = tabs;
            _panels = panels;
            _contentGroups = contentGroups;
        }

        /// <summary>
        /// 프리팹에 놓인 판 크기를 다 펼친 크기로 기억한다.
        /// 입력값은 없으며, 판마다 다 펼친 크기를 바꾼다.
        /// </summary>
        public void SavePanelSizes()
        {
            foreach (HologramOpenPanel panel in _panels) panel.SaveFullSize();
        }

        /// <summary>
        /// 고른 사람에 맞게 얼굴, 이름, 기본 정보, 조작 안내, 사람 칸을 그린다. 만난 사람이 한 명이면 이름표가 곧 그 사람이므로 고르는 칸을 두지 않는다.
        /// selected, writable(그 사람의 기록을 지금 쓸 수 있는지), tabColor, tabSelectedColor, 만난 사람 목록을 사용하며, 큰 창의 그림과 글을 바꾼다.
        /// </summary>
        public void Draw(HologramProfile selected, bool writable, Color tabColor, Color tabSelectedColor)
        {
            _face.sprite = selected != null ? selected.Photo : null;
            _face.enabled = _face.sprite != null;
            _name.text = selected != null ? selected.DisplayName : "";
            DrawInfo(selected);
            _hint.text = Strings.Get(writable ? "holo.write_hint" : "holo.view_hint");

            IReadOnlyList<HologramProfile> met = HologramRecords.Met;
            for (int i = 0; i < _tabs.Length; i++)
            {
                bool on = met.Count > 1 && i < met.Count;
                if (_tabs[i].Button.gameObject.activeSelf != on) _tabs[i].Button.gameObject.SetActive(on);
                if (!on) continue;
                _tabs[i].Label.text = met[i].DisplayName;
                _tabs[i].Frame.color = met[i] == selected ? tabSelectedColor : tabColor;
            }
        }

        /// <summary>
        /// 기본 정보 줄을 항목 이름과 값으로 나눠 그린다. 한 줄은 "항목  값"처럼 두 칸을 띄워 적는다.
        /// selected의 기본 정보를 사용하며, 항목 이름과 값 글을 바꾼다.
        /// </summary>
        private void DrawInfo(HologramProfile selected)
        {
            string[] lines = selected != null ? selected.InfoText().Split('\n') : new string[0];
            for (int i = 0; i < _infoLabels.Length; i++)
            {
                string line = i < lines.Length ? lines[i] : "";
                int cut = line.IndexOf("  ", StringComparison.Ordinal);
                _infoLabels[i].text = cut >= 0 ? line.Substring(0, cut).Trim() : "";
                _infoValues[i].text = cut >= 0 ? line.Substring(cut).Trim() : line.Trim();
            }
        }

        /// <summary>
        /// 여는 움직임의 장에 맞춰 판을 펼친다. 판이 다 펼쳐진 뒤에 얼굴과 글, 버튼이 나타난다.
        /// frame(지금 장, 다 열렸으면 아주 큰 값)과 done(다 펼쳐졌는지)을 사용하며, 판의 켜짐과 크기, 묶음의 투명도와 눌림을 바꾼다.
        /// </summary>
        public void ApplyOpenLook(int frame, bool done)
        {
            foreach (HologramOpenPanel panel in _panels) panel.Apply(frame);
            foreach (CanvasGroup group in _contentGroups)
            {
                group.alpha = done ? 1f : 0f;
                group.blocksRaycasts = done;
            }
        }
    }
}
