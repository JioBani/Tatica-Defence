using System;
using Tatica.Content.Economy;
using Tatica.Content.Economy.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Economy.Infrastructure.Contracts
{
    /// <summary>씬에 입력한 이번 전장의 경제 설정을 제공한다.</summary>
    public class EconomyProvider : MonoBehaviour
    {
        [SerializeField] private ManaIncomeAsset manaIncome;

        public ManaIncomeDefinition CreateIncome()
        {
            if (manaIncome == null)
            {
                throw new InvalidOperationException("[EconomyProvider] 마나 수입표가 연결되지 않았습니다. 실제 지급과 예상치가 모두 이 표를 씁니다.");
            }
            return manaIncome.CreateDefinition();
        }
    }
}
