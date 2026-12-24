# 옵토그래퍼와 수사 단말

접두어 `CASE` · 다음 번호 `CASE-42`

왼쪽 옵토그래퍼로 눈 퍼즐을 풀면 오른쪽 컴퓨터가 사진을 받는다. 사진으로 시신이 있는 곳을 찾고, 눈과 시신의 단서를 합쳐 눈 주인의 신원을 밝힌다. 메신저와 사진, 지도, 신원 확인은 컴퓨터에서만 한다.

## 흐름

```mermaid
flowchart TD
    A[책상 전경 CASE-01] <-->|Enter / Esc| B[옵토그래퍼 앞]
    A <-->|모니터 클릭 / Esc| PC[전체 화면 바탕 화면]
    B -->|모니터 클릭| PC
    PC -->|첫 접속| J[강연수의 인계 CASE-05]
    J -->|수정체 파일 열기| C[눈 판독 한 판]
    C -->|마음의 소리 CASE-19| P[새 사진 열람 CASE-04]
    P <-->|지도 확대| G[후보 고르기 CASE-21]
    P -->|다음 판독| C
    P -->|Esc| A
    G -->|후보를 골라 파견| R[강연수와 출동 협의 CASE-07]
    R -->|위치 다시 정하기 CASE-18| G
    R -->|틀린 구역| X[헛걸음 CASE-09]
    X -->|기회 남음| G
    X -->|두 번째| O[게임오버 창]
    O -->|다시 하기| G
    R -->|맞는 구역| F[시신 발견 CASE-07]
    F --> M[검안서와 외표 소견서 수신 CASE-10]
    M --> S[명단 검색 CASE-13]
    S --> I[신원 확정 CASE-11]
    I -->|틀림| S
    I -->|맞음| E[사건 기록에 이름 기록]
```

## 기능

### 옵토그래퍼와 수사실 (CASE-01)

수사 장비와 창에서 쓰는 키보드 단축키는 한 곳에서 관리한다. 진행과 확인에는 Enter 또는 숫자패드 Enter를 쓴다. 한 번의 확인 입력은 한 단계에만 적용한다. Space는 진행에 사용하지 않으며 메신저 입력란에서는 공백을 입력한다.

앉은 수사관이 책상과 장비의 정면을 본다. 책상 위에 옵토그래퍼와 CRT 컴퓨터가 떨어져 있다. 수사실을 열면 모니터는 켜져 있고, 착석 위치에서 강연수가 선택된 메신저와 바탕 화면이 보인다. 옵토그래퍼는 홍채 퍼즐 전용으로 렌즈 아래에는 선택 버튼과 회전 다이얼만 있다.

- 착석 화면에서는 옵토그래퍼 본체와 모니터 외장에 번갈아 반사광이 스친다. 외곽선과 반사광은 3D 모델 표면에서 카메라 후처리를 함께 받는다. 마우스를 올리면 빈티지 오렌지색(`#E89852`) 윤곽과 행동 안내가 나오고 Alt를 누르는 동안 조작 가능한 대상을 함께 표시한다. 장비에 다가가면 렌즈가 안내 대상이 된다. 단말 사용과 카메라 이동, 홍채 확대 중에는 책상 안내를 숨긴다. 시스템의 Transform 바로 아래에 있는 Desk Highlight Settings에서 반사광과 아웃라인을 각각 켜고 끌 수 있다. 두 효과를 꺼도 클릭과 행동 안내는 유지된다. 두 장비의 반사광 색상과 불투명도, 강도, 빛 띠 폭, 반복 주기, 지속 시간, 외곽선 색과 두께, Alt 표시 불투명도 배율을 조절한다.
- Enter 또는 장비 클릭으로 다가간다. Esc로 같은 자리의 전경으로 복귀한다. 이동 조작은 없다. 대화와 판독 진행 상태는 자리를 옮겨 보아도 유지된다.
- 착석한 자리나 가까이에서 오른쪽 모니터를 누르면 카메라가 CRT 유리면으로 다가간다. 바탕 화면과 작업 표시줄은 CRT 안쪽 가장자리까지 채우고, 열린 창은 같은 유리면에 계속 표시된다. 컴퓨터에서 Esc로 나가면 모니터와 장비가 함께 보이는 책상 전경으로 돌아온다. 열어 둔 창은 그대로 남아 다시 들어오면 이어진다.
- 수정체를 열거나 사진 확인 후 다음 판을 받으면 카메라가 실제 렌즈로 다가간다. 눈금 링이 돌면서 조리개가 중앙부터 열려 홍채와 광선이 드러난다. 조리개가 열리면 별도 확인 없이 고리를 조작한다. 이때 A는 첫 입력부터 고리를 돌린다.
- Esc로 직접 축소하면 장비 구도를 유지한다. 렌즈 클릭이나 A, Enter로 다시 확대해도 고리 각도가 유지된다. 수동 확대에 쓴 키는 놓은 뒤부터 회전에 쓴다.
- Unity 에디터에서만 렌즈를 확대한 뒤 홍채 퍼즐을 푸는 동안 F1로 현재 판을 완료할 수 있다. 사진은 정답을 맞혔을 때와 똑같이 받는다.
- 컴퓨터에는 판독으로 바로 가는 아이콘이 없다. 책상의 장비로 가거나 메신저에서 수정체 파일을 연다.
- 선택 키와 W/S로 고리를 고르고, 다이얼과 A/D로 회전한다. 민트색 고리가 선택 상태를 표시한다. 전자 광선은 표적에 닿으면 색이 바뀌고 끝에서 빛이 일렁인다. 방향키와 렌즈 드래그, 휠도 쓸 수 있다. R로 현재 판을 초기화한다. 마지막 판을 마친 뒤 다시 시작해도 수집 이력이 유지된다.
- 지금 사건은 세 판이다. 두 광선, 세 광선을 차례로 연결한 뒤 삼각 프리즘에서 갈라진 빛의 색을 맞춘다. 남겨 둔 세 판은 갈라지는 각도가 다른 프리즘 판, 굴절 벽 판, 프리즘에서 나온 빛을 굴절시키는 판이다.

### 경찰 메신저 (CASE-02)

처음에는 대화를 요청한 강연수만 보인다. 수정체를 열면 자유 입력이 가능해진다. 두 번째 퍼즐을 풀면 한서진이 감식 소견서를 보낸다. 이정우는 출동을 확인할 때 처음 연락한다. 각 동료는 첫 연락이 도착할 때 목록에 나타난다. 강연수를 선택하면 인계 대화와 받은 수정체 파일이 보인다. 파일을 다시 열면 진행 중이던 판독으로 돌아간다.

- 상대의 이름과 글은 왼쪽, 내가 보낸 글은 이름 없이 오른쪽에 표시한다. 새 글은 한 글자씩 나타나며 줄마다 알림이 울린다. 이전 기록은 바로 읽을 수 있다. 첫 글자 전이나 수신 도중 Enter 또는 숫자패드 Enter를 누르면 현재 상대의 남은 메시지가 한 번에 보인다. 이때 알림이 겹쳐 울리지 않고 작성 중인 답장도 전송되지 않는다.
- 동료별로 기록, 작성 중인 글, 첨부 상태와 읽지 않은 메시지 수를 구분한다. 새 동료의 첫 메시지가 오면 그 대화를 열 때까지 이름과 안 읽은 수가 깜박인다. 제목 표시줄 바로 아래에 대화 상대와 대화 내역이 나란히 놓인다. 첨부 칸 위까지 이어지는 대화 기록을 휠, 드래그, 세로 스크롤바로 읽는다. 맨 아래에서는 새 글을 따라가고, 이전 글을 읽는 중에는 위치를 유지한다.
- 제안받은 파일은 받기만 할 수 있고 거절 단추는 없다. 앞 파일을 받기 전에 새 파일이 오면 앞 파일 뒤에 차례로 나온다. 받은 문서는 대화와 사건 기록에서 다시 연다. 대화에서는 글만 보낼 수 있다.
- 사진, 메신저, 문서와 신원 확인 창은 제목 표시줄을 끌어 이동한다. 화면 크기를 바꾸거나 최소화한 창을 복원하면 작업 표시줄 위쪽 영역에 창 전체가 들어오도록 위치를 보정한다.
- 사건 기록에는 수신을 마친 감식 소견서, 검안서, 외표 소견서가 수신 순서대로 맨 위부터 놓인다. 받은 파일이 없으면 비어 있다. 파일 이름을 누르면 메모장으로 열린다.
- 이정우의 대화에는 받을 파일이 없어 첨부 칸이 나오지 않는다. 소포 조사기록의 글은 남아 있고, 날마다 사건 설정에서 켜면 첫 번째 퍼즐 뒤에 이정우가 보낸다.
- 동료와 파일은 게임 안에 있다. 대화와 파일은 이번 플레이 동안 유지한다.

