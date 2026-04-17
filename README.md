# LiteTrans - MU觉醒文案生成器

一个极简的 Windows 系统托盘游戏文案生成工具。在任意输入框中选中关键词，按下全局热键，AI自动生成《奇迹MU：觉醒》风格的游戏文案并粘贴回原位。

## 功能特性

- **全局热键触发**：默认 `Ctrl+3`，支持自定义热键组合（Ctrl/Alt/Shift/Win + 任意键）
- **智能模式识别**：根据关键词自动识别生成模式（物品名称/技能名称/物品描述）
- **原地替换**：生成结果直接写回输入框，无需手动复制粘贴
- **三种生成模式**：
  - **物品名称**：3-6字装备名称，带有史诗感和经典词根（卓越、大天使、龙王等）
  - **技能名称**：3-6字技能名称，动感有力（波、斩、陨落、破等）
  - **物品描述**：30字以内史诗感描述，体现远古力量和传说背景
- **无界面打扰**：程序仅在系统托盘显示一个图标，无窗口、无弹框
- **AI驱动**：基于 Claude API 生成地道游戏文案，支持多种兼容服务

## 使用方法

1. 启动 `LiteTrans.exe`，系统托盘出现 **T** 图标
2. 右键图标 → **设置**，配置 Claude API Key 和其他选项
3. 在任意输入框中选中关键词（如"音乐有关的战纹"）
4. 按下全局热键（默认 `Ctrl+3`）
5. 等待生成完成，AI文案自动出现

### 关键词示例

- **物品名称**：`音乐有关的战纹` → `神圣战纹`
- **技能名称**：`战士技能 火属性` → `烈焰破空斩`
- **物品描述**：`远古武器介绍` → `传承自上古诸神的火焰之力，足以焚烧一切邪恶`

## 系统要求

- Windows 10 / 11（64 位）
- [.NET 6 Runtime](https://dotnet.microsoft.com/download/dotnet/6.0)（或更高版本）
- Claude API Key（支持兼容 OpenAI 格式的服务，如 DeepSeek、各类内网代理）

## 详细构建指南

### 环境准备

1. 安装 [.NET 6 SDK](https://dotnet.microsoft.com/download/dotnet/6.0)
2. 克隆项目：
   ```bash
   git clone <repository-url>
   cd FREE_immersivetranslate
   ```

### 构建选项

#### 1. 调试构建
```bash
dotnet build -c Debug
```
输出位置：`bin\Debug\net6.0-windows\LiteTrans.exe`

#### 2. 发布构建
```bash
dotnet build -c Release
```
输出位置：`bin\Release\net6.0-windows\LiteTrans.exe`

#### 3. 单文件发布（推荐）
```bash
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
```
输出位置：`bin\Release\net6.0-windows\win-x64\publish\LiteTrans.exe`

#### 4. 独立发布（包含运行时）
```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```
输出位置：`bin\Release\net6.0-windows\win-x64\publish\LiteTrans.exe`

### 运行应用

```bash
# 直接运行（需要先构建）
dotnet run

# 或运行已构建的可执行文件
.\bin\Debug\net6.0-windows\LiteTrans.exe
```

## 项目结构

```
LiteTrans.csproj          项目配置（WinExe, net6.0-windows, Windows Forms）
Program.cs                入口，单实例 Mutex，Application.Run
TrayApp.cs                主应用逻辑：热键监听、文本处理流水线
HotkeyManager.cs          全局热键注册和管理（Win32 RegisterHotKey）
ApiKeyForm.cs             设置对话框：API配置、热键设置、模式选择
SettingsManager.cs        设置持久化（%APPDATA%\LiteTrans\settings.json）
ClaudeClient.cs           Claude API 客户端（兼容 OpenAI 格式）
TextProcessor.cs          文本处理：模式识别、关键词清理、API调用
WindowOperations.cs       窗口操作：读取选中文本、模拟输入
TrayIconManager.cs        系统托盘图标和菜单管理
InputSimulator.cs         输入模拟：SendInput 封装
GameNameDictionary.cs     游戏名称词典：参考样例数据
Logger.cs                 调试日志（桌面 litrans_debug.txt）
```

## 工作原理

```
用户按下热键（默认 Ctrl+3）
  └─ HotkeyManager 检测到 → 触发事件
       └─ WindowOperations.CopySelectedTextFromWindow()  // 复制选中文本
            └─ TextProcessor.DetectModeFromText()       // 识别生成模式
                 └─ TextProcessor.RemoveModeHint()      // 清理关键词
                      └─ ClaudeClient.GenerateTextAsync() // 调用 AI API
                           └─ WindowOperations.PasteResultToWindow() // 粘贴结果
```

## 配置说明

### API 设置
- **API Key**：Claude API 密钥
- **Base URL**：API 端点地址（默认 https://api.anthropic.com）
- **Model**：使用的模型（默认 claude-3-5-haiku-20241022）
- **当前模式**：默认生成模式（可被关键词自动覆盖）

### 热键设置
- **使用自定义热键**：启用/禁用自定义热键
- **修饰键**：Ctrl / Alt / Shift / Win（可多选）
- **按键**：A-Z、0-9、F1-F12、特殊键（Space、Enter、Tab等）

### 模式说明
- **A - 物品命名**：生成装备/道具名称，3-6字，史诗感强
- **B - 技能命名**：生成技能名称，3-6字，动感有力
- **C - 物品描述**：生成物品描述，30字以内，史诗感描述

## 注意事项

- 部分沙盒化应用（UWP Store 应用）可能无法读取选中文本
- 调试日志会写入桌面 `litrans_debug.txt`，生产使用时可在 `Logger.cs` 中禁用
- 设置文件存储于 `%APPDATA%\LiteTrans\settings.json`
- 热键冲突时会显示错误信息，可在设置中更换热键组合

## License

MIT