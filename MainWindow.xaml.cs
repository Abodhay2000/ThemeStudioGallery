using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;
using Newtonsoft.Json;

namespace ThemeStudio
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void BtnDark_Click(object sender, RoutedEventArgs e) => SetWindowsMode("dark");
        private void BtnLight_Click(object sender, RoutedEventArgs e) => SetWindowsMode("light");

        private void SetWindowsMode(string mode)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", true))
                {
                    int value = mode == "dark" ? 0 : 1;
                    key.SetValue("AppsUseLightTheme", value, RegistryValueKind.DWord);
                    key.SetValue("SystemUsesLightTheme", value, RegistryValueKind.DWord);
                }
                MessageBox.Show($"Switched to {mode} mode.\nYou may need to restart File Explorer for full effect.");
            }
            catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
        }

        private void BtnOpenDesigner_Click(object sender, RoutedEventArgs e)
        {
            DesignerWindow designer = new DesignerWindow();
            designer.Owner = this;
            designer.ShowDialog();
        }

        // Public method to apply a .themepack file from the designer
        public void ApplyThemePack(string themepackPath)
        {
            if (!File.Exists(themepackPath))
            {
                MessageBox.Show("Theme pack file not found.");
                return;
            }

            string extractFolder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(extractFolder);
            ZipFile.ExtractToDirectory(themepackPath, extractFolder);

            string manifestPath = Path.Combine(extractFolder, "manifest.json");
            if (!File.Exists(manifestPath))
            {
                MessageBox.Show("Invalid theme pack: manifest.json missing.");
                Directory.Delete(extractFolder, true);
                return;
            }

            dynamic manifest = JsonConvert.DeserializeObject(File.ReadAllText(manifestPath));
            string themeName = manifest.Name;
            string accentColor = manifest.AccentColor?.ToString();
            string wallpaperRel = manifest.Wallpaper?.ToString();
            string visualStyleRel = manifest.VisualStyle?.ToString();
            string soundsRel = manifest.SoundScheme?.ToString();
            string cursorsRel = manifest.CursorScheme?.ToString();

            // Apply wallpaper
            if (!string.IsNullOrEmpty(wallpaperRel))
            {
                string wallpaperPath = Path.Combine(extractFolder, wallpaperRel);
                if (File.Exists(wallpaperPath))
                {
                    string appDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ThemeStudio", "Wallpapers");
                    Directory.CreateDirectory(appDataFolder);
                    string destWall = Path.Combine(appDataFolder, Path.GetFileName(wallpaperPath));
                    File.Copy(wallpaperPath, destWall, true);
                    using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true))
                    {
                        key.SetValue("Wallpaper", destWall);
                        key.SetValue("WallpaperStyle", "2");
                    }
                    SystemParametersInfo(0x0014, 0, null, 0x01 | 0x02);
                }
            }

            // Apply accent color
            if (!string.IsNullOrEmpty(accentColor))
            {
                string[] rgb = accentColor.Split(',');
                if (rgb.Length == 3 && int.TryParse(rgb[0], out int r) && int.TryParse(rgb[1], out int g) && int.TryParse(rgb[2], out int b))
                {
                    uint color = (uint)((r << 0) | (g << 8) | (b << 16) | 0xFF000000);
                    using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM", true))
                        key.SetValue("AccentColor", (int)color, RegistryValueKind.DWord);
                }
            }

            // Apply visual style using ThemeToolSharp
            if (!string.IsNullOrEmpty(visualStyleRel))
            {
                string msstylesPath = Path.Combine(extractFolder, visualStyleRel);
                if (File.Exists(msstylesPath))
                {
                    string themeFolder = Path.GetDirectoryName(msstylesPath);
                    string toolPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ThemeToolSharp.exe");
                    if (File.Exists(toolPath))
                    {
                        Process proc = new Process();
                        proc.StartInfo.FileName = toolPath;
                        proc.StartInfo.Arguments = $"\"{themeFolder}\"";
                        proc.StartInfo.Verb = "runas";
                        proc.Start();
                        proc.WaitForExit();
                    }
                    else MessageBox.Show("ThemeToolSharp.exe not found. Visual style not applied.");
                }
            }

            // Apply sounds (simple copy, registry updates would need event mapping)
            if (!string.IsNullOrEmpty(soundsRel))
            {
                string soundsSrc = Path.Combine(extractFolder, soundsRel);
                if (Directory.Exists(soundsSrc))
                {
                    string soundsDest = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ThemeStudio", "Sounds");
                    Directory.CreateDirectory(soundsDest);
                    foreach (string file in Directory.GetFiles(soundsSrc, "*.wav"))
                        File.Copy(file, Path.Combine(soundsDest, Path.GetFileName(file)), true);
                    MessageBox.Show("Sound files copied. To fully apply sound scheme, you need to map each .wav to Windows events (advanced).");
                }
            }

            // Apply cursors (copy .cur files)
            if (!string.IsNullOrEmpty(cursorsRel))
            {
                string cursorsSrc = Path.Combine(extractFolder, cursorsRel);
                if (Directory.Exists(cursorsSrc))
                {
                    string cursorsDest = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ThemeStudio", "Cursors");
                    Directory.CreateDirectory(cursorsDest);
                    foreach (string cur in Directory.GetFiles(cursorsSrc, "*.cur"))
                        File.Copy(cur, Path.Combine(cursorsDest, Path.GetFileName(cur)), true);
                    MessageBox.Show("Cursor files copied. To fully apply, registry keys under HKCU\\Control Panel\\Cursors must be updated.");
                }
            }

            MessageBox.Show($"Theme '{themeName}' applied! Some changes may require restart or sign-out.");
            try { Directory.Delete(extractFolder, true); } catch { }
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);
    }
}