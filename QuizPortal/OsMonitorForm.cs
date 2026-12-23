using System.Drawing;
using System.Windows.Forms;
using QuizPortal.Data;

namespace QuizPortal
{
    // TEMPORARY STUB - ye file Member 2 ki hai (live queue aur workers wo add karega)
    public class OsMonitorForm : Form
    {
        readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 300 };
        int _shown = -1;

        public OsMonitorForm()
        {
            Theme.Apply(this);
            Text = "OS Monitor";
            ClientSize = new Size(1000, 620);

            var algo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(20, 20), Width = 130 };
            algo.Items.AddRange(new object[] { "FCFS", "SJF", "Priority", "RR" });
            algo.SelectedItem = OsSystem.Queue.Algorithm;
            algo.SelectedIndexChanged += (s, e) => OsSystem.Queue.Algorithm = (string)algo.SelectedItem;

            var simulate = new Button { Text = "Simulate 50", Location = new Point(170, 14), Size = new Size(140, 38) };
            Theme.StyleButton(simulate, Theme.Primary);
            var clear = new Button { Text = "Clear", Location = new Point(320, 14), Size = new Size(100, 38) };
            Theme.StyleButton(clear, Theme.Dark);
            var status = new Label { AutoSize = true, Location = new Point(440, 23), BackColor = Color.Transparent };

            var gantt = new GanttPanel { Location = new Point(20, 66), Size = new Size(960, 230) };
            var stats = new StatsPanel { Location = new Point(20, 310), Size = new Size(960, 290) };

            simulate.Click += (s, e) =>
            {
                OsSystem.ClearHistory();
                _shown = -1;
                OsSystem.Simulate(50);
            };
            clear.Click += (s, e) => { OsSystem.ClearHistory(); _shown = -1; };

            _timer.Tick += (s, e) =>
            {
                bool busy = OsSystem.Busy;
                simulate.Enabled = clear.Enabled = algo.Enabled = !busy;

                var done = OsSystem.DoneList();
                status.Text = "Queue: " + OsSystem.Queue.Count + " / " + OsSystem.Queue.Capacity + "    Done: " + done.Count;
                if (done.Count != _shown) { _shown = done.Count; stats.LoadStats(done); }
            };
            _timer.Start();
            FormClosed += (s, e) => _timer.Dispose();

            Controls.AddRange(new Control[] { algo, simulate, clear, status, gantt, stats });
        }
    }
}
