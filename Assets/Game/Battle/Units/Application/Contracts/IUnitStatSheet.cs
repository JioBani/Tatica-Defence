using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Tatica.Battle.Units.Application.Contracts
{
    /// <summary>유닛 하나의 성급, 능력치와 체력을 바꾸는 행동. 유닛을 소유한 쪽만 쓰고 읽는 쪽에는 IUnitStats를 제공한다.</summary>
    public interface IUnitStatSheet : IUnitStats
    {
        /// <summary>스폰할 때마다 부른다. 이전 유닛의 수정자를 지우고 체력을 가득 채운다.</summary>
        void Initialize(UnitStatTable table, int star = 1, int reinforcement = 0);

        /// <summary>성급을 1 올리고 강화를 0으로 되돌린다. 수정자는 유지하고 체력을 가득 채운다.</summary>
        void UpgradeStar();

        /// <summary>강화 단계를 올린다. 수정자는 유지하고 체력을 가득 채운다.</summary>
        void Reinforce(int amount);

        /// <summary>이 출처가 해당 능력치에 준 수정을 새 값으로 바꾼다. 최대 체력이 줄면 넘친 현재 체력만 깎는다.</summary>
        void SetModifier(UnitStatKind kind, StatModifierSource source, StatModifierType type, float value);

        /// <summary>이 출처가 준 수정만 모든 능력치에서 걷는다. 준 적이 없으면 아무것도 바뀌지 않는다.</summary>
        void RemoveModifiers(StatModifierSource source);

        void TakeDamage(float amount);

        void Heal(float amount);

        void RecoverFullHealth();
    }
}
