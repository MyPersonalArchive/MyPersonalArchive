using Backend.Core.Authentication.Configuration;
using Backend.Core.Cqrs.Infrastructure;
using Backend.Core.Cqrs.Infrastructure.Requirements;
using Microsoft.Extensions.Options;

namespace Backend.Core.Authentication.Cqrs;

[AuthenticationNotRequired]
public class GetAuthSettings : IQuery<GetAuthSettings, GetAuthSettings.Response>
{
	public class Response
	{
		required public string? OidcAuthUrl { get; set; }
		required public string? OidcRegisterUrl { get; set; }
		required public bool IsManaged { get; set; }
	}
}

public class AuthSettingsHandler : IQueryHandler<GetAuthSettings, GetAuthSettings.Response>
{
	private readonly OidcConfig _oidcConfig;

	public AuthSettingsHandler(IOptions<OidcConfig> oidcConfig)
	{
		_oidcConfig = oidcConfig.Value;
	}

	public GetAuthSettings.Response Handle(GetAuthSettings query)
	{
		var isOidcValidForLoginFlow = _oidcConfig.IsValidForLoginFlow();
		return new GetAuthSettings.Response
		{
			OidcAuthUrl = isOidcValidForLoginFlow ? "/api/oidc/signin" : null,
			OidcRegisterUrl = isOidcValidForLoginFlow ? "/api/oidc/register" : null,
			IsManaged = isOidcValidForLoginFlow
		};
	}
}
