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
- [x] 표시할 항목과 번역을 정하고 설명에서 수치 참조 지원
- [x] 비용 중복과 누락된 참조, 홀수 피해 반올림 검증
- [x] 마법별 예외와 계산식을 magics.display_stats에 저장하고 로비 응답과 클라이언트 캐시에 연결
- [ ] DB V140, 로비, 클라이언트 순서로 배포

## Validation
임시 PostgreSQL에서 마이그레이션 재실행과 누락된 마법을 검사한다. DB 설정으로 72종의 이름, 비용, 능력치, 설명을 두 언어에서 기존 결과와 비교한다. Unity에서는 MagicBookStatsTests를 실행하고 마법서와 덱 팝업을 확인한다.

## Risks & Rollback
서버의 지상 피해 배율이 바뀌면 표시도 갱신한다. 잘못된 표시 설정은 후속 마이그레이션에서 수정하거나 NULL로 되돌리고 updated_at을 갱신한다.

## Open Questions
없음.
