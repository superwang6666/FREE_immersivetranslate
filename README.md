# LiteTrans

一个极简的 Windows 系统托盘翻译工具。在任意输入框中打好中文，连按三次空格，原文自动替换为地道英文。

## 功能特性

- **全局触发**：任意窗口（记事本、浏览器、聊天软件、IDE）均可使用，无需切换应用
- **原地替换**：翻译结果直接写回输入框，三个空格和原文一并消失
- **动画反馈**：翻译期间显示滚动圆点 `●○○ → ○●○ → ○○●`，表明正在处理
- **无界面打扰**：程序仅在系统托盘显示一个图标，无窗口、无弹框
- **自然口语**：由 DeepSeek AI 翻译，目标是地道口语英文，避免教科书式措辞

## 使用方法

1. 启动 `LiteTrans.exe`，系统托盘出现 **T** 图标
2. 右键图标 → **Set API Key**，粘贴你的 [DeepSeek API Key](https://platform.deepseek.com/)
3. 在任意输入框中输入中文，**连按三次空格**
4. 等待动画消失，翻译结果自动出现

## 系统要求

- Windows 10 / 11（64 位）
- [.NET 6 Runtime](https://dotnet.microsoft.com/download/dotnet/6.0)（或更高版本）
- DeepSeek API Key

## 构建

```bash
git clone <repo>
cd translater
dotnet build -c Release
```

发布为单文件可执行：

```bash
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
```

输出位于 `bin\Release\net6.0-windows\win-x64\publish\LiteTrans.exe`。

## 项目结构

```
LiteTrans.csproj          项目配置（WinExe, net6.0-windows, WPF+WinForms）
Program.cs                入口，单实例 Mutex，Application.Run
TrayApp.cs                ApplicationContext：托盘图标、翻译流水线
KeyboardHook.cs           Win32 WH_KEYBOARD_LL 全局键盘钩子
InputSimulator.cs         Win32 SendInput 封装（退格、End、Unicode 输入）
UiaTextReader.cs          Windows UI Automation：读取/写入焦点元素文本
TranslationAnimation.cs   滚动圆点动画
DeepSeekClient.cs         DeepSeek Chat Completions API 客户端
SettingsManager.cs        API Key 持久化（%APPDATA%\LiteTrans\settings.json）
ApiKeyForm.cs             密码框对话框
Logger.cs                 调试日志（桌面 litrans_debug.txt）
```

## 工作原理

```
连按三次空格（800ms 内）
  └─ KeyboardHook 检测到 → 触发事件
       └─ await Task.Delay(30ms)   // 让第三个空格先到达目标应用
            └─ UIA 读取焦点元素全文
                 └─ SendInput 发送 3 次退格（删除空格）
                      └─ DeepSeek API 翻译
                           └─ UIA ValuePattern.SetValue()  // WinUI 3 / 原生应用
                              或 SendInput Unicode 逐字符输入  // 浏览器 / Electron
```

所有自己注入的按键事件均携带哨兵值 `dwExtraInfo = 0x4C544B`，钩子会跳过这些事件，防止无限触发。

## 注意事项

- 部分沙盒化应用（UWP Store 应用）可能无法读取文本
- 调试日志会写入桌面 `litrans_debug.txt`，生产使用时可在 `Logger.cs` 中禁用
- API Key 以明文存储于 `%APPDATA%\LiteTrans\settings.json`

## License

MIT
