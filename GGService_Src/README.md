# 战神引擎 · GameGate（GGService）源码重建工程

由 `GGService.exe` **v2.0.0.65** 反编译重建的 **可直接编译、可持续维护** 的 C# 工程。

| 项目 | 值 |
| --- | --- |
| 原始文件 | `GGService.exe` |
| SHA-256 | `afecb8b6604c774211988fcc73d8533580f7990515c198df7628429b4a7f5009` |
| 文件大小 | 564,224 字节 |
| 程序集 | `GGService, Version=2.0.0.65`（无强名称，无 TargetFrameworkAttribute） |
| 运行时 | .NET Framework 4.0 时代产物（CLR 元数据 v4.0.30319，IL-only，32-bit-required） |
| 子类型 | WinExe / WinForms / x86 |
| 内嵌资源 | `bg.png`(325,963) `logo.png`(22,316) `icon.png`(766) |
| 原生依赖 | `gg.dll`（11 个 `VG_*` 导出，Cdecl） |

> 说明：这是一台 **Mir2 2.0（"战神引擎"）网关**。`GGService.exe` 负责监听客户端、桥接 `DBServer`/`M2Server`，并在网关层做
> 加速/外挂检测、封禁、抓包取证、分类日志、授权校验。

---

## 一、这份工程是怎么来的（可复现）

1. **识别**：PE 头只有 `.text`/`.rsrc`/`.reloc` 三段，导入表仅 `mscoree.dll`，数据目录 14 为 CLR 头 →
   实为 **.NET 程序集**（不是加壳的原生程序，`gg.dll` 才是原生库）。
2. **反编译**：用 ILSpy 9.1（`ilspycmd 9.1.0.7988`）整程序集反编译为工程：
   ```powershell
   dotnet ilspycmd.dll -p --nested-directories -o GGService_Src GGService.exe
   ```
3. **工程化**：修正目标框架与引用，补 `GGService.sln`、`build.ps1`、资源内嵌规则，然后**实际编译通过**并回编译校验（见第五节）。

反编译产物是 **IL 还原出来的 C#**，不是厂商原始仓库：类名/方法名/字段名全部保留（未混淆），
局部变量名 `num`/`text`/`flag` 这类是 IL 没有局部变量名导致的，属正常现象。

---

## 二、目录结构

```
GGService_Src/
├─ GGService.sln               # 直接用 VS 2019/2022 打开这个
├─ GGService.csproj            # net40 / x86 / WinExe / WinForms
├─ build.ps1                   # 无 VS 也能编译的脚本（三种编译器自动降级）
├─ bg.png  logo.png  icon.png  # 内嵌资源，LogicalName 与代码里的名字一致
├─ Properties/AssemblyInfo.cs
└─ GameGate/
   ├─ Program.cs          (44)   入口：异常兜底写 error.log → 授权校验 → MainForm
   ├─ MainForm.cs        (646)   主窗体：无边框自绘 UI、侧栏按钮、状态栏、到期时间、日志框
   ├─ Gate.cs           (5876)   ★核心网关：监听/会话/转发/检测/封禁/抓包/日志/后端连接
   ├─ GateConfig.cs      (573)   MirGate.ini 全量配置读写 + 出厂默认 + 实测基准
   ├─ Session.cs         (131)   单连接会话状态（含全部检测中间量）
   ├─ Proto.cs            (49)   协议常量（内部帧 ident、客户端命令号）
   ├─ Bin.cs              (81)   小端字节读写工具
   ├─ NativeApi.cs       (150)   gg.dll 的 11 个 P/Invoke；解锁版在这里换成托管实现
   ├─ UnlockMath.cs       (95)   解锁版专用：检速线复算 + 本机 token（仅 UNLOCKED 时编译）
   ├─ TigerCodec.cs       (34)   虎加密（VG_TigerEncode/Decode/FindLHSuffix 包装）
   ├─ Licenser.cs         (23)   授权校验 VG_Verify 封装
   ├─ AuthGate.cs        (457)   联网二次授权：请求码 / 等待 / 到期定时器
   ├─ AuthWaitForm.cs    (157)   授权等待窗体
   ├─ IniFile.cs         (121)   自带 ini 解析（UTF-8 失败回落 GBK）
   ├─ Util.cs            (106)   GBK、AppDir、数值解析、内嵌图片加载
   ├─ LogCat.cs           (61)   日志分类：10 大类关键词表
   ├─ LogFiles.cs         (33)   audit/warn 日志 10MB×3 轮转
   ├─ AuditLog.cs         (24)   audit.log（管理动作留痕）
   ├─ AlertLog.cs         (24)   warn.log（严重告警）
   ├─ MovePoint.cs        (13)   移动轨迹点 (X,Y,时间戳)
   ├─ NetworkForm.cs     (120)   网络设置：端口/DB/M2/公开 IP
   ├─ SpeedForm.cs       (196)   速度设置：攻速/走速/施法/倍率/封顶
   ├─ ProtectionForm.cs   (78)   防护开关：测速/聊天/序列/进度限制
   ├─ DetectForm.cs      (201)   检测参数：各动作间隔/爆发线/封禁阈值
   ├─ HardeningForm.cs   (302)   加固：手动封禁/白名单/异常报告/未知帧
   ├─ LogSettingsForm.cs (187)   日志分类显示与落盘开关
   ├─ PlayerListForm.cs  (623)   在线玩家：列表/踢人/封禁/截取封包/诊断
   ├─ CalibrateForm.cs   (505)   实测校准：抓全服节奏算基准线
   ├─ IPBanForm.cs       (126)   IP/角色封禁名单管理
   └─ CfgForm.cs         (124)   通用配置框基类/助手
```

