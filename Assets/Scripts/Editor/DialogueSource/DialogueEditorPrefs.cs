using System;
using System.Collections.Generic;
using System.IO;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 대사 편집기의 개인 설정. 노드 위치, 확대, 화면 이동, 접기와 속성 칸의 너비, 화면 글 목록에서 접은 묶음을 UserSettings/DialogueEditor.json에 둔다.
    /// UserSettings는 Git에 올라가지 않으므로 Game 표와 팀 설정에 섞이지 않는다.
    /// </summary>
    [Serializable]
    public class DialogueEditorPrefs
    {
        private const string PATH = "UserSettings/DialogueEditor.json";

        [Serializable]
        public class NodeState
        {
            public string Key = "";
            public Vector2 Position;
            public bool HasPosition;
            public Vector2 Size;
            public bool HasSize;
            public bool Collapsed;
        }

        [Serializable]
        public class DocState
        {
            public string Doc = "";
            public float Zoom = 1f;
            public Vector2 Pan = new Vector2(20f, 20f);
            public List<NodeState> Nodes = new List<NodeState>();
        }

        [Serializable]
        public class ScenarioLink
        {
            public string Name = "";
            public string NotePath = "";
        }

        [SerializeField] private List<DocState> _docs = new List<DocState>();
        [SerializeField] private List<ScenarioLink> _scenarios = new List<ScenarioLink>();
        [SerializeField] private List<string> _closedGroups = new List<string>();
        [SerializeField] private string _lastDoc = "";
        [SerializeField] private float _inspectorWidth = 420f;

        private static DialogueEditorPrefs _instance;

        public string LastDoc { get => _lastDoc; set { _lastDoc = value ?? ""; Save(); } }
        /// <summary>오른쪽 속성 칸의 너비. 끄는 동안 계속 바뀌므로 파일에는 Save를 불러야 쓴다</summary>
        public float InspectorWidth { get => _inspectorWidth; set => _inspectorWidth = value; }

        /// <summary>
        /// 설정 파일을 한 번 읽어 둔다.
        /// 입력값은 없으며, 설정 객체를 반환한다. 파일이 없거나 깨졌으면 빈 설정을 쓴다.
        /// </summary>
        public static DialogueEditorPrefs Instance
        {
            get
            {
                if (_instance != null) return _instance;
                _instance = new DialogueEditorPrefs();
                try
                {
                    if (File.Exists(PATH)) JsonUtility.FromJsonOverwrite(File.ReadAllText(PATH), _instance);
                    foreach (var state in _instance._docs) state.Doc = Path.GetFileNameWithoutExtension(state.Doc);
                    _instance._lastDoc = Path.GetFileNameWithoutExtension(_instance._lastDoc);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[대사 편집기] 개인 설정을 읽지 못해 새로 시작한다: {e.Message}");
                }
                return _instance;
            }
        }

        /// <summary>
        /// 설정을 파일에 쓴다.
        /// 입력값은 없으며, UserSettings/DialogueEditor.json을 바꾼다.
        /// </summary>
        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PATH));
                File.WriteAllText(PATH, JsonUtility.ToJson(this, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[대사 편집기] 개인 설정을 저장하지 못했다: {e.Message}");
            }
        }

        /// <summary>
        /// 문서의 화면 상태를 찾는다. 없으면 만든다.
        /// doc(문서 경로)을 사용하며, 화면 상태를 반환한다.
        /// </summary>
        public DocState DocOf(string doc)
        {
            DocState s = _docs.Find(d => d.Doc == doc);
            if (s != null) return s;
            s = new DocState { Doc = doc };
            _docs.Add(s);
            return s;
        }

        /// <summary>
        /// 문서 안 노드의 상태를 찾는다. create가 true면 없을 때 만든다.
        /// doc, key, create를 사용하며, 노드 상태 또는 null을 반환한다.
        /// </summary>
        public NodeState NodeOf(DocState doc, string key, bool create)
        {
            NodeState n = doc.Nodes.Find(x => x.Key == key);
            if (n != null || !create) return n;
            n = new NodeState { Key = key };
            doc.Nodes.Add(n);
            return n;
        }

        /// <summary>
        /// 노드 키가 바뀌었을 때(장면 ID 변경) 위치와 접기 상태를 새 키로 옮긴다.
        /// doc, oldKey, newKey를 사용하며, 노드 상태의 키를 바꾸고 저장한다.
        /// </summary>
        public void RenameNode(DocState doc, string oldKey, string newKey)
        {
            NodeState n = NodeOf(doc, oldKey, false);
            if (n == null) return;
            doc.Nodes.RemoveAll(x => x.Key == newKey);
            n.Key = newKey;
            Save();
        }

        /// <summary>
        /// 화면 글 목록의 묶음이 접혀 있는지 본다.
        /// group(묶음 이름)을 사용하며, 접혀 있으면 true를 반환한다.
        /// </summary>
        public bool IsGroupClosed(string group) => _closedGroups.Contains(group);

        /// <summary>
        /// 화면 글 목록의 묶음을 접거나 편다.
        /// group과 closed를 사용하며, 상태가 달라지면 바꾸고 저장한다.
        /// </summary>
        public void SetGroupClosed(string group, bool closed)
        {
            if (closed == IsGroupClosed(group)) return;
            if (closed) _closedGroups.Add(group);
            else _closedGroups.Remove(group);
            Save();
        }

        /// <summary>
        /// 시나리오 사본과 짝인 Obsidian 노트 경로를 꺼낸다.
        /// name(시나리오 이름)을 사용하며, 경로 또는 (연결 전이면) 빈 문자열을 반환한다.
        /// </summary>
        public string NotePathOf(string name)
        {
            ScenarioLink link = _scenarios.Find(x => x.Name == name);
            return link != null ? link.NotePath : "";
        }

        /// <summary>
        /// 시나리오 사본과 짝인 Obsidian 노트 경로를 기록한다.
        /// name과 path를 사용하며, 기록을 바꾸고 저장한다.
        /// </summary>
        public void SetNotePath(string name, string path)
        {
            ScenarioLink link = _scenarios.Find(x => x.Name == name);
            if (link == null) _scenarios.Add(link = new ScenarioLink { Name = name });
            link.NotePath = path ?? "";
            Save();
        }
    }
}
