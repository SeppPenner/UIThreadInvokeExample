// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UiThreadInvokeClassTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="UiThreadInvokeClass" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace UIThreadInvokeExample.Tests;

/// <summary>
/// A class to test the <see cref="UiThreadInvokeClass"/> class.
/// </summary>
[TestClass]
public class UiThreadInvokeClassTests
{
    /// <summary>
    /// Checks whether code that is already running on the UI thread is run right there, without a detour over
    /// <see cref="Control.Invoke(Action)"/>.
    /// </summary>
    [TestMethod]
    public void UiThreadInvokeOnTheUiThreadRunsTheCodeOnTheUiThread()
    {
        using var host = new UiThreadHost();
        var threadId = 0;

        host.RunOnUiThread(() => host.Form.UiThreadInvoke(() => threadId = Environment.CurrentManagedThreadId));

        Assert.AreEqual(host.UiThreadId, threadId, "The code did not run on the UI thread.");
    }

    /// <summary>
    /// Checks whether code that is handed in from another thread ends up on the UI thread. This is the whole point
    /// of the example: touching a control from the calling thread would raise a cross thread exception.
    /// </summary>
    [TestMethod]
    public void UiThreadInvokeFromAnotherThreadRunsTheCodeOnTheUiThread()
    {
        using var host = new UiThreadHost();
        var threadId = 0;

        host.Form.UiThreadInvoke(() => threadId = Environment.CurrentManagedThreadId);

        Assert.AreEqual(host.UiThreadId, threadId, "The code did not run on the UI thread.");
        Assert.AreNotEqual(Environment.CurrentManagedThreadId, threadId, "The code ran on the calling thread.");
    }

    /// <summary>
    /// Checks whether a control that is already disposed makes the call end without running the code and without
    /// throwing. That is the case a worker runs into when it reaches the call after the form was closed.
    /// </summary>
    [TestMethod]
    public void UiThreadInvokeOnADisposedControlDoesNotRunTheCode()
    {
        using var host = new UiThreadHost();
        var form = host.Form;
        host.Dispose();
        var codeRan = false;

        form.UiThreadInvoke(() => codeRan = true);

        Assert.IsTrue(form.IsDisposed, "The form was expected to be disposed.");
        Assert.IsFalse(codeRan, "The code must not run on a disposed control.");
    }

    /// <summary>
    /// Checks whether an exception thrown by the invoked code still reaches the caller. The call swallows
    /// <see cref="InvalidOperationException"/> only while the control really is gone, so a live control must let
    /// this one through instead of hiding a real error.
    /// </summary>
    [TestMethod]
    public void UiThreadInvokeLetsAnExceptionFromTheCodeTravel()
    {
        using var host = new UiThreadHost();

        Assert.ThrowsExactly<InvalidOperationException>(
            () => host.Form.UiThreadInvoke(() => throw new InvalidOperationException("From the invoked code.")));
    }

    /// <summary>
    /// Checks whether a control without a window handle runs the code on the calling thread. There is nothing to
    /// marshal to in that case, so <see cref="Control.InvokeRequired"/> reports false no matter which thread asks.
    /// A control only gets its handle once it is shown or once the handle is read.
    /// </summary>
    [TestMethod]
    public void UiThreadInvokeWithoutAWindowHandleRunsTheCodeOnTheCallingThread()
    {
        using var control = new Control();
        var threadId = 0;

        control.UiThreadInvoke(() => threadId = Environment.CurrentManagedThreadId);

        Assert.IsFalse(control.IsHandleCreated, "The control was not supposed to have a window handle.");
        Assert.AreEqual(Environment.CurrentManagedThreadId, threadId, "The code did not run on the calling thread.");
    }
}
