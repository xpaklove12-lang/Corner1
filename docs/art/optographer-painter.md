# 옵토그래퍼 텍스처 작업

수사실 장비의 페인터 텍스처 세트와 유니티 재질을 연결하는 방법을 정리한다.

## 부품과 재질

| 페인터 텍스처 세트 | FBX 메시 | 유니티 오브젝트 |
|---|---|---|
| OP01_Housing | Body | OP-7 chassis |
| OP02_Optics | Lens | Observation Lens |
| OP03_Controls | Front_Panel, Dial, Button | Readout, FocusDial, Key0 |

세트마다 0~1 영역을 따로 쓴다. 조작부 세 부품은 하나의 텍스처에 함께 배치되어 있다. 각 세트의 작업 레이어는 독립적이다. 폴리곤 채우기의 메시 단위 선택으로 버튼과 다이얼을 나눠 칠할 수 있다. ID 맵을 구울 때 색상 소스로 정점 색을 선택하면 FBX에 담긴 색을 마스크에 쓸 수 있다.

## 유니티 연결

`Assets/Arts/Investigation/OptographerPaint`의 같은 이름을 가진 재질에 맵을 연결한다. UV0은 페인터에 넘긴 UV이고, UV 채널 인덱스 2에는 기존 장비 색과 발광 값이 들어 있다. `Textured prop`을 끄면 기존 장비 색을 다시 표시한다. 장비는 씬에 연결된 피벗을 유지하므로 메시를 교체할 필요가 없다.

| 재질 항목 | 맵 설정 |
|---|---|
| Albedo | Base Color를 sRGB로 읽는다. |
| Normal | OpenGL 노멀을 Normal map으로 읽는다. DirectX 방식으로 출력했다면 Flip Green Channel을 켠다. |
| AO (R) Roughness (G) Metallic (B) | R에 AO, G에 거칠기, B에 금속성을 넣는다. sRGB를 끄고 Roughness amount를 1로 설정한 뒤 Use packed metal을 켠다. |
| Emissive | 발광 마스크나 발광 색을 연결한 부품만 Use emission을 켠다. |

맵을 연결한 후 `Textured prop`을 켠다. 수사실의 기본 게임용 맵은 1024픽셀로 설정한다. 장비용 페인터 원본의 해상도는 별도로 바꿀 수 있다.
