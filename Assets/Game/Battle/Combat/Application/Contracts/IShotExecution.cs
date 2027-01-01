namespace Tatica.Battle.Combat.Application.Contracts
{
    /// <summary>발사한 공격 한 건의 결과 처리. 발사마다 새로 만들고, 둘 중 하나가 한 번만 호출된다.</summary>
    public interface IShotExecution
    {
        /// <param name="isAttackerPresent">발사한 유닛이 아직 전장에 있으면 true. 아니면 그 유닛을 읽거나 알리지 않는다.</param>
        void Hit(bool isAttackerPresent);

        /// <summary>적중하지 못하고 끝났다. 대상이나 전투가 사라졌거나 수명이 다했을 때 호출된다.</summary>
        void Cancel();
    }
}
