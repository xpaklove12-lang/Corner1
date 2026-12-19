using System.Collections.Generic;

namespace EyeMaze
{
    /// <summary>
    /// 대사 문서 모델을 고치는 동작 모음. 노드 화면과 속성 칸이 같이 쓴다.
    /// 장면을 옮기거나 지우면 그 아래 선택지와 반응이 함께 움직이고, ID를 바꾸면 같은 문서의 이동 대상도 함께 바뀐다.
    /// </summary>
    public static class DialogueSourceEdits
    {
        public const string MAZE_GOTO = "@maze";
        public const string NEXT_SCENE_GOTO = "@next";
        public const string END_GOTO = EndingScript.EndGoto;

        /// <summary>line 줄에 쓸 수 있는 문구 ID. 게임의 결말 파서가 받는 값과 같다.</summary>
        public static readonly string[] LINE_IDS = { "@wake", "@call", "@greet", "@idle", "@intro", "@gaze", "@abyss", "@alone", "@panic" };

        /// <summary>
        /// 2단계 항목을 새로 넣는다. after가 있으면 그 항목 묶음 바로 뒤에, 없으면 장면은 마지막 장면 뒤에, 나머지는 문서 끝에 넣는다.
        /// doc, section, after(기준 항목 위치, 없으면 -1)를 사용하며, 새 항목 위치를 반환한다.
        /// </summary>
        public static int AddTop(DialogueSourceDocument doc, string section, int after)
        {
            if (section == DialogueSourceDocument.SECTION_LINE) return AddWakeBranch(doc, after);
            var entry = new DialogueSourceEntry { Section = section };
            switch (section)
            {
                case DialogueSourceDocument.SECTION_SCENE: entry.Id = UniqueId(doc, section, "scene"); entry.Texts.Add("상황 글"); break;
                case DialogueSourceDocument.SECTION_ENDING: entry.Id = UniqueId(doc, section, "ending"); entry.Texts.Add("결말 대사"); break;
                case DialogueSourceDocument.SECTION_TALK: entry.Id = UniqueId(doc, section, "talk"); entry.Texts.Add("새 대사"); break;
                case DialogueSourceDocument.SECTION_WAKE_CHOICE: entry.Id = EndingScript.UnlinkedWake; entry.Texts.Add("새 장소"); break;
                case DialogueSourceDocument.SECTION_FUSION: entry.Id = UniqueId(doc, section, "fusion"); entry.Set("question", "의문 문장"); entry.Set("conclusion", "결론 문장"); break;
                case DialogueSourceDocument.SECTION_FLAG: entry.Id = UniqueId(doc, section, "flag"); entry.Set("title", "새 파편"); entry.Texts.Add("설명 글"); break;
                case DialogueSourceDocument.SECTION_UI: entry.Id = UniqueId(doc, section, "ui.key"); entry.Texts.Add("새 문구"); break;
                default: entry.Id = "@greet"; entry.Texts.Add("새 대사"); break;
            }

            int at = doc.Entries.Count;
            int owner = after >= 0 ? doc.OwnerOf(after) : -1;
            if (owner >= 0) at = doc.BlockEnd(owner);
            else if (section == DialogueSourceDocument.SECTION_SCENE)
            {
                for (int i = doc.Entries.Count - 1; i >= 0; i--)
                    if (doc.Entries[i].Section == DialogueSourceDocument.SECTION_SCENE) { at = doc.BlockEnd(i); break; }
            }
            doc.Entries.Insert(at, entry);
            if (section == DialogueSourceDocument.SECTION_SCENE) AddChoice(doc, at);
            return at;
        }

        /// <summary>
        /// 연결되지 않은 독립 독백 대사창(line @wake.branch_N)을 새로 넣는다.
        /// 기존 독백과 wake_choice 사이에 끼어들지 않도록 wake_choice 묶음 뒤에 삽입한다.
        /// doc과 after(기준 항목 위치, 없으면 -1)를 사용하며, 새 항목 위치를 반환한다.
        /// </summary>
        public static int AddWakeBranch(DialogueSourceDocument doc, int after)
        {
            var entry = new DialogueSourceEntry
            {
                Section = DialogueSourceDocument.SECTION_LINE,
                Id = UniqueId(doc, DialogueSourceDocument.SECTION_LINE, EndingScript.Wake + ".branch"),
            };
            entry.Texts.Add("새 대사");

            int at = doc.Entries.Count;
            int owner = after >= 0 ? doc.OwnerOf(after) : -1;
            if (owner >= 0)
            {
                at = doc.BlockEnd(owner);
                while (at < doc.Entries.Count && doc.Entries[at].Section == DialogueSourceDocument.SECTION_WAKE_CHOICE)
                    at = doc.BlockEnd(at);
            }
            else
            {
                for (int i = doc.Entries.Count - 1; i >= 0; i--)
                {
                    DialogueSourceEntry e = doc.Entries[i];
                    bool wake = (e.Section == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeId(e.Id))
                        || e.Section == DialogueSourceDocument.SECTION_WAKE_CHOICE;
                    if (wake) { at = doc.BlockEnd(i); break; }
                }
            }
            doc.Entries.Insert(at, entry);
            return at;
        }

