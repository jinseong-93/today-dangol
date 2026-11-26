# 오늘의 단골 — Claude Code 작업 규칙

- **최신 사용자 지시가 이 파일보다 우선한다.** — 이유: 이 파일은 지난 결정의 요약이라, 방금 한 말과 다르면 방금 한 말이 맞다.
- 이 파일에는 **지금도 유효한 규칙과 구조만** 둔다. 날짜별 작업 기록·"결정한 것"은 `docs/devlog.md` 맨 아래에 덧붙인다(2026-11-06까지의 기록 원문도 거기). — 이유: 기록이 쌓여 56KB가 되자 규칙이 묻히고 매번 읽는 비용이 커졌다.
- 여기에는 오래 갈 규칙만 한두 줄로 올린다. 한 번 정한 세부는 devlog에 남긴다.

## 프로젝트
동물 손님이 오는 힐링 카페 경영 게임. Unity 6.3 LTS(모든 컴퓨터 같은 버전), Universal 2D, 세로 1080×1920, 1인 개발(회사와 병행).
- 기준 기획: `docs/game-design-v6.md`(2026-11-09, 데더다식 영업: 사장님은 나르기 + 음료 꾹 내리기 · 인내심 색 · 콤보·팁 · 정원 → 오늘의 특별 메뉴 · '마을 속 카페' 배경). v3~v5 문서는 보존. 코드는 v6 '1분 확인판'(config.shift.enabled).
  - 핵심 순환(v6): 영업 한 판(90초) → 코인 → 가게(가구 · 머신·오븐 레벨 · 직원 · 넓히기) · 정원(특별 메뉴) → 다음 판이 달라짐. 재화는 코인 하나.
  - 길게: 소문(누적 하트)으로 새 메뉴 · 손님 무리 · 가구 묶음 · 사장님 모자가 이틀에 하나쯤 열리고, 손님마다 호감도 3단계(친구 = 이야기, 단짝 = 편지).
  - 숨겨 둔 것(지우지 않음): 마을 · 예전 정원 빈터 · 원두 · 지도 시설 · 테마 재화 · 집.
- 목표 템포: **하루 30분씩 2주**. 사람 시간은 봇 시뮬 × 2.5로 어림한다.
- **2026-11-24 접음.** 사용자가 '노잼'으로 판단하고 새 하우징 게임을 처음부터 기획하기로 함. 이 저장소는 참고용으로 둔다(devlog 맨 아래 '다음 게임에 가져갈 만한 것').
- 접기 전 단계: v6 확인판을 사용자가 Unity에서 3판 해 보고 재미를 판정하기 전이었다(기획 v6 10-3).
  - 확인 순서: `docs/unity-check-v6.md`. v3·v4 기능(마을·직원·예전 정원)은 영업 모드에서 숨겨져 있다(지우지 않음). 예전 확인 순서는 `docs/unity-check-v3.md`.
  - 영업 모드 가게는 영업에 닿는 것만 판다(바닥 · 머신·오븐 레벨 · 직원 3명 · 가구). 사도 영업·화면이 안 달라지는 건 숨긴다. — 이유: 2026-11-10 점검에서 안 움직이는 직원·안 보이는 벽 장식을 팔고 있었다.
  - 맥 Claude Code가 Unity MCP로 확인을 대신 하게: `docs/unity-mcp-setup.md`(연결 단계는 '확인 필요' — 클라우드에서 Unity 문서 접속 불가). 장면 찍기는 `V6Check.Step(outDir)`(Assets/Editor, 내 저장 백업·되돌림).
  - 폰 빌드: `docs/phone-build.md`. Active Input Handling은 **Both**로 둔다 — New만이면 빌드한 앱에서 OnGUI가 입력을 못 받는다(이 게임 UI는 전부 OnGUI).