### 판독 결과와 단서 조합 (CASE-03)

판독 결과는 자동으로 같은 컴퓨터에 보관한다. 사진 창이 맨 앞일 때 Enter로 현재 진행 단추를 누른다. 다음 판독, 후보 검색, 지도 확대, 수사팀 파견과 닫기에 같은 키를 쓴다.

- 첫 판을 풀면 사건 기록이 컴퓨터 기록에 추가되고 사진 창이 열린다. 그 뒤 받은 사진은 같은 기록에 더해진다. 시신을 찾으면 출동 기록도 저장된다.
- 판독 직후 자동으로 열린 사진 창에서도 Esc 한 번으로 책상 전경에 돌아간다. 컴퓨터를 다시 열어 "다음 판독"을 선택하면 다음 퍼즐의 렌즈로 이동한다.
- 바탕 화면의 수사 사진 아이콘이나 책상에서 Tab으로 보관한 파일을 연다. 받은 사진이 없으면 수신 대기 화면과 닫기 단추가 보인다. A/D, 좌우 방향키 또는 마우스로 선택하고 Tab 또는 Esc로 책상에 복귀한다. 다시 열면 보던 사진과 지도가 이어지고, 새 기록이 왔으면 새 기록이 보인다.
- 열람 중에는 고리 조작을 막는다. 동일한 단서와 결론은 중복 저장되지 않는다.

### 사진과 조사 글 (CASE-04)

눈 하나에서 받은 사진 세 장을 하나의 기록으로 본다. 왼쪽에는 큰 사진과 조사 글을, 오른쪽에는 받은 사진의 축소판과 관할도를 표시한다.

- 제목 표시줄 아래에서 사진과 조사 글을 본다. 조사 글과 오른쪽 판독 영역은 하단 기록 탭 바로 위까지 이어진다.
- 축소 사진을 눌러 큰 사진을 바꾼다. 큰 사진을 눌러 두 배 확대와 기본 배율을 전환한다.
- 조사 글은 사진에 보이지 않는 소리나 냄새 같은 것을 보탠다. 후보의 시설 기록에 있는 말은 그대로 쓰지 않는다. 큰 지도를 보는 동안에도 마지막에 본 사진의 조사 글이 남는다.
- 작은 지도를 누르면 큰 지도와 후보의 시설 기록이 열린다. 축소 사진을 누르면 사진으로 돌아온다.
- 사진은 탈의실, 선박 인양 설비, 가스통이다. 드러난 일터는 신원 확인의 눈 단서로 다시 쓴다.
- 지도와 구역은 가상 사건의 설정이다.

### 수사관의 지도 대조 (CASE-06)

컴퓨터가 사진 세 장의 범위를 겹쳐 후보를 찾고, 수사관이 사진을 읽어 한 곳을 고른다.

- 사진과 지도를 전환해도 고른 후보는 유지된다.
- 아래 상태 줄에 받은 사진 수, 남은 후보 수, 수색 지점, 남은 출동 횟수가 보인다. 검색을 마치기 전에는 후보 수 대신 "후보 검색 전"이 나온다.
- 시신을 찾은 구역의 빨간 표시는 찾은 뒤에만 보인다.

### 후보 고르기 (CASE-21)

검색이 끝나면 축소 사진 바로 아래에 결과 안내와 후보 여섯 줄이 나타난다. 후보를 클릭한 뒤 Enter로 파견 보고를 시작한다.

사진 세 장을 다 받고 "후보 검색"을 한 번 누르면 큰 지도에 사진마다 있을 만한 범위가 흩어져 칠해지고, 앞 사진과 겹치지 않는 곳이 지워지며 좁혀진다. 끝까지 남은 곳에 후보 여섯 곳의 핀이 꽂힌다. 수사관이 시설 기록을 사진, 조사 글과 견주어 한 곳을 고른다.

- 범위는 파란 원이나 부채꼴 여러 개이고 하나씩 나타난다. 강가는 지도의 강을 따라 상류부터 띠로 칠해진다. 칠하는 동안 그 사진의 축소판이 강조되고 범위의 근거가 한 줄 나온다. 그 아래 막대와 진행 단추의 숫자가 전체 진행률을 보여 준다.
- 두 번째 사진부터는 다 칠한 뒤 앞 사진과 겹치지 않는 조각이 하나씩 회색으로 바뀌었다가 사라진다. 겹친 곳은 진하게, 한쪽에만 든 곳은 연하게 보인다.
- 세 번째까지 좁히면 남은 곳에 번호가 적힌 핀이 하나씩 꽂히고 시설 기록이 나온다.
- 지도와 사진을 바꾸거나 창을 닫아도 검색은 이어진다. 헛걸음하거나 다시 하기를 눌러도 범위와 핀은 남고 다시 검색하지 않는다.
- 시설 기록에는 근무와 신고된 작업이 적힌다. 후보가 모두 강가에 있어 위치는 적지 않는다. 시설 기록이나 큰 지도의 핀을 누르면 고르고, 다시 누르면 해제된다. 고른 핀은 파랗게 커진다.
- 틀린 후보는 사진 한 장과 꼭 어긋난다. 무엇이 어긋나는지는 알려 주지 않고, 맞는지는 수사팀을 보내야 안다.
- 후보를 골라야 "수사팀 파견" 단추가 열린다. 헛걸음한 곳은 선택이 풀리고 "수색함"과 X가 그어진 핀으로 남아 다시 고를 수 없다. 시신을 찾으면 범위가 사라지고 그 핀만 또렷하게 남는다.

### 강연수의 업무 인계와 첫 배당 사건 (CASE-05)

2002년 1월 11일 강연수가 까마귀가 소포로 보낸 눈 하나를 인계한다. 눈의 주인도 시신이 있는 곳도 모른다.

- 메신저의 강연수 대화에 받은 글과 내 답장이 이어진다. “Enter   전체 보기”가 표시되는 동안에는 Enter로 이번 연락을 끝까지 읽는다. “Enter   답장 보내기”로 바뀐 뒤 다음 Enter나 보내기로 준비된 답장을 보낸다. 왼쪽 방향키로 한 화면 위로 이동한다. 창을 닫아도 진행과 파일 수신은 유지된다.
- 마지막 답장 뒤 수정체 파일을 받는다. 접수 기록은 보내지 않는다. 날마다 사건 설정에서 켜면 함께 오고, 첨부 옆의 단추와 사건 기록 창에서 읽는다. 수정체를 열면 렌즈와 장비 조작부가 켜진다. 그 전에는 퍼즐을 조작할 수 없다.
- 판마다 왼쪽 아래에 안내 글 한 줄이 나온다. 빛의 상태에 따라 바뀌지 않는다.

### 수사팀 파견과 수색 결과 (CASE-07)

