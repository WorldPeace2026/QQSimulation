# 💬 QQSimulation — 基于 C# WinForms 与 MySQL 的事件驱动 C/S 即时通讯系统

[![C#](https://img.shields.io/badge/Language-C%23-512BD4?style=flat-square&logo=dotnet)](https://github.com/WorldPeace2026/QQSimulation)
[![UI](https://img.shields.io/badge/UI-WinForms%20%2B%20SunnyUI-0078D7?style=flat-square)](https://github.com/WorldPeace2026/QQSimulation)
[![Database](https://img.shields.io/badge/Database-MySQL%20%2B%20Parameterized%20ADO.NET-4479A1?style=flat-square&logo=mysql&logoColor=white)](https://github.com/WorldPeace2026/QQSimulation)

本项目是一个采用 **C/S（Client/Server）分层架构** 实现的桌面即时通讯系统，包含 **WinForms 图形化客户端（`QQSimulation`）** 与 **多线程并发 TCP 服务端（`QQserver`）**，完整打通了数据库账号注册鉴权、联系人列表加载、自定义 5 字节定长包头防粘包通信及事件驱动的多会话聊天交互闭环。

---

## ✨ 核心架构与工程特性

1. **自定义 5 字节定长头防粘包协议（Application-Layer Framing）**
   - 针对 TCP 字节流传输中的粘包（Sticky Packet）与半包（Half Packet）问题，设计 **`1 Byte 消息类型 + 4 Bytes 负载长度（Little-Endian Int32）+ N Bytes UTF-8 载荷`** 二进制帧协议，在接收缓冲区内循环定界拆包并设置单帧上限校验。
2. **参数化 ADO.NET 数据访问层与密码安全摘要（`Utils/DbHelper.cs`）**
   - 封装统一的数据访问层，全部 SQL 语句均采用 **`MySqlParameter` 强类型参数化查询**，彻底阻断 SQL 注入风险。
   - 用户密码采用 **`SHA-256` 单向哈希摘要** 入库校验，支持通过环境变量 `QQSIM_MYSQL_CONN` 外部注入数据库连接串。
3. **委托与事件解耦的跨线程 UI 更新**
   - 底层 `SocketNetwork` 通过 `OnMessageReceived` 事件向订阅窗体异步广播消息；前端 `FrmChat` 通过 `InvokeRequired` / `Invoke` 安全封送至主 UI 线程，并在窗体销毁（`Disposed`）时自动解绑事件，防止多会话切换产生内存与事件泄漏。
4. **自适应机械限位输入框（Dynamic Input Resizing）**
   - 基于 `TextRenderer.MeasureText` 实时测算多行文本尺寸，实现“向下延伸 → 锚定底边向上延展 → 触达上限自动开启滚动条”的三段式输入框交互体验。

---

## 🔄 通信交互时序图

```mermaid
sequenceDiagram
    participant DB as MySQL (DbHelper)
    participant UI as FrmLogin / FrmMain / FrmChat
    participant Net as SocketNetwork (Client)
    participant Srv as SocketServer (QQserver)

    UI->>DB: 1. 参数化 SQL + SHA-256 校验账号凭证
    DB-->>UI: 2. 鉴权通过，加载联系人列表
    UI->>Net: 3. ConnectToServer() 建立 TCP 长连接并启动后台接收线程
    UI->>Net: 4. SendMessage() 封装 [1B Type + 4B Len + UTF-8 Payload]
    Net->>Srv: 5. TCP Socket 字节流传输
    Srv->>Srv: 6. 接收缓冲区按 5B 包头循环拆帧，路由转发
    Srv-->>Net: 7. 下发目标数据帧
    Net-->>UI: 8. 触发 OnMessageReceived 事件 -> Invoke 跨线程安全刷新聊天框
```

---

## 📐 应用层帧格式定义

| 字段 (Field) | 偏移 (Offset) | 长度 (Bytes) | 说明 (Description) |
| :--- | :--- | :--- | :--- |
| **MsgType** | `0` | `1` | `0x00`：UTF-8 文本消息；`0x01`：图像载荷（扩展预留）；`0x02`：表情指令（扩展预留） |
| **PayloadLen** | `1 ~ 4` | `4` | 后续 `Payload` 的字节长度（`Int32` 小端序） |
| **Payload** | `5 ~ 5+N` | `N` | 实际业务消息的二进制字节载荷 |

---

## 🚀 快速启动指南

### 1. 初始化 MySQL 数据库
执行仓库根目录下的 [`sql/init.sql`](sql/init.sql) 创建 `social` 数据库与 `user` 表：
```sql
SOURCE sql/init.sql;
```

### 2. 配置数据库连接
可通过系统环境变量配置（推荐，避免硬编码凭证）：
```powershell
$env:QQSIM_MYSQL_CONN = "server=localhost;database=social;uid=root;pwd=你的密码;charset=utf8mb4;"
$env:QQSIM_SERVER_HOST = "127.0.0.1"
$env:QQSIM_SERVER_PORT = "8888"
```

### 3. 编译与运行
1. 使用 **Visual Studio 2022** 打开解决方案 `QQSimulation.slnx`（还原 NuGet 依赖 `MySql.Data`、`SunnyUI`）。
2. 先启动服务端项目 **`QQserver`**（默认监听 `8888` 端口）。
3. 启动一个或多个客户端 **`QQSimulation`** 实例，注册账号即可进行收发联调。
