using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 판독기의 눈들을 지켜보며 발견한 눈 기록부의 기억을 채운다. 눈이 판독기에 들어오면 판독 중으로, 눈 속에서 돌아오면 그 눈의 조각을 얻은 것으로, 시신에서 알아낸 것을 받으면 시신을 조사한 것으로, 이름을 맞히면 주인을 맞힌 것으로 적는다.
    /// 기록부 ID가 없는 기계눈 칸은 건너뛴다. 판정과 미로에서 돌아온 결과를 같은 프레임에 적도록 판독기 뒤에 돈다.
    /// </summary>
    [DefaultExecutionOrder(120)]
    public class EyeLedgerRecorder : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("지켜볼 판독기")]
        [SerializeField] private EyeReader _reader;

        void Update()
        {
            for (int i = 0; i < _reader.SocketCount; i++)
            {
                string id = _reader.SocketAt(i).LedgerId;
                if (string.IsNullOrEmpty(id)) continue;
                if (_reader.IsLoadedEye(i)) EyeLedgerProgress.MarkReading(id);
                if (EyeReaderProgress.IsDone(i)) EyeLedgerProgress.AddFragments(id, _reader.SocketAt(i).Fragments);
                CrowCase bodyCase = _reader.SocketAt(i).BodyCase;
                if (bodyCase != null && CrowCaseProgress.IsBodyExamined(bodyCase)) EyeLedgerProgress.AddBody(id);
                if (EyeReaderProgress.OwnerOf(i).Length > 0) EyeLedgerProgress.Approve(id);
            }
        }
    }
}
