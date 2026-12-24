---
columns:
  - key
  - context
  - maxlen
  - ko
  - en
  - ja
  - note
  - en_ok
  - ja_ok
  - ko_synced
---

## ui intro.skip

```dialogue
note: 인트로에서 키를 누르면 오른쪽 위에 나오는 건너뛰기 안내
```

Esc를 누르고 있으면 건너뜁니다

## ui layer.0

```dialogue
note: 미로 층 이름 (바깥부터 0)
```

층 1 · 바깥 — 보여주는 얼굴

## ui layer.1

층 2 · 숨긴 것 — 깜빡일 때마다 돈다

## ui layer.2

층 3 · 아무도 모르는 곳

## ui msg.locked_choice

```dialogue
note: ??? 선택지를 골랐을 때
```

결론을 내기에는 아직 단서가 부족한 것 같다.

## ui msg.already

이미 한 이야기다. {name|은/는} 다음 말을 기다리고 있다.

## ui msg.dilation_up

(동공이 조금 커졌다.)

## ui msg.dilation_down

(동공이 좁아졌다.)

## ui dialogue.back

```dialogue
note: 뒤로가기 기본 문구 (대화 CSV back 칸이 비었을 때)
```

다른 질문을 해볼까요?

## ui ui.ending_situation

```dialogue
note: 엔딩 situation이 비었을 때
```

{name}의 마음이 들린다.

## ui ui.locked_choice

```dialogue
note: 조건이 안 맞는 선택지
```

???

## ui ui.door_keys

```dialogue
note: 문 화면 조작 안내
```

A D  고르기   ·   Space  끼우기   ·   E  합치기   ·   Esc  물러나기

## ui hint.field

```dialogue
note: 필드 조작 안내
```

A D / ← →  이동   ·   Space  말 걸기 / 살펴보기

## ui hint.desk

```dialogue
note: 책상에 앉은 1인칭 상담실의 조작 안내
```

마우스  둘러보기   ·   클릭 / Space  고르기

## ui hint.text_next

Space  다음

## ui verb.talk

```dialogue
note: 필드에서 대상 위에 뜨는 행동 이름
```

이야기하기

## ui verb.gaze

눈을 마주하기

## ui verb.use

```dialogue
note: 기계눈 판독기 위에 뜨는 행동 이름
```

사용하기

## ui verb.previous

```dialogue
note: 판독기 왼쪽 단추 위에 뜨는 행동 이름
```

이전

## ui verb.next

```dialogue
note: 판독기 오른쪽 단추 위에 뜨는 행동 이름
```

다음

## ui verb.look_into

```dialogue
note: 판독기 창의 기계눈 위에 뜨는 행동 이름
```

들여다보기

## ui ui.choice

```dialogue
note: 선택지 번호와 글. {n}=번호, {text}=선택지 글
```

{n}. {text}

## ui ui.return_choice

```dialogue
note: 처음 이야기로 돌아가는 선택지
```

다른 이야기를 해볼까요?

## ui hint.interact

```dialogue
note: 필드에서 대상 위에 뜨는 안내. {verb}=행동 이름, {target}=대상 이름
```

Space  {verb} — {target}

## ui msg.return

```dialogue
note: 처음 이야기로 돌아갔을 때
```

화제를 돌렸다.

## ui label.log_title

```dialogue
note: 대화 기록 창 제목
```

대화 기록

## ui label.log_hint

```dialogue
note: 대화 기록 창 아래 조작 안내
```

L / Esc  닫기   ·   W S / ↑ ↓  스크롤

## ui label.situation_close

```dialogue
note: 가운데 상황 창 아래 닫기 안내
```

Space ▶ 닫기

## ui label.gameover_title

```dialogue
note: 실패 엔딩 뒤 게임오버 창 제목 (임시 문구)
```

상담 실패

## ui label.gameover_retry

```dialogue
note: 게임오버 창 버튼. 이 상담을 처음부터 다시 한다 (임시 문구)
```

다시 하기

## ui label.combine_pick

```dialogue
note: 조합 화면에서 두 번째 단서를 고르라는 안내
```

조합할 단서를 고르세요   (Esc 취소)

## ui holo.record_title

```dialogue
note: 모니터 프로그램 맨 위 이름
```

상담 기록

## ui holo.record_empty

```dialogue
note: 모니터 기록 목록에 기록도 구슬도 없을 때
```

아직 적은 기록이 없다.

## ui holo.need_record

```dialogue
note: 혼자 남아 기록을 다 쓰기 전에 모니터 말고 다른 행동을 하려 할 때 화면 아래에 잠깐 뜨는 안내
```

아직 할 일이 남았다.

## ui holo.saved

```dialogue
note: 모니터 프로그램 맨 위 오른쪽 저장 표시
```

저장됨

## ui holo.no_signal

```dialogue
note: 고장 난 모니터를 고치는 동안 신호가 잡히기 전에 화면 가운데에 잠깐 뜨는 글
```

신호 없음

## ui holo.key_close

```dialogue
note: 모니터 화면 아래 Esc 키 옆 안내
```

닫기

## ui holo.key_pick

```dialogue
note: 모니터 화면 아래 ← → 키 옆 안내 (기록을 쓰지 않을 때)
```

사람 고르기

## ui holo.summary

```dialogue
note: 모니터 얼굴 사진 아래 요약. {consults}=상담 수 (진행 중 포함) {records}=다 쓴 기록 수
```

상담 {consults}회 · 기록 {records}건

