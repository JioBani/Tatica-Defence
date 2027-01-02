namespace Tatica.Battle.Effects.Application.Contracts
{
    /// <summary>다른 유닛에게 건 시간제 능력치 수정. 건 쪽이 남은 시간과 수치를 바꾸거나 먼저 걷을 때 쓴다.</summary>
    public interface ITimedStatModifier
    {
        /// <summary>시간이 지났거나 대상이 전장을 떠났으면 false다. 한 번 끝나면 다시 켜지지 않는다.</summary>
        bool IsActive { get; }

        /// <summary>남은 시간을 다시 정한다. 끝난 수정에는 부르지 않는다.</summary>
        void Refresh(float duration);

        /// <summary>남은 시간은 그대로 두고 수치만 바꾼다. 끝난 수정에는 부르지 않는다.</summary>
        void ChangeValue(float value);

        /// <summary>즉시 걷는다. 이미 끝났으면 아무것도 하지 않는다.</summary>
        void Remove();
    }
}
