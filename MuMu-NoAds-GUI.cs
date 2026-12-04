using System;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class MuMuWindow : Form
{
    private readonly FlowLayoutPanel windowsActions = new FlowLayoutPanel();
    private readonly FlowLayoutPanel androidActions = new FlowLayoutPanel();
    private readonly NumericUpDown instance = new NumericUpDown();
    private readonly TextBox log = new TextBox();
    private readonly Label status = new Label();
    private bool busy;

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MuMuWindow());
    }

    internal MuMuWindow()
    {
        Text = "MuMu 去广告工具";
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Microsoft YaHei UI", 10F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(620, 440);
        MinimumSize = new Size(600, 400);
        BackColor = Color.FromArgb(245, 247, 250);
        ForeColor = Color.FromArgb(28, 39, 56);

        var layout = new TableLayoutPanel
        {
            ColumnCount = 1,
            RowCount = 7,
            Dock = DockStyle.Fill,
            Padding = new Padding(20)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int row = 0; row < layout.RowCount; row++)
        {
            layout.RowStyles.Add(row == 5 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
        }
        Controls.Add(layout);

        layout.Controls.Add(new Label
        {
            Text = "Windows 广告",
            AutoSize = true,
            Font = new Font(Font.FontFamily, 18F, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 3)
        }, 0, 0);
        layout.Controls.Add(new Label
        {
            Text = "完全退出 MuMu 后，可清理广告缓存或恢复备份。",
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 14)
        }, 0, 1);

        ConfigureActions(windowsActions);
        var apply = AddButton(windowsActions, "一键去广告", async (sender, e) => await RunAction("正在处理广告缓存…", "apply"));
        apply.BackColor = Color.FromArgb(35, 86, 181);
        apply.ForeColor = Color.White;
        apply.FlatStyle = FlatStyle.Flat;
        apply.FlatAppearance.BorderSize = 0;
        AddButton(windowsActions, "恢复备份", async (sender, e) => await RunAction("正在恢复备份…", "restore"));
        AddButton(windowsActions, "查看状态", async (sender, e) => await RunAction("正在读取状态…", "status"));
        layout.Controls.Add(windowsActions, 0, 2);

        ConfigureActions(androidActions);
        androidActions.Controls.Add(new Label
        {
            Text = "安卓桌面 · 运行中的实例编号",
            AutoSize = true,
            Margin = new Padding(0, 8, 8, 0)
        });
        instance.Maximum = int.MaxValue;
        instance.Width = 96;
        instance.Margin = new Padding(0, 4, 10, 0);
        instance.AccessibleName = "MuMu 实例编号";
        androidActions.Controls.Add(instance);
        AddButton(androidActions, "选择默认桌面", async (sender, e) => await RunAction(
            "正在打开安卓桌面设置…", "desktop", "-VmIndex", instance.Value.ToString(CultureInfo.InvariantCulture)));
        layout.Controls.Add(androidActions, 0, 3);

        layout.Controls.Add(new Label
        {
            Text = "操作日志",
            AutoSize = true,
            Margin = new Padding(0, 4, 0, 6)
        }, 0, 4);
        log.AccessibleName = "操作日志";
        log.Dock = DockStyle.Fill;
        log.Multiline = true;
        log.ReadOnly = true;
        log.ScrollBars = ScrollBars.Vertical;
        log.BackColor = Color.White;
        log.Margin = Padding.Empty;
        layout.Controls.Add(log, 0, 5);

        status.Text = "就绪";
        status.AccessibleName = "操作状态";
        status.AutoSize = true;
        status.Margin = new Padding(0, 9, 0, 0);
        layout.Controls.Add(status, 0, 6);
        Shown += async (sender, e) => await RunAction("正在读取状态…", "status");
        FormClosing += (sender, e) => e.Cancel = busy;
    }

    private static void ConfigureActions(FlowLayoutPanel actions)
    {
        actions.AutoSize = true;
        actions.Dock = DockStyle.Fill;
        actions.WrapContents = false;
        actions.Margin = new Padding(0, 0, 0, 10);
    }

    private static Button AddButton(FlowLayoutPanel actions, string label, EventHandler click)
    {
        var button = new Button
        {
            Text = label,
            AutoSize = true,
            MinimumSize = new Size(104, 36),
            Margin = new Padding(0, 0, 10, 0),
            Padding = new Padding(7, 0, 7, 0)
        };
        button.Click += click;
        actions.Controls.Add(button);
        return button;
    }

    private async Task RunAction(string caption, params string[] arguments)
    {
        if (busy) { return; }
        busy = true;
        windowsActions.Enabled = androidActions.Enabled = false;
        status.Text = caption;
        log.Clear();
        try
        {
            int code = await Task.Run(() => Program.RunScript(arguments, line =>
                BeginInvoke((Action)(() => log.AppendText(line + Environment.NewLine)))));
            status.Text = code == 0 ? "操作完成" : "操作未完成，请查看日志。";
        }
        catch (Exception error)
        {
            log.AppendText(error.Message + Environment.NewLine);
            status.Text = "操作未完成，请查看日志。";
        }
        finally
        {
            busy = false;
            windowsActions.Enabled = androidActions.Enabled = true;
        }
    }
}