- 후보를 골라 파견하면 강연수에게 보고한다. 수신 중에는 Enter로 메시지를 끝까지 보고 스크롤로 이전 대화를 볼 수 있다. 강연수의 확인에 답장하고 수사팀 파견을 누르면 현장팀 대화에 출동이 남고, 수색하는 도트 장면이 나온 뒤 결과를 보고받는다.
- 출동을 지시하면 답장 칸에 "현장 보고를 기다리는 중입니다."가 나온다. 잠시 뒤 방이 어두워지고 장면이 시작된다. 장면이 끝나면 방이 다시 밝아지고 현장 보고가 도착한다.
- 장면은 형사가 손전등을 들고 직접 찾는 눈높이로 나온다. 지도에서 고른 곳마다 배경과 살피는 자리가 다르고, 결과가 드러나기 전까지는 어디든 찾는 순서와 빠르기가 같다.
- 어두워질 때부터 장면이 끝날 때까지 Esc를 누르고 있으면 보고로 건너뛴다.
- 고른 곳에 시신이 있으면 장면 끝에서 비닐에 싸인 시신을 찾고, 출동 기록에 그때의 지도와 사진 세 장이 남는다. 그 뒤로 파견 위치는 바뀌지 않는다.

### 출동 전 번복 (CASE-18)

강연수가 근거를 물을 때와 출동시킬지 물을 때 "위치 다시 정하기"를 누르면 번복하는 답장을 남기고 지도로 돌아간다.

- 고른 후보는 그대로다. 출동 횟수는 줄지 않고 번복 횟수에 제한이 없다.
- 다시 파견하면 강연수가 근거를 또 묻지 않고 출동시킬지부터 묻는다.
- 출동을 지시한 뒤에는 번복할 수 없다.

### 헛걸음과 출동 기회 (CASE-09)

고른 곳에 시신이 없으면 아무것도 찾지 못하고 남은 출동 횟수가 하나 줄어든다.

- 수색하는 장면은 빈 바닥을 비추다 손전등을 내리는 것으로 끝난다.
- 기회가 남았으면 헛걸음 장면이 끝나는 즉시 시설 기록이나 큰 지도 핀에서 다른 후보를 고를 수 있다. 이때 남은 보고가 모두 표시되고 재수색 답장이 한 번 남는다. 출동은 따로 지시한다.
- 메신저에서 먼저 답장해도 사진 창이 열리고 다른 후보를 고를 수 있다.
- 두 번 틀리면 강연수의 통지 뒤 게임오버 창이 나온다. 다시 하기를 누르면 횟수와 수색한 기록이 처음으로 돌아가고 지도 대조부터 다시 한다. 퍼즐은 다시 풀지 않는다.

### 검안서와 외표 소견서 (CASE-10)

시신을 찾으면 한서진의 대화로 바뀌며 검안서와 외표 소견서를 함께 받는다. 한 번 수락하면 두 파일이 따로 저장되며 거절 단추는 없다. 한서진의 첫 소견서를 아직 받지 않았으면 그 소견서를 받은 뒤 검안서가 나온다.

- 검안서에는 성별 등 기본 사항과 사인 및 의견이 적힌다. 같은 검안 번호의 외표 소견서에는 감식반이 신체 부위별로 관찰한 내용이 적힌다.
- 치아와 쇄골로 나이대를, 굳은살과 시계 자국으로 주 사용 손을, 바늘땀 흔적으로 수술 자국을 알아낸다. 왼 무릎의 아물지 않은 상처는 수술과 무관하다. 손톱 밑 쇳가루는 직업을 좁히지만 사진과 합쳐야 하나로 정해진다.
- 한서진의 대화에서 받은 첨부를 열면 두 메모장이 함께 열리고 검안서가 앞에 보인다. 사건 기록에서는 각 파일을 따로 열 수 있다.

### 신원 확인 (CASE-11)

검안서를 받은 뒤 검색 결과에서 한 사람을 골라 "신원 확정"을 누른다.

- 틀리면 결과가 지워지고 다시 검색해야 한다. 고른 검색 값은 남고 횟수 제한은 없다.
- 맞으면 선택이 잠긴다. 접수 기록을 보내는 날이면 그 기록에 이름이 적힌다.

### 실종자 명단 검색 (CASE-13)

바탕 화면의 신원 확인 아이콘을 누르면 인계 중에도 창이 열린다. 인계 중에는 “메신저에서 업무 인계를 마치면 검색할 수 있습니다.”가 보인다. 인계가 끝나면 창을 다시 열지 않아도 직업(산출한 뒤), 나이대, 주 사용 손, 신체 특징, 성별의 값을 골라 실종자 스물네 명을 검색할 수 있다.

- 값을 네 개보다 적게 골랐거나 맞는 사람이 다섯 명보다 많으면 "해당하는 사람이 너무 많습니다", 맞는 사람이 없으면 "해당 없음"이 나온다. 사진이나 검안서 한쪽의 단서만으로는 결과가 나오지 않는다. 명단에는 여자가 여덟 명 있고 결과 줄에 성별이 나온다.
- 검안서를 받기 전에는 직업 줄에 "자료 대기 중"만 보인다. 받으면 그 자리에 "직업 산출" 단추가 나온다. 누르면 "실종자 명단 대조 중"이 나오고, 명단의 이름이 빠르게 바뀌며 직업 버튼이 왼쪽부터 하나씩 나타난다. 다 나오면 "직업 6건 확인"이 나온다. 하루에 한 번만 산출하고, 도중에 창을 닫으면 다음에 열 때 모두 나와 있다.
- 직업 버튼은 그날 명단에 있는 직업만 하나씩, 이름의 가나다순으로 여섯 개까지 나온다. 단서를 받아도 늘거나 줄지 않는다.
- 검색하는 동안 이름이 빠르게 바뀌다가 결과만 위에서부터 한 줄씩 멈춘다. 값을 바꾸면 지난 결과는 지워진다.
- 결과에서 사람을 누르면 비고가 보인다. 다섯 값을 모두 맞히면 네 명이 남고, 근무지는 사진으로, 수술한 무릎은 외표 소견서로 가린다.
- 창 오른쪽 위에 받은 사진이 축소판으로 보이고 고른 사진의 조사 글만 나온다. 고른 사진을 다시 누르면 사진 창에서 크게 열린다. 그 아래에는 검안서의 특징이 적힌다.

### 모니터 포인터 (CASE-26)

모니터 확대가 끝나 조작할 수 있고 도트 커서 그림 전체가 유리 안에 들어올 때만 전용 커서를 쓴다. 그림이 가장자리를 벗어나면 기본 커서로 돌아간다.

- 바탕 화면의 빈 곳과 창 제목 줄, 비활성 단추에는 화살표가 보인다. 빈 곳을 눌러 시작 메뉴를 닫을 때도 화살표를 유지한다.
- 아이콘과 시작 단추 등 활성 단추 위에서만 손가락이 보인다. 클릭해도 커서 색이 바뀌거나 파동이 생기지 않는다.
- 아이콘이나 창을 끌 때는 쥔 손, 편집할 수 있는 입력칸 위에서는 I자가 보인다.
- 수정체 파일을 받거나 메신저로 파일을 주고받는 동안에는 모래시계가 보인다. 이미 끌고 있는 동안에는 쥔 손을 유지한다.
- 모니터에서 나가기 시작하거나 유리 밖으로 이동하거나 설정 창을 열거나 게임이 포커스를 잃으면 원래 커서로 돌아간다.

### 여러 창 (CASE-22)

컴퓨터에서 사진, 메신저, 신원 확인과 문서 창을 함께 띄워 놓고 견줄 수 있다. 모니터 안의 기본 글자 크기는 최소 18이다. 창은 처음에 왼쪽 아이콘 열과 아래 작업 표시줄을 제외한 영역 중앙에 놓인다. 바탕 화면 프리팹도 중앙을 기준으로 1160×814 작업 영역을 표시한다.

