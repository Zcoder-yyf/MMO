/// <summary>
/// 当前端控制器的生命周期契约，区分首次创建、每次出池和网络生成回收。
/// </summary>
public interface INetworkController
{
    public void OnNetworkSpawn();
    public void OnNetworkDespawn();
    // 同一个池对象只创建一次控制器；每次复用仍会再调用 Init。
    public void FirstInit();
    public void Init();
}
