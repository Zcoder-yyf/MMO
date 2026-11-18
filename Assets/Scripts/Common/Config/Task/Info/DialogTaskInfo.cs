/// <summary>
/// 对话任务条件：表格参数依次为 NPC 标识、对话配置 ID。
/// </summary>
public class DialogTaskInfo : TaskInfoBase
{
    public string npcID;
    public string dialogConfigId;
    public override void ConvertFromString(string valueString)
    {
        string[] args = valueString.Split(',');
        npcID = args[0];
        dialogConfigId = args[1];
    }
}
