# 本机双端测试

本次 Addressables 已选择 `LocalTest` 配置：热更新资源地址为 `http://127.0.0.1:8000/Assets`。原来的云端 `Default` 配置保留，可在 Addressables 的 Profile 中切换。

1. 在 Unity 中等待导入和编译完成，然后重新构建 **Project → Build → NewClient** 和 **Project → Build → Server**。旧包里的资源地址不会随项目设置改变。
2. 双击本目录的 **Start-LocalResources.cmd**，保留窗口。它只提供项目 `ServerData/StandaloneWindows64` 下的构建资源，不需要 IIS，不改防火墙。
3. 确认本机 MongoDB 已运行，再启动 `Builds/Server/Server.exe`。
4. 启动 `Builds/Client/Client.exe`。游戏连接地址已经是 `127.0.0.1:7778`。

浏览器访问 `http://127.0.0.1:8000/Assets/catalog_0.1.hash` 应能得到一段32位哈希值。若提示端口占用，先关闭之前启动的本地资源服务窗口，再启动一次；不要同时开多个。

此配置只供同一台电脑测试。准备发布到云服务器时，需要切回云端 Profile，重新生成客户端与资源，并部署对应文件。
