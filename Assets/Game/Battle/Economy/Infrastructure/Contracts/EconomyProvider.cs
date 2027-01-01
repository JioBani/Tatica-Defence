using System;
using Tatica.Battle.Economy.Application;
using Tatica.Battle.Economy.Application.Contracts;
using Tatica.Content.Economy.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Economy.Infrastructure.Contracts
{
    /// <summary>씬에 입력한 수입표로 이번 전장의 경제를 만들어 제공한다.</summary>
    public class EconomyProvider : MonoBehaviour
    {
        [SerializeField] private ManaIncomeAsset manaIncome;

        private BattleEconomy _economy;

        /// <summary>다른 컴포넌트의 Awake 순서와 관계없이 쓸 수 있도록 처음 읽을 때 만든다.</summary>
        public IEconomyLedger Ledger => _economy ??= CreateEconomy();

        private BattleEconomy CreateEconomy()
        {
            if (manaIncome == null)
            {
                throw new InvalidOperationException("[EconomyProvider] 마나 수입표가 연결되지 않았습니다. 실제 지급과 예상치가 모두 이 표를 씁니다.");
            }
            return new BattleEconomy(manaIncome.CreateDefinition());
        }
    }
}