        /// <summary>
        /// 장면 끝에 선택지를 더한다.
        /// doc과 scene(장면 위치)을 사용하며, 새 선택지 위치를 반환한다.
        /// </summary>
        public static int AddChoice(DialogueSourceDocument doc, int scene)
        {
            int at = doc.BlockEnd(scene);
            var entry = new DialogueSourceEntry { Section = DialogueSourceDocument.SECTION_CHOICE };
            entry.Texts.Add("새 선택지");
            doc.Entries.Insert(at, entry);
            return at;
        }

        /// <summary>
        /// 선택지의 반응 줄을 더한다. after가 반응이면 그 뒤에, 아니면 마지막 반응 뒤에 넣는다.
        /// doc, choice(선택지 위치), after(반응 위치, 없으면 -1)를 사용하며, 새 반응 위치를 반환한다.
        /// </summary>
        public static int AddReply(DialogueSourceDocument doc, int choice, int after)
        {
            int at = after > choice && after < doc.ChoiceEnd(choice) ? after + 1 : doc.ChoiceEnd(choice);
            var entry = new DialogueSourceEntry { Section = DialogueSourceDocument.SECTION_REPLY };
            entry.Texts.Add("새 반응");
            doc.Entries.Insert(at, entry);
            return at;
        }

        /// <summary>
        /// 항목을 지운다. 2단계 항목은 그 묶음 전체를, 선택지는 그 반응까지 지운다.
        /// doc과 index를 사용하며, 문서에서 항목을 뺀다.
        /// </summary>
        public static void Remove(DialogueSourceDocument doc, int index)
        {
            DialogueSourceEntry e = doc.Entries[index];
            int end = DialogueSourceDocument.IsTopSection(e.Section) ? doc.BlockEnd(index)
                : e.Section == DialogueSourceDocument.SECTION_CHOICE ? doc.ChoiceEnd(index) : index + 1;
            doc.Entries.RemoveRange(index, end - index);
        }

        /// <summary>
        /// 장면, 결말, 또는 오프닝 독백 줄을 가리키는 항목을 찾는다. 지우는 항목 안의 선택지는 빼고 본다.
        /// doc과 index(장면, 결말, 또는 오프닝 line 위치)를 사용하며, 가리키는 항목 위치 목록을 반환한다.
        /// </summary>
        public static List<int> ReferencesTo(DialogueSourceDocument doc, int index)
        {
            var list = new List<int>();
            DialogueSourceEntry target = doc.Entries[index];
            if (target.Section == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeId(target.Id))
            {
                for (int i = 0; i < doc.Entries.Count; i++)
                    if (i != index && doc.Entries[i].Section == DialogueSourceDocument.SECTION_LINE && doc.Entries[i].Id == target.Id) return list;
                for (int i = 0; i < doc.Entries.Count; i++)
                {
                    if (i == index) continue;
                    DialogueSourceEntry e = doc.Entries[i];
                    bool wakeRef = e.Section == DialogueSourceDocument.SECTION_WAKE_CHOICE
                        || (e.Section == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeId(e.Id));
                    if (wakeRef && e.Get("goto") == target.Id) list.Add(i);
                }
                return list;
            }
            string key = KeyOfTarget(target.Section);
            if (key == null) return list;
            // 같은 ID의 결말 제목이 더 남아 있으면 이 제목을 지워도 연결은 남는다.
            if (target.Section == DialogueSourceDocument.SECTION_ENDING)
                for (int i = 0; i < doc.Entries.Count; i++)
                    if (i != index && doc.Entries[i].Section == target.Section && doc.Entries[i].Id == target.Id) return list;
            int end = doc.BlockEnd(index);
            for (int i = 0; i < doc.Entries.Count; i++)
            {
                if (i >= index && i < end) continue;
                DialogueSourceEntry e = doc.Entries[i];
                if (e.Section == DialogueSourceDocument.SECTION_CHOICE && e.Get(key) == target.Id) list.Add(i);
            }
            return list;
        }

