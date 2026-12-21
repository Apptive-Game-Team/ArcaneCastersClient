# 2026-12-21 — 마법서 능력치와 설명 개선

- Date: 2026-12-21
- GitHub Issue: #786
- Status: Draft

## Goal
마법서와 덱에서 같은 비용과 효과를 읽을 수 있게 한다.

## Non-goals
전투 수치와 조준 표시는 변경하지 않는다.

## Context / Constraints
해일 탄두의 범위 피해는 추적 대상에 따라 결정된다. 여러 오브젝트가 magic_id를 공유할 수 있다.

## Approach (Checklist)
- [x] 서버 피해 계산과 설명 조회 경로 확인
- [ ] 표시할 항목과 번역을 정하고 설명에서 수치 참조 지원
- [ ] 비용 중복과 누락된 참조, 홀수 피해 반올림 검증
- [ ] 클라이언트 변경만 배포

## Validation
dotnet build Assembly-CSharp.csproj로 컴파일하고 두 언어에서 공중 240과 지상 120을 확인한다.

## Risks & Rollback
서버의 지상 피해 배율이 바뀌면 표시도 갱신한다. 문제가 생기면 코드와 번역을 함께 되돌린다.

## Open Questions
없음.
