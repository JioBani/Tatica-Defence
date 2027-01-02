using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Content.Units;

namespace Scenes.Battle.Feature.Rounds
{
    /// <summary>
    /// 정비 페이즈 다음 웨이브 프리뷰가 표시할 구성 계약(불변).
    /// 종류+성급별 표시 그룹 목록을 담고, 총 마릿수는 그 그룹 수량 합에서 도출한다 — 값 조립은 조립 계층, 표시는 뷰의 책임이다.
    /// 후속 Task-19 상세 창도 동일 구성을 소비하는 확장점이다.
    /// </summary>
    public class NextWaveComposition
    {
        /// <summary>종류+성급별 표시 그룹. 조립 시의 표시 순서를 보존한 불변 스냅샷이다.</summary>
        public IReadOnlyList<NextWaveAggressorGroup> Groups { get; }

        /// <summary>총 마릿수. 그룹 수량의 합에서 도출한다(썸네일 구성과 항상 단일 원천에서 함께 움직인다).</summary>
        public int TotalCount { get; }

        /// <summary>표시 그룹 목록으로 구성을 만든다. 목록은 방어적 복사해 불변으로 보관하고, 총 마릿수는 그룹 수량 합에서 도출한다.</summary>
        public NextWaveComposition(IReadOnlyList<NextWaveAggressorGroup> groups)
        {
            if (groups == null)
            {
                throw new ArgumentNullException(nameof(groups));
            }

            // 전달 목록을 그대로 참조하면 외부에서 변경될 수 있어(불변 계약 위반) 복사본을 읽기 전용으로 봉인해 보관한다.
            Groups = Array.AsReadOnly(groups.ToArray());
            // 총 마릿수를 별도 입력으로 받지 않고 그룹 수량 합에서 도출해 단일 진실 소스로 고정한다(구성과 총량 불일치 불가).
            TotalCount = Groups.Sum(group => group.Count);
        }
    }

    /// <summary>다음 웨이브 프리뷰의 "같은 종류·같은 성급" 표시 단위.</summary>
    public readonly struct NextWaveAggressorGroup
    {
        /// <summary>침략자 종류. 표시할 프리팹과 이미지는 뷰가 이 종류의 출전 구성에서 찾는다.</summary>
        public readonly UnitDefinition Aggressor;

        /// <summary>성급.</summary>
        public readonly int Star;

        /// <summary>이 그룹의 등장 수량.</summary>
        public readonly int Count;

        public NextWaveAggressorGroup(UnitDefinition aggressor, int star, int count)
        {
            // 침략자 종류가 없는 그룹은 프리뷰가 표시할 원천이 없어 성립할 수 없다(외부 생성 경로의 불가능 상태 차단).
            if (aggressor == null)
            {
                throw new ArgumentNullException(nameof(aggressor));
            }

            Aggressor = aggressor;
            Star = star;
            Count = count;
        }
    }
}
