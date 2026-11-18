using System;
using Unity.Netcode;

// 协议约定：枚举隐式数值与 NetworkSerialize 调用顺序都属于报文格式，双端须同步更新。
/// <summary>
/// 自定义消息的字节编号；C_S 表示客户端发往服务端，S_C 表示反向通知。
/// </summary>
public enum MessageType : byte
{
    None,

    #region 注册登录

    C_S_Register,
    S_C_Register,
    C_S_Login,
    S_C_Login,
    C_S_EnterGame,
    S_C_Disconnet,
    C_S_Disconnet,

    #endregion

    #region 聊天

    C_S_ChatMessage,
    S_C_ChatMessage,

    #endregion

    #region 背包和物品

    C_S_GetBagData,
    S_C_GetBagData,
    C_S_BagUseItem,
    S_C_BagUpdateItem,
    C_S_BagSwapItem,
    S_C_ShortcutBarUpdateItem,
    C_S_ShortcutBarSetItem,
    C_S_ShortcutBarSwapItem,
    C_S_ShopBuyItem,
    S_C_UpdateCoinCount,
    C_S_BagSellItem,
    C_S_CraftItem,

    #endregion

    #region 任务

    C_S_GetTaskDatas,
    S_C_GetTaskDatas,
    C_S_CompleteTaskDialogTask,
    S_C_CompleteTask,
    S_C_AddTask,
    S_C_UpdateTask,

    #endregion

}

/// <summary>
/// 业务结果码，None 表示成功；客户端根据该值选择提示内容。
/// </summary>
public enum ErrorCode : byte
{
    None, //意味着成功
    AccountFormat, //账号格式
    NameDuplication, // 注册账号已存在
    NameOrPassword, //账号或密码错误
    AccountRepeatLogin, //重复登录
    CoinsInsufficient, //金币不足
    LackOfBagSpace, //缺少背包空间
    UsedWeaponCannotSell, //使用状态的武器不能出售
    ServerError, // 服务端无法完成本次请求；追加在末尾以保留既有错误码数值
}

#region 注册登录与连接协议

/// <summary>
/// 注册请求，携带账号数据。
/// </summary>
public struct C_S_Register : INetworkSerializable
{
    public AccountInfo accountInfo;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        //调用这份账号数据自己的序列化方法
        accountInfo.NetworkSerialize(serializer);
    }
}

/// <summary>
/// 注册结果，返回业务错误码。
/// </summary>
public struct S_C_Register : INetworkSerializable
{
    public ErrorCode errorCode;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref errorCode);
    }
}

/// <summary>
/// 登录请求，携带账号数据。
/// </summary>
public struct C_S_Login : INetworkSerializable
{
    public AccountInfo accountInfo;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        accountInfo.NetworkSerialize(serializer);
    }
}

/// <summary>
/// 登录结果，返回业务错误码。
/// </summary>
public struct S_C_Login : INetworkSerializable
{
    public ErrorCode errorCode;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref errorCode);
    }
}

/// <summary>
/// 进入游戏请求，保留占位字段以使用统一序列化消息接口。
/// </summary>
public struct C_S_EnterGame : INetworkSerializable
{
    public ErrorCode errorCode; //纯占位
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref errorCode);
    }
}

/// <summary>
/// 服务端通知客户端断开，并携带原因码。
/// </summary>
public struct S_C_Disconnet : INetworkSerializable
{
    public ErrorCode errorCode;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref errorCode);
    }
}

/// <summary>
/// 客户端请求断开，携带当前断开原因码。
/// </summary>
public struct C_S_Disconnet : INetworkSerializable
{
    public ErrorCode errorCode;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref errorCode);
    }
}

/// <summary>
/// 注册和登录共用的账号载荷，字段顺序为用户名、密码。
/// </summary>
public struct AccountInfo : INetworkSerializable
{
    public string playerName;
    public string password;

    #region 账号数据序列化

    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        //发送时把账号和密码写进缓冲区
        //接收时把账号和密码读出缓冲区
        serializer.SerializeValue(ref playerName);
        serializer.SerializeValue(ref password);
    }

    #endregion

}

