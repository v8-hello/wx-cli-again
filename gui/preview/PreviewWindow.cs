using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace WxChatExporter {
    internal sealed class PreviewWindow {
        private static readonly string[] Pages = {
            "聊天导出", "消息", "通讯录", "内容", "高级导出", "媒体", "维护"
        };
        private static readonly string[] Icons = {
            "\uE80F", "\uE8BD", "\uE77B", "\uE8F1", "\uE896", "\uEB9F", "\uE713"
        };
        private static readonly string[][] Actions = {
            new string[0], new[] { "最近会话", "搜索消息" }, new[] { "联系人", "群成员" },
            new[] { "收藏", "朋友圈" }, new[] { "导出示例聊天" }, new[] { "图片附件", "语音附件" },
            new[] { "预览自检", "界面日志" }
        };
        private readonly SampleAccount[] accounts = {
            new SampleAccount { DefaultName = "设计团队（示例）" },
            new SampleAccount { DefaultName = "读书小组（示例）" }
        };
        private readonly List<Button> navigation = new List<Button>();
        private readonly JavaScriptSerializer json = new JavaScriptSerializer();
        private List<SampleChat> chats;
        private List<SampleRow> results = new List<SampleRow>();
        private SampleChat chat;
        private int accountIndex;
        private int page;
        private string exportedFile;
        private TextBox query;
        private TextBox resultLimit;
        internal Window View { get; private set; }

        internal PreviewWindow() {
            View = PreviewApp.LoadView("MainWindow.xaml");
            View.Title = "wx · Windows 界面预览（模拟数据）";
            Get<TextBlock>("LocalBadge").Text = "●  模拟数据";
            Get<TextBlock>("LogPathText").Text = "运行记录保留在本次预览会话。";
            BuildNavigation();
            BindDiagnostics();
            BindHome();
            BindResults();
            Click("SwitchAccountButton", () => CreateAccountDialog().ShowDialog());
            Click("InitButton", LoadSamples);
            Get<Button>("InitButton").Content = "重载示例";
            LoadSamples();
            Navigate(0);
        }

        internal T Get<T>(string name) where T : class {
            var element = View.FindName(name) as T;
            if (element == null) throw new InvalidOperationException("预览界面缺少控件 " + name);
            return element;
        }

        private void Click(string name, Action action) {
            Get<Button>(name).Click += (sender, args) => {
                try { action(); }
                catch (IOException error) { Status("操作失败 " + error.Message); }
                catch (UnauthorizedAccessException error) { Status("无法访问示例保存位置 " + error.Message); }
                catch (ArgumentException error) { Status(error.Message); }
            };
        }

        private void BuildNavigation() {
            var panel = Get<StackPanel>("Navigation");
            for (int i = 0; i < Pages.Length; i++) {
                int index = i;
                var content = new StackPanel { Orientation = Orientation.Horizontal };
                content.Children.Add(new TextBlock { Text = Icons[i], Width = 28, FontFamily = new FontFamily("Segoe MDL2 Assets") });
                content.Children.Add(new TextBlock { Text = Pages[i] });
                var button = new Button { Content = content, HorizontalContentAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 4) };
                System.Windows.Automation.AutomationProperties.SetName(button, Pages[i]);
                button.Click += (sender, args) => Navigate(index);
                panel.Children.Add(button);
                navigation.Add(button);
            }
        }

        internal void Navigate(int index) {
            page = index;
            for (int i = 0; i < navigation.Count; i++) {
                navigation[i].Background = i == index ? Brushes.Honeydew : Brushes.Transparent;
                navigation[i].Foreground = i == index ? Brushes.DarkGreen : Brushes.WhiteSmoke;
            }
            Get<TextBlock>("Breadcrumb").Text = "模拟数据 / " + Pages[index];
            Get<TextBlock>("PageTitle").Text = Pages[index];
            Get<TextBlock>("PageSubtitle").Text = index == 0 ? "选择会话，按日期和格式导出示例消息。"
                : index == 4 ? "输入会话名称可指定导出对象。格式、日期和保存位置在首页设置。"
                : "使用内置示例体验筛选、查询和记录详情。";
            Get<Grid>("HomePage").Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            Get<Grid>("WorkPage").Visibility = index == 0 ? Visibility.Collapsed : Visibility.Visible;
            if (index != 0) {
                var actionBox = Get<ComboBox>("ActionBox");
                actionBox.ItemsSource = Actions[index];
                actionBox.SelectedIndex = 0;
                query.Clear();
                Get<Button>("RunButton").Content = index == 4 ? "导出示例  →" : "运行示例  →";
                ResetResults();
            }
            Status("已打开" + Pages[index] + "预览。");
        }

        private void BindDiagnostics() {
            var toggle = Get<ToggleButton>("DiagnosticsToggle");
            toggle.Checked += (sender, args) => WorkbenchLayout.ResizeWorkspace(View);
            toggle.Unchecked += (sender, args) => WorkbenchLayout.ResizeWorkspace(View);
            View.SizeChanged += (sender, args) => WorkbenchLayout.ResizeWorkspace(View);
            Click("CloseDiagnosticsButton", () => toggle.IsChecked = false);
            Click("CopyLogButton", () => Clipboard.SetText(Get<TextBox>("LogBox").Text));
            Get<Button>("OpenLogButton").Content = "查看本次记录";
            Click("OpenLogButton", () => ShowText("模拟运行记录", Get<TextBox>("LogBox").Text));
            Get<Button>("OpenLogFolderButton").Visibility = Visibility.Collapsed;
            WorkbenchLayout.ResizeWorkspace(View);
        }

        private void BindHome() {
            Get<TextBox>("HomeFolder").Text = Path.Combine(Path.GetTempPath(), "WxLayoutPreview", "exports");
            Get<DatePicker>("HomeSince").SelectedDate = SampleData.FirstDate;
            Get<DatePicker>("HomeUntil").SelectedDate = SampleData.LastDate;
            Get<TextBox>("HomeSearch").TextChanged += (sender, args) => FilterChats();
            Get<ComboBox>("HomeKind").SelectionChanged += (sender, args) => FilterChats();
            Get<ListBox>("HomeChatList").SelectionChanged += (sender, args) => {
                chat = Get<ListBox>("HomeChatList").SelectedItem as SampleChat;
                UpdateMessages();
            };
            var dates = Get<CheckBox>("HomeUseDates");
            dates.Checked += (sender, args) => UpdateMessages();
            dates.Unchecked += (sender, args) => UpdateMessages();
            Get<DatePicker>("HomeSince").SelectedDateChanged += (sender, args) => UpdateMessages();
            Get<DatePicker>("HomeUntil").SelectedDateChanged += (sender, args) => UpdateMessages();
            Get<ComboBox>("HomeFormat").SelectionChanged += (sender, args) => UpdateMessages();
            Click("HomeRefreshButton", () => { FilterChats(); Status("已刷新示例会话。"); });
            Click("HomeBrowseButton", () => {
                using (var dialog = new Forms.FolderBrowserDialog { Description = "选择示例导出文件夹" }) {
                    if (dialog.ShowDialog() == Forms.DialogResult.OK) Get<TextBox>("HomeFolder").Text = dialog.SelectedPath;
                }
            });
            Click("HomeExportButton", () => {
                if (chat == null || !DatesValid()) return;
                exportedFile = Export(chat, VisibleMessages(chat));
                Get<TextBlock>("HomeSuccessText").Text = "示例文件已生成\n" + exportedFile;
                Get<Border>("HomeSuccess").Visibility = Visibility.Visible;
            });
            Get<Button>("HomeOpenFileButton").Content = "查看示例文件";
            Get<Button>("HomeOpenFolderButton").Content = "复制保存位置";
            Click("HomeOpenFileButton", () => ShowText("示例导出", File.ReadAllText(exportedFile)));
            Click("HomeOpenFolderButton", () => Clipboard.SetText(Path.GetDirectoryName(exportedFile)));
        }

        private void LoadSamples() {
            chats = SampleData.Chats(accountIndex);
            Get<TextBlock>("AccountSourceText").Text = accounts[accountIndex].Name;
            Get<TextBox>("HomeSearch").Clear();
            Get<Border>("HomeSuccess").Visibility = Visibility.Collapsed;
            FilterChats();
            if (page != 0) ResetResults();
            Status("已载入程序内置的示例会话。");
        }

        private void FilterChats() {
            int kind = Get<ComboBox>("HomeKind").SelectedIndex;
            string term = Get<TextBox>("HomeSearch").Text.Trim();
            var visible = chats.Where(item => (kind == 2 || item.Kind == (kind == 1 ? "私聊" : "群聊"))
                && Matches(item.Display, term)).ToList();
            var list = Get<ListBox>("HomeChatList");
            var previous = chat;
            list.ItemsSource = visible;
            list.SelectedItem = visible.Contains(previous) ? previous : visible.FirstOrDefault();
            Get<TextBlock>("HomeChatCount").Text = visible.Count + " 个";
            Get<StackPanel>("HomeListEmpty").Visibility = visible.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            Get<TextBlock>("HomeListEmptyTitle").Text = "没有匹配的示例会话";
            Get<TextBlock>("HomeListEmptyHint").Text = "尝试更换搜索词或会话类型。";
            UpdateMessages();
        }

        private bool DatesValid() {
            var since = Get<DatePicker>("HomeSince").SelectedDate;
            var until = Get<DatePicker>("HomeUntil").SelectedDate;
            return Get<CheckBox>("HomeUseDates").IsChecked != true
                || (since.HasValue && until.HasValue && since.Value.Date <= until.Value.Date);
        }

        private List<SampleMessage> VisibleMessages(SampleChat selected) {
            if (selected == null || !DatesValid()) return new List<SampleMessage>();
            if (Get<CheckBox>("HomeUseDates").IsChecked != true) return selected.Messages;
            var since = Get<DatePicker>("HomeSince").SelectedDate.Value.Date;
            var until = Get<DatePicker>("HomeUntil").SelectedDate.Value.Date;
            return selected.Messages.Where(message => message.Date.Date >= since && message.Date.Date <= until).ToList();
        }

        private void UpdateMessages() {
            bool filterDates = Get<CheckBox>("HomeUseDates").IsChecked == true;
            bool validDates = DatesValid();
            var messages = VisibleMessages(chat);
            Get<Grid>("HomeDatesPanel").Visibility = filterDates ? Visibility.Visible : Visibility.Collapsed;
            Get<TextBlock>("HomeChatTitle").Text = chat == null ? "选择示例会话" : chat.Display;
            Get<TextBlock>("HomePreviewHint").Text = validDates ? messages.Count + " 条示例消息" : "请选择有效的起止日期。";
            Get<ListBox>("HomePreviewList").ItemsSource = messages;
            Get<StackPanel>("HomePreviewEmpty").Visibility = messages.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            Get<TextBlock>("HomePreviewEmptyText").Text = "当前条件下没有示例消息";
            Get<TextBlock>("HomeExportScope").Text = filterDates ? "导出所选日期的示例消息" : "导出全部示例消息";
            Get<Button>("HomeExportButton").IsEnabled = chat != null && validDates;
            Get<Button>("HomeExportButton").Content = "导出示例  →";
            Get<Border>("HomeSuccess").Visibility = Visibility.Collapsed;
        }

        private string Export(SampleChat selected, IEnumerable<SampleMessage> messages) {
            string path = SampleData.Export(Get<TextBox>("HomeFolder").Text.Trim(),
                Get<ComboBox>("HomeFormat").SelectedIndex, messages);
            Status("已导出「" + selected.Display + "」的示例文件。");
            return path;
        }

        internal Window CreateAccountDialog() {
            var dialog = PreviewApp.LoadView("AccountDialog.xaml");
            dialog.Title = "示例账号 · 切换与备注";
            dialog.Resources = View.Resources;
            if (View.IsLoaded) dialog.Owner = View;
            var list = (ListBox)dialog.FindName("AccountList");
            var alias = (TextBox)dialog.FindName("AccountAlias");
            var save = (Button)dialog.FindName("SaveAccountAlias");
            var apply = (Button)dialog.FindName("ApplyAccount");
            ((Button)dialog.FindName("BrowseAccountFolder")).Visibility = Visibility.Collapsed;
            apply.Content = "切换示例账号";
            list.ItemsSource = accounts;
            list.SelectionChanged += (sender, args) => {
                var selected = list.SelectedItem as SampleAccount;
                alias.Text = selected == null ? "" : selected.Alias;
                alias.IsEnabled = save.IsEnabled = apply.IsEnabled = selected != null;
            };
            save.Click += (sender, args) => {
                var selected = list.SelectedItem as SampleAccount;
                if (selected == null) return;
                selected.Alias = alias.Text.Trim();
                list.Items.Refresh();
                if (ReferenceEquals(selected, accounts[accountIndex])) Get<TextBlock>("AccountSourceText").Text = selected.Name;
                ((TextBlock)dialog.FindName("AccountAliasHint")).Text = "备注已保存到本次预览会话。";
            };
            alias.KeyDown += (sender, args) => {
                if (args.Key != Key.Enter || !save.IsEnabled) return;
                args.Handled = true;
                save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            };
            apply.Click += (sender, args) => {
                if (list.SelectedIndex < 0) return;
                accountIndex = list.SelectedIndex;
                LoadSamples();
                dialog.DialogResult = true;
            };
            list.SelectedIndex = accountIndex;
            return dialog;
        }

        private void BindResults() {
            var fields = Get<WrapPanel>("FieldsPanel");
            var extra = Get<WrapPanel>("ExtraFieldsPanel");
            query = AddField(fields, "筛选关键词", "");
            resultLimit = AddField(extra, "最多显示条数", "20");
            var fieldScroll = Get<ScrollViewer>("WorkFieldsScroll");
            fieldScroll.SizeChanged += (sender, args) => WorkbenchLayout.ResizeFields(fieldScroll, fields, extra);
            Get<ComboBox>("ActionBox").SelectionChanged += (sender, args) => ResetResults();
            var grid = Get<DataGrid>("ResultsGrid");
            grid.Columns.Add(new DataGridTextColumn { Header = "名称", Binding = new Binding("Title"), Width = 160 });
            grid.Columns.Add(new DataGridTextColumn { Header = "内容", Binding = new Binding("Detail"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            grid.Columns.Add(new DataGridTextColumn { Header = "类型", Binding = new Binding("Category"), Width = 90 });
            grid.SelectionChanged += (sender, args) => ShowDetail();
            var tabs = Get<TabControl>("ResultTabs");
            tabs.SelectionChanged += (sender, args) => {
                if (args.Source == tabs) WorkbenchLayout.UpdateResultDetail(View);
            };
            Get<TextBox>("ResultFilter").TextChanged += (sender, args) => ShowFilteredResults();
            Click("MoreFieldsButton", () => {
                bool expand = extra.Visibility != Visibility.Visible;
                extra.Visibility = expand ? Visibility.Visible : Visibility.Collapsed;
                Get<Button>("MoreFieldsButton").Content = expand ? "收起筛选" : "更多筛选";
            });
            Get<Button>("LoadButton").Visibility = Visibility.Collapsed;
            Click("RunButton", RunExample);
            Click("SaveButton", () => {
                var dialog = new SaveFileDialog { FileName = "layout-preview-results.json", Filter = "JSON 文件|*.json" };
                if (dialog.ShowDialog(View) != true) return;
                File.WriteAllText(dialog.FileName, Get<TextBox>("RawBox").Text);
                Status("已保存示例结果。");
            });
        }

        private static TextBox AddField(WrapPanel section, string label, string value) {
            var field = new StackPanel { Tag = 1, Width = 172, Margin = new Thickness(0, 0, 10, 8) };
            field.Children.Add(new TextBlock { Text = label, FontSize = 11, Margin = new Thickness(0, 0, 0, 4) });
            var input = new TextBox { Text = value, Height = 32 };
            System.Windows.Automation.AutomationProperties.SetName(input, label);
            field.Children.Add(input);
            section.Children.Add(field);
            return input;
        }

        private void ResetResults() {
            results.Clear();
            Get<TextBox>("RawBox").Clear();
            Get<TextBox>("ResultFilter").Clear();
            Get<StackPanel>("SummaryPanel").Children.Clear();
            Get<TabControl>("ResultTabs").SelectedItem = Get<TabItem>("DataTab");
            Get<WrapPanel>("ExtraFieldsPanel").Visibility = Visibility.Collapsed;
            Get<Button>("MoreFieldsButton").Content = "更多筛选";
            Get<Button>("SaveButton").IsEnabled = false;
            ShowFilteredResults();
            Get<TextBlock>("ResultCount").Text = "尚未执行";
        }

        private void RunExample() {
            string action = Get<ComboBox>("ActionBox").SelectedItem as string;
            string term = query.Text.Trim();
            if (page == 4) {
                ShowResults(new List<SampleRow> { ExportRow(term) }, action);
                return;
            }
            int limit;
            if (!int.TryParse(resultLimit.Text, NumberStyles.None, CultureInfo.InvariantCulture, out limit) || limit < 1) {
                throw new ArgumentException("最多显示条数必须为正整数。");
            }
            ShowResults(ExampleRows(action).Where(row => Matches(row.Title + " " + row.Detail, term))
                .Take(limit).ToList(), action);
        }

        private SampleRow ExportRow(string term) {
            var selected = term.Length == 0 ? (chat ?? chats.First()) : chats.SingleOrDefault(item => item.Display == term);
            if (selected == null) throw new ArgumentException("未找到该示例会话，请输入完整会话名称。");
            if (!DatesValid()) throw new ArgumentException("请先在首页设置有效的起止日期。");
            return Row("示例文件已生成", Export(selected, VisibleMessages(selected)), "导出");
        }

        private void ShowResults(List<SampleRow> rows, string action) {
            results = rows;
            Get<TextBox>("RawBox").Text = json.Serialize(results);
            var summary = Get<StackPanel>("SummaryPanel");
            summary.Children.Clear();
            summary.Children.Add(new TextBlock { Text = "来源  程序内置样例" });
            summary.Children.Add(new TextBlock { Text = "记录  " + results.Count });
            Get<Button>("SaveButton").IsEnabled = results.Count > 0;
            ShowFilteredResults();
            Status("已完成「" + action + "」的示例操作。");
        }

        private IEnumerable<SampleRow> ExampleRows(string action) {
            switch (page) {
                case 1:
                    if (action == "搜索消息")
                        return chats.SelectMany(item => item.Messages.Select(message => Row(item.Display, message.Content, message.Time)));
                    return chats.Select(item => Row(item.Display, item.Messages.Last().Content, item.Kind));
                case 2:
                    return new[] { Row("成员甲", "设计组", "成员"), Row("成员乙", "测试组", "成员") };
                case 3:
                    return new[] { Row("项目笔记", "本周交付与评审安排。", action), Row("周末阅读", "读书会安排与书单。", action) };
                case 5:
                    return new[] { Row(action == "语音附件" ? "示例录音.silk" : "示例图片.png", "用于展示附件列表的样例条目。", action) };
                default:
                    return action == "界面日志"
                        ? new[] { Row("本次预览", Get<TextBox>("LogBox").Text, "日志") }
                        : new[] { Row("窗口资源", "主窗口与账号备注窗口可加载。", "正常"), Row("样例数据", "输入来自程序内置示例。", "正常") };
            }
        }

        private static SampleRow Row(string title, string detail, string category) {
            return new SampleRow { Title = title, Detail = detail, Category = category };
        }

        private void ShowFilteredResults() {
            string term = Get<TextBox>("ResultFilter").Text.Trim();
            var visible = results.Where(row => Matches(row.Title + " " + row.Detail + " " + row.Category, term)).ToList();
            var grid = Get<DataGrid>("ResultsGrid");
            grid.ItemsSource = visible;
            grid.Visibility = visible.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            Get<StackPanel>("EmptyState").Visibility = visible.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            Get<TextBlock>("ResultCount").Text = visible.Count + " / " + results.Count + " 条";
            if (visible.Count > 0) grid.SelectedIndex = 0;
            else WorkbenchLayout.UpdateResultDetail(View);
        }

        private void ShowDetail() {
            var detail = Get<StackPanel>("DetailPanel");
            detail.Children.Clear();
            var selected = Get<DataGrid>("ResultsGrid").SelectedItem as SampleRow;
            if (selected != null) {
                detail.Children.Add(new TextBlock { Text = selected.Title, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
                detail.Children.Add(new TextBlock { Text = selected.Detail, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
            }
            WorkbenchLayout.UpdateResultDetail(View);
        }

        private void ShowText(string title, string text) {
            var dialog = new Window { Title = title, Owner = View, Width = 680, Height = 460, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            dialog.Content = new TextBox { Text = text, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            dialog.ShowDialog();
        }

        private void Status(string message) {
            Get<TextBlock>("StatusText").Text = message;
            var log = Get<TextBox>("LogBox");
            log.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message + Environment.NewLine);
            log.ScrollToEnd();
        }

        private static bool Matches(string text, string term) {
            return text.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
