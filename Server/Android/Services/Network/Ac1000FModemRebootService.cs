using System.Diagnostics;
using System.Net;
using System.Text;
using H2.Server.Android.Services.Network;
using H2.Server.Android.Services.ProviderConfig;
using H2.Server.Android.Models.ProviderConfig;

namespace H2.Server.Android.Services.Network
{
    public sealed class Ac1000FModemRebootService : IModemRebootService, IDisposable
    {
        private const string SystemPath = "/cgi-bin/tools_system.asp";
        private const string LoginPath = "/cgi-bin/requestFromLoginPage";
        private const string CgiCookiePath = "/cgi-bin/";
        private const string LoginSuccessMarker =
            "top.location.replace(\"/cgi-bin/index.asp\");";
        private const string RebootPageMarker =
            "Click \"Reboot\" to restart system with current settings";

        private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(10);
        private readonly CookieContainer _cookies = new();
        private readonly HttpClientHandler _handler;
        private readonly HttpClient _httpClient;
        private readonly IModemAutoRebootSettings _autoRebootSettings;
        private readonly ProviderConfigService _providerConfigService;
        private readonly SemaphoreSlim _rebootLock = new(1, 1);
        private long _lastRebootSubmissionTimestamp;
        private bool _hasRecentRebootSubmission;

        public Ac1000FModemRebootService(
            IModemAutoRebootSettings autoRebootSettings,
            ProviderConfigService providerConfigService
        )
        {
            _autoRebootSettings = autoRebootSettings;
            _providerConfigService = providerConfigService;
            _handler = new HttpClientHandler
            {
                CookieContainer = _cookies,
                UseCookies = true,
                AllowAutoRedirect = false
            };
            _httpClient = new HttpClient(_handler)
            {
                Timeout = TimeSpan.FromSeconds(15)
            };
        }

