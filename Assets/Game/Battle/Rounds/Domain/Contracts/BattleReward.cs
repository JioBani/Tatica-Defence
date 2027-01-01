using System;

namespace Tatica.Battle.Rounds.Domain.Contracts
{
    /// <summary>임무 완수 시점에 확정한 기본 보상. 원본 설정이 바뀌어도 값이 변하지 않는다.</summary>
    public readonly struct BattleReward
    {
        public BattleReward(int mana, int experience)
        {
            if (mana < 0 || experience < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(mana), $"기본 보상은 음수일 수 없다(마나 {mana}, 경험치 {experience}).");
            }

            Mana = mana;
            Experience = experience;
        }

        public int Mana { get; }

        public int Experience { get; }
    }
}
