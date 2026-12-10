// <copyright file="ResourceRequestHandlerHandler.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Managed implementation of cef_resource_request_handler_t that injects POST
// form data and additional HTTP headers into the main document request.
// </summary>

namespace Syncfusion.HtmlConverter.Lib.Handlers
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// Implementation of <c>cef_resource_request_handler_t</c>. When extra HTTP
    /// headers are configured, <c>on_before_resource_load</c> applies them to the
    /// main document request. POST fields are handled by LibCefConverter via an
    /// injected form submission (119's navigation request is read-only in
    /// on_before_browse and browser-built post data does not survive
    /// load_request on the wire).
    /// </summary>
    internal sealed class ResourceRequestHandlerHandler : CefHandlerBase
    {
        /// <summary>Delegate for get_cookie_access_filter.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetCookieAccessFilterDelegate(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request);

        /// <summary>Delegate for on_before_resource_load.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int OnBeforeResourceLoadDelegate(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, IntPtr callback);

        /// <summary>Delegate for get_resource_handler.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetResourceHandlerDelegate(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request);

        /// <summary>Delegate for on_resource_redirect.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnResourceRedirectDelegate(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, IntPtr response, IntPtr newUrl);

        /// <summary>Delegate for on_resource_response.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int OnResourceResponseDelegate(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, IntPtr response);

        /// <summary>Delegate for get_resource_response_filter.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetResourceResponseFilterDelegate(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, IntPtr response);

        /// <summary>Delegate for on_resource_load_complete.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnResourceLoadCompleteDelegate(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, IntPtr response, int status, long receivedContentLength);

        /// <summary>Delegate for on_protocol_execution.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnProtocolExecutionDelegate(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, IntPtr allowOsExecution);

        /// <summary>Delegate types for cef_request_t mutations.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void SetHeaderByNameDelegate(IntPtr request, ref CefStringUtf16 name, ref CefStringUtf16 value, int overwrite);

        /// <summary>
        /// POST fields to inject into the main document request.
        /// </summary>
        private readonly CefConverterSettings.HttpPostFieldCollection httpPostFields;

        /// <summary>
        /// Extra request headers applied to the main document request.
        /// </summary>
        private readonly CefConverterSettings.HttpRequestHeaderCollection httpRequestHeaders;

        /// <summary>
        /// Initializes a new instance of the <see cref="ResourceRequestHandlerHandler"/> class.
        /// </summary>
        /// <param name="httpPostFields">POST fields to inject; may be null.</param>
        /// <param name="httpRequestHeaders">Extra request headers; may be null.</param>
        public ResourceRequestHandlerHandler(
            CefConverterSettings.HttpPostFieldCollection httpPostFields,
            CefConverterSettings.HttpRequestHeaderCollection httpRequestHeaders)
            : base(Marshal.SizeOf<CefResourceRequestHandler>())
        {
            this.httpPostFields = httpPostFields;
            this.httpRequestHeaders = httpRequestHeaders;
            this.WriteBase(Marshal.SizeOf<CefResourceRequestHandler>());

            this.WriteFunctionPointer(
                Offset<CefResourceRequestHandler>(nameof(CefResourceRequestHandler.GetCookieAccessFilter)),
                this.Root(new GetCookieAccessFilterDelegate(this.OnGetCookieAccessFilter)));
            this.WriteFunctionPointer(
                Offset<CefResourceRequestHandler>(nameof(CefResourceRequestHandler.OnBeforeResourceLoad)),
                this.Root(new OnBeforeResourceLoadDelegate(this.OnBeforeResourceLoad)));
            this.WriteFunctionPointer(
                Offset<CefResourceRequestHandler>(nameof(CefResourceRequestHandler.GetResourceHandler)),
                this.Root(new GetResourceHandlerDelegate(this.OnGetResourceHandler)));
            this.WriteFunctionPointer(
                Offset<CefResourceRequestHandler>(nameof(CefResourceRequestHandler.OnResourceRedirect)),
                this.Root(new OnResourceRedirectDelegate(this.OnResourceRedirect)));
            this.WriteFunctionPointer(
                Offset<CefResourceRequestHandler>(nameof(CefResourceRequestHandler.OnResourceResponse)),
                this.Root(new OnResourceResponseDelegate(this.OnResourceResponse)));
            this.WriteFunctionPointer(
                Offset<CefResourceRequestHandler>(nameof(CefResourceRequestHandler.GetResourceResponseFilter)),
                this.Root(new GetResourceResponseFilterDelegate(this.OnGetResourceResponseFilter)));
            this.WriteFunctionPointer(
                Offset<CefResourceRequestHandler>(nameof(CefResourceRequestHandler.OnResourceLoadComplete)),
                this.Root(new OnResourceLoadCompleteDelegate(this.OnResourceLoadComplete)));
            this.WriteFunctionPointer(
                Offset<CefResourceRequestHandler>(nameof(CefResourceRequestHandler.OnProtocolExecution)),
                this.Root(new OnProtocolExecutionDelegate(this.OnProtocolExecution)));
        }

        /// <summary>
        /// Gets a value indicating whether this handler injects POST data or headers.
        /// </summary>
        internal bool HasInjection
        {
            get
            {
                return (this.httpPostFields != null && this.httpPostFields.Count > 0)
                    || (this.httpRequestHeaders != null && this.httpRequestHeaders.Count > 0);
            }
        }

        /// <summary>
        /// get_cookie_access_filter: return NULL for defaults.
        /// </summary>
        private IntPtr OnGetCookieAccessFilter(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request)
        {
            return IntPtr.Zero;
        }

        /// <summary>
        /// on_before_resource_load: inject headers everywhere and POST data on the
        /// main document request.
        /// </summary>
        private int OnBeforeResourceLoad(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, IntPtr callback)
        {
            if (request == IntPtr.Zero || !this.HasInjection)
            {
                return (int)CefReturnValue.Continue;
            }

            try
            {
                // Inject extra headers on the main document request; the header
                // map is still live at this point so mutations propagate to the
                // wire request (verified by case 53).
                if (this.httpRequestHeaders != null && this.httpRequestHeaders.Count > 0)
                {
                    var setHeader = Marshal.GetDelegateForFunctionPointer<SetHeaderByNameDelegate>(
                        Marshal.ReadIntPtr(request, Offset<CefRequest>(nameof(CefRequest.SetHeaderByName))));

                    foreach (var header in this.httpRequestHeaders)
                    {
                        CefStringUtf16 name = CefString.Wrap(header.Key);
                        CefStringUtf16 value = CefString.Wrap(header.Value);
                        try
                        {
                            setHeader(request, ref name, ref value, 1);
                        }
                        finally
                        {
                            CefString.Free(ref name);
                            CefString.Free(ref value);
                        }
                    }
                }

                // NOTE: POST bodies are NOT injected here. Mutating method or
                // post data in on_before_resource_load is unreliable for
                // main-frame navigations on 119: the method change reaches the
                // wire but the upload stream does not, producing a bodyless
                // POST. POST navigations are instead driven by LibCefConverter
                // through an injected form submission (see BuildFormSubmissionScript).
            }
            catch
            {
                // Failures in header injection must not corrupt the load pipeline.
            }

            return (int)CefReturnValue.Continue;
        }

        /// <summary>
        /// Builds an application/x-www-form-urlencoded body from the configured POST fields.
        /// </summary>
        private string BuildFormUrlEncodedBody()
        {
            var builder = new System.Text.StringBuilder();
            foreach (var field in this.httpPostFields)
            {
                if (builder.Length > 0)
                {
                    builder.Append('&');
                }

                builder.Append(Uri.EscapeDataString(field.Key));
                builder.Append('=');
                builder.Append(Uri.EscapeDataString(field.Value ?? string.Empty));
            }

            return builder.ToString();
        }

        /// <summary>
        /// get_resource_handler: return NULL for default network loading.
        /// </summary>
        private IntPtr OnGetResourceHandler(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request)
        {
            return IntPtr.Zero;
        }

        /// <summary>
        /// on_resource_redirect: no action required.
        /// </summary>
        private void OnResourceRedirect(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, IntPtr response, IntPtr newUrl)
        {
        }

        /// <summary>
        /// on_resource_response: allow the response without modification.
        /// </summary>
        private int OnResourceResponse(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, IntPtr response)
        {
            return 0;
        }

        /// <summary>
        /// get_resource_response_filter: return NULL, no filtering.
        /// </summary>
        private IntPtr OnGetResourceResponseFilter(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, IntPtr response)
        {
            return IntPtr.Zero;
        }

        /// <summary>
        /// on_resource_load_complete: no action required.
        /// </summary>
        private void OnResourceLoadComplete(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, IntPtr response, int status, long receivedContentLength)
        {
        }

        /// <summary>
        /// on_protocol_execution: do not allow OS execution.
        /// </summary>
        private void OnProtocolExecution(IntPtr self, IntPtr browser, IntPtr frame, IntPtr request, IntPtr allowOsExecution)
        {
            Marshal.WriteInt32(allowOsExecution, 0);
        }
    }
}