using System;
using Unity.Collections;
using Unity.Netcode;

/// <summary>
/// 显式注册项目网络变量的序列化、复制与比较方法，供 AOT 和热更新环境使用。
/// </summary>
public static class NetworkVaribaleSerializationBinder
{
    // 显式闭合泛型调用为 IL2CPP/AOT 保留需要的类型，并在使用网络变量前装好比较器。
    public static void Init()
    {
        BindUserNetworkVariableSerialization<PlayerState>();
        BindUserNetworkVariableSerialization<MonsterState>();
        BindFixedString32BytesSerialization();
        BindFloatSerialization();
    }

    #region 浮点与定长字符串绑定

    // NGO 内置序列化器和项目委托均登记；Write、Read、Duplicate 覆盖同步与快照复制。
    public static void BindFloatSerialization()
    {
        NetworkVariableSerializationTypes.InitializeSerializer_UnmanagedByMemcpy<float>();
        NetworkVariableSerializationTypes.InitializeEqualityChecker_UnmanagedIEquatable<float>();
        UserNetworkVariableSerialization<float>.WriteValue = (FastBufferWriter writer, in float value) =>
        {
            writer.WriteValueSafe(value);
        };
        UserNetworkVariableSerialization<float>.ReadValue = (FastBufferReader reader, out float value) =>
        {
            reader.ReadValueSafe(out value);
        };
        UserNetworkVariableSerialization<float>.DuplicateValue = (in float value, ref float duplicateValue) =>
        {
            duplicateValue = value;
        };
    }

    public static void BindFixedString32BytesSerialization()
    {
        NetworkVariableSerializationTypes.InitializeSerializer_FixedString<FixedString32Bytes>();
        NetworkVariableSerializationTypes.InitializeEqualityChecker_UnmanagedIEquatable<FixedString32Bytes>();
        UserNetworkVariableSerialization<FixedString32Bytes>.WriteValue = (FastBufferWriter writer, in FixedString32Bytes value) =>
        {
            writer.WriteValueSafe(value);
        };
        UserNetworkVariableSerialization<FixedString32Bytes>.ReadValue = (FastBufferReader reader, out FixedString32Bytes value) =>
        {
            reader.ReadValueSafe(out value);
        };
        UserNetworkVariableSerialization<FixedString32Bytes>.DuplicateValue = (in FixedString32Bytes value, ref FixedString32Bytes duplicateValue) =>
        {
            duplicateValue = value;
        };
    }

    #endregion

    #region 状态枚举绑定

    public static void BindUserNetworkVariableSerialization<T>()
        where T : unmanaged, Enum
    {
        NetworkVariableSerializationTypes.InitializeSerializer_UnmanagedByMemcpy<T>();
        NetworkVariableSerializationTypes.InitializeEqualityChecker_UnmanagedValueEquals<T>();
        UserNetworkVariableSerialization<T>.WriteValue = (FastBufferWriter writer, in T value) =>
        {
            writer.WriteValueSafe(value);
        };
        UserNetworkVariableSerialization<T>.ReadValue = (FastBufferReader reader, out T value) =>
        {
            reader.ReadValueSafe(out value);
        };
        UserNetworkVariableSerialization<T>.DuplicateValue = (in T value, ref T duplicateValue) =>
        {
            duplicateValue = value;
        };
    }

    #endregion

}
