using System;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using System.Windows.Forms;

namespace ThemeStudio
{
    public partial class DesignerWindow : Window
    {
        private string selectedWallpaper = "";
        private string selectedColor = "";
        private string selectedSoundFolder = "";
        private string selectedCursorFolder = "";
        private string selectedMsstyles = "";

        public DesignerWindow()
        {
            InitializeComponent();
        }

        private void BtnPickWallpaper_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Image files|*.jpg;*.png;*.bmp;*.jpeg";
            if (dlg.ShowDialog() == true)
            {
                selectedWallpaper = dlg.FileName;
                WallpaperPreview.Source = new ImageSourceConverter().ConvertFromString(selectedWallpaper) as ImageSource;
            }
        }

        private void BtnPickColor_Click(object sender, RoutedEventArgs e)
        {
            ColorDialog dlg = new ColorDialog();
            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                selectedColor = $"{dlg.Color.R},{dlg.Color.G},{dlg.Color.B}";
                ColorPreview.Fill = new SolidColorBrush(Color.FromRgb(dlg.Color.R, dlg.Color.G, dlg.Color.B));
            }
        }

        private void BtnPickSounds_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    selectedSoundFolder = dialog.SelectedPath;
        }

        private void BtnPickCursors_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    selectedCursorFolder = dialog.SelectedPath;
        }

        private void BtnPickVisualStyle_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Visual Style|*.msstyles";
            if (dlg.ShowDialog() == true)
                selectedMsstyles = dlg.FileName;
        }

        private void BtnSaveTheme_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ThemeName.Text))
            {
                MessageBox.Show("Please enter a theme name.");
                return;
            }

            string tempFolder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempFolder);

            if (!string.IsNullOrEmpty(selectedWallpaper))
                File.Copy(selectedWallpaper, Path.Combine(tempFolder, "wallpaper.jpg"), true);
            if (!string.IsNullOrEmpty(selectedMsstyles))
                File.Copy(selectedMsstyles, Path.Combine(tempFolder, "style.msstyles"), true);
            if (!string.IsNullOrEmpty(selectedSoundFolder))
                CopyDirectory(selectedSoundFolder, Path.Combine(tempFolder, "sounds"));
            if (!string.IsNullOrEmpty(selectedCursorFolder))
                CopyDirectory(selectedCursorFolder, Path.Combine(tempFolder, "cursors"));

            string manifest = $@"{{
                ""Name"": ""{ThemeName.Text}"",
                ""AccentColor"": ""{selectedColor}"",
                ""Wallpaper"": ""wallpaper.jpg"",
                ""VisualStyle"": ""style.msstyles"",
                ""SoundScheme"": ""sounds"",
                ""CursorScheme"": ""cursors""
            }}";
            File.WriteAllText(Path.Combine(tempFolder, "manifest.json"), manifest);

            string docsFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string themeStudioFolder = Path.Combine(docsFolder, "ThemeStudio");
            Directory.CreateDirectory(themeStudioFolder);
            string outputPath = Path.Combine(themeStudioFolder, $"{ThemeName.Text}.themepack");
            if (File.Exists(outputPath)) File.Delete(outputPath);
            ZipFile.CreateFromDirectory(tempFolder, outputPath);
            Directory.Delete(tempFolder, true);
            MessageBox.Show($"Theme saved to:\n{outputPath}");
        }

        private void BtnApplyTheme_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ThemeName.Text))
                ThemeName.Text = "TempTheme";
            BtnSaveTheme_Click(sender, e);
            string packPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ThemeStudio", $"{ThemeName.Text}.themepack");
            if (Owner is MainWindow main)
                main.ApplyThemePack(packPath);
            else
                MessageBox.Show("Could not apply theme: main window not found.");
        }

        private void CopyDirectory(string source, string dest)
        {
            Directory.CreateDirectory(dest);
            foreach (string file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(dest, Path.GetFileName(file)), true);
            foreach (string dir in Directory.GetDirectories(source))
                CopyDirectory(dir, Path.Combine(dest, Path.GetFileName(dir)));
        }
    }
}