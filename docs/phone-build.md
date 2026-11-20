# 폰 빌드 준비 (2026-11-06 · v6 영업 모드 기준으로 고침 2026-11-20)

내 폰에 처음 올려 보는 순서. 스토어 출시 전 체크는 맨 아래.

## ★ v6 확인판을 폰에서 3판 하기 (2026-11-20)
맥 앞에 앉지 않아도 재미 판정(`docs/unity-check-v6.md`의 A)을 폰으로 할 수 있게.
1. `git pull origin main` → Unity를 **한 번 껐다 켬** (입력 설정이 바뀌어서 — 아래 '고친 것').
2. 아래 'Android (가장 쉬움)' 1~3으로 Build And Run. (iOS는 그 아래)
3. 폰에서: 톱니 → 저장 초기화 → 3판 → 톱니 → **지표 복사** → 메신저 등에 붙여 넣어 보내기.
   - 지표 복사가 클립보드에 안 들어가면(폰마다 다를 수 있음, 확인 필요) 결과 창 스크린샷 3장이면 충분해요.
4. 같이 볼 것: 아래 '폰에서만 보이는 것' 중 ★ 표시.

### 고친 것 (2026-11-20): 폰에서 버튼이 안 눌렸을 문제
- 프로젝트가 Unity 템플릿 기본값 그대로 **Active Input Handling = Input System Package (New)** 였음. 이 설정이면 **빌드한 앱(폰·PC)에서 OnGUI가 입력을 하나도 못 받음** — 에디터에선 되기 때문에 몰랐음. 이 게임의 버튼·탭은 전부 OnGUI(IMGUI).
  - Unity 문서(Input System UI support): "Active Input Handling이 Input System Package면 플레이어 코드의 OnGUI는 입력 이벤트를 받지 못한다 — Both로 두면 된다". 터치 → IMGUI는 옛 입력 관리자에 묶여 있음(버그 보고 1199321, 'By Design').
- → `ProjectSettings.asset`의 `activeInputHandler: 2`(**Both**). 두 손가락 확대는 새 Input System(`Touchscreen`)으로 그대로.
- Unity 6.3에서 Both는 콘솔에 '옛 Input Manager는 곧 없어질 예정' 경고가 뜰 수 있음(동작은 함). 나중에 OnGUI를 UI Toolkit 등으로 바꾸면 다시 New로.
- 확인 필요: Unity를 다시 켠 뒤 Project Settings → Player → Other Settings → Active Input Handling이 'Both'로 보이는지.

## 이미 해 둔 것 (커밋됨)
- **세로 고정**: Player Settings → Resolution and Presentation → Default Orientation = Portrait, 가로·거꾸로 회전 끔.
- **노치·홈 막대(안전 영역)**: 방 그림은 화면 전체에 그리고, 누르는 UI(위 알약 HUD·둥근 버튼·카운터·가구 바·토스트·창)만 `Screen.safeArea` 안으로 (`GameGui.SafeTop/SafeBottom`). 에디터·노치 없는 폰에선 여백 0 → 지금 화면과 똑같음.
- **앱 아이콘 그림**: `Assets/Art/AppIcon/` (`tools/design/app_icon_px.py`로 다시 만듦)
  - `app_icon_1024.png` — iOS·스토어·기본 아이콘
  - `app_icon_bg_432.png` + `app_icon_fg_432.png` — Android 적응형(뒷면·앞면, 기기가 바깥을 둥글게·네모로 잘라도 캐릭터가 안 잘림)
- 이미 맞는 설정: Android 스크립트 백엔드 IL2CPP, ARM64, 최소 SDK 25(Android 7.1), 60fps, 앱이 백그라운드로 가면 저장(`OnApplicationPause`).

## Unity에서 손으로 할 것 (GUID가 필요해 파일로는 못 넣음)
1. **아이콘 넣기**: Project Settings → Player → (Android 탭) Icon
   - Adaptive: Background = `app_icon_bg_432`, Foreground = `app_icon_fg_432`
   - Legacy·Round: `app_icon_1024`
   - (iOS 탭) 같은 칸에 `app_icon_1024`
   - 아이콘 그림 Import Settings: Filter Mode = Point, Compression = None (도트가 뭉개지지 않게)
2. **앱 이름**(폰 홈 화면 글자): Product Name은 그대로 두고 **빌드 직전에** `오늘의 단골`로.
   - 주의: 에디터에서 Product Name을 바꾸면 저장 폴더(`persistentDataPath`)가 바뀌어 맥 에디터 진행이 처음부터 시작됨. 에디터 저장을 살리려면 바꾸기 전 `~/Library/Application Support/DefaultCompany/today-dangol/save.json`을 새 폴더로 복사.
