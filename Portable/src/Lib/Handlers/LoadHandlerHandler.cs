// <copyright file="LoadHandlerHandler.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Managed implementation of cef_load_handler_t used to track page load state
// during conversion.
// </summary>

namespace Syncfusion.HtmlConverter.Lib.Handlers
{
    using System;
    using System.Runtime.InteropServices;
    using System.Threading;

    /// <summary>
    /// Implementation of <c>cef_load_handler_t</c>. Tracks main-frame load end
    /// and load errors so the engine can sequence: navigate → wait for load →
    /// print to PDF.
    /// </summary>
    internal sealed class LoadHandlerHandler : CefHandlerBase
    {
        /// <summary>Delegate for on_loading_state_change.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnLoadingStateChangeDelegate(IntPtr self, IntPtr browser, int isLoading, int canGoBack, int canGoForward);

        /// <summary>Delegate for on_load_start.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnLoadStartDelegate(IntPtr self, IntPtr browser, IntPtr frame, int transitionType);

        /// <summary>Delegate for on_load_end.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnLoadEndDelegate(IntPtr self, IntPtr browser, IntPtr frame, int httpStatusCode);

        /// <summary>Delegate for on_load_error.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnLoadErrorDelegate(IntPtr self, IntPtr browser, IntPtr frame, int errorCode, IntPtr errorText, IntPtr failedUrl);

        /// <summary>
        /// Set when the main frame finishes loading.
        /// </summary>
        private volatile bool mainFrameLoadEnd;

        /// <summary>
        /// The HTTP status code reported by the last main-frame OnLoadEnd.
        /// </summary>
        private int httpStatusCode;

        /// <summary>
        /// Set when a load error occurred in the main frame.
        /// </summary>
        private volatile bool loadError;

        /// <summary>
        /// The error code of the last main-frame OnLoadError.
        /// </summary>
        private int errorCode;

        /// <summary>
        /// The URL that failed to load.
        /// </summary>
        private string failedUrl;

        /// <summary>
        /// Synchronization gate for the load-end event.
        /// </summary>
        private ManualResetEventSlim loadEndEvent;

        /// <summary>
        /// The frame pointer seen at main-frame load end; used by the engine to
        /// execute scripts without re-acquiring the frame.
        /// </summary>
        private IntPtr mainFramePointer;

        /// <summary>
        /// Initializes a new instance of the <see cref="LoadHandlerHandler"/> class.
        /// </summary>
        public LoadHandlerHandler()
            : base(Marshal.SizeOf<CefLoadHandler>())
        {
            this.loadEndEvent = new ManualResetEventSlim(false);
            this.WriteBase(Marshal.SizeOf<CefLoadHandler>());

            this.WriteFunctionPointer(
                Offset<CefLoadHandler>(nameof(CefLoadHandler.OnLoadingStateChange)),
                this.Root(new OnLoadingStateChangeDelegate(this.OnLoadingStateChange)));
            this.WriteFunctionPointer(
                Offset<CefLoadHandler>(nameof(CefLoadHandler.OnLoadStart)),
                this.Root(new OnLoadStartDelegate(this.OnLoadStart)));
            this.WriteFunctionPointer(
                Offset<CefLoadHandler>(nameof(CefLoadHandler.OnLoadEnd)),
                this.Root(new OnLoadEndDelegate(this.OnLoadEnd)));
            this.WriteFunctionPointer(
                Offset<CefLoadHandler>(nameof(CefLoadHandler.OnLoadError)),
                this.Root(new OnLoadErrorDelegate(this.OnLoadError)));
        }

        /// <summary>
        /// Gets a value indicating whether the main frame finished loading.
        /// </summary>
        internal bool MainFrameLoadEnd
        {
            get { return this.mainFrameLoadEnd; }
        }

        /// <summary>
        /// Gets the HTTP status from the last main-frame load end.
        /// </summary>
        internal int HttpStatusCode
        {
            get { return this.httpStatusCode; }
        }

        /// <summary>
        /// Gets a value indicating whether a main-frame load error occurred.
        /// </summary>
        internal bool LoadError
        {
            get { return this.loadError; }
        }

        /// <summary>
        /// Gets the error code of the last main-frame load error.
        /// </summary>
        internal int ErrorCode
        {
            get { return this.errorCode; }
        }

        /// <summary>
        /// Gets the URL that failed to load.
        /// </summary>
        internal string FailedUrl
        {
            get { return this.failedUrl; }
        }

        /// <summary>
        /// Gets the wait handle signaled when the main frame finishes loading.
        /// </summary>
        internal ManualResetEventSlim LoadEndEvent
        {
            get { return this.loadEndEvent; }
        }

        /// <summary>
        /// Gets the main frame pointer captured at load end.
        /// </summary>
        internal IntPtr MainFramePointer
        {
            get { return this.mainFramePointer; }
        }

        /// <summary>
        /// Resets tracking state before a new navigation.
        /// </summary>
        internal void Reset()
        {
            this.mainFrameLoadEnd = false;
            this.loadError = false;
            this.httpStatusCode = 0;
            this.errorCode = 0;
            this.failedUrl = null;
            this.mainFramePointer = IntPtr.Zero;
            this.loadEndEvent.Reset();
        }

        /// <summary>
        /// on_loading_state_change implementation.
        /// </summary>
        private void OnLoadingStateChange(IntPtr self, IntPtr browser, int isLoading, int canGoBack, int canGoForward)
        {
            // Intentionally empty; load end tracking is handled in OnLoadEnd.
        }

        /// <summary>
        /// on_load_start implementation.
        /// </summary>
        private void OnLoadStart(IntPtr self, IntPtr browser, IntPtr frame, int transitionType)
        {
            // No action required.
        }

        /// <summary>
        /// on_load_end implementation.
        /// </summary>
        private void OnLoadEnd(IntPtr self, IntPtr browser, IntPtr frame, int httpStatusCode)
        {
            if (frame == IntPtr.Zero)
            {
                return;
            }

            // Only react to the main frame; is_main is the first pointer after base in cef_frame_t? No:
            // it is a function, so read through the frame wrapper.
            using (CefFrameObject frameObject = new CefFrameObject(frame))
            {
                if (!frameObject.IsMain())
                {
                    return;
                }
            }

            this.mainFrameLoadEnd = true;
            this.httpStatusCode = httpStatusCode;
            this.loadEndEvent.Set();
        }

        /// <summary>
        /// on_load_error implementation.
        /// </summary>
        private void OnLoadError(IntPtr self, IntPtr browser, IntPtr frame, int errorCode, IntPtr errorText, IntPtr failedUrl)
        {
            using (CefFrameObject frameObject = new CefFrameObject(frame))
            {
                if (!frameObject.IsMain())
                {
                    return;
                }
            }

            this.loadError = true;
            this.errorCode = errorCode;
            this.failedUrl = failedUrl == IntPtr.Zero
                ? string.Empty
                : Marshal.PtrToStringUni(failedUrl);
            this.loadEndEvent.Set();
        }

        /// <summary>
        /// Releases the wait handle along with the native struct.
        /// </summary>
        /// <param name="disposing">true when called from Dispose.</param>
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && this.loadEndEvent != null)
            {
                this.loadEndEvent.Dispose();
                this.loadEndEvent = null;
            }
        }
    }
}