        /// <summary>
        /// 항목들이 가리키는 장면, 결말, 또는 오프닝 독백 연결을 비운다.
        /// doc, entries, section(가리키는 종류)을 사용하며, 각 항목의 goto 또는 ending을 지운다.
        /// </summary>
        public static void ClearReferences(DialogueSourceDocument doc, List<int> entries, string section)
        {
            string key = KeyOfTarget(section);
            if (key == null) return;
            foreach (int i in entries) doc.Entries[i].Set(key, "");
        }

        /// <summary>
        /// 2단계 항목 묶음을 앞이나 뒤 묶음과 자리를 바꾼다.
        /// doc, index, direction(-1 위, 1 아래)을 사용하며, 옮긴 뒤의 위치(못 옮기면 index)를 반환한다.
        /// </summary>
        public static int MoveTop(DialogueSourceDocument doc, int index, int direction)
        {
            int end = doc.BlockEnd(index);
            if (direction < 0)
            {
                int previous = index > 0 ? doc.OwnerOf(index - 1) : -1;
                if (previous < 0) return index;
                return SwapRanges(doc, previous, index, end);
            }
            if (end >= doc.Entries.Count) return index;
            int nextEnd = doc.BlockEnd(end);
            SwapRanges(doc, index, end, nextEnd);
            return index + (nextEnd - end);
        }

        /// <summary>
        /// 선택지를 같은 장면의 앞이나 뒤 선택지와 자리를 바꾼다. 반응도 함께 옮긴다.
        /// doc, index, direction을 사용하며, 옮긴 뒤의 위치(못 옮기면 index)를 반환한다.
        /// </summary>
        public static int MoveChoice(DialogueSourceDocument doc, int index, int direction)
        {
            List<int> choices = doc.ChoicesOf(doc.OwnerOf(index));
            int k = choices.IndexOf(index);
            if (direction < 0)
            {
                if (k <= 0) return index;
                return SwapRanges(doc, choices[k - 1], index, doc.ChoiceEnd(index));
            }
            if (k < 0 || k >= choices.Count - 1) return index;
            int next = choices[k + 1], nextEnd = doc.ChoiceEnd(next);
            SwapRanges(doc, index, next, nextEnd);
            return index + (nextEnd - next);
        }

        /// <summary>
        /// 목록의 항목 하나를 다른 자리로 옮긴다. 그 사이의 항목은 한 칸씩 밀린다.
        /// list, from(지금 자리), to(옮긴 뒤의 자리)를 사용하며, list의 순서를 바꾼다.
        /// </summary>
        public static void MoveItem<T>(List<T> list, int from, int to)
        {
            T item = list[from];
            list.RemoveAt(from);
            list.Insert(to, item);
        }

        /// <summary>
        /// 반응 줄을 같은 선택지 안에서 한 칸 옮긴다.
        /// doc, index, direction을 사용하며, 옮긴 뒤의 위치(못 옮기면 index)를 반환한다.
        /// </summary>
        public static int MoveReply(DialogueSourceDocument doc, int index, int direction)
        {
            int other = index + direction;
            if (other < 0 || other >= doc.Entries.Count || doc.Entries[other].Section != DialogueSourceDocument.SECTION_REPLY) return index;
            (doc.Entries[index], doc.Entries[other]) = (doc.Entries[other], doc.Entries[index]);
            return other;
        }

