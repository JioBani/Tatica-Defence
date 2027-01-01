using System;

namespace Tatica.Battle.Units.Application.Contracts
{
    /// <summary>외부에서 읽고 변경을 구독할 수만 있는 현재 체력.</summary>
    public interface IUnitHealth
    {
        float Value { get; }

        /// <summary>현재 체력이 달라졌을 때 바뀐 값으로 알린다. 능력치 변경을 모두 알린 뒤에 온다.</summary>
        event Action<float> OnChange;
    }
}
