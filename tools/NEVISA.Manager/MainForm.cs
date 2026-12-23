using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace NEVISA.Manager
{
    internal sealed class MainForm : Form
    {
        private const string Repo = "mohamadm810/PersianProofreader";
        private const string AddinKey = @"Software\Microsoft\Office\Word\Addins\PersianProofreader.AddIn";
        private readonly Label statusValue;
        private readonly Label versionValue;
        private readonly Label message;
        private readonly Button installButton;
        private readonly Button updateButton;
        private readonly Button removeButton;
        private readonly Button refreshButton;
        private readonly Button offlineUpdateButton;
        private readonly string workRoot = Path.Combine(Path.GetTempPath(), "NEVISA-Manager");

        internal MainForm()
        {
            Text = "مدیریت نویسا | NEVISA";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(720, 520);
            MinimumSize = new Size(680, 470);
            BackColor = Color.FromArgb(245, 247, 250);
            Font = new Font("Segoe UI", 10F);
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Icon = SystemIcons.Application;

            var header = new Panel { Dock = DockStyle.Top, Height = 126, BackColor = Color.FromArgb(11, 45, 107), Padding = new Padding(30, 18, 30, 12) };
            Controls.Add(header);
            var brandIcon = new PictureBox
            {
                Location = new Point(28, 22), Size = new Size(72, 72),
                SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent
            };
            brandIcon.Image = LoadBrandImage("NEVISA.Manager.Assets.nevisa-icon-128.png");
            brandIcon.Disposed += (sender, args) => { if (brandIcon.Image != null) brandIcon.Image.Dispose(); };
            header.Controls.Add(brandIcon);

            var brandWordmark = new PictureBox
            {
                Location = new Point(108, 30), Size = new Size(150, 64),
                SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent
            };
            brandWordmark.Image = LoadBrandImage("NEVISA.Manager.Assets.nevisa-wordmark-256.png");
            brandWordmark.Disposed += (sender, args) => { if (brandWordmark.Image != null) brandWordmark.Image.Dispose(); };
            header.Controls.Add(brandWordmark);

            var brand = new Label { Text = "نویسا", ForeColor = Color.White, Font = new Font("Segoe UI", 25F, FontStyle.Bold), AutoSize = true, Location = new Point(286, 16) };
            header.Controls.Add(brand);
            var subtitle = new Label { Text = "مدیریت و نگهداری افزونهٔ ویراستاری فارسی Word", ForeColor = Color.FromArgb(220, 232, 248), Font = new Font("Segoe UI", 11F), AutoSize = true, Location = new Point(290, 72) };
            header.Controls.Add(subtitle);

            var card = new Panel { Location = new Point(28, 150), Size = new Size(664, 108), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(22) };
            Controls.Add(card);
            var statusTitle = new Label { Text = "وضعیت افزونه", AutoSize = true, ForeColor = Color.FromArgb(90, 101, 120), Location = new Point(22, 18) };
            card.Controls.Add(statusTitle);
            statusValue = new Label { AutoSize = true, Font = new Font("Segoe UI", 14F, FontStyle.Bold), ForeColor = Color.FromArgb(11, 45, 107), Location = new Point(22, 45) };
            card.Controls.Add(statusValue);
            var versionTitle = new Label { Text = "نسخه", AutoSize = true, ForeColor = Color.FromArgb(90, 101, 120), Location = new Point(430, 18) };
            card.Controls.Add(versionTitle);
            versionValue = new Label { Text = "—", AutoSize = true, Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 136, 229), Location = new Point(430, 48) };
            card.Controls.Add(versionValue);

            var actionsTitle = new Label { Text = "عملیات", AutoSize = true, Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = Color.FromArgb(35, 48, 70), Location = new Point(36, 280) };
            Controls.Add(actionsTitle);
            installButton = MakeButton("نصب نویسا", Color.FromArgb(30, 136, 229), new Point(36, 316), 150);
            updateButton = MakeButton("بررسی / نصب به‌روزرسانی", Color.FromArgb(11, 45, 107), new Point(202, 316), 230);
            removeButton = MakeButton("حذف نویسا", Color.FromArgb(190, 65, 65), new Point(448, 316), 150);
            offlineUpdateButton = MakeButton("نصب بستهٔ آفلاین", Color.FromArgb(30, 136, 110), new Point(202, 374), 230);
            refreshButton = MakeButton("بازخوانی وضعیت", Color.FromArgb(95, 108, 128), new Point(448, 374), 150);
            Controls.AddRange(new Control[] { installButton, updateButton, removeButton, offlineUpdateButton, refreshButton });

            message = new Label { Text = "برای نصب یا مدیریت افزونه، یکی از عملیات بالا را انتخاب کنید.", AutoSize = false, Location = new Point(36, 438), Size = new Size(650, 34), ForeColor = Color.FromArgb(90, 101, 120), TextAlign = ContentAlignment.MiddleRight };
            Controls.Add(message);

            installButton.Click += async (s, e) => await InstallAsync();
            updateButton.Click += async (s, e) => await UpdateAsync();
            offlineUpdateButton.Click += async (s, e) => await OfflineUpdateAsync();
            removeButton.Click += async (s, e) => await RemoveAsync();
            refreshButton.Click += (s, e) => RefreshStatus();
            RefreshStatus();
        }

        private static Image LoadBrandImage(string resourceName)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if (stream == null) return null;
                using (Image image = Image.FromStream(stream))
                    return new Bitmap(image);
            }
        }

        private Button MakeButton(string text, Color color, Point location, int width)
        {
            return new Button
            {
                Text = text, Location = location, Size = new Size(width, 44),
                BackColor = color, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold), Cursor = Cursors.Hand,
                FlatAppearance = { BorderSize = 0 }
            };
        }

        private void RefreshStatus()
        {
            bool installed = IsInstalled();
            statusValue.Text = installed ? "نصب شده و در Word ثبت شده" : "هنوز نصب نشده";
            statusValue.ForeColor = installed ? Color.FromArgb(26, 130, 84) : Color.FromArgb(90, 101, 120);
            versionValue.Text = ReadInstalledVersion();
            installButton.Enabled = !installed;
            updateButton.Enabled = installed;
            removeButton.Enabled = installed;
        }

        private static bool IsInstalled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AddinKey))
            {
                object load = key == null ? null : key.GetValue("LoadBehavior");
                string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "PersianProofreader");
                return key != null && Convert.ToInt32(load ?? 0) == 3 && Directory.Exists(path);
            }
        }

        private static string ReadInstalledVersion()
        {
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "PersianProofreader");
            string[] candidates = { "PersianProofreader.WordAddIn.dll", "PersianProofreader.AddIn.dll" };
            foreach (string name in candidates)
            {
                string file = Path.Combine(path, name);
                if (File.Exists(file))
                {
                    Version v = FileVersionInfo.GetVersionInfo(file).FileVersion == null ? null : new Version(FileVersionInfo.GetVersionInfo(file).FileVersion.Split('+')[0]);
                    if (v != null) return v.ToString();
                }
            }
            return IsInstalled() ? "نصب‌شده" : "—";
        }

        private async Task InstallAsync()
        {
            await RunBusyAsync("در حال آماده‌سازی نصب‌کننده...", async () =>
            {
                string root = Path.Combine(workRoot, "full");
                if (Directory.Exists(root)) Directory.Delete(root, true);
                Payload.ExtractTo(root);
                await RunPowerShellAsync(Path.Combine(root, "scripts", "Install-WordAddIn.ps1"));
            });
        }

        private async Task RemoveAsync()
        {
            if (MessageBox.Show("افزونهٔ نویسا از Word حذف می‌شود. واژه‌نامه و تنظیمات شخصی شما باقی می‌مانند. ادامه می‌دهید؟",
                "حذف نویسا", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            await RunBusyAsync("در حال حذف نویسا...", async () =>
            {
                string root = Path.Combine(workRoot, "full");
                if (!Directory.Exists(root)) Payload.ExtractTo(root);
                await RunPowerShellAsync(Path.Combine(root, "scripts", "Uninstall-WordAddIn.ps1"));
            });
        }

        private async Task UpdateAsync()
        {
            await RunBusyAsync("در حال بررسی نسخهٔ جدید...", async () =>
            {
                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("NEVISA-Manager/1.0");
                    string api = "https://api.github.com/repos/" + Repo + "/actions/artifacts?per_page=100";
                    string json = await client.GetStringAsync(api);
                    var serializer = new JavaScriptSerializer();
                    var root = serializer.Deserialize<Dictionary<string, object>>(json);
                    var artifacts = (object[])root["artifacts"];
                    var candidates = artifacts.Cast<Dictionary<string, object>>()
                        .Where(a => (string.Equals(Convert.ToString(a["name"]), "NEVISA-Offline-Update-Package", StringComparison.OrdinalIgnoreCase)
                                || string.Equals(Convert.ToString(a["name"]), "word-update-package", StringComparison.OrdinalIgnoreCase))
                            && !Convert.ToBoolean(a["expired"]))
                        .OrderByDescending(a => DateTime.Parse(Convert.ToString(a["created_at"]))).ToList();
                    if (candidates.Count == 0) throw new InvalidOperationException("بستهٔ به‌روزرسانی در مخزن پیدا نشد.");
                    string id = Convert.ToString(candidates[0]["id"]);
                    byte[] archiveBytes = await client.GetByteArrayAsync("https://api.github.com/repos/" + Repo + "/actions/artifacts/" + id + "/zip");
                    string rootDir = Path.Combine(workRoot, "online-update-" + id);
                    Directory.CreateDirectory(rootDir);
                    string outer = Path.Combine(rootDir, "artifact.zip");
                    File.WriteAllBytes(outer, archiveBytes);
                    string package = PrepareUpdatePackage(outer, Path.Combine(rootDir, "prepared"));
                    await RunPowerShellAsync(Path.Combine(package, "scripts", "Apply-WordAddInUpdate.ps1"));
                }
            });
        }

        private async Task OfflineUpdateAsync()
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "انتخاب بستهٔ به‌روزرسانی آفلاین نویسا";
                dialog.Filter = "بستهٔ به‌روزرسانی نویسا (*.zip)|*.zip|همهٔ فایل‌ها (*.*)|*.*";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                await RunBusyAsync("در حال بررسی بستهٔ آفلاین...", async () =>
                {
                    if (!IsInstalled())
                        throw new InvalidOperationException("برای به‌روزرسانی آفلاین، ابتدا باید نویسا نصب شده باشد.");
                    string package = PrepareUpdatePackage(dialog.FileName,
                        Path.Combine(workRoot, "offline-update-" + Guid.NewGuid().ToString("N")));
                    await RunPowerShellAsync(Path.Combine(package, "scripts", "Apply-WordAddInUpdate.ps1"));
                });
            }
        }

        private static string PrepareUpdatePackage(string archivePath, string destinationRoot)
        {
            if (Directory.Exists(destinationRoot)) Directory.Delete(destinationRoot, true);
            Directory.CreateDirectory(destinationRoot);
            string extracted = Path.Combine(destinationRoot, "artifact");
            ExtractZipSafely(archivePath, extracted);
            string packageRoot = FindUpdatePackageRoot(extracted);
            if (packageRoot != null) return packageRoot;

            string[] nestedArchives = Directory.GetFiles(extracted, "*.zip", SearchOption.AllDirectories);
            int index = 0;
            foreach (string nested in nestedArchives)
            {
                string nestedRoot = Path.Combine(destinationRoot, "nested-" + (++index).ToString());
                try
                {
                    ExtractZipSafely(nested, nestedRoot);
                    packageRoot = FindUpdatePackageRoot(nestedRoot);
                    if (packageRoot != null) return packageRoot;
                }
                catch (InvalidDataException)
                {
                    // Ignore unrelated nested ZIP files; continue looking for the update payload.
                }
            }
            throw new InvalidDataException("این فایل، بستهٔ به‌روزرسانی معتبر نویسا نیست. بسته باید شامل manifest.json، پوشه app و اسکریپت Apply-WordAddInUpdate.ps1 باشد.");
        }

        private static string FindUpdatePackageRoot(string root)
        {
            if (IsUpdatePackageRoot(root)) return root;
            foreach (string directory in Directory.GetDirectories(root, "*", SearchOption.AllDirectories))
                if (IsUpdatePackageRoot(directory)) return directory;
            return null;
        }

        private static bool IsUpdatePackageRoot(string path)
        {
            return File.Exists(Path.Combine(path, "manifest.json"))
                && Directory.Exists(Path.Combine(path, "app"))
                && File.Exists(Path.Combine(path, "scripts", "Apply-WordAddInUpdate.ps1"));
        }

        private static void ExtractZipSafely(string archivePath, string destination)
        {
            Directory.CreateDirectory(destination);
            string root = Path.GetFullPath(destination).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            using (var file = File.OpenRead(archivePath))
            using (var archive = new ZipArchive(file, ZipArchiveMode.Read, false))
            {
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string relative = entry.FullName.Replace('\\', '/').TrimEnd('/');
                    string[] segments = relative.Split('/');
                    if (string.IsNullOrWhiteSpace(relative) || relative.StartsWith("/", StringComparison.Ordinal)
                        || Path.IsPathRooted(relative) || segments.Any(part => part == ".." || part == "." || part == ""))
                        throw new InvalidDataException("بسته شامل مسیر فایل ناامن است.");

                    int unixType = (entry.ExternalAttributes >> 16) & 0xF000;
                    if (unixType == 0xA000)
                        throw new InvalidDataException("بسته شامل پیوند نمادین غیرمجاز است.");

                    string target = Path.GetFullPath(Path.Combine(destination, relative.Replace('/', Path.DirectorySeparatorChar)));
                    if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("مسیر یکی از فایل‌های بسته از پوشهٔ استخراج خارج می‌شود.");
                    if (!seen.Add(target))
                        throw new InvalidDataException("بسته شامل مسیر تکراری است.");

                    if (string.IsNullOrEmpty(entry.Name))
                    {
                        Directory.CreateDirectory(target);
                        continue;
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    using (Stream input = entry.Open())
                    using (FileStream output = File.Create(target))
                        input.CopyTo(output);
                }
            }
        }

        private async Task RunBusyAsync(string text, Func<Task> action)
        {
            SetBusy(true, text);
            try
            {
                await action();
                message.Text = "عملیات با موفقیت پایان یافت.";
                MessageBox.Show("عملیات با موفقیت انجام شد.", "نویسا", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                message.Text = "عملیات کامل نشد؛ جزئیات خطا نمایش داده شد.";
                MessageBox.Show(ex.Message, "خطا در مدیریت نویسا", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false, message.Text);
                RefreshStatus();
            }
        }

        private void SetBusy(bool busy, string text)
        {
            installButton.Enabled = updateButton.Enabled = removeButton.Enabled = refreshButton.Enabled = !busy;
            message.Text = text;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        }

        private static async Task RunPowerShellAsync(string scriptPath)
        {
            if (!File.Exists(scriptPath)) throw new FileNotFoundException("اسکریپت موردنیاز پیدا نشد.", scriptPath);
            var start = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe"),
                Arguments = "-NoLogo -NoProfile -ExecutionPolicy Bypass -File \"" + scriptPath + "\"",
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
                WorkingDirectory = Path.GetDirectoryName(scriptPath)
            };
            using (var process = new Process { StartInfo = start })
            {
                process.Start();
                Task<string> stdout = process.StandardOutput.ReadToEndAsync();
                Task<string> stderr = process.StandardError.ReadToEndAsync();
                await Task.Run(() => process.WaitForExit());
                string output = await stdout;
                string error = await stderr;
                if (process.ExitCode != 0)
                    throw new InvalidOperationException(string.Join(Environment.NewLine, new[] { output, error }.Where(x => !string.IsNullOrWhiteSpace(x))));
            }
        }
    }
}
