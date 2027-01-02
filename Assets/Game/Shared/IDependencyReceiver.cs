namespace Tatica.Shared
{
    /// <summary>
    /// 생성자를 쓸 수 없는 컴포넌트가 필요한 계약 하나를 받는 창구. 계약이 여럿이면 계약마다 구현한다.
    /// 조립은 구체 타입이 아니라 이 인터페이스로 받을 곳을 찾으므로, 같은 계약을 쓰는 컴포넌트는 조립 코드를 고치지 않고 늘린다.
    /// 씬에 놓인 컴포넌트와 풀에서 꺼낸 객체만 연결된다. 화면이 직접 만든 자식은 만든 화면이 필요한 값을 넘긴다.
    /// </summary>
    /// <typeparam name="T">받을 계약. 제공하는 쪽이 적은 형식과 같아야 한다.</typeparam>
    public interface IDependencyReceiver<T> where T : class
    {
        /// <summary>Awake보다 먼저 한 번 부른다. 풀에서 다시 꺼낸 객체는 처음 받은 값을 그대로 쓴다.</summary>
        void SetDependency(T dependency);
    }
}
