/// <summary>
/// 击败任务条件：表格参数依次为目标怪物关键字、所需数量。
/// </summary>
public class StruckDownTaskInfo : TaskInfoBase
{
    public string targetMonsterKeyword;
    public int count;
    public override void ConvertFromString(string valueString)
    {
        string[] args = valueString.Split(',');
        targetMonsterKeyword = args[0];
        count = int.Parse(args[1]);
    }

    public override int GetCount()
    {
        return count;
    }
}
