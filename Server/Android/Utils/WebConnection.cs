using System;
using System.Net.Http;

namespace H2.Server.Android.Utils
{
    internal sealed class WebConnection : IDisposable
    {
        private readonly HttpClient _httpClient = new();
        private int _timeout;

        internal int Timeout
        {
            get => _timeout;
            set
            {
                _timeout = value;
                _httpClient.Timeout = TimeSpan.FromSeconds(value);
            }
        }

        internal string DownloadString(string address)
        {
            return _httpClient.GetStringAsync(address).GetAwaiter().GetResult();
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }
    }
}
