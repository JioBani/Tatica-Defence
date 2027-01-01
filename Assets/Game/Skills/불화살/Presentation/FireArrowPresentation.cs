using System;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Skills.FireArrow.Domain;

namespace Tatica.Skills.FireArrow.Presentation
{
    /// <summary>불화살을 시전할 때 시전자 위에 스킬 이름을 띄운다.</summary>
    public sealed class FireArrowPresentation : ISkillPresentation
    {
        private readonly FireArrowDefinition _definition;
        private readonly ISkillMessageView _messageView;

        public FireArrowPresentation(FireArrowDefinition definition, ISkillMessageView messageView)
        {
            _definition = definition ?? throw new ArgumentNullException(nameof(definition));
            _messageView = messageView ?? throw new ArgumentNullException(nameof(messageView));
        }

        public void ShowCast()
        {
            _messageView.ShowMessage(_definition.DisplayName);
        }
    }
}
