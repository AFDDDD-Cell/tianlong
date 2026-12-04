# 变更记录

## 2.0.0.65 — 源码重建版

对 `GGService.exe`（原始 564,224 字节，SHA-256 `afecb8b6604c774211988fcc73d8533580f7990515c198df7628429b4a7f5009`）
做整程序集反编译，整理成可编译、可维护的 C# 工程。

### 新增

- `GGService.sln` / `GGService.csproj`：net40 / x86 / WinExe，VS 2019+ 可直接打开
- `build.ps1`：三级编译器降级（`dotnet build` → VS `MSBuild` → 内置 Roslyn `csc`），离线可用
- `GameGate/UnlockMath.cs`：解锁版的检速线复算与本机 token 派生
- `README.md`：识别过程、协议格式、`gg.dll` 保护分析、二次开发速查

### 修正（相对裸反编译产物）

- `LangVersion` 定为 `latest`——原始 exe 带 `EmbeddedAttribute` / `RefSafetyRulesAttribute`，
  说明原厂用 C# 11+ 编译；`latest` 下类型清单与原始二进制 64/64 完全对齐
- 补 `System` / `System.Drawing` / `System.Windows.Forms` 显式引用（裸反编译只给了 `System.Core`）
- 内嵌资源 `LogicalName` 按代码里的 `GetManifestResourceStream("bg.png")` 对齐
- `NoWarn 0162/0168/0219/0414/0649`：反编译产物的死变量属正常，避免淹没真警告
- 关掉自动生成 `.config`（原始程序不带）

### 已验证

- `dotnet build` 与 Roslyn csc 两条路径均 0 warning / 0 error
- 程序集身份 `GGService 2.0.0.65`、IL-only、x86、3 个内嵌资源、5 个程序集引用、11 条 `ImplMap` 全部一致
- 类型清单 64 vs 64，双向差集为空
- 解锁版实机启动：不带 `gg.dll` 进主界面，自动启动，`7100` 监听，状态"运行中"，无 `error.log`
- 回编译对照：重建产物再反编译，与工程源码逐文件对照逻辑一致

### 已知限制

- 普通版（忠实地调 `gg.dll`）无法通过授权。`gg.dll` 是加壳保护库（真名 `VerifyCore.dll`，
  `.}Cv` 5.8 MB + `.8}=` 3.3 MB 两个压缩段，仅 28 KB 真 `.text`），对宿主 exe 做代码指纹，
  重编译必失败，且吐的是**假的** `no login credential` 报错。详见 README 第五节
- 解锁版未实现 `VG_TigerEncode/Decode/FindLHSuffix`，返回 -1。
  `OpenNewTigerGate=1` 时 Tiger 链路会抛 `FormatException`（默认 `OpenNewTigerGate=0`，走不到）
- `Gate.cs` 5896 行未拆类，为保持与原二进制逐函数可对照
- 局部变量名 `num` / `text` / `flag` / `array` 是 IL 无局部变量名导致的默认命名
