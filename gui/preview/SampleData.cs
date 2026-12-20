using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace WxChatExporter {
    internal sealed class SampleAccount {
        public string DefaultName { get; set; }
        public string Alias { get; set; }
        public string Name { get { return string.IsNullOrWhiteSpace(Alias) ? DefaultName : Alias; } }
        public string IdentityHint { get { return "本次会话的模拟账号"; } }
        public string Path { get { return "程序内置样例"; } }
    }

    internal sealed class SampleChat {
        public string Display { get; set; }
        public string Kind { get; set; }
        public string Monogram { get { return Display.Substring(0, 1); } }
        public string CompactIdentity { get { return Kind; } }
        public string Subtitle { get { return Kind + " · 示例会话"; } }
        public List<SampleMessage> Messages { get; set; }
        public override string ToString() { return Display; }
    }

    internal sealed class SampleMessage {
        public DateTime Date { get; set; }
        public string Sender { get; set; }
        public string Content { get; set; }
        public string Time { get { return Date.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture); } }
        public string Heading { get { return Time + "  " + Sender; } }
    }

    internal sealed class SampleRow {
        public string Title { get; set; }
        public string Detail { get; set; }
        public string Category { get; set; }
    }

    internal static class SampleData {
        internal static readonly DateTime FirstDate = new DateTime(2026, 1, 12);
        internal static readonly DateTime LastDate = FirstDate.AddDays(2);

        internal static List<SampleChat> Chats(int accountIndex) {
            if (accountIndex == 1) {
                return new List<SampleChat> {
                    Chat("周末读书会", "群聊", "整理念想和阅读笔记。", "周六见。"),
                    Chat("城市徒步", "群聊", "路线已经确认，集合点在东门。", "请带上饮水。")
                };
            }
            return new List<SampleChat> {
                Chat("产品设计讨论", "群聊", "欢迎使用模拟工作台。这里可以预览消息、调整日期并生成示例文件。", "本周设计稿已经更新，下一步是对齐导出设置。"),
                Chat("交付进度", "群聊", "周三整理交付清单。", "测试报告已就绪。"),
                Chat("示例成员", "私聊", "我来整理今天的会议记录。", "收到，下午一起看。")
            };
        }

        private static SampleChat Chat(string title, string kind, string first, string second) {
            return new SampleChat {
                Display = title,
                Kind = kind,
                Messages = new List<SampleMessage> {
                    new SampleMessage { Date = FirstDate.AddHours(9), Sender = "成员甲", Content = first },
                    new SampleMessage { Date = LastDate.AddHours(14), Sender = "成员乙", Content = second }
                }
            };
        }

        internal static string Export(string folder, int format, IEnumerable<SampleMessage> messages) {
            if (!Path.IsPathRooted(folder)) throw new ArgumentException("请选择一个绝对路径作为示例保存位置。");
            var extensions = new[] { ".csv", ".txt", ".md", ".json", ".yaml" };
            if (format < 0 || format >= extensions.Length) throw new ArgumentException("请选择示例导出格式。");
            var rows = messages.Select(message => new {
                time = message.Time, sender = message.Sender, content = message.Content
            }).ToArray();
            var json = new JavaScriptSerializer();
            string path = Path.Combine(folder, "layout-preview-" + Guid.NewGuid().ToString("N") + extensions[format]);
            string body;
            switch (format) {
                case 0:
                    body = "时间,发送者,内容\r\n" + string.Join("\r\n", rows.Select(row =>
                        string.Join(",", new[] { Csv(row.time), Csv(row.sender), Csv(row.content) })));
                    break;
                case 1:
                    body = string.Join("\r\n", rows.Select(row => row.time + " " + row.sender + "  " + row.content));
                    break;
                case 2:
                    body = "# 模拟聊天记录\r\n\r\n" + string.Join("\r\n", rows.Select(row =>
                        "- " + row.time + " **" + row.sender + "** " + row.content));
                    break;
                case 3:
                    body = json.Serialize(rows);
                    break;
                default:
                    body = rows.Length == 0 ? "[]\r\n" : string.Join("\r\n", rows.Select(row =>
                        "- time: " + json.Serialize(row.time) + "\r\n  sender: " + json.Serialize(row.sender)
                        + "\r\n  content: " + json.Serialize(row.content)));
                    break;
            }
            Directory.CreateDirectory(folder);
            WriteNew(path, body);
            if (format == 0) {
                try { WriteNew(Path.ChangeExtension(path, ".json"), json.Serialize(rows)); }
                catch { File.Delete(path); throw; }
            }
            return path;
        }

        private static void WriteNew(string path, string value) {
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(true)))
                writer.Write(value);
        }

        private static string Csv(string value) {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
