using Tatica.Battle.Units.Application.Contracts;
using Tatica.Content.Units;
using TMPro;
using UnityEngine;

namespace Scenes.Battle.Feature.Ui.StatInfoPanel
{
    public class StatCell : MonoBehaviour
    {
        [SerializeField] private TMP_Text statLabel;
        [SerializeField] private TMP_Text statValue;

        public void Bind(UnitStatKind kind, IUnitStat stat)
        {
            statLabel.text = kind.GetDisplayName();
            statValue.text = stat.Metadata.Unit.FormatStatValue(stat.CurrentValue);
        }
    }
}
