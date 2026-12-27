using HotkeyFinder.Core;

namespace HotkeyFinder;

internal sealed class MainForm : Form
{
    private readonly TextBox _search = new() { PlaceholderText = "Search: a combination like ctrl+alt+k, or an app name", Dock = DockStyle.Fill };
    private readonly TextBox _testBox = new() { PlaceholderText = "Test one combination, e.g. Ctrl+Shift+F12", Dock = DockStyle.Fill };
    private readonly Button _testButton = new() { Text = "Test", AutoSize = true };
    private readonly Label _testResult = new() { AutoSize = true, Padding = new Padding(0, 6, 0, 0) };
    private readonly ListView _list = new() { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill };
    private readonly Button _rescan = new() { Text = "Scan again", AutoSize = true };
    private readonly Button _export = new() { Text = "Save report...", AutoSize = true };
    private readonly Label _status = new() { AutoSize = true, Padding = new Padding(0, 6, 0, 0) };
    private IReadOnlyList<Row> _rows = Array.Empty<Row>();

    public MainForm()
    {
        Text = "hotkey-finder: which app took my hotkey?";
        Width = 1000; Height = 680;
        _list.Columns.Add("Combination", 190);
        _list.Columns.Add("Who uses it", 360);
        _list.Columns.Add("How we know", 420);

        var top = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3, Padding = new Padding(8) };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.Controls.Add(_search, 0, 0);
        top.Controls.Add(_testBox, 1, 0);
        top.Controls.Add(_testButton, 2, 0);
        top.Controls.Add(_testResult, 0, 1);
        top.SetColumnSpan(_testResult, 3);

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8) };
        bottom.Controls.Add(_rescan);
        bottom.Controls.Add(_export);
        bottom.Controls.Add(_status);

        Controls.Add(_list);
        Controls.Add(top);
        Controls.Add(bottom);

        _search.TextChanged += (_, _) => Fill();
        _testButton.Click += (_, _) => TestOne();
        _testBox.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { TestOne(); e.SuppressKeyPress = true; } };
        _rescan.Click += (_, _) => Scan();
        _export.Click += (_, _) => Export();
        Shown += (_, _) => Scan();
    }

    private void Scan()
    {
        Cursor = Cursors.WaitCursor;
        _status.Text = "Scanning...";
        Refresh();
        try { _rows = Scanner.Run(Handle); }
        finally { Cursor = Cursors.Default; }
        var unknown = _rows.Count(r => r.State == ProbeState.Taken && r.Owners.Count == 0);
        _status.Text = $"{_rows.Count(r => r.State == ProbeState.Taken)} combinations are held by programs, {unknown} of them by a program Windows does not name.";
        Fill();
    }

    private void Fill()
    {
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var r in Finder.Filter(_rows, _search.Text))
        {
            var item = new ListViewItem(new[] { r.Combo, r.Summary, r.Evidence });
            if (r.State == ProbeState.Taken && r.Owners.Count == 0) item.ForeColor = Color.DarkRed;
            _list.Items.Add(item);
        }
        _list.EndUpdate();
    }

    private void TestOne()
    {
        if (!Hotkey.TryParse(_testBox.Text, out var h, out var error)) { _testResult.Text = error; return; }
        var state = Native.Probe(Handle, h);
        var row = Finder.Analyze(new Dictionary<Hotkey, ProbeState> { [h] = state }, KnownHotkeys.LoadBuiltIn(), ShellLinks.Find(),
            System.Diagnostics.Process.GetProcesses().Select(p => p.ProcessName), includeFree: true).FirstOrDefault(r => r.Hotkey == h);
        var who = row?.Summary ?? "Free";
        _testResult.Text = state switch
        {
            ProbeState.Free when row?.Owners.Count > 0 => $"{h}: no app holds it as a hotkey, but {who}. Windows handles these outside the hotkey system.",
            ProbeState.Free => $"{h}: free. No program holds it through the Windows hotkey system (an app using a keyboard hook would not show here).",
            ProbeState.Taken => $"{h}: taken. {who}.",
            _ => $"{h}: could not be tested.",
        };
    }

    private void Export()
    {
        using var dlg = new SaveFileDialog { FileName = "hotkeys.txt", Filter = "Text|*.txt" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        File.WriteAllText(dlg.FileName, Finder.ToText(Finder.Filter(_rows, _search.Text), DateTime.Now, Environment.OSVersion.VersionString));
    }
}
