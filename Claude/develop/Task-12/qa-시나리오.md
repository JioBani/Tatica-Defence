# QA 시나리오 — Task-12 전장 종료 정산 화면

> 재실행 가능한 라이브 검증 절차. Battle 씬 Play 진입 전제. 인스턴스 `Tatica Defence@70cf0f5e` 고정.
> DoD(Req-178/179 + 체크리스트 ①②③): ①엑스트라 '클리어 확정 후 퇴장'(Task-9)·엑스트라 패배(Task-8) → BattleWin → 정산 화면 표시·전장 종료 / ②정산 화면에 전투 정보(총 클리어 라운드 수·도달 엑스트라 회차) 표시 / ③최종 보상(배수 포함) 표시 — SF-29 미연동이라 배수·최종은 HasFinalReward 게이팅으로 값 있을 때만 노출(가짜 ×1.0 금지), 기본 보상은 표시 / ④확인→로비 전환 / ⑤비-엑스트라 승리 시 엑스트라 회차 행 숨김 / ⑥선행 규칙 회귀 없음.

## 대상 코드 (impl 산출)
- `Assets/Scenes/Battle/Feature/Ui/RoundInfos/BattleWinUiManager.cs` (수정): 승리 화면을 정산 화면으로 확장. `OnMissionCompletedEventDto` 구독→확정 보상 스냅샷 보관(`_confirmedReward`), `OnBattleWinEventDto` 수신→`BuildSettlementData`(스냅샷 없으면 InvalidOperationException fail-loud)→`ApplySettlementData`(텍스트·행 게이팅)→`EnqueueShowPanel`. 확인→ClearAll+LoadScene("BattleFront").
- `BattleSettlementData.cs` (신규): 정산 표시 계약(불변). 기본 보상 생성자(HasFinalReward=false) / 3단 보상 생성자(HasFinalReward=true, 배수·최종 유한양수·비음수 불변식 검증).
- `BattleSettlementAssembler.cs` (신규): 순수 조립. `Assemble(roundIndex, currentExtraOrdinal, baseMana, baseExp, ExtraFinalReward?)` — finalReward null이면 기본만, 있으면 3단.
- 씬(Battle.unity) BattleWinPanel: 직렬화 요소 8개(battleWinPanel/totalRoundsText/extraOrdinalRow/extraOrdinalText/baseRewardText/finalRewardRow/multiplierText/finalRewardText).

## 관측 기제 (동기 경로)
- `EnqueueShowPanel`은 큐가 비어있으면 `ShowPanel()`(패널 SetActive(true))을 동기 실행, `ApplySettlementData`(텍스트·행 SetActive)도 `OnBattleWin` 내 동기 실행 → **`OnBattleWinEventDto` 발행 즉시 한 execute_code 호출 내에서** 패널·텍스트·행 상태를 전부 관측 가능(D-8 최저비용 동기 경로).
- 승리 종료는 **실제 트리거**로 유발(리플렉션 상태 주입 후): 엑스트라 퇴장=`ConfirmExtraClearAndExit()`, 엑스트라 패배=`OnRoundLoseEventDto` 발행(엑스트라 구간), 비-엑스트라=`RequestStateChange(BattleWin)`.
- 상태 주입: `<RoundIndex>k__BackingField`(리플렉션), `IsExtraRoundActive.Value`, base `_currentState`(리플렉션). 기본 보상 스냅샷은 `OnMissionCompletedEventDto(mana,exp)` 직접 발행으로 시드(값을 전장SO 0/0과 구별되는 고유값으로 넣어 스냅샷 소비 확인).

## 스텝 (배타 접근: test에 run_tests 보류 코디네이션 후 진행)

### 배선 사전 검사 (1순위 결함 후보)
BattleWinUiManager 직렬화 8필드가 씬에서 할당됐는지 리플렉션 검사 → **8/8 OK(미할당 0)**. NRE 리스크 없음.

