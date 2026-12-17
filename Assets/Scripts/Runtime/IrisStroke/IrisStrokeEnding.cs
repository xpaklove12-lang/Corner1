using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 한붓그리기 한 판을 푼 뒤부터 다음 판이 나타나기 전까지의 장면. 첫 판 앞의 빈 동공을 봉인하는 일도 맡는다. 퍼즐은 장면을 시작시키고 끝났는지만 보며, 무엇이 나오는지는 이어받은 쪽이 정한다.
    /// </summary>
    public abstract class IrisStrokeEnding : MonoBehaviour
    {
        /// <summary>시작을 기다리는 중이거나, 푼 뒤의 장면이나 동공이 봉인되는 장면이 이어지는 중인지</summary>
        public abstract bool IsPlaying { get; }

        /// <summary>
        /// 빛이 박히거나 선이 막힐 때 동공을 움찔하게 한다.
        /// 입력값은 없으며, 동공의 떨림을 바꾼다.
        /// </summary>
        public abstract void Flinch();

        /// <summary>
        /// 동공과 그림을 함께 깨뜨리고 푼 뒤의 장면을 시작한다.
        /// 푼 스테이지 번호 stage, 흩뜨릴 그림 drawing, 동공 반지름 pupilRadius, 홍채 바깥 반지름 rimRadius를 사용하며, 장면의 상태와 동공, 그림을 바꾼다.
        /// </summary>
        public abstract void Play(int stage, GameObject drawing, float pupilRadius, float rimRadius);

        /// <summary>
        /// 비어 있는 동공을 봉인하기 시작한다. 가운데의 반짝이는 파편까지 다 맺히면 IsPlaying이 거짓이 된다.
        /// 입력값은 없으며, 동공과 장면의 상태를 바꾼다.
        /// </summary>
        public abstract void Reseal();
    }
}