## ui holo.records_label

```dialogue
note: 모니터 기본 정보 아래 기록 목록 머리글. 옆에 기록 수가 붙는다
```

기록

## ui holo.slot_title

```dialogue
note: 모니터 기록 목록의 상담 칸 머리말. {n}=몇 번째 상담
```

{n}회 상담

## ui holo.in_progress

```dialogue
note: 모니터 기록 목록에서 구슬만 생기고 아직 쓰지 않은 상담 칸
```

진행 중

## ui holo.writing

```dialogue
note: 모니터 쓰는 칸 머리말 오른쪽
```

작성 중

## ui holo.typed_done

```dialogue
note: 모니터 쓰는 칸 머리말 오른쪽. 끝 글자까지 쓰고 저장하기 전
```

작성 끝

## ui holo.saving

```dialogue
note: 모니터 쓰는 칸 머리말 오른쪽. 다 쓰고 저장을 누른 뒤 잠깐
```

저장 중

## ui holo.slot_done

```dialogue
note: 모니터 기록 목록에서 다 쓴 상담 칸
```

기록 완료

## ui holo.slot_failed

```dialogue
note: 모니터 기록 목록에서 실패로 끝난 상담 칸
```

상담 실패

## ui holo.char_count

```dialogue
note: 모니터 쓰는 칸 오른쪽 아래 글자 수. {written}=쓴 글자 수 {limit}=칸의 글자 수 한도
```

{written} / {limit}자

## ui holo.app_notepad

```dialogue
note: 모니터 바탕화면 아이콘과 메모장 창 제목
```

메모장

## ui holo.app_trash

```dialogue
note: 모니터 바탕화면 아이콘과 휴지통 창 제목
```

휴지통

## ui holo.trash_empty

```dialogue
note: 모니터 휴지통 창 가운데 글
```

휴지통이 비어 있습니다.

## ui holo.app_manual

```dialogue
note: 모니터 바탕화면 아이콘과 상담 메뉴얼 창 제목
```

상담 메뉴얼

## ui holo.manual_body

```dialogue
note: (임시) 모니터 상담 메뉴얼 문서 본문. 정해진 설정만 쓴 임시 글. 한 줄에 하나이고 \n은 빈 줄을 하나 더 넣는다
```

1. 상담사의 역할

상담사는 승선자의 정신 관리를 맡는다.

상담사는 평소 상담실의 개인 수면장치에서 잠들어 있다.\n

2. 상담사가 깨어나는 때

관리자 한 명에게 스스로 관리할 수 없을 만큼 심한 회로 오류가 생기면 상담사가 깨어난다.\n

3. 상담 뒤

상담이 끝나면 상담 기록 프로그램에 그 상담의 기록을 남긴다.

## ui holo.call

```dialogue
note: 모니터 상담 기록 창의 관리자 화면 버튼. 누르면 그 관리자를 상담에 부른다
```

상담 호출

## ui holo.calling

```dialogue
note: 상담 호출 버튼을 누른 뒤 잠깐
```

호출 중…

## ui holo.no_answer

```dialogue
note: 상담 호출 버튼을 누르고 호출 중이 지났는데 그 관리자의 상담 씬이 아직 없을 때
```

응답 없음

## ui holo.called

```dialogue
note: 상담 호출 버튼을 누르고 호출 중이 지난 뒤. 곧 그 관리자의 상담 씬으로 넘어간다
```

호출함

## ui case.computer

내 컴퓨터

## ui case.computer.body

특별수사본부   /   수사관 전용 단말기\n\n로컬 디스크 (C:)     시스템\n증거 보관소 (D:)     읽기 전용\n\n연결된 장치    홍채 판독기 01

## ui case.files

사건 기록

## ui case.files.body

받은 사건 기록이 없습니다.\n\n강연수 수사관의 업무 인계를 확인하십시오.

## ui case.network

네트워크 환경

## ui case.network.body

특별수사본부 내부망\n\n증거 보관소에 연결되었습니다.\n외부 네트워크로의 접속은 제한됩니다.

## ui case.bin

휴지통

## ui case.bin.body

휴지통이 비어 있습니다.

## ui case.mail

받은 편지함

## ui case.mail.body

보낸 사람    특별수사본부 상황실\n제목           신규 배당 통지    /    2002년 1월 11일\n\n담당 수사관에게 사건을 배당했습니다.\n내부망 메신저에서 강연수 수사관의 인계를 받으십시오.\n접수한 자료는 본부 밖으로 반출할 수 없습니다.

## ui case.analysis

증거 분석

## ui case.link

표적 연결 완료   /   컴퓨터로 자동 전송 중

## ui case.open

증거 열기

## ui case.start

시작

## ui case.guide

W/S 선택   A/D 회전   R 초기화   Esc 닫기

## ui case.one

0 / 2    A · D로 빛을 하늘색 표적에 맞추세요.

## ui case.two

눈물 프리즘으로 같은 색 표적을 맞추세요.

## ui case.three

굴절 벽으로 세 표적에 빛을 보내세요.

## ui case.end

판독 완료   /   사진 기록 열람 가능

## ui case.net

내부망 메신저

## ui case.recover

수신 완료   /   수사 기록에 자동 저장됨

## ui case.combine

동선 대조   /   수색 지점 확인

## ui case.field

이정우

## ui case.field.hello

소포 조사 기록을 송부합니다.

## ui case.field.file

소포_조사기록.txt

## ui case.field.body