## 바꾸지 않는 원칙 (기획 확정)
- 광고는 유저가 누를 때만(보상형). 강제 광고·확률형 뽑기·실패 페널티는 만들지 않는다. — 이유: 힐링 게임. 늦게 서빙하면 팁만 없고, 붐비면 손님이 안 온다.
  - 기다리다 못 받은 손님은 그냥 돌아간다. 그 손님 코인·하트만 없고 다른 벌점은 없다(2026-11-06 사용자 요청). 영업 모드는 30초(`shift.patienceSeconds`)에 콤보만 끊긴다. 예전 모드는 90초(`guest.patienceSeconds`).
- 오프라인 수익: 자동화(주방 알바, 영업 모드에선 바리스타 보조) 전에는 0. 그 뒤로는 온라인의 10%, 상한 4시간(+집 아늑함으로 최대 1시간). 영업 모드도 그대로(2026-11-17 사용자 확정).
- 구조를 복잡하게 만들지 않는다. 사용자는 "구조가 너무 복잡해지는 건 원하지 않아"라고 했다. 새 재화·새 시스템보다 있는 것을 다듬는다.

## 코드 원칙
- **데이터는 코드에 쓰지 않는다.**
  - 손님·가구·메뉴·설정값은 `Assets/Resources/Data/*.json`이다. `tools/data/build_v3_data.py`로 만든다.
  - 수치 출처는 `docs/오늘의단골_경제모델_v3.xlsx`다(`tools/economy/build_econ_v3.py`).
- **텍스트도 코드에 쓰지 않는다.** 문구는 `texts_ko.json`에 둔다(번역 대비). 손님 이야기 원본은 `docs/design/guest_stories.json`이다.
- **로직과 표현을 분리한다.**
  - 규칙·경제·오프라인은 `Assets/Scripts/Logic`에 순수 C#으로 둔다. Unity 의존성 없이 테스트한다.
  - 화면은 `Assets/Scripts/Game`에 둔다.
- 시간은 `ITimeProvider`로, 광고는 `IRewardedAdService`(더미)로 감싼다.
- 비밀값(키스토어, 광고 ID, 서비스 설정)은 커밋하지 않는다.

## 작업 방식
- 큰 단위로 작업하고, 끝나면 무엇을 했는지와 확인 방법을 요약한다.
- 명세에 없는 설계 판단은 "결정한 것"으로 따로 적는다(devlog에도). A가 B로 바뀌면 둘 다 이유와 함께 남긴다.
- 커밋 메시지는 한국어로, 무엇을 왜 바꿨는지 쓴다. push는 main만 한다(클라우드 세션은 다른 브랜치·태그 push 불가).
- **보고는 세 가지로 나눈다.** — 이유: 테스트 통과를 '된다'로 말하면 사용자가 Unity에서 처음 보고 실망한다.
  1. 코드로 확인한 것: 테스트·컴파일·시뮬·그림 검사
  2. 실제 화면으로 본 것: 미리보기 렌더를 직접 열어 봄
  3. 확인하지 못한 것: Unity·폰에서만 보이는 것
