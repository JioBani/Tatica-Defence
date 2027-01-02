using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Summoners.Bilgewater.Synergy.Application;

namespace Tatica.Summoners.Bilgewater.Synergy.Presentation
{
    /// <summary>추가 피해를 입은 대상 위에 피해량을 띄운다.</summary>
    public sealed class GunslingerPresentation : IGunslingerPresentation
    {
        public void ShowExtraDamage(IEffectMessageView target, float damage)
        {
            target.ShowMessage($"{damage:F0}!", EffectMessageTone.Damage);
        }
    }
}