        public async Task<ModemRebootResult> RebootAsync(
            CancellationToken cancellationToken = default
        )
        {
            if (!await _rebootLock.WaitAsync(0, cancellationToken))
            {
                return Result(
                    ModemRebootStatus.AlreadyRebooting,
                    "Modem đang được reboot bởi một luồng khác"
                );
            }

            try
            {
                var modem = (await _providerConfigService.GetProviderConfigAsync()).Modem;
                if (!TryParseModemUri(modem?.BaseUrl, out Uri? baseUri) || baseUri is null)
                {
                    return Result(ModemRebootStatus.ModemUnavailable, "Vui lòng cấu hình địa chỉ modem WF hợp lệ");
                }
                if (string.IsNullOrWhiteSpace(modem?.Username) || string.IsNullOrWhiteSpace(modem.Password))
                {
                    return Result(ModemRebootStatus.AuthenticationFailed, "Vui lòng cấu hình tài khoản và mật khẩu modem WF");
                }
                if (_hasRecentRebootSubmission &&
                    Stopwatch.GetElapsedTime(_lastRebootSubmissionTimestamp) < Cooldown)
                {
                    return Result(
                        ModemRebootStatus.CooldownActive,
                        "Modem đang trong thời gian chờ sau lần reboot gần nhất"
                    );
                }

                AuthenticationStatus authentication =
                    await AuthenticateWithRetryAsync(baseUri, modem, _httpClient, _cookies, cancellationToken);
                if (authentication != AuthenticationStatus.Success)
                {
                    return AuthenticationResult(authentication);
                }

                RebootPostStatus postStatus =
                    await PostRebootAsync(baseUri, cancellationToken);
                if (postStatus == RebootPostStatus.Unauthorized)
                {
                    authentication = await AuthenticateWithRetryAsync(baseUri, modem, _httpClient, _cookies, cancellationToken);
                    if (authentication != AuthenticationStatus.Success)
                    {
                        return AuthenticationResult(authentication);
                    }

                    postStatus = await PostRebootAsync(baseUri, cancellationToken);
                }

                if (postStatus == RebootPostStatus.Success)
                {
                    MarkRebootSubmission();
                    return Result(
                        ModemRebootStatus.Success,
                        "Đã gửi lệnh reboot modem"
                    );
                }

                if (postStatus == RebootPostStatus.Unknown)
                {
                    MarkRebootSubmission();
                    return Result(
                        ModemRebootStatus.Unknown,
                        "Đã gửi request nhưng không xác định được modem đã nhận lệnh reboot hay chưa"
                    );
                }

                if (postStatus == RebootPostStatus.Disabled)
                {
                    return Result(
                        ModemRebootStatus.Disabled,
                        "Tự reboot modem đang tắt"
                    );
                }

                return postStatus == RebootPostStatus.Unauthorized
                    ? Result(
                        ModemRebootStatus.AuthenticationFailed,
                        "Không thể xác thực với modem"
                    )
                    : Result(
                        ModemRebootStatus.ModemUnavailable,
                        "Không thể gửi lệnh reboot tới modem"
                    );
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (HttpRequestException)
            {
                return Result(
                    ModemRebootStatus.ModemUnavailable,
                    "Không thể kết nối tới modem"
                );
            }
            catch (TaskCanceledException)
            {
                return Result(
                    ModemRebootStatus.ModemUnavailable,
                    "Modem không phản hồi đúng thời gian"
                );
            }
            finally
            {
                _rebootLock.Release();
            }
        }

        public async Task<ModemRebootResult> TestLoginAsync(ModemSettings modem, CancellationToken cancellationToken = default)
        {
            if (!TryParseModemUri(modem.BaseUrl, out Uri? baseUri) || baseUri is null)
                return Result(ModemRebootStatus.ModemUnavailable, "Vui lòng nhập địa chỉ modem WF hợp lệ");
            if (string.IsNullOrWhiteSpace(modem.Username) || string.IsNullOrWhiteSpace(modem.Password))
                return Result(ModemRebootStatus.AuthenticationFailed, "Vui lòng nhập tài khoản và mật khẩu modem WF");

            CookieContainer cookies = new();
            using HttpClientHandler handler = new()
            {
                CookieContainer = cookies,
                UseCookies = true,
                AllowAutoRedirect = false
            };
            using HttpClient client = new(handler) { Timeout = TimeSpan.FromSeconds(15) };
            try
            {
                AuthenticationStatus status = await AuthenticateWithRetryAsync(
                    baseUri, modem, client, cookies, cancellationToken);
                return status == AuthenticationStatus.Success
                    ? Result(ModemRebootStatus.Success, "Đăng nhập modem WF thành công")
                    : AuthenticationResult(status);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                return Result(ModemRebootStatus.ModemUnavailable, "Không thể kết nối tới modem WF");
            }
        }

        private async Task<AuthenticationStatus> AuthenticateAsync(
            Uri baseUri,
            ModemSettings modem,
            HttpClient client,
            CookieContainer cookies,
            CancellationToken cancellationToken
        )
        {
            HttpResponseMessage initialResponse;
            try
            {
                initialResponse = await client.GetAsync(
                    new Uri(baseUri, SystemPath),
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken
                );
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception) when (
                exception is HttpRequestException or TaskCanceledException
            )
            {
                return AuthenticationStatus.Unavailable;
            }

            using (initialResponse)
            {
                if (initialResponse.StatusCode == HttpStatusCode.OK)
                {
                    string existingBody =
                        await ReadContentAsStringAsync(initialResponse.Content, cancellationToken);
                    if (existingBody.Contains(RebootPageMarker, StringComparison.Ordinal))
                    {
                        return AuthenticationStatus.Success;
                    }
                }

                if (initialResponse.StatusCode != HttpStatusCode.Unauthorized)
                {
                    return AuthenticationStatus.Failed;
                }
            }

            Uri systemUri = new(baseUri, SystemPath);
            CookieCollection sessionCookies = cookies.GetCookies(systemUri);
            Cookie? sessionCookie = sessionCookies.Cast<Cookie>().FirstOrDefault(cookie =>
                string.Equals(cookie.Name, "SESSIONID", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(cookie.Value)
            );
            if (sessionCookie == null)
            {
                return AuthenticationStatus.Failed;
            }

            cookies.Add(baseUri, new Cookie("uid", modem.Username, CgiCookiePath));
            cookies.Add(baseUri, new Cookie("psw", modem.Password, CgiCookiePath));

            using HttpResponseMessage loginResponse = await client.GetAsync(
                new Uri(baseUri, LoginPath),
                cancellationToken
            );
            if (loginResponse.StatusCode == HttpStatusCode.Unauthorized)
            {
                return AuthenticationStatus.Unauthorized;
            }

            if (loginResponse.StatusCode != HttpStatusCode.OK)
            {
                return AuthenticationStatus.Failed;
            }

            string loginBody =
                await ReadContentAsStringAsync(loginResponse.Content, cancellationToken);
            if (!loginBody.Contains(LoginSuccessMarker, StringComparison.Ordinal))
            {
                return AuthenticationStatus.Failed;
            }

            using HttpResponseMessage verificationResponse = await client.GetAsync(
                new Uri(baseUri, SystemPath),
                cancellationToken
            );
            if (verificationResponse.StatusCode == HttpStatusCode.Unauthorized)
            {
                return AuthenticationStatus.Unauthorized;
            }

            if (verificationResponse.StatusCode != HttpStatusCode.OK)
            {
                return AuthenticationStatus.Failed;
            }

            string verificationBody =
                await ReadContentAsStringAsync(verificationResponse.Content, cancellationToken);
            return verificationBody.Contains(RebootPageMarker, StringComparison.Ordinal)
                ? AuthenticationStatus.Success
                : AuthenticationStatus.Failed;
        }

        private async Task<AuthenticationStatus> AuthenticateWithRetryAsync(
            Uri baseUri,
            ModemSettings modem,
            HttpClient client,
            CookieContainer cookies,
            CancellationToken cancellationToken
        )
        {
            AuthenticationStatus status = await AuthenticateAsync(baseUri, modem, client, cookies, cancellationToken);
            if (status != AuthenticationStatus.Unauthorized)
            {
                return status;
            }

            status = await AuthenticateAsync(baseUri, modem, client, cookies, cancellationToken);
            return status == AuthenticationStatus.Unauthorized
                ? AuthenticationStatus.Failed
                : status;
        }

        private async Task<RebootPostStatus> PostRebootAsync(
            Uri baseUri,
            CancellationToken cancellationToken
        )
        {
            using FormUrlEncodedContent content = new(
                new Dictionary<string, string>
                {
                    ["testFlag"] = "0",
                    ["rebootFlag0"] = "1",
                    ["restoreFlag0"] = "1",
                    ["rebootFlag1"] = "0",
                    ["restoreFlag1"] = "2",
                    ["rebootFlag2"] = "0",
                    ["restoreFlag2"] = "4"
                }
            );

            try
            {
                using HttpResponseMessage response = await _httpClient.PostAsync(
                    new Uri(baseUri, SystemPath),
                    content,
                    cancellationToken
                );
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    return RebootPostStatus.Unauthorized;
                }

                return response.IsSuccessStatusCode
                    ? RebootPostStatus.Success
                    : RebootPostStatus.Failed;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception) when (
                exception is HttpRequestException or TaskCanceledException
            )
            {
                return RebootPostStatus.Unknown;
            }
        }

        private void MarkRebootSubmission()
        {
            _lastRebootSubmissionTimestamp = Stopwatch.GetTimestamp();
            _hasRecentRebootSubmission = true;
        }

        private static bool TryParseModemUri(string? input, out Uri? uri)
        {
            string value = input?.Trim() ?? string.Empty;
            if (value.Length == 0)
            {
                uri = null;
                return false;
            }
            if (!value.Contains("://", StringComparison.Ordinal)) value = "http://" + value;
            return Uri.TryCreate(value, UriKind.Absolute, out uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
                !string.IsNullOrWhiteSpace(uri.Host) &&
                uri.UserInfo.Length == 0 && uri.AbsolutePath == "/" &&
                uri.Query.Length == 0 && uri.Fragment.Length == 0;
        }

        private static async Task<string> ReadContentAsStringAsync(
            HttpContent content,
            CancellationToken cancellationToken
        )
        {
            byte[] bytes = await content.ReadAsByteArrayAsync(cancellationToken);
            string? charset = content.Headers.ContentType?.CharSet?.Trim('"', '\'');
            if (!string.IsNullOrWhiteSpace(charset))
            {
                try
                {
                    return Encoding.GetEncoding(charset).GetString(bytes);
                }
                catch (ArgumentException)
                {
                    // Một số firmware modem trả charset không hợp lệ trong Content-Type.
                }
            }

            return Encoding.UTF8.GetString(bytes);
        }

        private static ModemRebootResult AuthenticationResult(
            AuthenticationStatus status
        ) => status == AuthenticationStatus.Unavailable
            ? Result(
                ModemRebootStatus.ModemUnavailable,
                "Không thể kết nối tới modem"
            )
            : Result(
                ModemRebootStatus.AuthenticationFailed,
                "Không thể xác thực với modem"
            );

        private static ModemRebootResult Result(
            ModemRebootStatus status,
            string message
        ) => new(status, message);

        public void Dispose()
        {
            _httpClient.Dispose();
            _handler.Dispose();
            _rebootLock.Dispose();
        }

        private enum AuthenticationStatus
        {
            Success,
            Failed,
            Unauthorized,
            Unavailable
        }

        private enum RebootPostStatus
        {
            Success,
            Unauthorized,
            Failed,
            Unknown,
            Disabled
        }
    }
}
