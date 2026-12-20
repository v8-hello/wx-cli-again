using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace WxChatExporter {
    internal static class WorkbenchLayout {
        private const double CompactWidth = 1200;
        private const double MinimumFieldSlot = 137;
        private const double MaximumFieldSlot = 192;

        internal static void ResizeFields(ScrollViewer viewport, params WrapPanel[] sections) {
            double availableWidth = viewport.ActualWidth - SystemParameters.VerticalScrollBarWidth;
            if (availableWidth < 270) return;

            int columnCount = Math.Max(2, Math.Min(6, (int)(availableWidth / MinimumFieldSlot)));
            double slotWidth = Math.Min(MaximumFieldSlot, Math.Floor(availableWidth / columnCount));
            foreach (WrapPanel section in sections) {
                foreach (StackPanel field in section.Children) {
                    if (field.Tag is int) {
                        field.Width = slotWidth * (int)field.Tag - field.Margin.Right;
                    } else {
                        // A group of date fields wraps as a unit.
                        foreach (StackPanel date in field.Children)
                            date.Width = slotWidth - date.Margin.Right;
                    }
                }
            }
        }

        internal static void ResizeWorkspace(Window window) {
            bool compact = IsCompact(window);
            bool diagnosticsOpen = DiagnosticsOpen(window);
            var diagnostics = (Border)window.FindName("DiagnosticsPanel");
            var chatColumn = (ColumnDefinition)window.FindName("HomeChatsColumn");
            diagnostics.Width = compact ? 246 : 286;
            chatColumn.Width = new GridLength(diagnosticsOpen ? (compact ? 188 : 210) : 256);
            UpdateResultDetail(window);
        }

        internal static void UpdateResultDetail(Window window) {
            var tabs = (TabControl)window.FindName("ResultTabs");
            var results = (DataGrid)window.FindName("ResultsGrid");
            bool show = ReferenceEquals(tabs.SelectedItem, window.FindName("DataTab"))
                && results.SelectedItem != null;

            var column = (ColumnDefinition)window.FindName("ResultDetailColumn");
            var detail = (Border)window.FindName("ResultDetail");
            var splitter = (GridSplitter)window.FindName("ResultSplitter");
            double maxWidth = DiagnosticsOpen(window) && IsCompact(window) ? 190 : 320;
            Visibility visibility = show ? Visibility.Visible : Visibility.Collapsed;
            column.MaxWidth = show ? maxWidth : 0;
            detail.Visibility = visibility;
            splitter.Visibility = visibility;
        }

        private static bool IsCompact(Window window) {
            double width = window.ActualWidth > 0 ? window.ActualWidth : window.Width;
            return width < CompactWidth;
        }

        private static bool DiagnosticsOpen(Window window) {
            var toggle = (ToggleButton)window.FindName("DiagnosticsToggle");
            return toggle.IsChecked == true;
        }
    }
}
