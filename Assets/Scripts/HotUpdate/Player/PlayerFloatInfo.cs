using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 远端玩家头顶信息：展示姓名和归一化血量，并始终面向本机相机。
/// </summary>
public class PlayerFloatInfo : MonoBehaviour
{
    [SerializeField]
    private TextMesh nameText;
    [SerializeField]
    private SpriteRenderer hpBarFillSpriteRenderer;
    public void UpdateName(string name)
    {
        nameText.text = name;
    }

    public void UpdateHp(float fillAmount)
    {
        hpBarFillSpriteRenderer.transform.localScale = new Vector3(fillAmount, 1, 1);
    }

    void Update()
    {
        if (Camera.main != null)
        {
            transform.LookAt(Camera.main.transform.position);
        }
    }
}
