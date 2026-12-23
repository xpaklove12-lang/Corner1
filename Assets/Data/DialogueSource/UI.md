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

보낸 사람    특별수사본부 상황실\n제목           신규 배당 통지    /    2004년 1월 11일\n\n담당 수사관에게 사건을 배당했습니다.\n내부망 메신저에서 강연수 수사관의 인계를 받으십시오.\n접수한 자료는 본부 밖으로 반출할 수 없습니다.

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

수사팀 출동   /   사진 기록 열람 가능

## ui case.net

내부망 메신저

## ui case.recover

수신 완료   /   수사 기록에 자동 저장됨

## ui case.combine

동선 대조   /   수색 지점 확인

## ui case.field

이정우

## ui case.field.hello

세 곳의 유기 현장 기록을 송부합니다.

## ui case.field.file

현장_접수기록.txt

## ui case.field.body

[강력 2팀]   주성시 연쇄살인 사건

현장 01    피해자 사진 1장 수거
현장 02    피해자 사진 1장 수거
현장 03    피해자 사진 1장 수거

세 곳 모두 유기 지점과 사진의 배경이 다름.
사진 속 장소를 기준으로 재수색 필요.

## ui case.field.ok

파일 받았습니다. 현장에서 확인하겠습니다.

## ui case.lab

한서진

## ui case.lab.hello

수정체 세 점의 스캔을 마쳤습니다.

## ui case.lab.file

감식_소견서.txt

## ui case.lab.body

[현장 감식반]   사건 03-1111

세 피해자 모두 교살. 좌측 늑골에서 미세한 손상 확인.
유기 현장의 인화 사진 세 장은 배경이 일치함.

피해자별 수정체 스캔 완료. 식별 순서 01 ~ 03.
판독 장치의 복원 사진은 별도 보관할 것.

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

나 >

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

지금부터 업무를 인계하겠습니다.\n본부는 일선에서 해결하기 어려운 사건을 맡습니다.\n수사관의 신원과 판독 자료는 모두 기밀입니다.\n업무 연락은 이 내부망으로만 하십시오.

## ui case.brief.reply1

보안 지침 확인했습니다.

## ui case.brief.line2

첫 임무는 주성시 연쇄살인 사건입니다.\n피의자를 특정해 검거하는 게 목표입니다.

## ui case.brief.reply2

최근 사건인데 벌써 본부로 넘어왔습니까?

## ui case.brief.line3

첫 사건은 2년 전입니다.\n지난 11월까지 모두 세 건이 발생했습니다.\n세 건 모두 강간살인 사건입니다.\n전담팀을 꾸렸지만 용의자조차 좁히지 못했습니다.

## ui case.brief.reply3

현장에 남은 단서가 없었습니까?

## ui case.brief.line4

범인은 번번이 대낮에 시신을 유기했습니다.\n세 구 모두 심하게 훼손된 상태였습니다.\n그런데도 범인을 지목할 목격자가 없습니다.\n정부의 긴급 지시로 본부가 수사를 넘겨받았습니다.

## ui case.brief.reply4

대낮에요? 마지막 사건은 언제였습니까?

## ui case.brief.line5

2003년 11월 11일입니다.\n오늘로 정확히 두 달 됐습니다.

## ui case.brief.reply5

첫 임무부터 부담이 크군요.

## ui case.brief.line6

그럴 겁니다.\n다른 곳에서 풀지 못한 사건만 여기로 옵니다.\n우선 세 건에서 일치하는 사실부터 보시죠.

## ui case.brief.reply6

네. 감식 결과부터 말씀해 주십시오.

## ui case.brief.line7

피해자 세 명 모두 성폭행 흔적이 있었습니다.\n가해자의 체취나 정액은 검출되지 않았습니다.\n유기할 때는 대담했지만 흔적은 거의 남기지 않았습니다.

## ui case.brief.reply7

사인도 같습니까?

## ui case.brief.line8

네. 세 명 모두 사인은 교살입니다.\n왼쪽 갈비뼈의 같은 자리에 미세한 상처가 있습니다.\n양쪽 발목뼈는 으스러져 있었습니다.\n머리카락도 전부 밀린 상태였습니다.

## ui case.brief.reply8

유기 장소에서도 공통점이 나왔습니까?

## ui case.brief.line9

유기 장소는 세 곳 모두 다릅니다.\n그런데 매번 피해자 사진이 한 장씩 남아 있었습니다.\n범인이 직접 찍은 것으로 보입니다.\n세 장을 나란히 놓으니 배경이 일치합니다.

## ui case.brief.reply9

같은 곳에서 범행을 저질렀을 수도 있겠군요.

## ui case.brief.line10

네. 먼저 그 장소를 찾아야 합니다.\n옵토그래퍼로 피해자들의 마지막 기억을 판독하십시오.\n한 명당 두 단계를 마치면 사진 세 장이 복원됩니다.\n촬영 범위가 가장 많이 겹치는 곳을 보고하십시오.

## ui case.brief.reply10

기록과 수정체 데이터 전송 부탁드립니다.

## ui case.brief.line11

프로파일링 기록부터 보냅니다.\n수정체 세 점은 한 파일에 묶었습니다.\n파일을 열면 첫 번째 피해자의 판독이 시작됩니다.

## ui case.brief.file

03-1111_수정체_01-03.opt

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

수정체 01 ~ 03   /   옵토그래퍼로 열기

## ui case.brief

강연수

## ui case.brief.ok

자료 수신했습니다. 사건 기록에 첨부하겠습니다.

## ui case.brief.site

출동 기록 확인했습니다. 현장팀과 대조하겠습니다.

## ui case.brief.body

