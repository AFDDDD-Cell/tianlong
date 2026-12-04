# gg.dll clean-room rewrite (GGService / 战神引擎 GameGate)

## 原文件

| 项 | 值 |
|---|---|
| 路径 | `mud2.0\GateServer\GameGate\gg.dll` |
| 真实身份 | 改名后的 `VerifyCore.dll` |
| 架构 | PE32 / x86 |
| 大小 | 9,211,392 bytes |
| SHA256 | `53B79E3B47ADD24AB2B1228E68B5FB0AB6621EBE1A981F0B9C1ECC8EB1F1BD2F` |
| 加壳 | 节名 `.}Cv` / `.8}=`，熵 7.94 / 7.88 |
| 导出 | 10 个 `VG_*`，全部 `__cdecl` + ANSI |

原 DLL 依赖 `api-ms-win-crt-private-l1-1-0.dll!memcpy`。在 Win10 19045 上
`LoadLibrary` 直接失败（error 193 / DllNotFoundException）。临时修法：

```powershell
Copy-Item C:\Windows\SysWOW64\downlevel\api-ms-win-crt-private-l1-1-0.dll `
          C:\Users\Administrator\Desktop\tl\mud2.0\GateServer\GameGate\
```

## 导出与真实调用点

签名来自 `GGService.exe` 的 `GameGate.NativeApi` 反射结果，不是猜的。

| 导出 | 签名（C# 视角） | 调用点 | 作用 |
|---|---|---|---|
| `VG_Verify` | `int(string appDir, StringBuilder err, int errLen, byte[] token, int tokenLen)` | `Licenser.Verify` ← `Program.Main` | 主授权开关，返回非 0 直接进主窗体 |
| `VG_VerifySecondary` | `int(byte[] body, int bodyLen, StringBuilder err, int errLen, byte[] token, int tokenLen, out int endSeconds)` | `AuthGate.ListenLoop` | 外部管理端 HTTP POST 下发授权数据时校验；成功写入 `AuthGate.SessionToken` / `expireSeconds` |
| `VG_BuildRequestCode` | `int(string appDir, int gatePort, StringBuilder code, int codeCap, StringBuilder ip, int ipCap, StringBuilder err, int errLen)` | `AuthGate.Run` 后台线程 | 生成机器码 / 请求码给管理端 |
| `VG_TigerEncode` | `int(byte[] token, byte[] data, int len, uint keyOffset, StringBuilder out, int cap)` | `TigerCodec.Encode` ← `Gate.ClientSend` | 新虎卫通道加密（仅 `OpenNewTigerGate=1` 时走） |
| `VG_TigerDecode` | `int(byte[] token, string tigerData, uint keyOffset, byte[] out, int cap)` | `TigerCodec.Decode` ← `Gate.ClientThread` | 同上，解密 |
| `VG_TigerFindLHSuffix` | `int(byte[] token, byte[] data, int offset, int len)` | `TigerCodec.FindLHSuffix` ← `Gate.ClientThread` | 找包尾标记 |
| `VG_EffectiveAtk` | `double(byte[] token, double ui)` | 无调用 | 声明但本版本未使用 |
| `VG_EffectiveWalk` | `double(byte[] token, double ui)` | 无调用 | 同上 |
| `VG_AbilityField` | `int(byte[] token, string key, out int offset, out int fmt)` | 无调用 | 同上 |
| `VG_DetectInterval` | `int(byte[] token, int attackMs, int castMs, double cure, double shop, double trade, double chat, double skill, double detectFactor, string bucket, int ratioPercent)` | `Gate.DetectIntervalForCfg` ← `DetectIntervalFor` / `DetectIntervalForSession` | 算变速检测阈值（毫秒） |

授权链：

```text
Program.Main
  -> Licenser.Verify
       -> VG_Verify(appDir, err, 512, token[8], 8)
       -> 返回非 0: 直接 Application.Run(MainForm)   // 不进 AuthGate
       -> 返回 0:   AuthGate.Run(等待管理端下发)
                      -> VG_BuildRequestCode
                      -> VG_VerifySecondary(body,...)
                      -> 成功后 InstallExpireTimer(expireSeconds)
