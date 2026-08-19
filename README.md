UIThreadInvokeExample
====================================

UIThreadInvokeExample is an example executable to check how to invoke a GUI action from a BackgroundWorker or Thread.

[![Build status](https://ci.appveyor.com/api/projects/status/w0m5a7x272r0depq?svg=true)](https://ci.appveyor.com/project/SeppPenner/uithreadinvokeexample)
[![GitHub issues](https://img.shields.io/github/issues/SeppPenner/UIThreadInvokeExample.svg)](https://github.com/SeppPenner/UIThreadInvokeExample/issues)
[![GitHub forks](https://img.shields.io/github/forks/SeppPenner/UIThreadInvokeExample.svg)](https://github.com/SeppPenner/UIThreadInvokeExample/network)
[![GitHub stars](https://img.shields.io/github/stars/SeppPenner/UIThreadInvokeExample.svg)](https://github.com/SeppPenner/UIThreadInvokeExample/stargazers)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](https://raw.githubusercontent.com/SeppPenner/UIThreadInvokeExample/master/License.txt)
[![Known Vulnerabilities](https://snyk.io/test/github/SeppPenner/UIThreadInvokeExample/badge.svg)](https://snyk.io/test/github/SeppPenner/UIThreadInvokeExample)
[![Blogger](https://img.shields.io/badge/Follow_me_on-blogger-orange)](https://franzhuber23.blogspot.de/)
[![Patreon](https://img.shields.io/badge/Patreon-F96854?logo=patreon&logoColor=white)](https://patreon.com/SeppPennerOpenSourceDevelopment)
[![PayPal](https://img.shields.io/badge/PayPal-00457C?logo=paypal&logoColor=white)](https://paypal.me/th070795)

## Basic usage
```csharp
// UiThreadInvoke is an extension method on Control, so it works on a form and on any control.
private void DoWork(object? sender, DoWorkEventArgs e)
{
    // Runs on the UI thread, no matter which thread got here.
    this.UiThreadInvoke(() => this.labelTest.Text = "Working...");

    var result = SomethingExpensive();

    this.UiThreadInvoke(
        () =>
        {
            // Reading a control is a cross thread access as well, not only writing one.
            var text = this.textBoxTest.Text;
            this.labelTest.Text = string.Concat(text, " ", result);
        });
}
```

## Additional information
The whole example is the extension method in [UiThreadInvokeClass.cs](https://github.com/SeppPenner/UIThreadInvokeExample/blob/master/src/UIThreadInvokeExample/UiThreadInvokeClass.cs),
which is a single file to copy. It marshals the code onto the UI thread when the calling thread is
not the one that owns the window handle, and it runs the code directly when it already is. A control
that is disposed makes the call end without running the code, which is the case a worker runs into
when the form was closed while the work was still going.

[UIThreadInvokeTest.cs](https://github.com/SeppPenner/UIThreadInvokeExample/blob/master/src/UIThreadInvokeExample/UIThreadInvokeTest.cs)
shows the same work twice, once in a `BackgroundWorker` and once in a plain `Thread`. The worker
brings two things the thread does not have: a cancellation flag, and `ProgressChanged`, which is
raised on the thread that called `RunWorkerAsync` and therefore needs no `UiThreadInvoke` at all.
Everything the plain thread touches has to be marshalled by hand.

Change history
--------------

See the [Changelog](https://github.com/SeppPenner/UIThreadInvokeExample/blob/master/Changelog.md).