# 桌面世界时钟 · Desktop World Clock

一个 Windows 桌面悬浮时钟，显示**任意国家/城市**的当地时间。无边框、始终置顶、可拖动，单文件 exe，不依赖任何运行时。默认显示墨西哥城，改几行代码就能变成你的城市。

![预览](docs/preview.png)

## 特点

- **始终置顶**：浮在所有窗口上层，随时可见
- **可拖动**：左键拖到任意位置，松手自动记住
- **任意时区**：内置 21 个常用城市，右键切换
- **可自定义**：改一行代码或一个 txt 文件就能换成你的国家
- **12/24 小时制**：右键切换，可隐藏秒
- **开机自启**：右键菜单一键开关
- **零依赖**：只用 Windows 自带的 .NET Framework 编译，无需装 .NET SDK
- **单实例**：重复启动不会开出第二个窗口

## 换成你的国家/城市

### 方式一：改代码（推荐）

打开 [`src/Cities.cs`](src/Cities.cs)，顶部就是一张城市表：

```csharp
public static readonly City[] All = new City[]
{
    // 显示名           Windows 时区 ID
    new City("墨西哥城", "Central Standard Time (Mexico)"),   // 第一行 = 默认显示
    new City("北京", "China Standard Time"),
    new City("东京", "Tokyo Standard Time"),
    // 在这里加一行，就多一个城市
};
```

- **第一行**是程序启动时默认显示的城市
- 每加一行，右键菜单里就多一个选项
- 改完运行 `build.ps1` 重新编译即可

### 方式二：改 `cities.txt`（不用重新编译）

把 `WorldClock.exe` 放到任意文件夹，在同目录新建 `cities.txt`（可复制 [`cities.example.txt`](cities.example.txt)）：

```
# 城市名 | Windows 时区 ID
东京 | Tokyo Standard Time
伦敦 | GMT Standard Time
```

保存后重启程序，右键菜单就变成这两座城市，第一行是默认城市。删掉 `cities.txt` 即恢复内置列表。

### 方式三：直接用右键菜单

程序已内置 21 个城市（北京、东京、伦敦、纽约、洛杉矶、悉尼……），右键 → **城市 / 时区** 即可切换，不用改任何东西。

## 时区 ID 怎么查

Windows 用的是自己的时区 ID（`China Standard Time`），不是 IANA 的 `Asia/Shanghai`，两者不能混用。

命令行查全部：

```powershell
tzutil /l
```

或只列出 ID：

```powershell
[TimeZoneInfo]::GetSystemTimeZones() | Select-Object Id, DisplayName
```

常用对照：

| 国家/地区 | Windows 时区 ID |
| --- | --- |
| 中国 | `China Standard Time` |
| 台湾 | `Taipei Standard Time` |
| 日本 | `Tokyo Standard Time` |
| 韩国 | `Korea Standard Time` |
| 新加坡 | `Singapore Standard Time` |
| 印度 | `India Standard Time` |
| 英国 | `GMT Standard Time` |
| 德国 | `W. Europe Standard Time` |
| 法国 | `Romance Standard Time` |
| 俄罗斯 | `Russian Standard Time` |
| 美国东部 | `Eastern Standard Time` |
| 美国中部 | `Central Standard Time` |
| 美国山地 | `Mountain Standard Time` |
| 美国太平洋 | `Pacific Standard Time` |
| 巴西 | `E. South America Standard Time` |
| 澳大利亚东部 | `AUS Eastern Standard Time` |
| 新西兰 | `New Zealand Standard Time` |
| 墨西哥城 | `Central Standard Time (Mexico)` |
| 墨西哥蒂华纳 | `Pacific Standard Time` |

> 时区数据来自 Windows 系统，夏令时由系统自动处理，无需手动维护。

## 使用

| 操作 | 效果 |
| --- | --- |
| 左键拖动 | 移动位置，自动保存 |
| 右键 | 打开菜单 |
| 右键 → 城市 / 时区 | 切换显示的城市 |
| 右键 → 24 小时制 | 切换 12/24 小时（12 小时制显示 AM/PM） |
| 右键 → 显示秒 | 隐藏秒，只显示到分钟 |
| 右键 → 开机自动启动 | 添加/移除启动项 |
| 右键 → 重置位置 | 回到右下角默认位置 |
| 右键 → 退出 | 关闭程序 |

## 编译

需要 Windows + .NET Framework 4.x（Windows 10/11 自带）。

```powershell
pwsh -File build.ps1
```

生成 `dist/WorldClock.exe`，双击即可运行。

图标如需重新生成：

```powershell
pwsh -File tools/make-icon.ps1
```

## 目录结构

```
world-clock/
├─ src/
│  ├─ Program.cs        程序入口、单实例、DPI
│  ├─ ClockForm.cs      界面绘制与交互
│  └─ Cities.cs         ★ 城市表，主要改这里
├─ assets/clock.ico     应用图标
├─ docs/preview.png     README 截图
├─ build.ps1            一键编译
├─ cities.example.txt   cities.txt 示例
└─ tools/make-icon.ps1  重新生成图标
```

## 配置

设置保存在 `%APPDATA%\WorldClock\settings.ini`（城市、位置、显示格式）。删除该文件即恢复默认：右下角、墨西哥城、24 小时制。

## 卸载

右键 → 退出，然后删除程序文件夹和桌面/启动项快捷方式。

## License

[MIT](LICENSE)
