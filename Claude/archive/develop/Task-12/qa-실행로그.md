# QA 실행 로그 — Task-12 전장 종료 정산 화면

실행: 2026-07-12 / 인스턴스 `Tatica Defence@70cf0f5e` / Battle 씬 Play.
매체: `execute_code`(codedom C#6, 리플렉션 화이트박스) + `read_console`(NRE 확인) + `GlobalEventBus`/`RoundManager` 실제 구동.
배타 접근: test 멤버에 run_tests 보류 코디네이션 후 단독 Play(진입 시 test idle 확인).

## 배선 사전 검사 (직렬화 8필드)
```
frameCount=13288 isPlaying=True isPaused=False
BattleWinUiManager count=1
  battleWinPanel   : OK -> BattleWinPanel
  totalRoundsText  : OK -> TotalRoundsText
  extraOrdinalRow  : OK -> ExtraOrdinalRow
  extraOrdinalText : OK -> ExtraOrdinalRow   (텍스트가 행 GO에 동거 — SetActive(false) 시 함께 숨김, 정상)
  baseRewardText   : OK -> BaseRewardText
  finalRewardRow   : OK -> FinalRewardRow
  multiplierText   : OK -> MultiplierText
  finalRewardText  : OK -> FinalRewardText
RoundManager: RoundIndex=1 CurrentState=Maintenance normalRoundCount=5 Battlefield='개성 방어전'
  Reward=mana=0 exp=0 (전장SO 정적값), ExtraRounds enabled=False
```
- 판정: 8/8 할당(미할당 NULL 0). ApplySettlementData 경로 NRE 리스크 없음. **1순위 결함 후보(씬 배선 누락) 제거.**

## S-A. DoD①②③ 엑스트라 퇴장 (Task-9)
```
[사전] RoundIndex=5 CurrentExtraOrdinal=0 CurrentState=Combat panel.active=False
[임무완수 발행] _confirmedReward set? True
[결과] CurrentState=BattleWin (기대 BattleWin)
  panel.activeSelf=True (기대 True)
  totalRoundsText='클리어 라운드 : 5'
  extraOrdinalRow.active=True extraOrdinalText='엑스트라 1회차 도달'
  baseRewardText='마나 120 · 경험치 45' (스냅샷 소비 — 전장SO 0/0 아님)
  finalRewardRow.active=False multiplierText='엑스트라 배수 ×-' finalRewardText='최종 보상 : -'
```
- 판정: 엑스트라 퇴장(`ConfirmExtraClearAndExit`) → BattleWin 전이(전장 종료) + 정산 패널 표시. 전투정보(클리어 5·엑스트라 1회차) + 기본보상은 **임무완수 스냅샷**을 소비(전장SO 재조회 아님). 배수·최종 행은 HasFinalReward=false → 숨김(행 내부 placeholder 텍스트 '×-'/'-'는 행이 inactive라 미노출 = 가짜 ×1.0 안 뜸). **DoD①②③ PASS.**

## S-B. DoD① 엑스트라 패배 (Task-8)
```
[사전] RoundIndex=6 ordinal=1 state=Combat
[결과] CurrentState=BattleWin (기대 BattleWin — 엑스트라 패배는 승리정산 종료)
  panel.activeSelf=True
  totalRoundsText='클리어 라운드 : 6'
  extraOrdinalRow.active=True extraOrdinalText='엑스트라 2회차 도달' (ordinal1→2)
  baseRewardText='마나 200 · 경험치 80' (fresh 스냅샷)
  finalRewardRow.active=False
```
- 판정: 엑스트라 구간 `OnRoundLoseEventDto` → BattleWin(Task-8 규칙) → 정산 표시. 스냅샷·전투정보 갱신 확인. **DoD① PASS.**

## S-C. DoD⑤+②③ 비-엑스트라 정규 클리어 승리
```
[사전] RoundIndex=4 ordinal=-1 (비엑스트라)
[결과] CurrentState=BattleWin panel.active=True
  totalRoundsText='클리어 라운드 : 4'
  extraOrdinalRow.active=False (엑스트라 회차행 숨김)
  baseRewardText='마나 60 · 경험치 15'
  finalRewardRow.active=False
```
- 판정: 비-엑스트라 승리는 extraOrdinalReached<0 → extraOrdinalRow 숨김. 기본보상 표시, 최종보상 행 숨김. **DoD⑤·②③ PASS.**

## S-D. DoD③ 게이팅 반대편 (HasFinalReward=true, SF-29 시뮬레이션)
```
[DTO] HasFinalReward=True mult=2.5 finalMana=500 finalExp=200
[표시] finalRewardRow.active=True (기대 True)
  multiplierText='엑스트라 배수 ×2.5'
  finalRewardText='최종 보상 : 마나 500 · 경험치 200'
  extraOrdinalRow.active=True extraOrdinalText='엑스트라 2회차 도달'
  baseRewardText='마나 200 · 경험치 80'
```
- 판정: `Assemble(...ExtraFinalReward(2.5,500,200))` → HasFinalReward=true → `ApplySettlementData`가 finalRewardRow 노출 + 배수/최종 표기. A/B/C의 숨김은 **영구 죽은 행이 아니라 진짜 게이팅**(SF-29 연동 시 정상 노출). **DoD③ 게이팅 계약 PASS.**

## S-E. DoD④ 확인→로비
```
[사전] CurrentState=BattleWin confirmSource set? True activeScene=Battle selectedBattlefield=set
[확인 클릭 후] selectedBattlefield=null (ClearAll 즉시)
--- 다음 프레임 ---
activeScene=BattleFront (기대 BattleFront) selectedBattlefield=null
```
- 판정: `OnConfirmButtonClick` → ClearAll(즉시 null) + LoadScene("BattleFront")(다음 프레임 반영). **DoD④ PASS.**

## S-F. DoD⑥ 회귀
```
MaxFailCount=3
엑스트라 RemainingFailCount=0
정규 fails=2 → Remaining=1 IsMissionFailed=False
정규 fails=3 → IsMissionFailed=True
비엑스트라 ConfirmExit → state Combat→Combat (승리전이 안 함, fail-loud LogError)
```
- 판정: Task-8/9/10 선행 규칙 모두 유지. Task-12는 RoundManager 미변경(구조적 안전). **DoD⑥ PASS.**

## 콘솔 (read_console types=[error])
```
MCP-FOR-UNITY: Client handler exited (remaining clients: 0/1)   ← MCP 브리지 인프라 로그(무해)
[RoundManager] '클리어 확정 후 퇴장'이 부적합 상태에서 호출되었다(...). ← S-F에서 내가 의도 유발한 fail-loud 방어 로그
```
- 정산 표시 경로(S-A~E)에서 게임 코드 error/exception **0**. error 레벨 3건은 MCP 인프라 2건 + 내가 회귀 테스트로 의도 유발한 설계된 fail-loud 1건뿐 → Task-12 결함 아님.

## 결론
- DoD ①②③④⑤⑥ — **전부 통과. 지적 0건.**
- 씬 배선 8/8, 스냅샷 소비 정확, 게이팅 양방향(false 숨김·true 노출) 확증, NRE 0.
- 정리: Play 종료(is_playing=false, 편집 씬 Battle 복귀). SO 읽기전용 — 원복 불필요. test에 QA 종료 신호.
