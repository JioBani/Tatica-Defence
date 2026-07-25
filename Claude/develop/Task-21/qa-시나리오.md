# Task-21 — QA 시나리오 (소환 터미널 다음 라운드 마나 수입 예상치 표시)

> 대상: DoD-S1(예상치 조회 표면·기본마나+이자·연승연패 미포함) / S2(터미널 '다음 수입 +{n}' 표시) / S3(정비 중 입력(보유 마나) 변화 시 실시간 갱신 — RoundManager.Instance 의존, 라이브 중점) + 예상치=실제지급 일치 + 회귀. 매체: `execute_code`(RxValue·UI·순수계산 리플렉션 관측/구동) + QA Screenshot + `manage_editor`(Play). **전투 불필요 — 정비 페이즈 단독 검증.**
>
> **엔드포인트 보완 사유**: 예상치 RxValue·UI 텍스트·ManaIncomeConfig 계산은 QA 커맨드에 없음 → execute_code 리플렉션으로 보완(관측 + 실 RxValue 구동).

## 전제
- 씬 Battle.unity, 라운드1 정비(RoundIndex=1). ManaIncomeConfig: baseManaPerRound=[0,1000,6,7,8,9,…15], per=10/step=1/max=3. 예상치=base(RoundIndex+1)+min(Mana/10,3), streak 0.

## 스텝 (행동 → 관측 → 판정)
1. `manage_editor{play}` → isPaused 잔류 해제 → Maintenance 확인.
2. **베이스라인(S1·S2)** execute_code: RoundIndex, Mana, NextRoundIncomeEstimate, baseManaPerRound/이자파라미터. 기대 예상치=base(clamp(idx+1))+min(Mana/10,3) 계산해 RxValue와 대조. UI.incomeEstimateText.text=='다음 수입 +{est}' 및 배선 확인.
3. **실시간 갱신(S3, 핵심)** execute_code: 원본 Mana 저장 → `Mana.Value`를 이자 경계 넘는 값들(5/15/25/35/1000)로 순차 설정(실 RxValue set → Mana.OnChange → RecalculateNextRoundIncomeEstimate[RoundManager.Instance.RoundIndex 의존] → NextRoundIncomeEstimate.OnChange → UI). 각 설정 후 estimate + UI 텍스트가 즉시 갱신되는지 관측(기대 이자 0/1/2/3). → 원본 Mana 복원.
4. **예상치=실제지급(S1 경계)** execute_code 리플렉션: private `ComputeRoundStartIncome(idx)`·`GetRoundStartIncome()` 호출 → estimate==ComputeRoundStartIncome(RoundIndex+1), 실제지급 entry==ComputeRoundStartIncome(RoundIndex) 확인(동일 함수 공유, 인덱스만 +1, streak 0).
5. **표시(S2 시각)** `Screenshot`/`manage_camera` 고해상 → 터미널 '다음 수입 +9' 채증. incomeEstimateText/manaText RectTransform 스크린 rect 측정으로 현재마나-예상치 페어 배치 확인.
6. **회귀** 콘솔 error 0.
7. **정리** Mana 복원·isPaused=false·timeScale=1 → `manage_editor{stop}` → editor_state is_playing=false/is_paused=false.

## 재현 요지 (execute_code, CodeDom/C#6)
- 리플렉션 getter/setter. Mana·estimate = RxValue `.Value`. 실 갱신 구동 = `SetVal(Mana,"Value",n)` (실 OnChange 발화).
- 예상치=실제 확인 = private `ComputeRoundStartIncome` reflection invoke(idx, idx+1).

(관측 스냅샷 원문은 qa-실행로그.md.)
