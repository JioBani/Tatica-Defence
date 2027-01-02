namespace Tatica.Content.Battlefields
{
    /// <summary>전장을 클리어하면 받는 보상.</summary>
    public sealed class RewardDefinition
    {
        public RewardDefinition(int mana, int experience)
        {
            Mana = mana;
            Experience = experience;
        }

        public int Mana { get; }

        public int Experience { get; }
    }
}
