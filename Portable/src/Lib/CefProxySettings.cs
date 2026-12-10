using System;

namespace Syncfusion.HtmlConverter
{
    /// <summary>
    /// Represents the proxy settings for the CEF browser engine.
    /// </summary>
    public class CefProxySettings
    {
        #region Fields

        private int m_portNumber;
        private string m_hostname;
        private CefProxyType m_type;
        private string m_username;
        private string m_password;

        #endregion

        #region Properties

        /// <summary>Gets or sets the proxy host name.</summary>
        public string HostName
        {
            get
            {
                return m_hostname;
            }
            set
            {
                m_hostname = value;
            }
        }

        /// <summary>Gets or sets the proxy port number.</summary>
        public int PortNumber
        {
            get
            {
                return m_portNumber;
            }
            set
            {
                if (value > -1 && value < 65535)
                    m_portNumber = value;
                else
                    throw new Exception("Invalid port number. Port number must be range from 0 to 65535.");
            }
        }

        /// <summary>Gets or sets the proxy type.</summary>
        public CefProxyType Type
        {
            get
            {
                return m_type;
            }
            set
            {
                m_type = value;
            }
        }

        /// <summary>Gets or sets the proxy user name.</summary>
        public string Username
        {
            get
            {
                return m_username;
            }
            set
            {
                m_username = value;
            }
        }

        /// <summary>Gets or sets the proxy password.</summary>
        public string Password
        {
            get
            {
                return m_password;
            }
            set
            {
                m_password = value;
            }
        }

        #endregion

        #region Constructor

        /// <summary>Initializes a new instance of the <see cref="CefProxySettings"/> class.</summary>
        public CefProxySettings()
        {
            HostName = string.Empty;
            PortNumber = 0;
            Type = CefProxyType.None;
            Username = string.Empty;
            Password = string.Empty;
        }

        #endregion

        /// <summary>Specifies the proxy type.</summary>
        public enum CefProxyType
        {
            /// <summary>No proxy.</summary>
            None,
            /// <summary>HTTP proxy type.</summary>
            Http,
            /// <summary>SOCKS5 proxy type.</summary>
            Socks5
        }
    }
}
