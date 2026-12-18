// <copyright file="CefCookieHelper.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Cookie helper over the global cef_cookie_manager_t. Used to apply the cookie
// collection configured on CefConverterSettings before navigation.
// </summary>

namespace Syncfusion.HtmlConverter.Lib
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// Sets cookies through the global cookie manager. <c>set_cookie</c> completes
    /// asynchronously on the UI thread; results are surfaced with a simple
    /// completion callback implemented in managed code.
    /// </summary>
    internal static class CefCookieHelper
    {
        /// <summary>Delegate for cef_cookie_manager_t::set_cookie.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int SetCookieDelegate(IntPtr self, ref CefStringUtf16 url, IntPtr cookie, IntPtr callback);

        /// <summary>Delegate for cef_set_cookie_callback_t::on_complete.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnCompleteDelegate(IntPtr self, int success);

        /// <summary>
        /// Applies the supplied cookie collection for the given URL. The cookie
        /// manager is fetched with a null completion callback.
        /// </summary>
        /// <param name="url">URL the cookies belong to.</param>
        /// <param name="cookies">Name/value pairs to set.</param>
        internal static void SetCookies(string url, CefConverterSettings.CookieCollection cookies)
        {
            if (cookies == null || cookies.Count == 0)
            {
                return;
            }

            IntPtr manager = CefNativeMethods.CefCookieManagerGetGlobalManager(IntPtr.Zero);
            if (manager == IntPtr.Zero)
            {
                return;
            }

            try
            {
                IntPtr setCookiePointer = Marshal.ReadIntPtr(
                    manager,
                    Marshal.OffsetOf<CefCookieManager>(nameof(CefCookieManager.SetCookie)).ToInt32());
                var setCookie = Marshal.GetDelegateForFunctionPointer<SetCookieDelegate>(setCookiePointer);

                foreach (var cookie in cookies)
                {
                    SetSingleCookie(setCookie, manager, url, cookie.Key, cookie.Value);
                }
            }
            finally
            {
                CefObject.NativeBase.Release(manager);
            }
        }

        /// <summary>
        /// Sets one cookie and blocks until completion (bounded by the message pump).
        /// </summary>
        private static void SetSingleCookie(SetCookieDelegate setCookie, IntPtr manager, string url, string name, string value)
        {
            var gate = new System.Threading.ManualResetEventSlim(false);
            var callbackHandler = new SetCookieCallbackHandler(gate);
            try
            {
                CefStringUtf16 urlString = CefString.Wrap(url);
                CefCookieValue cookie = new CefCookieValue();
                cookie.Name = CefString.Wrap(name);
                cookie.Value = CefString.Wrap(value);
                cookie.Path = CefString.Wrap("/");

                try
                {
                    IntPtr cookiePtr = Marshal.AllocHGlobal(Marshal.SizeOf<CefCookieValue>());
                    try
                    {
                        Marshal.StructureToPtr(cookie, cookiePtr, false);
                        setCookie(manager, ref urlString, cookiePtr, callbackHandler.Pointer);
                        WaitCallbackCompletion(gate);
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(cookiePtr);
                    }
                }
                finally
                {
                    CefString.Free(ref cookie.Name);
                    CefString.Free(ref cookie.Value);
                    CefString.Free(ref cookie.Path);
                    CefString.Free(ref urlString);
                }
            }
            finally
            {
                callbackHandler.Dispose();
                gate.Dispose();
            }
        }

        /// <summary>
        /// Pumps the CEF message loop while waiting for cookie completion.
        /// </summary>
        private static void WaitCallbackCompletion(System.Threading.ManualResetEventSlim gate)
        {
            var spinner = new System.Diagnostics.Stopwatch();
            spinner.Start();
            while (!gate.IsSet && spinner.ElapsedMilliseconds < 5000)
            {
                CefRuntime.PumpMessageLoop();
                System.Threading.Thread.Sleep(10);
            }
        }

        /// <summary>
        /// Managed implementation of cef_set_cookie_callback_t.
        /// </summary>
        private sealed class SetCookieCallbackHandler : Handlers.CefHandlerBase
        {
            /// <summary>
            /// Gate that is released when on_complete fires.
            /// </summary>
            private readonly System.Threading.ManualResetEventSlim gate;

            /// <summary>
            /// Initializes a new instance of the <see cref="SetCookieCallbackHandler"/> class.
            /// </summary>
            /// <param name="gate">Completion gate.</param>
            public SetCookieCallbackHandler(System.Threading.ManualResetEventSlim gate)
                : base(Marshal.SizeOf<CefSetCookieCallback>())
            {
                this.gate = gate;
                this.WriteBase(Marshal.SizeOf<CefSetCookieCallback>());

                var onComplete = new OnCompleteDelegate(this.OnComplete);
                this.WriteFunctionPointer(
                    Offset<CefSetCookieCallback>(nameof(CefSetCookieCallback.OnComplete)),
                    this.Root(onComplete));
            }

            /// <summary>
            /// on_complete: release the waiting caller.
            /// </summary>
            private void OnComplete(IntPtr self, int success)
            {
                this.gate.Set();
            }
        }
    }
}