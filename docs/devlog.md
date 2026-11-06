# 개발 기록 (devlog)

2026-11-06까지 CLAUDE.md에 쌓였던 날짜별 작업 기록·"결정한 것"을 그대로 옮김(CLAUDE.md는 지금도 유효한 규칙·구조만). 새 기록은 **맨 아래에** 날짜·사용자가 한 말 그대로·한 것·결정한 것(이유)으로 덧붙인다.

---

## (옮기기 전 CLAUDE.md 원문, 2026-11-06)

## 프로젝트
동물 손님의 숨은 취향 3개(소품·분위기·테마)를 힌트 대사로 추리하고, 가구 배치로 맞춰 단골로 만드는 힐링 카페 경영 게임.
Unity 6.3 LTS(모든 컴퓨터 동일 버전), Universal 2D, 세로 1080×1920. 1인 개발, 회사와 병행.

**2026-11-04 기획 v3으로 핵심 순환 재설계** — `docs/game-design-v3.md`가 최신 기준(손님 자유 입장 → 주문 제조(조리 기구 + 레시피) → 코인 → 가구·테이블·의자 → 호감도 3단계 → 테마 재화 3종 → 상위 가구). 아래 '핵심 규칙'의 취향 추리·단골 판정은 v1/v2 기록이며 v3-M1~M4로 교체 예정. 진행: v3-M1 굴러가는 뼈대부터.
현재 단계는 **네모 프로토타입**이다. 아트·애니메이션·사운드 없이 도형으로 핵심 루프의 재미를 검증한다.
상세 명세는 `docs/prototype-spec-v1.md`(Notion "프로토타입 명세서 v1"의 사본, 다르면 Notion이 기준) + 변경점 `docs/prototype-spec-v2-changes.md`를 따른다. 명세와 다르게 구현해야 하면 먼저 물어본다.

## 핵심 규칙 (기획 확정 사항)
- 자리 = 테이블 1개 + 주변 3×3칸. 취향 판정은 손님이 앉은 자리 범위 안의 가구로만 한다.
- (v2, 2026-11-03, 검토중) 테이블은 가구처럼 자유 배치(상한 = 시작 2 + 확장 2). 손님은 빈자리 중 취향 충족 수가 가장 큰 자리를 스스로 고른다. 3×3 범위는 배치할 때만 표시. 상세: docs/prototype-spec-v2-changes.md
- 소품: 해당 태그 가구가 1개 이상 / 분위기: 소음축·빛축 점수 합의 부호(0이면 불충족) / 테마: 해당 테마 가구 수가 최다(동점이면 불충족).
- 한 번 방문에서 3개 모두 충족하면 단골. 틀려도 페널티 없음.
- 코인 = 메뉴 가격 × 가격 배율(도구 레벨) × (1 + 0.15 × 충족 수).
- 자동화 전에는 오프라인 수익 0. 오프라인은 온라인의 10%, 상한 4시간.
- 광고는 유저가 누를 때만(보상형). 강제 광고, 확률형 뽑기, 실패 페널티는 만들지 않는다.

## 코드 원칙
- **데이터는 코드에 쓰지 않는다.** 손님·가구·메뉴·업그레이드·설정값은 `Assets/Resources/Data/*.json`. 수치 출처는 `오늘의단골_경제모델_v1.xlsx`.
- **텍스트도 코드에 쓰지 않는다.** 힌트 대사·UI 문구는 JSON 텍스트 테이블에서 읽는다 (나중에 번역 가능하도록).
- **로직과 표현 분리.** 취향 판정, 경제 계산, 오프라인 수익은 MonoBehaviour가 아닌 순수 C# 클래스로 만들고 `Assets/Tests/EditMode`에 테스트를 둔다.
- 시간은 `ITimeProvider`로 감싼다 (디버그 배속, 오프라인 테스트용).
- 광고는 `IRewardedAdService` 인터페이스 + 더미 구현. 실제 SDK는 나중에 교체한다.
- 비밀값(키스토어, 광고 ID, 서비스 설정 파일)은 커밋하지 않는다.

## 작업 방식
- 마일스톤 단위(M1~M4)로 작업하고, 끝나면 무엇을 했는지·확인 방법을 요약한다.
- 명세에 없는 설계 판단을 했으면 요약에 "결정한 것"으로 따로 적는다 (Notion 의사결정 로그에 옮기기 위해).
- 커밋 메시지는 한국어로, 무엇을 왜 바꿨는지 쓴다.