- 새 창을 열면 먼저 연 창이 뒤에 남는다. 창을 누르면 앞으로 온다. 맨 앞 창만 제목 줄이 파랗고 나머지는 회색이다.
- 작업 표시줄에는 연 순서대로 일반 창은 폭 144, 메모장은 폭 102의 단추가 있다. 시작 단추, 열린 창 단추와 시계는 아래쪽 유리 가장자리와 작업 표시줄 위쪽 선 사이에 정렬한다. 누르면 그 창이 앞으로 오고, 이미 맨 앞이면 최소화된다. 닫기를 누르면 그 창만 닫힌다.
- 감식 소견서, 검안서, 외표 소견서는 각각 독립된 메모장으로 열린다. 대화 상대를 바꾸거나 메신저를 닫아도 남는다. 같은 파일을 누르면 읽던 위치 그대로 앞으로 온다. 제목줄의 닫기 단추나 Esc로 해당 메모장만 닫는다.
- 메모장은 제목 줄이 서로 어긋나도록 열리며 작업 표시줄에서 문서를 전환한다. 제목 줄의 최소화와 닫기는 단추 가장자리 바깥까지 누를 수 있다.
- 단축키는 맨 앞 창에만 듣는다. 파견 대화 중에도 다른 창을 볼 수 있고, 그동안 대화는 넘어가지 않으며 고른 후보도 바뀌지 않는다. 수색 결과가 나오면 메신저가 맨 앞에 온다.
- 새 사진을 받으면 사진 창이 맨 앞에 온다. 판독 중이 아닐 때 사진 창의 닫기는 그 창만 닫는다.
- 신원 확인 창을 연 채 검안서를 받으면 특징이 바로 적힌다. 신원을 확정하면 열어 둔 피해자 기록에도 이름이 적힌다.
- 인계와 이후 연락은 같은 메신저 창과 작업 단추를 사용한다. 인계 중에도 수사 사진과 신원 확인 아이콘은 각각 해당 창을 연다.

### 창 크기 바꾸기 (CASE-39)

창의 가장자리나 모서리를 끌면 잡은 쪽만 움직여 창 크기가 바뀐다. 잡을 수 있는 자리에서는 커서가 양쪽 화살표가 되고, 오른쪽 아래 모서리에는 빗금이 보인다.

- 기록 열람, 메모장, 메신저는 새 너비에 맞춰 글 줄을 다시 나누고, 높이만큼 더 많거나 적은 줄을 보인다. 메신저는 마지막 줄을 보고 있었으면 계속 마지막 줄을, 지난 대화를 읽고 있었으면 맨 위에 보이던 글을 그대로 보인다.
- 수사 사진, 신원 확인, 소지품은 가로세로 비율을 지키며 안의 그림과 글, 단추가 함께 커지고 작아진다. 제목 줄의 크기는 그대로다.
- 글을 읽을 수 있는 최소 크기보다 작아지지 않고, 화면과 작업 표시줄을 넘어 커지지 않는다.
- 바꾼 크기는 최소화하거나 닫았다 열어도 이번 플레이 동안 남는다. 저장해서 이어 하면 처음 크기로 돌아온다.

### 작업 표시줄의 스피커 (CASE-40)

작업 표시줄의 스피커를 누르면 바로 위에 음량 칸이 열리고, 다시 누르면 닫힌다.

- 세로 막대를 끌거나 막대의 한 자리를 누르면 게임 전체의 소리 크기가 10단계로 바로 바뀐다. 손을 떼면 바뀐 크기로 단추 소리가 한 번 난다.
- 음소거를 누르면 소리가 꺼지고 스피커 그림에 빨간 가위표가 붙는다. 다시 누르면 끄기 전 크기로 돌아온다.
- 설정 창의 전체 음량과 같은 값을 쓴다. 한쪽에서 바꾸면 다른 쪽에도 나타나고, 게임을 다시 켜도 남는다.
- 창이나 바탕 화면을 누르거나, 시작 메뉴를 열거나, Esc를 누르거나, 컴퓨터를 떠나면 음량 칸이 닫힌다.

### 받은 편지함 (CASE-41)

시작 메뉴의 받은 편지함은 다른 프로그램처럼 창으로 열린다. 위의 목록에서 편지를 고르면 아래에 본문이 나온다.

- 목록에는 보낸 사람, 제목, 받은 날짜가 있고 새로 온 편지가 맨 위에 온다. 창을 열면 맨 위의 편지가 골라져 있다.
- 읽지 않은 편지는 봉투가 닫혀 있고, 읽으면 봉투가 열린다. 시작 메뉴의 느낌표는 읽지 않은 편지가 있을 때만 뜬다.
- 편지는 날마다 아침에 들어와 있다. 지난 날의 편지는 읽은 것으로 남아 다음 날에도 다시 읽을 수 있다.
- 1일차에는 배당 통지와 전산실의 컴퓨터 사용 안내가 있고, 다음 날부터는 배당 통지가 한 통씩 온다.
- 목록은 다섯 통까지 보인다. 그보다 많으면 오래된 편지부터 보이지 않는다.

### 아이콘 옮기기 (CASE-23)

바탕 화면에는 메신저, 수사 사진, 신원 확인, 사건 기록을 위에서부터 한 열에 둔다. 시작 메뉴에는 사건 기록, 받은 편지함, 메신저만 있다. 아이콘을 끌면 따라오고, 놓으면 가까운 칸에 맞춰진다.

- 다른 아이콘이 있는 칸에 놓으면 원래 자리로 돌아간다. 화면 밖이나 작업 표시줄 밑으로는 나가지 않는다.
- 끌고 나서는 프로그램이 열리지 않는다. 한 번 클릭하면 열린다.
- 옮긴 자리는 이번 플레이 동안 유지된다. 화면 비율이 바뀌어 자리가 화면을 벗어나면 가까운 빈 칸으로 들어온다.

### 수사 단말 언어 전환 (CASE-27)

바탕 화면 아이콘 이름, 시작 메뉴, 작업 표시줄과 시계가 선택 언어를 따른다.

- 메신저, 사진과 지도, 신원 확인, 수신 문서에 현재 언어의 문구를 표시한다.
- 이전 대화의 발신자, 수신 글, 정해진 답장과 파일 내역도 현재 언어로 표시한다. 직접 입력한 글과 출동 당시 구역은 그대로 남는다.
- 언어를 바꿔도 받던 파일과 열어 둔 문서의 진행 상태를 유지한다. 이전 대화를 다시 표시할 때 수신 알림을 반복하지 않는다.

### 수사 진행에 따른 사건 시계 (CASE-32)

선택한 사건의 단계나 대사에 설정된 날짜와 시각에 맞춰 사건 시계가 바뀐다. 작업 표시줄과 책상 모니터에는 해당 시각이 표시되며 다음 변경 지점까지 시간이 흐르지 않는다.

- 첫 사진을 받으면 첫 판독 시각, 출동 명령을 보내면 파견 시각으로 바뀐다. 헛걸음과 재파견에서는 별도 시간 노드가 없으면 현재 시각을 유지한다.
- 시신을 찾으면 발견 시각으로, 검안서와 외표 소견서의 전송을 마치면 수신 시각으로 바뀐다. 사건을 바꾸면 해당 눈의 진행 시각이 보인다.
- 접수기록과 소포 조사기록을 보내는 날에는 두 문서에 사건 시작 일시가 나온다. 배당 메일에는 시작일이 나오고 검안서의 발견일은 이튿날 검안서를 받아도 시신을 발견한 날짜로 유지한다. 사망 추정 시각과 소지품에 적힌 시간은 별도 단서다.
- 대사에 시간 노드(EDITOR-30)를 연결하면 해당 갈래에서 첫 줄을 받거나 답장을 보낼 때 적용한다. 이미 지난 시각으로 돌아가지 않는다. 언어를 바꿔도 과거 대화는 당시 일시로 표시하고 직접 입력한 답장은 그대로 둔다.

