using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace WxChatExporter {
    internal static class PreviewSmokeTest {
        internal static void Run(PreviewWindow preview, string reportPath) {
            var results = new List<string>();
            string output = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(reportPath)),
                Path.GetFileNameWithoutExtension(reportPath) + "-output");
            var window = preview.View;
            PlaceOffscreen(window);
            window.Show();
            try {
                Verify(preview.Get<Border>("DiagnosticsPanel").Visibility == Visibility.Collapsed,
                    "运行记录默认折叠", results);
                var search = preview.Get<TextBox>("HomeSearch");
                var chats = preview.Get<ListBox>("HomeChatList");
                Verify(chats.Items.Count == 2 && chats.SelectedItem is SampleChat, "主窗口自动加载示例群聊", results);
                search.Text = "交付";
                Verify(chats.Items.Count == 1 && ((SampleChat)chats.SelectedItem).Display == "交付进度",
                    "会话筛选和自动选择", results);
                search.Clear();
                chats.SelectedIndex = 0;

                var dates = preview.Get<CheckBox>("HomeUseDates");
                dates.IsChecked = true;
                preview.Get<DatePicker>("HomeUntil").SelectedDate = SampleData.FirstDate;
                Verify(preview.Get<ListBox>("HomePreviewList").Items.Count == 1,
                    "日期范围更新消息预览", results);
                preview.Get<DatePicker>("HomeSince").SelectedDate = SampleData.LastDate;
                Verify(!preview.Get<Button>("HomeExportButton").IsEnabled, "反向日期范围阻止示例导出", results);
                preview.Get<DatePicker>("HomeSince").SelectedDate = SampleData.FirstDate;
                preview.Get<TextBox>("HomeFolder").Text = output;
                Click(preview.Get<Button>("HomeExportButton"));
                string csv = Directory.GetFiles(output, "*.csv").Single();
                Verify(File.ReadAllText(csv).Contains("成员甲") && File.Exists(Path.ChangeExtension(csv, ".json"))
                    && !File.ReadAllText(csv).Contains("成员乙"), "CSV 和 JSON 只含所选日期的模拟消息", results);
                var format = preview.Get<ComboBox>("HomeFormat");
                foreach (int index in Enumerable.Range(1, 4)) {
                    format.SelectedIndex = index;
                    Click(preview.Get<Button>("HomeExportButton"));
                }
                Verify(Directory.GetFiles(output).Length == 6, "其余四种示例格式可导出", results);
                format.SelectedIndex = 0;

                preview.Get<ToggleButton>("DiagnosticsToggle").IsChecked = true;
                window.Width = 1080;
                window.UpdateLayout();
                Verify(preview.Get<Border>("DiagnosticsPanel").Visibility == Visibility.Visible
                    && preview.Get<Border>("DiagnosticsPanel").Width == 246, "窄窗口仍可展开运行记录", results);
                string imagePath = Path.Combine(output, "preview.png");
                Render(preview.Get<Grid>("LayoutRoot"), imagePath);
                Click(preview.Get<Button>("CloseDiagnosticsButton"));
                Verify(preview.Get<Border>("DiagnosticsPanel").Visibility == Visibility.Collapsed,
                    "运行记录可收起", results);

                var nav = preview.Get<StackPanel>("Navigation");
                var grid = preview.Get<DataGrid>("ResultsGrid");
                for (int index = 1; index < nav.Children.Count; index++) {
                    Click((Button)nav.Children[index]);
                    Click(preview.Get<Button>("RunButton"));
                    Verify(grid.Items.Count > 0 && GetResultDetail(preview) == Visibility.Visible,
                        "功能页可执行示例并显示详情 " + preview.Get<TextBlock>("PageTitle").Text, results);
                }
                Click(preview.Get<Button>("MoreFieldsButton"));
                Verify(preview.Get<WrapPanel>("ExtraFieldsPanel").Visibility == Visibility.Visible,
                    "高级筛选可展开", results);
                preview.Get<TabControl>("ResultTabs").SelectedIndex = 1;
                Verify(GetResultDetail(preview) == Visibility.Collapsed && preview.Get<TextBox>("RawBox").Text.Length > 0,
                    "原始结果切换为整栏显示", results);

                var dialog = preview.CreateAccountDialog();
                PlaceOffscreen(dialog);
                var accountList = (ListBox)dialog.FindName("AccountList");
                var alias = (TextBox)dialog.FindName("AccountAlias");
                alias.Text = "界面测试备注";
                Click((Button)dialog.FindName("SaveAccountAlias"));
                Verify(preview.Get<TextBlock>("AccountSourceText").Text == "界面测试备注",
                    "备注更新示例账号显示", results);
                accountList.SelectedIndex = 1;
                dialog.Dispatcher.BeginInvoke(DispatcherPriority.Background,
                    new Action(() => Click((Button)dialog.FindName("ApplyAccount"))));
                bool switched = dialog.ShowDialog() == true;
                Verify(switched && preview.Get<TextBlock>("AccountSourceText").Text == "读书小组（示例）"
                    && chats.Items.Cast<SampleChat>().Any(item => item.Display == "周末读书会"),
                    "切换示例账号更新会话列表", results);
                results.Add("界面截图 " + imagePath);
                results.Add("Windows 模拟界面冒烟测试通过");
                File.WriteAllLines(reportPath, results);
            } finally {
                window.Close();
            }
        }

        private static void PlaceOffscreen(Window window) {
            window.ShowInTaskbar = false;
            window.ShowActivated = false;
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = -10000;
            window.Top = -10000;
        }

        private static Visibility GetResultDetail(PreviewWindow preview) {
            return preview.Get<Border>("ResultDetail").Visibility;
        }

        private static void Click(Button button) {
            if (!button.IsEnabled) throw new InvalidOperationException("测试按钮不可用 " + button.Content);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }

        private static void Verify(bool condition, string description, List<string> results) {
            if (!condition) throw new InvalidOperationException("测试失败 " + description);
            results.Add("PASS " + description);
        }

        private static void Render(FrameworkElement view, string path) {
            view.UpdateLayout();
            var image = new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth),
                (int)Math.Ceiling(view.ActualHeight), 96, 96, PixelFormats.Pbgra32);
            image.Render(view);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using (var file = File.Create(path)) encoder.Save(file);
        }
    }
}
