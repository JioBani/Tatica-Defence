using System;
using Tatica.Battle.Synergies.Application.Contracts;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>시너지 동작 하나의 등록 정보. 씬이나 동작 객체를 만들지 않고도 어떤 구현인지 읽을 수 있다.</summary>
    public sealed class SynergyRegistration
    {
        private readonly Func<ISynergyBehavior> _create;

        private SynergyRegistration(string behaviorId, Type behaviorType, Func<ISynergyBehavior> create)
        {
            BehaviorId = behaviorId;
            BehaviorType = behaviorType;
            _create = create;
        }

        public string BehaviorId { get; }

        /// <summary>실행 구현 형식.</summary>
        public Type BehaviorType { get; }

        public static SynergyRegistration Create<TBehavior>(string behaviorId, Func<TBehavior> create)
            where TBehavior : class, ISynergyBehavior
        {
            if (string.IsNullOrWhiteSpace(behaviorId))
            {
                throw new ArgumentException($"{typeof(TBehavior).FullName}의 동작 키가 비어 있다.", nameof(behaviorId));
            }
            if (create == null)
            {
                throw new ArgumentNullException(nameof(create), $"시너지 동작 '{behaviorId}'의 생성 함수가 없다.");
            }

            return new SynergyRegistration(behaviorId, typeof(TBehavior), create);
        }

        internal ISynergyBehavior CreateBehavior()
        {
            return _create();
        }
    }
}