[강력 2팀]   소포 접수 조사\n\n접수      2002. 1. 11. 오전\n발신인    기재 없음\n지문      검출되지 않음\n\n보낸 장소를 특정하지 못함.

## ui case.field.ok

파일 받았습니다. 현장에서 확인하겠습니다.

## ui case.lab

한서진

## ui case.lab.hello

수정체 스캔을 마쳤습니다.

## ui case.lab.file

감식_소견서.txt

## ui case.lab.body

[현장 감식반]   사건 03-1111\n\n소포에 든 사람의 눈. 수정체 스캔 완료.\n유전자 확보. 일치하는 기록 없음.\n\n시신이 발견되면 대조할 예정.

## ui case.lab.ok

수신했습니다. 감식 자료와 대조해 볼게요.

## ui case.online

님과 대화 중   (온라인)

## ui case.ready

경찰 내부망에 연결되었습니다.

## ui case.saved

파일 받음

## ui case.sent

파일 보냄

## ui case.done

전송 완료

## ui case.view

열기

## ui case.retry

다시 요청

## ui case.accept

받기

## ui case.refused

수신 거절

## ui case.receiving

수신 중

## ui case.sending

전송 중

## ui case.me

나

## ui case.to

파일 보내기   /   받는 사람

## ui case.notepad

받은 파일   -   메모장

## ui case.field.site

파견된 수사팀에 분석 내용을 공유했습니다.

## ui case.lab.site

수색 지점 확인했습니다. 감식반도 출동합니다.

## ui case.report

사진

## ui case.save

계속    [ SPACE ]

## ui case.match

조각 대조

## ui case.sources

동선 복원

## ui case.join

동선 조합    [ SPACE ]

## ui case.result

경로

## ui case.route

지도

## ui case.notes

본문

## ui case.brief.connect

특별수사본부 내부망   /   보안 접속

## ui case.brief.line0

특별수사본부 강연수입니다.\n오늘 발령받으신 수사관 맞습니까?

## ui case.brief.reply0

네. 오늘부터 근무합니다.

## ui case.brief.line1

오늘 아침 본부로 소포가 왔습니다.\n사람 눈이 들어 있었습니다.

## ui case.brief.reply1

보낸 사람은요?

## ui case.brief.line2

까마귀입니다.\n사람을 죽이고 두 눈을 파내는 연쇄살인범입니다.

## ui case.brief.reply2

시신은 어디 있습니까?

## ui case.brief.line3

아직 못 찾았습니다.\n누구의 눈인지도 모릅니다.

## ui case.brief.reply3

눈밖에 없는 거군요.

## ui case.brief.line4

옵토그래퍼로 그 눈이 본 것을 판독하십시오.\n사진 세 장이 복원됩니다.\n시신이 있을 곳을 찾아 주십시오.

## ui case.brief.reply4

수정체 데이터 보내 주십시오.

## ui case.brief.line5

접수 기록과 수정체 파일을 보냅니다.\n파일을 열면 판독이 시작됩니다.

## ui case.brief.file

03-1111_수정체_01.opt

## ui case.brief.send

보내기

## ui case.brief.enter

Enter   답장 보내기

## ui case.brief.next

다음

## ui case.brief.history

이전 대화 열람 중

## ui case.brief.open

Enter   수정체 판독 시작

## ui case.brief.second

1 / 2    W · S로 다른 고리를 고르세요.

## ui case.brief.aim

1 / 2    A · D로 남은 빛을 표적에 맞추세요.

## ui case.brief.wall

0 / 2    빨간 벽에 차단됨. W · S로 고리를 변경하세요.

## ui case.brief.target

수정체 01   /   옵토그래퍼로 열기

## ui case.brief

강연수

## ui case.brief.ok

자료 수신했습니다. 사건 기록에 첨부하겠습니다.

## ui case.brief.site

출동 기록 확인했습니다. 현장팀과 대조하겠습니다.

## ui case.brief.body

특별수사본부   /   사건 03-1111\n\n까마귀가 보낸 눈    수정체 01\n세 단계의 판독이 필요합니다.\n한 단계마다 사진 한 장이 자동으로 전송됩니다.

## ui case.closeResult

닫기    [ SPACE ]

## ui case.photos

수사 사진 뷰어

## ui case.noPhoto

저장된 사진이 없습니다.

## ui case.archive

수사 기록  /  사진 열람

## ui case.photoKeys

A / D   기록 전환     ·     축소 사진 클릭   확대

## ui case.zoom

2배 확대

## ui case.fit

원래 크기

## ui case.mapCompare

지도 확대

## ui case.backPhotos

사진 보기

## ui case.unknown

위치 미상

## ui case.searching

지도 대조 중

## ui case.fixed

위치 확인

## ui case.confirmSite

위치 확정    [ Space ]

## ui case.chooseSite

지점을 선택하세요

## ui case.retrySite

사진 판독과 지점이 맞지 않습니다.\n선택한 특징과 위치를 확인하세요.

## ui case_ticket.place

동부교 P39

## ui case_ticket.found

건널목에서 두 굴뚝이 보이는 곳은\n동부교 북단 P39 지점이다.

## ui case_gate.place

T3 출입구

## ui case_gate.found

송전선 아래 화차가 들어가는 곳은\n비축기지 3번 탱크 입구다.

## ui case_lock.place

정비동 탈의실

## ui case_lock.found

배를 들어 올리는 설비와 가스통.\n선박 정비동의 탈의실이다.

