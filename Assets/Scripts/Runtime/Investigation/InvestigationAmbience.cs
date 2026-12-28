namespace EyeMaze
{
    /// <summary>
    /// 수사실에 깔리는 소리를 판독 화면, 보고 있는 곳, 수사 진행에 맞춰 바꾼다. 방 소리(바람, 컴퓨터, 형광등, 방 공기, 낮은 웅웅거림)와 수사실 음악은 소리 설정의 씬 시작 칸이 깐다.
    /// </summary>
    internal static class InvestigationAmbience
    {
        private static readonly SoundLoop[] ScopeLayers = { SoundLoop.ScopeDeep, SoundLoop.ScopeSignal, SoundLoop.ScopeHall, SoundLoop.ScopeAir, SoundLoop.ScopeTone };

        /// <summary>
        /// 판독 화면이 열리면 판독 화면의 바탕 소리 다섯 층(깊은 물속, 전기 신호, 큰 울림, 계단실 바람, 긴 낮은 음)을 함께 깐다. 이미 깔려 있는 소리는 처음부터 다시 틀지 않는다.
        /// withMusic(범행지를 넘기기 전인지)을 사용하며, 참이면 판독 음악도 깐다. 판독 음악은 수사실 음악과 함께 돌고 어느 쪽이 들리는지는 줄임 단계가 정한다.
        /// </summary>
        internal static void OpenScope(bool withMusic)
        {
            foreach (SoundLoop layer in ScopeLayers) GameSound.StartLoop(layer);
            if (withMusic) GameSound.StartLoop(SoundLoop.InvestigationMusic);
        }

        /// <summary>
        /// 판독 화면이 닫히면 판독 화면의 바탕 소리 다섯 층을 줄여 끈다. 음악은 그대로 둔다.
        /// 입력값은 없으며, 깔리는 소리를 바꾼다.
        /// </summary>
        internal static void CloseScope()
        {
            foreach (SoundLoop layer in ScopeLayers) GameSound.StopLoop(layer);
        }

        /// <summary>
        /// 지금 들여다보는 곳에 맞춰 방 소리와 음악의 크기를 바꾼다. 컴퓨터 화면, 판독 화면, 장비 앞, 자리 순으로 고르며, 판독 화면 안팎에 따라 들리는 음악이 바뀐다.
        /// onScreen(컴퓨터 화면이 켜졌는지), inScope(판독 화면 안인지), atDevice(장비 앞인지)를 사용하며, 깔리는 소리의 줄임 단계를 바꾼다.
        /// </summary>
        internal static void Focus(bool onScreen, bool inScope, bool atDevice)
        {
            GameSound.SetLoopDim(onScreen ? LoopDim.Screen : inScope ? LoopDim.Scope : atDevice ? LoopDim.Near : LoopDim.None);
        }

        /// <summary>
        /// 옵토그래퍼의 냉각 팬 소리를 팬의 지금 빠르기에 맞춘다.
        /// level(음량 배율, 0이면 끔)과 pitch(높낮이 배율)를 사용하며, 깔리는 소리를 바꾼다.
        /// </summary>
        internal static void Fan(float level, float pitch)
        {
            GameSound.DriveLoop(SoundLoop.DeviceFan, level, pitch);
        }

        /// <summary>
        /// 깔려 있던 판독 음악을 소리 설정에 정한 시간 동안 줄여 끈다. 수사실 음악은 씬이 끝날 때까지 그대로 둔다.
        /// 입력값은 없으며, 깔리는 소리를 바꾼다.
        /// </summary>
        internal static void EndMusic()
        {
            GameSound.StopLoop(SoundLoop.InvestigationMusic);
        }
    }
}
