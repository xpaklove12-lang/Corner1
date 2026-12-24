namespace EyeMaze.EditorTools
{
    /// <summary>빌드 점검에서 찾은 문제 하나. 오류면 빌드를 멈추고, 아니면 알리기만 한다.</summary>
    internal sealed class BuildIssue
    {
        /// <summary>빌드를 멈춰야 하는 문제인지</summary>
        internal bool IsError { get; }

        /// <summary>무엇이 어디에서 잘못됐는지</summary>
        internal string Message { get; }

        /// <summary>문제가 있는 파일. 가리킬 파일이 없으면 비어 있다</summary>
        internal string AssetPath { get; }

        /// <summary>
        /// 찾은 문제 하나를 만든다.
        /// isError, message, assetPath를 받아 같은 이름의 값에 넣는다.
        /// </summary>
        internal BuildIssue(bool isError, string message, string assetPath)
        {
            IsError = isError;
            Message = message;
            AssetPath = assetPath;
        }
    }
}
