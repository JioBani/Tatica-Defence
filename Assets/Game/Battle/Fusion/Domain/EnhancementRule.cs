using Tatica.Battle.Fusion.Domain.Contracts;

namespace Tatica.Battle.Fusion.Domain
{
    /// <summary>3성 이상의 소환수를 같은 종류의 2성이나 3성으로 강화하는 규칙.</summary>
    public sealed class EnhancementRule
    {
        private const int MinTargetStar = 3;

        /// <summary>강화량. 2성 재료는 1, 3성 재료는 2이고 강화할 수 없는 조합은 0이다.</summary>
        public int GetAmount(FusionCandidate material, FusionCandidate target)
        {
            bool isAllowed = !material.Unit.Equals(target.Unit)
                && material.UnitDefinitionId == target.UnitDefinitionId
                && target.Star >= MinTargetStar;
            return isAllowed ? GetMaterialAmount(material.Star) : 0;
        }

        private static int GetMaterialAmount(int star)
        {
            return star switch
            {
                2 => 1,
                3 => 2,
                _ => 0,
            };
        }
    }
}