        /// <summary>
        /// 2단계 항목의 ID를 바꾼다. 장면이면 같은 문서의 goto를, 결말이면 같은 ID의 결말 제목과 ending을 함께 바꾼다.
        /// doc, index, newId를 사용하며, 바꿨으면 null을, 못 바꾸면 이유를 반환한다.
        /// </summary>
        public static string Rename(DialogueSourceDocument doc, int index, string newId)
        {
            DialogueSourceEntry entry = doc.Entries[index];
            newId = (newId ?? "").Trim();
            string oldId = entry.Id;
            if (newId == oldId) return null;
            if (newId.Length == 0) return "ID가 비어 있다.";
            if (newId.IndexOf(' ') >= 0 || newId.IndexOf('\t') >= 0) return "ID에 띄어쓰기를 쓸 수 없다.";
            if (entry.Section == DialogueSourceDocument.SECTION_SCENE)
            {
                if (newId.StartsWith("@")) return "장면 ID는 @로 시작할 수 없다. @maze와 @next는 이동 명령이다.";
                if (doc.FindScene(newId) >= 0) return $"'{newId}' 장면이 이미 있다.";
            }
            if (entry.Section == DialogueSourceDocument.SECTION_ENDING && newId.StartsWith("@")) return "결말 ID는 @로 시작할 수 없다.";
            if (entry.Section == DialogueSourceDocument.SECTION_FUSION && newId.StartsWith("@")) return "조합 ID는 @로 시작할 수 없다.";
            if (entry.Section == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeBranchId(newId) && doc.FindTop(DialogueSourceDocument.SECTION_LINE, newId) >= 0)
                return $"'{newId}' 오프닝 분기 대사가 이미 있다.";

            bool sharedWake = entry.Section == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeId(oldId)
                && doc.Entries.FindAll(x => x.Section == DialogueSourceDocument.SECTION_LINE && x.Id == oldId).Count > 1;
            string key = KeyOfTarget(entry.Section);
            if (entry.Section == DialogueSourceDocument.SECTION_ENDING)
            {
                foreach (DialogueSourceEntry e in doc.Entries)
                    if (e.Section == entry.Section && e.Id == oldId) e.Id = newId;
            }
            else entry.Id = newId;
            if (key == null) return null;
            if (entry.Section == DialogueSourceDocument.SECTION_LINE)
            {
                if (sharedWake || !DialogueSourceDocument.IsWakeId(oldId)) return null;
                foreach (DialogueSourceEntry e in doc.Entries)
                {
                    bool wakeRef = e.Section == DialogueSourceDocument.SECTION_WAKE_CHOICE
                        || (e.Section == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeId(e.Id));
                    if (wakeRef && e.Get("goto") == oldId) e.Set("goto", newId);
                }
                return null;
            }
            foreach (DialogueSourceEntry e in doc.Entries)
                if (e.Section == DialogueSourceDocument.SECTION_CHOICE && e.Get(key) == oldId) e.Set(key, newId);
            return null;
        }

        /// <summary>
        /// 오프닝 장소 선택의 특정 선택지에 이동 대상(goto)을 연결하거나 끊는다.
        /// 여러 선택지가 한 항목에 묶여 있으면 해당 선택지를 독립 항목으로 분리해 개별 설정을 저장한다.
        /// targetEntry가 -1이면 END_GOTO(@end)로 연결을 명시적으로 끊는다.
        /// doc, entry(wake_choice 위치), optionIndex(선택지 문단 번호), targetEntry(대상 line 또는 scene 위치, 끊으면 -1)를 사용하며, 연결된 wake_choice 위치를 반환한다.
        /// </summary>
        public static int LinkWakeChoice(DialogueSourceDocument doc, int entry, int optionIndex, int targetEntry)
        {
            string targetId = END_GOTO;
            if (targetEntry >= 0)
            {
                DialogueSourceEntry target = doc.Entries[targetEntry];
                targetId = target.Section == DialogueSourceDocument.SECTION_LINE ? EnsureUniqueWakeId(doc, targetEntry) : target.Id;
            }
            int isolated = IsolateWakeChoice(doc, entry, optionIndex);
            doc.Entries[isolated].Set("goto", targetId);
            return isolated;
        }

        /// <summary>
        /// 오프닝 독백 줄(line @wake 또는 @wake.이름)의 이동 대상(goto)을 연결하거나 끊는다.
        /// targetEntry가 -1이면 메인 구간은 END_GOTO(@end)로, 독립 분기 구간은 빈 값으로 끊는다.
        /// doc, entry(출발 line 위치), targetEntry(대상 line 또는 scene 위치, 끊으면 -1)를 사용하며, 출발 항목의 goto 설정을 바꾼다.
        /// </summary>
        public static void LinkLine(DialogueSourceDocument doc, int entry, int targetEntry)
        {
            DialogueSourceEntry from = doc.Entries[entry];
            if (targetEntry < 0)
            {
                from.Set("goto", DialogueSourceDocument.IsWakeMainId(from.Id) ? END_GOTO : "");
                return;
            }
            if (targetEntry == entry) return;
            DialogueSourceEntry target = doc.Entries[targetEntry];
            string targetId = target.Section == DialogueSourceDocument.SECTION_LINE ? EnsureUniqueWakeId(doc, targetEntry) : target.Id;
            from.Set("goto", targetId);
        }