- **자동 검사 통과는 재미·미술 승인이 아니다.** 재미와 어울림은 사용자가 직접 보고 정한다.
- **재미는 한 판이 아니라 판을 이어서 잰다.** 수치·가게를 바꾸면 40판 봇으로 '1판과 20판이 다른가 · 판마다 살 게 있는가'를 본다. — 이유: 한 판 수치는 좋았는데 3판부터 40판까지 똑같고 살 게 없던 걸 2026-11-10에야 찾았다.
- 영업은 이름 있는 손님만 오고 같은 손님은 동시에 한 번만 온다 → **동시에 오는 손님 수 ≤ 열린 손님 수(8 · 16 · 24)**. 넓힌 카페를 시뮬할 땐 소문 단계도 같이 올린다. — 이유: 8명 상한에 가려진 수치로 넓히기를 맞췄다가 다시 쟀다.
- 소문(누적 하트)으로 여는 것(손님 무리·가구 묶음·모자·새 메뉴)은 **영업 모드 소문 속도(하루 약 340)** 로 맞춘다(`shift.tierHearts` 등). 예전 모드 값을 그대로 쓰면 2주 안에 안 열린다.
- 영업에서 **음료는 사장님 손**이다(직원은 느린 보조뿐). 메뉴를 늘릴 땐 음료 비율이 절반을 넘지 않게 음식과 번갈아 연다. — 이유: 음료 3 · 음식 2였던 며칠은 놓침이 두 배였다.
- **같은 실수가 두 번 나오면 검사로 만든다.** 코드로 잴 수 있으면 테스트나 `check_sprites.py`에 넣는다. — 이유: 한 번 겪은 문제를 두 번 겪지 않으려고.
- 사용자가 손으로 고친 파일(그림·설정)은 덮어쓰지 않는다.
  - `export_topdown.py`는 가구 그림을 전부 다시 만든다.
  - 손으로 고친 그림이 생기면 생성 대상에서 빼는 장치부터 만든다.

## 그림 작업 규칙
- **스타일은 하나로 고정한다.** 3/4 탑다운 도트, 손님 48px(큰 머리·점 눈), 따뜻한 팔레트를 쓴다.
  - 빛은 왼쪽 위에서 온다. 윗면·왼쪽은 밝게, 오른쪽·아래는 어둡게(베이어 디더링) 칠한다.
  - 외곽선은 같은 계열의 진한 색이다(검정 아님). 그림자는 오른쪽 아래로, 바닥 색을 어둡게 해서 만든다. 실내는 따뜻한 갈색, 바깥은 차가운 청록이다.
- **대상별 도구**:

  | 대상 | 도구 | 이유 |
  |---|---|---|
  | 손님·사장님(얼굴 있는 것) | Gemini 시안 → `sheet_to_px.py`·`import_gem_views.py` 변환 + 손보정 | 코드로는 얼굴을 못 그린다 |
  | 가구·소품·배경·건물 | Python 1px 손그림: `interior_px`(실내) · `outdoor_px`(정원·바깥) · `village_px`(마을) · `map_px`(지도 시설) | 복셀(6px 블록)은 쓰지 않는다. 2026-11-06 "졸라구리다", 블록이 조잡했다 |

- **크기는 손님 기준이다.**
  - 의자 앉는 판 9px, 테이블 윗면 16px.
  - 장식은 키 ≤ 56px, 폭은 한 칸(48px) 안이다.
  - 테이블 바로 뒤 자리 손님은 테이블 쪽으로 17px 당긴다(`CafeRoomView.SitPos`).
- **보여 주기 전 검수 순서.** — 이유: AI가 한 번에 뽑은 그림은 그저 그렇고, 그린 쪽은 자기 그림을 후하게 본다.
  1. 렌더해서 직접 보고 고치기를 **최소 3번** 한다(필요하면 확대해서).
  2. `python3 tools/design/check_sprites.py`를 통과시킨다. `export_topdown.py`가 끝에서 자동으로 부른다.
  3. 이 그림을 **처음 보는 검토자**(서브에이전트)에게 기준 그림과 함께 보여 준다. 기준 그림은 손님·마을·정원이다. 항목별로 채점받는다: 스타일 일치·AI 티·크기·가독성·전체 인상.
     - 가장 나쁜 것부터 고친다.
     - 회차 상한은 3번이다. 점수가 더 안 오르면 멈추고 사용자에게 보여 준다.
  4. 마지막에 묻는다: **"이걸 다른 사람이 봤을 때도 퀄리티가 떨어지지 않는가?"** 걸리면 보여 주지 않고 고친다.
