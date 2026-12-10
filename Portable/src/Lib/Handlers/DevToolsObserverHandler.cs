// <copyright file="DevToolsObserverHandler.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Managed implementation of cef_dev_tools_message_observer_t capturing DevTools
// method results and events.
// </summary>

namespace Syncfusion.HtmlConverter.Lib.Handlers
{
    using System;
    using System.Collections.Concurrent;
    using System.Runtime.InteropServices;
    using System.Text;
    using System.Threading;

    /// <summary>
    /// Implementation of <c>cef_dev_tools_message_observer_t</c> capturing the
    /// results of DevTools method calls. Results are keyed by message id and
    /// surfaced as raw JSON strings.
    /// </summary>
    internal sealed class DevToolsObserverHandler : CefHandlerBase
    {
        /// <summary>Delegate for on_dev_tools_message.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int OnDevToolsMessageDelegate(IntPtr self, IntPtr browser, IntPtr message, UIntPtr messageSize);

        /// <summary>Delegate for on_dev_tools_method_result.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnDevToolsMethodResultDelegate(IntPtr self, IntPtr browser, int messageId, int success, IntPtr result, UIntPtr resultSize);

        /// <summary>Delegate for on_dev_tools_event.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnDevToolsEventDelegate(IntPtr self, IntPtr browser, IntPtr method, IntPtr parameters, UIntPtr parametersSize);

        /// <summary>Delegate for on_dev_tools_agent_attached.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnDevToolsAgentAttachedDelegate(IntPtr self, IntPtr browser);

        /// <summary>Delegate for on_dev_tools_agent_detached.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnDevToolsAgentDetachedDelegate(IntPtr self, IntPtr browser);

        /// <summary>
        /// Pending method results keyed by message id; values are JSON payloads.
        /// </summary>
        private readonly ConcurrentDictionary<int, string> results = new ConcurrentDictionary<int, string>();

        /// <summary>
        /// Per-id completion signals so callers can block until a result arrives.
        /// </summary>
        private readonly ConcurrentDictionary<int, ManualResetEventSlim> signals = new ConcurrentDictionary<int, ManualResetEventSlim>();

        /// <summary>
        /// Counter issuing unique message ids.
        /// </summary>
        private int messageCounter;

        /// <summary>
        /// Initializes a new instance of the <see cref="DevToolsObserverHandler"/> class.
        /// </summary>
        public DevToolsObserverHandler()
            : base(Marshal.SizeOf<CefDevToolsMessageObserver>())
        {
            this.WriteBase(Marshal.SizeOf<CefDevToolsMessageObserver>());

            this.WriteFunctionPointer(
                Offset<CefDevToolsMessageObserver>(nameof(CefDevToolsMessageObserver.OnDevToolsMessage)),
                this.Root(new OnDevToolsMessageDelegate(this.OnDevToolsMessage)));
            this.WriteFunctionPointer(
                Offset<CefDevToolsMessageObserver>(nameof(CefDevToolsMessageObserver.OnDevToolsMethodResult)),
                this.Root(new OnDevToolsMethodResultDelegate(this.OnDevToolsMethodResult)));
            this.WriteFunctionPointer(
                Offset<CefDevToolsMessageObserver>(nameof(CefDevToolsMessageObserver.OnDevToolsEvent)),
                this.Root(new OnDevToolsEventDelegate(this.OnDevToolsEvent)));
            this.WriteFunctionPointer(
                Offset<CefDevToolsMessageObserver>(nameof(CefDevToolsMessageObserver.OnDevToolsAgentAttached)),
                this.Root(new OnDevToolsAgentAttachedDelegate(this.OnDevToolsAgentAttached)));
            this.WriteFunctionPointer(
                Offset<CefDevToolsMessageObserver>(nameof(CefDevToolsMessageObserver.OnDevToolsAgentDetached)),
                this.Root(new OnDevToolsAgentDetachedDelegate(this.OnDevToolsAgentDetached)));
        }

        /// <summary>
        /// Starts a new method call and returns its message id.
        /// </summary>
        /// <returns>A new unique message id for the call.</returns>
        internal int BeginCall()
        {
            int id = Interlocked.Increment(ref this.messageCounter);
            this.results.TryRemove(id, out _);
            this.signals[id] = new ManualResetEventSlim(false);
            return id;
        }

        /// <summary>
        /// Waits for the result of the given message id.
        /// </summary>
        /// <param name="messageId">Message id issued by <see cref="BeginCall"/>.</param>
        /// <param name="timeoutMs">Timeout in milliseconds.</param>
        /// <returns>The JSON result payload; null on timeout.</returns>
        internal string WaitForResult(int messageId, int timeoutMs)
        {
            return this.WaitForResult(messageId, timeoutMs, null);
        }

