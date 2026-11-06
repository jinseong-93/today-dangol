# 맥 Claude Code + Unity MCP로 Unity 확인 맡기기 (2026-11-06)

**왜**: v3 기능 대부분이 "Unity 미검증"이에요. 클라우드 세션은 Unity를 못 켜서 미리보기 그림으로만 확인해 왔어요.
맥의 Claude Code를 Unity 에디터에 MCP로 연결하면, Claude가 직접 해요:
- Play
- 디버그 버튼 누르기
- 스크린샷 찍기
- Console 에러 읽기
- 테스트 돌리기

사람은 결과만 보고 "재미·어울림"을 판단하면 돼요.

> **확인 필요**: 이 안내의 설치 단계는 블로그·검색 결과로 정리한 거예요.
> 클라우드 세션에서는 Unity 공식 문서(docs.unity3d.com)에 접속할 수 없어서 직접 확인하지 못했어요.
> Unity MCP는 아직 베타라 메뉴 이름이 버전마다 달라요. 아래와 다르면 공식 문서를 따르세요:
> 'Get started with Unity MCP', com.unity.ai.assistant 패키지 문서.

## 1. 연결 (맥에서 한 번, 10분)
1. Unity Hub에서 프로젝트를 열어요(Unity 6.3 LTS).
2. Package Manager에서 **AI Assistant**(`com.unity.ai.assistant`) 패키지를 설치해요. Unity 계정 로그인이 필요할 수 있어요.
3. **Edit → Project Settings → AI → Unity MCP**에서 Unity Bridge가 **Running**(초록)인지 봐요.
4. 같은 화면의 **Integrations → Claude Code → Configure**를 눌러요. 그러면 맥 Claude Code 설정에 `unity-mcp` 서버가 추가돼요.
   - 버튼이 없으면 공식 문서의 수동 설정(relay 실행 파일 + `--mcp`)을 따라요.
5. 맥 터미널의 프로젝트 폴더에서 `claude`를 실행해요.
   - Unity에 **New MCP Connection** 승인 창이 뜨면 허용해요.
   - Claude Code에서 `/mcp`를 쳐서 `unity-mcp`가 connected인지 확인해요.

대안(공식이 안 될 때): 커뮤니티 **MCP for Unity**(CoplayDev, MIT)도 있어요.
- 설치 방법이 달라서 위 단계와 섞으면 안 돼요.
- Unity 공식이 아니니 받기 전에 저장소를 확인하세요.

## 2. 맥 Claude Code에 붙여 넣을 요청 (그대로 복사)

```
Unity MCP로 docs/unity-check-v3.md의 "★ 빠른 확인 순서"를 대신 해 줘.
- 먼저 git pull 하고, Unity Console 빨간 에러부터 확인. 에러가 있으면 거기서 멈추고 에러 원문을 보여 줘.
- 순서 2~4(처음부터 / 중반 상태 / 후반 상태)를 Play 모드에서 디버그(톱니) 버튼으로 진행하고,
  각 단계마다 Game 뷰 스크린샷을 1080×1920으로 찍어서 docs/design/unity-shots/에 저장해.
- 스크린샷마다 표의 '비교 그림'(docs/design/drafts/의 미리보기)과 나란히 놓고,
  다른 점(글자 잘림, 겹침, 빠진 그림, 위치 어긋남)을 목록으로 적어.
- 이펙트도 봐 줘: 서빙하면 코인·하트, 가구 놓으면 먼지, 정원 수확하면 반짝임.
- 보고는 세 가지로 나눠: ① 코드로 확인 ② 화면(스크린샷)으로 본 것 ③ 확인 못 한 것.
- 고칠 게 있으면 고치기 전에 목록만 먼저 보여 줘. 새 .meta 파일과 스크린샷은 커밋해.
```

## 3. Claude가 지킬 것 (CLAUDE.md 규칙 그대로)
- 스크린샷으로 본 것만 "화면 확인"이라고 말해요. 테스트 통과는 미술·재미 승인이 아니에요.
- 같은 문제가 두 번 나오면 검사로 만들어요. 코드로 잴 수 있으면 테스트나 `check_sprites.py`에 넣어요.
- 사람 손으로 고친 그림·설정은 덮어쓰지 않아요.

## 출처 (검색 결과, 2026-11-06)
- [Get started with Unity MCP (Unity 문서)](https://docs.unity3d.com/Packages/com.unity.ai.assistant@2.0/manual/unity-mcp-get-started.html)
- [Unity MCP Server: Connect Claude Code, Cursor… (Unity 블로그)](https://unity.com/blog/unity-ai-mcp-how-to-get-started)
- [Connect Claude Code to Unity MCP (가이드)](https://blog.vberai.com/blog/claude-code-connect-unity-mcp-setup-guide)
