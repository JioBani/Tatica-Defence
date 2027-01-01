// ─────────────────────────────────────────────
// SynergyStatusEffect: StatusEffect를 상속하는 시너지 전용 SE 추상 클래스.
// ActiveTier를 구독하여 티어 변경/비활성화에 자체적으로 반응한다.
// 구체 시너지 구현체는 OnSynergyActivated/OnSynergyDeactivated/OnSynergyTierChanged를 오버라이드한다.
// TContext 제네릭으로 확장 Context를 타입 안전하게 사용할 수 있다.
// ─────────────────────────────────────────────
using Common.Data.StatusEffects;
using Common.Data.Synergies;
using Common.Scripts.StatusEffect;
using Tatica.Battle.Effects.Domain.Contracts;

namespace Scenes.Battle.Feature.Synergy
{
    /// <summary>
    /// 시너지 전용 SE의 비제네릭 기본 클래스. SynergyController가 생성하여 Defender에 부여한다.
    /// </summary>
    public abstract class SynergyStatusEffect : StatusEffect
    {
        protected SynergyStatusEffect(StatusEffectAsset definition) : base(definition) { }
    }

    /// <summary>
    /// StatusEffect를 상속하는 시너지 전용 SE 추상 클래스.
    /// SynergyActivation.ActiveTier를 구독하여 티어 변경과 비활성화에 자체적으로 반응한다.
    /// </summary>
    /// <typeparam name="TContext">SynergyStatusEffectContext 또는 그 서브클래스.</typeparam>
    public abstract class SynergyStatusEffect<TContext> : SynergyStatusEffect
        where TContext : SynergyStatusEffectContext
    {
        protected SynergyStatusEffect(StatusEffectAsset definition) : base(definition) { }
        /// <summary>이 효과가 속한 시너지 정의 데이터.</summary>
        protected SynergyAsset Definition { get; private set; }

        /// <summary>이 시너지의 카운트·티어 상태.</summary>
        protected SynergyActivation Activation { get; private set; }

        /// <summary>Apply 시 전달된 Context. 서브클래스가 확장 데이터에 접근할 때 사용.</summary>
        protected TContext SynergyContext { get; private set; }

        /// <summary>효과를 켠 뒤 아직 끄지 않았는지 나타낸다.</summary>
        protected bool IsActive { get; private set; }

        /// <summary>사건에 반응할 때 쓰는 식별자. 시너지 하나는 한 소환수에게 보유 효과나 부수 효과 중 하나만 건다.</summary>
        public EffectKey Key => new EffectKey(_definitionId, SynergyContext.Unit.SpawnId);

        /// <summary>사건에 반응하는 순서. 지금의 시너지 효과는 순서를 바꿔도 결과가 같다.</summary>
        public int Priority => 0;

        private string _definitionId;

        /// <summary>SE가 Defender에 부여될 때 호출된다.</summary>
        public override void OnApply(StatusEffectContext context)
        {
            SynergyContext = (TContext)context;
            Definition = SynergyContext.Definition;
            Activation = SynergyContext.Activation;
            _definitionId = $"Synergy/{(int)Definition.Id}";

            Activation.ActiveTier.OnChange += OnActiveTierChanged;
            OnActiveTierChanged(Activation.ActiveTier.Value);
        }

        /// <summary>SE가 제거될 때 호출된다.</summary>
        public override void OnRemove()
        {
            Activation.ActiveTier.OnChange -= OnActiveTierChanged;
            Deactivate();
        }

        /// <summary>티어에 맞춰 효과를 켜고 끈다. 꺼져도 SE를 걷는 것은 이 효과를 건 SynergyController가 한다.</summary>
        private void OnActiveTierChanged(SynergyTier? newTier)
        {
            if (newTier == null)
            {
                Deactivate();
            }
            else if (IsActive)
            {
                OnSynergyTierChanged(newTier.Value);
            }
            else
            {
                IsActive = true;
                OnSynergyActivated(newTier.Value);
            }
        }

        private void Deactivate()
        {
            if (IsActive)
            {
                IsActive = false;
                OnSynergyDeactivated();
            }
        }

        /// <summary>시너지가 활성화될 때 호출된다.</summary>
        protected virtual void OnSynergyActivated(SynergyTier tier) { }

        /// <summary>켠 효과를 끌 때 한 번 호출된다. 티어가 꺼지거나 SE가 걷힐 때이며, 적용한 것을 모두 되돌린다.</summary>
        protected virtual void OnSynergyDeactivated() { }

        /// <summary>시너지가 활성 상태에서 티어가 변경될 때 호출된다.</summary>
        protected virtual void OnSynergyTierChanged(SynergyTier newTier) { }
    }
}