#endregion

#region 聊天协议

/// <summary>
/// 客户端提交聊天内容；发送者身份由服务端根据连接确定。
/// </summary>
public struct C_S_ChatMessage : INetworkSerializable
{
    public string message;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref message);
    }
}

/// <summary>
/// 服务端广播的聊天内容与显示名称。
/// </summary>
public struct S_C_ChatMessage : INetworkSerializable
{
    public string message;
    public string playerName;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref message);
        serializer.SerializeValue(ref playerName);
    }
}

#endregion

#region 背包物品协议

/// <summary>
/// 请求背包快照，携带客户端已持有的数据版本。
/// </summary>
public struct C_S_GetBagData : INetworkSerializable
{
    public int dataVersion;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref dataVersion);
    }
}

/// <summary>
/// 背包快照回复；haveBagData 为 false 时没有后续背包载荷。
/// </summary>
public struct S_C_GetBagData : INetworkSerializable
{
    public bool haveBagData;
    public BagData bagData;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref haveBagData);
        if (!haveBagData)
            return;
        if (serializer.IsReader && bagData == null)
        {
            bagData = new BagData();
        }

        bagData.NetworkSerialize(serializer);
    }
}

/// <summary>
/// 请求使用指定背包格子的物品。
/// </summary>
public struct C_S_BagUseItem : INetworkSerializable
{
    public int bagIndex; //背包中的位置
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref bagIndex);
    }
}

/// <summary>
/// 单格背包更新，包含版本、类型、装备状态与可选物品数据。
/// </summary>
public struct S_C_BagUpdateItem : INetworkSerializable
{
    public int itemIndex;
    public int bagDataVersion;
    public ItemType itemType;
    public bool usedWeapon;
    public ItemDataBase newItemData;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref bagDataVersion);
        serializer.SerializeValue(ref itemIndex);
        serializer.SerializeValue(ref itemType);
        serializer.SerializeValue(ref usedWeapon);
        // 空格不附加物品数据；非空格先依据类型创建实例，再按该类型读取后续字段。
        if (itemType == ItemType.Empty)
        {
            newItemData = null;
            return;
        }

        if (serializer.IsReader)
        {
            switch (itemType)
            {
                case ItemType.Weapon:
                    newItemData = new WeaponData();
                    break;
                case ItemType.Consumable:
                    newItemData = new ConsumableData();
                    break;
                case ItemType.Material:
                    newItemData = new MaterialData();
                    break;
            }
        }

        if (newItemData == null)
        {
            throw new InvalidOperationException("非空物品缺少物品数据");
        }

        newItemData.NetworkSerialize(serializer);
    }
}

/// <summary>
/// 请求交换两个背包格子的内容。
/// </summary>
public struct C_S_BagSwapItem : INetworkSerializable
{
    public int bagIndexA;
    public int bagIndexB;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref bagIndexA);
        serializer.SerializeValue(ref bagIndexB);
    }
}

#endregion

#region 快捷栏协议

/// <summary>
/// 服务端通知快捷栏绑定变化，并携带对应背包版本。
/// </summary>
public struct S_C_ShortcutBarUpdateItem : INetworkSerializable
{
    public int shortcutBarIndex;
    public int bagIndex;
    public int bagDataVersion;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref shortcutBarIndex);
        serializer.SerializeValue(ref bagIndex);
        serializer.SerializeValue(ref bagDataVersion);
    }
}

/// <summary>
/// 请求将指定背包格子绑定到快捷栏。
/// </summary>
public struct C_S_ShortcutBarSetItem : INetworkSerializable
{
    public int shortcutBarIndex;
    public int bagIndex;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref shortcutBarIndex);
        serializer.SerializeValue(ref bagIndex);
    }
}

/// <summary>
/// 请求交换两个快捷栏位置的绑定。
/// </summary>
public struct C_S_ShortcutBarSwapItem : INetworkSerializable
{
    public int shortcutBarIndexA;
    public int shortcutBarIndexB;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref shortcutBarIndexA);
        serializer.SerializeValue(ref shortcutBarIndexB);
    }
}

