/// <summary>
/// 任务奖励的多态基类，约定具体奖励如何从表格参数生成。
/// </summary>
public abstract class TaskRewardBase
{
    public abstract void ConvertFromString(string valueString);
}
