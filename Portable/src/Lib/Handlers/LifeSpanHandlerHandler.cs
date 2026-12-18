// <copyright file="LifeSpanHandlerHandler.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Managed implementation of cef_life_span_handler_t tracking browser creation
// and close events.
// </summary>

namespace Syncfusion.HtmlConverter.Lib.Handlers
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// Implementation of <c>cef_life_span_handler_t</c>. The engine sets
    /// <c>on_before_popup</c> to return 1 (cancel) so no popups are spawned during
    /// headless conversion, and tracks browser close via <c>on_before_close</c>.
    /// </summary>
    internal sealed class LifeSpanHandlerHandler : CefHandlerBase
    {
        /// <summary>Delegate for on_before_popup.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int OnBeforePopupDelegate(IntPtr self, IntPtr browser, IntPtr frame, int popupId, IntPtr targetUrl, IntPtr targetFrameName, int targetDisposition, int userGesture, IntPtr popupFeatures, IntPtr windowInfo, IntPtr client, IntPtr settings, IntPtr extraInfo, IntPtr noJavascriptAccess);

        /// <summary>Delegate for on_before_dev_tools_popup.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnBeforeDevToolsPopupDelegate(IntPtr self, IntPtr browser, IntPtr windowInfo, IntPtr client, IntPtr settings, IntPtr extraInfo, IntPtr useDefaultWindow);

        /// <summary>Delegate for on_after_created.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnAfterCreatedDelegate(IntPtr self, IntPtr browser);

        /// <summary>Delegate for do_close.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int DoCloseDelegate(IntPtr self, IntPtr browser);

        /// <summary>Delegate for on_before_close.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnBeforeCloseDelegate(IntPtr self, IntPtr browser);

        /// <summary>
        /// Set when on_after_created has been received.
        /// </summary>
        private volatile bool afterCreated;

        /// <summary>
        /// Set when on_before_close has been received.
        /// </summary>
        private volatile bool beforeClose;

        /// <summary>
        /// Browser pointer delivered by on_after_created (async create path).
        /// </summary>
        private IntPtr createdBrowser;

        /// <summary>
        /// Synchronization gate for lifecycle events.
        /// </summary>
        private System.Threading.ManualResetEventSlim lifecycleEvent;

        /// <summary>
        /// Initializes a new instance of the <see cref="LifeSpanHandlerHandler"/> class.
        /// </summary>
        public LifeSpanHandlerHandler()
            : base(Marshal.SizeOf<CefLifeSpanHandler>())
        {
            this.lifecycleEvent = new System.Threading.ManualResetEventSlim(false);
            this.WriteBase(Marshal.SizeOf<CefLifeSpanHandler>());

            this.WriteFunctionPointer(
                Offset<CefLifeSpanHandler>(nameof(CefLifeSpanHandler.OnBeforePopup)),
                this.Root(new OnBeforePopupDelegate(this.OnBeforePopup)));
            this.WriteFunctionPointer(
                Offset<CefLifeSpanHandler>(nameof(CefLifeSpanHandler.OnBeforeDevToolsPopup)),
                this.Root(new OnBeforeDevToolsPopupDelegate(this.OnBeforeDevToolsPopup)));
            this.WriteFunctionPointer(
                Offset<CefLifeSpanHandler>(nameof(CefLifeSpanHandler.OnAfterCreated)),
                this.Root(new OnAfterCreatedDelegate(this.OnAfterCreated)));
            this.WriteFunctionPointer(
                Offset<CefLifeSpanHandler>(nameof(CefLifeSpanHandler.DoClose)),
                this.Root(new DoCloseDelegate(this.DoClose)));
            this.WriteFunctionPointer(
                Offset<CefLifeSpanHandler>(nameof(CefLifeSpanHandler.OnBeforeClose)),
                this.Root(new OnBeforeCloseDelegate(this.OnBeforeClose)));
        }

        /// <summary>
        /// Gets a value indicating whether on_after_created was received.
        /// </summary>
        internal bool AfterCreated
        {
            get { return this.afterCreated; }
        }

        /// <summary>
        /// Gets a value indicating whether on_before_close was received.
        /// </summary>
        internal bool BeforeClose
        {
            get { return this.beforeClose; }
        }

        /// <summary>
        /// Gets a wait handle set on lifecycle transitions.
        /// </summary>
        internal System.Threading.ManualResetEventSlim LifecycleEvent
        {
            get { return this.lifecycleEvent; }
        }

        /// <summary>
        /// Gets the browser pointer delivered by on_after_created; valid only
        /// after <see cref="AfterCreated"/> is set.
        /// </summary>
        internal IntPtr CreatedBrowser
        {
            get { return this.createdBrowser; }
        }

        /// <summary>
        /// Resets the tracked lifecycle state.
        /// </summary>
        internal void Reset()
        {
            this.afterCreated = false;
            this.beforeClose = false;
            this.createdBrowser = IntPtr.Zero;
            this.lifecycleEvent.Reset();
        }

        /// <summary>
        /// on_before_popup: cancel popup creation during headless conversion.
        /// </summary>
        private int OnBeforePopup(IntPtr self, IntPtr browser, IntPtr frame, int popupId, IntPtr targetUrl, IntPtr targetFrameName, int targetDisposition, int userGesture, IntPtr popupFeatures, IntPtr windowInfo, IntPtr client, IntPtr settings, IntPtr extraInfo, IntPtr noJavascriptAccess)
        {
            return 1;
        }

        /// <summary>
        /// on_before_dev_tools_popup: allow defaults.
        /// </summary>
        private void OnBeforeDevToolsPopup(IntPtr self, IntPtr browser, IntPtr windowInfo, IntPtr client, IntPtr settings, IntPtr extraInfo, IntPtr useDefaultWindow)
        {
        }

        /// <summary>
        /// on_after_created: record creation and capture the new browser pointer
        /// so the engine can adopt it when the browser was created via the
        /// asynchronous cef_browser_host_create_browser path.
        /// </summary>
        private void OnAfterCreated(IntPtr self, IntPtr browser)
        {
            this.createdBrowser = browser;
            this.afterCreated = true;
            this.lifecycleEvent.Set();
        }

        /// <summary>
        /// do_close: allow the default close flow.
        /// </summary>
        private int DoClose(IntPtr self, IntPtr browser)
        {
            return 0;
        }

        /// <summary>
        /// on_before_close: record close.
        /// </summary>
        private void OnBeforeClose(IntPtr self, IntPtr browser)
        {
            this.beforeClose = true;
            this.lifecycleEvent.Set();
        }

        /// <summary>
        /// Releases the lifecycle wait handle along with the native struct.
        /// </summary>
        /// <param name="disposing">true when called from Dispose.</param>
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && this.lifecycleEvent != null)
            {
                this.lifecycleEvent.Dispose();
                this.lifecycleEvent = null;
            }
        }
    }
}