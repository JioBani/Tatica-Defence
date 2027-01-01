using System;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Effects.Domain.Contracts
{
    /// <summary>
    /// 걸려 있는 효과 하나를 가리키는 값. 효과 정의와 효과를 가진 유닛의 생성 번호로 정하므로 등록한 순서가 바뀌어도 같다.
    /// </summary>
    public readonly struct EffectKey : IEquatable<EffectKey>, IComparable<EffectKey>
    {
        private readonly string _definitionId;
        private readonly UnitSpawnId _owner;

        /// <param name="definitionId">다른 종류의 효과와 겹치지 않는 정의 ID.</param>
        public EffectKey(string definitionId, UnitSpawnId owner)
        {
            if (string.IsNullOrWhiteSpace(definitionId))
            {
                throw new ArgumentException("효과 정의 ID가 비어 있다.", nameof(definitionId));
            }
            _definitionId = definitionId;
            _owner = owner;
        }

        public int CompareTo(EffectKey other)
        {
            int definition = string.CompareOrdinal(_definitionId, other._definitionId);
            return definition != 0 ? definition : _owner.CompareTo(other._owner);
        }

        public bool Equals(EffectKey other)
        {
            return _definitionId == other._definitionId && _owner.Equals(other._owner);
        }

        public override bool Equals(object other)
        {
            return other is EffectKey key && Equals(key);
        }

        public override int GetHashCode()
        {
            return ((_definitionId?.GetHashCode() ?? 0) * 397) ^ _owner.GetHashCode();
        }

        public override string ToString()
        {
            return $"{_definitionId}({_owner})";
        }
    }
}