특별수사본부   /   사건 03-1111\n\n주성시 연쇄살인 사건    수정체 01 ~ 03\n피해자마다 두 단계의 판독이 필요합니다.\n판독을 마치면 사진 세 장이 자동으로 전송됩니다.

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

## ui case.mapGuide

번호는 촬영점입니다. 빨간 구역은\n촬영 범위가 가장 많이 겹친 곳입니다.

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

## ui case_ticket.clue0

V자 교각

## ui case_ticket.clue1

아치 교각

## ui case_ticket.clue2

항구 진입로

## ui case_gate.clue0

T8 출입구

## ui case_gate.clue1

T3 출입구

## ui case_gate.clue2

송전선

## ui case_lock.clue0

개별 의자

## ui case_lock.clue1

긴 나무 의자

## ui case_lock.clue2

선박 인양기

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

## ui case.chooseTraits

사진 특징 선택

## ui case_ticket.clue3

철도 건널목

## ui case_ticket.clue4

굴뚝 한 기

## ui case_ticket.clue5

굴뚝 두 기

## ui case_gate.clue3

통신 안테나

## ui case_gate.clue4

위험물 화차

## ui case_gate.clue5

일반 화물차

## ui case_lock.clue3

차량 리프트

## ui case_lock.clue4

소화전

## ui case_lock.clue5

용접용 가스통

## ui case.counts

촬영점 {0}/{1}    |    최대 중첩 {2}장    |    후보 {3}

## ui case.teamCounts

촬영점 {0}/{1}    |    최대 중첩 {2}장    |    출동 {3}

## ui case.peaks

최대 {0}장 중첩

## ui case.undecided

미정

## ui case.dispatched

{0} 구역에 수사팀을 파견했습니다.\n사진 {1}장의 범위가 겹칩니다.

## ui case.nextGroup

다음 피해자  [ Space ]

## ui case.reviewMissing

미판독 사진 보기

## ui case.tied

최다 중첩 구역이 여러 곳입니다.\n판독 기록에서 특징을 재검토하세요.

## ui case.recheck

판독 재검토

## ui case.suspectBlock

범행 추정지   {0}

## ui case.confirmDispatch

{1} 구역에 수사팀을 보낼까요?\n판독 범위 {0}장이 겹친 곳입니다.

## ui case.matchArea

사진 {0}장의 범위가 {1}에서 겹칩니다.\n이곳을 범행 추정지로 지정하세요.

## ui case.dispatch

수사팀 파견

## ui case.checkArea

범행지 지정

## ui case.order

범행 추정지 {0} 구역으로 출동 바랍니다.

## ui case.acknowledge

{0} 구역 확인. 수사팀이 출동합니다.

## ui case.operation.report

사진 9장 대조 완료. 범행 추정지는 화봉동 {0}입니다.

## ui case.operation.check

화봉동 {0} 구역 확인했습니다.\n그곳을 지목한 근거는 뭡니까?

## ui case.operation.agree

촬영 범위가 가장 많이 겹친 구역입니다.

## ui case.operation.standby

현장팀이 대기 중입니다.\n{0} 구역으로 출동시킬까요?

## ui case.operation.order

{0} 구역으로 수사팀 출동 요청합니다.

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

03-1111_프로파일링.txt

## ui case.profile.body

주성시 연쇄살인 사건     /     특별수사본부    03-1111\n\n발생    2002년 첫 사건 이후 총 3건   ·   최종 2003. 11. 11.\n공통    성폭행 흔적 및 교살. 가해자 체취와 정액 미검출.\n        좌측 늑골의 동일 부위 미세 손상. 양측 발목 분쇄골절.\n        세 피해자 모두 머리카락이 밀린 상태로 발견됨.\n유기    낮 시간대에 서로 다른 장소 3곳에 유기.\n사진    유기 현장마다 피해자 사진 1장. 세 장의 배경 일치.\n판단    범행 장소가 같을 가능성 있음. 수정체 판독으로 확인.

## ui case.invite

강연수 님이 대화를 요청했습니다.

## ui case.typing

강연수 님이 입력 중입니다...

## ui case.victim

피해자 {0:00}    판독 {1}/2

## ui case.continuePlate

1차 판독 완료    /    다음 고리 연결 중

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

## ui case.expandHint

화봉동 관할도    /    지도를 눌러 확대

## ui case.reviewList

판독 기록    /    항목을 눌러 사진 보기

## ui case.mapTitle

화봉동 관할도    /    촬영 범위 대조

## ui case.openPoint

지도에서 촬영점 번호를 누르면 사진이 열립니다.

## ui case.readOnly

출동이 끝난 사건입니다. 판독 기록을 열람할 수 있습니다.

## ui case.photoQuestion

사진 {0:00}    /    {1}

## ui case.unread

미판독

## ui case_ticket.question0

교각의 모양은?

## ui case_ticket.question1

도로 표지가 가리키는 곳은?

## ui case_ticket.question2

굴뚝은 몇 기인가?

## ui case_gate.question0

출입구에 적힌 번호는?

## ui case_gate.question1

철탑에 연결된 설비는?

## ui case_gate.question2

마름모 표식이 붙은 화차의 종류는?

## ui case_lock.question0

탈의실 가운데 놓인 의자는?

## ui case_lock.question1

작업장의 인양 장비는?

## ui case_lock.question2

압력계가 달린 장비는?

## ui case.marked

{0} 완료

## ui case.unreadChat

새 메시지 {0}  ▼

## ui case.latest

최신 대화  ▼

## ui case.chatProgress

업무 인계     {0:00} / {1:00}

## ui case.chatReceiving

수신 중

## ui case.chatWaiting

메시지를 받고 있습니다...

## ui case.chatTyping

{0} 님이 입력 중입니다...

## ui case.chatCount

{0}   ({1})
