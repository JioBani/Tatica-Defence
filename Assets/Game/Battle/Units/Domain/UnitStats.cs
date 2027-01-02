using System;
using System.Collections.Generic;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Tatica.Battle.Units.Domain
{
    /// <summary>유닛 하나의 성급, 강화, 능력치와 현재 체력. 모든 행동은 현재 체력을 0과 최대 체력 사이로 유지한다.</summary>
    public sealed class UnitStats
    {
        private readonly Dictionary<UnitStatKind, UnitStat> _stats = new Dictionary<UnitStatKind, UnitStat>();
        private readonly UnitStat _maxHealth;

        private UnitStatTable _table;

        public UnitStats()
        {
            foreach (UnitStatKind kind in Enum.GetValues(typeof(UnitStatKind)))
            {
                _stats.Add(kind, new UnitStat(UnitStatMetadataCatalog.Get(kind)));
            }
            _maxHealth = _stats[UnitStatKind.MaxHealth];
        }

        public int Star { get; private set; } = 1;

        public int Reinforcement { get; private set; }

        public float Health { get; private set; }

        public UnitStat Get(UnitStatKind kind)
        {
            return _stats.TryGetValue(kind, out UnitStat stat)
                ? stat
                : throw new ArgumentOutOfRangeException(nameof(kind), kind, "정의하지 않은 능력치다.");
        }

        /// <summary>이전 유닛의 수정자를 지우고 새 정의와 성급으로 시작한다. 체력은 가득 채운다.</summary>
        public void Initialize(UnitStatTable table, int star, int reinforcement)
        {
            _table = table ?? throw new ArgumentNullException(nameof(table));
            Star = star;
            Reinforcement = reinforcement;
            foreach (KeyValuePair<UnitStatKind, UnitStat> entry in _stats)
            {
                entry.Value.Reset(ReadBaseValue(entry.Key, entry.Value));
            }
            RecoverFullHealth();
        }

        /// <summary>성급을 1 올리고 강화를 0으로 되돌린다.</summary>
        public void UpgradeStar()
        {
            ChangeGrade(Star + 1, 0);
        }

        public void Reinforce(int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "강화량은 1 이상이어야 한다.");
            }
            ChangeGrade(Star, Reinforcement + amount);
        }

        public void SetModifier(UnitStatKind kind, StatModifier modifier)
        {
            Get(kind).SetModifier(modifier);
            LimitHealth();
        }

        /// <summary>이 출처가 준 수정자를 모든 능력치에서 지운다.</summary>
        public void RemoveModifiers(StatModifierSource source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            foreach (UnitStat stat in _stats.Values)
            {
                stat.RemoveModifier(source);
            }
            LimitHealth();
        }

        public void TakeDamage(float amount)
        {
            ValidateAmount(amount);
            Health = Math.Max(0f, Health - amount);
        }

        public void Heal(float amount)
        {
            ValidateAmount(amount);
            Health = Math.Min(Health + amount, _maxHealth.CurrentValue);
        }

        public void RecoverFullHealth()
        {
            Health = _maxHealth.CurrentValue;
        }

        private void ChangeGrade(int star, int reinforcement)
        {
            if (_table == null)
            {
                throw new InvalidOperationException("초기화하지 않은 유닛은 승급하거나 강화할 수 없다.");
            }

            Star = star;
            Reinforcement = reinforcement;
            foreach (KeyValuePair<UnitStatKind, UnitStat> entry in _stats)
            {
                entry.Value.SetBaseValue(ReadBaseValue(entry.Key, entry.Value));
            }
            RecoverFullHealth();
        }

        /// <summary>강화 한 단계는 성급 한 단계와 같은 칸을 읽는다.</summary>
        private float ReadBaseValue(UnitStatKind kind, UnitStat stat)
        {
            return _table.TryGetValue(kind, Star + Reinforcement, out float value) ? value : stat.Metadata.Default;
        }

        private void LimitHealth()
        {
            Health = Math.Min(Health, _maxHealth.CurrentValue);
        }

        private static void ValidateAmount(float amount)
        {
            // NaN도 걸러지도록 부정형으로 비교한다.
            if (!(amount >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "피해와 회복량은 0 이상이어야 한다.");
            }
        }
    }
}
