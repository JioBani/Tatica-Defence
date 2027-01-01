namespace Tatica.Battle.Effects.Application.Contracts
{
    /// <summary>유닛 하나의 위에 효과의 결과를 보여 주는 곳.</summary>
    public interface IEffectMessageView
    {
        void ShowMessage(string text, EffectMessageTone tone);
    }
}
