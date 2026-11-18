using JKFrame;

/// <summary>
/// 怪物出生事件的客户端接入入口；当前回调保留，具体表现由怪物客户端控制器承担。
/// </summary>
public class MonsterClientManager : SingletonMono<MonsterClientManager>
{
    private bool listenerRegistered;
    public void Init()
    {
        if (listenerRegistered) return;
        EventSystem.AddTypeEventListener<SpawnMonsterEvent>(OnSpawnMonsterEvent);
        listenerRegistered = true;
    }

    private void OnDestroy()
    {
        if (!listenerRegistered) return;
        EventSystem.RemoveTypeEventListener<SpawnMonsterEvent>(OnSpawnMonsterEvent);
        listenerRegistered = false;
    }

    private void OnSpawnMonsterEvent(SpawnMonsterEvent arg)
    {
    }
}
