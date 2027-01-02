using System.Collections.Generic;
using JetBrains.Annotations;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Waves.Presentation
{
    /// <summary>침략자 진영의 칸을 모아 둔다.</summary>
    public class InvaderGrid : MonoBehaviour
    {
        [SerializeField] private GameObject cellParent;
        private List<InvaderCell> _cells;

        protected void Awake()
        {
            _cells = new List<InvaderCell>();

            foreach (var child in cellParent.transform.ChildrenForward())
            {
                _cells.Add(child.GetComponent<InvaderCell>());
            }
        }

        [CanBeNull]
        public InvaderCell FindEmptyCell()
        {
            return _cells.Find(cell => cell.Occupant == null);
        }
    }
}
