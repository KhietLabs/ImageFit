using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Markup;
using Microsoft.Win32;

[assembly: AssemblyVersion("0.2.0.0")]

namespace ImageFit
{
    internal sealed class Photo
    {
        public string Path, Output, Error;
        public Preview Preview;
        public bool Saved;
        public string Name { get { return System.IO.Path.GetFileName(Path); } }
        public string Detail { get; set; }
        public override string ToString() { return Name + ", " + Detail; }
    }

    internal static class Export
    {
        public static string Plan(string folder, string source, bool jpeg, HashSet<string> reserved)
        {
            string stem = Path.GetFileNameWithoutExtension(source) + "-fit";
            for (int n = 1; ; n++)
            {
                string name = stem + (n == 1 ? "" : "-" + n) + (jpeg ? ".jpg" : ".png");
                string path = Path.Combine(folder, name);
                if (name.Length > 255 || path.Length >= 260) throw new PathTooLongException();
                if (!File.Exists(path) && !Directory.Exists(path) && reserved.Add(path)) return path;
            }
        }

        public static void Write(string destination, byte[] bytes)
        {
            string temp = Path.Combine(Path.GetDirectoryName(destination), ".imagefit-" + Guid.NewGuid().ToString("N") + ".tmp");
            bool created = false;
            try
            {
                using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    file.Write(bytes, 0, bytes.Length);
                }
                File.Move(temp, destination);
                created = false;
            }
            finally { if (created) File.Delete(temp); }
        }
    }

    internal sealed class Workspace
    {
        private readonly Window window;
        private readonly List<Photo> rows = new List<Photo>();
        private readonly ListBox list;
        private readonly TextBox folder, width, height, quality, maxKb;
        private readonly ComboBox mode, preset, rotation, format;
        private readonly CheckBox dpi;
        private int language;
        private bool busy, stop, initialized;
        private string statusKey = "empty";
        private object[] statusArgs = new object[0];
        private const long PreviewBudget = 96L * 1024 * 1024;

        private T Get<T>(string name) where T : FrameworkElement { return (T)window.FindName(name); }
        private string T(string key) { return Strings.Text[key][language]; }

        internal Workspace(Window window, string[] sources)
        {
            this.window = window;
            if (SystemParameters.HighContrast)
            {
                window.Resources["Accent"] = SystemColors.HighlightBrush;
                window.Resources["AccentText"] = SystemColors.HighlightTextBrush;
                window.Resources["Surface"] = SystemColors.WindowBrush;
                window.Resources["Edge"] = SystemColors.WindowTextBrush;
            }
            list = Get<ListBox>("Files");
            folder = Get<TextBox>("Folder"); width = Get<TextBox>("WidthBox");
            height = Get<TextBox>("HeightBox"); quality = Get<TextBox>("Quality");
            maxKb = Get<TextBox>("MaxKb"); preset = Get<ComboBox>("Preset");
            mode = Get<ComboBox>("Mode"); rotation = Get<ComboBox>("Rotation");
            format = Get<ComboBox>("Format"); dpi = Get<CheckBox>("Dpi");
            list.ItemsSource = rows;
            var languages = Get<ComboBox>("Language");
            languages.SelectedIndex = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "vi" ? 1 : 0;
            languages.SelectionChanged += (s,e) => Translate(languages.SelectedIndex);
            Translate(languages.SelectedIndex);
            preset.SelectionChanged += (s,e) => {
                int[][] dims = new[] { null, new[]{1080,1080}, new[]{2000,2000}, new[]{1920,1080}, new[]{1600,1200} };
                int idx = preset.SelectedIndex;
                if (idx > 0 && idx < dims.Length)
                {
                    if (mode.SelectedIndex == 0) mode.SelectedIndex = 1;
                    width.Text = dims[idx][0].ToString();
                    height.Text = dims[idx][1].ToString();
                }
            };
            foreach (var box in new[] { mode, rotation, format })
                box.SelectionChanged += (s,e) => Invalidate();
            foreach (var box in new[] { width, height, quality, maxKb, folder })
                box.TextChanged += (s,e) => Invalidate();
            dpi.Checked += (s,e) => Invalidate();
            dpi.Unchecked += (s,e) => Invalidate();
            list.SelectionChanged += (s,e) => ShowSelected();
            Get<Button>("Add").Click += (s,e) => {
                var dialog = new OpenFileDialog { Multiselect = true, Filter = "PNG / JPEG|*.png;*.jpg;*.jpeg|*.*|*.*", Title = T("add") };
                if (dialog.ShowDialog(window) == true) Add(dialog.FileNames);
            };
            Get<Button>("Browse").Click += (s,e) => {
                using (var dialog = new System.Windows.Forms.FolderBrowserDialog { Description = T("folder"), SelectedPath = folder.Text })
                    if (dialog.ShowDialog(new WindowOwner(window)) == System.Windows.Forms.DialogResult.OK) folder.Text = dialog.SelectedPath;
            };
            Get<Button>("Remove").Click += (s,e) => { rows.Remove(list.SelectedItem as Photo); Invalidate(); };
            Get<Button>("Clear").Click += (s,e) => { rows.Clear(); Invalidate(); };
            Get<Button>("Generate").Click += async (s,e) => await BuildPreviews();
            Get<Button>("Save").Click += async (s,e) => await SaveCopies();
            Get<Button>("Cancel").Click += (s,e) => { stop = true; Get<Button>("Cancel").IsEnabled = false; };
            window.PreviewDragOver += (s,e) => {
                e.Effects = !busy && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
            };
            window.Drop += (s,e) => { if (!busy && e.Data.GetDataPresent(DataFormats.FileDrop)) Add((string[])e.Data.GetData(DataFormats.FileDrop)); };
            window.Closing += (s,e) => { if (busy) { stop = true; e.Cancel = true; } };
            initialized = true;
            Add(sources);
            UpdateControls();
        }

        private sealed class WindowOwner : System.Windows.Forms.IWin32Window
        {
            public IntPtr Handle { get; private set; }
            public WindowOwner(Window w) { Handle = new System.Windows.Interop.WindowInteropHelper(w).Handle; }
        }

        private void Translate(int index)
        {
            language = index;
            window.Language = XmlLanguage.GetLanguage(index == 1 ? "vi-VN" : "en-US");
            foreach (var entry in Strings.Text) window.Resources[entry.Key] = entry.Value[index];
            Refresh();
            Status(statusKey, statusArgs);
        }

        private void Status(string key, params object[] args)
        {
            statusKey = key; statusArgs = args;
            var block = Get<TextBlock>("Status");
            block.Text = string.Format(T(key), args);
            if (AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged))
            {
                var peer = UIElementAutomationPeer.CreatePeerForElement(block);
                if (peer != null) peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
            }
        }

        private void ShowSelected()
        {
            var row = list.SelectedItem as Photo;
            Get<System.Windows.Controls.Image>("Photo").Source = row == null || row.Preview == null ? null : row.Preview.Thumbnail;
            if (initialized) Get<Button>("Remove").IsEnabled = !busy && row != null;
        }

        private void Refresh()
        {
            foreach (var row in rows)
            {
                var p = row.Preview;
                row.Detail = row.Error != null ? T(row.Error) : p == null ? T("pending") :
                    (row.Saved ? T("saved") + " · " : "") + Path.GetFileName(row.Output) +
                    " · " + p.Width + " × " + p.Height + " px · " + p.Bytes.Length.ToString("N0",
                    CultureInfo.GetCultureInfo(language == 1 ? "vi-VN" : "en-US")) + " " + T("bytes");
            }
            var selected = list.SelectedItem as Photo;
            list.Items.Refresh();
            if (selected != null && rows.Contains(selected)) list.SelectedItem = selected;
            else if (rows.Count > 0 && list.SelectedIndex < 0) list.SelectedIndex = 0;
            ShowSelected();
        }

        private void UpdateControls()
        {
            Get<StackPanel>("Settings").IsEnabled = !busy;
            Get<FrameworkElement>("Dimensions").IsEnabled = mode.SelectedIndex != 0;
            quality.IsEnabled = maxKb.IsEnabled = format.SelectedIndex == 0;
            Get<Button>("Add").IsEnabled = !busy;
            Get<Button>("Clear").IsEnabled = Get<Button>("Generate").IsEnabled = !busy && rows.Count > 0;
            Get<Button>("Remove").IsEnabled = !busy && list.SelectedItem != null;
            Get<Button>("Save").IsEnabled = !busy && rows.Any(Ready);
            Get<Button>("Cancel").Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            Get<Button>("Cancel").IsEnabled = busy && !stop;
        }

        private static bool Ready(Photo row) { return row.Preview != null && row.Error == null && !row.Saved; }

        private void Invalidate()
        {
            if (!initialized || busy) return;
            foreach (var row in rows) { row.Preview = null; row.Output = null; row.Error = null; row.Saved = false; }
            Refresh();
            Status(rows.Count == 0 ? "empty" : "changed");
            UpdateControls();
        }

        private void Add(string[] paths)
        {
            bool limited = false, added = false;
            var known = new HashSet<string>(rows.Select(r => r.Path), StringComparer.OrdinalIgnoreCase);
            foreach (string value in paths)
            {
                string path;
                try { path = Path.GetFullPath(value); }
                catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is IOException) { continue; }
                if (!known.Add(path)) continue;
                if (rows.Count == 32) { limited = true; break; }
                if (rows.Count == 0 && folder.Text.Length == 0) folder.Text = Path.GetDirectoryName(path);
                rows.Add(new Photo { Path = path }); added = true;
            }
            if (added) { Invalidate(); if (list.SelectedIndex < 0) list.SelectedIndex = 0; }
            if (limited) Status("limit");
        }

        private Recipe ReadRecipe()
        {
            int w = 1, h = 1, q = 85, cap = 0;
            if (mode.SelectedIndex != 0 && (!int.TryParse(width.Text, out w) || !int.TryParse(height.Text, out h) || !Imaging.ValidSize(w, h)))
            { Status("badSize"); width.Focus(); return null; }
            if (format.SelectedIndex == 0 && (!int.TryParse(quality.Text, out q) || q < 1 || q > 100))
            { Status("badQuality"); quality.Focus(); return null; }
            string capRaw = (maxKb.Text ?? "").Trim();
            if (format.SelectedIndex == 0 && capRaw.Length > 0 && (!int.TryParse(capRaw, out cap) || cap < 0 || (cap > 0 && cap < 10) || cap > 32768))
            { Status("badCap"); maxKb.Focus(); return null; }
            return new Recipe { Mode = mode.SelectedIndex, Width = w, Height = h, Turns = rotation.SelectedIndex,
                Jpeg = format.SelectedIndex == 0, Quality = q, MaxKb = cap, KeepDpi = dpi.IsChecked == true };
        }

        private async Task BuildPreviews()
        {
            if (busy) return;
            if (!Directory.Exists(folder.Text)) { Status("badFolder"); folder.Focus(); return; }
            var recipe = ReadRecipe();
            if (recipe == null) return;
            string outputFolder = Path.GetFullPath(folder.Text);
            Invalidate();
            busy = true; stop = false; UpdateControls();
            long used = 0;
            var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                for (int i = 0; i < rows.Count && !stop; i++)
                {
                    var row = rows[i];
                    Status("rendering", i+1, rows.Count);
                    try
                    {
                        var result = await Task.Run(() => Imaging.Render(row.Path, recipe));
                        if (used + result.Bytes.Length > PreviewBudget) throw new ImageProblem("budget");
                        row.Output = Export.Plan(outputFolder, row.Path, recipe.Jpeg, reserved);
                        row.Preview = result;
                        used += result.Bytes.Length;
                    }
                    catch (ImageProblem ex) { row.Error = ex.Message; }
                    catch (PathTooLongException) { row.Error = "nameTooLong"; }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { row.Error = "readFailed"; }
                    catch (Exception ex) when (ex is NotSupportedException || ex is FileFormatException || ex is ArgumentException ||
                        ex is InvalidOperationException || ex is System.Runtime.InteropServices.COMException || ex is OverflowException)
                    { row.Error = "invalid"; }
                    Refresh();
                }
                Status(stop ? "stopped" : "ready", rows.Count(Ready), rows.Count);
            }
            finally { busy = false; UpdateControls(); }
        }

        private async Task SaveCopies()
        {
            if (busy) return;
            var pending = rows.Where(Ready).ToList();
            busy = true; stop = false; UpdateControls();
            int saved = 0;
            try
            {
                for (int i = 0; i < pending.Count && !stop; i++)
                {
                    var row = pending[i];
                    Status("saving", i+1, pending.Count);
                    try { await Task.Run(() => Export.Write(row.Output, row.Preview.Bytes)); row.Saved = true; saved++; }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException)
                    { row.Error = "writeFailed"; }
                    Refresh();
                }
                Status("complete", saved, pending.Count);
            }
            finally { busy = false; UpdateControls(); }
        }
    }

    internal static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            var app = new Application();
            using (var xaml = Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))
            {
                var window = (Window)XamlReader.Load(xaml);
                new Workspace(window, args);
                app.Run(window);
            }
        }
    }
}
