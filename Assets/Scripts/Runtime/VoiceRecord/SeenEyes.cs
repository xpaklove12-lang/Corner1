using UnityEngine;

namespace EyeMaze
{
    /// <summary>판독기의 눈을 모두 이미 들여다보고 음성추출 모듈도 끼운 것으로 해 두고 씬을 시작한다. 미로를 거치지 않고 그 뒤만 시험할 때 쓴다.</summary>
    public class SeenEyes : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("눈들이 든 판독기")]
        [SerializeField] private EyeReader _reader;

        void Awake()
        {
            EyeReaderProgress.HasVoiceModule = true;
            for (int i = 0; i < _reader.SocketCount; i++)
            {
                EyeReaderProgress.Enter(i);
                // 돌아온 것까지 마쳐 두어, 판독기가 눈에서 물러나는 장면으로 시작하지 않게 한다.
                EyeReaderProgress.TakeReturned(out _);
            }
        }
    }
}
