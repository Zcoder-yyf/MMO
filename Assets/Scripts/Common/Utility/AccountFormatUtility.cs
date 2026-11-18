/// <summary>
/// 两端共用的账号格式检查，只校验空值和长度，不承担身份认证。
/// 要求用户名和密码都不为空 用户名5-12位 密码6-16位
/// </summary>
public class AccountFormatUtility
{
    public static bool CheckName(string name)
    {
        return !string.IsNullOrEmpty(name) && (name.Length >= 5 && name.Length <= 12);
    }

    public static bool CheckPassword(string password)
    {
        return !string.IsNullOrEmpty(password) && (password.Length >= 6 && password.Length <= 16);
    }
}
