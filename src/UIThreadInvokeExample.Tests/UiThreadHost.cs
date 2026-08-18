// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UiThreadHost.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to host a real UI thread with a message loop for the tests.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace UIThreadInvokeExample.Tests;

/// <summary>
/// A class to host a real UI thread with a message loop for the tests. <see cref="Control.InvokeRequired"/> and
/// <see cref="Control.Invoke(Action)"/> only mean anything when the control owns a window handle that was created
/// on another thread than the calling one, so the tests need an actual message loop. The form stays invisible, it
/// is never shown, only its handle is created.
/// </summary>
internal sealed class UiThreadHost : IDisposable
{
    /// <summary>
    /// The event that is set once the form and its window handle exist.
    /// </summary>
    private readonly ManualResetEventSlim ready = new(false);

    /// <summary>
    /// The thread that owns the form and runs the message loop.
    /// </summary>
    private readonly Thread uiThread;

    /// <summary>
    /// The form that owns the window handle. It is created on <see cref="uiThread"/>.
    /// </summary>
    private Form form = null!;

    /// <summary>
    /// The exception that the UI thread ran into while starting up, if any.
    /// </summary>
    private Exception? startupException;

    /// <summary>
    /// A value indicating whether <see cref="Dispose"/> already ran.
    /// </summary>
    private bool disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="UiThreadHost"/> class and waits until the UI thread is ready.
    /// </summary>
    /// <exception cref="TimeoutException">Thrown if the UI thread does not come up.</exception>
    public UiThreadHost()
    {
        this.uiThread = new Thread(this.RunMessageLoop)
        {
            IsBackground = true,
            Name = "UiThreadHost"
        };

        this.uiThread.SetApartmentState(ApartmentState.STA);
        this.uiThread.Start();

        if (!this.ready.Wait(TimeSpan.FromSeconds(30)))
        {
            throw new TimeoutException("The UI thread did not come up.");
        }

        if (this.startupException is not null)
        {
            throw new InvalidOperationException("The UI thread failed to start.", this.startupException);
        }
    }

    /// <summary>
    /// Gets the form that owns the window handle.
    /// </summary>
    public Form Form => this.form;

    /// <summary>
    /// Gets the managed id of the UI thread, so that a test can tell on which thread its code ran.
    /// </summary>
    public int UiThreadId => this.uiThread.ManagedThreadId;

    /// <summary>
    /// Runs the given code on the UI thread and waits for it.
    /// </summary>
    /// <param name="code">The code.</param>
    public void RunOnUiThread(Action code)
    {
        this.form.Invoke(code);
    }

    /// <inheritdoc cref="IDisposable"/>
    /// <seealso cref="IDisposable"/>
    public void Dispose()
    {
        if (this.disposed)
        {
            return;
        }

        this.disposed = true;

        if (this.uiThread.IsAlive)
        {
            // The form is disposed on its own thread, then the message loop ends. Anything else would destroy the
            // window handle from a foreign thread
            this.form.BeginInvoke(() =>
            {
                this.form.Dispose();
                Application.ExitThread();
            });

            this.uiThread.Join(TimeSpan.FromSeconds(30));
        }

        if (!this.form.IsDisposed)
        {
            this.form.Dispose();
        }

        this.ready.Dispose();
    }

    /// <summary>
    /// Creates the form on the UI thread and runs the message loop until <see cref="Dispose"/> ends it.
    /// </summary>
    private void RunMessageLoop()
    {
        try
        {
            this.form = new Form();

            // Reading the handle creates it without showing the form
            _ = this.form.Handle;
        }
        catch (Exception exception)
        {
            this.startupException = exception;
            return;
        }
        finally
        {
            this.ready.Set();
        }

        Application.Run();
    }
}
