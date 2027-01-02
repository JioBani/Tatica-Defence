namespace Tatica.Battle.Skills.Application.Contracts
{
    /// <summary>시전자 위에 글을 띄우는 창구.</summary>
    public interface ISkillMessageView
    {
        void ShowMessage(string text);
    }
}
