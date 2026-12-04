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
        ClientSize = new Size(580, 404);
        MinimumSize = new Size(560, 380);
        bool highContrast = SystemInformation.HighContrast;
        if (!highContrast)
        {
            BackColor = Color.FromArgb(245, 247, 250);
            ForeColor = Color.FromArgb(28, 39, 56);
        }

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
            layout.RowStyles.Add(row == 3 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
        }
        Controls.Add(layout);

        layout.Controls.Add(new Label
        {
            Text = "Windows 广告缓存",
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

        layout.Controls.Add(new Label
        {
            Text = "操作日志",
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 6)
        }, 0, 2);
        log.AccessibleName = "操作日志";
        log.Dock = DockStyle.Fill;
        log.Multiline = true;
        log.ReadOnly = true;
        log.ScrollBars = ScrollBars.Vertical;
        log.BorderStyle = BorderStyle.FixedSingle;
        log.BackColor = highContrast ? SystemColors.Window : Color.FromArgb(22, 37, 55);
        log.ForeColor = highContrast ? SystemColors.WindowText : Color.FromArgb(229, 239, 251);
        log.Margin = Padding.Empty;
        layout.Controls.Add(log, 0, 3);

        status.Text = "就绪";
        status.AccessibleName = "操作状态";
        status.AutoSize = true;
        status.Margin = new Padding(0, 7, 0, 9);
        layout.Controls.Add(status, 0, 4);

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
            "正在打开安卓桌面设置…", "已打开安卓桌面设置", "desktop", "-VmIndex", instance.Value.ToString(CultureInfo.InvariantCulture)));
        layout.Controls.Add(androidActions, 0, 5);

        ConfigureActions(windowsActions);
        windowsActions.Margin = Padding.Empty;
        var apply = AddButton(windowsActions, "一键去广告", async (sender, e) => await RunAction("正在处理广告缓存…", "已完成清理", "apply"));
        if (!highContrast)
        {
            apply.BackColor = Color.FromArgb(35, 86, 181);
            apply.ForeColor = Color.White;
            apply.FlatStyle = FlatStyle.Flat;
            apply.FlatAppearance.BorderSize = 0;
        }
        AddButton(windowsActions, "恢复备份", async (sender, e) => await RunAction("正在恢复备份…", "恢复检查完成", "restore"));
        EventHandler refresh = async (sender, e) => await RunAction("正在读取状态…", "状态已刷新", "status");
        AddButton(windowsActions, "查看状态", refresh);
        CancelButton = AddButton(windowsActions, "关闭", (sender, e) => Close());
        layout.Controls.Add(windowsActions, 0, 6);
        Shown += refresh;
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

    private async Task RunAction(string caption, string success, params string[] arguments)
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
            if (arguments[0] == "status")
            {
                log.Select(0, 0);
                log.ScrollToCaret();
            }
            status.Text = code == 0 ? success : "操作未完成，请查看日志。";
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
