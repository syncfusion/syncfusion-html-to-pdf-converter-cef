// <copyright file="RequestHandlerHandler.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Managed implementations of cef_request_handler_t and
// cef_resource_request_handler_t providing authentication and POST/ header
// injection during conversion.
// </summary>

namespace Syncfusion.HtmlConverter.Lib.Handlers
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// Implementation of <c>cef_request_handler_t</c>. Supplies credentials via
    /// <c>get_auth_credentials</c>, and exposes a resource request handler for
    /// POST data and header injection.
    /// </summary>
    internal sealed class RequestHandlerHandler : CefHandlerBase
    {
        /// <summary>Delegate for on_before_browse.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int OnBeforeBrowseDelegate(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, int userGesture, int isRedirect);

        /// <summary>Delegate for on_open_urlfrom_tab.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int OnOpenUrlFromTabDelegate(IntPtr self, IntPtr browser, IntPtr frame, IntPtr targetUrl, int targetDisposition, int userGesture);

        /// <summary>Delegate for get_resource_request_handler.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetResourceRequestHandlerDelegate(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, int isNavigation, int isDownload, IntPtr requestInitiator, IntPtr disableDefaultHandling);

        /// <summary>Delegate for get_auth_credentials.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetAuthCredentialsDelegate(IntPtr self, IntPtr browser, IntPtr originUrl, int isProxy, IntPtr host, int port, IntPtr realm, IntPtr scheme, IntPtr callback);

        /// <summary>Delegate for on_certificate_error.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int OnCertificateErrorDelegate(IntPtr self, IntPtr browser, int certError, IntPtr requestUrl, IntPtr sslInfo, IntPtr callback);

        /// <summary>Delegate for on_select_client_certificate.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int OnSelectClientCertificateDelegate(IntPtr self, IntPtr browser, int isProxy, IntPtr host, int port, UIntPtr certificatesCount, IntPtr certificates, IntPtr callback);

        /// <summary>Delegate for on_render_view_ready.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnRenderViewReadyDelegate(IntPtr self, IntPtr browser);

        /// <summary>Delegate for on_render_process_terminated.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnRenderProcessTerminatedDelegate(IntPtr self, IntPtr browser, int status);

        /// <summary>Delegate for on_document_available_in_main_frame.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnDocumentAvailableInMainFrameDelegate(IntPtr self, IntPtr browser);

        /// <summary>
        /// Delegate signatures for the cef_auth_callback_t vtable: cont and cancel.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void AuthCallbackContDelegate(IntPtr self, IntPtr username, IntPtr password);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void AuthCallbackCancelDelegate(IntPtr self);

        /// <summary>
        /// Delegate for cef_callback_t::cont — self-only signature (no extra
        /// arguments). Sharing the auth callback shape here corrupted the stack.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void CallbackContDelegate(IntPtr self);

        /// <summary>
        /// Username for basic authentication; empty disables it.
        /// </summary>
        private string username;

        /// <summary>
        /// Set when on_render_process_terminated fires (renderer crashed or was
        /// killed). Volatile: written on a CEF thread, polled by the engine loop.
        /// </summary>
        private volatile bool rendererDied;

        /// <summary>
        /// Termination status reported by on_render_process_terminated.
        /// </summary>
        private int renderTerminationStatus;

        /// <summary>
        /// Password for basic authentication; empty disables it.
        /// </summary>
        private string password;

        /// <summary>
        /// Resource request handler instance owned by this request handler.
        /// </summary>
        private ResourceRequestHandlerHandler resourceRequestHandler;

        /// <summary>
        /// Initializes a new instance of the <see cref="RequestHandlerHandler"/> class.
        /// </summary>
        /// <param name="username">Username for authentication or empty.</param>
        /// <param name="password">Password for authentication or empty.</param>
        /// <param name="httpPostFields">POST fields to inject into the main request.</param>
        /// <param name="httpRequestHeaders">Extra request headers applied on the main request.</param>
        /// <param name="enableJavaScript">Value of the JavaScript browser setting.</param>
        public RequestHandlerHandler(string username, string password, CefConverterSettings.HttpPostFieldCollection httpPostFields, CefConverterSettings.HttpRequestHeaderCollection httpRequestHeaders)
            : base(Marshal.SizeOf<CefRequestHandler>())
        {
            this.username = username ?? string.Empty;
            this.password = password ?? string.Empty;
            this.resourceRequestHandler = new ResourceRequestHandlerHandler(httpPostFields, httpRequestHeaders);
            this.WriteBase(Marshal.SizeOf<CefRequestHandler>());

            this.WriteFunctionPointer(
                Offset<CefRequestHandler>(nameof(CefRequestHandler.OnBeforeBrowse)),
                this.Root(new OnBeforeBrowseDelegate(this.OnBeforeBrowse)));
            this.WriteFunctionPointer(
                Offset<CefRequestHandler>(nameof(CefRequestHandler.OnOpenUrlFromTab)),
                this.Root(new OnOpenUrlFromTabDelegate(this.OnOpenUrlFromTab)));
            this.WriteFunctionPointer(
                Offset<CefRequestHandler>(nameof(CefRequestHandler.GetResourceRequestHandler)),
                this.Root(new GetResourceRequestHandlerDelegate(this.OnGetResourceRequestHandler)));
            this.WriteFunctionPointer(
                Offset<CefRequestHandler>(nameof(CefRequestHandler.GetAuthCredentials)),
                this.Root(new GetAuthCredentialsDelegate(this.OnGetAuthCredentials)));
            this.WriteFunctionPointer(
                Offset<CefRequestHandler>(nameof(CefRequestHandler.OnCertificateError)),
                this.Root(new OnCertificateErrorDelegate(this.OnCertificateError)));
            this.WriteFunctionPointer(
                Offset<CefRequestHandler>(nameof(CefRequestHandler.OnSelectClientCertificate)),
                this.Root(new OnSelectClientCertificateDelegate(this.OnSelectClientCertificate)));
            this.WriteFunctionPointer(
                Offset<CefRequestHandler>(nameof(CefRequestHandler.OnRenderViewReady)),
                this.Root(new OnRenderViewReadyDelegate(this.OnRenderViewReady)));
            this.WriteFunctionPointer(
                Offset<CefRequestHandler>(nameof(CefRequestHandler.OnRenderProcessTerminated)),
                this.Root(new OnRenderProcessTerminatedDelegate(this.OnRenderProcessTerminated)));
            this.WriteFunctionPointer(
                Offset<CefRequestHandler>(nameof(CefRequestHandler.OnDocumentAvailableInMainFrame)),
                this.Root(new OnDocumentAvailableInMainFrameDelegate(this.OnDocumentAvailableInMainFrame)));
        }

        /// <summary>
        /// Gets the resource request handler instance owned by this request handler.
        /// </summary>
        internal ResourceRequestHandlerHandler ResourceRequestHandlerRef
        {
            get { return this.resourceRequestHandler; }
        }

        /// <summary>
        /// Gets a value indicating whether the renderer process terminated
        /// (crashed or was killed) at any point since the browser was created.
        /// </summary>
        internal bool RendererDied
        {
            get { return this.rendererDied; }
        }

        /// <summary>
        /// Gets the termination status reported alongside the renderer death
        /// (CEF TerminationStatus values; meaningful only after RendererDied).
        /// </summary>
        internal int RenderTerminationStatus
        {
            get { return this.renderTerminationStatus; }
        }

        /// <summary>
        /// on_before_browse: navigation request mutation is NOT possible here in
        /// CEF 119 — the exposed request is read-only (is_read_only=1) and
        /// setters silently no-op. POST navigations are instead driven by
        /// LibCefConverter via frame.load_request with a freshly created
        /// (writable) cef_request_t; see ResourceRequestHandlerHandler.
        /// CreatePostNavigationRequest.
        /// </summary>
        private int OnBeforeBrowse(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, int userGesture, int isRedirect)
        {
            return 0;
        }

        /// <summary>
        /// on_open_urlfrom_tab: allow default behavior.
        /// </summary>
        private int OnOpenUrlFromTab(IntPtr self, IntPtr browser, IntPtr frame, IntPtr targetUrl, int targetDisposition, int userGesture)
        {
            return 0;
        }

        /// <summary>
        /// get_resource_request_handler: supply the injection handler when configured.
        /// </summary>
        private IntPtr OnGetResourceRequestHandler(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, int isNavigation, int isDownload, IntPtr requestInitiator, IntPtr disableDefaultHandling)
        {
            if (this.resourceRequestHandler != null && this.resourceRequestHandler.HasInjection)
            {
                return this.resourceRequestHandler.Pointer;
            }

            return IntPtr.Zero;
        }

        /// <summary>
        /// get_auth_credentials: continue with the configured credentials for server challenges.
        /// </summary>
        private int OnGetAuthCredentials(IntPtr self, IntPtr browser, IntPtr originUrl, int isProxy, IntPtr host, int port, IntPtr realm, IntPtr scheme, IntPtr callback)
        {
            if (string.IsNullOrEmpty(this.username) || string.IsNullOrEmpty(this.password) || isProxy != 0)
            {
                // No credentials configured or the challenge is for a proxy server.
                return 0;
            }

            // cont(self, username, password) lives at the first function slot of cef_auth_callback_t.
            IntPtr contPointer = Marshal.ReadIntPtr(callback, Marshal.SizeOf<CefBaseRefCounted>());
            var cont = Marshal.GetDelegateForFunctionPointer<AuthCallbackContDelegate>(contPointer);

            IntPtr userPtr = Marshal.StringToHGlobalUni(this.username);
            IntPtr passPtr = Marshal.StringToHGlobalUni(this.password);
            IntPtr userStructPtr = IntPtr.Zero;
            IntPtr passStructPtr = IntPtr.Zero;
            try
            {
                // cef_string_t fields inside the callback are passed by const pointer; the C API
                // expects cef_string_t* values whose str member points at the raw NUL-terminated
                // UTF-16 buffer, with dtor left NULL (no ownership transfer).
                var userString = new CefStringUtf16 { Str = userPtr, Length = (UIntPtr)this.username.Length, Dtor = IntPtr.Zero };
                var passString = new CefStringUtf16 { Str = passPtr, Length = (UIntPtr)this.password.Length, Dtor = IntPtr.Zero };
                userStructPtr = StructureToPtr(userString);
                passStructPtr = StructureToPtr(passString);
                cont(callback, userStructPtr, passStructPtr);
            }
            finally
            {
                if (userStructPtr != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(userStructPtr);
                }

                if (passStructPtr != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(passStructPtr);
                }

                Marshal.FreeHGlobal(userPtr);
                Marshal.FreeHGlobal(passPtr);
            }

            return 1;
        }

        /// <summary>
        /// Allocates native memory and copies a struct; returns the pointer.
        /// </summary>
        private static IntPtr StructureToPtr(object value)
        {
            IntPtr memory = Marshal.AllocHGlobal(Marshal.SizeOf(value.GetType()));
            Marshal.StructureToPtr(value, memory, false);
            return memory;
        }

        /// <summary>
        /// on_certificate_error: accept all certificates by continuing the load.
        /// </summary>
        private int OnCertificateError(IntPtr self, IntPtr browser, int certError, IntPtr requestUrl, IntPtr sslInfo, IntPtr callback)
        {
            // cef_callback_t::cont is the first function pointer after the base and takes only self.
            IntPtr contPointer = Marshal.ReadIntPtr(callback, Marshal.SizeOf<CefBaseRefCounted>());
            Marshal.GetDelegateForFunctionPointer<CallbackContDelegate>(contPointer)(callback);
            return 1;
        }

        /// <summary>
        /// on_select_client_certificate: use default behavior.
        /// </summary>
        private int OnSelectClientCertificate(IntPtr self, IntPtr browser, int isProxy, IntPtr host, int port, UIntPtr certificatesCount, IntPtr certificates, IntPtr callback)
        {
            return 0;
        }

        /// <summary>
        /// on_render_view_ready: no action required.
        /// </summary>
        private void OnRenderViewReady(IntPtr self, IntPtr browser)
        {
        }

        /// <summary>
        /// on_render_process_terminated: record the death so the engine's wait
        /// loops can fail fast instead of burning every remaining timeout.
        /// </summary>
        private void OnRenderProcessTerminated(IntPtr self, IntPtr browser, int status)
        {
            this.renderTerminationStatus = status;
            this.rendererDied = true;
        }

        /// <summary>
        /// on_document_available_in_main_frame: no action required.
        /// </summary>
        private void OnDocumentAvailableInMainFrame(IntPtr self, IntPtr browser)
        {
        }

        /// <summary>
        /// Disposes the owned	resource request handler along with this handler's
        /// own native struct. Without this, the nested handler's AllocHGlobal
        /// block leaked on every conversion.
        /// </summary>
        /// <param name="disposing">true when called from Dispose; false from the finalizer.</param>
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (disposing && this.resourceRequestHandler != null)
            {
                this.resourceRequestHandler.Dispose();
                this.resourceRequestHandler = null;
            }
        }
    }
}