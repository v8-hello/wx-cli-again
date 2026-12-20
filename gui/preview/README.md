# Windows 模拟界面

在 Windows x64 上使用 .NET Framework 4.8。从仓库根目录运行下面的命令。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\gui\build-preview.ps1 -SmokeTest
& (Join-Path $env:TEMP 'WxLayoutPreview\bin\WxLayoutPreview.exe')
```

`-SmokeTest` 会运行窗口布局、示例查询、切换账号、日期筛选和示例导出，并在输出目录保存测试报告和截图。仅需编译时可以省略该参数。用 `-OutputDirectory` 可以指定其他输出目录。

界面中的账号、联系人、消息和查询结果均为程序内置样例。账号备注保留到窗口关闭。CSV、JSON 等示例文件仅在执行导出时写入指定目录，默认保存于系统临时目录的 `WxLayoutPreview\exports`。

构建仅使用本分支的 WPF 界面资源、布局代码和模拟版入口，适用于单独检出的工作目录。
