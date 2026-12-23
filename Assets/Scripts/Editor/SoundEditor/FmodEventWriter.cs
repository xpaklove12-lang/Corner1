using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// FMOD Studio 2.04 프로젝트의 메타데이터 XML(오디오 파일, 이벤트, 소리 폴더)을 직접 쓴다.
    /// FMOD 2.04는 이벤트를 뱅크에 넣을 때 창과 명령줄 모두 죽으므로 이벤트 XML에 뱅크 관계를 직접 넣는다.
    /// 음악은 Music 뱅크, 나머지는 SFX 뱅크에 넣고, 갈래와 같은 이름의 이벤트 폴더와 버스로 보낸다.
    /// </summary>
    public static class FmodEventWriter
    {
        private const string MASTER_ASSET_FOLDER = "{eede489c-ed4d-4348-a8e0-b7511639aefd}";
        private const string BANK_SFX = "{02b34a82-490b-4d30-a688-6868096de230}";
        private const string BANK_MUSIC = "{f1d76451-4fd4-4502-a8a6-c8922424b3f4}";
        private const string XML_HEAD = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<objects serializationModel=\"Studio.02.04.00\">\n";
        private const string XML_TAIL = "</objects>\n";

        private static readonly Dictionary<string, string> _eventFolders = new Dictionary<string, string>
        {
            { "AMB", "{a2267156-d0ed-47ec-959e-dcb32b6b6fd3}" },
            { "BGM", "{d4f3d8c5-32fe-4268-99cc-f5e1974228c2}" },
            { "SFX", "{0949939f-1515-4a15-8e5c-01da0014e83d}" },
            { "UI", "{4a8bd84a-814d-41d0-9724-10dbfc3d67fa}" },
        };
        private static readonly Dictionary<string, string> _buses = new Dictionary<string, string>
        {
            { "AMB", "{03154fae-1ab8-4b55-8a4c-5dea9865d170}" },
            { "BGM", "{499e2ce5-ca98-40a9-83a0-62f64d4cda2e}" },
            { "SFX", "{f143cc51-52d5-4140-9e26-5cfef4aa263d}" },
            { "UI", "{3ff1c7dc-eea4-4432-b5b7-03fa195ca701}" },
        };
        private static readonly Regex _eventHead = new Regex(
            "<object class=\"Event\" id=\"(\\{[^}]+\\})\">\\s*<property name=\"name\">\\s*<value>([^<]*)</value>");
        private static readonly Regex _folderRelation = new Regex(
            "<relationship name=\"folder\">\\s*<destination>(\\{[^}]+\\})</destination>");
        private static readonly Regex _assetPath = new Regex(
            "<property name=\"assetPath\">\\s*<value>([^<]*)</value>");
        private static readonly string[] _keptClasses = { "MixerBusFader", "EventAutomatableProperties", "MixerBusPanner" };

        public static string ProjectDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../FMOD/Epic3Audio"));
        public static string MetadataDir => Path.Combine(ProjectDir, "Metadata");

        /// <summary>
        /// wav 파일의 머리글을 읽어 채널 수, 샘플레이트, 길이(초, 소수 6자리)를 돌려준다.
        /// path를 사용하며, 읽지 못하면 이유를 담은 글을, 읽었으면 null을 반환한다.
        /// </summary>
        public static string ReadWav(string path, out int channels, out int sampleRate, out double seconds)
        {
            channels = 0;
            sampleRate = 0;
            seconds = 0;
            try
            {
                using (var reader = new BinaryReader(File.OpenRead(path)))
                {
                    Stream stream = reader.BaseStream;
                    if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "RIFF") return "RIFF wav가 아닙니다.";
                    reader.ReadInt32();
                    if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "WAVE") return "WAVE 머리글이 없습니다.";

                    int byteRate = 0;
                    long dataSize = -1;
                    while (stream.Position + 8 <= stream.Length)
                    {
                        string id = Encoding.ASCII.GetString(reader.ReadBytes(4));
                        uint size = reader.ReadUInt32();
                        long next = stream.Position + size + (size & 1);
                        if (id == "fmt ")
                        {
                            reader.ReadInt16();
                            channels = reader.ReadInt16();
                            sampleRate = reader.ReadInt32();
                            byteRate = reader.ReadInt32();
                        }
                        else if (id == "data")
                        {
                            // 머리글의 길이가 실제 파일보다 길게 적힌 경우가 있어 남은 바이트로 자른다.
                            dataSize = Math.Min(size, stream.Length - stream.Position);
                            break;
                        }
                        stream.Position = next;
                    }

                    if (channels <= 0 || sampleRate <= 0 || byteRate <= 0 || dataSize < 0) return "wav 머리글을 읽지 못했습니다.";
                    seconds = Math.Round((double)dataSize / byteRate, 6);
                    return seconds > 0 ? null : "소리 길이가 0입니다.";
                }
            }
            catch (Exception exception)
            {
                return "wav를 열지 못했습니다: " + exception.Message;
            }
        }

        /// <summary>
        /// 프로젝트에 있는 이벤트를 모두 읽어 "갈래/이름"별 이벤트 GUID 표를 돌려준다.
        /// 갈래는 이벤트가 든 폴더(AMB, BGM, SFX, UI)로 정하고, 그 밖의 폴더에 든 이벤트는 넣지 않는다.
        /// 파일 이름이 대소문자를 가리지 않으므로 표도 대소문자를 가리지 않고 찾는다.
        /// </summary>
        public static Dictionary<string, string> FindEvents()
        {
            var groupByFolder = new Dictionary<string, string>();
            foreach (KeyValuePair<string, string> pair in _eventFolders) groupByFolder[pair.Value] = pair.Key;

            var events = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string dir = Path.Combine(MetadataDir, "Event");
            if (!Directory.Exists(dir)) return events;

            foreach (string file in Directory.GetFiles(dir, "*.xml"))
            {
                string text = File.ReadAllText(file, Encoding.UTF8);
                Match head = _eventHead.Match(text);
                Match folder = _folderRelation.Match(text);
                if (!head.Success || !folder.Success) continue;
                if (!groupByFolder.TryGetValue(folder.Groups[1].Value, out string group)) continue;
                events[group + "/" + head.Groups[2].Value] = head.Groups[1].Value;
            }
            return events;
        }

        /// <summary>
        /// 소리 폴더 객체(EncodableAsset)가 이미 있는 폴더 경로를 모두 돌려준다. 예: "Licensed/", "Licensed/CoreLoop/".
        /// </summary>
        public static HashSet<string> FindAssetFolders()
        {
            var folders = new HashSet<string>(StringComparer.Ordinal);
            string dir = Path.Combine(MetadataDir, "Asset");
            if (!Directory.Exists(dir)) return folders;

            foreach (string file in Directory.GetFiles(dir, "*.xml"))
            {
                Match match = _assetPath.Match(File.ReadAllText(file, Encoding.UTF8));
                if (match.Success) folders.Add(match.Groups[1].Value);
            }
            return folders;
        }

        /// <summary>
        /// 소리 하나의 소리 폴더·오디오 파일·이벤트 XML을 쓴다. item의 갈래·이름·채널 수·길이·반복과
        /// assetPath(FMOD Assets 폴더 기준 wav 경로), GUID 표를 사용한다. 파일을 쓰기 직전마다 beforeWrite에 그 경로를 넘겨
        /// 되돌릴 준비를 하게 하고, 새로 만든 소리 폴더는 assetFolders에 더한다. 덮어쓸 때는 FMOD 창에서 바꾼 페이더·팬·이벤트 속성을 그대로 둔다.
        /// </summary>
        public static void Write(SoundImportItem item, string assetPath, FmodGuidTable table, HashSet<string> assetFolders, Action<string> beforeWrite)
        {
            string key = item.Group + "/" + item.EventName;
            string Id(string part) => table.Get(key + ":" + part);
            string length = FormatSeconds(item.Seconds);

            WriteAssetFolders(assetPath, table, assetFolders, beforeWrite);

            string audioFile = Id("audiofile");
            var audioBody = new StringBuilder(Prop("assetPath", assetPath));
            if (item.Streams) audioBody.Append(Prop("isStreaming", "true"));
            audioBody.Append(Prop("frequencyInKHz", (item.SampleRate / 1000.0).ToString("0.###", CultureInfo.InvariantCulture)));
            audioBody.Append(Prop("channelCount", item.Channels.ToString(CultureInfo.InvariantCulture)));
            audioBody.Append(Prop("length", length));
            audioBody.Append(Rel("masterAssetFolder", MASTER_ASSET_FOLDER));
            WriteXml(Path.Combine(MetadataDir, "AudioFile", audioFile + ".xml"), Obj("AudioFile", audioFile, audioBody.ToString()), beforeWrite);

            string ev = Id("event"), mixer = Id("mixer"), masterTrack = Id("mastertrack"), mixerInput = Id("mixerinput");
            string autoProps = Id("autoprops"), markerTrack = Id("markertrack"), groupTrack = Id("grouptrack"), timeline = Id("timeline");
            string mixerMaster = Id("mixermaster"), sound = Id("sound"), mixerGroup = Id("mixergroup");
            string inChain = Id("in_chain"), inPanner = Id("in_panner"), inFader = Id("in_fader");
            string mmChain = Id("mm_chain"), mmPanner = Id("mm_panner"), mmFader = Id("mm_fader");
            string mgChain = Id("mg_chain"), mgPanner = Id("mg_panner"), mgFader = Id("mg_fader");
            string loopRegion = Id("loopregion");
            string bank = item.Group == "BGM" ? BANK_MUSIC : BANK_SFX;

            string eventBody = Prop("name", item.EventName) + Prop("outputFormat", item.Channels > 1 ? "1" : "0")
                + Rel("folder", _eventFolders[item.Group]) + Rel("mixer", mixer) + Rel("masterTrack", masterTrack)
                + Rel("mixerInput", mixerInput) + Rel("automatableProperties", autoProps)
                + Rel("markerTracks", markerTrack) + Rel("groupTracks", groupTrack)
                + Rel("timeline", timeline) + Rel("banks", bank);
            string soundBody = Prop("length", length) + (item.Loop ? Prop("looping", "true") : "") + Rel("audioFile", audioFile);
            string timelineBody = Rel("modules", sound) + (item.Loop ? Rel("markers", loopRegion) : "");

            var objects = new StringBuilder();
            objects.Append(Obj("Event", ev, eventBody));
            objects.Append(Obj("EventMixer", mixer, Rel("masterBus", mixerMaster)));
            objects.Append(Obj("MasterTrack", masterTrack, Rel("mixerGroup", mixerMaster)));
            objects.Append(Obj("MixerInput", mixerInput, Rel("effectChain", inChain) + Rel("panner", inPanner) + Rel("output", _buses[item.Group])));
            objects.Append(Obj("EventAutomatableProperties", autoProps));
            objects.Append(Obj("MarkerTrack", markerTrack));
            objects.Append(Obj("GroupTrack", groupTrack, Rel("modules", sound) + Rel("mixerGroup", mixerGroup)));
            objects.Append(Obj("Timeline", timeline, timelineBody));
            objects.Append(Obj("EventMixerMaster", mixerMaster, Rel("effectChain", mmChain) + Rel("panner", mmPanner) + Rel("mixer", mixer)));
            objects.Append(Obj("MixerBusEffectChain", inChain, Rel("effects", inFader)));
            objects.Append(Obj("MixerBusPanner", inPanner));
            objects.Append(Obj("SingleSound", sound, soundBody));
            objects.Append(Obj("EventMixerGroup", mixerGroup, Prop("name", item.EventName) + Rel("effectChain", mgChain) + Rel("panner", mgPanner) + Rel("output", mixerMaster)));
            objects.Append(Obj("MixerBusEffectChain", mmChain, Rel("effects", mmFader)));
            objects.Append(Obj("MixerBusPanner", mmPanner));
            objects.Append(Obj("MixerBusFader", inFader));
            objects.Append(Obj("MixerBusEffectChain", mgChain, Rel("effects", mgFader)));
            objects.Append(Obj("MixerBusPanner", mgPanner));
            objects.Append(Obj("MixerBusFader", mmFader));
            objects.Append(Obj("MixerBusFader", mgFader));
            if (item.Loop)
            {
                // 반복 구간은 정한 시작 지점부터 소리 끝까지다.
                double loopStart = Math.Min(Math.Max(item.LoopStartSeconds, 0.0), item.Seconds);
                objects.Append(Obj("LoopRegion", loopRegion, Prop("position", FormatSeconds(loopStart)) + Prop("length", FormatSeconds(item.Seconds - loopStart))
                    + Rel("timeline", timeline) + Rel("markerTrack", markerTrack)));
            }

            string eventPath = Path.Combine(MetadataDir, "Event", ev + ".xml");
            string text = XML_HEAD + objects + XML_TAIL;
            if (File.Exists(eventPath)) text = KeepUserObjects(File.ReadAllText(eventPath, Encoding.UTF8), text);
            beforeWrite(eventPath);
            File.WriteAllText(eventPath, text, new UTF8Encoding(false));
        }

        /// <summary>
        /// wav 경로가 든 폴더마다 소리 폴더 객체가 없으면 만든다. 예: "Licensed/Imported/BGM/x.wav"는 세 폴더를 본다.
        /// assetPath, GUID 표, 이미 있는 폴더 목록을 사용하며, 새로 만든 폴더를 assetFolders에 더한다.
        /// </summary>
        private static void WriteAssetFolders(string assetPath, FmodGuidTable table, HashSet<string> assetFolders, Action<string> beforeWrite)
        {
            string[] parts = assetPath.Split('/');
            for (int i = 1; i < parts.Length; i++)
            {
                string folder = string.Join("/", parts, 0, i) + "/";
                if (assetFolders.Contains(folder)) continue;

                string id = table.Get("asset:" + folder);
                string body = Prop("assetPath", folder) + Rel("masterAssetFolder", MASTER_ASSET_FOLDER);
                WriteXml(Path.Combine(MetadataDir, "Asset", id + ".xml"), Obj("EncodableAsset", id, body), beforeWrite);
                assetFolders.Add(folder);
            }
        }

        /// <summary>
        /// 객체 하나로 된 메타데이터 파일을 쓴다. 쓰기 직전에 beforeWrite에 경로를 넘긴다. BOM 없는 UTF-8, LF로 쓴다.
        /// </summary>
        private static void WriteXml(string path, string objectXml, Action<string> beforeWrite)
        {
            beforeWrite(path);
            File.WriteAllText(path, XML_HEAD + objectXml + XML_TAIL, new UTF8Encoding(false));
        }

        /// <summary>
        /// 다시 쓰는 이벤트에서 사용자가 FMOD 창에서 바꿨을 수 있는 페이더·팬·이벤트 속성 객체를 이전 파일의 것으로 되돌린다.
        /// before(이전 파일 글)와 text(새로 쓸 글)를 받아 고친 새 글을 반환한다.
        /// </summary>
        private static string KeepUserObjects(string before, string text)
        {
            foreach (string cls in _keptClasses)
            {
                var all = new Regex("\t<object class=\"" + cls + "\" id=\"(\\{[^}]+\\})\"(?: />\n|>\n.*?\t</object>\n)", RegexOptions.Singleline);
                foreach (Match match in all.Matches(before))
                {
                    var one = new Regex("\t<object class=\"" + cls + "\" id=\"" + Regex.Escape(match.Groups[1].Value) + "\"(?: />\n|>\n.*?\t</object>\n)", RegexOptions.Singleline);
                    string keep = match.Value;
                    text = one.Replace(text, _ => keep, 1);
                }
            }
            return text;
        }

        /// <summary>
        /// 초를 FMOD 메타데이터에 쓰는 글로 바꾼다. 정수여도 소수점 한 자리를 남긴다(예: 40.0, 1.357729).
        /// </summary>
        private static string FormatSeconds(double seconds)
        {
            return Math.Round(seconds, 6).ToString("0.0#####", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 이름과 값으로 property 요소 글을 만든다.
        /// </summary>
        private static string Prop(string name, string value)
        {
            return "\t\t<property name=\"" + name + "\">\n\t\t\t<value>" + value + "</value>\n\t\t</property>\n";
        }

        /// <summary>
        /// 이름과 대상 GUID로 relationship 요소 글을 만든다.
        /// </summary>
        private static string Rel(string name, string destination)
        {
            return "\t\t<relationship name=\"" + name + "\">\n\t\t\t<destination>" + destination + "</destination>\n\t\t</relationship>\n";
        }

        /// <summary>
        /// 종류, GUID, 안쪽 글로 object 요소 글을 만든다. 안쪽 글이 비면 한 줄로 닫는다.
        /// </summary>
        private static string Obj(string cls, string id, string body = "")
        {
            if (string.IsNullOrEmpty(body)) return "\t<object class=\"" + cls + "\" id=\"" + id + "\" />\n";
            return "\t<object class=\"" + cls + "\" id=\"" + id + "\">\n" + body + "\t</object>\n";
        }
    }
}
