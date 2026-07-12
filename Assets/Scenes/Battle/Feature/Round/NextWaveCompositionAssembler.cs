using System;
using System.Collections.Generic;
using System.Linq;
using Common.Data.Battlefields;

namespace Scenes.Battle.Feature.Rounds
{
    /// <summary>
    /// 다음 웨이브 RoundData의 스폰 구성을 프리뷰 표시용 NextWaveComposition으로 조립하는 순수 계층.
    /// 종류+성급으로 그룹핑·수량 합산한다 — 총 마릿수 도출은 DTO, 소환·표시는 뷰의 책임이다.
    /// 뷰(RoundInfoViewer)와 후속 Task-19 상세 창이 공유하는 재사용 조립 지점이므로 입력 계약을 여기서 확정한다.
    /// </summary>
    public class NextWaveCompositionAssembler
    {
        /// <summary>다음 웨이브 라운드 구성을 종류+성급별 그룹으로 조립한다.</summary>
        public NextWaveComposition Assemble(RoundData nextWaveRound)
        {
            // 입력 계약(Task-19도 직접 소비): 유효한 라운드 구성과 스폰 목록이 있어야 조립할 수 있다.
            if (nextWaveRound == null)
            {
                throw new ArgumentNullException(nameof(nextWaveRound), "다음 웨이브 라운드 구성이 null이다.");
            }
            if (nextWaveRound.spawnEntries == null)
            {
                throw new ArgumentException("다음 웨이브 라운드의 스폰 목록(spawnEntries)이 null이다.", nameof(nextWaveRound));
            }

            // 침략자 종류 결손은 그룹 키 계산 시 불명확한 NullReference로만 드러나므로, 항목 위치를 담아 먼저 드러낸다.
            for (int i = 0; i < nextWaveRound.spawnEntries.Count; i++)
            {
                SpawnEntry entry = nextWaveRound.spawnEntries[i];
                if (entry == null || entry.aggressor == null || entry.aggressor.Unit == null)
                {
                    throw new ArgumentException(
                        $"다음 웨이브 스폰 항목 [{i}]의 침략자 종류(aggressor/Unit)가 결손이다.", nameof(nextWaveRound));
                }
            }

            // 같은 종류(로드아웃 ID)·같은 성급의 스폰 항목을 한 그룹으로 묶고, 각 그룹의 등장 수량을 합산한다.
            // 등장 레인·스폰 지연은 프리뷰 대상이 아니므로 구성에 담지 않는다(레인은 스폰 시 무작위 확정).
            // 빈 스폰 목록은 정상 분기 — 빈 그룹 목록으로 조립되어 총 마릿수 0이 된다.
            //
            // ⚠️ 원시 수량 합산 — 스폰 상한 미반영: 그룹 수량은 entry.count 원값을 그대로 합산한다.
            //   실제 전투 스폰은 엔트리당 상한(RoundAggressorManager.MaxSpawnCountPerEntry)으로 제한되므로,
            //   어떤 엔트리 수량이 그 상한을 초과할 수 있게 되면 프리뷰 총량/그룹 수량이 실제 스폰보다 과다해진다.
            //   그 시점에 반드시 실효(상한 반영) 스폰 수와 정합해야 한다 — 상한 로직을 여기(표시 레이어)에 복제하지 말고
            //   스포너와 프리뷰가 공유하는 '실효 스폰 수' 단일 출처를 소비할 것(현재 데이터는 엔트리 최대 3 < 상한이라 무증상).
            List<NextWaveAggressorGroup> groups = nextWaveRound.spawnEntries
                .GroupBy(entry => (entry.aggressor.Unit.ID, entry.star))
                .Select(group => new NextWaveAggressorGroup(
                    group.First().aggressor,
                    group.Key.star,
                    group.Sum(entry => entry.count)))
                .ToList();

            return new NextWaveComposition(groups);
        }
    }
}