#endregion

#region 交易与合成协议

/// <summary>
/// 购买请求，使用物品配置 ID 和期望放入的背包位置。
/// </summary>
public struct C_S_ShopBuyItem : INetworkSerializable
{
    public string itemId;
    public int bagIndex;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref itemId);
        serializer.SerializeValue(ref bagIndex);
    }
}

/// <summary>
/// 金币总量同步，携带产生该结果的背包版本。
/// </summary>
public struct S_C_UpdateCoinCount : INetworkSerializable
{
    public int bagDataVersion;
    public int coinCount;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref bagDataVersion);
        serializer.SerializeValue(ref coinCount);
    }
}

/// <summary>
/// 出售请求，指定背包中的物品位置。
/// </summary>
public struct C_S_BagSellItem : INetworkSerializable
{
    public int bagIndex;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref bagIndex);
    }
}

/// <summary>
/// 合成请求，通过配置名称指定目标物品。
/// </summary>
public struct C_S_CraftItem : INetworkSerializable
{
    public string targetItemName;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref targetItemName);
    }
}

#endregion

#region 任务协议

/// <summary>
/// 请求任务快照，携带客户端已持有的数据版本。
/// </summary>
public struct C_S_GetTaskDatas : INetworkSerializable
{
    public int dataVersion;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref dataVersion);
    }
}

/// <summary>
/// 任务快照回复；haveData 为 false 时不附带任务列表。
/// </summary>
public struct S_C_GetTaskDatas : INetworkSerializable
{
    public bool haveData;
    public TaskDatas taskDatas;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref haveData);
        if (!haveData)
            return;
        if (serializer.IsReader)
        {
            if (taskDatas == null)
                taskDatas = new TaskDatas();
            taskDatas.NetworkSerialize(serializer);
        }
        else
        {
            taskDatas.NetworkSerialize(serializer);
        }
    }
}

/// <summary>
/// 提交对话任务，携带任务索引、版本、配置 ID 和实际交互的 NPC 标识。
/// </summary>
public struct C_S_CompleteTaskDialogTask : INetworkSerializable
{
    // 版本与配置 ID 共同校验索引是否仍指向同一任务；npcId 供服务端验证交互对象。
    public int taskIndex;
    public int dataVersion;
    public string taskConfigId;
    public string npcId;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref taskIndex);
        serializer.SerializeValue(ref dataVersion);
        serializer.SerializeValue(ref taskConfigId);
        serializer.SerializeValue(ref npcId);
    }
}

/// <summary>
/// 任务完成结果，标识已移除任务及其金币奖励，供客户端更新任务和提示。
/// </summary>
public struct S_C_CompleteTask : INetworkSerializable
{
    public int taskIndex;
    public int dataVersion;
    public string taskConfigId;
    public int coinReward;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref taskIndex);
        serializer.SerializeValue(ref dataVersion);
        serializer.SerializeValue(ref taskConfigId);
        serializer.SerializeValue(ref coinReward);
    }
}

/// <summary>
/// 向任务列表追加一条任务，并同步新的列表版本。
/// </summary>
public struct S_C_AddTask : INetworkSerializable
{
    public int dataVersion;
    public TaskData taskData;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref dataVersion);
        if (serializer.IsReader)
        {
            taskData = new TaskData();
        }

        serializer.SerializeValue(ref taskData);
    }
}

/// <summary>
/// 更新指定索引的任务进度，并同步新的列表版本。
/// </summary>
public struct S_C_UpdateTask : INetworkSerializable
{
    public int dataVersion;
    public TaskData taskData;
    public int taskIndex;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        // 报文顺序是版本、索引、任务数据，不能按字段声明顺序推断。
        serializer.SerializeValue(ref dataVersion);
        serializer.SerializeValue(ref taskIndex);
        if (serializer.IsReader)
        {
            taskData = new TaskData();
        }

        serializer.SerializeValue(ref taskData);
    }
}

#endregion
