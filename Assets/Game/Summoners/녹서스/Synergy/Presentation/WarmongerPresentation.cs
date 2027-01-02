using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Summoners.Noxus.Synergy.Application;

namespace Tatica.Summoners.Noxus.Synergy.Presentation
{
    /// <summary>회복한 전쟁기계 위에 회복량을 띄운다.</summary>
    public sealed class WarmongerPresentation : IWarmongerPresentation
    {
        public void ShowHeal(IEffectMessageView target, float amount)
        {
            target.ShowMessage($"+{amount:F0}", EffectMessageTone.Heal);
        }
    }
}