## 현재 구현 구조 (2026-11-04, 기획 v3-M1)
- v1·v2 프로토타입(숨은 취향 추리 + 단골, 자유 배치)의 마지막 커밋은 `a526d7d` (맥에서 `git tag proto-v2 a526d7d && git push origin proto-v2`로 태그 권장 — 클라우드 세션은 main 외 push 불가).
- `Assets/Scripts/Logic` (TodayDangol.Logic, Unity 의존성 없음): `GameSession`(손님 자유 입장·좌석·주문표·조리 기구·서빙·결제·가구 배치·저장 v3), `CafeLayout`(테이블·가구 칸), `GridPath`(길 찾기), `Economy`(결제 코인·오프라인), `GameData`(JSON 클래스).
- 좌석 = 좌석 가구(kind=seat) 중 상하좌우에 테이블이 있는 칸. 손님은 빈 좌석이 있으면 `guest.arrivalIntervalSeconds`마다 입장 → walkInSeconds 뒤 주문 → 주문표(Waiting) → 기구에 넣기(Cooking) → 완성(Ready) → 선반(service.shelfSlots=3, 꽉 차면 기구에 남아 막음) → 서빙하는 순간 결제(빠른 서빙·분위기 팁) → eatSeconds 뒤 떠남 → 좌석에 빈 그릇(누르면 팁 2·좌석 비움, 12초 뒤 자동 정리, 그동안 그 좌석 못 앉음). 러시 타임(config.rush): 150초부터 240초마다 45초, 도착 간격 ×0.4·팁 +20%, 방 위 금색 띠.
- `Assets/Scripts/Game`: `GameBootstrap`이 자동 생성 → Play만 누르면 실행. 화면 = `CafeRoomView`(쿼터뷰 월드 스프라이트, 손님 Actor 이동) + `GameGui` 부분 클래스(.cs 배치·상단·방 위 표시·칸 누르기 / .Counter 사장님·주문표·조리 기구 / .Bar 가구 바·정보 줄 / .Panels 상점·디버그 / .Widgets 도트 UI 부품).
- 수치 출처(v3): `docs/오늘의단골_경제모델_v3.xlsx` (v1 엑셀은 기록용).
- `Assets/Resources/Data/*.json`: config(시작 카페·도착 간격·서빙 팁), menus(기구·제조 시간), stations, furniture(31: table/seat/decor), guests(24: 테마·좋아하는 소품), texts_ko. 생성: `tools/data/build_v3_data.py`.
- 테스트: `dotnet test tools/LogicTests` (74개 + 240분 플레이[Explicit]: 규칙 + GridPath + 실제 데이터 검사 + 템포 시뮬레이션 `PacingSimTests` 의자만/장식도 2가지), Unity Test Runner(EditMode)는 규칙·GridPath만.
- 저장: `Application.persistentDataPath/save.json` (version 3, 그보다 낮으면 새로 시작).
- v3-M2(2026-11-04, Unity 미검증): 분위기 점수 = 놓인 가구·테이블 atmosphere 합 → 도착 간격(4초→하한 2.2초)·결제 팁(최대 40%), 둘 다 점점 덜 오르는 곡선(config.atmosphere). 테마 가구 수 → 그 테마 손님 등장 가중치(1 + 수 × 0.6). 상단: 코인·손님·분위기 칩 + 숲/바다/레트로 가구 수, 정보 줄: 분위기 효과(손님 N초마다·팁 +N%), 가구 설명에 '분위기 +N', 놓으면 '분위기 +N'이 떠오름.
- v3-M3(2026-11-04, Unity 미검증): 호감도 = 손님별 누적 하트(config.affection: 0/15/80 → 처음 보는 손님/친구/단짝), 서빙 때 하트 = 기본 1 + 빠른 서빙 1 + 좋아하는 소품(좌석 3×3) 1, 친구부터 방문마다 테마 재화(도토리·조개·레트로 티켓) 1(단짝 2). 상위 가구 6종(tokenCost·effect: eat_seconds/fast_serve_seconds/dish_tip). 레시피 메뉴 3종 = 첫 기구 → 토핑대(stations price 300으로 들임, MenuDef.steps, Ticket.Step). 화면: 상단 재화 3칸·'손님' 수첩 버튼, 말풍선 ♥(좋아하는 것 근처), 결제 풍선에 하트·재화, 손님 풍선에 단계·하트·한마디(hint 대사 재활용), 잠긴 기구 칸 누르면 구매, 레일 주문표에 다음 기구 표시. 저장은 version 3 그대로 + affection/tokens/stations 필드.
- v3-M4(2026-11-04, Unity 미검증): 바닥 확장 6×6 → 8×8(1,500) → 10×10(6,000) (config.expansion, CafeLayout.Grow, 앞쪽으로 넓어짐, 방 그림 room_bg_{6,8,10}.png + sprite_layout.rooms, CafeRoomView가 크기 바뀌면 그림 교체 → 카메라 자동으로 물러남). 기구 레벨 1~5(config.stationUpgrade: 제조 −10%/레벨, 첫 기구 메뉴 가격 +20%/레벨, 3레벨부터 2칸, Ticket.Duration). 직원(config.staff): 서빙 알바(serve: 선반 서빙 + 그릇) → 주방 알바(start: 주문표 넣기, 고용하면 IsAutomated → 오프라인 수익), 3초 → 1.3초. 좌석 비례 도착 간격(config.seatScaling (4/좌석)^0.35, 하한 0.6초) + guest.maxWaitingOrders 6(붐비면 안 옴). 가게 창(상단 '가게') = 바닥·기구·직원·가구. 디버그 '오프라인 1시간'. 저장 version 3 + floorLevel(없으면 놓인 가구가 다 들어가는 크기)·stationLevels·staffLevels.
- v3-M5(2026-11-04, Unity 미검증): 하우징. `GameSession.EditSpace`(CafeSpace.Cafe/Home) + `EditLayout` — 놓기·옮기기·보관·뒤집기·되돌리기는 지금 보는 공간에, 손님·분위기·좌석은 늘 카페(`Layout`). `Home`(6×6, config.home, 첫 확장 뒤), 아늑함(Coziness) → 오프라인 상한 +최대 1시간, 집을 볼 때 단짝 방문(Visitor, TakePhoto, 저장 photos). `CafeLayout.Flip/Clone/CopyFrom`, 되돌리기 스택 공간별 30. 인테리어(config.interiors: 벽지+바닥 한 벌, 분위기·테마 보너스, 그림 room_bg_{크기}[_{id}]·home_bg_{id}, sprite_layout.rooms[key]). 세트(config.sets, 같은 공간 5개 → 카페 손님 가중치 +1.5 / 집 아늑함 +30, setsDone). 화면: 상단 '꾸미기' 버튼 → 격자 + 도구 줄(뒤집기·되돌리기·사진·벽지·바닥·완료), 방 오른쪽 위 '집/카페', 사진 모드(UI 숨김 → persistentDataPath/photos), `GameGui.Decorate.cs`. 디버그 '단짝 방문'.
- v3-M5-2(2026-11-04, Unity 미검증): 벽 장식 10종(kind=wall, 벽 칸 (-1,y)/(x,-1), CafeLayout.Walls, 그림 {id}_L/_R, 그리기 순서 -6000 = 늘 바닥 가구 뒤, CafeRoomView.TryGuiToWall·PutWallMark) + 테이블 소품 6종(kind=tabletop, CafeLayout.Tabletops, 테이블과 같이 이동, 회수는 소품부터). 분위기·테마·좋아하는 것·세트·아늑함은 `CafeLayout.AllItems()`(바닥+벽+소품). 방 그림에서 벽 장식을 빼고 start.walls·home.startWalls로 걸어 줌(예전 저장 wallsInit=false면 한 번). 모델 `tools/design/decor_px.py`.
- 손님 단계적 등장·긴 성장 곡선(2026-11-04 밤, 전체 시뮬 제안 1·2): guests.json unlockStage 0/1/2(무리마다 8종 한 마리씩), config.guestStages.heartsNeeded [0,600,2000] = 카페 소문(누적 하트, GameSession.Reputation/GuestStage/OnGuestStageUp). 호감도 20/180. 기구 Lv1~10(150×2^(L−1), −7%·+15%/레벨, 3·7레벨에 한 칸, stationUpgrade.secondExtraSlotLevel), 직원 Lv1~8(0.85초까지). 경제 모델 v3 = docs/오늘의단골_경제모델_v3.xlsx ← tools/economy/build_econ_v3.py (SIM_TIMELINE_DIR로 PlaySessionSim 240분[Explicit] 기록). 목표: 하루 30분씩 2주.
- 후반 손 부담(전체 시뮬 제안 3, 2026-11-04 밤): 그릇 알바(StaffJob.Dish, 500코인) + 서빙·주방 알바 간격 2.2→0.75초(초반 레벨부터 빠르게). `LateGameLoadSim`(후반 카페에서 분당 85/60/30/15/0번 누를 때 수입) — 직원 들인 뒤 분당 30번이면 최대의 75%↑, 안 누르면 40%↑를 테스트로 지킴. '분당 85번'은 봇 버릇이었고 실제 부담은 중반(직원 Lv2~4)에만.
- 공간(2026-11-04, 사용자 "아직 좁아 보임" → 셋 다): 바닥 8×8 시작 → 10×10 → 12×12(config.expansion, 방 그림 room_bg_{8,10,12}[_인테리어], 6×6 없앰), CafeRoomView가 방을 화면 높이에 맞게 확대(폭 맞춤의 최대 1.6배) + 좌우 끌기(`Pan`, GameGui.RoomPointer: 누르고 끌면 이동·떼면 누르기), 아래 UI 축소(카운터 0.14·가구 바 0.075·정보 줄 0.034).
- 주문 시점·정보 줄(2026-11-04, Unity 확인 피드백): 방을 그리는 동안 `GameSession.ViewDrivesArrival` = true → 손님 Actor가 의자에 도착한 순간 `MarkArrived` → 주문(화면 없으면 walkInSeconds 2.5초, 신호가 없으면 guest.maxWalkSeconds 12초). 정보 줄 글이 길면 `GameGui.ScrollLabel`(휠·끌기로 옆으로, 가만히 두면 천천히 흐름, 끝에 ◀▶ 표시).
- 테이블 세트(2026-11-04, 사용자 제안 "테이블+의자 세트로, 방향이 이상함"): furniture kind=table + `chairs`(SetSeat id·dx·dy) → `CafeLayout.PlaceSet`/`SetTableOf`/`IsSetChair`/`TableIdAt`, 의자 칸을 눌러도 세트(GameSession.Norm), 옮기기·보관·되돌리기 세트째, 저장은 tableIds(세트 의자는 다시 만듦). 2인(뒤 의자 2)·4인(+앞 나무 스툴 2). 기본 의자는 붙은 테이블을 바라보는 그림(basic_chair_px/py/mx/my, CafeRoomView.ChairFacingId). 손님 그림은 앞만 봄(2D 한계, 그대로).
- **3/4 탑다운 전환(2026-11-04, 사용자 결정 "쿼터뷰 UI가 별로, 세로로 긴 화면 + 카피바라가 움직이게")**: 규칙·수치 그대로, 화면만. 칸 (x,y) 중심 = (x·48+24, −(y·24+12)), 뒷벽 띠 112px(벽 장식은 뒷벽 (x,−1)만, config.sideWalls=false, CafeLayout.SideWalls), 앞 데크 24px(입구 발매트 (W/2,H)·카운터). 바닥은 가로 7 고정·깊이 10 → 14 → 18(config.expansion.widths/depths, 비용 0/4000/15000). 방 그림 room_td_7x{10,14,18}[_인테리어]·home_td[_인테리어](7×7), 벽 장식 그림 {id}_W, 긴 테이블 table_wide(세트가 두 칸: FurnitureDef.extraTables, CafeLayout.IsSetExtraTable/SetExtraTablesOf). 2인 세트 = 긴 테이블 + 뒤 의자 2, 4인 = + 양옆 의자. 카메라는 폭에 맞추고 위아래로 끌기(CafeRoomView.Pan(dx,dy)). 사장님(카피바라)은 카운터 패널에서 빠지고 카페 안 앞 데크에 서 있다가 서빙(결제)될 때마다 그 손님 테이블 앞까지 걸어감(연출, 규칙 무관). 카운터 왼쪽은 직원 얼굴 세로 줄. 생성: tools/design/export_topdown.py, 미리보기 topdown_preview.py → docs/design/drafts/topdown_room_preview.png. 예전 쿼터뷰 그림(room_bg_*, 벽 _L/_R)은 지움(git 기록에 남음, export_room.py).
- **야외 장면(2026-11-04, 사용자 "야외 미리보기가 훨씬 좋다, 여기서 퀄리티 올리기")**: 방 그림을 `tools/design/outdoor_px.py`의 `wrap()`이 감쌈 — 뒤 숲 두 줄·지붕 처마·양옆 나무·건물 그림자, 앞 테라스(나무 데크·난간·계단·빈 파라솔 테이블 2·화분 상자, **장식만, 좌석 아님**), 정원(돌길·연못·입간판·가로등·벤치·우체통·버섯). 집(home_td)은 숲·덤불만. 도트 규칙: 빛은 왼쪽 위, 둥근 잎은 공 모양 명암 4단 + 베이어 디더링, 그림자는 바닥 색을 어둡게, 외곽선은 같은 계열 진한 색. 방 안 벽 밑에 부드러운 그림자. sprite_layout.garden = 앞 데크 아래 → 그림 끝 길이 → 손님은 정원 길 아래에서 걸어옴(바깥에선 2배 빠르게, 끝 36px에서 페이드). 화면 폭은 장면(444px)에 맞춤 → 카페가 예전보다 약 78% 크기. 실험 원본: tools/design/experiments/outdoor_mock.py.
- **실내 도트 규칙 통일(2026-11-05, 사용자 "실내 가구·손님도 같은 규칙")**: 가구(export_topdown.render_td) = 윗면 뒤·왼쪽 가장자리 밝게, 오른쪽 면·바닥 가까운 앞면(디더링) 어둡게, 바닥에 오른쪽 아래 그림자(키에 비례, 최대 6px, 가장자리 디더링, 실내색 (90,60,40) 알파 52 — 벽 밑 그림자와 같은 색, 러그 제외), 벽 장식도 벽에 2·3px 그림자. 손님·사장님 = `tools/design/shade_sprites.py`(원본 drafts → Sprites, 몇 번 돌려도 같음): 실루엣 가장자리 3px 띠에서만 오른쪽 아래 한 단 어둡게·왼쪽 위 살짝 밝게, 어두운 픽셀(외곽선·눈)은 그대로. 걷는 손님·사장님 발밑 그림자(CafeRoomView.DrawGroundShadow: 실내 따뜻한 색·바깥 차가운 색, 폴짝 뛰면 작아짐). 비교: docs/design/drafts/손님_명암_전후.png.
- **빛 효과(2026-11-05, 사용자 "2번 빛 효과")**: 흰 빛 그림 Sprites/Fx/light_pool·light_sun(알파 3단 디더링 = 도트답게 점점이 옅어짐) × 색·세기를 Unity에서 입힘. sprite_layout.lights = 빛 내는 가구(창문·둥근 창 = 햇살: 벽에서 바닥 오른쪽 아래로 빛줄기, 천창·조개 램프·벽 램프·초·촛대·벽난로·네온·수조 = 둘레 빛, 벽 램프는 벽에도 번짐). 촛불·벽난로는 깜빡임(flicker). CafeRoomView.DrawLights: 바닥·소품·벽 장식 위치에 그리기 순서 -6700(러그 위·가구 아래), 벽 번짐 -6100. 뒷벽 전구 줄 둘레는 방 그림에 따뜻한 빛을 구워 넣음. 집에서도 같음. 규칙·수치 무관(분위기 점수 그대로).
- **움직임(2026-11-05, 사용자 "3번 움직임")**: CafeRoomView.DrawAmbient — ① 정원·양옆 나무 잎은 방 그림에 굽지 않고 아틀라스(Sprites/Room/trees_td_7x{D}·trees_home, sprite_layout.rooms[].trees)로 따로 그려 1px씩 흔들림(바람이 위치마다 늦게 지나가는 물결, 뒤 숲은 지붕과 겹쳐 굽힌 채 그대로) ② 뒷벽 전구가 하나씩 다른 박자로 두 단계 밝기 ③ 연못 반짝임 별 3개(rooms[].pond) ④ 나비 3마리(분홍·노랑·하늘, 날개 두 장 번갈아, 정원 위 8자) — 카페만, 집은 나무·전구만. 그림 Sprites/Fx/butterfly_0·1·glint·bulb_glow. 미리보기 GIF: tools/design/motion_preview.py → docs/design/drafts/움직임_미리보기.gif. 연출만, 규칙 무관.
- **차분한 톤 + 굽은 정원 길(2026-11-05, 사용자 참고 이미지 "세로 아늑한 마을" → A안 결정)**: export_topdown이 `op.set_theme('muted')` + `wrap(winding=True)` — 세이지·카키 풀, 채도 낮춘 나무·물·지붕·꽃(꽃 무리 약 3배), S자 흙길 + 디딤돌, 정원을 가로지르는 개울 + 나무다리 + 갈대, 화단 2곳(잎 무더기 + 촘촘한 꽃). 실내·테라스 색은 그대로. 손님은 정원 길 점(sprite_layout.rooms[].walk, 아래 끝 → 계단)을 따라 걷고(CafeRoomView.GardenWalk/AddGardenWalk), 반짝임은 개울 위. 예전 쨍한 톤은 `THEMES['bright']`(set_theme('bright'), winding=False)로 남김. 비교: docs/design/drafts/차분한톤_전후.png (tools/design/experiments/muted_preview.py).
- **정원 생기(2026-11-05, 사용자 "B안 정원 생기")**: 연출만, 규칙·수치·주문 시점 무관. ① 다 먹고 나가는 손님이 30% 확률로 정원 벤치에 4.5초 앉았다 감(한 번에 한 명, Actor.Rest) ② 사장님이 8초 한가하면 정원 길로 내려가 왼쪽 화단 옆에서 3.5초 물 주기(물방울 drops_0/1), 배달이 생기면 바로 길 따라 돌아옴(_ownerGarden 0~3) ③ 개울 오리: 다리 왼쪽 엄마 + 새끼 둘 줄지어, 오른쪽 한 마리, 다리 밑으로는 안 감(DrawDucks, duck_0/1·duckling_0/1). 자리 데이터 sprite_layout.rooms[].hasLife·bench·bed·stream·bridgeX (outdoor_px.wrap info['life']). GIF 미리보기에 함께.
- **정원 가꾸기(C안, 2026-11-05, 사용자 "C안까지 진행")**: 규칙 추가. config.garden(plotsPerLevel [2,4,6], costs [600,2500,8000]) → GameSession.GardenLevel/OpenPlots/UpgradeGarden/PlaceGarden/RecallGarden/MoveGarden, 빈터 6곳(MaxPlots). 정원 가구 13종(kind=garden: 꽃밭·텃밭·캠핑 텐트·★그네 나무 / 새 물그릇 / 조개 분수·서핑보드·비치 의자·★작은 등대 / 과일 노점·빈티지 자전거·모닥불·★레트로 푸드트럭, ★=재화 20) → 카페 분위기·테마 수에 더해짐(좌석·좋아하는 것과 무관, 바닥엔 못 놓음). 저장 gardenLevel·garden. 그림 outdoor_px.GARDEN_DRAW → Sprites/Furniture/{id}, 빈터(흙+말뚝)는 방 그림에 구움, 위치 sprite_layout.rooms[].plots, 정원 길이 300(GARDEN_WIND). 화면: 정원 가구를 고르면 빈터 표시(열림 초록·잠김 회색·고름 노랑), 빈터 누르기 = 놓기/고르기/옮기기, 정보 줄 [회수], 가게 창 '정원' 줄(가꾸기). 모닥불·등대·푸드트럭은 빛. 테스트 2개(규칙·데이터) → 76개. 미리보기 docs/design/drafts/정원_빈터_미리보기.png.
- **손님 뒷모습(2026-11-05, 사용자 "캐릭터들이 앞만 보고 있는 게 맘에 안 든다")**: 임시 자동 생성 `tools/design/back_sprites.py` → Sprites/Guests/{id}_back.png (좌우 뒤집기 + 가장자리 털색으로 얼굴·배 무늬 덮기 + 색 있는 목도리 띠는 남김 + 뒤통수 선, 그다음 같은 명암). CafeRoomView: 위(안쪽)로 걸을 때 뒷모습(Walker.FacingAway), 오른쪽으로 걸을 땐 좌우 뒤집기, 앉으면 앞모습. 비교: docs/design/drafts/손님_뒷모습_자동.png. 본 제작에선 손으로 그린 뒷·옆모습으로 바꿈(§9-1). 함께 고친 것: Gem 변환 손님 11명의 몸 안 흰색이 투명(바닥이 비침) → `tools/design/fill_holes.py`로 원본 drafts의 안쪽 구멍을 따뜻한 흰색으로 메움(흰 고양이·토끼·펭귄 몸, 부엉이 배, 곰 주둥이, 안경알).
- 결정한 것(C안): 정원은 빈터(정해진 자리 6곳) 방식 — 바닥 격자로 하면 길·개울·나무를 피해 칸 계산이 복잡하고 화면도 어수선. 효과는 새 재화 없이 분위기·테마만(경제 순환 그대로). 재화 정원 가구 3종은 효과 없이 분위기 6~7(테마 마지막 장식 목표). 시뮬(봇): 빈터 2곳 43분·6곳 61분·재화 정원 가구 3종 53분(사람 어림 ×2.5 = 2.5시간쯤), 다른 이정표는 1~4분 늦어지는 정도. 남은 문제: 후반엔 분위기가 이미 포화(간격 1.1초·팁 32%)라 정원의 실제 효과가 거의 없고, 240분 코인 41만이 남음 → 정원 전용 보상 필요(제안만, 미결정).
- **빈터 다듬기 + 정원 선물(2026-11-05, 사용자 "1번: 정원 전용 보상 + 코인 쓸 곳")**: 빈터 Lv1~5(config.garden.plotLevelCoins [500,1500,4000,10000] + plotLevelTokens [50,150,400,900] = 놓인 정원 가구 테마의 재화, 테마 없으면 가장 많은 재화). 레벨은 빈터에 붙음(가구를 바꿔도 유지, 저장 gardenPlotLevels). 레벨마다 그 빈터 가구 분위기 +50%, 테마 수 +1(Lv = 가구 L개 몫). 정원 선물: 손님이 떠날 때 같은 테마(또는 테마 없는) 정원 가구가 놓인 빈터 레벨 합 × 5%(최대 50%) 확률로 하트 +1(GameSession.FinishVisit, Visit.GardenGift → 화면에선 그 손님이 꼭 정원 벤치에 쉬었다 감, Metrics.gardenGifts). 화면: 놓인 정원 가구를 누르면 정보 줄에 빈터 Lv·다듬기 비용·선물 확률 + [다듬기]/[회수]. 테스트 77개.
- 결정한 것(빈터 다듬기): 처음엔 재화 3종 '각각'이었으나 시뮬에서 세 가지를 동시에 모으기 어려워 막힘 → 놓인 가구 테마 하나로. 시뮬 봇이 같은 상위 가구를 1,000번 넘게 사던 버릇(재화·코인이 거기 다 빠져 숫자가 왜곡)을 종류당 2개로 막음 → 그 결과 '진짜' 문제가 드러남: 재화가 크게 남아돎(240분 1만 3천). 그래서 다듬기는 코인은 적게(빈터 하나 1.6만)·재화는 많이(1,500). 시뮬(봇): 다듬기 없을 때 대비 기구 Lv10 137→155분, 직원 최고 167→187분(사람 어림 약 2주 → 2주 반), 단짝 24명 97→90분, 240분 남은 코인 38만→28만. 남은 문제: 재화 과잉(단짝 방문마다 2개) — 재화 쓸 곳 또는 획득량 조정은 다음 결정.
- 재화 획득 줄임(2026-11-05, 사용자 "A부터"): config.affection.tokensPerVisit [0,1,2] → [0,1,1](단짝도 방문마다 1개). 시뮬(봇): 240분 남은 재화 1만 3천 → 3,800, 빈터 레벨 합 29/30(거의 다 다듬음), 기구 Lv10 148분·직원 최고 182분·단짝 24명 91분(큰 변화 없음).
- **텃밭(2026-11-05, 사용자 "재배·수확으로 재화 쓸 곳, 심플하게 2~3 진행")**: 재배 밭 4종(kind=garden + crop/growSeconds/seedCost/seedTokens: 딸기밭 숲·찻잎 밭 바다·커피나무 레트로 = 씨앗 재화 8, 밀밭 = 씨앗 코인 30, 자라는 120~210초)을 정원 빈터에 놓음 → 빈 밭 누르기 = 심기 → 단계 0~2 그림 → 다 자라면 재료 아이콘이 통통 → 누르기 = 수확(config.garden.harvestBase 2 + 빈터 레벨 − 1) → 재료(strawberry·tea_leaf·coffee_bean·flour, config.garden.ingredients[].menus). 재료가 들어간 메뉴를 서빙하면 1개 자동으로 써서 가격 +50%·하트 +1(Visit/Payment.Ingredient), 없어도 주문은 그대로. 물 주기·시듦 없음, 플레이 중에만 자람. 회수하면 심은 것 사라짐. 저장 cropLeft·ingredients. 그림 outdoor_px.g_crop/crop_stage_sprite → {id}_s0~s2·{id}·crop_soil, 아이콘 ing_*(icons_px.py). 정보 줄: 상태(남은 시간)·보관 재료·들어가는 메뉴 + [심기]/[수확]/[다듬기]. 디버그 '텃밭 다 자라기'. 테스트 79개.
- 결정한 것(텃밭): 스타듀식 전체(씨앗 상점·물 주기·창고·재료 부족 시 주문 불가)는 규모가 커지고 '실패 없음' 원칙과 부딪혀, 정원 빈터 가구 + 누르기 두 번(심기·수확) + 보너스만 주는 재료로 심플하게. 시뮬(봇, 밭 2개): 240분 수확 107번·재료 529개 사용(서빙의 약 4%), 번 코인 +3%, 기구 Lv10 148→145분·직원 최고 182→177분, 씨앗으로 재화 약 860개 사용. 효과가 작으면 수확량·보너스를 올리면 됨(플레이테스트로 판단).
- UI 시안 v4(2026-11-05, 시안만·게임 코드 그대로): tools/design/ui_mock_v4.py → docs/design/drafts/UI시안_{장사,꾸미기,가게,수첩,정원}.png + UI시안_v4_전체.png. 떠 있는 알약 HUD(코인·분위기·재화·소문 막대) + 오른쪽 둥근 버튼(가게·손님·꾸미기·집) + 나무 카운터(주문표·완성 선반·조리 기구 둥근 칸) / 꾸미기 = 도구 줄 + 격자 + 아래 시트(종류 탭·카드) / 가게 = 아래 시트 + 탭(바닥·정원·조리 기구·직원) + 카드(레벨 칸·올리기) / 손님 수첩 = 소문 막대 + 테마 탭 + 4열 카드(호감 단계 배지·하트 막대, 안 온 손님은 실루엣) + 아래 상세 카드 / 정원 = 카운터 접힘(주문·완성 수만) + 빈터 얇은 카드(수확·다듬기·회수). 
- 결정한 것(UI v4, 2026-11-05, 사용자 "셋 다 추천대로"): ① 가구 바는 꾸미기 모드·집에서만(장사 화면은 손님·주문만, 처음엔 '[꾸미기]에서 가구를 사요' 카드) ② 늘 있던 정보 줄 → 고른 게 있을 때(가구·빈터·바 칸, 꾸미기·집, 첫 구매 전)만 카운터 위에 뜨는 종이 카드(GameGui.HasInfoCard/DrawInfoCard, CardH 0.064) ③ 정원을 볼 때(CafeRoomView.ViewingGarden: 화면 가운데가 앞 데크보다 30px 넘게 아래, 30px 여유) 카운터가 한 줄로 접힘('주문 N · 완성 N' + [▲ 카운터] = ScrollToCafe). 코드에 반영(Unity 미검증), 나머지 시안(알약 HUD·둥근 버튼·가게 탭·수첩 카드)은 Unity 확인 뒤 옮김.
- **UI v4 나머지 옮김(2026-11-06, 사용자 "UI 시안 남은 것 옮기기")**: ① 위 HUD = 알약(ui_pill, PixelSkin.PillSlice 5, GameGui.PillPanel/DrawPill): 1줄 코인·분위기(집 = 아늑함)·재화 3종, 2줄 소문 막대(다음 무리까지) + 손님 수, TopH 0.112→0.092 ② 버튼(가게·손님·꾸미기·집/카페·설정)은 방 오른쪽 둥근 버튼 줄(ui_round + 아이콘 btn_shop·btn_book·btn_brush·btn_home·btn_gear, GameGui.RoundButton, DrawRoomButtons — 꾸미기 켜면 금색 '완료', 집에선 커피잔 '카페') ③ 가게 창 탭 6개(바닥·정원·조리 기구·직원·마을·가구, _shopTab, 일꾼 사무소는 직원 탭으로 엶) ④ 손님 수첩 = 소문 막대 + 테마 탭(전체·숲·바다·레트로) + 4열 카드(호감 배지 처음/친구/단짝·초상·이름·하트 막대, 안 온 손님은 실루엣 + '소문 N') + 누르면 아래 상세 카드(초상·하트·좋아하는 것·테마·방문·재화·사진·한마디). 그림: ui_px.py·icons_px.py. Unity 미검증. 게임 코드 미리보기(배치 숫자·실제 그림·Galmuri 폰트로 1080×1920 세 장): tools/design/ui_preview_v4.py → docs/design/drafts/UI_v4_게임코드_미리보기.png — 이걸로 찾아 고침: 가게 탭 글자 넘침(탭 이름 짧게 ui.tab_*: 바닥·정원·기구·직원·마을·가구), 기구 설명 줄이 버튼 밑으로 잘림(레벨은 이름 옆, 비용은 버튼 위, ui.station_row 짧게). 꾸미기·지도 미리보기 추가(같은 스크립트 두 번째 인자 → docs/design/drafts/UI_v4_꾸미기_지도_미리보기.png) — 이걸로 고침: 꾸미기 중 카운터가 화면을 많이 먹음 → 꾸미기·집에서도 카운터 한 줄로 접힘(CounterFolded = ShowBar || ViewingGarden, [▲ 카운터] = 꾸미기 끝내기/카페로/카페 쪽으로), 잠긴 시설 이름표가 화면 밖으로 넘침 → 짧은 조건(unlock_short.*: 소문 600 등, 긴 문장은 누를 때 알림) + 화면 안으로 당김. 지도를 줄일수록 오른쪽 둥근 버튼이 작고 반투명(사용자 "버튼 작게 반투명하게"): u = (1 − 배율)/0.4 → 크기 ×1~0.7·투명도 1~0.55·간격 1.5~1.15, 반 넘게 줄이면 이름 숨김(CafeRoomView.Zoom, DrawRoomButtons, RoundButton은 바깥 GUI.color 투명도 유지). 미리보기 셋째 장(원두 가게·재료 창고·정원 빈터 카드·집, 세 번째 인자 → docs/design/drafts/UI_v4_시설_정원_집_미리보기.png, 카운터도 코드 그대로) — 이걸로 고침: 원두 등급 칸 글자가 12px까지 작아짐 → 칸엔 숫자만(이름은 위·아래 줄), 집 화면 아래 절반이 빈 숲색 → 집 앞마당(outdoor_px.HOME_YARD 420: 흙길·화단 둘·나무·덤불·우체통·벤치·가로등) + 안전장치로 그림이 화면보다 짧으면 높이에 맞춤(PlaceCamera).
- **처음 하는 사람 안내(2026-11-06, "다음 진행" — 기능이 늘었는데 처음 켠 사람에게 무엇부터 누를지 알려 주는 게 없었음)**: GameSession.GuideStep = 저장되는 진행 기록(Metrics.ticketsStarted·guestsServed·itemsBought·stationUpgrades·mapViewed·FloorLevel)으로 지금 할 일 하나: tap_ticket(주문표, 손님이 주문했을 때만) → serve(완성 선반, 다 만들어졌을 때만) → decorate(꾸미기 버튼 → 꾸미기 중엔 가구 바, guide.buy_seat) → upgrade(가게 버튼, 손님 8명 뒤) → map(첫 확장 뒤, 지도를 0.8배 아래로 줄이면 MarkMapViewed) → null. 규칙 무관, 새 저장 필드 없음(Metrics에 두 칸). GameGui.DrawGuide: 빨간 화살표(guide_arrow, 오른쪽 버튼 줄이면 guide_arrow_r로 왼쪽에서) + 크고 굵은 말풍선, 가리킬 자리는 그릴 때 Mark("rail"/"shelf"/"bar"/"shop"/"decorate")로 기록(접힌 카운터 등 안 보이면 쉼), 창이 열려 있으면 숨김. 테스트 83개. 미리보기 docs/design/drafts/UI_v4_처음안내_미리보기.png(ui_preview_v4.py 네 번째 인자) — 미리보기로 고침: 화살표·글자가 작아 눈에 안 띔 → 크게·굵게, 꾸미기 버튼 화살표가 윗 버튼을 덮음 → 오른쪽 버튼 줄은 옆에서 가리킴.
- **손님 이야기(2026-11-06, 사용자 "이야기 거리 추가")**: 손님 24명 × 2편 = 48편 — 친구(2단계) '이야기'(그 손님의 짧은 일상), 단짝(3단계) '편지'(사장님 카피바라에게). 원본 docs/design/guest_stories.json(성격·소품·테마를 이어 씀) → build_v3_data.py가 texts_ko story.{id}.2/3. 열리는 건 호감도 단계 그대로(새 규칙·재화 없음), 읽음만 저장(storiesRead "id.단계", GameSession.HasStory/IsStoryRead/HasUnreadStory/UnreadStories/MarkStoryRead, StoryFriend 2·StoryBestie 3). 화면: 수첩 상세 카드 오른쪽 [이야기]·[편지](안 열렸으면 '친구가 되면'·'단짝이 되면', 안 읽었으면 주황), 카드·'손님' 둥근 버튼에 빨간 점, 읽기 창 Panel.Story(손님 큰 그림 + 글 길이에 맞춘 종이, 편지는 크림색). 토스트 level_2/3 문구에 이야기·편지 알림(단짝 '2개씩' 낡은 문구도 고침). 수첩 상세는 3줄로(한마디는 이야기·말풍선으로). 테스트 85개. 미리보기 docs/design/drafts/UI_v4_손님이야기_미리보기.png(ui_preview_v4.py 다섯 번째 인자) — 미리보기로 고침: 상세 하트 줄이 버튼과 겹침·3·4줄이 12px로 작아짐 → 3줄 + 칸에 맞춰 줄임, 짧은 글에 빈 종이가 김 → 글 길이에 맞춤.
- Unity 확인 준비(2026-11-06): GameSession.DebugPreset(1 = 중반, 2 = 후반) — 코인·재화만 채우고 실제 구매 함수로 확장·기구·직원·정원(텃밭 심기)·하트(소문 단계)·원두·마을을 사서 만듦 + 진행 기록(guestsServed·ticketsStarted·mapViewed)도 맞춤(일꾼 사무소 조건·처음 안내). 디버그 창 '중반 상태'·'후반 상태'. 테스트 84개. docs/unity-check-v3.md 맨 위에 '★ 빠른 확인 순서(30분)' + 비교할 미리보기 그림.
- **실내 가구 손그림(2026-11-06, 사용자 "졸라구리다" → 가구 그림 자체·손님과 크기 안 맞음)**: 복셀(6px 블록) 대신 `tools/design/interior_px.py`(마을·정원과 같은 1px 손그림 규칙)로 바닥 가구·좌석·테이블·의자 4방향·테이블 소품·벽 장식 10종 전부(51장). export_topdown이 interior_px.DRAW/WALL_DRAW를 먼저 씀(복셀은 없는 것만). 크기: 의자 앉는 판 9px·등받이 26px, 테이블 윗면 16px(손님 48px 기준), 장식은 한 칸 폭 안. 테이블 바로 뒤 자리 손님은 CafeRoomView.SitPos가 테이블 쪽으로 17px 당김(TuckIn, 집도 같음) → 테이블 윗면이 아랫몸을 가려 앉은 모습. seatLift 값 바뀜(sprite_layout). 천창(skylight)은 바닥에 비친 햇빛 네모(flat). 비교: docs/design/drafts/실내가구_전후.png, 전체 지도: tools/design/full_map_preview.py → docs/design/drafts/전체지도_완성_미리보기.png. Unity 미검증.
- 폰 빌드 준비(2026-11-06): 세로 고정(Player Settings, 가로·거꾸로 회전 끔), 안전 영역 = 방 그림은 화면 전체·누르는 UI만 `Screen.safeArea` 안(GameGui.SafeTop/SafeBottom/RoomTop, 토스트·창도), 앱 아이콘 Assets/Art/AppIcon(app_icon_1024 + Android 적응형 bg/fg_432, tools/design/app_icon_px.py). 아이콘 연결·앱 이름·패키지 이름·키스토어는 Unity에서 손으로 — docs/phone-build.md. 결정한 것: Product Name은 지금 안 바꿈(바꾸면 에디터 저장 폴더가 바뀌어 진행이 사라짐, 빌드 직전에 '오늘의 단골'). 패키지 이름은 출시 전 사용자가 정함.
- Gemini 요청서(2026-11-05, 손님 뒷·옆모습 + 사장님 앞·뒤): docs/design/gemini-request-back-side.md (복사용 요청 글·종류별 이름·확인 목록·받은 뒤 할 일), 참고 그림 docs/design/gem_refs/request/ref_{종류}.png(tools/design/make_gem_request.py, 앞모습 8배 + 이름표). 배경을 연한 초록(#BEE2C4)·그림자 없이로 요청 — 크림 배경은 흰 털과 가까워 변환 때 흰 몸이 지워졌음.
- Gemini 뒷·옆모습 받기 시작(2026-11-05): `tools/design/import_gem_views.py <시트> <back|side> <id들>` = sheet_to_px → 초록 번짐 지우기(밝고 초록이 도드라진 점 → 둘레 색, 진한 초록 목걸이는 그대로) → 안쪽 구멍 메우기 → 손보정(TOUCH: 줄이며 묻힌 얇은 소품) → 원본 docs/design/drafts/guests_views/guest_{id}_{view}.png → 명암 → Sprites/Guests/{id}_back|_side.png. 받은 시트 docs/design/gem_refs/{back,side}_{종류}.png. 완료: 고양이·강아지·토끼·펭귄·곰·부엉이·고슴도치·다람쥐 = 손님 24명 전부(밤톨 옆모습 안경 다시 찍기, 부엉이·고슴도치 옆모습은 오른쪽을 봐서 SIDE_FLIP으로 뒤집음, 고슴도치 뒷모습에 비친 얼굴 가장자리 → 가시 색·밤송이 꽃 다시 찍기·동글 흰 모자(연한 초록이라 번짐 지우기에 회색이 됨) 되살림, 부엉 박사 뒷모습 얼굴 지움, 하양·꿀단지·몽실 뒷모습은 Gemini가 얼굴을 그려 털색으로 지움, 뿌우 튜브 빨간 줄, 손보정: 모카 목걸이, 보리 스카프, 해랑 선글라스·파란 머리띠·귀마개 — TOUCH의 fill·recolor). 비교 시트 tools/design/views_sheet.py <종류>. back_sprites.py는 받은 뒷모습이 있으면 건너뜀. CafeRoomView: 옆으로 걸으면 옆모습(Walker.Sideways, 왼쪽을 봄 → 오른쪽이면 뒤집기) > 위로 걸으면 뒷모습 > 앞모습, 그림이 없으면 앞모습. 비교 docs/design/drafts/손님_뒷옆모습_고양이.png.
- 사장님 걷는 그림(2026-11-05, Gemini): `tools/design/import_owner_views.py` → Sprites/Owner/owner_front·owner_back·owner_side(48×58, 키 56px, 색 32개 — 14개면 빨간 스카프·초록 앞치마 끈이 묻힘, 초록 번짐 지우기는 앞치마까지 지워서 안 함, 뒷모습 스카프·끈 색 손보정). sheet_to_px.py에 PX_FIT·PX_CANVAS 환경 변수. CafeRoomView.DrawOwner: 걸을 때 옆 → owner_side(왼쪽을 봄, 오른쪽이면 뒤집기)·위로 → owner_back·아래로 → owner_front, 서 있거나 물 줄 땐 앉은 옆모습 owner_base 그대로. 받은 앉은 뒷모습(gem_refs/owner_back_sit.png)은 지금 안 씀. 비교 docs/design/drafts/사장님_앞뒤옆모습.png. 걷는 방향 미리보기 GIF: tools/design/walk_views_preview.py → docs/design/drafts/걷는방향_미리보기.gif(CafeRoomView와 같은 방향 규칙, 손님 셋 + 사장님 배달).
- **마을 가꾸기(2026-11-05, 사용자 "후반 코인 쓸 곳" → 마을 가꾸기 선택)**: 정원 아래 마을 띠(outdoor_px.wrap(village=True), 높이 270, `tools/design/village_px.py`) — 돌길 + 공사터 10곳(흙·말뚝·빈 팻말, 방 그림에 구움) + 나무·가로등. config.village.projects 10개를 정해진 순서로 코인만 들여 지음(게시판 1.5만·우물 2.5만·빵집 4만·꽃집 6만·시장 노점 8.5만·분수 광장 11.5만·풍차 15만·작은 도서관 20만·시계탑 26만·기차역 35만, 합계 130만), 바닥을 가장 넓힌 뒤(unlockFloorLevel 2)부터. 효과는 분위기 +3~12(합 75). GameSession.VillageLevel/NextVillage/BuildVillage/VillageUnlocked, 저장 villageLevel. 그림 Sprites/Furniture/v_{id}(마당 돌 포장이 공사터를 덮음), 자리 sprite_layout.rooms[].village·villageTop. CafeRoomView.DrawVillage(지은 것만), 마을 길에선 손님이 4배 빠르게(주문까지 시간 거의 그대로). 가게 창 '마을' 줄(다음 건물·분위기·N/10·[짓기]). 테스트 81개. 미리보기 docs/design/drafts/마을_미리보기.png(5채/10채).
- 마을 다시 그림(2026-11-06, 사용자 "마을 퀄리티가 너무 떨어진다"): 정면 그림·회색 마당·큰 돌길·빈 공사터 10곳 바둑판 → 카페와 같은 3/4 탑다운(위에서 본 물결 기와 지붕 + 짧은 앞벽 + 처마 밑·오른쪽 아래 그림자) + 건물마다 소품(통·상자·화분·벤치·자루·여행 가방), 배경은 정원과 같은 흙 큰길 + 살짝 굽은 골목 3줄 + 골목 앞 낮은 울타리·꽃 + 가장자리 나무(village_px.ground, 띠 높이 280). 공사터는 방 그림에 굽지 않고 다음에 지을 자리 하나만 v_lot으로 그림(CafeRoomView.DrawVillage, 마을이 열렸을 때). 미리보기 docs/design/drafts/마을_미리보기.png(0채·4채·10채).
- **지도 확대·축소 + 회색 미리보기 + 누르면 사장님이 걸어감(2026-11-06, 사용자 참고 게임 "전체 지도를 손으로 확대·축소·이동" → "시뮬 돌려가며 최적으로")**: CafeRoomView `_zoom`(1 = 폭 맞춤, MinZoom 0.6 ~ MaxZoom 2.4) + `ZoomAt(gui, factor)`(손가락 아래 땅이 그대로), 두 손가락 = `UpdatePinch`(새 Input System Touchscreen, `#if ENABLE_INPUT_SYSTEM`, asmdef에 Unity.InputSystem 참조 — 컴파일 검사엔 없음) + 두 손가락 끌기 이동, 마우스 휠 = 확대·축소(GameGui.RoomPointer, Pinching 중엔 누르기 없음). 장면 밖 배경 = 짙은 숲색. 마을: 안 지은 건물은 회색 미리보기 v_{id}_ghost(village_px.ghost, 다음 것만 진하게, 잠겨 있으면 더 옅게), v_lot 없앰. 빈 바닥·바깥 땅을 누르면(꾸미기·집·고른 것 없을 때) `WalkOwnerTo` — 카페 안 = 칸 길 찾기, 바깥 = 정원·마을 길을 따라, 반짝임 표시, 5초 머물다 돌아옴(_ownerGarden 4·5), 배달이 생기면 바로 배달(바깥이면 길 따라 올라옴), 물 주는 중엔 무시. 연출만, 규칙 무관. 미리보기 GIF tools/design/map_preview.py → docs/design/drafts/지도_미리보기.gif.
- 결정한 것(지도): 참고 게임처럼 쿼터뷰 대각선 4방향으로 바꾸지 않음 — 우리는 탑다운 앞·뒤·옆 그림을 이미 다 갖춤. 가장 작게 줄이는 배율은 0.6(미리보기 시뮬: 장면 전체 높이에 맞추면 9:16 화면 양옆 2/3가 비어 지도가 가는 띠). 공사터 '다음 자리 하나만' → 안 지은 건물 전부 회색 미리보기(지도로 둘러볼 때 목표가 보이게). 버튼을 지도 건물로 옮기는 것(참고 게임 3번)·지도 좌우 넓히기는 보류.
- **지도 좌우 넓히기 + 지도 시설(2026-11-06, 사용자 "지도 좌우로 넓히기 + 참고 게임처럼 단계가 되면 사장님 집·원두집·재료집이 열려서 누르면 들어감")**: `tools/design/map_px.py` widen() — wrap()이 만든 세로 띠(444) 양옆에 236px씩(장면 916) 시골 땅(바깥 숲 줄·세로 흙길·연못·채소밭·꽃밭·장작·가로등·덤불), 이음매는 풀끼리만 베이어로 섞음, info x 좌표를 옮김. 시설 5종(config.map.facilities: 가구 공방 always → 꾸미기 / 일꾼 사무소 손님 30명 → 가게 창 / 사장님 집 확장 1번 → 집 / 재료 창고 정원 1단계 → 재료 창고 창 / 원두 가게 소문 1단계 → 원두 가게 창), 그림 f_{id}·f_{id}_ghost(잠김 회색), 자리 sprite_layout.rooms[].facilities·viewW(444). GameSession.IsFacilityOpen/FacilityDefOf. 원두 등급(config.beans: 0~5, 3천/1만/3만/8만/20만 + 레트로 티켓 0/50/250/600/1000, 등급마다 커피머신 메뉴 +12%, PriceMultiplierFor에 곱함, 저장 beanGrade). CafeRoomView: 처음 배율은 가운데 띠 폭(ViewWidth), 가장 작게 = 지도 폭 전체(MinZoomFor), DrawFacilities·TryGuiToFacility·FacilityLabels·ScrollToGarden. GameGui: 건물 아래 이름표(잠기면 회색 + 조건), 열리면 토스트, 누르면 OpenFacility(잠기면 조건 토스트), 창 Panel.Roastery·Farm. 위 버튼(가게·꾸미기·집)도 그대로. 테스트 82개. 미리보기 GIF docs/design/drafts/지도_미리보기.gif.
- 결정한 것(지도 시설): 새 기능은 원두 가게 하나만(나머지 시설은 있던 기능의 입구 — 규모를 키우지 않고 '지도에서 찾아 들어가는' 맛만). 위 버튼은 남김(처음 하는 사람이 기능을 못 찾지 않게). 시뮬(봇): 원두 1등급 55분·2등급 85분·3등급 171~177분, 4·5등급은 마을과 함께 긴 목표, 240분 남은 코인 10.6만 → 0.9만(코인 쓸 곳이 더 생김), 다른 이정표는 거의 그대로(직원 최고 183.8 → 185.3분). 레트로 티켓은 여전히 1,500개 남음(4·5등급이 코인에 막힘) → 재화 쓸 곳은 다음 결정.
- 재화 양 줄이기(2026-11-06, 사용자 "재화 어떻게 하지, 구조가 복잡해지는 건 원하지 않음"): 새 쓸 곳·재화 합치기 없이 양만 — config.affection.tokenEveryVisits 2(친구·단짝 방문 2번에 1개, GiveAffection). 시뮬(봇 240분, SIM_TOKEN_EVERY로 비교): 매번 = 번 것 1만 2천·남음 3,500(계속 쌓임)·빈터 레벨 28/30 / 2번마다 = 6천·남음 1,750·빈터 22/30(240분 뒤에도 쓸 곳이 남음) / 3번마다 = 4천·남음 530·재화 정원 가구 하나를 못 삼. 기구 Lv10 146.7→140.8분·직원 최고 185.3→173.0분(빈터 다듬기 코인이 덜 빠져 오히려 빨라짐).
- 결정한 것(마을 가꾸기): 효과를 숫자로 키우지 않고 '보이는 마을'을 보상으로 — 후반엔 분위기가 이미 포화(간격 1.1초·팁 32%)라 숫자 효과는 체감이 없고, 오프라인 확정 규칙(10%·4시간)도 건드리지 않음. 한 번에 하나씩 정해진 순서(카페에 가까운 줄부터)라 화면이 차근차근 채워짐. 장면이 아래로 270px 길어짐(카메라는 그림 크기로 자동). 시뮬(봇): 첫 건물 116.9분(코인이 값의 2배 쌓였을 때), 240분에 5/10, 남은 코인 33만 → 10.6만, 직원 최고 176.7→183.8분(조금 늦어짐). 나머지 5채(107.5만)는 봇 기준 3~4시간 더 = 사람 어림 2주 목표 뒤 몇 주의 긴 목표.
- 결정한 것(정원 생기): 들어오는 손님은 산책시키지 않음(주문이 늦어져 템포가 바뀜) → 나가는 손님만 벤치. 사장님 물 주기는 배달보다 늘 뒤(배달 생기면 즉시 복귀).
- 결정한 것(색감): 쨍한 초록 → 차분한 세이지 톤. 이유: 오래 켜 두는 힐링 게임이라 눈이 편하고, 바탕이 차분하면 손님·가구·말풍선이 앞으로 나와 보이며, 크림색 실내와 이어짐. 대신 심심하지 않게 꽃·화단으로 포인트 색. 폰에서 칙칙하면 GRASS 값만 올림.
- 결정한 것(도트 규칙): 손님 명암을 실루엣 전체(공 모양)로 하면 머리 큰 캐릭터 얼굴 가운데에 그늘이 생겨, 가장자리 3px 띠로 제한. 그림자 색은 실내 따뜻한 갈색·바깥 차가운 청록(같은 '바닥을 어둡게' 규칙, 장소 색감에 맞춤).
- 결정한 것(탑다운): 쿼터뷰(2:1 마름모) → 3/4 탑다운. 이유: 세로 화면에 마름모는 좌우가 남고 위아래가 빔 + 벽 두 면이 화면을 먹음 → 탑다운은 세로로 길게 늘릴 수 있음. 옆벽 없이 뒷벽만(벽 장식 칸 줄어듦: 쿼터뷰 양쪽 벽 → 뒷벽 7칸). 확장은 앞쪽으로 깊이만(가로 7은 폰 폭에 맞춤). 사장님 자동 걷기(직접 조종 대신 — 누르는 일은 카운터 그대로, 손 부담 안 늘림).
- 결정한 것(M5): 벽지·바닥은 한 벌(그림 수 줄이기). 방 그림의 벽 장식(메뉴판·창문·시계…)은 가구로 바꿔 옮기고 뺄 수 있게. 테이블 소품도 옆 좌석 '좋아하는 것'으로 침. 단짝은 집을 보고 있을 때만 옴(집에 들를 이유). 카페에 앉은 손님은 집에 못 옴. 되돌리기는 구매를 안 되돌림. enum 이름은 Unity `Space`와 겹쳐 `CafeSpace`.
- 결정한 것(M4): 확장은 앞쪽(입구 쪽)으로 — 뒷벽 기준 좌표라 놓인 가구가 그대로. 직원은 사람보다 느리게(3초). 좌석 수가 손님 빈도에 반영(안 하면 의자가 쓸모없음). 붐비면 손님이 안 옴(기다리다 화내는 실패 대신).
- 결정한 것(M3): 레시피 마지막 단계는 기구 하나(토핑대)로 합침. 단짝 사진·전용 가구는 그림이 필요해 M5로. 친해지면 좋아하는 것을 알려줌(수첩·한마디). 하트 기준은 시뮬로 5/20 → 15/80.
- 결정한 것: ~~기구가 완성품을 들고 있는 동안은 다음 주문을 못 넣음~~ → (11-04 손맛 시뮬) 완성품 선반 3칸 + 서빙 즉시 결제로 변경. 선반 덕에 '기구 먼저 돌리고 서빙' 순서가 실력이 됨(느긋 플레이어 밀림 4.9→0.9). 카운터 위 줄 = 주문표 레일 + 선반(누르면 서빙), 기구 칸은 선반이 꽉 찰 때만 노랑 '선반 가득'. 늦게 서빙해도 실패 없음(팁만 없음). 빈 그릇은 좌석을 막지만 12초 뒤 저절로 치워짐(실패·감점 아님, 느긋 플레이어 손해 2% 이내 — 손맛 시뮬). 러시는 시간 고정 주기(무작위 아님). 도착 간격 3.5초(6초는 좌석이 놀았음, PacingSim).

## 디자인 현황 (2026-11-03)
- 확정 스타일: 쿼터뷰 도트. 손님 48px · 같은 계열 얇은 외곽선 · 큰 머리 · 점 눈 · 명암 1단 · 따뜻한 팔레트. 가구는 복셀 모델 → 쿼터뷰 도트(윗면 밝게/왼쪽 기본/오른쪽 어둡게).
- 사장님: 카피바라(앉은 옆모습, 빨간 스카프+앞치마, 머리 위 커피콩). v2 = Gemini 시안을 다시 찍은 버전. v1은 docs/design/drafts/owner/v1_rejected.
- 초안: 손님 24/24 (스크립트 6: dog_a, dog_b, rabbit_a, cat_a, cat_b, penguin_a / Gem 변환 18: drafts/guests_gem), 가구 30/30, 사장님 3종. 모두 docs/design/drafts.
- 고슴도치: 첫 Gem 시안(꿀이·도토리·솔이)은 설계와 달라 기각(gem_refs/hedgehogs_v1_rejected.png) → 설계대로 다시 받은 시안(밤송이·가시·동글)을 24색 변환 + hedgehog_touchup.py로 소품 손보정.
- 손님 24명 설계(취향·성격·힌트): docs/design/guests_v1.json, Notion "손님 설계 v1 (24명)".
- 스프라이트 연결(2026-11-03, Unity 미검증): `Assets/Resources/Sprites/{Guests,Furniture,Owner}/{id}.png`(드래프트 복사본, 접두사 없음, table.png 포함). `SpriteLibrary`가 id로 로드, 없으면 도형. `Assets/Editor/PixelSpriteImporter.cs`가 점 필터·무압축 설정. 디버그 패널 '화면: 도형/도트 그림' 토글(기본 도형 = 명세 유지). 격자에서는 모든 그림을 같은 정수 배율(칸/48px)로 아래 정렬, 키 큰 가구는 위 칸으로 넘침.
- Mac 첫 실행 확인(2026-11-03): 컴파일·플레이·도트 모드 정상, 단골 2명까지 진행. 도트 모드 라벨 수정 확인, EditMode 테스트 25개 통과, ProjectSettings·Packages 커밋(df733f3).
- Unity 확인 가이드(v3 전체): docs/unity-check-v3.md
- 플레이테스트 도구: 디버그 '지표 복사'(클립보드 + persistentDataPath/playtest_log.txt), 가이드 docs/playtest-guide.md, Notion「플레이테스트 기록」DB(collection://41d72755-9ad8-45dd-a07d-f110d5bc74f2).
- 결정한 것(2026-11-03): 격자 프로토타입이 "할 맛이 안 난다"는 본인 플레이 결과로, 본 제작의 '쿼터뷰 화면 전환'을 플레이테스트 앞으로 당김. 규칙·수치는 그대로, 화면만 교체. 격자 화면은 디버그용으로 유지.
- 쿼터뷰 방 1단계(2026-11-03, Unity 미검증): `Game/Room/CafeRoomView`가 월드 스프라이트로 방·가구·테이블·손님·자리 범위를 그림(월드 1 = 1픽셀, 칸 중심 ((x-y)*24, -(x+y)*12), 카메라 정수 배율). 입력·말풍선·선택 정보는 GameGui.DrawRoomOverlay. 배치 데이터 `Resources/Data/sprite_layout.json`과 `Sprites/Room/room_bg.png`는 `tools/design/export_room.py`로 생성. 디버그 '화면' 버튼: 쿼터뷰 방 → 격자+도형 → 격자+도트.
- 쿼터뷰 2단계 가구 바(2026-11-03, Unity 미검증): GameGui.DrawFurnitureBar — 화면 맨 아래, 가구 종류별 칸(보유 ×N / 가격 / 확장 후), 화살표로 넘김. 칸 누르기 → 정보 줄(이름·효과) → 보유 있으면 바닥 누르기로 놓기(남으면 계속 놓기), 없으면 [구매] 후 놓기. 놓인 가구 누르면 [회수]/[취소]. 방 화면 영역 높이는 방 그림 크기에 맞춤.
- 쿼터뷰 3단계(2026-11-03, Unity 미검증): 말풍선(주문 중 = 메뉴 아이콘, 식사 중 = …, 떠날 때 = 하트/웃음/무표정 + 코인), 손님·말풍선 누르면 힌트 대사 풍선 4초, 대기 손님은 방 앞 모서리 밖(EntranceCell = (W,H))에 서서 이름·자동 착석 초 표시 → 누르면 빈 테이블 노란 강조 → 테이블 누르기. 식사 중·대기 손님 1px 까딱임. 상단 HUD = 코인/단골/도구 Lv 칩(아이콘). 방 화면 주문 패널 = 주문 메뉴 아이콘 줄 + 만들기 버튼. 아이콘은 tools/design/icons_px.py(아스키 도트) → Sprites/Icons.
- 결정한 것: 말풍선 아이콘은 취향 정답(태그·테마)을 직접 보여주지 않는다(추리가 사라지므로). 주문 메뉴와 반응만 아이콘, 힌트는 대사 그대로.
- 쿼터뷰 4단계 도트 UI 스킨(2026-11-03, Unity 미검증): 폰트 Galmuri11/Bold(SIL OFL, `Resources/Fonts`, 라이선스 파일 동봉, 12px 정수배 크기). UI 조각 ui_button/ui_button_down/ui_wood/ui_paper(tools/design/ui_px.py) → `PixelSkin.Nine` 9칸 늘이기(배율 = 화면너비/360). 버튼은 직접 컨트롤 ID로 눌림 표시. 카운터 패널: 카피바라 사장님 + 주문 아이콘 + 큰 만들기 버튼(누르면 사장님 폴짝, 자동화 중엔 까딱). 가구 바 아이콘은 가장 큰 가구 기준 같은 배율. 창(상점·도감 등)·오프라인 팝업·토스트도 같은 조각.
- 손님 가림 수정(2026-11-03): 테이블을 낮은 카페 테이블로(상판 z 6→4), 손님을 테이블 뒤로 더(guestBackOffset 7→10). 앞쪽(깊이가 큰) 가구가 손님 몸통과 겹치면 40% 투명(CafeRoomView.CoversGuest).
- 화면 비중 조정(2026-11-03, Mac 확인 후 사용자 요청 "카페가 메인"): 방을 화면 폭 98%에 맞춰 정수가 아닌 배율로 확대(1080 폭 기준 2배 → 약 2.7배, 면적 약 1.8배). 카운터 0.19H→0.12H, 가구 바 0.11H→0.088H, 힌트 줄 0.034H→0.029H. 가구 바 아이콘도 비정수 배율.
- 결정한 것: 방 배율을 정수로 고정하지 않음 — 도트 크기가 2·3픽셀로 살짝 섞이지만 점 필터라 흐려지지 않고, 카페를 크게 보이는 쪽을 우선.
- 카페 세로 확장(2026-11-03, 사용자 결정 A안): 바닥 8×8·규칙은 그대로 두고 장면만 세로로 — 뒷벽 17→38복셀(칠판 메뉴판·머그잔 선반·액자·시계·큰 창문·전구 줄), 앞 모서리 밖 입구 데크 5칸(발매트 = 대기 손님 자리, 화분 2개, 가구 못 놓음). 방 화면 레이아웃: 아래부터 가구 바 → 정보 줄 → 카운터(0.13H)를 쌓고 남는 세로 전부 카페(GameGui.CounterTop/BarStackTop).
- 결정한 것: 쿼터뷰에서 직사각형 격자는 화면에서 항상 2:1 마름모라, '세로로 긴 카페'는 바닥 모양 변경(B)·확대 이동(C) 대신 벽·입구로 장면을 키우는 A안으로. 방 화면의 '자리 1~4' 글자 줄 삭제 → 손님이 앉으면 힌트 대사 풍선이 5초 자동으로 뜨고(나중에 앉은 손님 우선), 손님·말풍선을 누르면 다시 봄. 글자 줄은 격자 디버그 화면에만.
- 손님 이동(2026-11-03, A안 폴짝 이동, Unity 미검증): 규칙은 즉시 착석·퇴장 그대로, 화면만 CafeRoomView의 Actor가 밖→발매트→(가구·테이블 피해) 테이블 뒤, 떠날 때 테이블→발매트→밖(페이드). 길 찾기 `Logic/GridPath`(4방향 BFS, 테스트 5개). 72px/초, 칸마다 폴짝 5px + 착지 납작. 걸어오는 중엔 말풍선·힌트 없음(앉은 뒤 자동 힌트), 반응 말풍선은 떠나는 손님을 따라감. 러그 칸은 지나갈 수 있음. 디버그 배속은 최대 8배까지 반영. 미리보기: tools/design/walk_preview.py.
- 컴파일 검사: `dotnet build tools/UnityCompileCheck` (NuGet UnityEngine.Modules 2021.3로 Logic+Game 컴파일만 확인).
- 다음 작업 순서(v3): M1 굴러가는 뼈대·M2 분위기·테마·M3 호감도·재화·상위 가구·레시피·M4 확장·직원·기구 업그레이드·오프라인·M5 하우징(꾸미기·벽지/바닥·사장님 집·세트, 완료, Unity 확인 필요) → Unity에서 M1~M5 한꺼번에 확인·고치기 → 플레이테스트. 남은 기획: 하우징이 후반 목표가 되는지·사람 속도(봇×2.5 어림) 플레이테스트로 확인. 시뮬레이션 리포트(docs/sim-report-2026-11-04.md) 제안: 바닥 확장 구조(6×6→10×10) + 카운터를 카페 안으로를 M3 전에.

## 도구 스크립트
- tools/design/guests_px.py: 스크립트로 손님 도트 생성 (종별 모양 + 개체 팔레트·소품)
- tools/design/furniture_px.py: 가구 30개 복셀 모델과 쿼터뷰 렌더러. compose_scene.py: 카페 장면 합성. export_room.py: Unity용 방 배경·가구 기준점 내보내기, room_preview.py: 같은 규칙의 미리보기, screen_mock.py: 전체 화면 배치 미리보기, icons_px.py: UI 아이콘, ui_px.py: 9칸 UI 조각
- tools/design/sheet_to_px.py: Gem 시트(여러 캐릭터+이름표) → 캐릭터별 48px 자동 변환. repixel.py, capy_clean.py: 단일 시안 변환. hedgehog_touchup.py: 다수결에 묻힌 작은 소품을 손으로 다시 찍기
- tools/design/guests24.py(v1 전용: 손님 24명 풀이 가능성 검증), tools/economy/build_econ.py(v1 경제 모델 엑셀 — v3용으로 다시 만들 예정), tools/data/build_v3_data.py(v3 데이터 생성), tools/design/screen_mock_v3.py(v3 화면 미리보기)
- 실행 환경: Python 3 + Pillow, 한글 라벨은 NanumGothic 폰트(apt fonts-nanum)

---

## 2026-11-06 작업 방식 정리 (사용자 "이 문서들로 참고할만한거" → "진행하자")
- 참고: 사용자가 준 영상 정리 4개(pixelfx, AI 자율루프 공통 가이드, 도구 총정리, 에이전트 세팅).
- 한 것:
  - CLAUDE.md를 지금도 유효한 규칙·구조만으로 줄임(56KB → 약 9KB). 옛 원문은 이 파일 위쪽에 그대로.
  - 보고 3단 나누기: 코드로 확인 / 화면으로 봄 / 확인 못 함.
  - "자동 검사 통과는 미술 승인 아님", "같은 실수 → 검사", 사용자가 손본 파일 덮어쓰지 않기.
  - 그림 작업 규칙: 대상별 도구, 손님 기준 크기, 보여 주기 전 렌더 3번 + check_sprites + 처음 보는 검토자 채점 + "다른 사람이 봐도?".
- `tools/design/check_sprites.py`(export_topdown 끝에서 자동) 검사 항목:
  - 실내가 전부 손그림인지(복셀로 되돌아가지 않게)
  - 손님 기준 크기(키 ≤ 56·폭 ≤ 52·앉는 높이 ≤ 12)
  - 잡티, 외곽선, 손님 48×48
  - 처음 돌렸을 때 걸린 것: 책장·벽난로·축음기·괘종시계 키 초과, 다트판·네온 외곽선 → 고침.
- 실내 가구 검토 1회차(처음 보는 서브에이전트, 평균 약 5.6/10) → 고친 것:
  - 긴 테이블이 벤치처럼 보임 → 밝은 윗면 + 크림 러너 + 어두운 앞판
  - 의자가 바닥과 같은 색 → 붉은 체리색, 살 2개
  - 털 러그 가장자리 번짐 → 단단한 외곽선
  - 천창이 갈색 네모 → 밝은 노랑 빛 + 십자
  - 쿠션류 디더링 노이즈 → 평면 3단
  - 테이블 소품이 1x에서 점 → 한 단계 크게
  - 미리보기에서 손님 뒤 키 큰 장식이 머리에 얹힌 모자처럼 보임 → 손님을 뒤가 빈 자리로
- 결정한 것:
  - 루프·INBOX/STATUS 체계·테스트 단계(P0/P1)는 안 들임. 이유: 사용자가 구조가 복잡해지는 걸 원하지 않고, 테스트는 1분이면 끝남.
  - 그림 검토만 회차 상한 3으로 둠.
- 검토 2회차(새 검토자, 평균 5.6/10 — 1회차와 같음 → 규칙대로 루프 멈추고 사용자에게 보임).
  - 고친 것: 테이블 소품을 윗면 앞쪽으로 6px 내림(손님 얼굴을 가렸음), 긴 테이블 흰 러너 → 결 빛 줄, 털 러그 → 납작한 크림 러그 + 무늬 띠.
  - 남은 지적: 바닥 판자 격자가 칸마다 똑같이 반복(방 배경 그림), 실내 소품 밀도가 바깥보다 낮음, 조개 램프가 우산처럼 읽힘.

## 2026-11-06 방 바닥·벽 다시 그림 (사용자 "방 바닥 벽 그림 다시 그려줘")
- 한 것: export_topdown.build()의 복셀 바닥 무늬·단색 벽 → interior_px.draw_wall/draw_floor/draw_porch 손그림. 기준점·전구 자리·방 크기 그대로.
- 검토(처음 보는 검토자, 회차마다 새로): 6.1 → 6.85 → 3회차 고침 뒤 루프 상한으로 멈춤.
  - 1회차 지적 → 고침: 레트로 체커 진동(→ 낮은 대비·화면 정사각), 판자 이음 계단 반복(→ 해시 난수 길이), 벽 평평(→ 천장 그늘·오른쪽 어둡게·판벽 위 그림자).
  - 2회차 지적 → 고침: 바닥이 시끄러워 갈색 손님·의자가 묻힘(→ 판 8px·틈 반 단계·옹이 7%·판끼리 명도 차 반 단계, 기본 바닥 밝은 꿀색·숲 바닥 채도 낮은 회갈색), 숲 벽 '>' 무늬가 글자 같음(→ 사선 격자 잎 묶음).
- 결정한 것: 바닥은 가구보다 늘 대비가 낮게(가구·손님이 앞으로 나오게). 기본 인테리어 바닥을 타일 → 판자로 바꿈(숲과는 색으로 구분).

## 2026-11-06 손맛 이펙트 (사용자 "pixelfx" 문서 → "우리 코드로 직접" → "다듬어서 게임에 연결해줘")
- 한 것: tools/design/fx_px.py(코인·하트·색종이·먼지·반짝임) → Sprites/Fx/fx_*.png + Data/fx.json, CafeRoomView.Fx.cs에서 재생.
  - 서빙 → 코인(+하트를 받았으면 하트), 그릇 팁 → 반짝임, 가구·테이블 새로 놓임 → 먼지
  - 친해짐·소문 단계·마을 건물 → 색종이, 수확·다듬기 → 반짝임, 심기·정원 가구 → 먼지
- 결정한 것:
  - pixelfx(MIT) 코드는 실행·복사하지 않고 기법만 참고. 이유: 외부 코드 실행이 자동 권한 검사에서 막혔고, 사용자가 '우리 코드로 직접'을 고름. 원본은 어두운 배경에서 빛나는 액션 게임용이라 색감도 우리와 다름.
  - 사용자 질문 "그동안 픽셀 도트로 디자인한 게 아닌데 괜찮나" → 지금 그림은 전부 도트(48px 손님·1px 손그림 가구)라 문제없음.
  - 이펙트는 규칙 코드에 넣지 않고 화면이 상태 변화를 보고 띄움 (로직·표현 분리 유지).
- 검토: 6.6 → 6.6(점수 안 오름).
  - 1회차 → 고침: 따뜻한 색 4색, 조각 4×3, 코인 흰 섬광 → 크림 별, 반짝임 끝 진한 금색, 하트는 작아지며 사라짐.
  - 2회차 뒤 마지막으로 고친 것: 색종이 10프레임으로 줄임, 코인 둘·지름 14px.
  - 이후 상한으로 멈춤. 남은 지적: 색종이가 장면에서 아직 성기게 보일 수 있음, 코인이 다시 모이는 '받았다' 순간 없음(+N 숫자 팝은 결제 풍선이 이미 함).

## 2026-11-06 Unity MCP 안내 (사용자 "다음 진행")
- 이유: 가장 큰 병목은 Unity 미검증. 맥 Claude Code + Unity MCP면 Claude가 Play·스크린샷·Console·테스트를 직접 함.
- 한 것: docs/unity-mcp-setup.md (연결 단계 + 맥 Claude에 붙여 넣을 확인 요청 + 지킬 규칙), unity-check-v3·CLAUDE.md에서 가리킴.
- 결정한 것: 설치 단계는 검색 결과로만 정리하고 '확인 필요' 표시. 클라우드에서 docs.unity3d.com이 막혀 공식 문서를 못 읽었음. 네트워크 허용을 바꾸는 대신 사용자가 맥에서 공식 문서로 확인하게 함.