        /// <summary>
        /// 오프닝 독백 줄(line)에 장소 선택(wake_choice)을 연결한다.
        /// 해당 선택지를 분리한 뒤 출발 line 바로 뒤(기존 wake_choice 묶음 끝)로 옮기고 ID를 맞춘다.
        /// doc, lineEntry, wakeChoiceEntry, optionIndex를 사용하며, 옮긴 wake_choice의 새 위치를 반환한다.
        /// </summary>
        public static int AttachWakeChoice(DialogueSourceDocument doc, int lineEntry, int wakeChoiceEntry, int optionIndex)
        {
            if (lineEntry < 0 || wakeChoiceEntry < 0) return wakeChoiceEntry;
            DialogueSourceEntry line = doc.Entries[lineEntry];
            int isolated = IsolateWakeChoice(doc, wakeChoiceEntry, optionIndex);
            // 분리하면서 앞쪽 항목이 늘었을 수 있으므로 line 위치를 다시 찾는다.
            int currentLine = doc.Entries.IndexOf(line);
            DialogueSourceEntry choice = doc.Entries[isolated];
            choice.Id = line.Id;
            doc.Entries.RemoveAt(isolated);
            currentLine = doc.Entries.IndexOf(line);
            int insertAt = doc.BlockEnd(currentLine);
            while (insertAt < doc.Entries.Count && doc.Entries[insertAt].Section == DialogueSourceDocument.SECTION_WAKE_CHOICE && doc.Entries[insertAt].Id == line.Id)
                insertAt = doc.BlockEnd(insertAt);
            doc.Entries.Insert(insertAt, choice);
            return insertAt;
        }

        /// <summary>
        /// 오프닝 장소 선택(wake_choice)과 앞 독백 줄의 연결을 끊는다.
        /// 해당 선택지를 분리해 미연결 ID(@wake.unlinked)로 바꾼다.
        /// doc, wakeChoiceEntry, optionIndex를 사용하며, 분리된 항목의 위치를 반환한다.
        /// </summary>
        public static int DetachWakeChoice(DialogueSourceDocument doc, int wakeChoiceEntry, int optionIndex)
        {
            int isolated = IsolateWakeChoice(doc, wakeChoiceEntry, optionIndex);
            doc.Entries[isolated].Id = EndingScript.UnlinkedWake;
            return isolated;
        }

        /// <summary>
        /// 여러 줄 대사(line)의 특정 줄에 효과음(sound)을 지정하거나 비운다.
        /// 여러 줄이 한 항목에 묶여 있으면 해당 줄만 독립 항목으로 분리해 sound 설정을 붙이며, 원래 항목의 goto는 맨 마지막 조각에 남긴다.
        /// doc, entry, textIndex, cueName(비우면 해제)을 사용하며, sound가 적용된 항목의 위치를 반환한다.
        /// </summary>
        public static int SetLineSound(DialogueSourceDocument doc, int entry, int textIndex, string cueName)
        {
            DialogueSourceEntry e = doc.Entries[entry];
            if (e.Texts.Count <= 1 || textIndex <= 0 || textIndex >= e.Texts.Count)
            {
                e.Set("sound", cueName);
                return entry;
            }

            string existingGoto = e.Get("goto");
            var parts = new List<DialogueSourceEntry>();

            var before = new DialogueSourceEntry { Section = e.Section, Id = e.Id, SourceLine = e.SourceLine };
            foreach (DialogueSourceSetting s in e.Settings)
                if (s.Key != "goto") before.Settings.Add(new DialogueSourceSetting { Key = s.Key, Value = s.Value });
            for (int i = 0; i < textIndex; i++) before.Texts.Add(e.Texts[i]);
            parts.Add(before);

            int targetOffset = parts.Count;
            var current = new DialogueSourceEntry { Section = e.Section, Id = e.Id, SourceLine = e.SourceLine };
            current.Set("sound", cueName);
            current.Texts.Add(e.Texts[textIndex]);
            parts.Add(current);

            if (textIndex + 1 < e.Texts.Count)
            {
                var after = new DialogueSourceEntry { Section = e.Section, Id = e.Id, SourceLine = e.SourceLine };
                for (int i = textIndex + 1; i < e.Texts.Count; i++) after.Texts.Add(e.Texts[i]);
                parts.Add(after);
            }

            if (existingGoto.Length > 0) parts[parts.Count - 1].Set("goto", existingGoto);

            doc.Entries.RemoveAt(entry);
            doc.Entries.InsertRange(entry, parts);
            return entry + targetOffset;
        }

