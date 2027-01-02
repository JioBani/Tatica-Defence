namespace Tatica.Content.Units
{
    /// <summary>유닛 한 종류의 식별자와 기본 값. 아이콘과 애니메이션은 UnitAsset이 가진다.</summary>
    public sealed class UnitDefinition
    {
        public UnitDefinition(int id, string displayName, int cost)
        {
            Id = id;
            DisplayName = displayName;
            Cost = cost;
        }

        /// <summary>유닛 종류를 구분하는 키. 소환 목록, 합성과 시너지가 모두 이 값으로 같은 종류를 찾는다.</summary>
        public int Id { get; }

        public string DisplayName { get; }

        /// <summary>등장 확률을 나누는 코스트. 실제로 내는 마나는 UnitPrices가 정한다.</summary>
        public int Cost { get; }
    }
}
