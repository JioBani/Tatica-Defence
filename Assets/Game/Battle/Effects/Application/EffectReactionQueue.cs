using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Domain.Contracts;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Battle.Effects.Application
{
    /// <summary>
    /// 한 전장의 사건 반응을 순서대로 처리한다. 사건이 일어나면 그때 걸려 있던 효과를 우선순위와 키 순으로 모두 판정하고,
    /// 요청받은 행동은 먼저 들어온 것부터 실행한다. 행동이 일으킨 사건은 바로 판정하지만 그 행동은 대기열 뒤에 선다.
    /// </summary>
    public sealed class EffectReactionQueue : IEffectReactionQueue
    {
        private readonly Func<BattleAttempt> _readBattle;
        private readonly Queue<Request> _requests = new Queue<Request>();

        /// <summary>지금 실행 중인 요청. 실행하는 동안 일어난 사건의 원인이 된다.</summary>
        private Request _current;
        private bool _isRunning;

        /// <param name="readBattle">진행 중인 전투를 읽는다. 전투가 바뀌면 이전 전투에서 요청한 행동을 버린다.</param>
        public EffectReactionQueue(Func<BattleAttempt> readBattle)
        {
            _readBattle = readBattle ?? throw new ArgumentNullException(nameof(readBattle));
        }

        /// <summary>라운드가 진행 중인 전투를 따라가는 대기열을 만든다.</summary>
        // Tatica.Bootstrap은 BattleAttempt가 있는 어셈블리를 참조하지 않으므로 전투를 읽는 함수를 여기서 만든다.
        public static EffectReactionQueue CreateFor(IRoundFlow rounds)
        {
            if (rounds == null)
            {
                throw new ArgumentNullException(nameof(rounds));
            }

            return new EffectReactionQueue(() => rounds.CurrentBattle);
        }

        /// <inheritdoc/>
        public void Publish<TEvent>(IReadOnlyList<IEffectReaction<TEvent>> reactions, TEvent battleEvent)
        {
            bool isOutermost = !_isRunning;
            _isRunning = true;
            try
            {
                Judge(reactions, battleEvent);
                while (isOutermost && _requests.Count > 0)
                {
                    Execute(_requests.Dequeue());
                }
            }
            finally
            {
                if (isOutermost)
                {
                    _requests.Clear();
                    _isRunning = false;
                }
            }
        }

        private void Judge<TEvent>(IReadOnlyList<IEffectReaction<TEvent>> reactions, TEvent battleEvent)
        {
            BattleAttempt battle = _readBattle();
            foreach (IEffectReaction<TEvent> reaction in Sort(reactions))
            {
                EffectKey key = reaction.Key;
                if (!IsCausedBy(key))
                {
                    reaction.React(battleEvent, new Requests(
                        _requests, action => new Request(action, key, () => reactions.Contains(reaction), battle, _current)));
                }
            }
        }

        private void Execute(Request request)
        {
            bool canExecute = request.Battle.Equals(_readBattle())
                && (request.Action.IsIndependent || request.IsEffectPresent())
                && request.Action.HasValidTarget;
            if (canExecute)
            {
                _current = request;
                try
                {
                    request.Action.Execute();
                }
                finally
                {
                    _current = null;
                }
            }
        }

        /// <summary>
        /// 이 효과의 행동이 지금 사건의 원인 경로에 있는지 확인한다. 한 경로에서 같은 효과는 한 번만 반응하므로 서로를 부르는 효과도 끝난다.
        /// 같은 사건에 나란히 반응한 다른 행동은 경로에 들어가지 않는다.
        /// </summary>
        private bool IsCausedBy(EffectKey key)
        {
            bool isFound = false;
            for (Request cause = _current; cause != null && !isFound; cause = cause.Cause)
            {
                isFound = cause.Key.Equals(key);
            }
            return isFound;
        }

        private static IEffectReaction<TEvent>[] Sort<TEvent>(IReadOnlyList<IEffectReaction<TEvent>> reactions)
        {
            IEffectReaction<TEvent>[] sorted = reactions
                .OrderBy(reaction => reaction.Priority)
                .ThenBy(reaction => reaction.Key)
                .ToArray();

            IGrouping<EffectKey, IEffectReaction<TEvent>> duplicate = sorted
                .GroupBy(reaction => reaction.Key)
                .FirstOrDefault(group => group.Count() > 1);
            if (duplicate != null)
            {
                throw new InvalidOperationException($"같은 키의 효과 {duplicate.Key}가 함께 걸려 있어 처리 순서를 정할 수 없다.");
            }
            return sorted;
        }

        private sealed class Requests : IEffectRequests
        {
            private readonly Queue<Request> _queue;
            private readonly Func<IEffectAction, Request> _create;

            public Requests(Queue<Request> queue, Func<IEffectAction, Request> create)
            {
                _queue = queue;
                _create = create;
            }

            public void Add(IEffectAction action)
            {
                if (action == null)
                {
                    throw new ArgumentNullException(nameof(action));
                }
                _queue.Enqueue(_create(action));
            }
        }

        /// <summary>요청받은 행동과 그 출처. Cause를 따라가면 처음 사건까지의 원인 경로가 된다.</summary>
        private sealed class Request
        {
            public Request(IEffectAction action, EffectKey key, Func<bool> isEffectPresent, BattleAttempt battle, Request cause)
            {
                Action = action;
                Key = key;
                IsEffectPresent = isEffectPresent;
                Battle = battle;
                Cause = cause;
            }

            public IEffectAction Action { get; }

            public EffectKey Key { get; }

            public Func<bool> IsEffectPresent { get; }

            public BattleAttempt Battle { get; }

            public Request Cause { get; }
        }
    }
}
