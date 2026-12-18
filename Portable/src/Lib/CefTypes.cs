// <copyright file="CefTypes.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2016 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Defines the CEF C-API object structures with embedded function pointers that
// the engine consumes as native vtables. Field order must match the CEF 15200
// generated C API headers exactly.
// </summary>

namespace Syncfusion.HtmlConverter.Lib
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// cef_browser_t DLL-side vtable.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefBrowser
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>True if this object is currently valid.</summary>
        public IntPtr IsValid;

        /// <summary>Returns the browser host object.</summary>
        public IntPtr GetHost;

        /// <summary>Returns true if the browser can navigate backwards.</summary>
        public IntPtr CanGoBack;

        /// <summary>Navigate backwards.</summary>
        public IntPtr GoBack;

        /// <summary>Returns true if the browser can navigate forwards.</summary>
        public IntPtr CanGoForward;

        /// <summary>Navigate forwards.</summary>
        public IntPtr GoForward;

        /// <summary>Returns true if the browser is currently loading.</summary>
        public IntPtr IsLoading;

        /// <summary>Reload the current page.</summary>
        public IntPtr Reload;

        /// <summary>Reload the current page ignoring cached data.</summary>
        public IntPtr ReloadIgnoreCache;

        /// <summary>Stop loading the page.</summary>
        public IntPtr StopLoad;

        /// <summary>Returns the globally unique identifier for this browser.</summary>
        public IntPtr GetIdentifier;

        /// <summary>Returns true if this object represents the same handle as |that|.</summary>
        public IntPtr IsSame;

        /// <summary>Returns true if the browser is a popup.</summary>
        public IntPtr IsPopup;

        /// <summary>Returns true if a document has been loaded.</summary>
        public IntPtr HasDocument;

        /// <summary>Returns the main (top-level) frame.</summary>
        public IntPtr GetMainFrame;

        /// <summary>Returns the focused frame.</summary>
        public IntPtr GetFocusedFrame;

        /// <summary>Returns the frame with the specified identifier.</summary>
        public IntPtr GetFrameByIdentifier;

        /// <summary>Returns the frame with the specified name.</summary>
        public IntPtr GetFrameByName;

        /// <summary>Returns the number of frames that currently exist.</summary>
        public IntPtr GetFrameCount;

        /// <summary>Returns the identifiers of all existing frames.</summary>
        public IntPtr GetFrameIdentifiers;

        /// <summary>Returns the names of all existing frames.</summary>
        public IntPtr GetFrameNames;
    }

    /// <summary>
    /// cef_browser_host_t DLL-side vtable (partial; fields up to those used by the engine).
    /// The engine only needs: get_browser, close_browser, was_resized, was_hidden, invalidate, send_external_begin_frame, set_windowless_frame_rate and print_to_pdf.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefBrowserHost
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Returns the hosted browser object.</summary>
        public IntPtr GetBrowser;

        /// <summary>Request that the browser close.</summary>
        public IntPtr CloseBrowser;

        /// <summary>Helper for closing a browser from a top-level window close handler.</summary>
        public IntPtr TryCloseBrowser;

        /// <summary>Set whether the browser is focused.</summary>
        public IntPtr SetFocus;

        /// <summary>Retrieve the window handle (if any) for this browser.</summary>
        public IntPtr GetWindowHandle;

        /// <summary>Retrieve the window handle of the browser that opened this browser.</summary>
        public IntPtr GetOpenerWindowHandle;

        /// <summary>Returns true if this browser is wrapped in a cef_browser_view_t.</summary>
        public IntPtr HasView;

        /// <summary>Returns the client for this browser.</summary>
        public IntPtr GetClient;

        /// <summary>Returns the request context for this browser.</summary>
        public IntPtr GetRequestContext;

        /// <summary>Returns true if this browser can execute the specified zoom command.</summary>
        public IntPtr CanZoom;

        /// <summary>Execute a zoom command in this browser.</summary>
        public IntPtr Zoom;

        /// <summary>Get the default zoom level.</summary>
        public IntPtr GetDefaultZoomLevel;

        /// <summary>Get the current zoom level.</summary>
        public IntPtr GetZoomLevel;

        /// <summary>Change the zoom level.</summary>
        public IntPtr SetZoomLevel;

        /// <summary>Call to run a file chooser dialog.</summary>
        public IntPtr RunFileDialog;

        /// <summary>Download the file at |url|.</summary>
        public IntPtr StartDownload;

        /// <summary>Download |image_url| and execute |callback| on completion.</summary>
        public IntPtr DownloadImage;

        /// <summary>Print the current browser contents.</summary>
        public IntPtr Print;

        /// <summary>Print to a PDF file and execute |callback| on completion.</summary>
        public IntPtr PrintToPdf;

        /// <summary>Search for |searchText|.</summary>
        public IntPtr Find;

        /// <summary>Cancel all searches that are currently going on.</summary>
        public IntPtr StopFinding;

        /// <summary>Open developer tools (DevTools).</summary>
        public IntPtr ShowDevTools;

        /// <summary>Explicitly close the associated DevTools browser, if any.</summary>
        public IntPtr CloseDevTools;

        /// <summary>Returns true if this browser currently has an associated DevTools browser.</summary>
        public IntPtr HasDevTools;

        /// <summary>Send a function call message over the DevTools protocol.</summary>
        public IntPtr SendDevToolsMessage;

        /// <summary>Execute a function call over the DevTools protocol.</summary>
        public IntPtr ExecuteDevToolsMethod;

        /// <summary>Add an observer for DevTools protocol messages.</summary>
        public IntPtr AddDevToolsMessageObserver;

        /// <summary>Retrieve a snapshot of current navigation entries.</summary>
        public IntPtr GetNavigationEntries;

        /// <summary>Replace the currently misspelled word with |word|.</summary>
        public IntPtr ReplaceMisspelling;

        /// <summary>Add |word| to the spelling dictionary.</summary>
        public IntPtr AddWordToDictionary;

        /// <summary>Returns true if window rendering is disabled.</summary>
        public IntPtr IsWindowRenderingDisabled;

        /// <summary>Notify the browser that the widget has been resized.</summary>
        public IntPtr WasResized;

        /// <summary>Notify the browser that it has been hidden or shown.</summary>
        public IntPtr WasHidden;

        /// <summary>Notify the browser that screen information has changed.</summary>
        public IntPtr NotifyScreenInfoChanged;

        /// <summary>Invalidate the view to trigger OnPaint.</summary>
        public IntPtr Invalidate;

        /// <summary>Issue a BeginFrame request to Chromium.</summary>
        public IntPtr SendExternalBeginFrame;

        /// <summary>Send a key event to the browser.</summary>
        public IntPtr SendKeyEvent;

        /// <summary>Send a mouse click event to the browser.</summary>
        public IntPtr SendMouseClickEvent;

        /// <summary>Send a mouse move event to the browser.</summary>
        public IntPtr SendMouseMoveEvent;

        /// <summary>Send a mouse wheel event to the browser.</summary>
        public IntPtr SendMouseWheelEvent;

        /// <summary>Send a touch event to the browser.</summary>
        public IntPtr SendTouchEvent;

        /// <summary>Send a capture lost event to the browser.</summary>
        public IntPtr SendCaptureLostEvent;

        /// <summary>Notify the browser that the hosting window was moved or resized.</summary>
        public IntPtr NotifyMoveOrResizeStarted;

        /// <summary>Returns the maximum fps for OnPaint for a windowless browser.</summary>
        public IntPtr GetWindowlessFrameRate;

        /// <summary>Set the maximum fps for OnPaint for a windowless browser.</summary>
        public IntPtr SetWindowlessFrameRate;

        /// <summary>Begins a new composition or updates the existing composition.</summary>
        public IntPtr ImeSetComposition;

        /// <summary>Completes the existing composition by inserting |text|.</summary>
        public IntPtr ImeCommitText;

        /// <summary>Completes the existing composition by applying current contents.</summary>
        public IntPtr ImeFinishComposingText;

        /// <summary>Cancels the existing composition.</summary>
        public IntPtr ImeCancelComposition;

        /// <summary>Drag enter for windowless browsers.</summary>
        public IntPtr DragTargetDragEnter;

        /// <summary>Drag over for windowless browsers.</summary>
        public IntPtr DragTargetDragOver;

        /// <summary>Drag leave for windowless browsers.</summary>
        public IntPtr DragTargetDragLeave;

        /// <summary>Drop for windowless browsers.</summary>
        public IntPtr DragTargetDrop;

        /// <summary>Drag source ended.</summary>
        public IntPtr DragSourceEndedAt;

        /// <summary>Drag system drag ended.</summary>
        public IntPtr DragSourceSystemDragEnded;

        /// <summary>Returns the current visible navigation entry.</summary>
        public IntPtr GetVisibleNavigationEntry;

        /// <summary>Set accessibility state for all frames.</summary>
        public IntPtr SetAccessibilityState;

        /// <summary>Enable notifications of auto resize.</summary>
        public IntPtr SetAutoResizeEnabled;

        /// <summary>Returns the extension hosted in this browser, or NULL.</summary>
        public IntPtr GetExtension;

        /// <summary>Returns true if this browser is hosted in a background window.</summary>
        public IntPtr IsBackgroundHost;

        /// <summary>Set whether the browser's audio is muted.</summary>
        public IntPtr SetAudioMuted;

        /// <summary>Returns true if the browser's audio is muted.</summary>
        public IntPtr IsAudioMuted;

        /// <summary>Returns true if the renderer is currently in browser fullscreen.</summary>
        public IntPtr IsFullscreen;

        /// <summary>Requests the renderer to exit browser fullscreen.</summary>
        public IntPtr ExitFullscreen;

        /// <summary>Returns true if a Chrome command is supported and enabled.</summary>
        public IntPtr CanExecuteChromeCommand;

        /// <summary>Execute a Chrome command.</summary>
        public IntPtr ExecuteChromeCommand;
    }

    /// <summary>
    /// cef_frame_t DLL-side vtable.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefFrame
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>True if this object is currently attached to a valid frame (CEF 123+).</summary>
        public IntPtr IsValid;

        /// <summary>Execute undo in this frame.</summary>
        public IntPtr Undo;

        /// <summary>Execute redo in this frame.</summary>
        public IntPtr Redo;

        /// <summary>Execute cut in this frame.</summary>
        public IntPtr Cut;

        /// <summary>Execute copy in this frame.</summary>
        public IntPtr Copy;

        /// <summary>Execute paste in this frame.</summary>
        public IntPtr Paste;

        /// <summary>Execute delete in this frame.</summary>
        public IntPtr Del;

        /// <summary>Execute select all in this frame.</summary>
        public IntPtr SelectAll;

        /// <summary>Save frames HTML source to a file and open it.</summary>
        public IntPtr ViewSource;

        /// <summary>Retrieve frames HTML source sent to |visitor|.</summary>
        public IntPtr GetSource;

        /// <summary>Retrieve frames display text sent to |visitor|.</summary>
        public IntPtr GetText;

        /// <summary>Load the request represented by |request|.</summary>
        public IntPtr LoadRequest;

        /// <summary>Load the specified |url|.</summary>
        public IntPtr LoadUrl;

        /// <summary>Execute a string of JavaScript code in this frame.</summary>
        public IntPtr ExecuteJavaScript;

        /// <summary>Returns true if this is the main (top-level) frame.</summary>
        public IntPtr IsMain;

        /// <summary>Returns true if this is the focused frame.</summary>
        public IntPtr IsFocused;
        /// <summary>Returns the name for this frame.</summary>
        public IntPtr GetName;

        /// <summary>Returns the globally unique identifier for this frame.</summary>
        public IntPtr GetIdentifier;

        /// <summary>Returns the parent of this frame.</summary>
        public IntPtr GetParent;

        /// <summary>Returns the URL currently loaded in this frame.</summary>
        public IntPtr GetUrl;

        /// <summary>Returns the browser that this frame belongs to.</summary>
        public IntPtr GetBrowser;

        /// <summary>Get the V8 context associated with the frame.</summary>
        public IntPtr GetV8Context;

        /// <summary>Visit the DOM document.</summary>
        public IntPtr VisitDom;

        /// <summary>Create a new URL request treated as originating from this frame.</summary>
        public IntPtr CreateUrlrequest;

        /// <summary>Send a message to the specified |target_process|.</summary>
        public IntPtr SendProcessMessage;
    }

    /// <summary>
    /// cef_pdf_print_callback_t client-side callback struct (OnPdfPrintFinished).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefPdfPrintCallback
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Called when PDF printing has completed.</summary>
        public IntPtr OnPdfPrintFinished;
    }

    /// <summary>
    /// cef_client_t client-side handler struct aggregated by the engine.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefClient
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Return the handler for audio rendering events.</summary>
        public IntPtr GetAudioHandler;

        /// <summary>Return the handler for commands.</summary>
        public IntPtr GetCommandHandler;

        /// <summary>Return the handler for context menus.</summary>
        public IntPtr GetContextMenuHandler;

        /// <summary>Return the handler for dialogs.</summary>
        public IntPtr GetDialogHandler;

        /// <summary>Return the handler for browser display state events.</summary>
        public IntPtr GetDisplayHandler;

        /// <summary>Return the handler for download events.</summary>
        public IntPtr GetDownloadHandler;

        /// <summary>Return the handler for drag events.</summary>
        public IntPtr GetDragHandler;

        /// <summary>Return the handler for find result events.</summary>
        public IntPtr GetFindHandler;

        /// <summary>Return the handler for focus events.</summary>
        public IntPtr GetFocusHandler;

        /// <summary>Return handler for frame lifespan events.</summary>
        public IntPtr GetFrameHandler;

        /// <summary>Return the handler for permission requests.</summary>
        public IntPtr GetPermissionHandler;

        /// <summary>Return the handler for JavaScript dialogs.</summary>
        public IntPtr GetJsDialogHandler;

        /// <summary>Return the handler for keyboard events.</summary>
        public IntPtr GetKeyboardHandler;

        /// <summary>Return the handler for browser life span events.</summary>
        public IntPtr GetLifeSpanHandler;

        /// <summary>Return the handler for browser load status events.</summary>
        public IntPtr GetLoadHandler;

        /// <summary>Return the handler for printing on Linux.</summary>
        public IntPtr GetPrintHandler;

        /// <summary>Return the handler for off-screen rendering events.</summary>
        public IntPtr GetRenderHandler;

        /// <summary>Return the handler for browser request events.</summary>
        public IntPtr GetRequestHandler;

        /// <summary>Called when a new message is received from a different process.</summary>
        public IntPtr OnProcessMessageReceived;
    }

    /// <summary>
    /// cef_load_handler_t client-side struct (OnLoadingStateChange/OnLoadStart/OnLoadEnd/OnLoadError).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefLoadHandler
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Called when the loading state has changed.</summary>
        public IntPtr OnLoadingStateChange;

        /// <summary>Called after a navigation has been committed.</summary>
        public IntPtr OnLoadStart;

        /// <summary>Called when the browser is done loading a frame.</summary>
        public IntPtr OnLoadEnd;

        /// <summary>Called when a navigation fails or is canceled.</summary>
        public IntPtr OnLoadError;
    }

    /// <summary>
    /// cef_life_span_handler_t client-side struct.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefLifeSpanHandler
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Called on the UI thread before a new browser is created.</summary>
        public IntPtr OnBeforePopup;

        /// <summary>Called on the UI thread before a new DevTools popup browser is created.</summary>
        public IntPtr OnBeforeDevToolsPopup;

        /// <summary>Called after a new browser is created.</summary>
        public IntPtr OnAfterCreated;
        /// <summary>Called when a browser has received a request to close.</summary>
        public IntPtr DoClose;

        /// <summary>Called just before a browser is destroyed.</summary>
        public IntPtr OnBeforeClose;
    }

    /// <summary>
    /// cef_render_handler_t client-side struct fields required by the engine; unused handler getters return NULL.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefRenderHandler
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Return the handler for accessibility notifications.</summary>
        public IntPtr GetAccessibilityHandler;

        /// <summary>Called to retrieve the root window rectangle.</summary>
        public IntPtr GetRootScreenRect;

        /// <summary>Called to retrieve the view rectangle.</summary>
        public IntPtr GetViewRect;

        /// <summary>Called to retrieve the translation from view to screen coordinates.</summary>
        public IntPtr GetScreenPoint;

        /// <summary>Called to allow the client to fill in the CefScreenInfo object.</summary>
        public IntPtr GetScreenInfo;

        /// <summary>Called when the browser wants to show or hide the popup widget.</summary>
        public IntPtr OnPopupShow;

        /// <summary>Called when the browser wants to move or resize the popup widget.</summary>
        public IntPtr OnPopupSize;

        /// <summary>Called when an element should be painted.</summary>
        public IntPtr OnPaint;

        /// <summary>Called when an element has been rendered to a shared texture handle.</summary>
        public IntPtr OnAcceleratedPaint;

        /// <summary>Called to retrieve the size of the touch handle.</summary>
        public IntPtr GetTouchHandleSize;

        /// <summary>Called when touch handle state is updated.</summary>
        public IntPtr OnTouchHandleStateChanged;

        /// <summary>Called when the user starts dragging content in the web view.</summary>
        public IntPtr StartDragging;

        /// <summary>Called when the web view wants to update the mouse cursor during a drag.</summary>
        public IntPtr UpdateDragCursor;

        /// <summary>Called when the scroll offset has changed.</summary>
        public IntPtr OnScrollOffsetChanged;

        /// <summary>Called when the IME composition range has changed.</summary>
        public IntPtr OnImeCompositionRangeChanged;

        /// <summary>Called when the selected text changes.</summary>
        public IntPtr OnTextSelectionChanged;

        /// <summary>Called when the virtual keyboard is requested.</summary>
        public IntPtr OnVirtualKeyboardRequested;
    }

    /// <summary>
    /// cef_app_t client-side (render and helper process) handler struct.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefApp
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Provides an opportunity to view and/or modify command-line arguments.</summary>
        public IntPtr OnBeforeCommandLineProcessing;

        /// <summary>Provides an opportunity to register custom schemes.</summary>
        public IntPtr OnRegisterCustomSchemes;

        /// <summary>Return the handler for resource bundle events.</summary>
        public IntPtr GetResourceBundleHandler;

        /// <summary>Return the browser-process handler.</summary>
        public IntPtr GetBrowserProcessHandler;

        /// <summary>Return the render-process handler.</summary>
        public IntPtr GetRenderProcessHandler;
    }

    /// <summary>
    /// cef_browser_process_handler_t client-side struct (CEF 119 slot order:
    /// on_register_custom_preferences, on_context_initialized,
    /// on_before_child_process_launch, on_schedule_message_pump_work,
    /// get_default_client).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefBrowserProcessHandler
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Register custom preferences.</summary>
        public IntPtr OnRegisterCustomPreferences;

        /// <summary>Called on the UI thread after CefInitialize completes.</summary>
        public IntPtr OnContextInitialized;

        /// <summary>Called before a child process is launched to allow command-line modification.</summary>
        public IntPtr OnBeforeChildProcessLaunch;

        /// <summary>Called from any thread when work has been scheduled for the UI thread.</summary>
        public IntPtr OnScheduleMessagePumpWork;

        /// <summary>Return the default client for a new browser.</summary>
        public IntPtr GetDefaultClient;
    }

    /// <summary>
    /// cef_request_handler_t client-side struct.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefRequestHandler
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Called on the UI thread before browser navigation.</summary>
        public IntPtr OnBeforeBrowse;

        /// <summary>Called on the UI thread before OnBeforeBrowse.</summary>
        public IntPtr OnOpenUrlFromTab;

        /// <summary>Return a resource request handler for the request.</summary>
        public IntPtr GetResourceRequestHandler;

        /// <summary>Called on the IO thread when the browser needs credentials.</summary>
        public IntPtr GetAuthCredentials;

        /// <summary>Called on the UI thread for URLs with an invalid SSL certificate.</summary>
        public IntPtr OnCertificateError;

        /// <summary>Called on the UI thread when a client certificate is requested.</summary>
        public IntPtr OnSelectClientCertificate;

        /// <summary>Called when the render view is ready to receive IPC messages.</summary>
        public IntPtr OnRenderViewReady;

        /// <summary>Called when the render process terminates unexpectedly.</summary>
        public IntPtr OnRenderProcessTerminated;

        /// <summary>Called when window.document of the main frame has been created.</summary>
        public IntPtr OnDocumentAvailableInMainFrame;
    }

    /// <summary>
    /// cef_resource_request_handler_t client-side struct.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefResourceRequestHandler
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Return a cookie access filter for the request.</summary>
        public IntPtr GetCookieAccessFilter;

        /// <summary>Called on the IO thread before a resource request is loaded.</summary>
        public IntPtr OnBeforeResourceLoad;

        /// <summary>Return a resource handler for the request.</summary>
        public IntPtr GetResourceHandler;

        /// <summary>Called on the IO thread when a resource load is redirected.</summary>
        public IntPtr OnResourceRedirect;

        /// <summary>Called on the IO thread when a resource response is received.</summary>
        public IntPtr OnResourceResponse;

        /// <summary>Return a response content filter.</summary>
        public IntPtr GetResourceResponseFilter;

        /// <summary>Called on the IO thread when a resource load has completed.</summary>
        public IntPtr OnResourceLoadComplete;

        /// <summary>Called for URLs with an unknown protocol component.</summary>
        public IntPtr OnProtocolExecution;

        // NOTE: can_send_cookie / can_save_cookie are NOT present in the 15200
        // binary (the repo CAPI headers are a 15400-era snapshot). The runtime
        // size check via ctocpp Wrap() expects 104 bytes = base(40) + 8 slots;
        // including them bloats the struct to 120 and kills the process with
        // "Cannot wrap struct with invalid base.size value (got 120, expected 104)".
    }

    /// <summary>
    /// cef_request_t DLL-side vtable.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefRequest
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Returns true if this object is read-only.</summary>
        public IntPtr IsReadOnly;

        /// <summary>Get the fully qualified URL.</summary>
        public IntPtr GetUrl;

        /// <summary>Set the fully qualified URL.</summary>
        public IntPtr SetUrl;

        /// <summary>Get the request function type.</summary>
        public IntPtr GetMethod;

        /// <summary>Set the request function type.</summary>
        public IntPtr SetMethod;

        /// <summary>Set the referrer URL and policy.</summary>
        public IntPtr SetReferrer;

        /// <summary>Get the referrer URL.</summary>
        public IntPtr GetReferrerUrl;

        /// <summary>Get the referrer policy.</summary>
        public IntPtr GetReferrerPolicy;

        /// <summary>Get the post data.</summary>
        public IntPtr GetPostData;

        /// <summary>Set the post data.</summary>
        public IntPtr SetPostData;

        /// <summary>Get the header values.</summary>
        public IntPtr GetHeaderMap;

        /// <summary>Set the header values.</summary>
        public IntPtr SetHeaderMap;

        /// <summary>Get the first header value for a name.</summary>
        public IntPtr GetHeaderByName;

        /// <summary>Set the header value for a name.</summary>
        public IntPtr SetHeaderByName;

        /// <summary>Set all values at one time.</summary>
        public IntPtr Set;

        /// <summary>Get the flags used with cef_urlrequest_t.</summary>
        public IntPtr GetFlags;

        /// <summary>Set the flags used with cef_urlrequest_t.</summary>
        public IntPtr SetFlags;

        /// <summary>Get the first party for cookies URL.</summary>
        public IntPtr GetFirstPartyForCookies;

        /// <summary>Set the first party for cookies URL.</summary>
        public IntPtr SetFirstPartyForCookies;

        /// <summary>Get the resource type for this request.</summary>
        public IntPtr GetResourceType;

        /// <summary>Get the transition type for this request.</summary>
        public IntPtr GetTransitionType;

        /// <summary>Returns the globally unique identifier for this request.</summary>
        public IntPtr GetIdentifier;
    }

    /// <summary>
    /// cef_post_data_t DLL-side vtable.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefPostData
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Returns true if this object is read-only.</summary>
        public IntPtr IsReadOnly;

        /// <summary>Returns true if the POST data has excluded elements.</summary>
        public IntPtr HasExcludedElements;

        /// <summary>Returns the number of existing post data elements.</summary>
        public IntPtr GetElementCount;

        /// <summary>Retrieve the post data elements.</summary>
        public IntPtr GetElements;

        /// <summary>Remove the specified post data element.</summary>
        public IntPtr RemoveElement;

        /// <summary>Add the specified post data element.</summary>
        public IntPtr AddElement;

        /// <summary>Remove all existing post data elements.</summary>
        public IntPtr RemoveElements;
    }

    /// <summary>
    /// cef_post_data_element_t DLL-side vtable.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefPostDataElement
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Returns true if this object is read-only.</summary>
        public IntPtr IsReadOnly;

        /// <summary>Remove all contents from the post data element.</summary>
        public IntPtr SetToEmpty;

        /// <summary>The post data element will represent a file.</summary>
        public IntPtr SetToFile;

        /// <summary>The post data element will represent bytes.</summary>
        public IntPtr SetToBytes;

        /// <summary>Return the type of this post data element.</summary>
        public IntPtr GetTypeFn;

        /// <summary>Return the file name.</summary>
        public IntPtr GetFile;

        /// <summary>Return the number of bytes.</summary>
        public IntPtr GetBytesCount;

        /// <summary>Read up to size bytes into bytes.</summary>
        public IntPtr GetBytes;
    }

    /// <summary>
    /// cef_cookie_manager_t DLL-side vtable.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefCookieManager
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Visit all cookies on the UI thread.</summary>
        public IntPtr VisitAllCookies;

        /// <summary>Visit a subset of cookies on the UI thread.</summary>
        public IntPtr VisitUrlCookies;

        /// <summary>Sets a cookie given a valid URL and cookie attributes.</summary>
        public IntPtr SetCookie;

        /// <summary>Delete all cookies that match the specified parameters.</summary>
        public IntPtr DeleteCookies;

        /// <summary>Flush the backing store (if any) to disk.</summary>
        public IntPtr FlushStore;
    }

    /// <summary>
    /// cef_cookie_t value struct (CEF 119: no leading size field).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefCookieValue
    {
        /// <summary>The cookie name.</summary>
        public CefStringUtf16 Name;

        /// <summary>The cookie value.</summary>
        public CefStringUtf16 Value;

        /// <summary>The cookie domain.</summary>
        public CefStringUtf16 Domain;

        /// <summary>The cookie path.</summary>
        public CefStringUtf16 Path;

        /// <summary>Set to 1 if the cookie is sent only for HTTPS requests.</summary>
        public int Secure;

        /// <summary>Set to 1 if the cookie is sent only in HTTP requests.</summary>
        public int HttpOnly;

        /// <summary>The cookie creation date (cef_basetime_t, 64-bit).</summary>
        public long Creation;

        /// <summary>The cookie last access date (cef_basetime_t, 64-bit).</summary>
        public long LastAccess;

        /// <summary>Set to 1 when |Expires| is valid.</summary>
        public int HasExpires;

        /// <summary>The cookie expiration date (cef_basetime_t, 64-bit).</summary>
        public long Expires;

        /// <summary>Same-site policy (cef_cookie_same_site_t).</summary>
        public int SameSite;

        /// <summary>Priority (cef_cookie_priority_t).</summary>
        public int Priority;
    }

    /// <summary>
    /// cef_set_cookie_callback_t client-side struct.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefSetCookieCallback
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Called upon completion. |success| is 1 when the cookie was set.</summary>
        public IntPtr OnComplete;
    }

    /// <summary>
    /// cef_command_line_t DLL-side vtable.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefCommandLine
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Returns true if this object is valid.</summary>
        public IntPtr IsValid;

        /// <summary>Returns true if the values of this object are read-only.</summary>
        public IntPtr IsReadOnly;

        /// <summary>Returns a writable copy of this object.</summary>
        public IntPtr Copy;

        /// <summary>Initialize from argc/argv (non-Windows only).</summary>
        public IntPtr InitFromArgv;

        /// <summary>Initialize from the Windows command line string.</summary>
        public IntPtr InitFromString;

        /// <summary>Reset the switches and arguments.</summary>
        public IntPtr Reset;

        /// <summary>Retrieve the argv array.</summary>
        public IntPtr GetArgv;

        /// <summary>Construct the command line string.</summary>
        public IntPtr GetCommandLineString;

        /// <summary>Get the program part of the command line.</summary>
        public IntPtr GetProgram;

        /// <summary>Set the program part of the command line.</summary>
        public IntPtr SetProgram;

        /// <summary>Returns true (1) if the command line has switches.</summary>
        public IntPtr HasSwitches;

        /// <summary>Returns true (1) if the command line contains the given switch.</summary>
        public IntPtr HasSwitch;

        /// <summary>Returns the value associated with the given switch.</summary>
        public IntPtr GetSwitchValue;

        /// <summary>Returns the map of switch names and values.</summary>
        public IntPtr GetSwitches;

        /// <summary>Add a switch to the end of the command line.</summary>
        public IntPtr AppendSwitch;

        /// <summary>Add a switch with a value.</summary>
        public IntPtr AppendSwitchWithValue;

        /// <summary>True if there are remaining command line arguments.</summary>
        public IntPtr HasArguments;

        /// <summary>Get the remaining command line arguments.</summary>
        public IntPtr GetArguments;

        /// <summary>Add an argument to the end of the command line.</summary>
        public IntPtr AppendArgument;

        /// <summary>Insert a command before the current command.</summary>
        public IntPtr PrependWrapper;
    }

    /// <summary>
    /// cef_dev_tools_message_observer_t client-side struct.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct CefDevToolsMessageObserver
    {
        /// <summary>Base structure.</summary>
        public CefBaseRefCounted Base;

        /// <summary>Called on receipt of a DevTools protocol message.</summary>
        public IntPtr OnDevToolsMessage;

        /// <summary>Called after attempted execution of a DevTools function.</summary>
        public IntPtr OnDevToolsMethodResult;

        /// <summary>Called on receipt of a DevTools protocol event.</summary>
        public IntPtr OnDevToolsEvent;

        /// <summary>Called when the DevTools agent has attached.</summary>
        public IntPtr OnDevToolsAgentAttached;

        /// <summary>Called when the DevTools agent has detached.</summary>
        public IntPtr OnDevToolsAgentDetached;
    }
}