using Tatica.Battle.Units.Application;
using Tatica.Battle.Units.Application.Contracts;
using UnityEngine;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>
    /// 유닛 프리팹에 붙어 같은 오브젝트의 유닛 연결부에 능력치와 행동 상태를 만들어 준다.
    /// 풀에서 꺼낼 때 생성기의 주입보다 먼저 행동 상태가 시작되므로 프리팹 안에 둔다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UnitFlowFactory : MonoBehaviour, IUnitFlowFactory
    {
        public IUnitStatSheet CreateStatSheet()
        {
            return new UnitStatSheet();
        }

        public IUnitActionFlow CreateActionFlow(IUnitActionHost host, bool canMove)
        {
            return new UnitActionFlow(host, canMove);
        }
    }
}