        /// <summary>
        /// 장면의 선택지(와 그 반응 묶음)를 다른 장면 아래로 옮긴다.
        /// doc, choiceEntry, targetSceneEntry를 사용하며, 옮긴 선택지의 새 위치를 반환한다.
        /// </summary>
        public static int MoveChoiceToScene(DialogueSourceDocument doc, int choiceEntry, int targetSceneEntry)
        {
            if (choiceEntry < 0 || targetSceneEntry < 0) return choiceEntry;
            int owner = doc.OwnerOf(choiceEntry);
            if (owner == targetSceneEntry) return choiceEntry;
            DialogueSourceEntry targetScene = doc.Entries[targetSceneEntry];
            int end = doc.ChoiceEnd(choiceEntry);
            List<DialogueSourceEntry> block = doc.Entries.GetRange(choiceEntry, end - choiceEntry);
            doc.Entries.RemoveRange(choiceEntry, end - choiceEntry);
            int sceneIndex = doc.Entries.IndexOf(targetScene);
            int insertAt = doc.BlockEnd(sceneIndex);
            doc.Entries.InsertRange(insertAt, block);
            return insertAt;
        }

        /// <summary>
        /// 오프닝 독백(@wake 계열)과 상담 장면(scene) 블록을 실제 화살표(goto) 흐름 순서로 정렬한다.
        /// 선택지가 가리키는 분기 대사창이 먼저 나오고, 여러 분기가 합류하는 대상은 선행 분기 뒤에 배치되어 Obsidian에서 위에서 아래로 읽을 때 진행 순서와 맞는다.
        /// doc을 사용하며, doc.Entries 순서를 바꾼다.
        /// </summary>
        public static void OrderByFlow(DialogueSourceDocument doc)
        {
            if (doc == null || doc.Entries.Count == 0 || doc.IsFlagDocument || doc.IsUiDocument) return;

            // 1) 문서를 2단계 단위 블록으로 분해한다. 오프닝 line 바로 뒤의 같은 ID wake_choice들은 그 line과 한 단위로 묶는다.
            var units = new List<List<DialogueSourceEntry>>();
            int i = 0;
            while (i < doc.Entries.Count)
            {
                int end = doc.BlockEnd(i);
                DialogueSourceEntry head = doc.Entries[i];
                if (head.Section == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeId(head.Id))
                {
                    while (end < doc.Entries.Count && doc.Entries[end].Section == DialogueSourceDocument.SECTION_WAKE_CHOICE && doc.Entries[end].Id == head.Id)
                        end = doc.BlockEnd(end);
                }
                units.Add(doc.Entries.GetRange(i, end - i));
                i = end;
            }

            // 2) 오프닝 블록들과 상담 장면 블록들의 슬롯 위치를 기억해 각 그룹 내부만 화살표 순서로 재배치한다.
            ReorderGroup(units,
                u => u[0].Section == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeId(u[0].Id),
                u => u[0].Id,
                WakeTargetsOf,
                u => u[0].Id == EndingScript.Wake);

            ReorderGroup(units,
                u => u[0].Section == DialogueSourceDocument.SECTION_SCENE,
                u => u[0].Id,
                SceneTargetsOf,
                u => u[0].Get("trigger").Length == 0);

            doc.Entries.Clear();
            foreach (List<DialogueSourceEntry> u in units) doc.Entries.AddRange(u);
        }

