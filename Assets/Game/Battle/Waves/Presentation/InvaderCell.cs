using Tatica.Battle.Units.Infrastructure.Contracts;
using UnityEngine;

namespace Tatica.Battle.Waves.Presentation
{
    /// <summary>침략자 진영의 칸 하나.</summary>
    public class InvaderCell : MonoBehaviour
    {
        public Unit Occupant { get; private set; }

        public void SetUnit(Unit unit)
        {
            Occupant = unit;
        }
    }
}
