using System;
using Tatica.Battle.Units.Application.Contracts;

namespace Tatica.Battle.Combat.Application.Contracts
{
    /// <summary>투사체 한 발의 발사 요청. 기초 피해만 정하고 치명타, 방어와 적중 처리는 전투가 맡는다.</summary>
    public sealed class ShotRequest
    {
        private readonly Func<IUnitStats, float> _readBaseDamage;

        /// <param name="readBaseDamage">공격자의 현재 능력치로 기초 피해를 계산한다. 발사할 때와 적중할 때 각각 불린다.</param>
        public ShotRequest(Func<IUnitStats, float> readBaseDamage)
        {
            _readBaseDamage = readBaseDamage ?? throw new ArgumentNullException(nameof(readBaseDamage));
        }

        public float ReadBaseDamage(IUnitStats attacker)
        {
            return _readBaseDamage(attacker);
        }
    }
}
