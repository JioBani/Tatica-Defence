using System;

namespace Tatica.Battle.Units.Domain.Contracts
{
    /// <summary>
    /// 유닛을 한 번 꺼내 풀로 돌려보낼 때까지를 구분하는 번호. 같은 객체를 다시 꺼내면 번호가 달라진다.
    /// </summary>
    public readonly struct UnitSpawnId : IEquatable<UnitSpawnId>, IComparable<UnitSpawnId>
    {
        private readonly long _value;

        public UnitSpawnId(long value)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "생성 번호는 1부터 센다.");
            }
            _value = value;
        }

        /// <summary>아직 꺼내지 않았거나 풀로 돌아간 상태.</summary>
        public static UnitSpawnId None => default;

        public bool IsValid => _value > 0;

        /// <summary>먼저 꺼낸 유닛이 앞에 온다.</summary>
        public int CompareTo(UnitSpawnId other)
        {
            return _value.CompareTo(other._value);
        }

        public bool Equals(UnitSpawnId other)
        {
            return _value == other._value;
        }

        public override bool Equals(object other)
        {
            return other is UnitSpawnId id && Equals(id);
        }

        public override int GetHashCode()
        {
            return _value.GetHashCode();
        }

        public override string ToString()
        {
            return IsValid ? $"생성 {_value}" : "생성 없음";
        }
    }
}