## ui case.point0

북부 철교

## ui case.point0.body

화물선이 지나가는 철도 교량.\n북쪽에는 아치형 교각이 있다.

## ui case.point1

동부교 P39

## ui case.point1.body

건널목과 발전소 사이의 강변이다.\nV자 교각 위로 굴뚝 두 기가 보인다.

## ui case.point2

서문 부두

## ui case.point2.body

선착장 입구 옆으로 화물선이 지난다.\n창고가 발전소 쪽 시야를 가린다.

## ui case.point3

T3 출입구

## ui case.point3.body

송전선 아래로 이어지는 인입선.\n위험물 운반 화차만 출입한다.

## ui case.point4

T3 차고

## ui case.point4.body

버스 차고의 세 번째 정차 구역.\n방송 중계탑이 서 있다.

## ui case.point5

남부 기지

## ui case.point5.body

지하 저장고 옆의 화차 대기선.\n진입로에 T8 표식이 있다.

## ui case.point6

본관 휴게실

## ui case.point6.body

직원 휴게실과 차량 수리 구역.\n차량용 리프트 두 대가 있다.

## ui case.point7

자재 창고

## ui case.point7.body

선박 부품과 인양 장비를 보관한다.\n화기 사용과 가스 반입은 금지된다.

## ui case.point8

정비동 탈의실

## ui case.point8.body

선박을 인양해 용접하는 작업장.\n긴 의자가 있는 탈의실이 붙어 있다.

## ui case.counts

받은 사진 {0}/{1}  |  {2}  |  지점 {3}  |  남은 출동 {4}회

## ui case.teamCounts

받은 사진 {0}/{1}    |    {2}    |    출동 {3}

## ui case.undecided

미정

## ui case.dispatched

{0} 구역에서 시신을 찾았습니다.

## ui case.nextGroup

다음 판독  [ Space ]

## ui case.confirmDispatch

{1} 구역에 수사팀을 보낼까요?\n판독 범위 {0}장이 겹친 곳입니다.

## ui case.dispatch

수사팀 파견

## ui case.sendTeam

수사팀 파견

## ui case.order

{0} 구역으로 출동 바랍니다.

## ui case.acknowledge

{0} 구역 확인. 수사팀이 출동합니다.

## ui case.operation.report

사진 3장 대조 완료. 시신이 있을 곳은 화봉동 {0}입니다.

## ui case.operation.check

화봉동 {0} 구역 확인했습니다.\n그곳을 지목한 근거는 뭡니까?

## ui case.operation.agree

사진에서 알아낸 조건에 모두 맞는 구역입니다.

## ui case.operation.standby

현장팀이 대기 중입니다.\n{0} 구역으로 출동시킬까요?

## ui case.operation.order

{0} 구역으로 수사팀 출동 요청합니다.

## ui case.operation.reconsider

잠시만요. 위치를 다시 확인하겠습니다.

## ui case.operation.sent

{0} 구역에 출동 지시했습니다.\n현장 보고가 들어오는 대로 연락하겠습니다.

## ui case.operation.waiting

현장 보고를 기다리는 중입니다.

## ui case.operation.sentLabel

출동 중

## ui case.operation.missed

지난 11일 밤 용의자가 포위망을 벗어났습니다.

## ui case.operation.missing

방금 새 사건이 접수됐습니다.\n화봉동에서 여대생 한 명이 실종됐습니다.

## ui case.operation.relation

두 사건의 연관성이 확인됐습니까?

## ui case.operation.link

아직 단정할 수 없습니다.\n최종 목격지는 {0} 인근 건널목입니다.

## ui case.operation.request

실종자 인적 사항과 목격 진술을 요청합니다.

## ui case.operation.answer

확보하는 대로 전송하겠습니다.\n기존 피해자들의 동선과 대조하십시오.

## ui case.operation.send

보내기

## ui case.operation.deploy

수사팀 파견

## ui case.operation.before

사건 03-1111     /     현장 출동 협의

## ui case.operation.after

화봉동 여대생 실종 사건    /    신규 연락

## ui case.profile

03-1111_접수기록.txt

## ui case.profile.body

까마귀 사건     /     특별수사본부    03-1111\n\n접수    2002. 1. 11. 오전. 본부로 온 소포.\n내용    사람의 눈.\n주인    신원 미상.\n시신    발견되지 않음.

## ui case.invite

강연수 님이 대화를 요청했습니다.

## ui case.typing

강연수 님이 입력 중입니다...

## ui case.victim

피해자 01    판독 {0}/{1}

## ui case.continuePlate

판독 완료    /    다음 고리 연결 중

## ui case.cross

빨간 벽을 피해 세 빛을 표적에 맞추세요.

## ui case.spectrum

프리즘을 맞추고 가운데 고리의 벽을 피하세요.

## ui case.refract

흰빛을 안쪽 프리즘에 맞춰 세 갈래로 나누세요.

## ui case.refract.sides

하늘색과 보라색 빛을 같은 색 표적에 맞추세요.

## ui case.refract.turn

가운데 고리의 화살표로 노란빛을 꺾으세요.

## ui case.operation.found

{0}에서 시신을 찾았습니다.\n두 눈이 없습니다. 감식반이 검안서를 보낼 겁니다.

## ui case.operation.autopsy

검안서를 기다리겠습니다.

## ui case.operation.empty

{0}에는 아무것도 없었습니다.\n사진을 다시 봐 주십시오.

## ui case.operation.retry