`Gate.cs` 一个文件近 5900 行，是原程序本来的写法（所有网关逻辑都在一个类里），**为保持可对照性没有拆类**；
要拆分见第八节。

---

## 三、编译

### 方式 A：Visual Studio（推荐）

打开 `GGService.sln` → 选 `Release` / `Any CPU` → 生成。
工程已设 `PlatformTarget=x86`、`Prefer32Bit`，产物仍是 32 位。

### 方式 B：一行脚本（有没有 VS 都行）

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

脚本按优先级自动选择：`dotnet build` → VS 的 `MSBuild.exe` → 直接调 Roslyn `csc.exe`。
产物：`bin\Release\net40\GGService.exe`（普通版）。

要**解锁版**（不需要 `gg.dll`、不需要授权）：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Unlocked
```

产物：`bin\Release\net40-unlocked\GGService.exe`。原理和实测见第五节。

**离线可编译**：`.tools\roslyn\` 里已经内置了 Roslyn 4.11 编译器（裁剪后 39 MB，只留 csc 必需的那 14 个文件），
所以断网、没装 VS、没装 SDK 也能直接编译：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -NoDownload
powershell -ExecutionPolicy Bypass -File build.ps1 -Unlocked -NoDownload
```

### 关于目标框架

工程按原始程序设为 **net40**，并用 `Microsoft.NETFramework.ReferenceAssemblies` 包兜底，
所以即使机器上没装 .NET Framework 4.0 targeting pack，VS / `dotnet build` 也能直接编译。
**代码没有使用 4.5+ 才有的 API**（已用 4.0–4.8 引用程序集实测编译通过）。

### 关于语言版本

保持 `latest`。这是实测出来的结论：原始 `GGService.exe` 里带着
`Microsoft.CodeAnalysis.EmbeddedAttribute` 和 `System.Runtime.CompilerServices.RefSafetyRulesAttribute`
这两个编译器生成类型，说明原厂就是用 **C# 11+ 的 Roslyn** 编的。
用 `latest` 编译，类型清单与原始二进制 **64/64 完全对齐**；降到 10.0 反而会少掉那 2 个，反而不忠实。

---

## 四、运行

有两种产物，**默认用解锁版**（`dist\` 里就是它）：

### 解锁版（`dist\`，不需要 gg.dll、不需要授权）

```
dist\
├─ GGService.exe   ← 解锁版，546,816 字节
│                    SHA-256 B48751A86250E1C6C4E88CEB75FE5495227F99FEBB0F4F1517502F8B697CDB51
├─ MirGate.ini     ← 配置
└─ _启动截图.png    ← 实机截图：自动启动、监听 7100、状态"运行中"
```

双击就起，直接进主界面 `战神引擎-GameGate Ver2.0.0.65`，日志打出
`正在启动... / 监听端口 7100`，状态栏 `端口: 7100　连接数: 0　状态: 运行中`，`到期时间：2099年12月30日`。
**目录里不需要 `gg.dll`。**

编译：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Unlocked
```

