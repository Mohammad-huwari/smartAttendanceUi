using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace smartAttendanceUi.Services.Api
{
    /// <summary>
    /// يقرأ الـ JWT من الكوكي "AccessToken" ويضيفه كهيدر Authorization لكل طلب للـ BackendApi.
    /// </summary>
    public class BackendAuthHandler : DelegatingHandler
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        public const string AccessTokenCookieName = "AccessToken";

        public BackendAuthHandler(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var ctx = _httpContextAccessor.HttpContext;

            if (ctx != null &&
                ctx.Request.Cookies.TryGetValue(AccessTokenCookieName, out var token) &&
                !string.IsNullOrWhiteSpace(token))
            {
                // أضف الهيدر فقط إذا مش مضاف أصلًا
                if (!request.Headers.Contains("Authorization"))
                {
                    request.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                }
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}