### 새 연락 알림 (CASE-29)

메신저를 보고 있지 않을 때 동료의 연락이 오면 컴퓨터 화면 오른쪽 아래에 "한서진님이 메시지를 보냈습니다."처럼 보낸 사람을 알리는 작은 창이 올라온다.

- 알림을 누르면 메신저가 맨 앞에 열리고 그 사람의 대화가 보인다. 파일을 주고받는 중이면 끝난 뒤에 바뀐다. 닫기를 누르면 알림만 사라진다.
- 여러 줄을 이어서 보내도 한 번만 나오고, 잠시 뒤 저절로 내려간다. 첫 연락은 그날 새로 받은 사진 순서에 따라 동료마다 한 번씩 온다. 판독 중이거나 파일을 받거나 파견을 협의하는 동안에는 기다렸다가 대화를 열 수 있을 때 도착한다.
- 메신저를 맨 앞에서 보고 있으면 나오지 않는다.
- 읽지 않은 메시지의 수는 메신저 아이콘에 빨간 동그라미로 남는다. 파견 보고로 다른 대화를 열 수 없을 때는 해당 동료의 알림과 깜박임, 안 읽은 수를 숨긴다. 보고가 끝나면 안 읽은 수가 돌아오고, 메신저를 맨 앞에 두고 그 대화를 열어야 읽은 것이 된다.

### 판마다 받는 사진 (CASE-12)

한 판을 풀 때마다 사진이 한 장 온다. 지도 대조는 세 장을 모은 뒤 한다.

- 사진을 받으면 사진 창이 열리고 새 사진이 크게 보인다. 첫 번째와 두 번째 사진은 검색 없이 바로 다음 판독으로 넘어갈 수 있다.
- 아직 받지 않은 사진은 보이지 않는다.
- 끝난 뒤 처음부터 다시 풀 때는 사진 창을 열지 않고 다음 판으로 넘어간다.

### 마음의 소리 (CASE-19)

판을 풀면 렌즈가 어두워지고 받은 사진의 광경이 둥근 렌즈 안에 흐릿하게 떠올라 또렷해진다. 광경이 살짝 어두워지며 눈 주인의 그 순간 생각이 한 글자씩 나온다. 생각이 모두 한 번씩 나오면 광경 아래에 조사 글이 적힌다.

- 광경은 시야처럼 불규칙하게 조금씩 흔들리고 렌즈의 원은 움직이지 않는다. 마음의 소리는 원 안을 천천히 떠다니며 원 밖으로 나가지 않는다.
- 마음의 소리는 장면마다 둘 이상이다. 하나가 사라지면 다른 자리에서 다음 글이 떠오르고, 넘어갈 때까지 번갈아 나온다.
- 자동으로 넘어가지 않는다. Enter나 클릭 한 번에 남은 조사 글이 모두 보이고, 다시 누르면 넘어간다. Esc와 Tab은 바로 넘어간다.
- 넘어갈 때 둥근 가장자리가 벌어져 네모난 사진이 되고, 흔들림이 잦아들면서 사진 창의 큰 사진 자리로 옮겨 가며 컴퓨터 화면이 드러난다.
- 마음의 소리는 사진 창의 조사 글 아래에 붉은 글로 남는다.
- 끝난 뒤 다시 푸는 판에서는 나오지 않는다.
- 마음의 소리는 사정과 감정만 말한다. 장소, 직업, 수술, 가족처럼 답을 좁히는 말은 쓰지 않는다.

### 눈마다 따로 이어지는 수사 (CASE-30)

하루에 눈을 여러 개 맡는 날에는 한꺼번에 받아 원하는 순서로 오가며 푼다. 지금 달력의 1일차와 2일차는 눈이 하나고 3일차는 둘이다.

- 인계가 끝나면 수정체 파일이 눈의 수만큼 온다. 어느 것부터 열어도 된다.
- 고리 각도, 받은 사진, 고른 후보, 수색한 곳, 검색 값은 눈마다 따로 남는다. 다른 눈으로 옮겼다가 돌아와도 그대로다.
- 출동 기회는 눈마다 두 번이다. 한 눈에서 다 쓰면 게임오버고, 다시 하면 그 눈의 지도 대조부터 한다. 다른 눈의 진행은 남는다.
- 검안서와 외표 소견서, 소지품은 시신을 찾은 눈의 것만 온다. 파일 이름에 사건 번호가 붙고, 두 눈의 것을 나란히 띄울 수 있다.
- 이름을 확정한 사람은 다른 눈의 검색 결과에 "신원 확인됨"으로 나오고 고를 수 없다.
- 모든 눈의 이름을 확정해야 "오늘 업무 마치기"가 나온다.

### 수사할 눈 바꾸기 (CASE-31)

눈이 둘 이상인 날에는 메신저, 사진 창, 신원 확인 창, 기록 열람의 위쪽과 옵토그래퍼 렌즈 아래에 눈을 고르는 탭이 나온다.

- 탭에는 피해자 이름표와 "판독 중", "수색 중", "신원 확인 중", "완료" 가운데 하나가 적힌다.
- 한 곳에서 바꾸면 모든 창과 옵토그래퍼가 함께 바뀐다.
- 렌즈를 확대한 동안, 후보 검색, 명단 검색, 직업 산출, 파견 보고 중에는 탭이 흐려지고 바꿀 수 없다.
- 눈이 하나인 날에는 탭이 나오지 않는다.

### 읽기 전용 텍스트 문서 (CASE-14)

메모장 제목줄에 파일 이름이 나온다. 흰 문서에는 본문보다 큰 남색 제목이 있고 항목 이름과 값은 열에 맞춰 표시한다.

- 제목과 본문을 드래그해 선택하고 Ctrl+C를 누르면 서식 없이 글만 복사된다. 글자를 입력하거나 삭제하거나 붙여넣어도 내용은 바뀌지 않는다.
- 검안서는 기본 사항 뒤에 “사인과 의견”을 소제목과 여백으로 구분한다. 긴 글은 휠이나 오른쪽 세로 스크롤바로 읽는다. 닫은 파일을 다시 열면 첫 줄부터 보인다.
- 문서에는 증거 열기나 쪽 넘김 단추가 없다. 문서를 보며 Enter를 눌러도 판독으로 넘어가지 않는다. 수정체 파일을 열거나 책상에서 장비를 눌러 판독한다.

### 마지막 판의 분광과 굴절 (CASE-08)

지금 사건에서는 열리지 않는 판이다. 남겨 둔 여섯 번째 판에서 흰빛이 안쪽 삼각 프리즘을 통과하면 세 갈래로 나뉜다. 하늘색과 보라색은 양쪽 표적에 맞추고 노란빛은 가운데 고리의 화살표로 꺾는다. 빛이 가림막에 먼저 닿으면 그 자리에서 멈춘다. 세 색이 동시에 맞아야 판독이 끝나며 마지막 사진 세 장을 전송한다.

## 레거시

### 수색 범위 지정 (CASE-17)

지도에 원을 놓아 수사팀이 수색할 범위를 정했다. 후보 고르기(CASE-21)가 대신한다.

### 지도 조건 (CASE-20)

항목마다 조건을 하나씩 골라 구역을 줄였다. 플레이어가 조건으로 바꿔 생각해야 해서 어려웠고, 컴퓨터가 후보를 뽑는 후보 고르기(CASE-21)가 대신한다.

## 자세히

### 구성

