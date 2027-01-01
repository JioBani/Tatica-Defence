using System;

namespace Tatica.Battle.Rounds.Domain.Contracts
{
    /// <summary>
    /// 전투 한 번을 구분하는 값. 회차가 같아도 재도전하면 다른 전투다. 전투 중이 아니면 None이다.
    /// </summary>
    public readonly struct BattleAttempt : IEquatable<BattleAttempt>
    {
        private readonly int _roundNumber;
        private readonly int _attemptNumber;

        public BattleAttempt(int roundNumber, int attemptNumber)
        {
            if (roundNumber <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(roundNumber), roundNumber, "회차는 1부터 센다.");
            }
            if (attemptNumber <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(attemptNumber), attemptNumber, "시도는 1부터 센다.");
            }
            _roundNumber = roundNumber;
            _attemptNumber = attemptNumber;
        }

        public static BattleAttempt None => default;

        public bool IsActive => _roundNumber > 0;

        public bool Equals(BattleAttempt other)
        {
            return _roundNumber == other._roundNumber && _attemptNumber == other._attemptNumber;
        }

        public override bool Equals(object other)
        {
            return other is BattleAttempt attempt && Equals(attempt);
        }

        public override int GetHashCode()
        {
            return (_roundNumber * 397) ^ _attemptNumber;
        }

        public override string ToString()
        {
            return IsActive ? $"{_roundNumber}회차 {_attemptNumber}번째 시도" : "전투 없음";
        }
    }
}