- 미리보기는 게임 코드와 같은 배치 숫자로 그린다.
  - `tools/design/ui_preview_v4.py`: 화면 미리보기. 인자를 1~5개 주면 장 수가 는다.
  - `tools/design/v6_ui_preview.py`: v6 영업 모드 화면(영업 전·결과 창·가게 탭) + `v6_staff_preview.py`(카페 안 직원). **가게·결과 창 문구를 바꾸면 돌린다** — 칸에 안 들어가 글자가 12px까지 줄면 실패한다. — 이유: 가게 줄 문구가 넘쳐 읽을 수 없는 크기가 된 걸 2026-11-11에 찾았다.
  - `full_map_preview.py`: 전체 지도 완성 상태.
  - `map_preview.py`·`motion_preview.py`·`walk_views_preview.py`: GIF.
  - 결과는 `docs/design/drafts/`에 둔다.

## 구현 구조 (지도 — 세부는 devlog)
- `Assets/Scripts/Logic` (TodayDangol.Logic):
  - `Shift`(v6 영업 한 판: 손님 오기·인내심·내리기·주방·콤보·팁·사장님 이동) · `Shift.Staff`(치우기·서빙·바리스타 보조) · `GameSession.Shift`/`.ShiftGarden`(결제·정원·특별 메뉴).
  - `GameSession`: 손님 입장·좌석·주문표·조리 기구·선반·서빙 결제·호감도·재화·확장·직원·하우징(카페/집)·정원 빈터·텃밭·마을·원두·지도 시설·처음 안내(GuideStep)·손님 이야기·디버그 프리셋·저장.
  - 그 밖에 `CafeLayout`(바닥·벽·테이블 세트·소품) · `GridPath` · `Economy` · `GameData`(JSON 클래스).
- `Assets/Scripts/Game`: `GameBootstrap`이 자동으로 만들어서 Play만 누르면 된다.
  - `Room/CafeRoomView`: 월드 스프라이트 3/4 탑다운.
    - 그리는 것: 방·가구·손님 Actor·사장님·빛·움직임·정원·마을·시설.
    - 조작: 확대·축소(핀치·휠) 0.6~2.4, 끌기 이동.
    - 칸 (x,y) 중심 = (x·48+24, −(y·24+12))이다.
    - `CafeRoomView.Fx.cs`: 손맛 이펙트(코인·하트·색종이·먼지·반짝임) 한 번 재생. 규칙 코드에 이펙트 호출을 넣지 않고 바뀐 상태(새 결제·새 가구·마을 단계·이벤트)를 보고 띄운다. 그림은 `tools/design/fx_px.py`.
  - `UI/GameGui` 부분 클래스(IMGUI):
    - `.cs`: 배치·HUD·안전 영역·안내
    - `.Shift`: v6 영업 화면(말풍선·인내심·꾹 버튼·결과·정원 창·영업 방법)
    - `.Counter`: 주문표·선반·기구
    - `.Decorate`: 둥근 버튼·꾸미기
    - `.Panels`: 가게 탭·수첩·이야기·원두·창고·디버그
    - `.Widgets`: 도트 UI 부품
- 데이터:
  - `Resources/Data/`: config · menus · stations · furniture · guests · texts_ko · sprite_layout(기준점·방·빛, `export_topdown.py`가 만듦).
  - 그림: `Resources/Sprites/{Guests,Owner,Staff,Furniture,Room,Icons,Fx,UI}`. 직원 그림은 `tools/design/import_staff_views.py`.
- 저장: `persistentDataPath/save.json` version 3. 새 필드는 없으면 기본값으로 둔다.

