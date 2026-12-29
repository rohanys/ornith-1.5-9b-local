using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OrnithLauncher
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool autoOpen = true;
            foreach (string a in args)
            {
                if (a == "--no-open") autoOpen = false;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(autoOpen));
        }
    }

    internal sealed class Profile
    {
        public string Label;
        public int Context;
        public string KvType;
        public int OpenCodeContext;
        public int OpenCodeInput;

        public override string ToString()
        {
            return Label;
        }
    }

    internal sealed class MainForm : Form
    {
        private const string LlamaDir = @"D:\llama-cpp";
        private const string ServerExe = @"D:\llama-cpp\llama-server.exe";
        private const string ModelPath = @"D:\AI_Models\Ornith-1.5-9B-CRACK-Q4_K_M.fixed.gguf";
        private const string OpenCodeExe = @"C:\Users\DELL\AppData\Local\Programs\ai.opencode.desktop\opencode-desktop.exe";
        private const string OpenCodeConfig = @"C:\Users\DELL\.config\opencode\opencode.json";
        private const string BaseUrl = "http://127.0.0.1:8080";
        private const string LogDir = @"D:\llama-cpp\logs";

        private readonly bool _autoOpenDefault;
        private ComboBox _profiles;
        private Label _status;
        private Label _detail;
        private ProgressBar _progress;
        private Button _startBtn;
        private Button _stopBtn;
        private Button _openCodeBtn;
        private Button _openUiBtn;
        private CheckBox _autoOpenCheck;
        private bool _busy;

        public MainForm(bool autoOpenDefault)
        {
            _autoOpenDefault = autoOpenDefault;
            BuildUi();
        }

        private void BuildUi()
        {
            Text = "Ornith Local - مشغل النموذج المحلي";
            ClientSize = new Size(560, 380);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);

            try
            {
                string iconPath = Path.Combine(LlamaDir, "favicon.ico");
                if (File.Exists(iconPath)) Icon = new Icon(iconPath);
            }
            catch { }

            Label title = new Label();
            title.Text = "Ornith 1.5 9B - تشغيل محلي (llama.cpp CUDA)";
            title.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(24, 34, 48);
            title.AutoSize = false;
            title.Location = new Point(20, 16);
            title.Size = new Size(520, 34);
            Controls.Add(title);

            Label sub = new Label();
            sub.Text = "RTX 4060 8GB | Flash Attention ON | كل الطبقات على GPU | KV مضغوط";
            sub.ForeColor = Color.FromArgb(95, 105, 118);
            sub.AutoSize = false;
            sub.Location = new Point(20, 52);
            sub.Size = new Size(520, 22);
            Controls.Add(sub);

            Label profileLabel = new Label();
            profileLabel.Text = "ملف السياق:";
            profileLabel.AutoSize = false;
            profileLabel.Location = new Point(20, 86);
            profileLabel.Size = new Size(520, 22);
            Controls.Add(profileLabel);

            _profiles = new ComboBox();
            _profiles.DropDownStyle = ComboBoxStyle.DropDownList;
            _profiles.Location = new Point(20, 110);
            _profiles.Size = new Size(520, 28);
            _profiles.Items.Add(new Profile
            {
                Label = "متوازن - 131,072 سياق (KV q4_0) - موصى به",
                Context = 131072,
                KvType = "q4_0",
                OpenCodeContext = 126976,
                OpenCodeInput = 122880
            });
            _profiles.Items.Add(new Profile
            {
                Label = "سريع - 65,536 سياق (KV q8_0)",
                Context = 65536,
                KvType = "q8_0",
                OpenCodeContext = 65536,
                OpenCodeInput = 65536
            });
            _profiles.SelectedIndex = 0;
            Controls.Add(_profiles);

            _startBtn = new Button();
            _startBtn.Text = "تشغيل السيرفر";
            _startBtn.Location = new Point(20, 152);
            _startBtn.Size = new Size(160, 40);
            _startBtn.Click += async delegate { await StartServerAsync(); };
            Controls.Add(_startBtn);

            _stopBtn = new Button();
            _stopBtn.Text = "إيقاف السيرفر";
            _stopBtn.Location = new Point(190, 152);
            _stopBtn.Size = new Size(160, 40);
            _stopBtn.Click += async delegate { await StopServerAsync(true); };
            Controls.Add(_stopBtn);

            _openCodeBtn = new Button();
            _openCodeBtn.Text = "فتح OpenCode";
            _openCodeBtn.Location = new Point(360, 152);
            _openCodeBtn.Size = new Size(180, 40);
            _openCodeBtn.Click += delegate { OpenExternal(OpenCodeExe, "لم يتم العثور على OpenCode Desktop."); };
            Controls.Add(_openCodeBtn);

            _openUiBtn = new Button();
            _openUiBtn.Text = "فتح واجهة المحادثة (8080)";
            _openUiBtn.Location = new Point(20, 202);
            _openUiBtn.Size = new Size(220, 36);
            _openUiBtn.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo(BaseUrl + "/") { UseShellExecute = true }); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "Ornith Local"); }
            };
            Controls.Add(_openUiBtn);

            _autoOpenCheck = new CheckBox();
            _autoOpenCheck.Text = "فتح OpenCode تلقائياً بعد الجاهزية";
            _autoOpenCheck.Checked = _autoOpenDefault;
            _autoOpenCheck.AutoSize = false;
            _autoOpenCheck.Location = new Point(250, 202);
            _autoOpenCheck.Size = new Size(290, 36);
            Controls.Add(_autoOpenCheck);

            _progress = new ProgressBar();
            _progress.Style = ProgressBarStyle.Marquee;
            _progress.MarqueeAnimationSpeed = 25;
            _progress.Location = new Point(20, 252);
            _progress.Size = new Size(520, 14);
            _progress.Visible = false;
            Controls.Add(_progress);

            _status = new Label();
            _status.Text = "جاهز.";
            _status.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            _status.ForeColor = Color.FromArgb(20, 80, 150);
            _status.AutoSize = false;
            _status.Location = new Point(20, 276);
            _status.Size = new Size(520, 24);
            Controls.Add(_status);

            _detail = new Label();
            _detail.Text = "اختر ملف السياق ثم اضغط تشغيل. السيرفر يبقى يعمل في الخلفية بعد إغلاق هذه النافذة.";
            _detail.ForeColor = Color.FromArgb(95, 105, 118);
            _detail.Font = new Font("Segoe UI", 9F);
            _detail.AutoSize = false;
            _detail.Location = new Point(20, 302);
            _detail.Size = new Size(520, 62);
            Controls.Add(_detail);
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (!_autoOpenDefault) _autoOpenCheck.Checked = false;
            await RefreshStateAsync();
            if (!await CheckHealthAsync())
            {
                await StartServerAsync();
            }
        }

        private Profile CurrentProfile
        {
            get { return (Profile)_profiles.SelectedItem; }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            _profiles.Enabled = !busy;
            _startBtn.Enabled = !busy;
            _stopBtn.Enabled = !busy;
            _openCodeBtn.Enabled = !busy;
            _openUiBtn.Enabled = !busy;
            _progress.Visible = busy;
        }

        private async Task RefreshStateAsync()
        {
            if (await CheckHealthAsync())
            {
                _status.Text = "السيرفر يعمل بالفعل على المنفذ 8080";
                _detail.Text = "يمكنك فتح OpenCode أو واجهة المحادثة مباشرة.";
            }
            else
            {
                _status.Text = "جاهز للتشغيل.";
            }
        }

        private async Task StartServerAsync()
        {
            if (_busy) return;
            SetBusy(true);
            string logPath = null;
            try
            {
                Profile p = CurrentProfile;
                UpdateOpenCodeConfig(p);
                _status.Text = "جاري إيقاف أي نسخة قديمة...";
                KillLlamaServers();
                await Task.Delay(400);

                Directory.CreateDirectory(LogDir);
                logPath = Path.Combine(LogDir, "server-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".log");

                string args = string.Format(
                    "-m \"{0}\" --host 127.0.0.1 --port 8080 -ngl 99 -fa on -np 1 -c {1} -ctk {2} -ctv {2} --reasoning-format deepseek --reasoning-budget -1 --temp 0.6 --top-p 0.95 --top-k 20 --min-p 0.0 --presence-penalty 1.5 --frequency-penalty 0.0 --repeat-penalty 1.0 --repeat-last-n 512 --path \"{3}\" --alias ornith-1.5-9b",
                    ModelPath, p.Context, p.KvType, LlamaDir);
                string cmdArgs = string.Format("/c \"\"{0}\" {1} > \"{2}\" 2>&1\"", ServerExe, args, logPath);

                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", cmdArgs);
                psi.WorkingDirectory = LlamaDir;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                Process.Start(psi);

                _status.Text = "جاري تحميل النموذج...";
                _detail.Text = string.Format("السياق {0:N0} | KV {1} | OpenCode limit {2:N0} | انتظر 15-30 ثانية...", p.Context, p.KvType, p.OpenCodeContext);

                bool ready = await WaitForHealthAsync(180000);
                if (ready)
                {
                    _status.Text = string.Format("جاهز - السياق {0:N0} على المنفذ 8080", p.Context);
                    _detail.Text = string.Format("السجل: {0} | OpenCode limit: {1:N0}. إن كان OpenCode مفتوحاً فأعد تشغيله لتحديث حد السياق.", logPath, p.OpenCodeContext);
                    if (_autoOpenCheck.Checked)
                    {
                        OpenExternal(OpenCodeExe, "السيرفر جاهز، لكن لم يتم العثور على OpenCode Desktop.");
                    }
                }
                else
                {
                    _status.Text = "انتهت المهلة ولم يصبح السيرفر جاهزاً.";
                    _detail.Text = "راجع السجل: " + logPath;
                    string tail = ReadLogTail(logPath, 900);
                    if (tail.Length > 0)
                    {
                        MessageBox.Show(this, "فشل تشغيل السيرفر.\n\nآخر السطور:\n" + tail, "Ornith Local");
                    }
                }
            }
            catch (Exception ex)
            {
                _status.Text = "خطأ أثناء التشغيل.";
                _detail.Text = ex.Message;
                MessageBox.Show(this, ex.Message, "Ornith Local", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async Task StopServerAsync(bool notify)
        {
            if (_busy) return;
            SetBusy(true);
            try
            {
                KillLlamaServers();
                await Task.Delay(500);
                _status.Text = "تم إيقاف السيرفر.";
                _detail.Text = "لم يعد المنفذ 8080 يستخدم.";
                if (notify) { }
            }
            finally
            {
                SetBusy(false);
            }
        }

        private static void KillLlamaServers()
        {
            try
            {
                foreach (Process proc in Process.GetProcessesByName("llama-server"))
                {
                    try { proc.Kill(); }
                    catch { }
                }
            }
            catch { }
        }

        private static async Task<bool> WaitForHealthAsync(int timeoutMs)
        {
            Stopwatch sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                if (await CheckHealthAsync()) return true;
                await Task.Delay(800);
            }
            return false;
        }

        private static async Task<bool> CheckHealthAsync()
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(BaseUrl + "/health");
                req.Method = "GET";
                req.Timeout = 1500;
                req.ReadWriteTimeout = 1500;
                using (HttpWebResponse resp = (HttpWebResponse)await req.GetResponseAsync())
                {
                    if ((int)resp.StatusCode != 200) return false;
                    using (StreamReader sr = new StreamReader(resp.GetResponseStream()))
                    {
                        string body = await sr.ReadToEndAsync();
                        return body.IndexOf("ok", StringComparison.OrdinalIgnoreCase) >= 0
                            || body.IndexOf("ready", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        private static void UpdateOpenCodeConfig(Profile p)
        {
            try
            {
                if (!File.Exists(OpenCodeConfig)) return;
                string text = File.ReadAllText(OpenCodeConfig, Encoding.UTF8);
                string pattern = "(?s)(\"llamacpp\"\\s*:\\s*\\{.*?\"limit\"\\s*:\\s*\\{\\s*\"context\"\\s*:\\s*)\\d+(\\s*,\\s*\"input\"\\s*:\\s*)\\d+(\\s*,\\s*\"output\"\\s*:\\s*)\\d+";
                Regex rx = new Regex(pattern);
                if (!rx.IsMatch(text)) return;
                string updated = rx.Replace(text, delegate(Match m)
                {
                    return m.Groups[1].Value + p.OpenCodeContext
                        + m.Groups[2].Value + p.OpenCodeInput
                        + m.Groups[3].Value + "4096";
                }, 1);
                if (updated != text)
                {
                    string backup = OpenCodeConfig + ".bak-before-launcher";
                    if (!File.Exists(backup)) File.Copy(OpenCodeConfig, backup);
                    File.WriteAllText(OpenCodeConfig, updated, new UTF8Encoding(false));
                }
            }
            catch { }
        }

        private void OpenExternal(string exePath, string missingMessage)
        {
            try
            {
                if (File.Exists(exePath))
                {
                    ProcessStartInfo psi = new ProcessStartInfo(exePath);
                    psi.WorkingDirectory = Path.GetDirectoryName(exePath);
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
                else
                {
                    MessageBox.Show(this, missingMessage, "Ornith Local");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ornith Local");
            }
        }

        private static string ReadLogTail(string path, int maxChars)
        {
            try
            {
                if (!File.Exists(path)) return "";
                string text = File.ReadAllText(path);
                if (text.Length <= maxChars) return text;
                return text.Substring(text.Length - maxChars);
            }
            catch { return ""; }
        }
    }
}
