using System.Reflection;
using Scenes.Battle.Feature.Synergy;
using Scenes.Battle.Feature.Unit.Defenders;
using Scenes.Battle.Feature.Units;
using Tatica.Battle.Synergies.Application;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tests.Editor
{
    /// <summary>씬 없이 시너지를 시험할 때 쓰는 사전 조건 설정.</summary>
    public static class SynergyTestExtensions
    {
        /// <summary>실제 판정 규칙으로 계산한 상태를 보여 준다. 배치를 거치지 않고 티어 변화만 시험할 때 쓴다.</summary>
        public static void Recalculate(this SynergyActivation activation, int count)
        {
            var state = new SynergyState(activation.Definition.CreateDefinition());
            state.Recalculate(count);
            ((ISynergyStateView)activation).Show(state);
        }

        /// <summary>풀에서 꺼낸 것처럼 스폰 번호를 준다.</summary>
        public static void AssignSpawnId(this Defender defender, long value)
        {
            PropertyInfo property = typeof(Unit).GetProperty(nameof(Unit.SpawnId));
            property.SetValue(defender, new UnitSpawnId(value));
        }
    }
}
