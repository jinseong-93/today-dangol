# 맥 Claude Code + Unity MCP로 Unity 확인 맡기기 (2026-11-06 · v6 기준으로 다시 씀 2026-11-20)

**왜**: 클라우드 세션은 Unity를 못 켜서 미리보기 그림으로만 확인해요. 맥의 Claude Code를 Unity 에디터에 MCP로 연결하면 Claude가 직접 Play · Console 에러 읽기 · 장면 만들기 · 스크린샷을 해요.
사람은 결과 스크린샷만 보고 **재미·어울림**을 판단하면 돼요(재미 판정 A는 여전히 사람 몫).

> **확인 필요**: 아래 설치 단계는 검색 결과로 정리했어요(클라우드에서 Unity 문서 사이트가 열리지 않음). 메뉴 이름이 다르면 각 문서를 따르세요.

## 1. 연결 (맥에서 한 번) — 둘 중 하나
### A. 커뮤니티 'MCP for Unity' (무료 · MIT) — 먼저 권함
1. 필요: Python 3.10+ 와 `uv` (설치 창이 도와줌).
2. Unity → Window → Package Manager → `+` → **Add package from git URL** →
   `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity`
3. Window → **MCP for Unity** → **Auto-Setup**. 'Claude Not Found'가 뜨면 그 창에서 claude 위치를 고름.
4. 맥 터미널, 프로젝트 폴더에서 `claude` → `/mcp`로 연결됐는지 확인.
- Unity 공식이 아니니 받기 전에 저장소를 한 번 보세요. 안 되면 저장소 위키의 'Fix Unity MCP and Claude Code'.

### B. Unity 공식 'Unity MCP' (AI Assistant 패키지, 베타)
- 필요(검색 결과): Unity 6+, `com.unity.ai.assistant` 패키지, **Unity Cloud에 연결된 프로젝트 + Unity AI 체험판 또는 구독**.
1. Window → Package Manager → Add → **Add package by name** → `com.unity.ai.assistant`
2. Project Settings의 AI → Unity MCP에서 브리지가 켜져 있는지, Claude Code 연결(자동 설정 또는 relay 실행 파일 경로를 `mcpServers`에 수동 추가).
3. Unity에 연결 승인 창이 뜨면 허용.

## 2. 맥 Claude Code에 붙여 넣을 요청 (그대로 복사)

```
Unity MCP로 오늘의 단골 v6 확인을 대신 해 줘. 재미 판정은 내가 할 거라, 너는 화면이 어긋났는지만 봐 줘.
1) git pull → Unity를 껐다 켰는지 확인(입력 설정이 Both로 바뀜: Project Settings → Player → Active Input Handling).
   Console에 빨간 에러가 있으면 거기서 멈추고 에러 원문을 보여 줘.
2) Game 뷰 해상도를 1080×1920으로 맞춰.
3) 에디터 코드 V6Check.Step("docs/design/unity-shots/v6")를 "done"이 나올 때까지 되풀이해서 호출해 (Play는 알아서 켜고 끔,
   내 저장은 시작할 때 백업하고 끝나면 되돌림). 호출마다 돌아온 글을 그대로 모아 둬. "실패"가 있으면 그 단계 이름과 메시지를 적어.
4) 찍힌 11장을 docs/unity-check-v6.md의 'C. 기능 하나씩'과 아래 비교 그림과 나란히 보고, 다른 점을 목록으로:
   글자 잘림·겹침 / 빠진 그림(분홍·흰 네모) / 위치 어긋남 / 버튼이 화면 밖.
   비교: docs/design/drafts/v6_ui_screens.png · v6_counter_pickup.png · v6_garden.png · v6_staff_in_cafe.png
5) 보고는 세 가지로: ① 코드로 확인 ② 스크린샷으로 본 것 ③ 확인 못 한 것(소리·손맛·재미).
6) 고칠 게 있으면 고치기 전에 목록만 먼저 보여 줘. 스크린샷과 새 .meta 파일은 커밋해서 main에 push.
```

### V6Check가 찍는 장면 (`Assets/Editor/V6Check.cs`)
| 파일 | 장면 |
|---|---|
| 01_first_howto | 저장 초기화 → 영업 방법 카드(세 줄) |
| 02_idle | 영업 전 화면(시작 버튼 화살표 · 안내 한 줄) |
| 03_shift_25s | 영업 25초: 위쪽 띠 · 말풍선 · 픽업대 쟁반 |
| 04_shift_75s_dusk | 영업 75초: 해 질 녘 |
| 05_result | 결과 창: 별 목표 · 최고 기록 |
| 06_mid_staff | 중반 상태 + 직원 셋 영업 30초 |
| 07_garden_world | 텃밭: 다 익음 둘 · 자라는 중 하나 |
| 08_garden_panel | 정원 창 |
| 09_shop_furniture · 10_shop_staff | 가게 가구 · 직원 탭 |
| 11_week2_menus | 소문 4,400(꿀 와플 · 말차 라떼) 영업 30초 |

- 봇이 손님을 받지는 않아요(직원만 일함) — 줄 서기·인내심·말풍선이 보이는 장면.
- 내 저장 백업: `persistentDataPath/save_before_v6check.json` (끝나면 save.json으로 되돌림).

## 3. Claude가 지킬 것 (CLAUDE.md 규칙 그대로)
- 스크린샷으로 본 것만 "화면 확인"이라고 말해요. 테스트 통과는 미술·재미 승인이 아니에요.
- 같은 문제가 두 번 나오면 검사로 만들어요.
- 사람 손으로 고친 그림·설정은 덮어쓰지 않아요.

## 출처 (검색 결과)
- [Get started with Unity MCP (Unity 문서 2.6)](https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.6/manual/integration/unity-mcp-get-started.html)
- [Unity AI Open Beta: How to get started with MCP (Unity 블로그)](https://unity.com/blog/unity-ai-mcp-how-to-get-started)
- [MCP for Unity 설치 (CoplayDev)](https://coplaydev.github.io/unity-mcp/getting-started/install)
