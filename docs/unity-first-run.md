# Mac에서 처음 Unity로 실행하기 (2026-11-03)

저장소에는 `Assets/`만 있고 `ProjectSettings/`·`Packages/`가 없다. 그래서 **Unity로 빈 Universal 2D 프로젝트를 먼저 만들고, 그 폴더에 저장소를 받는다.**

## 1. 설치 (처음 한 번)
1. Unity Hub 설치 → Installs → **Unity 6.3 LTS** 설치 (모듈: Mac Build Support는 기본, Android/iOS Build Support는 나중에 추가해도 됨)
2. 터미널에서 Git LFS 준비
   ```bash
   brew install git-lfs
   ```
   ```bash
   git lfs install
   ```

## 2. 프로젝트 만들기
1. Unity Hub → New project → 템플릿 **Universal 2D** → 이름 `today-dangol`, 위치 예: `~/Projects`
2. 에디터가 열리면 **바로 닫는다** (저장소를 받기 위해)

## 3. 저장소 받기
```bash
cd ~/Projects/today-dangol
```
```bash
git init -b main
```
```bash
git remote add origin https://github.com/jinseong-93/today-dangol.git
```
```bash
git pull origin main
```
```bash
git branch -u origin/main
```
- `Assets/Scenes`, `Assets/Settings` 같은 템플릿 파일은 그대로 두면 된다 (저장소 파일과 겹치지 않음).
- pull이 "untracked working tree files would be overwritten"으로 멈추면, 메시지에 나온 파일을 지우고 다시 pull.

## 4. 열고 확인
1. Unity Hub에서 프로젝트 열기 → 처음 가져오기(Import)에 몇 분 걸린다
2. **Console 창**(Window → General → Console)에 빨간 에러가 있는지 확인
   - 에러가 있으면 전부 복사해서 Claude에게 붙여 넣기 (이 코드는 Unity 없는 환경에서 작성해 아직 컴파일 확인 전)
   - 테스트 쪽(`TodayDangol.Tests.EditMode`)만 NUnit 에러가 나면: Window → Package Manager → **Test Framework** 설치
3. Game 뷰 상단 해상도 → `+` → 1080×1920 (세로) 추가 후 선택
4. 아무 씬에서 **Play** → 게임 화면이 자동으로 뜬다 (씬 설정 필요 없음)

## 5. 기능 체크리스트
| 확인 | 방법 |
|---|---|
| 한글이 깨지지 않음 | Mac은 Apple SD Gothic Neo를 자동으로 씀 |
| 가구 배치·이동·회수 (M1) | 상점에서 가구 구매 → 보관함에서 눌러 선택 → 칸 누르기 |
| 손님·힌트·단골 (M2) | 대기 손님 누르기 → 자리 칸 누르기 → 격자 아래 '자리 상태'에 힌트 |
| 코인·업그레이드·오프라인 (M3) | 메뉴 탭 → 코인, 업그레이드 → 자동화, 디버그 '오프라인 1h'로 팝업 |
| 확장·저장 (M4) | 단골 2명 → 확장, Play를 끄고 다시 켜도 상태 유지 |
| **도트 그림 모드** | 디버그 패널 → '화면: 도형' 버튼 → '도트 그림'. 그림이 **또렷한지(뿌옇지 않은지)** 확인 |
| 테스트 | Window → General → Test Runner → EditMode → Run All (28개 통과해야 함) |

빠르게 보려면 디버그 패널에서 배속 ×10/×60, 코인 추가를 쓴다.

## 6. 문제 생기면 Claude에게 보낼 것
- Console 에러 전문 (빨간 줄 클릭 → 아래 상세 내용까지)
- 화면이 이상하면 Game 뷰 스크린샷

## 7. 잘 돌아가면 커밋
Unity가 만든 `ProjectSettings/`, `Packages/`, `.meta` 파일을 올려야 다른 컴퓨터에서도 같은 설정으로 열린다. (`Library/` 등은 .gitignore로 빠짐)
```bash
git add -A
```
```bash
git commit -m "Unity 프로젝트 설정 추가 (Mac 첫 실행)"
```
```bash
git push
```

## 8. 그다음: 플레이테스트
`docs/prototype-spec-v1.md` 7장대로 지인 3~5명에게 설명 없이 15분. 디버그 패널의 지표(첫 적중·첫 자동화·첫 단골 시간)를 적어 두고, 테스트 후 질문 5개를 묻는다.
