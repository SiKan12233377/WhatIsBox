/// <summary>
/// 尽可能让特性是被动的，只有类似状态机之类的东西才会主动调用Tick
/// </summary>
interface IUpdate
{
    void Tick();
}

interface IFixedUpdatable
{
    void FixedTick();
}