- 사건 일시는 `CaseDay`의 사건 일시 항목 또는 [Text 편집기의 사건 시간](dialogue-editor.md)에서 정한다. 첫 두 사건은 2002년 1월 11일과 12일에 각각 09:00에 시작한다. 첫 판독 09:15, 파견 10:00, 시신 발견 10:30, 검안서 수신 11:00으로 설정했다. 날짜 서식은 Game 표의 `case.date`, `day2.case.date`, 시각 서식은 `case.desktop.clock`에 있다.

- `시작 메뉴` 프리팹에는 CASE-23의 세 항목만 둔다.

- 수사실의 바탕 화면은 `모니터 화면` 월드 캔버스에서 조작한다. `DesktopWorkspace`가 유리의 여백과 최소 작업 영역(1160×720)을 기준으로 창과 아이콘의 크기를 맞춘다. 광경과 보도 연출은 `수사관 컴퓨터`의 화면 캔버스에 둔다.
- 도트 커서는 투명 여백을 제외한 모든 불투명 픽셀을 실제 모니터 유리에 투영해 경계를 확인한다. 화면이나 유리 밖으로 한 픽셀이라도 나가면 기본 커서로 돌아간다.
- 렌즈 정면 기준의 `IrisScope`에서 확대 시간과 화면 점유율을 정한다. 카메라는 장비의 실제 렌즈 중심을 향해 움직이며 렌즈 그림과 드래그는 `IrisOverlay.Radius`를 공유한다.
- `OptographerStation`의 조리개 구동 설정에서 회전 시작 시점, 작동 시간, 회전 각도와 날이 열리는 시점을 조절한다. 광학부의 회전축은 렌즈 캔버스의 중심이다. 조리개가 판독 화면을 가릴 수 있도록 두 오브젝트를 같은 카메라 레이어에 두고 조리개를 캔버스보다 뒤에 그린다.
- 착석 카메라는 책상과 장비를 보여 준다. 전용 카메라가 그린 단말 화면을 모니터 모델의 유리 면에 입힌다. 바탕 화면과 작업 표시줄의 곡률은 모델에서만 가져오고 `CrtSurface`는 가장자리 밝기만 조절한다. 클릭, 드래그와 사진의 도착점은 같은 유리 삼각형과 UV를 기준으로 변환한다. 모니터의 두 번째 서브메시는 화면 전체를 쓰는 UV를 가진 유리다. CRT Camera와 유리 재질은 씬에서 같은 CrtDesktop 렌더 텍스처를 사용한다. 이전 씬에 유리 표시부가 없으면 클릭과 사진 도착점은 기존 월드 캔버스를 기준으로 계산한다.
- 수사실 UI는 `Assets/Prefabs/UI/Investigation/`에서 창별로 연다. `수사관 컴퓨터`에서 판독과 바탕 화면, 출동 장면과 게임오버 창을 묶고, `바탕 화면`에서 내부망, 기록 열람, 사진 뷰어, 신원 확인과 시작 메뉴를 배치한다. 씬에는 시스템과의 연결을 둔다. 창마다 있는 `DesktopWindow`가 제목 줄과 작업 단추를 맡고, 창의 처음 자리와 작업 표시줄의 `열린 창` 묶음은 `바탕 화면`에서 고친다.
- 사진과 조사 글, 작은 지도와 후보의 시설 기록은 `수사 사진 뷰어`, 큰 지도와 그 핀은 `수사 지도`에서 편집한다. 광경과 마음의 소리가 나오는 "떠오르는 기억"은 `수사관 컴퓨터`에 있다. `메신저창` 안의 `출동 보고`도 따로 연다.
- `시신 발견 장면`과 `헛걸음 장면`을 단독으로 열면 각 그림에서 한 프레임이 보인다. `수사관 컴퓨터` 안에서는 두 장면의 CanvasGroup 알파를 0으로 두고 자식 RawImage를 끈다. 출동 결과가 나오면 각 장면은 첫 프레임부터 재생된다. 장소 번호마다 쓸 그림과 소리, 어두워지고 밝아지는 시간은 두 프리팹의 `FoundCutscene`에서 정한다. 번호에 맞는 그림이 없으면 기본 그림을 쓴다. 후보를 더하거나 번호를 바꾸면 이 표도 맞춘다. 대사 뒤에 머무는 시간은 `출동 보고`의 `DispatchReport`에서 정한다.
- `Assets/Scenes/CoreLoop/Investigation.unity`는 독립 실행 씬이다. Unity에서 이 씬을 열고 재생하면 수사실에서 시작한다. 기본 빌드 시작 씬은 본편의 Title이다. `Assets/Arts/Investigation/`의 `Apartment`에 책상과 소품, `Opto`에 장비 메시와 재질, `Seoul`에 창밖 야경이 있다. 조명과 창문, 안개는 씬에 두며 환경과 장비 초점은 `Assets/Settings/`의 볼륨 프로파일에서 조절한다.
- 착석, 장비 근접, 모니터 근접, 렌즈 정면 위치를 씬에서 조절한다. 모니터와 렌즈는 실제 표시부의 크기에 맞춰 클릭 영역이 이동한다. 수사관 컴퓨터의 바탕 화면에는 메신저, 문서, 사진 창과 작업 표시줄이 있다. 수정체 수신 시간은 메신저창 프리팹의 CaseHandover에서 설정한다. 인계와 파견 대사는 `Game 표`에 있다.
- 시스템의 CaseMessageFeed에서 첫 수신 대기, 문장 사이 간격, 글자당 표시 시간과 입력 표시의 점 간격을 설정한다. 도착 알림은 소리 설정의 신호로 나고 전체 음량과 효과음 설정을 따른다([소리](sound.md) SND-48). 인계와 출동 협의는 내부망 창의 세로 ScrollRect와 CaseChatLog를 공유한다. 출동 보고의 입력 가림막은 내부망 창의 제목 줄 아래만 덮고, 대화 본문과 기록 이동 단추를 제외한다.
- 수사실의 픽셀 수와 명암은 `BureauDither.mat`, 장비와 확대 화면의 렌즈는 `Specimen.mat`, 사진은 `Optogram.mat`에서 조절한다. 사진은 216칸 격자에서 아홉 단계 명암을 사용한다. 판독문과 지도에는 사진 필터를 적용하지 않는다.
- `Assets/Fonts/CaseBody.asset`(조선굵은명조)이 수사실 화면의 모든 글에 쓰는 글꼴이고, 필요한 글자를 그때그때 굽는다. 굵게로 표시한 글(창 제목, 신문 제호와 기사 제목, 방송 제목, 시작 버튼)은 `CaseTitle.asset`(조선일보 로고체)으로 나온다. 조선굵은명조에 없는 문자는 `CaseChat.asset`이 보충한다.
- `Assets/Localization/Data/CaseClues.asset`가 단서와 결론 본문을 제공한다. 본문을 비운 사진 기록은 사진 창에 안내를 표시하지 않는다. 수집과 조합은 기록 전용 모드로 동작한다. 눈 퍼즐과 판 수, 사진의 중심, 확대 배율, 지도 좌표, 사진 묶음 수, 인계 답장 수는 하루 사건 에셋 `Assets/Data/CaseDay01.asset`에서 정하고, `Assets/Data/CaseCalendar.asset`이 오늘 사건을 고른다. 묶음 하나가 사진 세 장이므로 판 수는 묶음 수의 세 배로 맞춘다.
- 정답 구역, 출동 횟수, 실종자와 검색 값, 눈 주인은 `Assets/Data/IdentityCase01.asset`에 있고 글은 문자열 표 Game의 `case.person`, `case.roster`, `case.identity` 줄에 있다. 직업은 실종자마다 문구 key로 적고, 버튼은 명단에서 모은다. 검색 값 칸은 신원 확인 창에 미리 놓여 있다. 앞의 여섯 칸은 늘 직업이 쓰므로 직업은 여섯 가지까지 두고(넘으면 콘솔에 경고가 나온다), 다른 항목은 값을 더하면 칸도 같은 순서로 더한다. 명단을 바꾸면 검안서에서 아는 값(나이대, 주 사용 손, 신체 특징, 성별)만 맞는 사람이 결과 줄 수보다 많은지 확인한다. 적으면 직업을 몰라도 결과가 나온다. 검색 연출 시간과 직업 버튼이 나오는 시간은 신원 확인 창에서 조절한다. 메모장 글에 `<page>`를 넣으면 그 뒤의 첫 줄이 소제목이 된다. 검안서와 외표 소견서의 본문은 각각 `case.autopsy.body`와 `case.external.body`에 둔다. 항목의 값은 `<pos=110>`으로 줄을 맞춘다. 조사 글은 문자열 표 Game의 `case_lock.survey`, 마음의 소리는 `case_lock.voice` 줄이다(한 칸에 줄을 바꿔 여러 개를 쓴다). 마음의 소리가 나오는 화면은 수사관 컴퓨터 아래의 "떠오르는 기억"이고, 어두워지고 또렷해지는 시간과 글자 속도, 흔들리는 폭, 글이 떠다니는 폭, 광경의 어둡기를 조절한다.