사진을 다시 대조하겠습니다.

## ui case.operation.photos

사진 열기

## ui case.operation.removed

근거 없는 출동이 두 번입니다.\n이 사건에서 손을 떼십시오.

## ui case.autopsy.hello

검안서를 보냅니다.\n신원 확인 창에서 실종자 명단과 대조해 주십시오.

## ui case.autopsy.file

검안서.txt

## ui case.autopsy.body

시 체 검 안 서<pos=365>제 03-1111 호\n\n성명<pos=110>미상<pos=300>성별<pos=390>남\n발견 일시<pos=110>2002. 1. 11.\n발견 장소<pos=110>화봉동 B7 구역\n신장<pos=110>172cm<pos=300>체중<pos=390>68kg\n혈액형<pos=110>O형\n유전자<pos=110>본부에 도착한 눈과 일치\n작성<pos=110>현장 감식반 한서진<page>외표 소견\n머리<pos=110>두 눈 적출됨. 절단면이 고르고 매끈함.\n치아<pos=110>마모 정도로 본 나이 28~36세.\n쇄골<pos=110>안쪽 끝이 완전히 붙음.\n<pos=110>서른 무렵에 끝나는 변화임.\n왼손<pos=110>엄지와 검지 안쪽에 두꺼운 굳은살.\n오른손<pos=110>굳은살 거의 없음. 손목에 시계를 찬 자국.\n손톱<pos=110>양손 모두 밑에 검은 쇳가루가 끼어 있음.\n오른 무릎<pos=110>세로 8cm 흔적.\n<pos=110>바늘땀 간격이 일정함. 색이 옅음.\n왼 무릎<pos=110>쓸린 상처. 아물지 않음.<page>사인과 의견\n\n사망 추정<pos=110>2002. 1. 9. 밤 ~ 1. 10. 새벽\n사인<pos=110>끈에 의한 목 졸림\n손목<pos=110>양쪽에 묶였던 자국\n의견<pos=110>타살. 신원을 알 만한 소지품 없음.\n<pos=110>실종자 명단과 대조 바람.

## ui case.identity

신원 확인

## ui case.identity.guide

사진과 검안서에서 알아낸 값으로 명단을 검색하세요.

## ui case.identity.wrong

신원이 일치하지 않습니다. 명단을 다시 검색하세요.

## ui case.identity.done

신원이 확인되었습니다.   {0}

## ui case.date

2002년 1월 11일

## ui day2.case.date

2002년 1월 12일

## ui case.identity.record

추가    시신 발견. 신원은 {0}.

## ui case.identity.body0

남성, 치아 28~36세, 쇄골 붙음

## ui case.identity.body1

왼손 굳은살

## ui case.identity.body2

오른 손목 시계 자국

## ui case.identity.handover

메신저에서 업무 인계를 마치면 검색할 수 있습니다.

## ui case.identity.start

검색 조건을 고르고 검색을 누르세요.

## ui case.identity.jobWait

자료 대기 중

## ui case.identity.matching

실종자 명단 대조 중

## ui case.identity.jobs

직업 {0}건 확인

## ui case.identity.many

해당하는 사람이 너무 많습니다.

## ui case.identity.none

해당 없음

## ui case.identity.noPhoto

받은 사진 없음

## ui case.identity.noAutopsy

검안서 없음

## ui case.identity.person

{0}    {1} · {2}세 · {3}

## ui case.roster.job0

용접공

## ui case.roster.job1

도장공

## ui case.roster.job2

정비사

## ui case.roster.job3

배관공

## ui case.roster.job4

운전기사

## ui case.roster.job5

교사

## ui case.roster.age0

20대

## ui case.roster.age1

30대

## ui case.roster.age2

40대

## ui case.roster.age3

50대 이상

## ui case.roster.hand0

왼손

## ui case.roster.hand1

오른손

## ui case.roster.feature0

수술 자국

## ui case.roster.feature1

흉터

## ui case.roster.feature2

손가락 결손

## ui case.roster.feature3

문신

## ui case.roster.gender0

남

## ui case.roster.gender1

여

## ui case.person0

강도현

## ui case.person0.note

건설 현장 근무. 혼자 살았다. 집주인이 신고함.

## ui case.person1

권태식

## ui case.person1.note

화물차를 몬다. 팔에 문신이 있다. 아내가 신고함.

## ui case.person2

김상우

## ui case.person2.note

건설 현장 근무. 오른 무릎을 수술했다. 누나가 신고함.

## ui case.person3

노재훈

## ui case.person3.note

자동차 정비소 근무. 오른 무릎을 수술했다. 여동생이 신고함.

## ui case.person4

류지현

## ui case.person4.note

중학교 근무. 등에 문신이 있다. 어머니가 신고함.

## ui case.person5

문경수

## ui case.person5.note

조선소 근무. 정년을 앞두고 있었다. 아내가 신고함.

## ui case.person6

박진수

## ui case.person6.note

조선소 근무. 어깨를 수술했다. 어머니가 신고함.

## ui case.person7

배성철

## ui case.person7.note

조선소 근무. 오른 무릎을 수술했다. 아들이 신고함.

## ui case.person8

백승우

## ui case.person8.note

건설 현장 근무. 어깨에 문신이 있다. 친구가 신고함.

## ui case.person9

서동만

## ui case.person9.note

조선소에서 배 인양기를 몬다. 딸이 신고함.

## ui case.person10

송미영

## ui case.person10.note

