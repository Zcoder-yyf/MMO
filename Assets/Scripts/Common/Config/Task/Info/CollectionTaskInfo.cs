/// <summary>
/// 收集任务条件：表格参数依次为物品配置 ID、所需数量。
/// </summary>
public class CollectionTaskInfo : TaskInfoBase
{
    public string targetItemId;
    public int count;
    public override int GetCount() => count;
    public override void ConvertFromString(string valueString)
    {
        string[] args = valueString.Split(',');
        targetItemId = args[0];
        count = int.Parse(args[1]);
    }
}
