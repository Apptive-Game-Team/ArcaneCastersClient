# 2026-12-14 — 매칭 대기 인원 SSE 구독 적용

- Date: 2026-12-14
- GitHub Issue: #771
- Status: In review

## Goal

로비와 매칭 화면이 대기 인원 스트림 하나를 공유한다. 연결 시점의 현재 인원과 변경된 인원을 표시한다.

## Non-goals

매칭 티켓과 친구 SSE, 화면 배치, 번역은 유지한다.

## Context / Constraints

두 화면에 각각 QueueLengthIndicator가 있다. WebGL은 fetch로 읽고 에디터와 데스크톱은 UnityWebRequest로 읽는다.

## Approach (Checklist)
- [x] **Step 0: Recon** 두 표시기 위치, 토큰 공급자, 서버 전환과 기존 SSE 구현 확인
- [x] **Step 1: Implementation** QueueLengthIndicator 활성화 동안 구독을 공유하고 C#에서 두 플랫폼의 queue-length 이벤트와 주석을 구분
- [x] **Step 2: Tests** 분할 수신, 0명, 오류와 재시도, 해제, 서버 변경 및 WebGL 브리지 확인
- [ ] **Step 3: Rollout / Rollback** 로비 서버의 스트림 API 배포 후 클라이언트 배포

## Validation
- **Commands to run:** Unity EditMode 테스트와 Node.js 브리지 검사
- **Expected output:** 중복 연결과 주기 조회가 없고 연결 복구 후 받은 현재 인원을 표시한다.

## Risks & Rollback
- **Risks:** 미지원 서버에서 조회 실패를 0명으로 오인할 수 있다. 이때 숫자를 지우고 재구독 또는 서버와 인증 변경까지 연결을 보류한다. 45초간 응답이 없으면 재연결한다.
- **Rollback steps:** 기존 GET API를 유지하므로 클라이언트를 이전 버전으로 되돌린다.

## Open Questions
- 없음