조선소 근무. 왼 무릎을 수술했다. 딸이 신고함.

## ui case.person11

신동혁

## ui case.person11.note

조선소 근무. 이마를 꿰맸다. 형이 신고함.

## ui case.person12

오병희

## ui case.person12.note

버스 차고지 근무. 오른 무릎을 수술했다. 남편이 신고함.

## ui case.person13

유지민

## ui case.person13.note

철공소 근무. 팔에 덴 자국이 있다. 어머니가 신고함.

## ui case.person14

윤태호

## ui case.person14.note

조선소 근무. 재작년에 오른 무릎을 수술했다. 아내가 신고함.

## ui case.person15

이주연

## ui case.person15.note

학원에서 수학을 가르친다. 오른 무릎을 수술했다. 아버지가 신고함.

## ui case.person16

임정호

## ui case.person16.note

조선소 근무. 목에 덴 자국이 있다. 아내가 신고함.

## ui case.person17

장민석

## ui case.person17.note

조선소 근무. 왼 무릎을 수술했다. 어머니가 신고함.

## ui case.person18

정해숙

## ui case.person18.note

조선소에서 엔진을 고친다. 아들이 신고함.

## ui case.person19

조성균

## ui case.person19.note

건설 현장 근무. 왼 무릎을 수술했다. 아내가 신고함.

## ui case.person20

최영길

## ui case.person20.note

조선소 근무. 맹장을 수술했다. 형이 신고함.

## ui case.person21

한기숙

## ui case.person21.note

택시를 몬다. 동료가 신고함.

## ui case.person22

허준영

## ui case.person22.note

자동차 정비소 근무. 아버지가 신고함.

## ui case.person23

황인경

## ui case.person23.note

건설 현장 근무. 허리를 수술했다. 남편이 신고함.

## ui case.identity.pick

이 사람이 맞으면 신원 확정을 누르세요.

## ui case.identity.wait

검안서를 받아야 신원을 확정할 수 있습니다.

## ui case.identity.body3

오른 무릎 바늘땀 흔적

## ui case.identity.body4

손톱 밑 쇳가루

## ui case.expandHint

화봉동 관할도    /    지도를 눌러 확대

## ui case.mapTitle

화봉동 관할도    /    후보 대조

## ui case.readOnly

출동이 끝난 사건입니다. 판독 기록을 열람할 수 있습니다.

## ui case.unreadChat

새 메시지 {0}  ▼

## ui case.latest

최신 대화  ▼

## ui case.chatProgress

업무 인계

## ui case.chatReceiving

수신 중

## ui case.chatWaiting

Enter   전체 보기

## ui case.chatTyping

{0} 님이 입력 중입니다...

## ui case.chatCount

{0}   ({1})

## ui case.remaining

후보 {0}곳

## ui case.survey

사진 {0:00}    /    조사 기록

## ui case.openPhoto

오른쪽 사진을 누르면 크게 보입니다.

## ui case_lock.survey0

긴 의자가 줄지어 있다.\n교대 종이 울리자 발소리가 한꺼번에 몰려온다.

## ui case_lock.survey1

굵은 줄이 팽팽하게 당겨진다.\n바닥이 젖어 있고 비린내가 난다.

## ui case_lock.survey2

압력계 바늘이 떨린다.\n옆에 그을린 장갑이 놓여 있다.

## ui case_lock.voice0

오늘만 하면 쉰다.\n조금만 더 앉아 있자.

## ui case_lock.voice1

다들 갔나. 왜 이렇게 조용하지.\n방금 발소리였는데.

## ui case_lock.voice2

누구세요?\n여긴 직원만 들어오는 데인데.

## ui case.glimpse.skip

Enter   모두 보기

## ui case.glimpse.open

Enter   사진 열기

## ui case.matching

컴퓨터 대조 결과    /    사진이 더 필요합니다

## ui case.candidates

컴퓨터 대조 결과    /    한 곳을 고르세요

## ui case.chooseCandidate

후보 선택 필요

## ui case.searched

수색함

## ui case.candidate0

화봉 수산물 창고

## ui case.candidate0.record

2교대, 45명  /  하역, 냉동 보관

## ui case.candidate1

강변 보트 수리점

## ui case.candidate1.record

주간, 2명  /  선체 수리, 가스 절단

## ui case.candidate2

화봉 차량 정비소

## ui case.candidate2.record

3교대, 80명  /  차체 인양, 가스 절단

## ui case.candidate3

화봉 선박 정비소

## ui case.candidate3.record

3교대, 60명  /  선체 인양, 가스 절단

## ui case.candidate4

강변 유람선 선착장

## ui case.candidate4.record

2교대, 30명  /  승객 수송, 배 보관

## ui case.candidate5

대성 폐선 해체장

## ui case.candidate5.record

작년 폐업, 0명  /  선체 인양, 가스 절단

## ui case.notSearched

후보 검색 전

## ui case.range0

```dialogue
note: 후보 검색에서 사진마다 칠하는 범위의 근거
```

사진 01    /    공장 지대

## ui case.range1

사진 02    /    강가

## ui case.range2

사진 03    /    산업용 가스 배달 구역

## ui case.search

후보 검색  [ Space ]

## ui case.searchProgress

검색 중   {0}%

## ui case.matchReady

사진 세 장    /    후보 검색을 누르세요

## ui case.matchRunning

검색 중    /    사진과 맞는 곳을 찾고 있습니다

## ui case.belongings

소지품