- 하루에 눈을 여러 개 주려면 달력에 넣은 첫 사건의 "같은 날 함께 맡는 사건"에 나머지 `CaseDay`를 넣는다. 탭 자리는 세 개다. 인계 대사와 바탕 화면의 그날 글은 첫 사건의 것을 쓴다. `Assets/Data/CaseDayTrial.asset`은 1일차와 2일차를 묶은 시험용 날이고 달력에 넣지 않는다. 확인할 때만 `CaseCalendar`의 시험용 날 칸에 넣고 씬을 바로 재생한 뒤 비운다.
- 탭은 `눈 고르기` 프리팹 하나를 창마다 놓은 것이다. 렌즈 아래 탭은 씬의 `옵토그래퍼 렌즈 표시`에 있고 색만 장비에 맞춰 덮어썼다.

### 주의

- 같은 날의 사건은 저마다 자기 `IdentityCase`의 명단을 쓴다. 같은 사람은 이름 문구 key로 알아보므로, 명단을 함께 쓰게 하려면 두 에셋에 같은 key로 같은 사람을 넣는다.
- 메모장은 네 개, 소지품 창은 두 개까지 함께 뜬다. 눈이 셋이고 소지품도 셋이면 창을 더 놓는다.

- 강연수의 대화 기록은 첫 접속부터 실제 받은 줄과 보낸 답장만 쌓고, 판독을 시작해도 유지한다. 연락처 이름은 각 동료의 TextMeshProUGUI에 연결한다. 스크립트와 씬을 함께 바꿀 때는 컴파일이 끝난 뒤 저장된 씬을 다시 열어 연결을 확인한다.
- 컴퓨터 사진의 색상 채널에 사진 중심과 확대 비율을, 알파에 주사 진행률을 전달한다.

- 후보의 구역과 사진마다의 범위 조각(원, 부채꼴, 띠)은 `IdentityCase01.asset`에, 시설 이름과 기록은 문자열 표 Game의 `case.candidate` 줄에, 범위의 근거는 `case.range` 줄에 있다. 후보나 범위를 바꾸면 정답 구역이 후보에 있는지, 후보가 모두 범위 셋이 겹친 곳 안에 있는지, 틀린 후보마다 어긋나는 사진이 있는지, 구역이 지도의 강 그림에 맞는지 확인한다. 큰 지도와 작은 지도에 있는 "핀"도 그 구역으로 옮기고 `MapCandidates`의 핀 목록에 구역을 적는다. 핀이 없는 구역의 후보는 지도에 보이지 않는다. 강가의 띠는 지도 그림의 강과 양 끝을 맞춘다. 칠하는 시간과 지우는 시간, 멈추는 시간, 핀 간격, 범위의 색과 테두리는 "수사 지도"의 `MapCandidates`에서 조절한다. 검안서의 발견 장소도 함께 고친다.
- 시설 기록에 피해자의 직업을 그대로 쓰지 않는다. 신원 확인의 답이 미리 드러난다.
- "떠오르는 기억"은 바탕 화면과 장비 표시부보다 뒤 순서에 둔다. 앞에 두면 광경이 사진 창으로 옮겨 가는 동안 가려진다. 옮기는 시간은 사진 창의 주사 시간보다 길어야 끝에 사진이 튀지 않는다.
- 남겨 둔 사진 묶음에는 조사 글과 마음의 소리가 없다. 묶음 수를 늘리려면 그 묶음의 글부터 쓴다.
- 눈 주인은 명단의 순번으로 저장된다. 명단에서 사람을 빼거나 순서를 바꾸면 순번도 함께 고친다.
- 실종자를 고치면 네 값을 맞혔을 때 네 명이 남는지, 검안서의 세 값만으로는 다섯 명을 넘는지, 비고로 한 명만 가려지는지 다시 센다.
- TV 속보와 신문(`CaseBulletins`)은 씬에 남아 있지만 지금 사건에서는 재생하지 않는다.
- 수사관 컴퓨터의 출동 보도에서 장면별 유지 시간, 위치, 기울기, 확대율과 겹침 시간을 설정한다. `BulletinPrint.shader`와 News 계열 머티리얼에서 디더링, 종이와 TV 질감을 조절한다.

- 수사실 화면의 새 글은 `CaseBody.asset`으로 만들고, 제목 글꼴로 보일 글만 굵게로 표시한다. 두 글꼴 에셋에는 줄 높이를 글자 크기의 1.333배로 넣어 두었다. 글꼴 파일을 바꿔 다시 구우면 줄 높이도 다시 넣어야 여러 줄 글의 간격이 유지된다. 두 에셋은 재생 중 새 글자가 나오면 파일 내용이 바뀐다. 글꼴 파일은 약관(`Assets/Fonts/Chosun-LICENSE.txt`)에 따라 고치지 않고 쓴다.

### 코드 단서

