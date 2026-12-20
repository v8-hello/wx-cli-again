using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Markup;

namespace WxChatExporter {
    internal static class PreviewApp {
        [STAThread]
        public static int Main(string[] args) {
            bool smokeTest = args.Length == 2 && args[0] == "--smoke-test";
            try {
                var culture = (CultureInfo)CultureInfo.GetCultureInfo("zh-CN").Clone();
                culture.DateTimeFormat.ShortDatePattern = "yyyy-MM-dd";
                Thread.CurrentThread.CurrentCulture = culture;
                var app = new Application();
                var preview = new PreviewWindow();
                if (smokeTest) {
                    PreviewSmokeTest.Run(preview, args[1]);
                    return 0;
                }
                return app.Run(preview.View);
            } catch (Exception error) {
                if (smokeTest) File.WriteAllText(args[1], error.ToString());
                else MessageBox.Show(error.Message, "Windows 界面预览", MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }

        internal static Window LoadView(string resourceName) {
            using (var stream = typeof(PreviewApp).Assembly.GetManifestResourceStream(resourceName)) {
                if (stream == null) throw new InvalidOperationException("缺少界面资源 " + resourceName);
                return (Window)XamlReader.Load(stream);
            }
        }
    }
}
