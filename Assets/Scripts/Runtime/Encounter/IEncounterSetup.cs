using System.Collections.Generic;

using UnityEngine.Localization;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 만남을 나눠 맡은 클래스들이 읽는 씬 연결과 Inspector 설정값. 디렉터가 구현하고, 값은 디렉터의 씬과 프리팹에 저장된다.
    /// 케이스를 불러올 때 바뀌는 값(손님, 결말, 손님별 문구)만 쓸 수 있다.
    /// </summary>
    public interface IEncounterSetup
    {
        /// <summary>로그를 남길 때 붙일 오브젝트</summary>
        Object Owner { get; }

        /// <summary>이름과 동공 크기를 가진 인물. 없는 씬이면 null이다</summary>
        Person Person { get; }

        /// <summary>키 입력을 받을지. 필드 화면에 있을 땐 GameFlow가 끈다</summary>
        bool AcceptInput { get; set; }

        /// <summary>지금 불러온 손님</summary>
        ClientCase ActiveCase { get; set; }
        /// <summary>손님이 없을 때 쓰는 결말 목록. 케이스를 불러오면 그 손님의 목록으로 바뀐다</summary>
        List<EndingDef> Endings { get; set; }
        /// <summary>지금 진행 중인 엔딩 id</summary>
        string CurrentEnding { get; set; }

        LocalizedString BackLabel { get; }
        LocalizedString LockedChoice { get; }
        LocalizedString Already { get; }
        LocalizedString DilationUp { get; }
        LocalizedString DilationDown { get; }
        string ReturnText { get; }
        string ReturnMessage { get; }
        string IntroMessage { get; set; }
        string IdleSituation { get; set; }
        string EndingText { get; }
    }
}
