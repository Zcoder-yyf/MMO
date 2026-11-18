using System.Collections.Generic;
using JKFrame;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// NPC交互选项容器：添加带本地化键的选项，关闭时回收条目及其回调。
/// </summary>
public class UI_InterationMenuWindow : UI_CustomWindowBase
{
    [SerializeField]
    private Transform itemRoot;
    private List<UI_InterationMenuWindowItem> itemList = new List<UI_InterationMenuWindowItem>();
    public override void OnClose()
    {
        base.OnClose();
        for (int i = 0; i < itemList.Count; i++)
        {
            itemList[i].Destroy();
        }

        itemList.Clear();
    }

    public void AddOption(string optionKey, UnityAction onSelected)
    {
        UI_InterationMenuWindowItem item = CreateItem();
        item.Init(optionKey, onSelected);
        itemList.Add(item);
    }

    private UI_InterationMenuWindowItem CreateItem()
    {
        return ResSystem.InstantiateGameObject<UI_InterationMenuWindowItem>(nameof(UI_InterationMenuWindowItem), itemRoot);
    }
}
