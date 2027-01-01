using System;
using System.Collections.Generic;
using Tatica.Battle.Units.Application.Contracts;
using Tatica.Battle.Units.Domain;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Tatica.Battle.Units.Application
{
    /// <summary>
    /// 유닛의 능력치와 체력을 바꾸는 행동. 상태를 모두 확정한 뒤 능력치, 체력, 성급 순서로 알린다.
    /// 통지를 받은 쪽이 다시 행동을 부르면 상태는 바로 바뀌고, 그 변경은 진행 중인 통지에 이어서 알린다.
    /// </summary>
    public sealed class UnitStatSheet : IUnitStats
    {
        private readonly UnitStats _stats = new UnitStats();
        private readonly Dictionary<UnitStatKind, StatValue> _values = new Dictionary<UnitStatKind, StatValue>();
        private readonly HealthValue _health;

        private GradeChangedInfo? _pendingGrade;
        private bool _isPublishing;

        public UnitStatSheet()
        {
            foreach (UnitStatKind kind in Enum.GetValues(typeof(UnitStatKind)))
            {
                _values.Add(kind, new StatValue(_stats.Get(kind)));
            }
            _health = new HealthValue(_stats);
        }

        public event Action<GradeChangedInfo> OnGradeChanged;

        public int Star => _stats.Star;

        public int Reinforcement => _stats.Reinforcement;

        public IUnitHealth Health => _health;

        public IUnitStat MaxHealth => Get(UnitStatKind.MaxHealth);

        public IUnitStat Attack => Get(UnitStatKind.Attack);

        public IUnitStat Defense => Get(UnitStatKind.Defense);

        public IUnitStat AttackSpeed => Get(UnitStatKind.AttackSpeed);

        public IUnitStat AttackRange => Get(UnitStatKind.AttackRange);

        public IUnitStat MoveSpeed => Get(UnitStatKind.MoveSpeed);

        public IUnitStat CriticalChance => Get(UnitStatKind.CriticalChance);

        public IUnitStat CriticalDamageMultiplier => Get(UnitStatKind.CriticalDamageMultiplier);

        public IUnitStat CooldownReduction => Get(UnitStatKind.CooldownReduction);

        public IUnitStat DamageDealtIncrease => Get(UnitStatKind.DamageDealtIncrease);

        public IUnitStat Get(UnitStatKind kind)
        {
            return _values.TryGetValue(kind, out StatValue value)
                ? value
                : throw new ArgumentOutOfRangeException(nameof(kind), kind, "정의하지 않은 능력치다.");
        }

        /// <summary>스폰할 때마다 부른다. 이전 유닛의 수정자를 지우고 체력을 가득 채운다.</summary>
        public void Initialize(UnitStatTable table, int star = 1, int reinforcement = 0)
        {
            _stats.Initialize(table, star, reinforcement);

            // 통지 중에 재사용되더라도 이전 유닛의 승급을 새 유닛의 것으로 알리지 않는다.
            _pendingGrade = null;
            Publish();
        }

        /// <summary>성급을 1 올리고 강화를 0으로 되돌린다. 수정자는 유지하고 체력을 가득 채운다.</summary>
        public void UpgradeStar()
        {
            _stats.UpgradeStar();
            PublishGrade();
        }

        /// <summary>강화 단계를 올린다. 수정자는 유지하고 체력을 가득 채운다.</summary>
        public void Reinforce(int amount)
        {
            _stats.Reinforce(amount);
            PublishGrade();
        }

        /// <summary>
        /// 이 출처가 해당 능력치에 준 수정을 새 값으로 바꾼다. 최대 체력이 줄면 넘친 현재 체력만 깎는다.
        /// </summary>
        public void SetModifier(UnitStatKind kind, StatModifierSource source, StatModifierType type, float value)
        {
            _stats.SetModifier(kind, new StatModifier(source, type, value));
            Publish();
        }

        /// <summary>이 출처가 준 수정만 모든 능력치에서 걷는다. 준 적이 없으면 아무것도 바뀌지 않는다.</summary>
        public void RemoveModifiers(StatModifierSource source)
        {
            _stats.RemoveModifiers(source);
            Publish();
        }

        public void TakeDamage(float amount)
        {
            _stats.TakeDamage(amount);
            Publish();
        }

        public void Heal(float amount)
        {
            _stats.Heal(amount);
            Publish();
        }

        public void RecoverFullHealth()
        {
            _stats.RecoverFullHealth();
            Publish();
        }

        private void PublishGrade()
        {
            _pendingGrade = new GradeChangedInfo(Star, Reinforcement);
            Publish();
        }

        private void Publish()
        {
            // 통지 안에서 다시 불리면 바깥 반복이 이어서 알린다. 구독자마다 값의 순서가 뒤바뀌지 않는다.
            if (!_isPublishing)
            {
                _isPublishing = true;
                try
                {
                    while (PublishNext())
                    {
                    }
                }
                finally
                {
                    _isPublishing = false;
                }
            }
        }

        /// <summary>아직 알리지 않은 변경 하나를 알린다. 남은 변경이 없으면 false다.</summary>
        private bool PublishNext()
        {
            foreach (StatValue value in _values.Values)
            {
                if (value.TryPublish())
                {
                    return true;
                }
            }

            if (_health.TryPublish())
            {
                return true;
            }

            if (_pendingGrade.HasValue)
            {
                GradeChangedInfo grade = _pendingGrade.Value;
                _pendingGrade = null;
                OnGradeChanged?.Invoke(grade);
                return true;
            }
            return false;
        }

        private sealed class StatValue : IUnitStat
        {
            private readonly UnitStat _stat;
            private float _published;

            public StatValue(UnitStat stat)
            {
                _stat = stat;
                _published = stat.CurrentValue;
            }

            public event Action<float> OnChange;

            public UnitStatMetadata Metadata => _stat.Metadata;

            public float CurrentValue => _stat.CurrentValue;

            public bool TryPublish()
            {
                float current = CurrentValue;
                bool isChanged = !current.Equals(_published);
                if (isChanged)
                {
                    _published = current;
                    OnChange?.Invoke(current);
                }
                return isChanged;
            }
        }

        private sealed class HealthValue : IUnitHealth
        {
            private readonly UnitStats _stats;
            private float _published;

            public HealthValue(UnitStats stats)
            {
                _stats = stats;
                _published = stats.Health;
            }

            public event Action<float> OnChange;

            public float Value => _stats.Health;

            public bool TryPublish()
            {
                float current = Value;
                bool isChanged = !current.Equals(_published);
                if (isChanged)
                {
                    _published = current;
                    OnChange?.Invoke(current);
                }
                return isChanged;
            }
        }
    }
}
