// <copyright file="CefStructs.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Defines the CEF C-API structures (CEF API version 15200, Chromium 152.0.7977.83)
// marshalled by the managed wrapper. Struct layouts are sequential and must match
// the generated C API headers exactly.
// </summary>

namespace Syncfusion.HtmlConverter.Lib
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// CEF thread identifiers (cef_thread_id_t in cef_types.h).
    /// </summary>
    internal enum CefThreadId
    {
        /// <summary>Browser process UI thread (the main application thread).</summary>
        TID_UI = 0,

        /// <summary>Browser process DB thread.</summary>
        TID_DB,

        /// <summary>Browser process file thread.</summary>
        TID_FILE,

        /// <summary>Browser process IO thread.</summary>
        TID_IO,

        /// <summary>Render process main thread.</summary>
        TID_RENDERER,
    }

    /// <summary>
    /// cef_state_t: STATE_DEFAULT, STATE_ENABLED, STATE_DISABLED.
    /// </summary>
    internal enum CefState
    {
        /// <summary>Use the default state for the setting.</summary>
        Default = 0,

        /// <summary>Enable or allow the setting.</summary>
        Enabled,

        /// <summary>Disable or disallow the setting.</summary>
        Disabled,
    }

    /// <summary>
    /// cef_return_value_t.
    /// </summary>
    internal enum CefReturnValue
    {
        /// <summary>Cancel immediately.</summary>
        Cancel = 0,

        /// <summary>Continue immediately.</summary>
        Continue,

        /// <summary>Continue asynchronously (usually via a callback).</summary>
        ContinueAsync,
    }

    /// <summary>
    /// PDF print margin type (cef_pdf_print_margin_type_t in cef_types.h).
    /// </summary>
    internal enum CefPdfPrintMarginType
    {
        /// <summary>Default margins of 1cm (~0.4 inches).</summary>
        Default = 0,

        /// <summary>No margins.</summary>
        None,

        /// <summary>Custom margins using the MarginTop/Right/Bottom/Left fields.</summary>
        Custom,
    }

    /// <summary>
    /// cef_main_args_t: on Windows this struct carries only the HINSTANCE.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefMainArgs
    {
        /// <summary>The instance handle of the application (HINSTANCE).</summary>
        public IntPtr Instance;
    }

    /// <summary>
    /// cef_string_utf16_t: { char16_t* str; size_t length; dtor }.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefStringUtf16
    {
        /// <summary>Pointer to the UTF-16 string buffer.</summary>
        public IntPtr Str;

        /// <summary>Length of the string in 16-bit code units, excluding the terminator.</summary>
        public UIntPtr Length;

        /// <summary>Destructor callback that frees the string buffer. May be NULL for static strings.</summary>
        public IntPtr Dtor;
    }

    /// <summary>
    /// Managed helper for native cef_string_t values.
    /// </summary>
    internal static class CefString
    {
        /// <summary>
        /// cef_string_userfree_utf16_t - string allocated by the library which the caller must free.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct UserFree
        {
            /// <summary>Pointer to the UTF-16 string buffer.</summary>
            public IntPtr Str;

            /// <summary>Length of the string.</summary>
            public UIntPtr Length;

            /// <summary>Always non-NULL: library-owned free callback.</summary>
            public IntPtr Dtor;
        }

        /// <summary>
        /// Allocates a native cef_string_utf16_t and copies the supplied managed string into it.
        /// </summary>
        internal static CefStringUtf16 Wrap(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return new CefStringUtf16();
            }

            CefStringUtf16 result = new CefStringUtf16();
            // copy=1 makes libcef duplicate the buffer so ownership stays with the native side.
            if (CefNativeMethods.CefStringUtf16Set(value, value.Length, ref result, 1) != 1)
            {
                throw new OutOfMemoryException("Failed to allocate native CEF string.");
            }

            return result;
        }

        /// <summary>
        /// Converts a native cef string struct (by value) to a managed string.
        /// </summary>
        internal static string Read(CefStringUtf16 value)
        {
            if (value.Str == IntPtr.Zero)
            {
                return string.Empty;
            }

            int len = checked((int)value.Length);
            return len == 0 ? string.Empty : Marshal.PtrToStringUni(value.Str, len);
        }

        /// <summary>
        /// Frees a cef_string_utf16_t previously wrapped by <see cref="Wrap"/>. Failure safe.
        /// </summary>
        internal static void Free(ref CefStringUtf16 value)
        {
            if (value.Dtor != IntPtr.Zero)
            {
                CefNativeMethods.CefStringUtf16Clear(ref value);
            }

            value.Str = IntPtr.Zero;
            value.Length = UIntPtr.Zero;
            value.Dtor = IntPtr.Zero;
        }

        /// <summary>
        /// Frees a userfree string returned from the library.
        /// </summary>
        /// <summary>
        /// Frees a userfree string returned from the library. Callers hold only
        /// a marshalled COPY of the native struct; the free API takes the
        /// original native pointer by value, so use
        /// <see cref="CefNativeMethods.CefStringUserFreeFree(IntPtr)"/> with the
        /// pointer the library returned. This helper exists only asdocumentation
        /// of that contract and always throws.
        /// </summary>
        [Obsolete("Pass the original native pointer to CefNativeMethods.CefStringUserFreeFree(ptr) instead.", true)]
        internal static void FreeUserFree(ref UserFree value)
        {
            throw new NotSupportedException(
                "Free the original native pointer via CefStringUserFreeFree(ptr) instead.");
        }
    }

    /// <summary>
    /// cef_point_t.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefPoint
    {
        /// <summary>X coordinate.</summary>
        public int X;

        /// <summary>Y coordinate.</summary>
        public int Y;
    }

    /// <summary>
    /// cef_size_t.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefSize
    {
        /// <summary>Width.</summary>
        public int Width;

        /// <summary>Height.</summary>
        public int Height;
    }

    /// <summary>
    /// cef_rect_t.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefRect
    {
        /// <summary>Left bound.</summary>
        public int X;

        /// <summary>Top bound.</summary>
        public int Y;

        /// <summary>Width.</summary>
        public int Width;

        /// <summary>Height.</summary>
        public int Height;
    }

    /// <summary>
    /// cef_settings_t layout for CEF 119.4.7 (Windows, x64). Field order
    /// verified against the 119 distribution's internal/cef_types.h.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefSettings
    {
        /// <summary>Size of this structure. Must be initialized with Marshal.SizeOf before use.</summary>
        public UIntPtr Size;

        /// <summary>Set to 1 to disable the sandbox for sub-processes.</summary>
        public int NoSandbox;

        /// <summary>Path to a separate executable launched for sub-processes.</summary>
        public CefStringUtf16 BrowserSubprocessPath;

        /// <summary>Path to the CEF framework directory (macOS only).</summary>
        public CefStringUtf16 FrameworkDirPath;

        /// <summary>Path to the main bundle (macOS only).</summary>
        public CefStringUtf16 MainBundlePath;

        /// <summary>Set to 1 to use the Chrome runtime.</summary>
        public int ChromeRuntime;

        /// <summary>Set to 1 to run the browser message loop in a separate thread.</summary>
        public int MultiThreadedMessageLoop;

        /// <summary>Set to 1 to control message pump scheduling via OnScheduleMessagePumpWork.</summary>
        public int ExternalMessagePump;

        /// <summary>Set to 1 to enable windowless (off-screen) rendering support.</summary>
        public int WindowlessRenderingEnabled;

        /// <summary>Set to 1 to disable configuration via command-line arguments.</summary>
        public int CommandLineArgsDisabled;

        /// <summary>Directory where global browser cache data is stored.</summary>
        public CefStringUtf16 CachePath;

        /// <summary>Root directory for installation-specific data.</summary>
        public CefStringUtf16 RootCachePath;

        /// <summary>Set to 1 to persist session cookies when using the global cookie manager.</summary>
        public int PersistSessionCookies;

        /// <summary>Set to 1 to persist user preferences as a JSON file.</summary>
        public int PersistUserPreferences;

        /// <summary>User-Agent HTTP header value.</summary>
        public CefStringUtf16 UserAgent;

        /// <summary>Product portion of the default User-Agent string.</summary>
        public CefStringUtf16 UserAgentProduct;

        /// <summary>Locale string passed to blink.</summary>
        public CefStringUtf16 Locale;

        /// <summary>File name to use for the debug log.</summary>
        public CefStringUtf16 LogFile;

        /// <summary>Log severity level (cef_log_severity_t).</summary>
        public int LogSeverity;

        /// <summary>Log items prepended to each log line (cef_log_items_t).</summary>
        public int LogItems;

        /// <summary>Custom flags used when initializing the V8 JavaScript engine.</summary>
        public CefStringUtf16 JavascriptFlags;

        /// <summary>Fully qualified path for the resources directory.</summary>
        public CefStringUtf16 ResourcesDirPath;

        /// <summary>Fully qualified path for the locales directory.</summary>
        public CefStringUtf16 LocalesDirPath;

        /// <summary>Set to 1 to disable loading of pack files.</summary>
        public int PackLoadingDisabled;

        /// <summary>Port used for remote debugging (0 to disable).</summary>
        public int RemoteDebuggingPort;

        /// <summary>Stack trace frames captured for uncaught exceptions.</summary>
        public int UncaughtExceptionStackSize;

        /// <summary>Background color used before a document is loaded.</summary>
        public uint BackgroundColor;

        /// <summary>Accept-Language list used in HTTP headers and navigator.language.</summary>
        public CefStringUtf16 AcceptLanguageList;

        /// <summary>Comma delimited list of schemes supported by the cookie manager.</summary>
        public CefStringUtf16 CookieableSchemesList;

        /// <summary>Set to 1 to exclude default cookieable schemes.</summary>
        public int CookieableSchemesExcludeDefaults;

        /// <summary>ID enabling Chrome policy management.</summary>
        public CefStringUtf16 ChromePolicyId;
    }

    /// <summary>
    /// cef_browser_settings_t layout for CEF API version 15200.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefBrowserSettings
    {
        /// <summary>Size of this structure.</summary>
        public UIntPtr Size;

        /// <summary>Maximum fps that OnPaint will be called for a windowless browser.</summary>
        public int WindowlessFrameRate;

        /// <summary>Standard font family name.</summary>
        public CefStringUtf16 StandardFontFamily;

        /// <summary>Fixed font family name.</summary>
        public CefStringUtf16 FixedFontFamily;

        /// <summary>Serif font family name.</summary>
        public CefStringUtf16 SerifFontFamily;

        /// <summary>Sans-serif font family name.</summary>
        public CefStringUtf16 SansSerifFontFamily;

        /// <summary>Cursive font family name.</summary>
        public CefStringUtf16 CursiveFontFamily;

        /// <summary>Fantasy font family name.</summary>
        public CefStringUtf16 FantasyFontFamily;

        /// <summary>Default font size.</summary>
        public int DefaultFontSize;

        /// <summary>Default fixed font size.</summary>
        public int DefaultFixedFontSize;

        /// <summary>Minimum font size.</summary>
        public int MinimumFontSize;

        /// <summary>Minimum logical font size.</summary>
        public int MinimumLogicalFontSize;

        /// <summary>Default encoding for Web content.</summary>
        public CefStringUtf16 DefaultEncoding;

        /// <summary>Controls loading of fonts from remote sources (cef_state_t).</summary>
        public int RemoteFonts;

        /// <summary>Controls whether JavaScript can be executed (cef_state_t).</summary>
        public int Javascript;

        /// <summary>Controls whether JavaScript can close non-script-opened windows (cef_state_t).</summary>
        public int JavascriptCloseWindows;

        /// <summary>Controls whether JavaScript can access the clipboard (cef_state_t).</summary>
        public int JavascriptAccessClipboard;

        /// <summary>Controls whether DOM pasting is supported in the editor (cef_state_t).</summary>
        public int JavascriptDomPaste;

        /// <summary>Controls whether image URLs will be loaded from the network (cef_state_t).</summary>
        public int ImageLoading;

        /// <summary>Controls whether standalone images shrink to fit the page (cef_state_t).</summary>
        public int ImageShrinkStandaloneToFit;

        /// <summary>Controls whether text areas can be resized (cef_state_t).</summary>
        public int TextAreaResize;

        /// <summary>Controls whether the tab key can advance focus to links (cef_state_t).</summary>
        public int TabToLinks;

        /// <summary>Controls whether local storage can be used (cef_state_t).</summary>
        public int LocalStorage;

        /// <summary>CEF 13800+: controls whether databases can be used (cef_state_t).</summary>
        public int Databases;

        /// <summary>Controls whether WebGL can be used (cef_state_t).</summary>
        public int Webgl;

        /// <summary>Background color used before a document is loaded.</summary>
        public uint BackgroundColor;

        /// <summary>Controls whether the Chrome status bubble will be used (cef_state_t).</summary>
        public int ChromeStatusBubble;

        /// <summary>Controls whether the Chrome zoom bubble will be shown (cef_state_t).</summary>
        public int ChromeZoomBubble;
    }

    /// <summary>
    /// cef_window_info_t (Windows layout) for CEF 119.4.7 — no leading size
    /// field, no runtime_style (both are newer-CEF additions).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefWindowInfo
    {
        /// <summary>Extended window style (CreateWindowEx dwExStyle).</summary>
        public uint ExStyle;

        /// <summary>Window name.</summary>
        public CefStringUtf16 WindowName;

        /// <summary>Window style (CreateWindowEx dwStyle).</summary>
        public uint Style;

        /// <summary>Window bounds.</summary>
        public CefRect Bounds;

        /// <summary>Parent window handle (HWND).</summary>
        public IntPtr ParentWindow;

        /// <summary>Menu handle (HMENU).</summary>
        public IntPtr Menu;

        /// <summary>Set to 1 to create the browser using windowless rendering.</summary>
        public int WindowlessRenderingEnabled;

        /// <summary>Set to 1 to enable shared textures for windowless rendering.</summary>
        public int SharedTextureEnabled;

        /// <summary>Set to 1 to allow external BeginFrame requests.</summary>
        public int ExternalBeginFrameEnabled;

        /// <summary>Handle for the new browser window (windowed rendering only).</summary>
        public IntPtr Window;
    }

    /// <summary>
    /// cef_pdf_print_settings_t layout as defined in cef_types.h for CEF 119 —
    /// no leading size field (added in newer CEF).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefPdfPrintSettings
    {
        /// <summary>Set to 1 for landscape mode or 0 for portrait mode.</summary>
        public int Landscape;

        /// <summary>Set to 1 to print background graphics.</summary>
        public int PrintBackground;

        /// <summary>Percentage to scale the PDF by before printing.</summary>
        public double Scale;

        /// <summary>Output paper width in inches.</summary>
        public double PaperWidth;

        /// <summary>Output paper height in inches.</summary>
        public double PaperHeight;

        /// <summary>Set to 1 to prefer page size as defined by css.</summary>
        public int PreferCssPageSize;

        /// <summary>Margins type (cef_pdf_print_margin_type_t).</summary>
        public int MarginType;

        /// <summary>Custom top margin in inches.</summary>
        public double MarginTop;

        /// <summary>Custom right margin in inches.</summary>
        public double MarginRight;

        /// <summary>Custom bottom margin in inches.</summary>
        public double MarginBottom;

        /// <summary>Custom left margin in inches.</summary>
        public double MarginLeft;

        /// <summary>Page ranges to print, one based ('1-5, 8, 11-13').</summary>
        public CefStringUtf16 PageRanges;

        /// <summary>Set to 1 to display the header and/or footer.</summary>
        public int DisplayHeaderFooter;

        /// <summary>HTML template for the print header.</summary>
        public CefStringUtf16 HeaderTemplate;

        /// <summary>HTML template for the print footer.</summary>
        public CefStringUtf16 FooterTemplate;

        /// <summary>Set to 1 to generate tagged (accessible) PDF.</summary>
        public int GenerateTaggedPdf;
    }

    /// <summary>
    /// cef_base_ref_counted_t - must be the first member of every ref-counted structure.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefBaseRefCounted
    {
        /// <summary>Size of the object structure.</summary>
        public UIntPtr Size;

        /// <summary>Called to increment the reference count.</summary>
        public IntPtr AddRef;

        /// <summary>Called to decrement the reference count; self-deletes at zero.</summary>
        public IntPtr Release;

        /// <summary>Returns 1 if the current reference count is 1.</summary>
        public IntPtr HasOneRef;

        /// <summary>Returns 1 if the current reference count is at least 1.</summary>
        public IntPtr HasAtLeastOneRef;
    }
}