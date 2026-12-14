using System;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

namespace RobloxMultiHub
{
    // The window shown while "Update now" runs: what is happening, a progress bar, the bytes done, and a Cancel button.
    // Cancel stops the download; once the new exe is being installed it is locked.
    public class UpdateProgress : IDisposable
    {
        readonly Form f;
        readonly Label lblStep;
        readonly Label lblDetail;
        readonly ProgressBar bar;
        readonly Button btnCancel;
        public readonly CancellationTokenSource Cts = new CancellationTokenSource();
        int lastTick;

        public UpdateProgress(string version)
        {
            f = Dialogs.Make("Updating Roblox MultiHub to v" + version, 480, 190);
            f.ControlBox = false;
            f.ShowInTaskbar = false;
            lblStep = Dialogs.Put(f, Ui.Lbl("Starting...", "section"), 16, 16);
            bar = new ProgressBar();
            bar.Location = new Point(16, 50);
            bar.Size = new Size(448, 20);
            bar.Style = ProgressBarStyle.Marquee;
            f.Controls.Add(bar);
            lblDetail = Dialogs.Put(f, Ui.Lbl("", "muted"), 16, 82);
            lblDetail.AutoSize = false;
            lblDetail.Size = new Size(448, 36);
            btnCancel = Dialogs.Put(f, Ui.Btn("Cancel", 100, delegate { RequestCancel(); }, ""), 364, f.ClientSize.Height - 46);
            Theme.Apply(f);
        }

        void RequestCancel()
        {
            btnCancel.Enabled = false;
            lblStep.Text = "Cancelling...";
            Cts.Cancel();
        }

        public void Show(Form owner)
        {
            f.Show(owner);
            f.Update();
        }

        public void SetStep(string text) { lblStep.Text = text; }

        public void SetDetail(string text) { lblDetail.Text = text; }

        // Called for every chunk that arrives; the window is only repainted every few milliseconds.
        public void SetProgress(long done, long total)
        {
            int now = Environment.TickCount;
            if (done != 0 && done != total && now - lastTick < 60) return;
            lastTick = now;
            if (total > 0)
            {
                if (bar.Style != ProgressBarStyle.Continuous) bar.Style = ProgressBarStyle.Continuous;
                bar.Value = (int)Math.Min(100L, done * 100 / total);
                lblDetail.Text = Megabytes(done) + " of " + Megabytes(total) + "   (" + bar.Value + "%)";
            }
            else lblDetail.Text = Megabytes(done) + " downloaded";
        }

        // The download is finished: the bar is full and Cancel no longer makes sense.
        public void LockCancel()
        {
            btnCancel.Enabled = false;
            if (bar.Style != ProgressBarStyle.Continuous) bar.Style = ProgressBarStyle.Continuous;
            bar.Value = 100;
        }

        public void Close()
        {
            try { f.Close(); } catch (Exception) { }
        }

        public void Dispose()
        {
            try { f.Dispose(); } catch (Exception) { }
            Cts.Dispose();
        }

        static string Megabytes(long bytes)
        {
            return (bytes / 1048576.0).ToString("0.00", CultureInfo.InvariantCulture) + " MB";
        }
    }
}