        /// <summary>
        /// Waits for the result of the given message id while keeping the CEF
        /// message loop alive between polls. Required for DevTools calls whose
        /// completion depends on browser work scheduled on the caller's thread
        /// (e.g. Page.captureScreenshot in windowless mode).
        /// </summary>
        /// <param name="messageId">Message id issued by <see cref="BeginCall"/>.</param>
        /// <param name="timeoutMs">Timeout in milliseconds.</param>
        /// <param name="pump">Optional action invoked while waiting; pumps the CEF message loop.</param>
        /// <returns>The JSON result payload; null on timeout.</returns>
        internal string WaitForResult(int messageId, int timeoutMs, Action pump)
        {
            return this.WaitForResult(messageId, timeoutMs, pump, null);
        }

        /// <summary>
        /// Waits for the result of the given message id while keeping the CEF
        /// message loop alive, aborting early when the supplied check reports
        /// the renderer has died (no result can ever arrive in that state).
        /// </summary>
        /// <param name="messageId">Message id issued by <see cref="BeginCall"/>.</param>
        /// <param name="timeoutMs">Timeout in milliseconds.</param>
        /// <param name="pump">Optional action invoked while waiting; pumps the CEF message loop.</param>
        /// <param name="abortWhen">Optional early-abort check consulted every poll.</param>
        /// <returns>The JSON result payload; null on timeout or abort.</returns>
        internal string WaitForResult(int messageId, int timeoutMs, Action pump, Func<bool> abortWhen)
        {
            if (!this.signals.TryGetValue(messageId, out ManualResetEventSlim signal))
            {
                return null;
            }

            try
            {
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                while (!signal.IsSet && stopwatch.ElapsedMilliseconds < timeoutMs)
                {
                    if (abortWhen != null && abortWhen())
                    {
                        return null;
                    }

                    if (pump != null)
                    {
                        pump();
                    }
                    else
                    {
                        signal.Wait(Math.Min(50, Math.Max(1, timeoutMs - (int)stopwatch.ElapsedMilliseconds)));
                    }

                    if (pump != null)
                    {
                        signal.Wait(10);
                    }
                }

                if (!signal.IsSet)
                {
                    return null;
                }

                return this.results.TryGetValue(messageId, out string result) ? result : null;
            }
            finally
            {
                // Remove the consumed payload so completed calls do not
                // accumulate in the results dictionary (each payload is a JSON
                // string; keeping every result for the process lifetime was a
                // slow managed-memory leak across conversions).
                this.results.TryRemove(messageId, out _);

                if (this.signals.TryRemove(messageId, out ManualResetEventSlim removed))
                {
                    removed.Dispose();
                }
            }
        }

        /// <summary>
        /// on_dev_tools_message: capture everything; return 0 so results are also
        /// routed to the specific callbacks.
        /// </summary>
        private int OnDevToolsMessage(IntPtr self, IntPtr browser, IntPtr message, UIntPtr messageSize)
        {
            return 0;
        }

        /// <summary>
        /// on_dev_tools_method_result: store the JSON payload for the message id.
        /// </summary>
        private void OnDevToolsMethodResult(IntPtr self, IntPtr browser, int messageId, int success, IntPtr result, UIntPtr resultSize)
        {
            string payload = ReadUtf8(result, resultSize);
            this.results[messageId] = payload;

            if (this.signals.TryGetValue(messageId, out ManualResetEventSlim signal))
            {
                signal.Set();
            }
        }

        /// <summary>
        /// on_dev_tools_event: not consumed by the engine.
        /// </summary>
        private void OnDevToolsEvent(IntPtr self, IntPtr browser, IntPtr method, IntPtr parameters, UIntPtr parametersSize)
        {
        }

        /// <summary>
        /// on_dev_tools_agent_attached: no action required.
        /// </summary>
        private void OnDevToolsAgentAttached(IntPtr self, IntPtr browser)
        {
        }

        /// <summary>
        /// on_dev_tools_agent_detached: no action required.
        /// </summary>
        private void OnDevToolsAgentDetached(IntPtr self, IntPtr browser)
        {
        }

        /// <summary>
        /// Reads a UTF-8 buffer supplied by native code into a managed string.
        /// </summary>
        private static string ReadUtf8(IntPtr buffer, UIntPtr size)
        {
            if (buffer == IntPtr.Zero || size == UIntPtr.Zero)
            {
                return null;
            }

            int length = checked((int)size);
            byte[] bytes = new byte[length];
            Marshal.Copy(buffer, bytes, 0, length);
            return Encoding.UTF8.GetString(bytes);
        }
    }
}