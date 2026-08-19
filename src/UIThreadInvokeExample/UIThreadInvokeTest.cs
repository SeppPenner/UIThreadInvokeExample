// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UIThreadInvokeTest.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The test form.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace UIThreadInvokeExample;

/// <summary>
/// The test form.
/// </summary>
public partial class UiThreadInvokeTest : Form
{
    /// <summary>
    /// The background worker.
    /// </summary>
    private readonly BackgroundWorker worker = new();

    /// <summary>
    /// The thread.
    /// </summary>
    private Thread thread;

    /// <summary>
    /// A value indicating whether the running work needs to stop. Set while the form closes.
    /// </summary>
    private volatile bool stopRequested;

    /// <summary>
    /// Initializes a new instance of the <see cref="UiThreadInvokeTest"/> class.
    /// </summary>
    public UiThreadInvokeTest()
    {
        this.InitializeComponent();

        // Initialize the background worker
        this.worker.WorkerSupportsCancellation = true;
        this.worker.WorkerReportsProgress = true;
        this.worker.DoWork += this.DoWork;
        this.worker.ProgressChanged += this.ProgressChanged;

        // Initialize the thread --> More simple than a background worker
        this.thread = new Thread(this.DoThreadWork)
        {
            // A background thread does not keep the process alive once the form is closed
            IsBackground = true
        };
    }

    /// <summary>
    /// Handles the closing of the form.
    /// </summary>
    /// <param name="e">The event args.</param>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Ask both workers to stop before the form loses its window handle, otherwise their next
        // UiThreadInvoke call would run against a form that is already gone
        this.stopRequested = true;

        if (this.worker.IsBusy)
        {
            this.worker.CancelAsync();
        }

        // Waiting for either of them here would deadlock: they may sit inside Control.Invoke, and
        // that call needs this very thread to return. So they are only asked to stop
        base.OnFormClosing(e);
    }

    /// <summary>
    /// Handles the form being closed.
    /// </summary>
    /// <param name="e">The event args.</param>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        // The background worker is the one component of this form that the designer does not know
        // about, so its Dispose in UIThreadInvokeTest.Designer.cs cannot release it
        this.worker.Dispose();
        base.OnFormClosed(e);
    }

    /// <summary>
    /// Runs the background worker's work.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void DoWork(object? sender, DoWorkEventArgs e)
    {
        // Local variable declaration (this variable is only valid in the background worker thread)
        string text;
        double randomValue = 0;

        // Invoke the UIThread to avoid cross thread exceptions
        this.UiThreadInvoke(
            () =>
            {
                // Lock the text box
                this.textBoxTest.Enabled = false;

                // Lock the background worker button
                this.buttonStartBackgroundWorker.Enabled = false;

                // Lock the thread button
                this.buttonStartThread.Enabled = false;
            });

        // Keep the background worker busy for a moment, so that the locked controls can be seen
        for (var i = 1; i < 1000000; i++)
        {
            // The background worker brings its own cancellation flag, which is what
            // WorkerSupportsCancellation and CancelAsync in OnFormClosing are for. The controls
            // stay locked in that case, but the form is on its way out anyway
            if (this.worker.CancellationPending)
            {
                e.Cancel = true;
                return;
            }

            // Report every ten percent. This is the other thing the background worker brings along:
            // ProgressChanged is raised on the thread that called RunWorkerAsync, so the handler
            // needs no UiThreadInvoke of its own
            if (i % 100000 == 0)
            {
                this.worker.ReportProgress(i / 10000);
            }

            // Random.Shared is thread safe and hands out one instance for the whole process, so
            // the loop does not create a million of them
            randomValue = Random.Shared.NextDouble();
        }

        // Invoke the UIThread to avoid cross thread exceptions
        this.UiThreadInvoke(
            () =>
            {
                // Get value from GUI thread in the background worker
                text = this.textBoxTest.Text;

                // Set value to GUI thread from the background worker
                this.labelTest.Text = string.Concat(text, " ", randomValue.ToString(CultureInfo.InvariantCulture));

                // Unlock the text box
                this.textBoxTest.Enabled = true;

                // Unlock the background worker button
                this.buttonStartBackgroundWorker.Enabled = true;

                // Unlock the thread button
                this.buttonStartThread.Enabled = true;

                // --> See also UIThreadInvokeClass.cs
            });
    }

    /// <summary>
    /// Handles the progress reported by the background worker.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void ProgressChanged(object? sender, ProgressChangedEventArgs e)
    {
        // No UiThreadInvoke here, and that is the point: the background worker raises this event on
        // the thread that started it, which is the UI thread. The plain thread below has nothing of
        // the kind, every single access there has to be marshalled by hand
        this.labelTest.Text = string.Concat(e.ProgressPercentage.ToString(CultureInfo.InvariantCulture), " %");
    }

    /// <summary>
    /// Runs the thread's work.
    /// </summary>
    private void DoThreadWork()
    {
        // Local variable declaration (this variable is only valid in the Thread thread)
        string text;
        double randomValue = 0;

        // Invoke the UIThread to avoid cross thread exceptions
        this.UiThreadInvoke(
            () =>
            {
                // Lock the text box
                this.textBoxTest.Enabled = false;

                // Lock the background worker button
                this.buttonStartBackgroundWorker.Enabled = false;

                // Lock the thread button
                this.buttonStartThread.Enabled = false;
            });

        // Keep the thread busy for a moment, so that the locked controls can be seen
        for (var i = 1; i < 1000000; i++)
        {
            // A plain thread has no cancellation of its own, so the form sets a flag instead. The
            // controls stay locked in that case, but the form is on its way out anyway
            if (this.stopRequested)
            {
                return;
            }

            // Random.Shared is thread safe and hands out one instance for the whole process, so
            // the loop does not create a million of them
            randomValue = Random.Shared.NextDouble();
        }

        // Invoke the UIThread to avoid cross thread exceptions
        this.UiThreadInvoke(
            () =>
            {
                // Get value from GUI thread in the background worker
                text = this.textBoxTest.Text;

                // Set value to GUI thread from the background worker
                this.labelTest.Text = string.Concat(text, " ", randomValue.ToString(CultureInfo.InvariantCulture));

                // Unlock the text box
                this.textBoxTest.Enabled = true;

                // Unlock the background worker button
                this.buttonStartBackgroundWorker.Enabled = true;

                // Unlock the thread button
                this.buttonStartThread.Enabled = true;

                // --> See also UIThreadInvokeClass.cs
            });
    }

    /// <summary>
    /// Handles the button click to start the background worker.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void ButtonStartBackgroundWorkerClick(object? sender, EventArgs e)
    {
        if (!this.worker.IsBusy)
        {
            this.worker.RunWorkerAsync();
        }
    }

    /// <summary>
    /// Handles the button click to start the thread.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void ButtonStartThreadClick(object? sender, EventArgs e)
    {
        // IsAlive is the check that holds: an unstarted or a finished thread is not alive, while a
        // thread that currently waits inside Control.Invoke still is. ThreadState.Running would
        // report WaitSleepJoin for exactly that wait and let a second thread start
        if (this.thread.IsAlive)
        {
            return;
        }

        // A thread cannot be started twice, so every run gets its own
        this.thread = new Thread(this.DoThreadWork)
        {
            IsBackground = true
        };

        this.thread.Start();
    }
}
