// <copyright file="CefNativeMethods.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Defines the low-level P/Invoke entry points exported by the libcef C runtime.
// Struct layouts are pinned to CEF API version 15200 (Chromium 152.0.7977.83).
// </summary>

namespace Syncfusion.HtmlConverter.Lib
{
    using System;
    using System.IO;
    using System.Runtime.InteropServices;

    /// <summary>
    /// Native entry points exported by libcef. Only the entries required by the
    /// HTML to PDF / image engine are declared here. All instance methods on CEF
    /// objects are function pointers embedded in the object structures themselves
    /// (see <see cref="CefTypes"/>); this class exposes only the global exports.
    /// </summary>
    internal static class CefNativeMethods
    {
        /// <summary>
        /// Default name of the CEF runtime library.
        /// </summary>
        internal const string LibCef = "libcef";

        /// <summary>
        /// Keeps the explicitly pre-loaded libcef.dll module referenced for the
        /// whole process lifetime (it is never freed â€” CEF requires that).
        /// </summary>
        private static IntPtr libcefModuleHandle;

        /// <summary>
        /// Directory that strictly provides every CEF native binary: the
        /// package's <c>runtimes/win-x64/native</c> folder deployed under the
        /// application base directory. Resolved (and enforced) before the first
        /// P/Invoke â€” see the static constructor. Null when the folder is absent
        /// (default Windows DLL probing then applies).
        /// </summary>
        internal static readonly string NativeRuntimeDirectory = ResolveNativeRuntimeDirectory();

        /// <summary>
        /// Runs before any other member of this class (including P/Invokes) is
        /// used. When the package's <c>runtimes/win-x64/native</c> directory
        /// exists, ALL CEF natives are loaded STRICTLY from it:
        /// <list type="number">
        /// <item>the directory is registered with SetDllDirectory, so libcef's
        /// entire dependency chain (chrome_elf.dll, d3dcompiler_47.dll, ... )
        /// resolves there instead of beside the application, and</item>
        /// <item>libcef.dll itself is pre-loaded from its full path, so the
        /// plain-name P/Invokes below bind to that module no matter what else
        /// is on the search path.</item>
        /// </list>
        /// This makes the deployment self-contained: only
        /// <c>runtimes/win-x64/native</c> (plus the application binaries) needs
        /// to ship; parallel copies of the natives next to the application DLL
        /// are not used at all.
        /// </summary>
        static CefNativeMethods()
        {
            if (NativeRuntimeDirectory == null)
            {
                return;
            }

            try
            {
                SetDllDirectoryW(NativeRuntimeDirectory);
            }
            catch
            {
                // Non-Windows host or loader restriction: fall through to
                // default probing; the full-path pre-load below still binds.
            }

            try
            {
                IntPtr handle = LoadLibraryW(Path.Combine(NativeRuntimeDirectory, LibCef + ".dll"));
                if (handle != IntPtr.Zero)
                {
                    libcefModuleHandle = handle;
                }
            }
            catch
            {
                // Surface real failures via the first P/Invoke instead of
                // failing inside the type initializer (TypeInitializationException
                // hides the underlying loader error).
            }
        }

