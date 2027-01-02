using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Content.Battlefields.Infrastructure;
using Tatica.Content.Summoners.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Rounds.Infrastructure.Contracts
{
    /// <summary>
    /// 씬에 지정한 에셋으로 이번 전장의 BattleStart를 만들고, 규칙이 모르는 에셋 연결을 따로 제공한다.
    /// 씬과 함께 생기고 사라지므로 직접 실행과 재시작 모두 같은 설정에서 새로 시작한다.
    /// </summary>
    public class BattleEntry : MonoBehaviour
    {
        [SerializeField] private BattlefieldAsset battlefield;
        [Tooltip("배치 순서(위→아래)대로 넣은 출전 소환술사")]
        [SerializeField] private SummonerLoadoutAsset[] summoners = Array.Empty<SummonerLoadoutAsset>();

        private BattleStart _battleStart;

        /// <summary>이번 전장의 시작 정보. 다른 컴포넌트의 Awake에서도 읽을 수 있도록 처음 읽을 때 한 번 만든다.</summary>
        public BattleStart BattleStart => _battleStart ??= CreateBattleStart();

        /// <summary>편성한 소환술사의 출전 구성. 순서는 BattleStart.Summoners와 같다.</summary>
        public IReadOnlyList<SummonerLoadoutAsset> SummonerLoadouts => summoners;

        /// <summary>전장 정의에 나온 침략자의 UnitDefinition.Id로 출전 구성을 찾는 표를 만든다.</summary>
        public IReadOnlyDictionary<int, UnitLoadoutAsset> CreateInvaderLoadouts()
        {
            return battlefield.CreateInvaderLoadouts();
        }

        private BattleStart CreateBattleStart()
        {
            if (battlefield == null)
            {
                throw new InvalidOperationException($"[BattleEntry] '{name}'에 전장 에셋이 연결되지 않아 전투를 시작할 수 없다.");
            }

            int missing = Array.FindIndex(summoners, loadout => loadout == null || loadout.Summoner == null);
            if (missing >= 0)
            {
                throw new InvalidOperationException($"[BattleEntry] '{name}'의 {missing + 1}번째 소환술사가 비어 있거나 소환술사 정의가 없다.");
            }

            return new BattleStart(
                battlefield.CreateDefinition(),
                summoners.Select(loadout => loadout.Summoner.CreateDefinition()));
        }
    }
}
