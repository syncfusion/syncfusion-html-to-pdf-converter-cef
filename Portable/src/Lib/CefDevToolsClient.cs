// <copyright file="CefDevToolsHelper.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Implements DevTools protocol calls over the CEF C API. Used by the engine for
// script evaluation, emulated media, layout metrics and PNG screenshots.
// </summary>

namespace Syncfusion.HtmlConverter.Lib
{
    using System;
    using System.Runtime.InteropServices;
    using Syncfusion.HtmlConverter.Lib.Handlers;

    /// <summary>
    /// Bridges a single DevTools method call to a pending result captured by a
    /// registered message observer. The observer stores the result payload for
    /// the message id issued by execute_dev_tools_method.
    /// </summary>
    internal sealed class CefDevToolsClient : IDisposable
    {
        /// <summary>Delegate for add_dev_tools_message_observer.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr AddDevToolsMessageObserverDelegate(IntPtr self, IntPtr observer);

        /// <summary>Delegate for execute_dev_tools_method.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int ExecuteDevToolsMethodDelegate(IntPtr self, int messageId, ref CefStringUtf16 method, IntPtr paramsPtr);

        /// <summary>
        /// Raw cef_browser_host_t pointer obtained from the owning browser.
        /// </summary>
        private readonly CefBrowserHostObject host;

        /// <summary>
        /// Early-abort check consulted while waiting for DevTools results;
        /// returns true when the renderer has died and no result can arrive.
        /// </summary>
        internal Func<bool> AbortPendingResultsWhen;

        /// <summary>
        /// Managed observer implementation.
        /// </summary>
        private DevToolsObserverHandler observer;

        /// <summary>
        /// Registration handle returned by add_dev_tools_message_observer; kept
        /// alive so the observer stays registered with the browser.
        /// </summary>
        private IntPtr registration;

        /// <summary>
        /// Initializes a new instance of the <see cref="CefDevToolsClient"/> class.
        /// </summary>
        /// <param name="host">Browser host object owning the DevTools agent.</param>
        internal CefDevToolsClient(CefBrowserHostObject host)
        {
            this.host = host;
            this.observer = new DevToolsObserverHandler();
            this.registration = this.AddObserver();
        }

        /// <summary>
        /// Internal wrapper for observer state so the handler can push results in.
        /// </summary>
        internal DevToolsObserverHandler Observer
        {
            get { return this.observer; }
        }

        /// <summary>
        /// Registers the observer with the browser host.
        /// </summary>
        /// <returns>The registration pointer (cef_registration_t).</returns>
        private IntPtr AddObserver()
        {
            IntPtr fn = Marshal.ReadIntPtr(
                this.host.Pointer,
                Marshal.OffsetOf<CefBrowserHost>(nameof(CefBrowserHost.AddDevToolsMessageObserver)).ToInt32());
            var add = Marshal.GetDelegateForFunctionPointer<AddDevToolsMessageObserverDelegate>(fn);
            return add(this.host.Pointer, this.observer.Pointer);
        }

        /// <summary>
        /// Executes a DevTools method and awaits the result payload.
        /// </summary>
        /// <param name="method">Method name, e.g. "Runtime.evaluate".</param>
        /// <param name="parametersJson">JSON object literal with parameters, or null.</param>
        /// <param name="timeoutMs">Timeout waiting for the result.</param>
        /// <returns>The JSON result payload, or null on timeout or rejection.</returns>
        internal string ExecuteMethod(string method, string parametersJson, int timeoutMs)
        {
            int messageId = this.observer.BeginCall();
            IntPtr paramsPtr = IntPtr.Zero;
            try
            {
                if (!string.IsNullOrEmpty(parametersJson))
                {
                    paramsPtr = CefJsonHelper.ParseJsonToDictionary(parametersJson);
                    if (paramsPtr == IntPtr.Zero)
                    {
                        return null;
                    }
                }

                int assigned = this.InvokeExecute(method, messageId, paramsPtr);
                if (assigned == 0)
                {
                    // Not submitted (wrong thread or invalid method); nothing to await.
                    return null;
                }

                // Pump the CEF message loop while waiting: the result may only be
                // delivered after browser work scheduled on this thread runs
                // (windowless rendering, screenshot production, reloads).
                return this.observer.WaitForResult(
                    messageId, timeoutMs, CefRuntime.PumpMessageLoop, this.AbortPendingResultsWhen);
            }
            finally
            {
                if (paramsPtr != IntPtr.Zero)
                {
                    CefObject.NativeBase.Release(paramsPtr);
                }
            }
        }

        /// <summary>
        /// Low-level wrapper for execute_dev_tools_method with native strings.
        /// execute_dev_tools_method returns the assigned message ID only when
        /// called on the browser process UI thread (it silently returns 0 on
        /// any other thread). Under the external pump the engine thread IS the
        /// UI thread, but under multi-threaded message loop CEF owns the UI
        /// thread internally, so the call must be posted there via
        /// cef_post_task(TID_UI, task).
        /// </summary>
        private int InvokeExecute(string method, int messageId, IntPtr paramsPtr)
        {
            if (CefRuntime.UseMultiThreadedMessageLoop && CefNativeMethods.CefCurrentlyOn(CefThreadId.TID_UI) == 0)
            {
                // Post onto CEF's internal UI thread and wait for execution.
                int assigned = 0;
                var task = new Handlers.CefTask(delegate
                {
                    assigned = this.InvokeExecuteInline(method, messageId, paramsPtr);
                });
                using (task)
                {
                    task.PostAndWait(CefThreadId.TID_UI);
                }

                return assigned;
            }

            return this.InvokeExecuteInline(method, messageId, paramsPtr);
        }

        /// <summary>
        /// Direct vtable call into execute_dev_tools_method. Must run on the
        /// browser process UI thread.
        /// </summary>
        private int InvokeExecuteInline(string method, int messageId, IntPtr paramsPtr)
        {
            CefStringUtf16 methodString = CefString.Wrap(method);
            try
            {
                IntPtr fn = Marshal.ReadIntPtr(
                    this.host.Pointer,
                    Marshal.OffsetOf<CefBrowserHost>(nameof(CefBrowserHost.ExecuteDevToolsMethod)).ToInt32());
                var execute = Marshal.GetDelegateForFunctionPointer<ExecuteDevToolsMethodDelegate>(fn);
                return execute(this.host.Pointer, messageId, ref methodString, paramsPtr);
            }
            finally
            {
                CefString.Free(ref methodString);
            }
        }

        /// <summary>
        /// Releases the observer registration.
        /// </summary>
        public void Dispose()
        {
            if (this.registration != IntPtr.Zero)
            {
                CefObject.NativeBase.Release(this.registration);
                this.registration = IntPtr.Zero;
            }

            if (this.observer != null)
            {
                this.observer.Dispose();
                this.observer = null;
            }
        }
    }
}