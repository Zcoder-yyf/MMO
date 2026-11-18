/// <summary>
/// 任务条件的多态基类，统一表格参数解析与数量目标查询。
/// </summary>
public abstract class TaskInfoBase
{
    public abstract void ConvertFromString(string valueString);
    // -1 表示没有数量型目标（例如对话），界面和判定逻辑据此区分进度类型。
    public virtual int GetCount()
    {
        return -1;
    }
}
