using Tatica.Battle.Effects.Application.Contracts;

namespace Tatica.Summoners.Noxus.Synergy.Application
{
    /// <summary>전쟁기계 효과의 결과 표시.</summary>
    public interface IWarmongerPresentation
    {
        void ShowHeal(IEffectMessageView target, float amount);
    }
}