        /// <summary>
        /// Locates the mandatory CEF native directory relative to the host
        /// application: <c>&lt;app&gt;\runtimes\win-x64\native</c>.
        /// </summary>
        /// <returns>The directory when it contains libcef.dll; otherwise null.</returns>
        private static string ResolveNativeRuntimeDirectory()
        {
            try
            {
                string candidate = Path.Combine(AppContext.BaseDirectory, "runtimes", "win-x64", "native");
                return File.Exists(Path.Combine(candidate, LibCef + ".dll")) ? candidate : null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Adds the CEF native directory to the DLL search path of the current
        /// process so libcef's dependency chain resolves there.
        /// </summary>
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool SetDllDirectoryW(string path);

        /// <summary>
        /// Loads libcef.dll from its full path inside the native directory,
        /// pinning every subsequent plain-name P/Invoke to that module.
        /// </summary>
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadLibraryW(string fileName);

        #region Versioning
        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_version_info")]
        internal static extern int CefVersionInfo(int entry);

        /// <summary>
        /// Legacy API hash entry point (CEF 119 signature):
        /// <c>const char* cef_api_hash(int entry)</c>. Entry 0 = platform
        /// hash, entry 1 = universal hash, entry 2 = commit hash. 119 has no
        /// API-version pinning machinery; surface compatibility is verified by
        /// comparing the returned hashes against the 119 header constants.
        /// </summary>
        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_api_hash")]
        internal static extern IntPtr CefApiHash(int entry);
        #endregion

        #region Strings
        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_string_userfree_utf16_free")]
        internal static extern void CefStringUserFreeFree(IntPtr str);

        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_string_utf16_set", CharSet = CharSet.Unicode)]
        internal static extern int CefStringUtf16Set(string src, int srcLen, ref CefStringUtf16 output, int copy);

        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_string_utf16_clear")]
        internal static extern void CefStringUtf16Clear(ref CefStringUtf16 str);
        #endregion

        #region Process management
        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_execute_process")]
        internal static extern int CefExecuteProcess(ref CefMainArgs args, IntPtr application, IntPtr windowsSandboxInfo);

        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_initialize")]
        internal static extern int CefInitialize(ref CefMainArgs args, ref CefSettings settings, IntPtr application, IntPtr windowsSandboxInfo);

        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_shutdown")]
        internal static extern void CefShutdown();

        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_get_exit_code")]
        internal static extern int CefGetExitCode();

        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_currently_on")]
        internal static extern int CefCurrentlyOn(CefThreadId threadId);

        /// <summary>
        /// Posts a task for execution on the specified CEF thread. Returns 0
        /// (failure) when the post is rejected, e.g. the target message loop
        /// has already shut down. Used to marshal UI-affine work (DevTools
        /// execute_dev_tools_method) onto CEF's UI thread under multi-threaded
        /// message loop mode.
        /// </summary>
        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_post_task")]
        internal static extern int CefPostTask(CefThreadId threadId, IntPtr task);

        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_do_message_loop_work")]
        internal static extern void CefDoMessageLoopWork();

        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_run_message_loop")]
        internal static extern void CefRunMessageLoop();

        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_quit_message_loop")]
        internal static extern void CefQuitMessageLoop();
        #endregion

        #region Browser
        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_browser_host_create_browser_sync")]
        internal static extern IntPtr CefBrowserHostCreateBrowserSync(ref CefWindowInfo windowInfo, IntPtr client, ref CefStringUtf16 url, ref CefBrowserSettings settings, IntPtr extraInfo, IntPtr requestContext);

          /// <summary>
          /// cef_browser_host_create_browser: asynchronous browser creation. Callable from ANY
          /// browser-process thread (it posts to the CEF UI thread internally), unlike the
          /// _sync variant which requires the caller to already be on the UI thread.
          /// </summary>
          [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_browser_host_create_browser")]
          internal static extern int CefBrowserHostCreateBrowserAsync(ref CefWindowInfo windowInfo, IntPtr client, ref CefStringUtf16 url, ref CefBrowserSettings settings, IntPtr extraInfo, IntPtr requestContext);
        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_browser_host_get_browser_by_identifier")]
          internal static extern IntPtr CefBrowserHostGetBrowserByIdentifier(int identifier);
        #endregion

        #region Command line
        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_command_line_create")]
        internal static extern IntPtr CefCommandLineCreate();

        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_command_line_get_global")]
        internal static extern IntPtr CefCommandLineGetGlobal();
        #endregion

        #region Cookies
        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_cookie_manager_get_global_manager")]
        internal static extern IntPtr CefCookieManagerGetGlobalManager(IntPtr callback);
        #endregion

        #region Request context
        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_request_context_get_global_context")]
        internal static extern IntPtr CefRequestContextGetGlobalContext();
        #endregion

        #region Request
        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_request_create")]
        internal static extern IntPtr CefRequestCreate();

        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_post_data_create")]
        internal static extern IntPtr CreatePostData();

        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_post_data_element_create")]
        internal static extern IntPtr CreatePostDataElement();
        #endregion

        #region Values
        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_dictionary_value_create")]
        internal static extern IntPtr CefDictionaryValueCreate();

        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_list_value_create")]
        internal static extern IntPtr CefListValueCreate();
        #endregion

        #region JSON
        [DllImport(LibCef, CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_parse_json")]
        internal static extern IntPtr CefParseJson(ref CefStringUtf16 json, int options);
        #endregion
    }
}