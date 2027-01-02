using System;

namespace Tatica.Editor.ContentExplorer
{
    /// <summary>탐색기가 구분하는 파일의 역할.</summary>
    public enum ContentKind
    {
        Summoner,
        SummonerLoadout,
        Loadout,
        Unit,
        Skill,
        Synergy,
        StatusEffect,
        StatTable,
        RoleGroup,
        TraitRegistry,
        Battlefield,
        Setting,
        Prefab,
        Scene,
        Resource,
        Code,
        Test,
    }

    /// <summary>역할별 표시 이름과 묶음.</summary>
    public static class ContentKinds
    {
        public static string GetLabel(ContentKind kind)
        {
            return kind switch
            {
                ContentKind.Summoner => "소환술사",
                ContentKind.SummonerLoadout => "소환술사 출전구성",
                ContentKind.Loadout => "출전구성",
                ContentKind.Unit => "유닛",
                ContentKind.Skill => "스킬",
                ContentKind.Synergy => "시너지",
                ContentKind.StatusEffect => "상태효과",
                ContentKind.StatTable => "스탯표",
                ContentKind.RoleGroup => "역할군",
                ContentKind.TraitRegistry => "특성 목록",
                ContentKind.Battlefield => "전장",
                ContentKind.Setting => "설정",
                ContentKind.Prefab => "프리팹",
                ContentKind.Scene => "씬",
                ContentKind.Resource => "리소스",
                ContentKind.Code => "코드",
                ContentKind.Test => "시험",
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "표시 이름이 없는 역할이다."),
            };
        }

        /// <summary>기획 값을 담은 에셋인지. 검색 대상이며 참조 항목을 하나씩 읽는다.</summary>
        public static bool IsDefinition(ContentKind kind)
        {
            return kind <= ContentKind.Setting;
        }

        /// <summary>전장에 나가는 캐릭터 한 명을 대표하는지.</summary>
        public static bool IsCharacter(ContentKind kind)
        {
            return kind == ContentKind.SummonerLoadout || kind == ContentKind.Loadout;
        }
    }
}
