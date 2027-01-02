using Tatica.Battle.Effects.Application.Contracts;

namespace Tatica.Summoners.Bilgewater.Synergy.Application
{
    /// <summary>총잡이 효과의 결과 표시.</summary>
    public interface IGunslingerPresentation
    {
        void ShowExtraDamage(IEffectMessageView target, float damage);
    }
}
