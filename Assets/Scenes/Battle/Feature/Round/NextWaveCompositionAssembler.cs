using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Content.Battlefields;

namespace Scenes.Battle.Feature.Rounds
{
    /// <summary>
    /// 다음 웨이브 RoundDefinition의 스폰 구성을 프리뷰 표시용 NextWaveComposition으로 조립하는 순수 계층.
    /// 종류+성급으로 그룹핑·수량 합산한다 — 총 마릿수 도출은 DTO, 소환·표시는 뷰의 책임이다.
    /// 뷰(NextWaveView)와 후속 Task-19 상세 창이 공유하는 재사용 조립 지점이다.
    /// 침략자가 빠진 항목은 정의를 만들 때 걸러지므로 여기서 다시 검사하지 않는다.
    /// </summary>
    public class NextWaveCompositionAssembler
    {
        /// <summary>다음 웨이브 라운드 구성을 종류+성급별 그룹으로 조립한다.</summary>
        public NextWaveComposition Assemble(RoundDefinition nextWaveRound)
        {
            if (nextWaveRound == null)
            {
                throw new ArgumentNullException(nameof(nextWaveRound), "다음 웨이브 라운드 구성이 null이다.");
            }

            // 같은 종류(유닛 ID)·같은 성급의 스폰 항목을 한 그룹으로 묶고, 각 그룹의 등장 수량을 합산한다.
            // 등장 레인·스폰 지연은 프리뷰 대상이 아니므로 구성에 담지 않는다(레인은 스폰 시 무작위 확정).
            // 빈 스폰 목록은 정상 분기 — 빈 그룹 목록으로 조립되어 총 마릿수 0이 된다.
            List<NextWaveAggressorGroup> groups = nextWaveRound.Spawns
                .GroupBy(spawn => (spawn.Invader.Id, spawn.Star))
                .Select(group => new NextWaveAggressorGroup(
                    group.First().Invader,
                    group.Key.Star,
                    group.Sum(spawn => spawn.Count)))
                .ToList();

            return new NextWaveComposition(groups);
        }
    }
}