## ui case.belongings.file

소지품.txt

## ui case.belongings.front

앞면 보기

## ui case.belongings.back

뒷면 보기

## ui day2.case.belongings.hello

외투를 다시 살폈습니다.\n주머니에 구멍이 나 있습니다.\n안감 속에서 물건 네 개가 나왔습니다.\n사진으로 보냅니다.

## ui day2.case.belongings.body

찢어진 시간표\n연고\n식권\n케이크 교환권

## ui day2.case.belonging0

찢어진 시간표

## ui day2.case.belonging0.front

05:10  07:05  09:00  10:55\n아래는 찢겨 나갔다.

## ui day2.case.belonging0.back

아무것도 적혀 있지 않다.\n네 번 접은 자국이 있다.

## ui day2.case.belonging1

연고

## ui day2.case.belonging1.front

"화상 연고 20g"\n뚜껑에 손때가 묻어 있다.

## ui day2.case.belonging1.back

끝에서부터 돌돌 말아 짰다.\n거의 남지 않았다.

## ui day2.case.belonging2

식권

## ui day2.case.belonging2.front

"식권 1매  동□운수"\n도장이 번져 한 글자를 읽을 수 없다.

## ui day2.case.belonging2.back

아무것도 적혀 있지 않다.\n모서리가 닳았다.

## ui day2.case.belonging3

케이크 교환권

## ui day2.case.belonging3.front

"생일 케이크 1개, 초 9개"\n"찾는 날 1월 13일 오후 6시"\n이름 칸은 젖어서 읽을 수 없다.

## ui day2.case.belonging3.back

볼펜으로 적혀 있다.\n"딸기 많은 걸로"

## ui day2.case_lock.survey0

기름 냄새가 짙다.\n키보다 높은 쇠벽 사이로 발소리가 울린다.

## ui day2.case_lock.survey1

무거운 것이 쇠를 천천히 누른다.\n유리가 깨져 쏟아진다.

## ui day2.case_lock.survey2

해가 지자 일하던 소리가 모두 끊긴다.\n건널목 종소리만 남는다.

## ui day2.case_lock.voice0

오늘은 일찍 끝난다.\n이번 약속은 꼭 지켜야지.

## ui day2.case_lock.voice1

여기서 보자고 했는데.\n고마운 사람이니까 조금 더 기다리자.

## ui day2.case_lock.voice2

제 지갑 맞습니다. 고맙습니다.\n그런데 이걸 어디서 주웠다는 거지.\n모레는 꼭 가야 하는데.

## ui day2.case.autopsy.hello

검안서를 보냅니다.\n소지품은 조사가 끝나는 대로 따로 연락드리겠습니다.

## ui day2.case.autopsy.body

시 체 검 안 서<pos=365>제 03-1112 호\n\n성명<pos=110>미상<pos=300>성별<pos=390>남\n발견 일시<pos=110>2002. 1. 12.\n발견 장소<pos=110>화봉동 K6 구역\n신장<pos=110>175cm<pos=300>체중<pos=390>77kg\n혈액형<pos=110>A형\n유전자<pos=110>본부에 도착한 눈과 일치\n작성<pos=110>현장 감식반 한서진<page>외표 소견\n머리<pos=110>두 눈 적출됨. 절단면이 고르고 매끈함.\n치아<pos=110>마모 정도로 본 나이 40~48세.\n목<pos=110>왼쪽이 오른쪽보다 짙게 그을림.\n오른손<pos=110>가운뎃손가락 첫 마디 옆에 굳은살.\n왼손<pos=110>굳은살 없음. 손목에 시계를 찬 자국.\n왼 팔뚝<pos=110>손바닥 크기로 피부가 우둘투둘함.\n<pos=110>바늘땀 없음.\n오른 손등<pos=110>긁힌 상처. 아물지 않음.<page>사인과 의견\n\n사망 추정<pos=110>2002. 1. 11. 밤\n사인<pos=110>끈에 의한 목 졸림\n손목<pos=110>양쪽에 묶였던 자국\n옷<pos=110>외투 주머니가 모두 비어 있음.\n의견<pos=110>타살. 소지품은 조사 중.\n<pos=110>실종자 명단과 대조 바람.

## ui day2.case.identity.body0

남성, 치아 40~48세

## ui day2.case.identity.body1

오른손 가운뎃손가락 굳은살

## ui day2.case.identity.body2

왼 손목 시계 자국

## ui day2.case.identity.body3

왼 팔뚝 우둘투둘한 피부, 바늘땀 없음

## ui day2.case.identity.body4

목 왼쪽이 더 그을림

## ui day2.case.roster.job0

버스기사

## ui day2.case.roster.job1

택시기사

## ui day2.case.roster.job2

화물기사

## ui day2.case.roster.job5

경비원

## ui day2.case.person0

구본호

## ui day2.case.person0.note

냉동 화물차를 몬다. 아들이 신고함.

## ui day2.case.person2

남상철

## ui day2.case.person2.note

동해운수 근무. 혼자 살았다. 동료가 신고함.

## ui day2.case.person4

도영만

## ui day2.case.person4.note

동진운수 근무. 허리를 수술했다. 아내가 신고함.

## ui day2.case.person5

마동식

## ui day2.case.person5.note

회사 택시를 몬다. 아들이 신고함.

## ui day2.case.person6

민병도

## ui day2.case.person6.note

개인택시를 몬다. 형이 신고함.

## ui day2.case.person9

심규철