### 普通版（与原始二进制行为一致，需要 gg.dll + 授权）

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

产物 `bin\Release\net40\GGService.exe`（545,792 字节）。它调真正的 `gg.dll`，
所以授权校验结果和原厂 exe 一样 —— 见下面第五节，**它跑不起来，原因是 gg.dll 的宿主指纹**。

日志、`banlist.txt`、`packet_capture\`、`日志\` 都会生成在 exe 同目录。

---

## 五、为什么重建的 exe 打不开，而原来的能

这一节是实测记录，每一步都有可复现的实验。

### 现象

同样三个文件（exe + `gg.dll` + `MirGate.ini`）丢进一个空目录：

| 载体 | 结果 |
| --- | --- |
| 原始 `GGService.exe`（564,224 字节） | 直接进主界面 `战神引擎-GameGate` |
| 重建 `GGService.exe`（普通版） | 弹 `战神引擎 - 二级授权` 窗口，卡在授权 |

### 定位过程

1. **不是缺文件**。整个 `C:\` 和 `D:\` 都没有 `user.ini`，原始 exe 在空目录里照样通过。
2. **不是文件内容校验**。在原始 exe 上做语义中性的改动，以下全部**仍然通过**：
   - 尾部追加 1 字节 / 4096 字节（overlay）
   - 改 PE 头填充字节（0x1F5、0x1F6）
   - 改 `TimeDateStamp`（构建日期）
   - 改托管资源区（350 KB 的 bg.png/logo.png/icon.png 数据）两个位置
   - 改 `.text` 尾部零填充
   - **改 MVID 一个字节 / 全 16 字节**
3. **不是版本资源**。`.rsrc` 里的 `VS_VERSION_INFO` 逐字段对比，两边文字完全一样。
4. **不是 user.ini**。给重建版放一个字段齐全的 `user.ini`：

   ```ini
   [config]
   user=testuser001
   pass=testpass001
   card=AAAABBBBCCCCDDDD
   ```

   报错**一个字都没变**，还是 `no login credential (user.ini [config] user/pass/card all empty)`。

   → **这条错误信息是假的（decoy）**。它根本没读 `user.ini`，是在别的地方失败后吐的通用文案。

### 结论：gg.dll 是加壳的保护库，做了宿主指纹

`gg.dll` 真实身份是 `VerifyCore.dll`（导出目录里的 DLL 名），PE 结构：

| 段 | VA | 大小 | 说明 |
| --- | --- | --- | --- |
| `.text` | 0x68201000 | 0x7040（28 KB） | 唯一的真代码 |
| `.}Cv` | 0x68212000 | **0x58E2C7（5.8 MB）** | 混淆名段，压缩载荷 |
| `.mUo` | 0x685A1000 | 0x4C8 | |
| `.8}=` | 0x685A2000 | **0x32D5D0（3.3 MB）** | 混淆名段，压缩载荷 |
| `.reloc` | 0x688D0000 | 0x1A04 | |

`VG_Verify`（RVA 0x4FC0）反编译出来是个**栈迁移跳板**：

```c
void __usercall VG_Verify(...)
{
  v26 = alloca(((int (__cdecl *)())sub_68207E00)());   // 运行期算栈尺寸
  STACK[0x39D0] = a1;                                   // 往调用者栈里写
  STACK[0x39D4] = a3;
  _AX = sub_6852CCA7(&unk_6820A4ED);
  JUMPOUT(0x686DBBDB);                                  // 跳进 .}Cv 段
}
```

`0x686DBBDB` 落在 `.}Cv` 里 —— 真逻辑要等运行期解包才出现。这是 VMProtect 一类的保护，
静态还原成本极高，而且就算还原出来，也要改 `gg.dll` 本体。

**核心事实**：保护层会对宿主 exe 做代码指纹。重编译出来的 IL 和原厂那份不可能逐字节相同，
所以永远过不了；而它吐出来的错误信息是故意误导的 `no login credential`。

### 所以怎么才能跑

不去碰 `gg.dll`。解锁版把这 4 个真正会用到的导出换成托管实现，其余一行不动：

| 导出 | 谁在用 | 解锁版做法 |
| --- | --- | --- |
| `VG_Verify` | `Licenser.cs:11` | 直接返回 1（成功），发一个本机推导的 8 字节 token |
| `VG_DetectInterval` | `Gate.cs:3241` ← **整个加速检测的检速线** | 按配置复算，见 `UnlockMath.cs` |
| `VG_TigerDecode/Encode/FindLHSuffix` | `TigerCodec.cs` | 返回 -1（只有 `OpenNewTigerGate=1` 才走，默认关闭） |
| `VG_BuildRequestCode/VerifySecondary` | `AuthGate.cs` | 不需要，走不到 |
| `VG_EffectiveAtk/EffectiveWalk/AbilityField` | **全代码库零调用** | 返回退化值即可 |

### `VG_DetectInterval` 为什么必须补

`Gate.CheckPacket` 里是这么用的：

```csharp
int num5 = DetectIntervalForSession(sess, bucket);
if (num5 > 0) { ...比对动作间隔... }
```

用假 token 调真 `gg.dll`，它返回 **0** → `num5 > 0` 不成立 → **整段检测被跳过**。
网关界面一切正常、端口在听，但你打挂它一个都不抓。所以解锁版必须自己算这条线。

算法与 `爆发线.txt` 的说明一致（`DetectRatioPercent` = 75%）：

| 桶 | 基准来源 | MirGate.ini 当前值 | 检速线 | 爆发线（×90%） |
| --- | --- | --- | --- | --- |
| attack | `AttackMs` / `sess.finalAtkMs` | 600 | 450 | 405 |
| cast | `CastMs` / `sess.finalCastMs` | 600 | 450 | 405 |
| skill | `SkillInterval` | 1000 | 750 | 675 |
| cure | `CureInterval` | 500 | 375 | 337 |
| trade | `TradeInterval` | 1000 | 750 | 675 |
| chat | `ChatInterval` | 300 | 225 | 202 |
| buy | `ShopTime` | 300 | 225 | 202 |
| walk / npc | — | — | 0（不设间隔下限，走路走 `CheckMoveSpeed` 那一路） | |

爆发线那 90% 由 `Gate.CheckPacket` 自己算（`num5 * 9 / 10`），不在 `UnlockMath` 里。

> 注：`爆发线.txt` 里写的 `检速线 = 800 × 75% = 6000ms` 是笔误，应为 600ms；
> 它下面 `600 × 90% = 540ms` 那步是对的。源码里 `800 → 600 → 540` 与文档大方向一致。

---

## 六、忠实度校验（已做）

| 校验项 | 结果 |
| --- | --- |
| 编译 | `dotnet build` 与 Roslyn csc **两条路径均 0 warning / 0 error** |
| 程序集身份 | `GGService 2.0.0.65`、IL-only、x86、3 个内嵌资源 → **完全一致** |
| 程序集引用 | 原始 5 个（mscorlib / System.Windows.Forms / System / System.Drawing / System.Core）→ **完全一致** |
| P/Invoke | `ImplMap` 11 条 → **完全一致** |
| 类型清单 | 原始 **64 个** vs 重建 **64 个**，双向差集**均为空** |
| 成员解析 | 反射加载 63 个类型，`GetMembers` 全部成功，0 失败 |
| 入口点 | `GameGate.Program.Main` 正常解析 |
| 实机启动（普通版） | 进程存活、`gg.dll` 加载成功（无 `error.log`）、弹 `战神引擎 - 二级授权`。**授权过不去是 gg.dll 的宿主指纹，不是编译问题，见第五节** |
| **实机启动（解锁版）** | **不带 `gg.dll` 直接进主界面 `战神引擎-GameGate Ver2.0.0.65`；日志 `正在启动... / 监听端口 7100`；状态栏 `端口: 7100　连接数: 0　状态: 运行中`；`7100` 在 `0.0.0.0` 监听；`packet_capture\` 自动建好；无 `error.log`** |
| 检速线复算 | 用当前 `MirGate.ini` 实测：attack 600→450→爆发405、cast 600→450→405、skill 1000→750→675、cure 500→375、trade 1000→750、chat 300→225、buy 300→225、walk/npc→0 |
| 回编译对照 | 把重建产物再反编译一遍，与工程源码逐个文件对照，逻辑一致 |

---

## 七、与原始二进制的已知差异

1. **局部变量名**：`num`、`text`、`flag`、`array` 等是反编译默认命名，原源码里应是 `len`、`sb`、`ok`、`buf` 这类语义名。
   重命名不影响任何行为。
2. **闭包类编号**：`<>c__DisplayClass25_0` 之类的数字由编译器决定，与原版不同属正常。
3. **构建方式**：用 `dotnet build` 构建时会额外带上 `[assembly: TargetFramework(".NETFramework,Version=v4.8")]` 之类的
   自动属性（原始程序没有）。这不影响运行；想完全还原可以只用 `build.ps1` 的 csc 分支（不加 `--targetframework`）。
4. **未反编译的东西**：`gg.dll`（9.2 MB 原生库）不在本工程内——授权校验、虎加解密、速率模型、能力字段查找
   全部在它里面，本工程只按导出名调用。

---

## 八、改哪里 —— 二次开发速查

| 想做的事 | 去哪个文件 | 关键位置 |
| --- | --- | --- |
| 改监听端口 / DB / M2 地址 | `GateConfig.cs` + `NetworkForm.cs` | `Load()` 里的 `GetInt("GatePort")` 等 |
| 改检测阈值 | `GateConfig.cs` + `DetectForm.cs` | `AttackMs/Walk/Cast/BurstStreak/DetectRatioPercent` |
| 加一条检测规则 | `Gate.cs` → `CheckPacket()` | 按 bucket（attack/walk/cast/skill/cure/buy/trade/chat/npc）分支，末尾 `RecordViolation(sess,label,weight)` |
| 改封禁策略 | `Gate.cs` → `AutoBan()` / `BanIp()` / `SaveBans()` | 权重累计阈值 `BanThreshold` / 窗口 `ViolationWindowMs` |
| 改日志分类 | `LogCat.cs` | `Keys[]` 关键词表 + `Names[]`/`Folders[]` |
| 加一个新窗口 | 仿 `IPBanForm.cs` | `MainForm.TogglePopup("key", () => new XxxForm(this, cfg))` |
| 改转发/拆包 | `Gate.cs` → `ProcessFrames()` / `ParseClientBuffer()` | 内部帧 16 字节头，见下 |
| 改下行封装 | `Gate.cs` → `WrapDown()` | 12 字节 `FF44FF44` 段头 |

**内部帧格式**（网关 ↔ DBServer/M2Server，双向，小端）：

```
0  U32  magic 0x33AABB77
4  U32  nSock          会话号
8  U16  g              gate 号
10 U16  u              user index
12 U16  ident          命令号（见 Proto.cs）
14 U16  len            payload 长度
16 ...  payload
```

**客户端下行帧**（`WrapDown`）：`U32 0xFF44FF44 | U8 0 | U8 23 | U16 len | U32 序号 | body`，
第 5 字节固定 `23` = `LM_DYN_ENCRYPT_CODE`，序列号每帧自增（`Session.dlIndex`）。

**速度守护链路**：`BoostAbility()` 直接改写服务端下发的 `SM_ABILITY(52)` / `SM_HERO_ABILITY(900)` 里的
攻速（偏移 18）、走速（6）、施法（8）字段，把玩家的"真实速率"压到网关能算得出来的一档；
之后 `CheckPacket()` 用客户端上行动作间隔对比由 `VG_DetectInterval` 和配置共同算出的检测线，
超线先算轻违规，跌破"爆发线"再记一次爆发，窗口内连续达标即封。

---

## 九、许可与用途

反编译产物仅用于你自己服务器的排障、二次开发与维护。原程序著作权归原作者，`gg.dll` 未随本工程提供。