3. **패키지 이름**(Bundle Identifier): 지금 `com.DefaultCompany.urp_2d`(테스트 빌드는 이대로 OK).
   - 스토어에 한 번 올리면 **영원히 못 바꿈** → 출시 전에 정함. 예: `com.<내 이름·스튜디오>.todaydangol`
   - Company Name도 그때 같이.
4. **스플래시**: Unity Personal은 'Made with Unity' 로고가 나옴(끌 수 없음). 배경색만 Splash Image → Background Color를 세이지(#A8B88C)로.

## 내 폰에 처음 올리기
### Android (가장 쉬움)
1. 폰: 설정 → 휴대전화 정보 → 빌드 번호 7번 눌러 개발자 옵션 → USB 디버깅 켜기
2. Unity Hub에서 6.3 LTS에 **Android Build Support**(OpenJDK·SDK·NDK 포함) 모듈 추가
3. File → Build Profiles → Android → Switch Platform → 폰 USB 연결 → **Build And Run**
4. 확인할 것 (아래 '폰에서만 보이는 것')

### iOS (맥 + Xcode 필요)
1. Unity Hub에서 **iOS Build Support** 모듈 추가, App Store에서 Xcode 설치
2. Build Profiles → iOS → Build → 나온 Xcode 프로젝트 열기
3. Signing & Capabilities → Team = 내 Apple ID(무료 계정도 7일짜리 개발 빌드 가능) → 폰 연결 → ▶
4. 폰: 설정 → 일반 → VPN 및 기기 관리 → 개발자 앱 신뢰

## 폰에서만 보이는 것 (에디터로는 못 봄)
- [ ] ★ **버튼·탭이 눌리나** (영업 시작 · 손님 · 머신 · 정원) — 안 눌리면 Active Input Handling이 Both인지 먼저
- [ ] ★ **꾹 눌러 내리기**: 손가락을 떼면 바로 멈추나, 금색 선 맞추기가 손가락으로도 할 만한가
- [ ] ★ 지표 복사가 클립보드에 들어가나
- [ ] 노치 아래로 위 HUD가 내려왔나, 아래 버튼(정원 · 영업 시작)이 홈 막대에 안 가리나
- [ ] 두 손가락 확대·축소·이동(에디터에선 휠만 됨) — 지도가 손가락을 따라오나
- [ ] 글자 크기: 폰에서 읽기 편한가 (Galmuri 12px 배수, `GameGui.Widgets` unit)
- [ ] 버튼 크기: 엄지로 누르기 편한가 (둥근 버튼 화면 폭 10.5%, 카운터 주문표·선반)
- [ ] 앱을 나갔다 오면(홈 → 다시) 오프라인 수익 팝업, 진행 저장
- [ ] 30분 켜 두면 폰이 뜨거워지나 / 배터리 (60fps 고정 — 뜨거우면 30fps로 낮추는 설정 고려)
- [ ] 화면이 꺼지나 (지금은 OS 기본 = 가만히 두면 꺼짐. 켜 두는 게임이면 `Screen.sleepTimeout` 고려)

## 스토어 출시 전 (나중에)
- [ ] 패키지 이름·회사 이름 확정 (위 3번)
- [ ] 버전: Version `1.0` → `0.1.0` 같은 테스트 버전, Android Bundle Version Code / iOS Build는 올릴 때마다 +1
- [ ] Android: 키스토어 만들기 (Publishing Settings → Keystore Manager). **키스토어 파일·비밀번호는 커밋 금지**(CLAUDE.md), 잃어버리면 업데이트 불가 → 따로 백업
- [ ] Android Target API: 스토어 요구 최신(0 = 설치된 최고 버전, 보통 OK)
- [ ] 광고: `IRewardedAdService` 더미 → 실제 SDK, 광고 ID는 커밋 금지
- [ ] 개인정보처리방침 페이지(광고 SDK를 넣으면 필수), 스토어 스크린샷(세로 1080×1920 — 디버그 '중반 상태'·'후반 상태'로 찍기 좋음), 짧은 설명
- [ ] 디버그 창 숨기기: 지금은 톱니 버튼이 늘 디버그 창을 엶(테스트 빌드엔 편함). 출시 전 `Debug.isDebugBuild`일 때만 보이게 + 진짜 설정 창(소리 등)으로
- [ ] 사운드: 지금은 코드로 합성한 임시 효과음(`SfxSynth`, 2026-11-19 다듬음) — 출시 전 정식 소리로 바꿀지