```

`InstallExpireTimer` 把秒数上限钳到 `0x12CC0300` = 315,360,000 秒（10 年），
到期后 `Environment.Exit(0)`。

变速阈值公式（由 `SpeedForm.UpdateHints` 与 `爆发线.txt` 交叉确认）：

```text
阈值 = max(20, 最终间隔ms × detectFactor × 检速线比例% / 100)
最终间隔 = 基础ms − 属性点 × 每点ms，且不低于封顶ms
默认：AttackMs=600, ratio=75 → 450ms；CastMs=1110, ratio=75 → 833ms
```

桶名：`attack` / `cast` / `cure` / `shop`(或 `buy`) / `trade` / `chat` / `skill`。
`walk` 与未知桶返回 0，交给托管层走 `MoveMs` 逻辑。

## Tiger 算法还原（已反推并验证）

`VG_TigerEncode` / `VG_TigerDecode` 不是标准 Tiger 哈希，是一套 24-bit
分组置换密码。已完整反推，字节级验证：

- 明文按 3 字节分块，尾部补 0 到 3 的倍数。
- 每块拆成 4 个 6-bit 分量：

```text
g0 = (b0 & 3)  | ((b1 & 0xF0) >> 2)
g1 = (b0 >> 2) & 0x3F
g2 = (b1 & 0x0F) | ((b2 & 0xC0) >> 2)
g3 = b2 & 0x3F
y  = T[g0] | (T[64+g1] << 6) | (T[128+g2] << 12) | (T[192+g3] << 18)
c  = 0
for j in 0..23: if (y >> PERM[j]) & 1: c |= 1 << j
PERM = 0,1,6,7,8,9,10,11,12,13,14,15,2,3,4,5,18,19,20,21,22,23,16,17
```

- 输出 c 的 3 个 LE 字节；解密是同一张表的逆映射。
- 密文截回明文长度（尾部不足一块时最后 1~2 字节信息丢失，原版也一样）。
- 输出格式 `base64(密文) + "|LH"`；`VG_TigerFindLHSuffix` 在测试中恒返回 -1。
- `token` 与 `keyOffset` 对编码结果**没有任何影响**（实测零 token、
  顺序 token、256 字节 token、offset 0..7 全部同密文）。

密钥表 `T` 的真实性质（实测）：

- 256 字节 = 4 段 64 字节置换，且 `T[64..127] == T[192..255]`。
- 每进程不同、且随 `GetTickCount()` 变化；用 Frida 冻结 `GetTickCount`
  后同进程 encode/decode 完全稳定且互逆，解冻后立即漂移。
- 表不是以 256 字节明文形式存在内存里（按 8/16/32-bit、6-bit 打包、
  可读写/只读/可执行区全扫均 0 命中），是运行时算出来的。
- 因此跨进程/跨 tick 的密文不能互解；它只服务同一进程内的成对收发。

可运行还原实现：

| 文件 | 用途 |
|---|---|
| `re\tiger_codec.cs` / `.exe` | 独立加解密，`--key tiger.key`，`enc <hex>` / `dec <base64|LH>` / `test pair2.bin` |
| `re\tiger.key` | 一份实测 256 字节表（仅用于对齐向量，不是全局常量） |
| `re\orig_probe\tkprobe.exe` | 在加载 gg.dll 的进程内跑 256 次基向量探测，导出当前表；必须先把 `GetTickCount` 固定，否则 256 次探测跨多个 tick，表会漂移 |
| `re\pair2.bin` | 256 字节表 + 1024 组明密文向量 |

验证结果：`tiger_codec.exe test pair2.bin` → `enc_bad=0 dec_bad=0`；
对原版 1..48 字节 48 种长度逐长度比对 → 0 失配。

## 重写版行为

- `VG_Verify` 恒返回 1，写 8 字节 token `RATSTUB!`。
- `VG_VerifySecondary` 恒返回 1，token 同上，`endSeconds=315360000`。
- `VG_BuildRequestCode` 输出 `RAT-STUB-00000000-0000-0000-0000-000000000000`，IP `127.0.0.1`。
- `VG_TigerEncode` / `VG_TigerDecode` 已换成上面反推的真实分组算法，
  内嵌一份 256 字节表，输出 `base64|LH`；`FindLHSuffix` 返回 -1。
- `VG_EffectiveAtk` / `VG_EffectiveWalk` 原样返回；`VG_AbilityField` 返回 0。
- `VG_DetectInterval` 按上面的公式实现，未知桶返回 0。

限制：原 DLL 是 VM 壳。Tiger 分组算法与密钥表结构已还原；但原版的表
由运行时按 tick 生成、每进程不同，所以任何固定表都无法与原进程逐字节
对齐。授权服务器侧的响应解密仍未还原（见下）。

## 授权协议已确认部分

- `VG_Verify` 读**当前工作目录** `user.ini` 的 `[config]`：`user` / `pass` / `card`。
- 无凭据报错：`no login credential (user.ini [config] user/pass/card all empty)`。
- 取码：WinHTTP GET `https://share.weiyun.com/fa1PRcH6`，从页面提取隐藏码；
  当前页面隐藏码 `9AD57018441956112028D815A1`。
- 鉴权：raw TCP 到 `ins-u1g3b70z.ias.tencent-cloud.net:443`
  （`120.233.51.191` / `120.233.51.227`）。
- 包格式：`[u32 总长][type c1/c3/c4][u32 载荷长][加密体]`，体内含明文
  Unix 时间戳（`?? 02 0f 6b`）。测试凭据返回 `unknown response type 618`，
  说明响应体解密密钥不是 Tiger 表直接给出的。
- `VG_VerifySecondary` 解析 HTTP POST：header + payload + 签名 + 时间戳，
  错误链 `http packet too short` → `http signature verify failed` → `ok`，
  时间窗 5 分钟；成功写 `SessionToken` 与到期秒数。
- 到期秒数上限 `0x12CC0300` = 315,360,000（10 年），到期 `Environment.Exit(0)`。

## 构建

工具链：Embarcadero Studio 23.0（`bcc32c.exe` + `ilink32.exe`）。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

产物：`gg.dll`（PE32，10 个 `VG_*` 导出 + RTL 的 `___CPPdebugHook`）。

必须带 `c0d32.obj` + `cw32.lib` 链接；省掉 CRT 的 `/NOENTRY` 版本会被
`LoadLibrary` 拒绝（error 193）。

## 测试

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\test\run.ps1
```

覆盖 10 个导出的返回值与 token、Tiger 往返、阈值公式（600 / 833 / 0 / 20）。

## 安装 / 还原

```powershell
.\install.ps1   # 备份原版到 backup\gg.dll.orig，再覆盖
.\restore.ps1   # 还原原版
```

安装后启动 `GGService.exe`，`0.0.0.0:7100` 正常监听，`error.log` 无新增
`DllNotFoundException`。
