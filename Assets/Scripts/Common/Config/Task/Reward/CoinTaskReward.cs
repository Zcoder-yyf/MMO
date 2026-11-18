/// <summary>
/// 金币奖励配置，将表格中的奖励数量解析为整数。
/// </summary>
public class CoinTaskReward : TaskRewardBase
{
    public int count;
    public override void ConvertFromString(string valueString)
    {
        count = int.Parse(valueString);
    }
}
