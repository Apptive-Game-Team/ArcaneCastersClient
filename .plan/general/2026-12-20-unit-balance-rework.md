# 2026-12-20 — 유닛 밸런스 개편

- Date: 2026-12-20
- GitHub Issue: #777 (DB #175, Rust #69)
- Status: In progress

## Goal

요청한 유닛별 수치, 전투 동작과 연출을 최신 dev에 구현한다.

## Non-goals

기존 적용된 돌 가고일, 나무 골렘, 포탑등이, 용암 갑각 악마 화상 대상 로직은 그대로 유지한다. 운영 배포는 별도 작업이다.

## Context / Constraints

DB V137, Rust 9a82fe6, Unity 1debaa29 기준. 꼬마 돌 무리는 3개체. 전기 창병의 서브 피해 31.5는 정수 피해의 절반 올림으로 32. 연쇄 대상은 최초 표적 기준 가장 가까운 적 1명(지상, 반경 2). 바다뱀은 반경 0.8로 축소하고 같은 표적을 유지하는 동안 0.25초 간격으로 5, 10, 20, 40 피해를 각 네 번 적용한 뒤 40을 유지한다. 표적 변경이나 공격 중단 시 초기화한다. 인페르노 공격은 단일 표적에 피해를 준다.

## Approach (Checklist)

- [x] **Step 0: Recon** — 최신 dev, DB 스냅샷과 현재 서버/클라이언트 확인.
- [x] **Step 1: Implementation** — V138에 수치 갱신 및 PvE 전용 wind_spirit과 덱/보상 처리, mini_rock의 체력 200·공격력 30·속도 0.5·질량 3·반경 0.5·공격 간격 1 및 초당 자가 회복 10을 쓰는 비카드 묘목 골렘 및 소형 탱커 태그. 서버에서는 기존 대상 탐지/연쇄 투사체, Move 상태에서 양수 피해만 감소, 운룡 Wet 제거, 바다뱀 피해 단계, Overgrowth 한 번에 한 단계, 별도 그랩 충전 gauge, RockMage 전용 projectile. 클라이언트는 기존 프리팹과 애니메이션 구성 재사용, 가드/돌탄 착탄/속박 6프레임/화염 아우라/연쇄 빔/바다뱀 축소/묘목/게이지, 이름 및 설명 갱신.
- [x] **Step 2: Tests** — DB 정적 검사와 값 검증, Rust fmt/clippy/test 및 진화, 피해 감소, 연쇄·바다뱀, gauge 테스트. Unity 에셋 GUID, localization ID, 프리팹 및 클라이언트 컴파일/테스트 확인.
- [ ] **Step 3: Rollout / Rollback** — DB를 서버보다 먼저 적용하고 변경된 서버와 클라이언트는 동시 배포. 기존 magic ID 유지, 신규 서버 prefab은 묘목뿐이다.

## Validation

- **Commands to run:** scripts/ci/validate-migrations.sh origin/dev, cargo fmt --check, cargo clippy --all-targets -- -D warnings, cargo test, Unity EditMode tests.
- **검증 결과:** DB 정적 검사 통과 및 PostgreSQL WASM 가상 DB에서 V138 두 번 적용, 31개 수치와 덱 장수, 탐험 전용 전환 검증. 묘목 골렘 사운드 카탈로그 등록을 보완해 Unity 전체 EditMode 896개 중 893개 통과(기존 skip 3개, 실패 없음), 관련 PlayMode 5개 통과. Rust sim 806개 단위 테스트 통과. 서버 전체 테스트는 로컬 Windows 시간 정밀도와 닫힌 포트 예외 테스트 2개에서 실패했으며 Linux GitHub CI와 Docker CI는 모두 통과했다.
- **Expected output:** 수치가 일치하고 같은 과성장 시전에서 한 단계만 진화. 공격 대상 교체 시 피해 단계 초기화. 새 prefab, projectile, gauge 및 localization 연결이 일치한다.

## Risks & Rollback

- **Risks:** 기존 돌풍 정령 보유 카드와 덱 수량 보존, 신규 묘목 prefab과 서버 enum, 기존 projectile 사용처 보호.
- **Rollback steps:** 코드 변경은 revert, 적용된 마이그레이션은 새 마이그레이션으로 조정한다.

## Open Questions

- 바다뱀 축소와 연쇄 반경의 목표 수치는 요청에서 명시되지 않았으므로 위 값으로 구현한다.