| 기능 | 찾을 곳 |
|---|---|
| CASE-01 | `OptographerStation.MonitorHit`, `OptographerStation.UpdateHints`, `DeskSilhouette.Project`, `DeskHighlightSettings.ApplyStyle`, `DeskHint.SetStyle`, `DeskHint.Show`, `DeskHint.DrawParts`, `DeskProjection.SourcePixel`, `DeskHint.shader`, `GameInputManager.T`, `GameInputManager.r`, `GameInputManager.y`, `GameInputManager.E`, `GameInputManager.n`, `GameInputManager.t`, `GameInputManager.e`, `GameInputManager.r`, `GameInputManager.S`, `GameInputManager.c`, `GameInputManager.o`, `GameInputManager.p`, `GameInputManager.e`, `GameInputManager. `, `GameInputManager.T`, `GameInputManager.u`, `GameInputManager.r`, `GameInputManager.n`, `GameInputManager.L`, `GameInputManager.e`, `GameInputManager.f`, `GameInputManager.t`, `GameInputManager. `, `GameInputManager.T`, `GameInputManager.u`, `GameInputManager.r`, `GameInputManager.n`, `GameInputManager.R`, `GameInputManager.i`, `GameInputManager.g`, `GameInputManager.h`, `GameInputManager.t`, `GameInputManager.TryConsumeConfirm`, `OptographerStation.Update`, `OptographerStation.MoveView`, `OptographerAperture.Open`, `EvidencePuzzle.PrepareReading`, `OptographerStation.LensFraming`, `IrisScope.FollowApproach`, `CaseDesktop.AttachScreen`, `DesktopWorkspace.FitWorkspace`, `CrtSurface.ModifyMesh`, `CrtDisplay.Awake`, `CrtDisplay.TryPixel`, `CrtDisplay.ScreenPoint`, `CrtRaycaster.Raycast`, `CrtScrollRect.OnDrag`, `CrtScrollbar.OnDrag`, `MemoryGlimpse.PhotoPoint`, `EvidencePuzzle.EnterScope`, `IrisScope.Open`, `IrisScope.Advance`, `OptographerStation.ZoomLens`, `IrisOverlay.Radius`, `IrisOverlay.Beam`, `IrisDial.Advance`, `EvidencePuzzle.BoardPoint`, `IrisScan.shader` |
| CASE-02 | `CaseDesktop.RefreshReceived`, `CaseDesktop.OpenMonitor`, `DesktopWorkspace.FitWorkspace`, `DesktopTitleBar.KeepVisible`, `CaseMessageFeed.Enqueue`, `CaseMessageFeed.Reveal`, `EvidenceReader.Receive`, `CaseMessenger.ReceiveFirstContact`, `CaseMessenger.ReceiveLines`, `CaseMessenger.RefreshContacts`, `CaseMessenger.BlinkFirstContacts`, `CaseChatLog.Show` |
| CASE-03 | `GameInputManager.P`, `GameInputManager.r`, `GameInputManager.e`, `GameInputManager.v`, `GameInputManager.i`, `GameInputManager.o`, `GameInputManager.u`, `GameInputManager.s`, `GameInputManager.R`, `GameInputManager.e`, `GameInputManager.c`, `GameInputManager.o`, `GameInputManager.r`, `GameInputManager.d`, `GameInputManager.P`, `GameInputManager.r`, `GameInputManager.e`, `GameInputManager.s`, `GameInputManager.s`, `GameInputManager.e`, `GameInputManager.d`, `GameInputManager. `, `GameInputManager.N`, `GameInputManager.e`, `GameInputManager.x`, `GameInputManager.t`, `GameInputManager.R`, `GameInputManager.e`, `GameInputManager.c`, `GameInputManager.o`, `GameInputManager.r`, `GameInputManager.d`, `GameInputManager.P`, `GameInputManager.r`, `GameInputManager.e`, `GameInputManager.s`, `GameInputManager.s`, `GameInputManager.e`, `GameInputManager.d`, `EvidenceReader.Receive`, `EvidenceReader.Confirm`, `CaseDesktop.Close`, `CaseDesktop.OpenScope`, `OptographerStation.Resume` |
| CASE-04 | `EvidenceRoute.SelectPhoto`, `PhotoInvestigation.ToggleMap` |
| CASE-05 | `GameInputManager.P`, `GameInputManager.r`, `GameInputManager.e`, `GameInputManager.v`, `GameInputManager.i`, `GameInputManager.o`, `GameInputManager.u`, `GameInputManager.s`, `GameInputManager.C`, `GameInputManager.h`, `GameInputManager.a`, `GameInputManager.t`, `GameInputManager.P`, `GameInputManager.r`, `GameInputManager.e`, `GameInputManager.s`, `GameInputManager.s`, `GameInputManager.e`, `GameInputManager.d`, `CaseHandover.ReceivePage`, `CaseHandover.Advance` |
| CASE-06 | `PhotoInvestigation.CanContinue`, `PhotoInvestigation.Refresh` |
| CASE-07 | `GameInputManager.S`, `GameInputManager.k`, `GameInputManager.i`, `GameInputManager.p`, `GameInputManager.H`, `GameInputManager.e`, `GameInputManager.l`, `GameInputManager.d`, `DispatchReport.Advance`, `EvidenceReader.Search`, `FoundCutscene.Play` |
| CASE-08 | `IrisBeamStage.TraceBranch`, `IrisBeamStage.TraceExit`, `EvidencePuzzle.GuideRefraction` |
| CASE-09 | `DispatchReport.Conclude`, `DispatchReport.RetryFromMap`, `EvidenceReader.PrepareRetry`, `EvidenceReader.Reopen` |
| CASE-10 | `CaseMessenger.OfferAutopsy`, `CaseMessenger.CompleteTransfer`, `CaseMessenger.Receive`, `CaseFile.AttachmentName` |
| CASE-11 | `IdentityWindow.Submit`, `IdentityCase.IsOwner` |
| CASE-12 | `EvidenceReader.Receive`, `PhotoInvestigation.ReceivedIn` |
| CASE-13 | `IdentityWindow.Search`, `IdentityWindow.SelectPhoto`, `IdentityCase.Matches`, `IdentityCase.JobOptions`, `IdentityWindow.BeginMatch` |
| CASE-14 | `CaseNotepad.Read`, `CaseNotepad.FormatSection`, `CrtDocumentField.OnPointerDown`, `CrtDocumentField.OnDrag`, `CrtDocumentField.CopySelection`, `CaseDesktop.OpenProfile`, `CaseDesktop.RefreshReceived` |
| CASE-18 | `DispatchReport.Reconsider`, `EvidenceReader.Resume` |
| CASE-19 | `MemoryGlimpse.Play`, `MemoryGlimpse.Land`, `EvidencePuzzle.Glimpse` |
| CASE-21 | `MapCandidates.Search`, `MapCandidates.Choose`, `PhotoInvestigation.CandidateChanged`, `MapPin.Show`, `IdentityCase.RangeDepth` |
| CASE-22 | `GameInputManager.E`, `GameInputManager.s`, `GameInputManager.c`, `GameInputManager.a`, `GameInputManager.p`, `GameInputManager.e`, `GameInputManager.P`, `GameInputManager.r`, `GameInputManager.e`, `GameInputManager.s`, `GameInputManager.s`, `GameInputManager.e`, `GameInputManager.d`, `GameInputManager. `, `GameInputManager.T`, `GameInputManager.o`, `GameInputManager.g`, `GameInputManager.g`, `GameInputManager.l`, `GameInputManager.e`, `GameInputManager.P`, `GameInputManager.h`, `GameInputManager.o`, `GameInputManager.t`, `GameInputManager.o`, `GameInputManager.s`, `GameInputManager.P`, `GameInputManager.r`, `GameInputManager.e`, `GameInputManager.s`, `GameInputManager.s`, `GameInputManager.e`, `GameInputManager.d`, `CaseDesktop.OpenNotepad`, `CaseDesktop.Raise`, `CaseDesktop.Hide`, `DesktopWindow.SetFront`, `EvidenceReader.HideFiles` |
| CASE-23 | `DesktopIcon.OnEndDrag`, `DesktopIcon.BringInside` |
| CASE-39 | `DesktopResizer.OnDrag`, `DesktopResizer.CursorAt`, `CaseChatLog.Refit` |
| CASE-40 | `DesktopVolume.Toggle`, `CrtSlider.OnDrag`, `SoundVolume.ToggleMute` |
| CASE-41 | `MailWindow.Receive`, `CaseCalendar.DaysSoFar` |
| CASE-26 | `CrtPointer.ResolveShape`, `CrtCursorSet.Show` |
| CASE-27 | `CaseDesktop.RefreshDesktopLabels`, `CaseMessenger.RefreshLanguage`, `CaseChatLog.RefreshLanguage` |
| CASE-32 | `CaseSchedule.Resolve`, `EvidenceReader.AdvanceClock` |
| CASE-29 | `CaseMessenger.CanReceiveFirstContact`, `CaseMessenger.EndReport`, `MessageAlert.Show`, `MessageAlert.Tick`, `CaseMessenger.OpenThread`, `CaseMessenger.MarkRead` |
| CASE-30 | `CaseStates.Of`, `CaseFile.Name`, `CaseCalendar.SelectCase`, `EvidenceReader.Enter`, `IdentityWindow.IsTaken`, `CaseMessenger.Offer` |
| CASE-31 | `CaseSwitch.Select`, `CaseSwitch.StageOf`, `CaseTabs.Press` |