        /// <summary>
        /// 같은 종류의 블록 묶음을 시작 노드 우선 + 화살표(goto) 위상 순서로 정렬해 원래 슬롯들에 채워 넣는다.
        /// units, match(대상 판별), idOf, targetsOf, isRoot를 사용하며, units를 제자리에서 바꾼다.
        /// </summary>
        private static void ReorderGroup(
            List<List<DialogueSourceEntry>> units,
            System.Func<List<DialogueSourceEntry>, bool> match,
            System.Func<List<DialogueSourceEntry>, string> idOf,
            System.Func<List<DialogueSourceEntry>, List<string>> targetsOf,
            System.Func<List<DialogueSourceEntry>, bool> isRoot)
        {
            var slots = new List<int>();
            var group = new List<List<DialogueSourceEntry>>();
            for (int k = 0; k < units.Count; k++)
            {
                if (!match(units[k])) continue;
                slots.Add(k);
                group.Add(units[k]);
            }
            if (group.Count <= 1) return;

            int n = group.Count;
            var byId = new Dictionary<string, int>();
            for (int k = 0; k < n; k++)
            {
                string id = idOf(group[k]);
                if (id.Length > 0 && !byId.ContainsKey(id)) byId[id] = k;
            }

            var outgoing = new List<int>[n];
            var indegree = new int[n];
            for (int k = 0; k < n; k++) outgoing[k] = new List<int>();
            for (int k = 0; k < n; k++)
            {
                foreach (string targetId in targetsOf(group[k]))
                {
                    if (!byId.TryGetValue(targetId, out int to) || to == k || outgoing[k].Contains(to)) continue;
                    outgoing[k].Add(to);
                    indegree[to]++;
                }
            }

            int root = -1;
            for (int k = 0; k < n; k++)
                if (isRoot(group[k])) { root = k; break; }

            var placed = new bool[n];
            var result = new List<List<DialogueSourceEntry>>(n);
            var ready = new List<int>();

            void AddReady(int idx)
            {
                if (!placed[idx] && !ready.Contains(idx)) ready.Add(idx);
            }

            // 시작 노드가 있으면 가장 먼저 배치한다(Root가 뒤로 밀려 시작 장면이 바뀌지 않게 한다).
            if (root >= 0) AddReady(root);
            for (int k = 0; k < n; k++)
                if (indegree[k] == 0) AddReady(k);

            while (result.Count < n)
            {
                int pick = -1;
                if (ready.Count > 0)
                {
                    pick = ready[0];
                    ready.RemoveAt(0);
                }
                else
                {
                    for (int k = 0; k < n; k++)
                        if (!placed[k]) { pick = k; break; }
                }
                if (pick < 0) break;
                placed[pick] = true;
                result.Add(group[pick]);

                // 방금 배치한 노드의 화살표 대상을 선택지 순서대로 우선 준비 목록 앞쪽에 넣는다.
                int insertAt = 0;
                foreach (int to in outgoing[pick])
                {
                    indegree[to]--;
                    if (!placed[to] && indegree[to] <= 0 && !ready.Contains(to))
                    {
                        ready.Insert(insertAt++, to);
                    }
                }
            }

            for (int k = 0; k < n; k++) units[slots[k]] = result[k];
        }

        /// <summary>
        /// 오프닝 블록(line + 소속 wake_choice)에서 나가는 goto 대상 ID들을 선택지 순서대로 모은다.
        /// unit을 사용하며, 대상 ID 목록을 반환한다.
        /// </summary>
        private static List<string> WakeTargetsOf(List<DialogueSourceEntry> unit)
        {
            var targets = new List<string>();
            for (int k = 1; k < unit.Count; k++)
            {
                string go = unit[k].Get("goto");
                if (go.Length > 0 && go != END_GOTO) targets.Add(go);
            }
            string selfGo = unit[0].Get("goto");
            if (selfGo.Length > 0 && selfGo != END_GOTO) targets.Add(selfGo);
            return targets;
        }

        /// <summary>
        /// 상담 장면 블록(scene + 소속 choice)에서 나가는 goto 장면 ID들을 선택지 순서대로 모은다.
        /// unit을 사용하며, 대상 장면 ID 목록을 반환한다.
        /// </summary>
        private static List<string> SceneTargetsOf(List<DialogueSourceEntry> unit)
        {
            var targets = new List<string>();
            for (int k = 1; k < unit.Count; k++)
            {
                if (unit[k].Section != DialogueSourceDocument.SECTION_CHOICE) continue;
                string go = unit[k].Get("goto");
                if (go.Length > 0 && !go.StartsWith("@")) targets.Add(go);
            }
            return targets;
        }

        /// <summary>
        /// 연결 대상인 오프닝 line 항목이 같은 ID를 여럿 공유하면 고유한 @wake.part_N ID를 부여한다.
        /// doc과 targetEntry를 사용하며, 확정된 대상 ID를 반환한다.
        /// </summary>
        public static string EnsureUniqueWakeId(DialogueSourceDocument doc, int targetEntry)
        {
            DialogueSourceEntry target = doc.Entries[targetEntry];
            int sameCount = 0;
            foreach (DialogueSourceEntry e in doc.Entries)
                if (e.Section == DialogueSourceDocument.SECTION_LINE && e.Id == target.Id) sameCount++;
            if (sameCount <= 1) return target.Id;
            target.Id = UniqueId(doc, DialogueSourceDocument.SECTION_LINE, EndingScript.Wake + ".part");
            return target.Id;
        }

