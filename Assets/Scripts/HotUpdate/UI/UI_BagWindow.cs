using System.Collections;
using System.Collections.Generic;
using JKFrame;
using UnityEngine;
using UnityEngine.UI;

public class UI_BagWindow : UI_CustomWindowBase
{
    [SerializeField] private Button BtnClose;
    [SerializeField] private Transform itemRoot;

    public override void Init()
    {
        BtnClose.onClick.AddListener(() => { UISystem.Close<UI_BagWindow>(); });
        
    }

    public void Show(BagData bagData)
    {
        
    }


}
