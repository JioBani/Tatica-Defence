using System;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Units.Application.Contracts;
using Tatica.Battle.Units.Domain;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Units.Application
{
    /// <summary>
    /// 유닛 하나의 행동 상태를 바꾸고 이전 상태 Exit → 상태 확정 → 새 상태 Enter 순서로 알린다.
    /// 통지 중에 들어온 변경은 미루지 않고 즉시 처리한다. 소환술사의 다운 통지가 라운드 패배로 이어지면
    /// 남은 수신자는 Freeze를 먼저 받고 Downed를 나중에 받으며, 다운 외형이 이 순서로 유지된다.
    /// </summary>
    public sealed class UnitActionFlow : IUnitActionFlow
    {
        private readonly UnitActionProgress _progress;
        private readonly IUnitActionHost _host;

        public UnitActionFlow(IUnitActionHost host, bool canMove)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _progress = new UnitActionProgress(canMove);
        }

        public UnitActionState CurrentState => _progress.State;

        /// <inheritdoc/>
        public void Start()
        {
            _progress.MoveTo(_progress.StateWithoutTarget);
            _host.NotifyStateEntered(_progress.State);
        }

        /// <inheritdoc/>
        public void Tick()
        {
            _host.NotifyStateRunning(_progress.State);

            UnitActionState next = _progress.ResolveNext(_host.Health, _host.HasTarget);
            if (next != _progress.State)
            {
                MoveTo(next);
            }
        }

        /// <inheritdoc/>
        public void HandlePhaseEntered(RoundPhase phase)
        {
            UnitActionState? next = _progress.ResolvePhase(phase);
            if (next.HasValue)
            {
                MoveTo(next.Value);
            }
        }

        /// <inheritdoc/>
        public void FreezeForPreview()
        {
            MoveTo(UnitActionState.Freeze);
        }

        private void MoveTo(UnitActionState next)
        {
            _host.NotifyStateExited(_progress.State);
            _progress.MoveTo(next);
            _host.NotifyStateEntered(_progress.State);
        }
    }
}
