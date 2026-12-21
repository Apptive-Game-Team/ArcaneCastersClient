# ArcaneCasters Client

![Unity](https://img.shields.io/badge/Unity-2022.3.34f1-222222?style=flat-square&logo=unity&logoColor=white) ![C#](https://img.shields.io/badge/C%23-512BD4?style=flat-square) ![WebSocket](https://img.shields.io/badge/WebSocket-STOMP-7357C8?style=flat-square)

**ArcaneCasters**의 덱 편집, 마법 조준과 전투 화면을 담당하는 Unity 클라이언트

[전체 프로젝트](https://github.com/Apptive-Game-Team/ArcaneCasters) · [게임 플레이](https://theevilent.itch.io/arcane-casters) · [아키텍처](#시스템-아키텍처) · [핵심 설계](#핵심-설계) · [시작하기](#시작하기) · [테스트](#테스트)

## 시스템 아키텍처

![계정 서버에서 인증하고 로비에서 매칭한 뒤 게임 서버와 직접 통신하는 Unity 클라이언트](docs/architecture/client-system.svg)

- **경기 준비** — 로그인 → 덱 선택 → 로비 서버에 매칭 요청
- **전투** — 손패에서 마법 선택 → 사거리와 효과 범위 확인 → 게임 서버에 시전 요청
- **경기 종료** — 서버에서 받은 승패와 보상 표시

## 핵심 설계

- **[화면 전환](Assets/Scripts/Global/SceneContext.cs)** — 씬이 바뀌어도 선택한 덱과 경기 정보 유지
- **[실시간 연결](Assets/Scripts/GameScene/StompConnector.cs)** — WebGL과 데스크톱 환경별 STOMP 연결 및 재접속 처리
- **[전장 동기화](Assets/Scripts/GameScene/Object/ObjectSyncer.cs)** — 서버 스냅샷과 화면을 대조해 오브젝트 생성, 갱신, 제거

## 시작하기

1. Unity Hub에서 저장소 루트를 추가하고 [Unity 2022.3.34f1](ProjectSettings/ProjectVersion.txt)로 열기
2. 계정·로비·게임 서버에 접속할 수 있는 환경에서 [LoginScene](Assets/Scenes/LoginScene.unity) 실행
3. WebGL 개발 빌드가 필요하면 WebGL Build Support 설치 후 [빌드 스크립트](Assets/Scripts/Editor/BuildScript.cs) 실행

```bash
Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildDevWebGL -logFile -
```

## 테스트

- **[자동 테스트](Assets/Tests)** — Unity Editor의 `Window > General > Test Runner`에서 EditMode와 PlayMode 실행
- **플레이 확인** — 로그인부터 매칭, 마법 시전, 결과 화면까지 진행

## 제작진

- **개발** — [문성필](https://github.com/Monolong) · [정윤성](https://github.com/dev-yunseong)
- **디자인** — [정진욱](https://github.com/Jinwook700)

---

**ArcaneCasters** · [Overview](https://github.com/Apptive-Game-Team/ArcaneCasters) · **Client** · [Game](https://github.com/Apptive-Game-Team/ArcaneCastersGameRust) · [Lobby](https://github.com/Apptive-Game-Team/ArcaneCastersLobby) · [Account](https://github.com/Apptive-Game-Team/AccountServer) · [Admin](https://github.com/Apptive-Game-Team/ArcaneCastersAdmin) · [Website](https://github.com/Apptive-Game-Team/theevilent) · [Database](https://github.com/Apptive-Game-Team/ArcaneCastersDatabase)
