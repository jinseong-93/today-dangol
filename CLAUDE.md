# 오늘의 단골 — Claude Code 작업 규칙

## 프로젝트
동물 손님의 숨은 취향 3개(소품·분위기·테마)를 힌트 대사로 추리하고, 가구 배치로 맞춰 단골로 만드는 힐링 카페 경영 게임.
Unity 6.3 LTS(모든 컴퓨터 동일 버전), Universal 2D, 세로 1080×1920. 1인 개발, 회사와 병행.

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

## 현재 구현 구조 (2026-11-02, 프로토타입 1차)
- `Assets/Scripts/Logic` (TodayDangol.Logic, Unity 의존성 없음): 규칙 전부. `GameSession`이 상태·손님 흐름·경제를 담당.
- `Assets/Scripts/Game` (TodayDangol.Game): `GameBootstrap`이 씬 로드 후 자동 생성 → 씬 설정 없이 Play만 누르면 실행. 화면은 `GameGui`(IMGUI)로 도형만 그림.
- `Assets/Resources/Data/*.json`: 모든 수치와 문구. `texts_ko.json`에 없는 키는 화면에 키 이름 그대로 보임.
- 테스트: Unity Test Runner(EditMode) 또는 Unity 밖에서 `dotnet test tools/LogicTests` (같은 코드를 C# 9로 컴파일, 37개).
- 저장 파일: `Application.persistentDataPath/save.json` (디버그 패널의 '저장 초기화'로 삭제).
- 결정한 것: 손님·가구 이동은 드래그 대신 '눌러서 선택 → 칸 누르기'(IMGUI 단순화, 터치 호환). 힌트는 테이블 위 말풍선 대신 격자 아래 '자리 상태' 줄에 표시(가구 라벨을 가리지 않도록).

## 디자인 현황 (2026-11-03)
- 확정 스타일: 쿼터뷰 도트. 손님 48px · 같은 계열 얇은 외곽선 · 큰 머리 · 점 눈 · 명암 1단 · 따뜻한 팔레트. 가구는 복셀 모델 → 쿼터뷰 도트(윗면 밝게/왼쪽 기본/오른쪽 어둡게).
- 사장님: 카피바라(앉은 옆모습, 빨간 스카프+앞치마, 머리 위 커피콩). v2 = Gemini 시안을 다시 찍은 버전. v1은 docs/design/drafts/owner/v1_rejected.
- 초안: 손님 24/24 (스크립트 6: dog_a, dog_b, rabbit_a, cat_a, cat_b, penguin_a / Gem 변환 18: drafts/guests_gem), 가구 30/30, 사장님 3종. 모두 docs/design/drafts.
- 고슴도치: 첫 Gem 시안(꿀이·도토리·솔이)은 설계와 달라 기각(gem_refs/hedgehogs_v1_rejected.png) → 설계대로 다시 받은 시안(밤송이·가시·동글)을 24색 변환 + hedgehog_touchup.py로 소품 손보정.
- 손님 24명 설계(취향·성격·힌트): docs/design/guests_v1.json, Notion "손님 설계 v1 (24명)".
- 스프라이트 연결(2026-11-03, Unity 미검증): `Assets/Resources/Sprites/{Guests,Furniture,Owner}/{id}.png`(드래프트 복사본, 접두사 없음, table.png 포함). `SpriteLibrary`가 id로 로드, 없으면 도형. `Assets/Editor/PixelSpriteImporter.cs`가 점 필터·무압축 설정. 디버그 패널 '화면: 도형/도트 그림' 토글(기본 도형 = 명세 유지). 격자에서는 모든 그림을 같은 정수 배율(칸/48px)로 아래 정렬, 키 큰 가구는 위 칸으로 넘침.
- Mac 첫 실행 확인(2026-11-03): 컴파일·플레이·도트 모드 정상, 단골 2명까지 진행. 도트 모드 라벨 수정 확인, EditMode 테스트 25개 통과, ProjectSettings·Packages 커밋(df733f3).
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
- 다음 작업 순서: 쿼터뷰 ①방·②가구 바·③말풍선·HUD·④도트 UI 스킨(완료, Unity 확인 필요) → 플레이테스트 → 움직임·효과 → 손님 24·가구 30 데이터 → 광고·출시 준비.

## 도구 스크립트
- tools/design/guests_px.py: 스크립트로 손님 도트 생성 (종별 모양 + 개체 팔레트·소품)
- tools/design/furniture_px.py: 가구 30개 복셀 모델과 쿼터뷰 렌더러. compose_scene.py: 카페 장면 합성. export_room.py: Unity용 방 배경·가구 기준점 내보내기, room_preview.py: 같은 규칙의 미리보기, screen_mock.py: 전체 화면 배치 미리보기, icons_px.py: UI 아이콘, ui_px.py: 9칸 UI 조각
- tools/design/sheet_to_px.py: Gem 시트(여러 캐릭터+이름표) → 캐릭터별 48px 자동 변환. repixel.py, capy_clean.py: 단일 시안 변환. hedgehog_touchup.py: 다수결에 묻힌 작은 소품을 손으로 다시 찍기
- tools/design/guests24.py: 손님 24명 풀이 가능성 검증. tools/economy/build_econ.py: 경제 모델 엑셀 생성
- 실행 환경: Python 3 + Pillow, 한글 라벨은 NanumGothic 폰트(apt fonts-nanum)
