# Legacy

지금 게임에서 쓰지 않아 `Assets` 밖으로 뺀 코드다. Unity가 읽지 않으므로 빌드와 컴파일에 들어가지 않는다. 다시 쓰려면 `Assets/Scripts/Runtime/`으로 옮기고, 이 코드를 부르던 곳을 되살린다.

| 파일 | 하던 일 | 뺀 까닭 |
|---|---|---|
| `Scripts/FieldPlayer.cs`, `FieldRoom.cs`, `FieldObstacle.cs`, `FieldDoor.cs`, `FieldCutscene.cs` | 옆에서 보는 상담실(필드 사이드뷰)을 걸어 다니고, 문을 열고, 컷신을 보이던 기능 | 세 씬 모두 책상 화면을 쓰고, 마지막으로 남아 있던 미로 씬의 필드도 꺼진 채 지웠다. `GameFlow`, `GameFlowUI`, `CutsceneFastForward`에서 이 코드를 부르던 곳도 함께 걷어 냈다. |
| `Scripts/MazeTestStarter.cs` | 미로 시험 씬에서 미로를 바로 시작하던 도구 | 미로 시험 씬이 지워져 어디에도 붙어 있지 않다. |
