using UnityEngine;

[CreateAssetMenu(menuName = "Config/Item/" + nameof(ConsumableConfig))]
public class ConsumableConfig : ItemConfigBase
{
    public float HPRegeneration; //HP回复量
    
}