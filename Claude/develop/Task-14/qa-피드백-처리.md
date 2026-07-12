# Task-14 QA 피드백 처리 목록

> QA 멤버 지적(세션 메시지)을 분류→처리→재확인. 근본 해결 우선(문제해결원칙.md).

## QA-1 (다음 웨이브 프리뷰 ↔ 실제 다음 전투 웨이브 오프바이원 불일치)

- **근거(QA)**: 정비 페이즈 프리뷰가 "다음 웨이브"가 아니라 증분 전 라운드(rounds[0])를 표시. 리스너 순서상 RoundInfoViewer.ShowRoundInfo()(GetCurrentRoundData 읽기)가 RoundManager.IncrementRoundIndex()보다 먼저 실행.
- **기대/실제**: 기대 = 첫 정비 프리뷰가 이 정비 다음 전투가 실제 스폰하는 웨이브(rounds[1]=2마리). 실제 = 프리뷰 "총 7마리"(rounds[0]), 라이브 전투 rounds[1]=2마리. rounds[1..4]가 동일해 rounds[0]→[1]에서만 노출(마스킹).
- **분류**: **① 구현 오류** (프리뷰가 작업.md DoD ② "다음 웨이브 프리뷰 확인"의 정합을 어김 — QA 기대가 DoD와 일치).
- **분류 사유**: QA 기대(프리뷰=실제 다음 전투 웨이브)가 Req-170·DoD ②와 정확히 일치. 근본 원인이 선존 라운드 흐름 리스너 순서라도, 이 작업이 전달하는 프리뷰 기능의 완료 정의를 깨므로 증상이 아닌 원인(회차 증가 타이밍 vs 프리뷰 읽기 순서)을 고쳐야 함(근본 해결 우선).
- **근본 원인**: RoundManager가 IncrementRoundIndex를 자기 OnStateEnter(Maintenance) 리스너 콜백(RoundManager.cs:133)에서 수행 → 같은 Maintenance 진입을 구독하는 RoundInfoViewer.OnStateEnter(RoundInfoViewer.cs:45, GetCurrentRoundData 읽기)와 실행 순서가 경쟁. 현재 프리뷰가 증분 전에 읽음. (roundIndex 0→1로 증분, 전투는 rounds[1] 스폰, rounds[0]은 미전투.)
- **범위/경험 판단 (planner 확정 2026-07-12)**: **(a) 지금 정확 수정.** 프리뷰가 실제 다음 전투 웨이브를 보여줘야 Task-14 종료. 틀린 채 출시 불가 — "Task-14가 이 데이터를 노출하는 순간 표시 진실성은 Task-14가 소유". 가드레일: **최소 침습**(코어 타이밍 전체를 뒤집기보다 프리뷰가 실제 전투 웨이브를 읽게). explore 영향 추적 결과 "크고 위험한 코어 변경만이 유일한 정확 수정"이면 진행 전 planner 재확인(깊은 리팩터는 별도 순차화 가능하되 틀린 프리뷰는 출시 불가).
- **처리 (수정 완료, 재QA 대기)**: explore 영향 추적(`탐색-라운드흐름-리스너순서-코드.md`) 결과 — 정비 진입 시 RoundIndex 읽는 곳=프리뷰+마켓수입 둘 다 증분 후 기대, 증분 전 기대 리스너 없음 → 증분 앞당겨도 무해(마켓 수입 취약성도 함께 해소). 코어 대반전 불필요(큰 리스크 아님).
  - **근본 수정(explore 후보2·RoundManager 단일 파일)**: 회차 증가(+_isRetry 스킵 판정)를 `AdvanceRoundIndexForMaintenance()`로 추출해 **리스너 통지 전**에 확정. 정비 진입 3경로(StartRound 초기·End→정비 재진입·RoundLose 재도전) 모두 이 호출을 거치게 하고, RoundManager 자기 리스너 콜백(OnStateEnter Maintenance)에서 증분 제거 → 증분이 더 이상 리스너 순서와 경쟁하지 않음(취약성 근절). StateBaseController 골격 무변경.
    - 후보1(DefaultExecutionOrder) 기각: 순서 의존 구조 잔존 → 리스너 추가 시 재발하는 증상-덮기. / 후보3(rounds[RoundIndex+1] 직접) 기각: 재도전·엑스트라서 오답.
  - **수정 위치**: `RoundManager.cs` — AdvanceRoundIndexForMaintenance 신규 + StartRound/WaitAndTransitionToMaintenance/WaitAndTransitionAfterRoundLose 3경로 적용 + OnStateEnter(Maintenance) 증분 제거.
  - **검증**: 컴파일 CS 에러 0. 플레이 — 첫 정비 프리뷰 `총 2마리`(=rounds[1], 실제 전투 스폰 2와 일치, 기존 `총 7마리`/rounds[0] 해소), 게임코드 에러 0. EditMode 470 회귀 — 실패는 전부 기존 baseline(Synergy 계열 + SummonTraitIntegrationTests(TACD-253 기원, test 확정)), **내 변경 원인 회귀 0건**.
  - **재QA (통과 2026-07-12)**: qa 라이브 전체 통과. (1) 첫 정비 오프바이원 해소(총 7마리→총 2마리=rounds[1], 실제 스폰 Aggressors.Count=2 일치), (2) 진행 시 RoundIndex 1→2 프리뷰=현재 회차 정합, (3) 재도전 시 RoundIndex 유지·프리뷰 유지(_isRetry 스킵 정상), (4) 마켓 수입 증분 타이밍 변경 후에도 부작용 0. 신규 지적 0건, 회귀 없음. **QA-1 해소 완료.**

## 참고 (무캡 합산 vs 스폰 상한 — 잠재)

- **근거(QA)**: assembler가 entry.count를 무캡 합산(NextWaveCompositionAssembler.cs)하나 실제 스폰은 엔트리당 MaxSpawnCountPerEntry=4 캡(RoundAggressorManager.cs). 단일 엔트리 count>4 웨이브 시 프리뷰 총 마릿수/썸네일이 실제보다 과다.
- **현 상태**: 현 전장 데이터 엔트리 최대 3 → 미노출(현 시점 결함 아님).
- **분류/판단 (planner 확정 2026-07-12)**: **(b) 지금 구현 X + 가드 필수.** 현재 결함 아님(엔트리 최대 3 < 상한 4, 오늘 총량 정확). 표시를 지금 스폰 내부 규칙에 결합은 투기적. 단 조용히 미루지 말고: ① 엔트리 수량이 상한 초과 가능해지면 프리뷰 총량은 실효(상한 반영) 스폰 수 표시 의무, ② 합산 지점에 시끄러운 가드(명시 주석), ③ 처리 시 스포너·프리뷰 공유 '실효 스폰 수' 단일 출처 소비(상한 로직 표시 레이어 복제 금지).
- **처리 (완료)**: `NextWaveCompositionAssembler.cs` 그룹 수량 합산 지점에 명시 주석 가드 추가("원시 수량 합산 — 스폰 상한 미반영; 엔트리가 상한 초과 가능해지면 실효 스폰 수 단일 출처와 정합 필요"). 지금 구현 없음(planner 방침 준수).

## 통과 항목(QA 확인)
- A-1 정비 준비행동 허용(소환×3·배치×2·이동 라이브 성공, IsMarketAvailable=True·_isMaintenancePhase=True) / A-1 전투 중 차단(소환 false, 두 게이트 False) / 프리뷰 정비 이탈 시 정리(totalCountText=""·_previewUnits=0) / assembler·총계 자기정합. 회귀 없음.
