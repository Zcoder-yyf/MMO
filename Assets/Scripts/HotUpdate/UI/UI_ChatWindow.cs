using System.Collections;
using System.Collections.Generic;
using JKFrame;
using Sirenix.OdinInspector;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// 聊天窗口：绑定输入提交，维护有限长度消息队列，并随窗口显示状态订阅聊天回包。
/// </summary>
public class UI_ChatWindow : UI_CustomWindowBase
{
    private const int itemCount = 15;
    [SerializeField]
    private ScrollRect scrollRect;
    [SerializeField]
    private Transform main;
    [SerializeField]
    private Transform itemRoot;
    private Image scrollRectImage;
    [FormerlySerializedAs("charInputField")]
    [SerializeField]
    private InputField chatInputField;
    private Queue<UI_ChatWindowItem> itemQueue = new Queue<UI_ChatWindowItem>(itemCount);
    private bool listenerRegistered;
    void Start()
    {
    // 复盘待写。
    }

    #region 输入绑定与消息队列

    public override void Init()
    {
        //获取背景组件
        scrollRectImage = scrollRect.GetComponent<Image>();
        //登记鼠标事件
        main.OnMouseEnter(OnEnter);
        main.OnMouseExit(OnExit);
        //设置初始表现
        OnExit(null);
        chatInputField.onSubmit.AddListener((content) =>
        {
            if (string.IsNullOrEmpty(content))
                return;
            NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_ChatMessage, new C_S_ChatMessage{message = content});
            chatInputField.text = "";
            chatInputField.Select();
            chatInputField.ActivateInputField();
        });
    }

    public void AddItem(string name, string content)
    {
        //记住当前是否接近底部
        bool onEnd = scrollRect.verticalNormalizedPosition <= 0.1f;
        //满了就回收最旧的一条
        if (itemQueue.Count >= itemCount)
        {
            DestroyItem(itemQueue.Dequeue());
        }

        //创建并显示新消息
        UI_ChatWindowItem item = CreateItem();
        itemQueue.Enqueue(item);
        item.Init(name, content);
        if (onEnd)
        {
            StartCoroutine(LockScrollToEnd());
        }
    }

    private IEnumerator LockScrollToEnd()
    {
        //先等两帧
        yield return CoroutineTool.WaitForFrames(2);
        //滚到最底部
        scrollRect.verticalNormalizedPosition = 0;
    }

    //获取聊天条目,资源系统会先检查对象池，能复用就取出来，没有才创建
    private UI_ChatWindowItem CreateItem()
    {
        return ResSystem.InstantiateGameObject<UI_ChatWindowItem>(nameof(UI_ChatWindowItem), itemRoot);
    }

    //进对象池
    private void DestroyItem(UI_ChatWindowItem item)
    {
        item.GameObjectPushPool();
    }

    #endregion

    #region 消息订阅与鼠标表现

    public override void OnShow()
    {
        base.OnShow();
        if (listenerRegistered) return;
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.S_C_ChatMessage, OnChatMessage);
        listenerRegistered = true;
    }

    public override void OnClose()
    {
        base.OnClose();
        UnregisterChatListener();
        StopAllCoroutines();
        while (itemQueue.Count > 0)
        {
            UI_ChatWindowItem item = itemQueue.Dequeue();
            if (item != null) DestroyItem(item);
        }
        PoolSystem.ClearGameObject(nameof(UI_ChatWindowItem));
    }

    protected override void OnDisable()
    {
        UnregisterChatListener();
        base.OnDisable();
    }

    protected override void OnDestroy()
    {
        UnregisterChatListener();
        base.OnDestroy();
    }

    private void UnregisterChatListener()
    {
        if (!listenerRegistered) return;
        NetMessageManager.Instance.UnRegisterMessageCallback(MessageType.S_C_ChatMessage, OnChatMessage);
        listenerRegistered = false;
    }

    private void OnChatMessage(ulong serverId, INetworkSerializable serializable)
    {
        //取出具体的聊天消息
        if (serverId != NetManager.ServerClientId || !(serializable is S_C_ChatMessage message)) return;
        //把名字和正文交给聊天列表
        AddItem(message.playerName, message.message);
    }

    private void OnEnter(PointerEventData obj)
    {
        chatInputField.gameObject.SetActive(true);
        scrollRect.vertical = true;
        scrollRectImage.color = new Color(0, 0, 0, 0.2f);
    }

    private void OnExit(PointerEventData obj)
    {
        chatInputField.gameObject.SetActive(false);
        scrollRect.vertical = false;
        scrollRectImage.color = new Color(0, 0, 0, 0);
    }

    #endregion

}
