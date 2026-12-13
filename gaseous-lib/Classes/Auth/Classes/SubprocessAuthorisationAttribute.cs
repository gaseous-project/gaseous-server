using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using Microsoft.AspNetCore.Authorization;
using gaseous_server.Classes;
using System.Collections.Concurrent;

namespace Authentication
{
    /// <summary>
    /// Provides functionality for managing and validating subprocess API keys for authorization purposes.
    /// </summary>
    public class SubprocessAuthorisation
    {
        /// <summary>
        /// The correlation ID header used to identify the subprocess.
        /// </summary>
        public static readonly string ApiKeyHeaderId = "X-Subprocess-Id";

        /// <summary>
        /// The API key header used to authenticate the subprocess.
        /// </summary>
        public static readonly string ApiKeyHeaderName = "X-Subprocess-Key";

        /// <summary>
        /// Dictionary storing the mapping of subprocess correlation GUIDs to their corresponding API keys.
        /// </summary>
        public static ConcurrentDictionary<Guid, Guid> SubprocessKeys = new ConcurrentDictionary<Guid, Guid>();

        [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
        public class SubprocessAuthorisationAttribute : ServiceFilterAttribute
        {
            public SubprocessAuthorisationAttribute()
                : base(typeof(SubprocessAuthorisationAuthorizationFilter))
            {
            }
        }

        public class SubprocessAuthorisationAuthorizationFilter : IAuthorizationFilter
        {
            private readonly ISubprocessAuthorisationValidator _apiKeyValidator;

            public SubprocessAuthorisationAuthorizationFilter(ISubprocessAuthorisationValidator apiKeyValidator)
            {
                _apiKeyValidator = apiKeyValidator;
            }

            public void OnAuthorization(AuthorizationFilterContext context)
            {
                // Retrieve the correlation ID from the request headers. If the header is missing or empty, correlationId will be null.
                string? correlationId = context.HttpContext.Request.Headers.TryGetValue(ApiKeyHeaderId, out var correlationValue) ? correlationValue.FirstOrDefault() : null;

                // Retrieve the API key from the request headers. If the header is missing or empty, apiKey will be null.
                string? apiKey = context.HttpContext.Request.Headers.TryGetValue(ApiKeyHeaderName, out var headerValue) ? headerValue.FirstOrDefault() : null;

                if (correlationId == null || apiKey == null || !_apiKeyValidator.IsValid(correlationId, apiKey, ref context))
                {
                    context.Result = new UnauthorizedResult();
                }
            }
        }

        public class SubprocessAuthorisationValidator : ISubprocessAuthorisationValidator
        {
            public bool IsValid(string correlationId, string apiKey, ref AuthorizationFilterContext context)
            {
                // Validate the API key by checking if it exists in the subprocess keys dictionary.

                // fail early if correlationId or apiKey is null or empty
                if (string.IsNullOrEmpty(correlationId) || string.IsNullOrEmpty(apiKey))
                {
                    return false;
                }

                // Parse the correlation ID as a GUID. If parsing fails, return false.
                Guid correlationIdGuid;
                if (!Guid.TryParse(correlationId, out correlationIdGuid))
                {
                    return false;
                }

                // Check correlation ID matches the expected path in the url, marked by the {CorrelationId} token
                var routeCorrelationId = context.HttpContext.Request.RouteValues["CorrelationId"]?.ToString();
                if (routeCorrelationId == null || !Guid.TryParse(routeCorrelationId, out var routeCorrelationIdGuid) || routeCorrelationIdGuid != correlationIdGuid)
                {
                    return false;
                }

                // Parse the API key as a GUID. If parsing fails, return false.
                Guid apiKeyGuid;
                if (!Guid.TryParse(apiKey, out apiKeyGuid))
                {
                    return false;
                }

                if (SubprocessKeys.TryGetValue(correlationIdGuid, out var value))
                {
                    // Check if the retrieved value matches the API key GUID.
                    if (value != apiKeyGuid)
                    {
                        return false;
                    }

                    return true;
                }
                else
                {
                    return false;
                }
            }
        }

        public interface ISubprocessAuthorisationValidator
        {
            bool IsValid(string correlationId, string apiKey, ref AuthorizationFilterContext context);
        }
    }
}