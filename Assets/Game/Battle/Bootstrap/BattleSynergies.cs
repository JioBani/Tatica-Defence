using System.Collections.Generic;
using Tatica.Battle.Synergies.Application;
using Tatica.Summoners.Bilgewater.Synergy.Application;
using Tatica.Summoners.Bilgewater.Synergy.Presentation;
using Tatica.Summoners.Demacia.Synergy.Application;
using Tatica.Summoners.Noxus.Synergy.Application;
using Tatica.Summoners.Noxus.Synergy.Presentation;
using Tatica.Summoners.Shurima.Synergy.Application;
using Tatica.Synergies.Bruiser.Application;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>
    /// 전장에서 쓰는 시너지 동작의 등록 목록. 전장과 누락 검사가 같은 목록을 읽는다.
    /// 새 동작은 여기에 한 항목을 더하고 에셋의 동작 키에 같은 값을 적는다. 수치만 다른 시너지는 에셋만 추가한다.
    /// </summary>
    public static class BattleSynergies
    {
        public static IReadOnlyList<SynergyRegistration> Registrations { get; } = new[]
        {
            SynergyRegistration.Create(BruiserSynergy.BehaviorId, () => new BruiserSynergy()),
            SynergyRegistration.Create(ArcanistSynergy.BehaviorId, () => new ArcanistSynergy()),
            SynergyRegistration.Create(FreljordSynergy.BehaviorId, () => new FreljordSynergy()),
            SynergyRegistration.Create(WarmongerSynergy.BehaviorId, () => new WarmongerSynergy(new WarmongerPresentation())),
            SynergyRegistration.Create(GunslingerSynergy.BehaviorId, () => new GunslingerSynergy(new GunslingerPresentation())),
            // 소환수 특성 8종이 함께 쓴다. 특성에 효과가 정해지면 전용 동작을 등록하고 그 특성 에셋의 키를 바꾼다.
            SynergyRegistration.Create("SummonTrait", () => new CountOnlySynergy()),
        };
    }
}