        /// <summary>
        /// 한 wake_choice 항목에 선택지가 여러 개 묶여 있을 때 지정한 선택지만 별도 항목으로 분리한다.
        /// doc, entry, optionIndex를 사용하며, 분리된 항목의 위치를 반환한다.
        /// </summary>
        private static int IsolateWakeChoice(DialogueSourceDocument doc, int entry, int optionIndex)
        {
            DialogueSourceEntry e = doc.Entries[entry];
            if (e.Texts.Count <= 1 || optionIndex < 0 || optionIndex >= e.Texts.Count) return entry;

            var parts = new List<DialogueSourceEntry>();
            if (optionIndex > 0)
            {
                var before = new DialogueSourceEntry { Section = e.Section, Id = e.Id, SourceLine = e.SourceLine };
                foreach (DialogueSourceSetting s in e.Settings) before.Settings.Add(new DialogueSourceSetting { Key = s.Key, Value = s.Value });
                for (int i = 0; i < optionIndex; i++) before.Texts.Add(e.Texts[i]);
                parts.Add(before);
            }

            int isolatedOffset = parts.Count;
            var current = new DialogueSourceEntry { Section = e.Section, Id = e.Id, SourceLine = e.SourceLine };
            if (optionIndex == 0)
                foreach (DialogueSourceSetting s in e.Settings) current.Settings.Add(new DialogueSourceSetting { Key = s.Key, Value = s.Value });
            current.Texts.Add(e.Texts[optionIndex]);
            parts.Add(current);

            if (optionIndex + 1 < e.Texts.Count)
            {
                var after = new DialogueSourceEntry { Section = e.Section, Id = e.Id, SourceLine = e.SourceLine };
                for (int i = optionIndex + 1; i < e.Texts.Count; i++) after.Texts.Add(e.Texts[i]);
                parts.Add(after);
            }

            doc.Entries.RemoveAt(entry);
            doc.Entries.InsertRange(entry, parts);
            return entry + isolatedOffset;
        }

        /// <summary>
        /// 선택지의 이동 대상을 바꾼다. 장면과 @maze·@next는 goto, 결말은 ending이다.
        /// 결과 분기 조건(ending_need)이 없으면 goto와 ending은 함께 쓸 수 없으므로 다른 쪽을 비운다.
        /// doc, choice, section(대상 종류: scene, ending, 또는 빈 값이면 이동 명령), target을 사용하며, 선택지 설정을 바꾼다.
        /// </summary>
        public static void Link(DialogueSourceDocument doc, int choice, string section, string target)
        {
            DialogueSourceEntry c = doc.Entries[choice];
            bool both = c.Get("ending_need").Length > 0;
            if (section == DialogueSourceDocument.SECTION_ENDING)
            {
                c.Set("ending", target);
                if (!both) c.Set("goto", "");
                return;
            }
            c.Set("goto", target);
            if (!both) c.Set("ending", "");
        }

        /// <summary>
        /// 종류에서 아직 쓰지 않은 ID를 만든다.
        /// doc, section, prefix를 사용하며, prefix_번호 형식의 ID를 반환한다.
        /// </summary>
        public static string UniqueId(DialogueSourceDocument doc, string section, string prefix)
        {
            for (int n = 1; ; n++)
            {
                string id = prefix + "_" + n;
                if (doc.FindTop(section, id) < 0) return id;
            }
        }

        /// <summary>
        /// 종류를 가리키는 설정 이름을 구한다.
        /// section을 사용하며, 장면이나 오프닝 줄이면 goto, 결말이면 ending, 그 밖에는 null을 반환한다.
        /// </summary>
        private static string KeyOfTarget(string section) =>
            section == DialogueSourceDocument.SECTION_SCENE || section == DialogueSourceDocument.SECTION_LINE ? "goto"
                : section == DialogueSourceDocument.SECTION_ENDING ? "ending" : null;

        /// <summary>
        /// 붙어 있는 두 범위 [a, b)와 [b, c)의 자리를 바꾼다.
        /// doc, a, b, c를 사용하며, 앞으로 옮긴 두 번째 범위의 새 시작 위치(a)를 반환한다.
        /// </summary>
        private static int SwapRanges(DialogueSourceDocument doc, int a, int b, int c)
        {
            List<DialogueSourceEntry> second = doc.Entries.GetRange(b, c - b);
            doc.Entries.RemoveRange(b, c - b);
            doc.Entries.InsertRange(a, second);
            return a;
        }
    }
}
