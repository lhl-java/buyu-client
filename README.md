# 灵海仙渔 · Unity 6 多人联机客户端 (`buyu-client`)

- **Unity 版本**：`6000.6.0f1`（与 `buyu-image` 美术验收工程完全一致）
- **目标平台**：PC / iOS / Android（原生 TCP 或 WebSocket）+ 微信/抖音小游戏（WebGL2 + 二进制 WebSocket）
- **美术资源引用**：通过 `Packages/manifest.json` 直接零拷贝引用同级 `../buyu-image` 子模块的两个本地 UPM 包：
  - `com.lhl.buyu.art` → `file:../../buyu-image/buyu-image/assets`
  - `com.lhl.buyu.ui-designs` → `file:../../buyu-image/buyu-image/designs/ui`

## 双连接网游架构

1. **大厅连接（`HallTransport` → `gate`）**：负责登录鉴权、心跳、好友、组队拉人同桌、仙盟、聊天、排行榜、邮件、支付，以及向 `buyu_match` 请求 4 海域进桌与 Ticket 签发。
2. **捕鱼战斗服直连（`FishingDirectLink` → `fishing`）**：拿到 Ticket 后直连独立 C++ 捕鱼战斗服，处理 4 人同屏实时鱼潮、开炮广播、碰撞捕获权威结算、全屏技能与断线重连。
3. **TCP + WebSocket 双栈统一分帧**：`MuduoWireFraming` 在 TCP 与 WebSocket 二进制帧中采用完全一致的 `[len][nameLen][typeName\0][body][adler32]` 协议封包，确保小游戏 WebGL2 与原生端零协议分叉。

## 同步服务端协议

在父仓根目录执行：

```powershell
.\scripts\sync-proto.ps1
```

将 `../buyu-server/proto/fishing/*.proto` 生成的 C# 代码输出到 `Assets/Scripts/Proto/Generated/Fishing/`。
