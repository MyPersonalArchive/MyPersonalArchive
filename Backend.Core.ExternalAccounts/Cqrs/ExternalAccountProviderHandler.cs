using Backend.Core.Cqrs.Infrastructure;
using Backend.Core.Cqrs.Infrastructure.Requirements;
using Backend.Core.ExternalAccounts.Services;

namespace Backend.Core.ExternalAccounts.Cqrs;


public class ExternalAccountProvider
{
	public required string Provider { get; set; }
	public required string DisplayName { get; set; }
	public required IEnumerable<string> AuthTypes { get; set; } = [];
}

[RequireAuthentication]
public class GetExternalAccountProviders : IQuery<GetExternalAccountProviders, IEnumerable<ExternalAccountProvider>>
{
	// No parameters to get all stored filters
}


public class ExternalAccountProviderHandler :
	IAsyncQueryHandler<GetExternalAccountProviders, IEnumerable<ExternalAccountProvider>>
{
	private readonly ExternalAccountProviderService _emailProviderService;

	public ExternalAccountProviderHandler(ExternalAccountProviderService emailProviderService)
	{
		_emailProviderService = emailProviderService;
	}


	public async Task<IEnumerable<ExternalAccountProvider>> Handle(GetExternalAccountProviders query)
	{
		var emailProviders = await _emailProviderService.GetExternalAccountProviderSettingsAsync();

		return emailProviders.ExternalAccountProviders.Select(f => new ExternalAccountProvider
		{
			Provider = f.Provider,
			DisplayName = f.DisplayName,
			AuthTypes = f.AuthTypes.Select(at => at.Type)
		});
	}
}

