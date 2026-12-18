// C&C Remastered Ultrawide Patcher
// Unofficial. Contains no game files. Changes six float constants in the map renderer of ClientG.exe.
using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows.Forms;

[assembly: AssemblyTitle("C&C Remastered Ultrawide Patcher")]
[assembly: AssemblyProduct("C&C Remastered Ultrawide Patcher")]
[assembly: AssemblyVersion("1.0.0.0")]

public enum ExeState { Unknown, Original, Patched }

public static class Core
{
    // SHA-256 of the supported, unmodified ClientG.exe (Steam, 34,797,928 bytes).
    const string OriginalSha = "D405ED389548BE51C67740BB6309DE10A5F02BDFC86324A10C9AD3B663C08897";
    const int OriginalSize = 34797928;
    public const double MinAspect = 1.7775, MaxAspect = 3.6;
    public const string BackupSuffix = ".original";

    //                                1/width    0.5/aspect 1/aspect   aspect/2   aspect     width
    static readonly int[] Offsets = { 0x19BF238, 0x19BF240, 0x19BF244, 0x19BF248, 0x19BF258, 0x19BF274 };
    static readonly uint[] Original = { 0x3838594B, 0x3E9005C3, 0x3F1005C3, 0x3F63851F, 0x3FE3851F, 0x46B1C000 };

    static float[] Values(double a)
    {
        return new[] { (float)(1 / (12800 * a)), (float)(0.5 / a), (float)(1 / a), (float)(a / 2), (float)a, (float)(12800 * a) };
    }

    // Puts the original constants back in memory, then checks the hash. That recognises
    // original and patched files alike and rejects every other file.
    static ExeState Normalize(byte[] d, out double aspect)
    {
        aspect = 0;
        if (d.Length != OriginalSize) return ExeState.Unknown;
        aspect = BitConverter.ToSingle(d, Offsets[4]);
        bool changed = false;
        for (int i = 0; i < Offsets.Length; i++)
        {
            if (BitConverter.ToUInt32(d, Offsets[i]) != Original[i]) changed = true;
            Buffer.BlockCopy(BitConverter.GetBytes(Original[i]), 0, d, Offsets[i], 4);
        }
        string sha;
        using (SHA256 h = SHA256.Create()) sha = BitConverter.ToString(h.ComputeHash(d)).Replace("-", "");
        if (sha != OriginalSha) return ExeState.Unknown;
        return changed ? ExeState.Patched : ExeState.Original;
    }

    static byte[] Load(string path)
    {
        // Any other size is not the supported file, so do not read it.
        return new FileInfo(path).Length == OriginalSize ? File.ReadAllBytes(path) : new byte[0];
    }

    public static ExeState Inspect(string path, out double aspect)
    {
        return Normalize(Load(path), out aspect);
    }

    public static bool Patch(string path, int width, int height)
    {
        double a = (double)width / height, old;
        if (!(a >= MinAspect && a <= MaxAspect)) throw new ArgumentException("aspect");
        byte[] d = Load(path);
        if (Normalize(d, out old) == ExeState.Unknown) return false;
        Replace(path + BackupSuffix, d);
        float[] v = Values(a);
        for (int i = 0; i < v.Length; i++) Buffer.BlockCopy(BitConverter.GetBytes(v[i]), 0, d, Offsets[i], 4);
        Replace(path, d);
        return true;
    }

    public static bool Restore(string path)
    {
        double old;
        byte[] d = Load(path);
        if (Normalize(d, out old) == ExeState.Unknown) return false;
        Replace(path, d);
        return true;
    }

