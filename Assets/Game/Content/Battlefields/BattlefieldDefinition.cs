using System;
using System.Collections.Generic;
using System.Linq;

namespace Tatica.Content.Battlefields
{
    /// <summary>한 전장의 라운드 구성과 보상. 만든 뒤에는 바뀌지 않는다.</summary>
    public sealed class BattlefieldDefinition
    {
        /// <param name="reward">클리어 보상. 입력하지 않았으면 null이며, 보상을 확정할 때 오류로 알린다.</param>
        public BattlefieldDefinition(int id, string name, IEnumerable<RoundDefinition> rounds,
            ExtraRoundDefinition extraRounds, RewardDefinition reward)
        {
            Id = id;
            Name = name;
            Rounds = Array.AsReadOnly(rounds?.ToArray() ?? throw new ArgumentNullException(nameof(rounds)));
            ExtraRounds = extraRounds ?? throw new ArgumentNullException(nameof(extraRounds));
            Reward = reward;
        }

        public int Id { get; }

        public string Name { get; }

        /// <summary>정규 라운드. 목록 순서대로 진행한다.</summary>
        public IReadOnlyList<RoundDefinition> Rounds { get; }

        public ExtraRoundDefinition ExtraRounds { get; }

        public RewardDefinition Reward { get; }
    }
}
