namespace Tatica.Shared.Infrastructure
{
    public enum DragState
    {
        DragStart,
        Dragging,
        DragEnd,

        /// <summary>놓기 전에 객체가 사라져 드래그가 끊겼다.</summary>
        DragCancel,
    }
}