## ui day2.case.person9.note

동해운수 근무. 누나가 신고함.

## ui day2.case.person10

안재만

## ui day2.case.person10.note

한일운수 근무. 아홉 살 딸이 있다. 어머니가 신고함.

## ui day2.case.person11

양기훈

## ui day2.case.person11.note

동진운수 근무. 딸의 아홉 번째 생일을 앞두고 사라졌다. 아내가 신고함.

## ui day2.case.person13

위성국

## ui day2.case.person13.note

아파트 경비로 일한다. 아내가 신고함.

## ui day2.case.person14

전용수

## ui day2.case.person14.note

화봉교통 근무. 아내와 둘이 살았다. 아내가 신고함.

## ui day2.case.person16

차인수

## ui day2.case.person16.note

동진운수 근무. 이마를 꿰맸다. 어머니가 신고함.

## ui day2.case.person17

천기범

## ui day2.case.person17.note

창고 경비로 일한다. 무릎을 수술했다. 딸이 신고함.

## ui day2.case.person18

표정길

## ui day2.case.person18.note

한일운수 근무. 정년을 앞두고 있었다. 딸이 신고함.

## ui day2.case.person19

하순영

## ui day2.case.person19.note

동진운수 근무. 남편이 신고함.

## ui day2.case.person22

홍성태

## ui day2.case.person22.note

이삿짐 화물차를 몬다. 아내가 신고함.

## ui day2.case.candidate0

철길 화물 차고

## ui day2.case.candidate0.record

주간, 12명  /  대형차 보관, 짐 싣기

## ui day2.case.candidate1

화봉 고철 처리장

## ui day2.case.candidate1.record

주간, 8명  /  고철 수거, 철판 압축

## ui day2.case.candidate2

대형차 해체 공장

## ui day2.case.candidate2.record

3교대, 40명  /  대형차 보관, 차체 압축

## ui day2.case.candidate3

철길 승용차 폐차장

## ui day2.case.candidate3.record

주간, 4명  /  승용차 보관, 차체 압축

## ui day2.case.candidate4

화봉 대형 폐차장

## ui day2.case.candidate4.record

주간, 6명  /  대형차 보관, 차체 압축

## ui day2.case.candidate5

중장비 대여소

## ui day2.case.candidate5.record

주간, 5명  /  중장비 보관, 세척

## ui day2.case.range0

사진 01    /    대형차 주차 구역

## ui day2.case.range1

사진 02    /    굴뚝이 보이는 곳

## ui day2.case.range2

사진 03    /    철길 옆

## ui day2.case.brief.line0

윤태호 씨 가족에게 어제 연락했습니다.\n오늘 아침 소포가 또 왔습니다.

## ui day2.case.brief.reply0

이번에도 눈입니까?

## ui day2.case.brief.line1

네. 윤태호 씨의 눈은 아닙니다.\n다른 사람이 또 당했습니다.

## ui day2.case.brief.reply1

시신은 찾았습니까?

## ui day2.case.brief.line2

아직입니다.\n어제처럼 사진 세 장으로 찾아 주십시오.

## ui day2.case.brief.reply2

누군지 짐작 가는 사람은 없습니까?

## ui day2.case.brief.line3

실종자 명단이 바뀌었습니다.\n밤사이 전국에서 들어온 신고를 합쳤습니다.

## ui day2.case.brief.reply3

수정체 데이터 보내 주십시오.

## ui day2.case.brief.line4

접수 기록과 수정체 파일을 보냅니다.\n까마귀가 다음 사람을 고르기 전에 찾아야 합니다.

## ui day2.case.mail.body

보낸 사람    특별수사본부 상황실\n제목           추가 배당 통지    /    2002년 1월 12일\n\n어제에 이어 새 사건을 배당했습니다.\n내부망 메신저에서 강연수 수사관의 인계를 받으십시오.\n접수한 자료는 본부 밖으로 반출할 수 없습니다.

## ui day2.case.brief.file

03-1112_수정체_01.opt

## ui day2.case.brief.body

특별수사본부   /   사건 03-1112\n\n까마귀가 보낸 눈    수정체 01\n세 단계의 판독이 필요합니다.\n한 단계마다 사진 한 장이 자동으로 전송됩니다.

## ui day2.case.profile

03-1112_접수기록.txt

## ui day2.case.profile.body

까마귀 사건     /     특별수사본부    03-1112\n\n접수    2002. 1. 12. 오전. 본부로 온 소포.\n내용    사람의 눈.\n주인    신원 미상. 윤태호 아님.\n시신    발견되지 않음.

## ui day2.case.field.hello

두 번째 소포 조사 기록을 송부합니다.

## ui day2.case.field.body

[강력 2팀]   소포 접수 조사\n\n접수      2002. 1. 12. 오전\n발신인    기재 없음\n지문      검출되지 않음\n\n상자와 끈이 어제 소포와 같음.\n보낸 장소를 특정하지 못함.

## ui day2.case.lab.hello

두 번째 수정체 스캔을 마쳤습니다.

## ui day2.case.lab.body

[현장 감식반]   사건 03-1112\n\n소포에 든 사람의 눈. 수정체 스캔 완료.\n유전자 확보. 윤태호와 일치하지 않음.\n적출한 지 하루가 지나지 않음.\n\n시신이 발견되면 대조할 예정.

## ui day2.case.operation.before

사건 03-1112     /     현장 출동 협의

## ui day2.caseclue.case_lock.title

피해자 02