### S-A. DoD①②③ 엑스트라 퇴장 경로 (Task-9)
RoundIndex=normalCount(=5, 서수0)+IsExtraRoundActive=true+state=Combat, `OnMissionCompletedEventDto(120,45)` 시드 → `ConfirmExtraClearAndExit()`. 관측: CurrentState=BattleWin, panel.active=True, totalRoundsText, extraOrdinalRow.active/text, baseRewardText(스냅샷), finalRewardRow.active(=False).

### S-B. DoD① 엑스트라 패배 경로 (Task-8)
RoundIndex=normalCount+1(서수1)+Combat, `OnMissionCompletedEventDto(200,80)` 시드 → `OnRoundLoseEventDto` 발행. 관측: CurrentState=BattleWin(승리정산 종료), panel.active, 전투정보/보상 갱신.

### S-C. DoD⑤+②③ 비-엑스트라 정규 클리어 승리
RoundIndex=normalCount-1(=4, 서수-1)+IsExtraRoundActive=false+state=End, `OnMissionCompletedEventDto(60,15)` 시드 → `RequestStateChange(BattleWin)`. 관측: extraOrdinalRow.active=**False**(회차 행 숨김), totalRoundsText, finalRewardRow.active=False.

### S-D. DoD③ 게이팅 반대편 (HasFinalReward=true)
`BattleSettlementAssembler.Assemble(6,1,200,80, ExtraFinalReward(2.5,500,200))` → HasFinalReward=true DTO를 `ApplySettlementData`(리플렉션)로 표시. 관측: finalRewardRow.active=**True**, multiplierText='×2.5', finalRewardText='마나500/경험치200' → 숨김이 영구 죽은 행이 아니라 진짜 게이팅임을 확증.

### S-E. DoD④ 확인→로비
승리 정산 후 `OnConfirmButtonClick()` → selectedBattlefield=null(ClearAll 즉시) → 다음 프레임 activeScene=BattleFront.

### S-F. DoD⑥ 회귀 (동기)
MaxFailCount=3, 엑스트라 RemainingFailCount=0, 정규 fails=2→(Remaining1,미실패)/3→(실패), 비-엑스트라 ConfirmExit 거부(state 유지)=Task-8/9/10 규칙 유지. Task-12는 RoundManager 미변경.

## 판정 매핑

| DoD | 방법 | 결과(2026-07-12) |
|-----|------|------|
| ① 엑스트라 퇴장/패배→BattleWin→정산 표시·종료 | S-A, S-B | PASS |
| ② 전투 정보(클리어 라운드·엑스트라 회차) 표시 | S-A/B/C | PASS |
| ③ 보상 게이팅(false 숨김·true 노출), 기본보상 표시 | S-A/B/C(false) + S-D(true) | PASS |
| ④ 확인→로비 전환 | S-E | PASS |
| ⑤ 비-엑스트라 승리 시 엑스트라 회차 행 숨김 | S-C | PASS |
| ⑥ 선행 규칙 회귀 없음 | S-F | PASS |

## 정리
- Play 종료(is_playing=false), 편집 씬 Battle 복귀. SO(Battlefield.Reward) 읽기만 — 원복 불필요. 편집모드 씬 변경 없음.
- test에 QA 종료 신호(run_tests 재개 허용).

## 관측면 한계 / 참고
- 실제 버튼 픽셀 클릭이 아니라 onClick 대상 public 콜백(`OnConfirmButtonClick`) 직접 호출 + 씬/상태 관측. onClick 배선 자체는 인스펙터 지속호출로 별도 확인 가능하나 본 회차는 콜백 직접 구동으로 대체.
- (참고, 지적 아님) totalRoundsText는 `RoundManager.RoundIndex`를 그대로 "총 클리어 라운드 수"로 표기(설계 DD 계약). RoundIndex의 1-기반/시작값 의미는 선행 라운드 진행(Task-7) 소관으로 Task-12 표시 책임 밖 — 설계 계약대로 충실 표시됨.
