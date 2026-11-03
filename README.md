# 오늘의 단골

동물 손님의 숨은 취향을 힌트로 추리해 단골로 만드는 힐링 카페 경영 모바일 게임 (Unity 2D, 1인 개발).

- 엔진: Unity 6.3 LTS (Universal 2D), 세로 1080×1920
- 현재 단계: 네모 프로토타입 (아트 없이 핵심 루프 재미 검증)
- 기획·의사결정 기록: Notion "오늘의 단골 — 기획·개발 일지", 명세 사본은 `docs/prototype-spec-v1.md`

## 처음 받는 컴퓨터에서
1. Git LFS 설치 후 `git lfs install`
2. 이 저장소를 clone (ProjectSettings·Packages 포함, 2026-11-03부터)
3. Unity Hub → Add → 이 폴더 선택 (모든 컴퓨터에서 **같은 Unity 버전** 사용)

## 실행
- 아무 씬(기본 SampleScene)에서 **Play**를 누르면 게임이 자동으로 뜬다.
- Game 뷰 해상도를 세로(예: 1080×1920)로 맞추면 보기 좋다.
- 디버그 패널: 시간 배속, 코인 추가, 힌트 난이도, 오프라인 시뮬, 저장 초기화, 지표.

## 테스트
- Unity: Window → General → Test Runner → EditMode → Run All
- Unity 밖: `dotnet test tools/LogicTests`
