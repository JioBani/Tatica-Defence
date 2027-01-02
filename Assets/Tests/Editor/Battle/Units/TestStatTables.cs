using System.Linq;
using Tatica.Content.Units;

namespace Tatica.Tests.Editor.Battle.Units
{
    /// <summary>시험에 필요한 능력치만 1성 수치로 넣은 표를 만든다.</summary>
    public static class TestStatTables
    {
        public static UnitStatTable Create(params (UnitStatKind Kind, float Value)[] stats)
        {
            return new UnitStatTable(stats.ToDictionary(stat => stat.Kind, stat => new StarValues(new[] { stat.Value }, 0f)));
        }
    }
}
