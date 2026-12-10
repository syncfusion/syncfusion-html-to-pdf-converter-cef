// <copyright file="LibCefConverter.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// HTML to PDF / image conversion engine implemented directly on top of the
// libcef C API. Creates a windowless browser, navigates to the URL (or a
// temporary file holding the HTML string), applies the configured settings and
// produces the PDF or image output.
// </summary>

namespace Syncfusion.HtmlConverter
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Threading;
    using Syncfusion.Drawing;
    using Syncfusion.Pdf;
    using Syncfusion.Pdf.Graphics;
    using Syncfusion.Pdf.HtmlToPdf;
    using Syncfusion.HtmlConverter.Lib;
    using Syncfusion.HtmlConverter.Lib.Handlers;
    using Syncfusion.Pdf.Parsing;
    using Syncfusion.Pdf.Interactive;

    /// <summary>
    /// Conversion engine driving a windowless CEF browser. Mirrors the behavior of
    /// the CefSharp-based CefConverter: URL/HTML string input, settings-driven
    /// preparation steps (media emulation, custom scripts, cookies, extra headers,
    /// delays) and PDF/image output.
    /// </summary>
    internal class LibCefConverter
    {
        #region Constants and fields

        /// <summary>Default viewport width used for scale calculations.</summary>
        private const int DEF_CEFVIEWPORT = 800;

        /// <summary>Default timeout (seconds) used for browser lifecycle waits.</summary>
        private const int DEF_TIMEOUT_SECONDS = 50;

        /// <summary>
        /// When the SYNCEF_TRACE_TIMINGS environment variable is set to "1",
        /// per-phase conversion timings are traced to stdout (Â§6 item 21:
        /// instrument BEFORE optimizing). Zero overhead when disabled.
        /// </summary>
        private static readonly bool TraceTimingsEnabled =
            string.Equals(Environment.GetEnvironmentVariable("SYNCEF_TRACE_TIMINGS"), "1", StringComparison.OrdinalIgnoreCase);

        /// <summary>Accumulated phase timings for the current conversion.</summary>
        [ThreadStatic]
        private static System.Diagnostics.Stopwatch phaseStopwatch;

        /// <summary>URL pattern used to detect relative/absolute URL text.</summary>
        private const string DEF_REGEX_URL_PATTERN = @"(([a-zA-Z][0-9a-zA-Z+\\-\\.]*:)?/{0,2}[0-9a-zA-Z;/?:@&=+$\\.\\-_!~*'()%]+)?(#[0-9a-zA-Z;/?:@&=+$\\.\\-_!~*'()%]+)?";

        /// <summary>HEAD tag pattern used to inject BASE HREF.</summary>
        private const string DEF_REGEX_HEADTAG_PATTERN = @"(?<HEAD_TAG_GROUP>\<\s*HEAD\s*[^\>]*\>)";

        /// <summary>Image output format identifier.</summary>
        private const string JPG = "jpg";

        /// <summary>PDF output format identifier.</summary>
        private const string PDF = "pdf";

        /// <summary>Output format for the current conversion.</summary>
        private string format;

        /// <summary>
        /// Request handler for the in-flight conversion; polled by PumpUntil to
        /// fail fast when the renderer process dies mid-conversion.
        /// </summary>
        private RequestHandlerHandler rendererDied;

        /// <summary>Temp file name (without extension) override from settings.</summary>
        private string m_tempFileName;

        /// <summary>Additional delay after load, in milliseconds.</summary>
        private int m_additionalDelay;

        /// <summary>Value indicating whether hyperlinks are preserved in the output.</summary>
        private bool m_enableHyperlink;

        /// <summary>Value indicating whether JavaScript executes in the page.</summary>
        private bool m_enableJavaScript;

        /// <summary>Media type emulated during conversion.</summary>
        private MediaType mediaType;

        /// <summary>PDF margins in points.</summary>
        private PdfMargins m_pdfMargins;

        /// <summary>Header template element.</summary>
        private PdfPageTemplateElement m_pdfHeader;

        /// <summary>Footer template element.</summary>
        private PdfPageTemplateElement m_pdfFooter;

        /// <summary>PDF page size.</summary>
        private SizeF m_pdfPageSize;

        /// <summary>PDF page orientation.</summary>
        private PdfPageOrientation m_orientation;

        /// <summary>Page rotation applied to the output document.</summary>
        private PdfPageRotateAngle rotateAngle;

        /// <summary>Username for authentication.</summary>
        private string m_username;

        /// <summary>Password for authentication.</summary>
        private string m_password;

        /// <summary>Viewport size used for rendering and image capture.</summary>
        private Syncfusion.Drawing.Size viewportSize;

        /// <summary>Extra request headers applied to the main request.</summary>
        private CefConverterSettings.HttpRequestHeaderCollection m_httpRequestHeaders;

        /// <summary>POST fields injected into the main request.</summary>
        private CefConverterSettings.HttpPostFieldCollection m_httpPostFields;

        /// <summary>Cookies set before navigation.</summary>
        private CefConverterSettings.CookieCollection m_cookies;

        /// <summary>window.status value awaited before output.</summary>
        private string m_windowStatus;

        /// <summary>Custom CSS injected into the page.</summary>
        private string style;

        /// <summary>Custom script executed in the page.</summary>
        private string script;

        /// <summary>HTML header template for PrintToPDF.</summary>
        private string m_htmlHeader;

        /// <summary>HTML footer template for PrintToPDF.</summary>
        private string m_htmlFooter;

        /// <summary>Single page layout mode.</summary>
        private SinglePageLayout m_singlePageLayout;

        /// <summary>Local file access toggle.</summary>
        private bool m_enableLocalFileAccess;

        /// <summary>Lazy image loading toggle.</summary>
        private bool m_enableLazyLoadImages;

        /// <summary>Command-line arguments applied before initialization.</summary>
        private CefConverterSettings.CefCommandLineArguments m_commandLineArguments;

        /// <summary>Scale factor applied before printing.</summary>
        private double m_scale;

        /// <summary>Form field import toggle.</summary>
        private bool m_enableForm;

        /// <summary>Bookmark import toggle.</summary>
        private bool m_enableBookmarks;

        /// <summary>Table of contents toggle.</summary>
        private bool m_enableToc;

        /// <summary>TOC instance used for layout metadata.</summary>
        private HtmlToPdfToc m_toc = new HtmlToPdfToc();

        /// <summary>Offline mode toggle (network conditions emulation).</summary>
        private bool m_enableOfflineMode;

        /// <summary>Value indicating whether the viewport size was set explicitly.</summary>
        internal bool m_isViewPortSize;

        /// <summary>Value indicating whether the current run is an image conversion.</summary>
        private bool isImageConversion;

        /// <summary>Captured output stream for the current conversion.</summary>
        private Stream outputStream;

        /// <summary>Proxy settings applied before initialization.</summary>
        private CefProxySettings m_proxySettings = new CefProxySettings();

        /// <summary>Encoding used when writing the temporary HTML file.</summary>
        private Encoding m_htmlEncoding = Encoding.UTF8;

        #endregion

        #region Properties

        /// <summary>Gets or sets the temp path used by the engine.</summary>
        internal string TempPath { get; set; }

        /// <summary>Gets or sets the temporary file name override.</summary>
        internal string TempFileName
        {
            get { return this.m_tempFileName; }
            set { this.m_tempFileName = value; }
        }

        /// <summary>Gets or sets the additional delay in milliseconds.</summary>
        internal int AdditionalDelay
        {
            get { return this.m_additionalDelay; }
            set { this.m_additionalDelay = value; }
        }

        /// <summary>Gets or sets a value indicating whether hyperlinks are preserved.</summary>
        internal bool EnableHyperLink
        {
            get { return this.m_enableHyperlink; }
            set { this.m_enableHyperlink = value; }
        }

        /// <summary>Gets or sets a value indicating whether JavaScript is enabled.</summary>
        internal bool EnableJavaScript
        {
            get { return this.m_enableJavaScript; }
            set { this.m_enableJavaScript = value; }
        }

        /// <summary>Gets or sets the media type emulated during conversion.</summary>
        internal MediaType MediaType
        {
            get { return this.mediaType; }
            set { this.mediaType = value; }
        }

        /// <summary>Gets or sets the PDF margins.</summary>
        internal PdfMargins PdfMargins
        {
            get { return this.m_pdfMargins; }
            set { this.m_pdfMargins = value; }
        }

        /// <summary>Gets or sets the PDF header template element.</summary>
        internal PdfPageTemplateElement PdfHeader
        {
            get { return this.m_pdfHeader; }
            set { this.m_pdfHeader = value; }
        }

        /// <summary>Gets or sets the PDF footer template element.</summary>
        internal PdfPageTemplateElement PdfFooter
        {
            get { return this.m_pdfFooter; }
            set { this.m_pdfFooter = value; }
        }

        /// <summary>Gets or sets the PDF page size.</summary>
        internal SizeF PdfPageSize
        {
            get { return this.m_pdfPageSize; }
            set { this.m_pdfPageSize = value; }
        }

        /// <summary>Gets or sets the PDF page orientation.</summary>
        internal PdfPageOrientation Orientation
        {
            get { return this.m_orientation; }
            set { this.m_orientation = value; }
        }

        /// <summary>Gets or sets the page rotation angle.</summary>
        internal PdfPageRotateAngle PageRotateAngle
        {
            get { return this.rotateAngle; }
            set { this.rotateAngle = value; }
        }

        /// <summary>Gets or sets the authentication username.</summary>
        internal string Username
        {
            get { return this.m_username; }
            set { this.m_username = value; }
        }

        /// <summary>Gets or sets the authentication password.</summary>
        internal string Password
        {
            get { return this.m_password; }
            set { this.m_password = value; }
        }

        /// <summary>Gets or sets the viewport size.</summary>
        internal Syncfusion.Drawing.Size ViewPortSize
        {
            get { return this.viewportSize; }
            set { this.viewportSize = value; }
        }

        /// <summary>Gets or sets the extra request headers.</summary>
        internal CefConverterSettings.HttpRequestHeaderCollection HttpRequestHeaders
        {
            get { return this.m_httpRequestHeaders ?? (this.m_httpRequestHeaders = new CefConverterSettings.HttpRequestHeaderCollection()); }
            set { this.m_httpRequestHeaders = value; }
        }

        /// <summary>Gets or sets the POST fields.</summary>
        internal CefConverterSettings.HttpPostFieldCollection HttpPostFields
        {
            get { return this.m_httpPostFields ?? (this.m_httpPostFields = new CefConverterSettings.HttpPostFieldCollection()); }
            set { this.m_httpPostFields = value; }
        }

        /// <summary>Gets or sets the cookies set before navigation.</summary>
        internal CefConverterSettings.CookieCollection Cookies
        {
            get { return this.m_cookies; }
            set { this.m_cookies = value; }
        }

        /// <summary>Gets or sets the window.status value to await.</summary>
        internal string WindowStatus
        {
            get { return this.m_windowStatus; }
            set { this.m_windowStatus = value; }
        }

        /// <summary>Gets or sets the custom CSS injected into the page.</summary>
        internal string Css
        {
            get { return this.style; }
            set { this.style = value; }
        }

        /// <summary>Gets or sets the custom script executed in the page.</summary>
        internal string Javascript
        {
            get { return this.script; }
            set { this.script = value; }
        }

        /// <summary>Gets or sets the HTML header template.</summary>
        internal string HtmlHeader
        {
            get { return this.m_htmlHeader; }
            set { this.m_htmlHeader = value; }
        }

        /// <summary>Gets or sets the HTML footer template.</summary>
        internal string HtmlFooter
        {
            get { return this.m_htmlFooter; }
            set { this.m_htmlFooter = value; }
        }

        /// <summary>Gets or sets the single page layout mode.</summary>
        internal SinglePageLayout SinglePageLayout
        {
            get { return this.m_singlePageLayout; }
            set { this.m_singlePageLayout = value; }
        }

        /// <summary>Gets or sets a value indicating whether local file access is enabled.</summary>
        internal bool EnableLocalFileAccess
        {
            get { return this.m_enableLocalFileAccess; }
            set { this.m_enableLocalFileAccess = value; }
        }

        /// <summary>Gets or sets a value indicating whether lazy image loading is enabled.</summary>
        internal bool EnableLazyLoadImages
        {
            get { return this.m_enableLazyLoadImages; }
            set { this.m_enableLazyLoadImages = value; }
        }

        /// <summary>Gets or sets the command-line arguments.</summary>
        internal CefConverterSettings.CefCommandLineArguments CommandLineArguments
        {
            get { return this.m_commandLineArguments; }
            set { this.m_commandLineArguments = value; }
        }

        /// <summary>Gets or sets the print scale factor.</summary>
        internal double Scale
        {
            get { return this.m_scale; }
            set { this.m_scale = value; }
        }

        /// <summary>Gets or sets a value indicating whether form fields are imported.</summary>
        internal bool EnableForm
        {
            get { return this.m_enableForm; }
            set { this.m_enableForm = value; }
        }

        /// <summary>Gets or sets a value indicating whether bookmarks are imported.</summary>
        internal bool EnableBookmarks
        {
            get { return this.m_enableBookmarks; }
            set { this.m_enableBookmarks = value; }
        }

        /// <summary>Gets or sets a value indicating whether a table of contents is created.</summary>
        internal bool EnableToc
        {
            get { return this.m_enableToc; }
            set { this.m_enableToc = value; }
        }

        /// <summary>Gets or sets the TOC instance used for layout metadata.</summary>
        internal HtmlToPdfToc Toc
        {
            get { return this.m_toc; }
            set { this.m_toc = value; }
        }

        /// <summary>Gets or sets a value indicating whether offline mode is enabled.</summary>
        internal bool EnableOfflineMode
        {
            get { return this.m_enableOfflineMode; }
            set { this.m_enableOfflineMode = value; }
        }

        /// <summary>Gets or sets the proxy settings.</summary>
        internal CefProxySettings ProxySettings
        {
            get { return this.m_proxySettings; }
            set { this.m_proxySettings = value; }
        }

        /// <summary>Gets or sets the encoding used for the temporary HTML file.</summary>
        internal Encoding HtmlEncoding
        {
            get { return this.m_htmlEncoding; }
            set { this.m_htmlEncoding = value; }
        }

        /// <summary>Gets or sets the output stream for the current conversion.</summary>
        internal Stream OutputStream
        {
            get { return this.outputStream; }
            set { this.outputStream = value; }
        }

        #endregion

        #region Public entry points

        /// <summary>
        /// Converts the supplied URL to a PDF document.
        /// </summary>
        /// <param name="url">URL to convert.</param>
        /// <returns>The output PDF document.</returns>
        internal Syncfusion.Pdf.PdfDocument Convert(string url)
        {
            UriBuilder uri = new UriBuilder(url);
            url = uri.Uri.ToString();

            this.format = PDF;

            if (this.PdfHeader != null)
            {
                this.PdfMargins.Top += this.PdfHeader.Height;
            }

            if (this.PdfFooter != null)
            {
                this.PdfMargins.Bottom += this.PdfFooter.Height;
            }

            Stream result = this.RunConversion(url);
            if (result == null)
            {
                throw new PdfException("Failed to convert webpage");
            }

            return this.CefResult(result);
        }

        /// <summary>
        /// Converts an HTML string with the supplied base URL to a PDF document.
        /// Writes the HTML to a temporary file so relative resources resolve.
        /// </summary>
        /// <param name="htmlString">HTML string to convert.</param>
        /// <param name="baseurl">Base URL used to resolve relative resources.</param>
        /// <returns>The output PDF document.</returns>
        internal Syncfusion.Pdf.PdfDocument Convert(string htmlString, string baseurl)
        {
            return this.WithTempHtml(htmlString, baseurl, this.Convert);
        }

        /// <summary>
        /// Converts the supplied URL to an image.
        /// </summary>
        /// <param name="url">URL to convert.</param>
        /// <returns>The captured image.</returns>
        internal Syncfusion.Drawing.Image[] ConvertToImage(string url)
        {
            this.isImageConversion = true;
            try
            {
                UriBuilder uri = new UriBuilder(url);
                url = uri.Uri.ToString();

                this.format = JPG;
                Stream result = this.RunConversion(url);
                if (result == null)
                {
                    throw new PdfException("Failed to convert webpage");
                }

                return new Syncfusion.Drawing.Image[] { Syncfusion.Drawing.Image.FromStream(result) };
            }
            catch (Exception ex)
            {
                throw new PdfException(ex.Message);
            }
            finally
            {
                this.isImageConversion = false;
            }
        }

        /// <summary>
        /// Converts an HTML string with the supplied base URL to an image.
        /// </summary>
        /// <param name="htmlString">HTML string to convert.</param>
        /// <param name="baseurl">Base URL used to resolve relative resources.</param>
        /// <returns>The captured image.</returns>
        internal Syncfusion.Drawing.Image[] ConvertToImage(string htmlString, string baseurl)
        {
            return this.WithTempHtml(htmlString, baseurl, this.ConvertToImage);
        }

        #endregion

        #region Conversion pipeline

        /// <summary>
        /// Shared HTML-string pipeline: writes the (BASE-injected) HTML to a
        /// unique temporary file, runs the conversion delegate against the file
        /// path, and guarantees cleanup of the temp file and its host directory
        /// regardless of conversion outcome.
        /// </summary>
        private T WithTempHtml<T>(string htmlString, string baseurl, Func<string, T> convert)
        {
            string htmlTempPath = this.CreateTempHtmlPath();
            try
            {
                File.WriteAllText(htmlTempPath, InjectBaseUrl(htmlString, baseurl), this.HtmlEncoding);
                return convert(htmlTempPath);
            }
            finally
            {
                DeleteFile(htmlTempPath);
                DeleteTempUserDir(htmlTempPath);
            }
        }

        /// <summary>
        /// Core conversion: ensures CEF is initialized, creates a windowless browser,
        /// waits for the initial load, applies preparation steps and produces output.
        /// </summary>
        /// <param name="url">Target URL.</param>
        /// <returns>The output stream: PDF bytes or image bytes depending on the format.</returns>
        private Stream RunConversion(string url)
        {
            Exception failure = null;
            Stream result = null;

            // The whole browser lifecycle â€” cef_initialize, sync browser
            // creation, message pumping, print and teardown â€” MUST run on one
            // stable thread: in external-pump mode the initializing thread is
            // CEF's UI thread, and cef_browser_host_create_browser_sync is
            // documented as callable only on the UI thread. Web hosts (Kestrel,
            // IIS) dispatch every request on a different thread-pool thread, so
            // the previous direct call succeeded on the first request and
            // returned NULL browsers ("Failed to create browser") on any
            // request that landed on a different thread. Marshalling onto the
            // dedicated engine thread also serializes concurrent conversions,
            // preventing two browsers fighting over the single message loop.
            CefThread.Invoke(delegate
            {
                try
                {
                    result = RunConversionOnEngineThread(url);
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            });

            if (failure != null)
            {
                throw new PdfException(failure.Message, failure);
            }

            return result;
        }

        /// <summary>
        /// Core conversion body. Executed on the engine thread via
        /// <c>CefThread.Invoke</c>; assumes the caller handles init/thread checks.
        /// </summary>
        private Stream RunConversionOnEngineThread(string url)
        {
            Stream result = null;

            if (!CefRuntime.IsInitialized)
            {
                InitializeRuntime();
            }

            PdfPrintCallbackHandler pdfCallback = new PdfPrintCallbackHandler();
            LoadHandlerHandler loadHandler = new LoadHandlerHandler();

            // Shared pump-cancel check: throws when the navigation ended in a
            // load error instead of a load-end; reused by the initial GET and
            // the injected POST navigation waits below.
            void ThrowIfLoadFailed()
            {
                if (loadHandler.LoadError)
                {
                    throw new PdfException(
                        "Failed to load URL: " + (loadHandler.FailedUrl ?? url) +
                        " (error " + loadHandler.ErrorCode + ")");
                }
            }

            LifeSpanHandlerHandler lifeSpanHandler = new LifeSpanHandlerHandler();
            RenderHandlerHandler renderHandler = new RenderHandlerHandler(
                this.m_isViewPortSize ? this.viewportSize.Width : 1024,
                this.m_isViewPortSize && this.viewportSize.Height > 0 ? this.viewportSize.Height : 600);
            // Frame capture is armed ONLY for image conversions (the only
            // consumers of the on_paint buffer). PDF conversions skip each
            // frame copy (up to a width*height*4 allocation per compositor
            // frame) to keep the managed heap quiet during multi-second
            // loads of heavy pages — screenshots do not use the buffer.
            renderHandler.SetFrameCapture(this.isImageConversion);
            RequestHandlerHandler requestHandler = new RequestHandlerHandler(
                this.m_username, this.m_password, this.m_httpPostFields, this.m_httpRequestHeaders);
            this.rendererDied = requestHandler;
            ClientHandler client = new ClientHandler(loadHandler, renderHandler, lifeSpanHandler, requestHandler);

            CefBrowserObject browser = null;
            CefBrowserHostObject hostLocal = null;
            CefDevToolsClient devTools = null;
            try
            {
                lifeSpanHandler.Reset();
                BeginPhase();
                // POST navigations go through frame.load_request: the navigation
                // request exposed in on_before_browse is read-only in CEF 119,
                // and on_before_resource_load runs too late to replace the upload
                // stream of an already-started navigation. load_request additionally
                // requires the browser to have navigated to the request origin
                // first (INVALID_INITIATOR_ORIGIN otherwise), so the browser is
                // created at the target URL (establishing origin via the initial
                // GET) and then immediately re-navigated with the POST request.
                browser = CreateBrowser(client, url, lifeSpanHandler);
                EndPhase("create-browser", url);
                if (browser == null || !browser.IsValid)
                {
                    throw new PdfException("Failed to create browser");
                }

                CefBrowserHostObject host = browser.GetHost();
                hostLocal = host;
                devTools = new CefDevToolsClient(host);
                devTools.AbortPendingResultsWhen = delegate
                {
                    return this.rendererDied != null && this.rendererDied.RendererDied;
                };

                PumpUntil(loadHandler.LoadEndEvent, DEF_TIMEOUT_SECONDS * 1000, ThrowIfLoadFailed);
                EndPhase("load", url);

                // POST navigations are re-driven via an injected form submission:
                // the navigation request exposed in on_before_browse is read-only
                // in CEF 119 (setters silently no-op), on_before_resource_load
                // runs too late to replace the upload stream of an already-started
                // navigation, and frame.load_request with a browser-built
                // cef_post_data_t loses the body on the wire (119 limitation
                // verified empirically). A renderer-submitted form produces a
                // native, fully-formed POST navigation instead.
                if (this.m_httpPostFields != null && this.m_httpPostFields.Count > 0)
                {
                    string encodedFields = BuildFormSubmissionScript(url);
                    using (CefFrameObject mainFrame = browser.GetMainFrame())
                    {
                        mainFrame.ExecuteJavaScript(encodedFields, url, 0);
                    }

                    // Wait for the POST navigation's load-end distinctly from the
                    // (already signaled) initial GET load-end.
                    loadHandler.Reset();
                    PumpUntil(loadHandler.LoadEndEvent, DEF_TIMEOUT_SECONDS * 1000, ThrowIfLoadFailed);
                    EndPhase("post-navigation", url);
                }

                // Load-end fires before subresources/rendering always settle on
                // network pages; printing at that point fails inside Chromium
                // ("PrintToPDF failed with error: Printing failed") or AVs at the
                // vtable call. Wait until the document reports readyState complete.
                WaitForDocumentReady(devTools);
                EndPhase("document-ready", url);

                // Media emulation for print/screen output.
                if (this.mediaType == MediaType.Print || this.mediaType == MediaType.Screen)
                {
                    devTools.ExecuteMethod(
                        "Emulation.setEmulatedMedia",
                        "{\"media\": \"" + this.mediaType.ToString().ToLowerInvariant() + "\"}",
                        5000);
                }
                EndPhase("media-emulation", url);

                // Apply cookies before any reload-triggering steps.
                if (this.m_cookies != null && this.m_cookies.Count > 0)
                {
                    CefCookieHelper.SetCookies(url, this.m_cookies);
                }

                // Viewport width adjustment when an explicit viewport is configured.
                if (this.m_isViewPortSize && !this.isImageConversion && this.viewportSize.Width > 0)
                {
                    devTools.ExecuteMethod(
                        "Runtime.evaluate",
                        "{\"expression\": \"document.body.style.width = '" + this.viewportSize.Width +
                        "px'; document.body.style.margin = 'auto';\"}",
                        5000);
                }

                // Custom CSS injection.
                if (!string.IsNullOrEmpty(this.style))
                {
                    devTools.ExecuteMethod(
                        "Runtime.evaluate",
                        "{\"expression\": " + EncodeJsonString(InsertStyleScript(this.style)) + "}",
                        5000);
                }

                // Custom script execution.
                if (!string.IsNullOrEmpty(this.script))
                {
                    devTools.ExecuteMethod(
                        "Runtime.evaluate",
                        "{\"expression\": " + EncodeJsonString(this.script) + "}",
                        5000);
                }

                // Offline mode emulates network conditions and reloads the page.
                if (this.m_enableOfflineMode)
                {
                    loadHandler.Reset();
                    devTools.ExecuteMethod(
                        "Emulation.setNetworkEmulation",
                        "{\"offline\":true,\"latency\":0,\"downloadThroughput\":-1,\"uploadThroughput\":-1}",
                        5000);
                    devTools.ExecuteMethod("Page.reload", "{}", 5000);
                    PumpUntil(loadHandler.LoadEndEvent, DEF_TIMEOUT_SECONDS * 1000, null);
                }

                // Extra HTTP headers require a reload after being applied.
                if (this.m_httpRequestHeaders != null && this.m_httpRequestHeaders.Count > 0)
                {
                    devTools.ExecuteMethod(
                        "Network.setExtraHTTPHeaders",
                        "{\"headers\": " + BuildHeadersJson(this.m_httpRequestHeaders) + "}",
                        5000);
                    devTools.ExecuteMethod("Network.enable", "{}", 5000);
                    loadHandler.Reset();
                    devTools.ExecuteMethod("Page.reload", "{}", 5000);
                    PumpUntil(loadHandler.LoadEndEvent, DEF_TIMEOUT_SECONDS * 1000, null);
                }

                // Settle again after any reload: the document must reach
                // readyState complete before output is produced.
                if (this.m_enableOfflineMode || (this.m_httpRequestHeaders != null && this.m_httpRequestHeaders.Count > 0))
                {
                    WaitForDocumentReady(devTools);
                    EndPhase("reload-resettle", url);
                }

                // Wait for window.status to reach the configured value.
                if (!string.IsNullOrEmpty(this.m_windowStatus))
                {
                    WaitWindowStatus(devTools);
                    EndPhase("window-status", url);
                }

                // Lazy image loading scrolls the page incrementally to force loads.
                if (this.m_enableLazyLoadImages)
                {
                    LazyLoadScroll(devTools);
                    EndPhase("lazy-load", url);
                }

                // Additional delay after all preparation steps.
                if (this.m_additionalDelay > 0)
                {
                    Thread.Sleep(this.m_additionalDelay);
                    EndPhase("additional-delay", url);
                }

                BeginPhase();
                if (this.format == PDF)
                {
                    result = PrintToPdf(host, pdfCallback, devTools);
                    EndPhase("print-pdf", url);
                }
                else
                {
                    // Kick the OSR surface: windowless browsers produce their
                    // first frame only after a resize notification on some
                    // CEF builds (119 observed); captureScreenshot otherwise
                    // starves waiting for a compositor frame.
                    host.WasResized();
                    result = CaptureImage(devTools);
                    EndPhase("capture-image", url);
                }
            }
            finally
            {
                if (devTools != null)
                {
                    devTools.Dispose();
                }

                // Release the AddRef taken by browser.GetHost(): without this
                // dispose, every conversion leaked one reference on the native
                // cef_browser_host_t (and transitively its object graph).
                if (hostLocal != null)
                {
                    hostLocal.Dispose();
                }

                CloseBrowser(browser, lifeSpanHandler);
                client.Dispose();
                requestHandler.Dispose();
                this.rendererDied = null;
                renderHandler.Dispose();
                lifeSpanHandler.Dispose();
                loadHandler.Dispose();
                pdfCallback.Dispose();
            }

            return result;
        }

        #endregion

        #region Engine helpers

        /// <summary>
        /// Initializes the CEF runtime with this converter's settings and the
        /// standard conversion switches.
        /// </summary>
        private void InitializeRuntime()
        {
            List<string> arguments = new List<string>();
            if (this.m_commandLineArguments != null)
            {
                foreach (string argument in this.m_commandLineArguments)
                {
                    arguments.Add(argument);
                }
            }

            if (this.m_proxySettings != null && this.m_proxySettings.Type != CefProxySettings.CefProxyType.None)
            {
                string proxyUrl = this.m_proxySettings.Type.ToString().ToLowerInvariant()
                    + "://" + this.m_proxySettings.HostName + ":" + this.m_proxySettings.PortNumber;
                arguments.Add("proxy-server=" + proxyUrl);
            }

            // Sandboxed hosting environments (Azure App Service Windows and
            // similar) kill GPU-tree and sandboxed child processes: the GIL
            // sandbox injects a DLL that aborts CSRSS/win32k calls, and the GPU
            // process cannot initialize D3D in a locked-down session. Both cause
            // a hard browser-compositor (or worker) crash -> front-end 502.
            // Route print/page rendering through software rasterization, which
            // matches the environment CefSharp 119 was last verified against.
            // NOTE: only disable-gpu is applied. --disable-gpu-compositing
            // suppresses OSR frame production entirely on on_paint-sensitive
            // builds (119.4.7): get_view_rect is queried but the compositor
            // never delivers frames, so screenshots starve. GPU-compositing
            // off plus windowless rendering routes surfaces through
            // SwiftShader anyway when the GPU process is absent.
            arguments.Add("disable-gpu");

            // V8 JIT crash mitigation: on JS-heavy external pages the renderer
            // fail-fasts (0xc0000409) inside V8 baseline/OSR builtins â€” verified
            // by symbolized crash offsets (Builtin_BaselineOutOfLinePrologue /
            // Builtin_InterpreterOnStackReplacement_ToBaseline) in libcef.dll
            // 119.4.7. Disabling individual tiers (--no-sparkplug,
            // --no-turbofan, combined) does not stop the crash; only full
            // --jitless does. js-flags is NOT copied from the (programmatically
            // appended) browser command line to child processes, so the app
            // handler's on_before_child_process_launch appends it to the
            // RENDERER's own command line only (the GPU process must not get
            // it — jitless V8 in the GPU process breaks OSR frame production;
            // see AppHandler).
            // Interpreter execution is slower for hot page JS but conversion-
            // correct; revisit when the runtime is upgraded from 119.
            arguments.Add("js-flags=--jitless");

            string subProcess = CefRuntime.FindSubProcessExecutable();
            if (subProcess == null)
            {
                throw new PdfException(
                    "The CEF sub-process executable could not be located. Deploy " +
                    CefRuntime.SubProcessExecutableName + ".exe next to the application or under " +
                    "runtimes/win-x64/native.");
            }

            string cachePath = Path.Combine(Path.GetTempPath(), "SynCefHtmlConverter", "Cache");
            Directory.CreateDirectory(cachePath);

            // Optional diagnostics: SYNCEF_LOG_FILE=<path> plus SYNCEF_LOG_SEVERITY
            // (0=INFO..4=ERROR, default 4) enable CEF's own crash log so renderer
            // deaths can be triaged from the log file. Off by default.
            bool enableLogging = !string.IsNullOrEmpty(
                Environment.GetEnvironmentVariable("SYNCEF_LOG_FILE"));
            string logFile = enableLogging
                ? Environment.GetEnvironmentVariable("SYNCEF_LOG_FILE")
                : null;

            // NOTE (hosting): by default the engine pumps the CEF message loop
            // on the calling thread (MultiThreadedMessageLoop=0). Hosts running
            // inside a locked-down worker process (Azure App Service Windows,
            // in-process IIS) can opt into the CefSharp-style background UI
            // thread by setting SYNCEF_MULTI_THREADED_MESSAGE_LOOP=1 â€” see
            // CefRuntime.UseMultiThreadedMessageLoop.
            if (!CefRuntime.Initialize(subProcess, cachePath, arguments.ToArray(), null, null, enableLogging, logFile))
            {
                throw new PdfException("Failed to initialize the CEF runtime");
            }
        }

        /// <summary>
        /// Creates the windowless browser for the conversion.
        /// </summary>
        private CefBrowserObject CreateBrowser(ClientHandler client, string url, LifeSpanHandlerHandler lifeSpanHandler)
        {
            CefWindowInfo windowInfo = new CefWindowInfo();
            windowInfo.WindowlessRenderingEnabled = 1;

            CefBrowserSettings settings = new CefBrowserSettings();
            settings.Size = (UIntPtr)Marshal.SizeOf<CefBrowserSettings>();
            settings.WindowlessFrameRate = 30;
            settings.Javascript = this.m_enableJavaScript ? (int)CefState.Enabled : (int)CefState.Disabled;
            // Opaque white background (ARGB). The 0 default means fully
            // transparent, under which 119's OSR compositor can suppress
            // frame production entirely (on_paint never fires).
            settings.BackgroundColor = 0xFFFFFFFF;

            CefStringUtf16 urlString = CefString.Wrap(url);
            try
            {
                // cef_browser_host_create_browser_sync may ONLY be called on the
                // browser process UI thread. In external-pump mode that is the
                // engine thread itself (CefThread.IsCurrent), so the synchronous
                // call is safe and returns the browser directly. In
                // multi-threaded-message-loop mode (SYNCEF_MULTI_THREADED_MESSAGE_LOOP=1,
                // used by web hosts like Azure App Service) the UI thread belongs
                // to CEF and can never be the caller â€” the sync call then returns
                // NULL ("Failed to create browser"). The async
                // cef_browser_host_create_browser posts to the UI thread
                // internally and is callable from ANY browser-process thread; the
                // created browser pointer is delivered via on_after_created.
                if (CefThread.IsCurrent && !CefRuntime.UseMultiThreadedMessageLoop)
                {
                    IntPtr browserPointer = CefNativeMethods.CefBrowserHostCreateBrowserSync(
                        ref windowInfo, client.Pointer, ref urlString, ref settings, IntPtr.Zero, IntPtr.Zero);
                    return browserPointer == IntPtr.Zero ? null : new CefBrowserObject(browserPointer);
                }

                if (CefNativeMethods.CefBrowserHostCreateBrowserAsync(
                    ref windowInfo, client.Pointer, ref urlString, ref settings, IntPtr.Zero, IntPtr.Zero) == 0)
                {
                    return null;
                }

                IntPtr created = IntPtr.Zero;
                try
                {
                    PumpUntil(lifeSpanHandler.LifecycleEvent, DEF_TIMEOUT_SECONDS * 1000, delegate
                    {
                        if (lifeSpanHandler.AfterCreated)
                        {
                            created = lifeSpanHandler.CreatedBrowser;
                            throw new AsyncCreatedGateReachedException();
                        }
                    });
                }
                catch (AsyncCreatedGateReachedException)
                {
                    // on_after_created delivered the browser pointer â€” success.
                }

                return created == IntPtr.Zero ? null : new CefBrowserObject(created);
            }
            finally
            {
                CefString.Free(ref urlString);
            }
        }

        /// <summary>
        /// Sentinel thrown internally to break out of the PumpUntil loop once
        /// on_after_created has delivered the async-created browser pointer.
        /// Never escapes CreateBrowser.
        /// </summary>
        private sealed class AsyncCreatedGateReachedException : Exception
        {
        }

        /// <summary>
        /// Closes the browser and pumps the loop until on_before_close arrives.
        /// </summary>
        private void CloseBrowser(CefBrowserObject browser, LifeSpanHandlerHandler lifeSpanHandler)
        {
            if (browser == null || !browser.IsValid)
            {
                return;
            }

            try
            {
                CefBrowserHostObject host = browser.GetHost();
                host.CloseBrowser(true);

                // Pump until on_before_close arrives: releasing handlers before
                // CEF finished tearing down the browser dangles its client
                // pointers, which can break OSR frame delivery for every
                // browser created later in the same process (sequential-mode
                // image captures died exactly this way).
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                while (!lifeSpanHandler.BeforeClose && stopwatch.ElapsedMilliseconds < 3000)
                {
                    CefRuntime.PumpMessageLoop();
                    Thread.Sleep(5);
                }
            }
            finally
            {
                browser.Dispose();
            }
        }

        /// <summary>
        /// Starts/resets the phase stopwatch (only when tracing is enabled).
        /// </summary>
        private static void BeginPhase()
        {
            if (!TraceTimingsEnabled)
            {
                return;
            }

            if (phaseStopwatch == null)
            {
                phaseStopwatch = new System.Diagnostics.Stopwatch();
            }

            phaseStopwatch.Restart();
        }

        /// <summary>
        /// Emits "ms" and restarts the stopwatch for the next phase
        /// (no-op unless SYNCEF_TRACE_TIMINGS=1).
        /// </summary>
        private static void EndPhase(string phaseName, string url)
        {
            if (!TraceTimingsEnabled || phaseStopwatch == null)
            {
                return;
            }

            phaseStopwatch.Stop();
            Console.WriteLine("[cef-timing] {0} :: {1} ms :: {2}", phaseName, phaseStopwatch.ElapsedMilliseconds, url ?? "<html>");
            phaseStopwatch.Restart();
        }

        /// <summary>
        /// Renders the loaded page to a PDF file and streams the bytes back.
        /// </summary>
        private Stream PrintToPdf(CefBrowserHostObject host, PdfPrintCallbackHandler pdfCallback, CefDevToolsClient devTools)
        {
            if (!this.m_enableJavaScript)
            {
                // JS was disabled via settings â€” nothing can fire during print.
                return PrintToPdfCore(host, pdfCallback, devTools);
            }

            // Chromium's print pipeline runs inside a script-forbidden scope
            // (Blink CHECK "Invoke in DisallowJavascriptExecutionScope"). If
            // page JS (timers/rAF/microtasks) fires while print_to_pdf is
            // laying out on a JS-heavy page, the renderer fail-fasts
            // (0xC0000409) and the whole sub-process dies. Quiesce page
            // script execution for the duration of the print, then restore.
            bool scriptDisabled = SetScriptExecution(devTools, enabled: false);
            if (!scriptDisabled)
            {
                // An unquiesced print fail-fasts the renderer
                // (0xC0000409) and poisons the shared CEF context for
                // every subsequent conversion. Abort with a meaningful
                // error instead (Â§6 item 17d) - never print unquiesced.
                throw new PdfException(
                    "Page script could not be quiesced before printing; the print was aborted to protect the renderer process.");
            }

            try
            {
                return PrintToPdfCore(host, pdfCallback, devTools);
            }
            finally
            {
                if (scriptDisabled)
                {
                    SetScriptExecution(devTools, enabled: true);
                }
            }
        }

        /// <summary>
        /// Performs the actual print_to_pdf call and awaits completion.
        /// </summary>
        private Stream PrintToPdfCore(CefBrowserHostObject host, PdfPrintCallbackHandler pdfCallback, CefDevToolsClient devTools)
        {
            string tempPdfPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".pdf");

            CefPdfPrintSettings settings = BuildPdfPrintSettings(devTools);
            pdfCallback.Reset();
            try
            {
                host.PrintToPdf(tempPdfPath, ref settings, pdfCallback.Pointer);

                // PDF completion arrives on the UI thread; the pump drives it here.
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                while (!pdfCallback.Completed.IsSet && stopwatch.ElapsedMilliseconds < DEF_TIMEOUT_SECONDS * 1000)
                {
                    this.ThrowIfRendererDied();
                    CefRuntime.PumpMessageLoop();
                    Thread.Sleep(5);
                }

                if (!pdfCallback.Completed.IsSet || !pdfCallback.Success || !File.Exists(tempPdfPath))
                {
                    if (File.Exists(tempPdfPath))
                    {
                        File.Delete(tempPdfPath);
                    }

                    throw new PdfException("PDF generation failed");
                }

                try
                {
                    byte[] pdfBytes = File.ReadAllBytes(tempPdfPath);
                    return new MemoryStream(pdfBytes, 0, pdfBytes.Length, writable: false, publiclyVisible: true);
                }
                finally
                {
                    DeleteFile(tempPdfPath);
                }
            }
            finally
            {
                // Release the struct-embedded header/footer template strings
                // wrapped by BuildPdfPrintSettings (copy=1 allocations the
                // caller owns). Safe no-op for empty/default strings.
                CefString.Free(ref settings.PageRanges);
                CefString.Free(ref settings.HeaderTemplate);
                CefString.Free(ref settings.FooterTemplate);
            }
        }

        /// <summary>
        /// Builds the PDF print settings from the converter configuration.
        /// </summary>
        private CefPdfPrintSettings BuildPdfPrintSettings(CefDevToolsClient devTools)
        {
            CefPdfPrintSettings settings = new CefPdfPrintSettings();
            settings.Landscape = this.m_orientation == PdfPageOrientation.Landscape ? 1 : 0;
            settings.PrintBackground = 1;

            double scale = this.m_scale;
            if (scale == 0)
            {
                double scaleFactor = 1.0;
                if (this.m_isViewPortSize && this.viewportSize.Width > 0)
                {
                    scaleFactor = DEF_CEFVIEWPORT / (double)this.viewportSize.Width;
                    if (scaleFactor <= 0 || scaleFactor > 1.0)
                    {
                        scaleFactor = 1.0;
                    }
                }

                scale = scaleFactor;
            }

            // Viewport wider than the page scales down to fit the page width.
            if (this.m_isViewPortSize && this.viewportSize.Width > this.m_pdfPageSize.Width)
            {
                double fit = this.m_pdfPageSize.Width / this.viewportSize.Width;
                if (fit > 2)
                {
                    scale = 2;
                }
                else if (fit < 0.1)
                {
                    scale = 0.1;
                }
                else
                {
                    scale = fit;
                }
            }

            settings.Scale = scale;

            // Paper size comes from the settings or defaults to letter.
            double paperWidth = this.m_pdfPageSize.Width > 0 ? this.m_pdfPageSize.Width : 612f;
            double paperHeight = this.m_pdfPageSize.Height > 0 ? this.m_pdfPageSize.Height : 792f;
            settings.PaperWidth = ConvertPointsToInches(paperWidth);
            settings.PaperHeight = ConvertPointsToInches(paperHeight);

            settings.MarginType = (int)CefPdfPrintMarginType.Custom;
            settings.MarginTop = ConvertPointsToInches(this.m_pdfMargins != null ? this.m_pdfMargins.Top : 0);
            settings.MarginBottom = ConvertPointsToInches(this.m_pdfMargins != null ? this.m_pdfMargins.Bottom : 0);
            settings.MarginLeft = ConvertPointsToInches(this.m_pdfMargins != null ? this.m_pdfMargins.Left : 0);
            settings.MarginRight = ConvertPointsToInches(this.m_pdfMargins != null ? this.m_pdfMargins.Right : 0);

            if (!string.IsNullOrEmpty(this.m_htmlHeader) || !string.IsNullOrEmpty(this.m_htmlFooter))
            {
                settings.DisplayHeaderFooter = 1;
                settings.HeaderTemplate = CefString.Wrap(this.m_htmlHeader ?? string.Empty);
                settings.FooterTemplate = CefString.Wrap(this.m_htmlFooter ?? string.Empty);
            }

            // Bookmarks/TOC (Chromium 119 print_to_pdf has no generate_document_outline
            // setting â€” outlines are derived DevTools-side / via CefResult assembly).

            return settings;
        }

        /// <summary>
        /// Captures the current page as a JPEG image via DevTools.
        /// </summary>
        private Stream CaptureImage(CefDevToolsClient devTools)
        {

            // Windowless capture requires the Page domain to be enabled before
            // captureScreenshot will produce a frame (119 semantics).
            devTools.ExecuteMethod("Page.enable", "{}", 5000);

            string parameters = "{\"format\": \"jpeg\", \"quality\": 90, \"captureBeyondViewport\": true}";
            string result = devTools.ExecuteMethod("Page.captureScreenshot", parameters, DEF_TIMEOUT_SECONDS * 1000);
            if (string.IsNullOrEmpty(result))
            {
                throw new PdfException("Failed to capture screenshot");
            }

            // The result payload contains {"data": "<base64 jpeg>"}.
            string dataTag = "\"data\":";
            int dataIndex = result.IndexOf(dataTag, StringComparison.OrdinalIgnoreCase);
            if (dataIndex < 0)
            {
                throw new PdfException("Screenshot response did not contain image data");
            }

            int valueStart = result.IndexOf('"', dataIndex + dataTag.Length);
            if (valueStart < 0)
            {
                throw new PdfException("Screenshot response did not contain image data");
            }

            // Find the closing quote, taking escaped quotes into account.
            int cursor = valueStart + 1;
            while (cursor < result.Length)
            {
                if (result[cursor] == '\\' && cursor + 1 < result.Length)
                {
                    cursor += 2;
                    continue;
                }

                if (result[cursor] == '"')
                {
                    break;
                }

                cursor++;
            }

            if (cursor >= result.Length)
            {
                throw new PdfException("Screenshot response did not contain image data");
            }

            string base64 = result.Substring(valueStart + 1, cursor - valueStart - 1);
            byte[] imageBytes = System.Convert.FromBase64String(UnescapeJson(base64));
            return new MemoryStream(imageBytes, 0, imageBytes.Length, writable: false, publiclyVisible: true);
        }

        /// <summary>
        /// Builds a self-contained script that constructs a hidden form with the
        /// configured POST fields and submits it, driving a native renderer-side
        /// POST navigation to |url|. Used because the 119 C-API navigation
        /// request is read-only in on_before_browse and browser-built post data
        /// does not survive load_request on the wire.
        /// </summary>
        private string BuildFormSubmissionScript(string url)
        {
            var builder = new System.Text.StringBuilder();
            builder.Append("(function(){var f=document.createElement('form');")
                .Append("f.method='POST';f.action=").Append(EncodeJsString(url)).Append(";")
                .Append("f.style.display='none';document.body.appendChild(f);");
            foreach (var field in this.m_httpPostFields)
            {
                builder.Append("var i=document.createElement('input');")
                    .Append("i.type='hidden';i.name=").Append(EncodeJsString(field.Key)).Append(";")
                    .Append("i.value=").Append(EncodeJsString(field.Value ?? string.Empty)).Append(";")
                    .Append("f.appendChild(i);");
            }

            builder.Append("f.submit();})();");
            return builder.ToString();
        }

        /// <summary>
        /// Encodes a string as a JavaScript string literal (JSON-compatible).
        /// </summary>
        private static string EncodeJsString(string value)
        {
            var builder = new System.Text.StringBuilder();
            builder.Append('\'');
            foreach (char c in value)
            {
                switch (c)
                {
                    case '\\': builder.Append("\\\\"); break;
                    case '\'': builder.Append("\\'"); break;
                    case '"': builder.Append("\\\""); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '<': builder.Append("\\x3C"); break;
                    case '>': builder.Append("\\x3E"); break;
                    default:
                        if (c < 0x20)
                        {
                            builder.Append("\\x").Append(((int)c).ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(c);
                        }

                        break;
                }
            }

            builder.Append('\'');
            return builder.ToString();
        }

        /// <summary>
        /// Waits until the document reports readyState "complete", pumping the
        /// CEF message loop between checks. Bounded by a short deadline; a page
        /// that never settles proceeds anyway so behavior stays no worse than
        /// the previous implicit fire-on-load-end timing.
        /// </summary>
        private void WaitForDocumentReady(CefDevToolsClient devTools)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            bool firstPass = true;
            while (stopwatch.ElapsedMilliseconds < 10000)
            {
                this.ThrowIfRendererDied();
                string state = EvaluateString(devTools, "document.readyState");
                if (state == "complete")
                {
                    return;
                }

                CefRuntime.PumpMessageLoop();

                // The first readyState evaluation runs during on_load_end; the
                // answer is overwhelmingly "loading" and completes within one or
                // two low-cost checks after the remaining subresources flush. A
                // 50ms sleep here dominated the settle window on simple pages.
                if (firstPass)
                {
                    firstPass = false;
                    Thread.Sleep(5);
                }
                else
                {
                    Thread.Sleep(25);
                }
            }
        }

        /// <summary>
        /// Throws when the renderer process has died; consulted by all wait
        /// helpers below so conversion aborts in ~1 s instead of burning every
        /// remaining timeout against a dead renderer.
        /// </summary>
        private void ThrowIfRendererDied()
        {
            if (this.rendererDied != null && this.rendererDied.RendererDied)
            {
                throw new PdfException(
                    "The renderer process terminated unexpectedly (status " +
                    this.rendererDied.RenderTerminationStatus +
                    "); the conversion was aborted. Disable JavaScript on the page " +
                    "if the target site is known to crash the renderer.");
            }
        }

        /// <summary>
        /// Toggles page script execution via DevTools. Used to quiesce page JS
        /// while print_to_pdf runs: Chromium's print pipeline executes inside a
        /// script-forbidden scope, and pending page JS (timers/rAF/microtasks)
        /// firing during layout aborts the renderer with a Blink CHECK
        /// ("Invoke in DisallowJavascriptExecutionScope") on JS-heavy pages.
        /// </summary>
        /// <returns>True when the toggle was confirmed applied (caller must restore).</returns>
        private static bool SetScriptExecution(CefDevToolsClient devTools, bool enabled)
        {
            // Retry the toggle: on busy/busy-shared renderers the first
            // command result may not confirm within its window, and an
            // unconfirmed disable must not be trusted (printing without it
            // fail-fasts the renderer on JS-heavy pages â€”
            // "Invoke in DisallowJavascriptExecutionScope").
            for (int attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    string result = devTools.ExecuteMethod(
                        "Emulation.setScriptExecutionDisabled",
                        "{\"value\": " + (enabled ? "false" : "true") + "}",
                        10000);
                    if (!string.IsNullOrEmpty(result) && !result.Contains("\"error\""))
                    {
                        if (!enabled)
                        {
                            // Let already-queued renderer tasks drain without
                            // being able to run page script, so print starts
                            // from a quieter message loop. 200ms drains the
                            // common timer/microtask backlog (measured: heavy
                            // sites google/syncfusion/stackoverflow print
                            // cleanly with this window; 500ms was legacy).
                            // The 5ms pump cadence (was 10ms) doubles the
                            // number of pump cycles within the same window,
                            // giving the drain more loop iterations.
                            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                            while (stopwatch.ElapsedMilliseconds < 200)
                            {
                                CefRuntime.PumpMessageLoop();
                                Thread.Sleep(5);
                            }
                        }

                        return true;
                    }
                }
                catch (Exception)
                {
                    // Retry; page JS quiesce is best-effort before failing.
                }

                CefRuntime.PumpMessageLoop();
                Thread.Sleep(100);
            }

            return false;
        }

        /// <summary>
        /// Waits until window.status matches the configured value, pumping the loop.
        /// </summary>
        private void WaitWindowStatus(CefDevToolsClient devTools)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            while (stopwatch.ElapsedMilliseconds < DEF_TIMEOUT_SECONDS * 1000)
            {
                this.ThrowIfRendererDied();
                string status = EvaluateString(devTools, "window.status");
                if (status == this.m_windowStatus)
                {
                    return;
                }

                CefRuntime.PumpMessageLoop();
                Thread.Sleep(50);
            }
        }

        /// <summary>
        /// Scrolls the page in increments to force lazy images to load.
        /// </summary>
        private void LazyLoadScroll(CefDevToolsClient devTools)
        {
            try
            {
                int pageHeight = EvaluateInt(devTools, "document.body.scrollHeight");
                for (int offset = 0; offset < pageHeight; offset += 500)
                {
                    devTools.ExecuteMethod(
                        "Runtime.evaluate",
                        "{\"expression\": \"window.scrollTo(" + offset + ", " + (offset + 500) + ")\"}",
                        2000);
                    CefRuntime.PumpMessageLoop();
                    Thread.Sleep(50);
                }

                devTools.ExecuteMethod(
                    "Runtime.evaluate",
                    "{\"expression\": \"window.scrollTo(0, 0)\"}",
                    2000);
            }
            catch (Exception)
            {
                // Scrolling failures should not abort the conversion.
            }
        }

        /// <summary>
        /// Evaluates a JavaScript expression and returns the resulting string value.
        /// </summary>
        private static string EvaluateString(CefDevToolsClient devTools, string expression)
        {
            string response = devTools.ExecuteMethod(
                "Runtime.evaluate",
                "{\"expression\": " + EncodeJsonString(expression) + ", \"returnByValue\": true}",
                5000);
            return ExtractResultString(response);
        }

        /// <summary>
        /// Evaluates a JavaScript expression and returns the resulting numeric value.
        /// </summary>
        private static int EvaluateInt(CefDevToolsClient devTools, string expression)
        {
            string value = EvaluateString(devTools, expression);
            int result;
            return int.TryParse(value, out result) ? result : 0;
        }

        /// <summary>
        /// Extracts the result.result.value string from a Runtime.evaluate response.
        /// </summary>
        private static string ExtractResultString(string response)
        {
            if (string.IsNullOrEmpty(response))
            {
                return null;
            }

            // Response shape: {"result":{"result":{"type":"string","value":"..."}}}
            string valueTag = "\"value\":";
            int valueIndex = response.IndexOf(valueTag, StringComparison.OrdinalIgnoreCase);
            if (valueIndex < 0)
            {
                return null;
            }

            int quoteStart = response.IndexOf('"', valueIndex + valueTag.Length);
            if (quoteStart < 0)
            {
                return null;
            }

            var builder = new StringBuilder();
            int cursor = quoteStart + 1;
            while (cursor < response.Length)
            {
                char current = response[cursor];
                if (current == '\\' && cursor + 1 < response.Length)
                {
                    builder.Append(UnescapeChar(response[cursor + 1]));
                    cursor += 2;
                    continue;
                }

                if (current == '"')
                {
                    break;
                }

                builder.Append(current);
                cursor++;
            }

            return builder.ToString();
        }

        /// <summary>
        /// Unescapes a single JSON escape character.
        /// </summary>
        private static char UnescapeChar(char escaped)
        {
            switch (escaped)
            {
                case 'n': return '\n';
                case 'r': return '\r';
                case 't': return '\t';
                case 'b': return '\b';
                case 'f': return '\f';
                default: return escaped;
            }
        }

        /// <summary>
        /// Unescapes a JSON string body (without surrounding quotes).
        /// </summary>
        private static string UnescapeJson(string value)
        {
            var builder = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] == '\\' && i + 1 < value.Length)
                {
                    builder.Append(UnescapeChar(value[i + 1]));
                    i++;
                    continue;
                }

                builder.Append(value[i]);
            }

            return builder.ToString();
        }

        /// <summary>
        /// Encodes a managed string as a JSON string literal.
        /// </summary>
        private static string EncodeJsonString(string value)
        {
            var builder = new StringBuilder(value.Length + 2);
            builder.Append('"');
            foreach (char current in value)
            {
                switch (current)
                {
                    case '"': builder.Append("\\\""); break;
                    case '\\': builder.Append("\\\\"); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    default:
                        if (current < ' ')
                        {
                            builder.Append("\\u").Append(((int)current).ToString("x4"));
                        }
                        else
                        {
                            builder.Append(current);
                        }

                        break;
                }
            }

            builder.Append('"');
            return builder.ToString();
        }

        /// <summary>
        /// Builds the headers JSON for Network.setExtraHTTPHeaders.
        /// </summary>
        private static string BuildHeadersJson(CefConverterSettings.HttpRequestHeaderCollection headers)
        {
            var builder = new StringBuilder();
            builder.Append('{');
            bool first = true;
            foreach (var header in headers)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                builder.Append(EncodeJsonString(header.Key));
                builder.Append(':');
                builder.Append(EncodeJsonString(header.Value ?? string.Empty));
                first = false;
            }

            builder.Append('}');
            return builder.ToString();
        }

        /// <summary>
        /// Wraps the CSS injection script used to insert a style element.
        /// </summary>
        private static string InsertStyleScript(string css)
        {
            return "(function() { var style = document.createElement('style');" +
                " style.type = 'text/css'; style.innerHTML = " + EncodeJsonString(css) + ";" +
                " document.head.appendChild(style); })();";
        }

        /// <summary>
        /// Pumps the CEF message loop until the gate is set or the timeout expires.
        /// Aborts immediately when the renderer process dies so failures surface
        /// in ~1 s instead of burning every remaining per-stage timeout.
        /// </summary>
        private void PumpUntil(ManualResetEventSlim gate, int timeoutMs, Action checkCanceled)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            bool spun = false;
            while (!gate.IsSet && stopwatch.ElapsedMilliseconds < timeoutMs)
            {
                this.ThrowIfRendererDied();

                if (checkCanceled != null)
                {
                    checkCanceled();
                }

                CefRuntime.PumpMessageLoop();

                if (!spun)
                {
                    // The gate is frequently already settable within one pump;
                    // spin briefly before falling into the sleep cadence so
                    // already-completed operations do not pay the idle window.
                    if (gate.IsSet)
                    {
                        break;
                    }

                    spun = true;
                    continue;
                }

                // Adaptive cadence: short waits early (events typically arrive
                // immediately after the pump), backing off to 10ms for long
                // waits. The previous fixed 10ms sleep added ~10ms latency to
                // every stage boundary.
                gate.Wait(1);
                if (!gate.IsSet)
                {
                    Thread.Sleep(5);
                }
            }

            if (checkCanceled != null)
            {
                checkCanceled();
            }
        }

        #endregion

        #region PDF assembly

        /// <summary>
        /// Builds the output document from the produced PDF stream, applying
        /// rotation, header/footer templates and hyperlink filtering.
        /// </summary>
        private Syncfusion.Pdf.PdfDocument CefResult(Stream pdfStream)
        {
            Syncfusion.Pdf.PdfDocument document = new Syncfusion.Pdf.PdfDocument();
            document.PageSettings.Rotate = this.rotateAngle;

            if (pdfStream == null)
            {
                throw new PdfException("Failed to convert webpage");
            }

            PdfLoadedDocument loadedDocument = new PdfLoadedDocument(pdfStream);
            int pageCount = loadedDocument.PageCount;

            // Strip hyperlink annotations when they are disabled.
            if (!this.m_enableHyperlink)
            {
                RemoveLinkAnnotations(loadedDocument, pageCount);
            }

            // Single page layout keeps only the first page of the output.
            if (this.m_singlePageLayout != SinglePageLayout.None)
            {
                if (pageCount == 1)
                {
                    document.ImportPageRange(loadedDocument, 0, pageCount - 1);
                }
                else
                {
                    document.ImportPageRange(loadedDocument, 0, 0);
                }
            }
            else
            {
                document.ImportPageRange(loadedDocument, 0, pageCount - 1);
            }

            // Apply the header and footer template elements to the document.
            if (this.m_pdfHeader != null)
            {
                this.m_pdfHeader.Foreground = true;
                this.m_pdfMargins.Top -= this.m_pdfHeader.Height;
                document.Template.Top = this.m_pdfHeader;
            }

            if (this.m_pdfFooter != null)
            {
                this.m_pdfFooter.Foreground = true;
                this.m_pdfMargins.Bottom -= this.m_pdfFooter.Height;
                document.Template.Bottom = this.m_pdfFooter;
            }

            if (this.m_enableBookmarks || this.m_enableToc)
            {
                ImportOutlineBookmarks(document, loadedDocument);
            }

            // NOTE: the loaded document must stay open! ImportPageRange
            // references (not copies) the source document's objects — image
            // XObjects, fonts and content streams are cloned lazily from the
            // source at SAVE time. Closing the loaded document before the
            // caller saves the output silently strips all images and embedded
            // resources (verified: benchmark outputs lost every image after a
            // premature Close(true)). The loaded document and its stream are
            // fully managed and are reclaimed by the GC once the caller
            // releases the returned document, so leaving it open is not a leak.
            return document;
        }

        /// <summary>
        /// Removes link annotations from every page of the loaded document.
        /// </summary>
        private static void RemoveLinkAnnotations(PdfLoadedDocument loadedDocument, int pageCount)
        {
            for (int i = 0; i < pageCount; i++)
            {
                var annotations = loadedDocument.Pages[i].Annotations;
                if (annotations == null)
                {
                    continue;
                }

                for (int j = annotations.Count - 1; j >= 0; j--)
                {
                    var annotation = annotations[j];
                    if (annotation is PdfLoadedTextWebLinkAnnotation
                        || annotation is Syncfusion.Pdf.Interactive.PdfLoadedUriAnnotation
                        || annotation is Syncfusion.Pdf.Interactive.PdfLoadedDocumentLinkAnnotation)
                    {
                        annotations.RemoveAt(j);
                    }
                }
            }
        }

        /// <summary>
        /// Imports the document outline produced by Chromium into the output
        /// document's bookmark collection.
        /// </summary>
        private static void ImportOutlineBookmarks(Syncfusion.Pdf.PdfDocument document, PdfLoadedDocument loadedDocument)
        {
            try
            {
                var bookmarks = loadedDocument.Bookmarks;
                if (bookmarks == null || bookmarks.Count == 0)
                {
                    return;
                }

                foreach (PdfLoadedBookmark bookmark in bookmarks)
                {
                    ImportLoadedBookmark(document, bookmark);
                }
            }
            catch (Exception)
            {
                // Outline import is best effort; ignore malformed outlines.
            }
        }

        /// <summary>
        /// Recursively imports one loaded bookmark into the document.
        /// </summary>
        private static void ImportLoadedBookmark(Syncfusion.Pdf.PdfDocument document, PdfLoadedBookmark bookmark)
        {
            if (bookmark == null)
            {
                return;
            }

            try
            {
                // Destination resolution: PdfLoadedBookmark.Destination returns the
                // base PdfDestination (34.2.9 has no separate loaded-destination type).
                var destination = bookmark.Destination;
                if (destination != null)
                {
                    var newDestination = new Syncfusion.Pdf.Interactive.PdfDestination(
                        document.Pages[destination.PageIndex],
                        new Syncfusion.Drawing.PointF(destination.Location.X, destination.Location.Y));
                    document.Bookmarks.Add(bookmark.Title).Destination = newDestination;
                }
                else
                {
                    document.Bookmarks.Add(bookmark.Title);
                }
            }
            catch (Exception)
            {
                // Skip entries with destinations the wrapper cannot translate.
            }
        }

        #endregion

        #region Utility

        /// <summary>
        /// Converts points to inches (72 points per inch).
        /// </summary>
        private static double ConvertPointsToInches(double points)
        {
            return points / 72.0;
        }

        /// <summary>
        /// Creates the temporary HTML file path honoring TempPath and TempFileName.
        /// </summary>
        private string CreateTempHtmlPath()
        {
            if (string.IsNullOrEmpty(this.TempPath) || string.IsNullOrEmpty(this.TempPath.Trim()))
            {
                this.TempPath = Path.GetTempPath();
            }

            if (!Directory.Exists(this.TempPath))
            {
                throw new DirectoryNotFoundException("Path does not exists");
            }

            string directory = Path.Combine(this.TempPath, Guid.NewGuid().ToString());
            DirectoryInfo info = Directory.CreateDirectory(directory);
            string fileName = string.IsNullOrEmpty(this.m_tempFileName)
                ? Guid.NewGuid().ToString()
                : this.m_tempFileName;
            return Path.Combine(info.FullName, fileName + ".html");
        }

        /// <summary>
        /// Injects a BASE HREF tag into the HTML string when a base url is present.
        /// </summary>
        private static string InjectBaseUrl(string htmlString, string baseurl)
        {
            if (string.IsNullOrEmpty(htmlString) || string.IsNullOrEmpty(baseurl))
            {
                return htmlString;
            }

            if (!Regex.IsMatch(baseurl, DEF_REGEX_URL_PATTERN))
            {
                baseurl = "about:blank";
            }

            if (!baseurl.EndsWith("/") && !baseurl.EndsWith("\\"))
            {
                baseurl += "/";
            }

            Match match = Regex.Match(htmlString, DEF_REGEX_HEADTAG_PATTERN, RegexOptions.IgnoreCase);
            if (match != null && !string.IsNullOrEmpty(baseurl.Trim()))
            {
                Group group = match.Groups["HEAD_TAG_GROUP"];
                htmlString = htmlString.Insert(group.Index + group.Length, string.Format("<BASE HREF=\"{0}\">", baseurl));
            }

            return htmlString;
        }

        /// <summary>
        /// Deletes a file if it exists; failures are ignored.
        /// </summary>
        private static void DeleteFile(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }
            catch (Exception)
            {
                // Temporary file deletion failures must not fail conversions.
            }
        }

        /// <summary>
        /// Deletes the temp sub-directory created for the temporary HTML file.
        /// </summary>
        private static void DeleteTempUserDir(string htmlTempPath)
        {
            try
            {
                string parent = Path.GetDirectoryName(htmlTempPath);
                if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
                {
                    Directory.Delete(parent, true);
                }
            }
            catch (Exception)
            {
                // Directory removal is best effort; temp cleaners will reclaim it.
            }
        }

        #endregion
    }
}