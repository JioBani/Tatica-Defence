using Common.Data.StatusEffects;
using Scenes.Battle.Feature.Unit.Defenders;

namespace Tatica.Battle.Synergies.Infrastructure
{
    /// <summary>시너지 동작을 만들 때 쓸 수 있는 씬 의존성.</summary>
    public sealed class SynergyDependencies
    {
        public SynergyDependencies(SummonedUnitRoster roster, StatusEffectAsset arcanistSpellPower)
        {
            Roster = roster;
            ArcanistSpellPower = arcanistSpellPower;
        }

        public SummonedUnitRoster Roster { get; }

        /// <summary>비전 마법사가 아닌 소환수에게 거는 주문력 효과의 정의.</summary>
        public StatusEffectAsset ArcanistSpellPower { get; }
    }
}
