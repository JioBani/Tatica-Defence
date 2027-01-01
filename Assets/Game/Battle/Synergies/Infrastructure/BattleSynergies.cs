using System.Collections.Generic;
using Scenes.Battle.Feature.Synergy.SynergyControllers;

namespace Tatica.Battle.Synergies.Infrastructure
{
    /// <summary>
    /// 전장에서 쓰는 시너지 동작 목록. 새 동작은 여기에 한 줄을 더하고 에셋의 동작 키에 같은 값을 적는다.
    /// 구현이 기존 소환수와 상태 효과 타입을 쓰므로 그 타입들이 이관될 때까지 Bootstrap 대신 여기에 둔다.
    /// </summary>
    public static class BattleSynergies
    {
        public static IReadOnlyList<SynergyRegistration> Registrations { get; } = new[]
        {
            SynergyRegistration.Create("Bruiser", (activation, _) => new BruiserSynergyController(activation)),
            SynergyRegistration.Create("Arcanist",
                (activation, dependencies) => new ArcanistSynergyController(activation, dependencies.ArcanistSpellPower)),
            SynergyRegistration.Create("Freljord", (activation, _) => new FreljordSynergyController(activation)),
            SynergyRegistration.Create("Warmonger",
                (activation, dependencies) => new WarmongerSynergyController(activation, dependencies.Roster)),
            SynergyRegistration.Create("Gunslinger", (activation, _) => new GunslingerSynergyController(activation)),
            SynergyRegistration.Create("SummonTrait", (activation, _) => new SummonTraitSynergyController(activation)),
        };
    }
}
