using System.Collections.Generic;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>옵토그래퍼에서 복구한 기억과 파견 기록을 수사 단말의 파일 탭으로 표시한다.</summary>
    public sealed class ClueBrowser : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("모은 조각을 알려 주는 마음의 목소리")]
        [SerializeField] private PupilVoice _voice;
        [Tooltip("조합으로 얻은 결론을 알려 주는 조합")]
        [SerializeField] private FragmentFusion _fusion;

        [Header("화면")]
        [Tooltip("수사 기록 창의 최상위 오브젝트")]
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text[] _files;
        [SerializeField] private GameObject[] _fileSelections;
        [SerializeField] private RectTransform[] _slots = new RectTransform[0];
        [SerializeField] private TMP_Text _keys;

        private bool _open;
        private int _index;
        private readonly List<string> _clues = new List<string>();

        /// <summary>단서 보기 화면이 열려 있는지</summary>
        internal bool IsOpen => _open;
        internal int Index => _index;
        internal string SelectedFlag => _open && _clues.Count > 0 ? _clues[_index] : null;

        /// <summary>다이얼 방향 direction에 따라 단서 목록을 순환하고 본문을 갱신한다.</summary>
        internal void NextFile(int direction)
        {
            if (_clues.Count > 0) SelectFile((_index + direction + _clues.Count) % _clues.Count);
        }

        /// <summary>목록에서 누른 파일 번호 index의 내용을 표시한다.</summary>
        public void SelectFile(int index)
        {
            _index = index;
            Refresh();
        }

        void Awake()
        {
            _root.SetActive(false);
            Loc.LanguageChanged += Reload;
        }

        void OnDestroy() => Loc.LanguageChanged -= Reload;

        void OnDisable()
        {
            SetOpen(false);
        }

        /// <summary>
        /// 화면을 열거나 닫는다. 열 때 단서 목록을 다시 모으고 가장 최근 단서를 고른다.
        /// open과 소리를 내지 않을지 정하는 silent를 사용하며, _open, _index, _clues, 화면 표시, 단서 보기 입력 막기를 바꾼다.
        /// </summary>
        internal void SetOpen(bool open, bool silent = false)
        {
            if (_open == open) return;
            _open = open;
            // 사진 창과 함께 열리고 닫히므로 창 소리는 따로 내지 않는다.
            // 창을 열어 둔 채 씬이 닫히면 화면이 이 컴포넌트보다 먼저 없어질 수 있다. 그때도 입력 막기는 풀어야 한다.
            if (_root != null) _root.SetActive(open);
            if (open)
            {
                ModalInput.Open(Modal.Clues);
                Collect();
                _index = Mathf.Max(0, _clues.Count - 1);
                Refresh();
            }
            else ModalInput.Close(Modal.Clues);
        }

        /// <summary>기록이나 언어가 바뀌면 열린 창의 선택 번호를 유지하며 수집한 단서로 파일 탭을 다시 채운다.</summary>
        internal void Reload()
        {
            if (!_open) return;
            Collect();
            Refresh();
        }

        /// <summary>
        /// 모은 조각(얻은 순서) 뒤에 조합으로 얻은 결론(얻은 순서)을 이어 단서 목록을 만든다. 파일 탭 수까지만 담는다.
        /// 마음의 목소리의 모은 조각과 조합의 얻은 결론을 사용하며, _clues를 바꾼다.
        /// </summary>
        private void Collect()
        {
            _clues.Clear();
            foreach (string flag in _voice.Collected) if (_clues.Count < _slots.Length) _clues.Add(flag);
            foreach (string flag in _fusion.Made) if (_clues.Count < _slots.Length) _clues.Add(flag);
        }

        /// <summary>단서 목록과 선택 번호를 읽어 파일 탭의 제목과 강조 상태, 현재 위치를 갱신한다.</summary>
        private void Refresh()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                bool show = i < _clues.Count;
                if (_slots[i].gameObject.activeSelf != show) _slots[i].gameObject.SetActive(show);
                if (!show) continue;
                string flag = _clues[i];
                _files[i].text = Flags.TitleOf(flag);
                _files[i].color = i == _index ? Color.white : Color.black;
                _fileSelections[i].SetActive(i == _index);
            }
            _keys.text = _clues.Count == 0 ? "0 / 0" : $"{_index + 1} / {_clues.Count}";
        }
    }
}
