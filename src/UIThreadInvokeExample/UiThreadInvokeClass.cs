// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UiThreadInvokeClass.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The UI thread invoke class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace UIThreadInvokeExample;

/// <summary>
/// The UI thread invoke class.
/// </summary>
public static class UiThreadInvokeClass
{
    /// <summary>
    /// Invokes the UI from a background task.
    /// </summary>
    /// <param name="control">The control.</param>
    /// <param name="code">The code.</param>
    public static void UiThreadInvoke(this Control control, Action code)
    {
        // A control that is already gone cannot marshal anything. This is the normal case when a
        // worker reaches this call after the form was closed
        if (control.IsDisposed || control.Disposing)
        {
            return;
        }

        if (control.InvokeRequired)
        {
            try
            {
                control.Invoke(code);
            }
            catch (Exception exception) when (exception is ObjectDisposedException or InvalidOperationException
                && (control.IsDisposed || control.Disposing || !control.IsHandleCreated))
            {
                // The form was closed after the check above, while the call was already queued, so
                // the window handle is gone. There is no GUI left to update, the run ends here.
                // The condition keeps this narrow: an exception thrown by the invoked code itself
                // still travels on, because the control is alive in that case
            }

            return;
        }

        code.Invoke();
    }
}
