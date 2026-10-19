using UnityEngine;

public class UI_WeaponSlot : UI_SlotBase<WeaponData, WeaponConfig>
{
    [SerializeField] private GameObject usedImage;

    public override void Init(ItemDataBase data, ItemConfigBase config)
    {
        base.Init(data, config);
        SetUseState(false);
    }

    public void SetUseState(bool used)
    {
        usedImage.SetActive(used);
    }
}