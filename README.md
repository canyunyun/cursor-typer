# 光标输入助手

一个 Windows 桌面小工具：把粘贴的文字逐字发送到当前前台窗口的光标位置，适合不能直接粘贴文字的场景。

## 使用

1. 把文字粘贴到主窗口，按需调整速度和换行方式。
2. 点击“开始输入”，在 3 秒倒计时内切换到目标窗口和输入框。
3. 输入中使用右上角小面板暂停、继续或停止；切换窗口会自动暂停。
4. 点击“继续”后同样会先倒计时；请在这几秒内切换到要输入的位置，倒计时结束后会重新获取目标窗口并继续剩余内容。因此原窗口关闭后重新打开也可以继续。
5. 关闭主窗口会收进系统托盘，从托盘菜单退出程序。

工具不使用全局快捷键，不会占用或拦截任何键盘按键；正文结束后也不会额外发送回车或保存输入正文。

## 换行方式

- `发送 Enter`：适合记事本、网页多行文本框和编辑器。
- `发送 Shift+Enter`：适合按 Enter 会发送消息的聊天输入框。
- `换行替换为空格`：不向目标应用发送任何换行键。

## 设置文件

仅速度和倒计时设置会保存到：

```text
%LOCALAPPDATA%\CursorTyper\settings.json
```

输入正文只存在于当前进程内。

## 构建

需要 Windows x64 和 .NET 10 SDK：

```powershell
dotnet publish .\CursorTyper.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false -o .\dist
```

发布文件位于：

```text
dist\CursorTyper.exe
```

## 限制

- 只向前台普通权限窗口发送模拟键盘输入。目标程序以管理员权限运行时，Windows 会阻止普通权限程序向它发送按键。
- 部分应用会忽略系统模拟按键；这不是剪贴板粘贴工具，也不会修改目标程序或绕过其安全限制。
- 发布文件未签名，首次运行可能出现 Windows SmartScreen 提示。