## 검사·도구 명령
- 로직 테스트: `dotnet test tools/LogicTests` (177개, 약 3분). 클라우드에 dotnet이 없으면 `apt-get update && apt-get install -y dotnet-sdk-8.0`.
- v6 영업 봇 시뮬: `ShiftBotSim` — 한 판 봇 3종 · 정원 8판 · **40판 이어 하기**(`판을_거듭하면_40판`: 판마다 살 게 있는지·벌이가 느는지·코인이 안 쌓이는지) · `넓히기와_직원`(바닥 단계 × 직원 수) · `안내만_따르면_40판`(영업 사이 안내 한 줄만 따라 해도 막힘 없이 직원·넓히기까지 가는지 — 안내 순서·조건을 바꾸면 돌린다) · `두_주_168판`(Explicit, 하루 한 줄 — 살 게 언제 바닥나는지·소문·친구·단짝). 수치를 바꾸면 이걸로 다시 잰다. 출력은 `--logger "console;verbosity=detailed"`.
- 240분 봇 시뮬(Explicit): `SIM_TIMELINE_DIR=$PWD/tools/economy/sim dotnet test tools/LogicTests --filter "FullyQualifiedName~PlaySessionSim&FullyQualifiedName~240"`.
  - 봇이 해냈다고 사람에게 쉬운 건 아니다. "할 수 있다" 확인용으로만 쓴다.
- v4 봇 시뮬(마을 순환, 하루 30분 × 14일): Unity MCP에서 `V4PlaySim.Run(14, 30, 42)`(`Assets/Editor/V4PlaySim.cs`, 약 30초) → `tools/economy/sim/v4_days.csv`·`v4_summary.txt`. 이 맥에는 dotnet이 없어 v4 수치는 이걸로 잰다.
- 둘러보기 찍기: V4PlaySim에 `snapshotDays`를 주고 → Play 중 `TourCapture.Step(snapDir, outDir)`를 "done"까지 되풀이(`Assets/Editor/TourCapture.cs`, 1·3·8·14일째 마을·카페 + 꾸미기·공방). 내 저장은 먼저 백업.
- Unity 없이 컴파일 확인: `dotnet build tools/UnityCompileCheck`. 새 Input System은 빠져 있다.
- 그림 다시 만들기: `python3 tools/design/export_topdown.py .`
  - 방 그림은 픽셀이 같아도 다시 저장된다. `python3 tools/design/revert_same_rooms.py`로 보이는 점이 같은 것만 되돌린다. — 이유: RGBA `getbbox()`는 알파만 봐서 색이 바뀐 방까지 되돌린 적이 있다.
  - 그림 검사: `python3 tools/design/check_sprites.py`
- 효과음: 합성은 `Game/Core/SfxSynth.cs`(순수 C#). `dotnet run --project tools/SfxExport -- docs/design/drafts/sfx/새것`로 WAV + 숫자 표(크기 dB · 끝 '딱' · 고리 이음새). 소리를 바꾸면 돌려서 사용자가 듣게 한다.
- 데이터: `python3 tools/data/build_v3_data.py`. 경제 엑셀: `python3 tools/economy/build_econ_v3.py`.
- 실행 환경: Python 3 + Pillow, 한글 라벨은 NanumGothic(apt fonts-nanum).
- PNG는 LFS를 쓰지 않는다. `docs/**`·`Assets/Resources/Sprites/**`·`Assets/Art/AppIcon` 등은 `.gitattributes`에서 일반 파일이다. — 이유: 클라우드 세션은 LFS 업로드가 막혀 있다. 새 PNG 폴더도 여기에 추가한다.

## 참고
- Notion: 「오늘의 단골 — 기획·개발 일지」(명세서 · 손님 설계 · 플레이테스트 기록 등)는 2026-11-24 사용자 요청으로 휴지통으로 옮김.
- Notion 회고(이력서용): 프로젝트 목록 「오늘의 단골 — Unity 힐링 카페 경영 게임 (개인 · 회고)」(2026-11-26, 상태 보류 · 포트폴리오 공개).
- 플레이테스트: 디버그 '지표 복사'(클립보드 + persistentDataPath/playtest_log.txt), `docs/playtest-guide.md`.
- 손님 뒷·옆모습 Gemini 요청서: `docs/design/gemini-request-back-side.md`.
- v1·v2 프로토타입(취향 추리) 마지막 커밋은 `a526d7d`다. 맥에서 `git tag proto-v2 a526d7d`를 권장한다.
