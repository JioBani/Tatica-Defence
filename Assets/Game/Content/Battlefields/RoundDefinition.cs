using System;
using System.Collections.Generic;
using System.Linq;

namespace Tatica.Content.Battlefields
{
    /// <summary>한 라운드에 등장하는 침략자 구성.</summary>
    public sealed class RoundDefinition
    {
        public RoundDefinition(IEnumerable<SpawnDefinition> spawns)
        {
            Spawns = Array.AsReadOnly(spawns?.ToArray() ?? throw new ArgumentNullException(nameof(spawns)));
        }

        public IReadOnlyList<SpawnDefinition> Spawns { get; }
    }
}