    // Write completely to a temporary file first, so an interrupted write cannot damage the game.
    static void Replace(string path, byte[] d)
    {
        string tmp = path + ".tmp";
        try
        {
            File.WriteAllBytes(tmp, d);
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
}

public class MainForm : Form
{
    static readonly bool De = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";
    static string L(string de, string en) { return De ? de : en; }

    readonly TextBox path = new TextBox();
    readonly Label status = new Label();
    readonly ComboBox res = new ComboBox();
    readonly Button browse = new Button(), patch = new Button(), restore = new Button();

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
        public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplaySettingsW(string device, int mode, ref DEVMODE dm);

    static Size ScreenSize()
    {
        try
        {
            // Real pixels, independent of Windows display scaling.
            DEVMODE dm = new DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
            if (EnumDisplaySettingsW(null, -1, ref dm)) return new Size(dm.dmPelsWidth, dm.dmPelsHeight);
        }
        catch (Exception) { }
        return Screen.PrimaryScreen.Bounds.Size;
    }

    public MainForm(string file)
    {
        Text = "C&C Remastered Ultrawide Patcher 1.0";
        Font = new Font("Segoe UI", 9f);
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(560, 272);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AllowDrop = true;

        Add(new Label { Text = L("1. ClientG.exe aus dem Spielordner auswählen", "1. Select ClientG.exe in the game folder") }, 16, 14, 528, 20);
        path.ReadOnly = true;
        Add(path, 16, 38, 410, 24);
        browse.Text = L("Auswählen …", "Browse …");
        Add(browse, 434, 36, 110, 28);
        Add(status, 16, 70, 528, 40);

        Add(new Label { Text = L("2. Auflösung (wählen oder eintippen)", "2. Resolution (choose or type)") }, 16, 118, 528, 20);
        Add(res, 16, 142, 180, 24);
        foreach (string s in new[] { "2560x1080", "3440x1440", "3840x1080", "3840x1600", "5120x1440", "5120x2160" }) res.Items.Add(s);
        Size z = ScreenSize();
        double a = (double)z.Width / Math.Max(1, z.Height);
        res.Text = a > 1.8 && a <= Core.MaxAspect ? z.Width + "x" + z.Height : "3440x1440";

        patch.Text = L("Patchen", "Patch");
        Add(patch, 16, 184, 160, 34);
        restore.Text = L("Original wiederherstellen", "Restore original");
        Add(restore, 186, 184, 200, 34);
        Label note = new Label
        {
            ForeColor = SystemColors.GrayText,
            Text = L("Inoffiziell, nur für Einzelspieler. Vor Online-Partien bitte das Original wiederherstellen.",
                     "Unofficial, single player only. Please restore the original before playing online.")
        };
        Add(note, 16, 234, 528, 24);

        browse.Click += delegate { Browse(); };
        patch.Click += delegate { Run(true); };
        restore.Click += delegate { Run(false); };
        DragEnter += delegate(object s, DragEventArgs e) { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
        DragDrop += delegate(object s, DragEventArgs e) { SetFile(((string[])e.Data.GetData(DataFormats.FileDrop))[0]); };

        SetFile(file);
    }

    void Add(Control c, int x, int y, int w, int h) { c.SetBounds(x, y, w, h); Controls.Add(c); }

    void Browse()
    {
        using (OpenFileDialog d = new OpenFileDialog())
        {
            d.Filter = "ClientG.exe|ClientG.exe";
            string def = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam\\steamapps\\common\\CnCRemastered");
            if (Directory.Exists(def)) d.InitialDirectory = def;
            if (d.ShowDialog(this) == DialogResult.OK) SetFile(d.FileName);
        }
    }

    void SetFile(string f)
    {
        path.Text = f ?? "";
        RefreshState();
    }

    void RefreshState()
    {
        patch.Enabled = restore.Enabled = false;
        if (path.Text == "") { Show(L("Noch keine Datei ausgewählt.", "No file selected yet."), SystemColors.GrayText); return; }
        try
        {
            double a;
            ExeState s = Core.Inspect(path.Text, out a);
            patch.Enabled = s != ExeState.Unknown;
            restore.Enabled = s == ExeState.Patched;
            if (s == ExeState.Original) Show(L("Richtige Version erkannt, noch nicht gepatcht.", "Supported version found, not patched yet."), Color.DarkGreen);
            else if (s == ExeState.Patched) Show(string.Format(L("Bereits gepatcht (Seitenverhältnis {0:0.00}:1).", "Already patched (aspect ratio {0:0.00}:1)."), a), Color.DarkGreen);
            else Show(L("Nicht unterstützt: andere Spielversion oder veränderte Datei. Es wird nichts geändert.",
                        "Not supported: different game version or modified file. Nothing will be changed."), Color.Firebrick);
        }
        catch (Exception e) { Show(e.Message, Color.Firebrick); }
    }

    void Show(string text, Color c) { status.Text = text; status.ForeColor = c; }

    void Run(bool doPatch)
    {
        int w = 0, h = 0;
        if (doPatch)
        {
            string[] p = res.Text.ToLowerInvariant().Replace('×', 'x').Split('x');
            double a = p.Length == 2 && int.TryParse(p[0].Trim(), out w) && int.TryParse(p[1].Trim(), out h) && h > 0 ? (double)w / h : 0;
            if (a < Core.MinAspect || a > Core.MaxAspect)
            {
                Error(L("Bitte eine Auflösung zwischen 16:9 und 32:9 angeben, zum Beispiel 3440x1440.",
                        "Please enter a resolution between 16:9 and 32:9, for example 3440x1440."));
                return;
            }
        }
        try
        {
            bool ok = doPatch ? Core.Patch(path.Text, w, h) : Core.Restore(path.Text);
            RefreshState();
            if (ok) MessageBox.Show(this, doPatch
                ? L("Fertig! Das Original liegt als ClientG.exe.original daneben.", "Done! The original was saved next to it as ClientG.exe.original.")
                : L("Das Original ist wiederhergestellt.", "The original has been restored."), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (UnauthorizedAccessException)
        {
            Error(L("Kein Schreibzugriff. Bitte das Spiel beenden und den Patcher als Administrator starten.",
                    "Access denied. Please close the game and run the patcher as administrator."));
        }
        catch (IOException e)
        {
            Error(L("Datei nicht beschreibbar. Läuft das Spiel noch?", "Cannot write the file. Is the game still running?") + "\n\n" + e.Message);
        }
    }

    void Error(string m) { MessageBox.Show(this, m, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm(args.Length > 0 ? args[0] : null));
    }
}
