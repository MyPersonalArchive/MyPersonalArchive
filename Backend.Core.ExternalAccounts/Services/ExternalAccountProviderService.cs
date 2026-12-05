using Backend.Core.Infrastructure;
using Backend.Core.Services;
using Backend.Core.Services.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json.Serialization;
using Backend.Core.Providers.Store;


namespace Backend.Core.ExternalAccounts.Services;

[RegisterService(ServiceLifetime.Scoped)]
public class ExternalAccountProviderService : SettingsServiceBase<ExternalAccountProviderSettings>
{
	protected override string FileName => "ExternalAccountProviderSettings.json";

	private readonly ISignalRService _signalRService;

	public ExternalAccountProviderService(ISignalRService signalRService, SystemSettingsFileStoreFactory fileStoreFactory)
		: base(fileStoreFactory.GetFileStore())
	{
		_signalRService = signalRService;
	}

	public async Task<ExternalAccountProviderSettings> GetExternalAccountProviderSettingsAsync()
	{
		return await LoadSettingsAsync();
	}

}


public class ExternalAccountProviderSettings : SettingsBase
{
	public List<ExternalAccountProvider> ExternalAccountProviders { get; set; } = [];

	public class ExternalAccountProvider
	{
		public required string Provider { get; set; }
		public required string DisplayName { get; set; }
		public required IEnumerable<ExternalAccountProviderSettings.IExternalAccountServiceSettings> Services { get; set; } = [];
		public required List<IAuthType> AuthTypes { get; set; } = [];
	}


	[JsonDerivedType(typeof(EmailServiceSettings), typeDiscriminator: "email")]
	// [JsonDerivedType(typeof(FileServiceSettings), typeDiscriminator: "file")]
	public interface IExternalAccountServiceSettings
	{
		public string Type { get; }
	}

	public class EmailServiceSettings : IExternalAccountServiceSettings
	{
		public string Type => "email";

		public required string ImapHost { get; set; }
		public required int ImapPort { get; set; }
		public required string SecureSocketOptions { get; set; }
	}

	// public class FileServiceSettings : IExternalAccountServiceSettings
	// {
	// 	public string Type => "file";
	// }


	[JsonDerivedType(typeof(OAuthAuthType), typeDiscriminator: "oauth")]
	[JsonDerivedType(typeof(BasicAuthType), typeDiscriminator: "basic")]
	public interface IAuthType
	{
		public string Type { get; }
	}

	public class OAuthAuthType : IAuthType
	{
		public string Type => "oauth";
		public required string TokenEndpoint { get; set; }
		public required string AuthEndpoint { get; set; }
		public string? UserInfoEndpoint { get; set; }
		public required string ClientId { get; set; }
		public required string ClientSecret { get; set; }
		public required List<string> Scopes { get; set; } = [];
	}

	public class BasicAuthType : IAuthType
	{
		public string Type => "basic";
	}
}


public static class ExternalAccountProviderSettingsQueryExtensions{
	extension(ExternalAccountProviderSettings settings)
	{
		public ExternalAccountProviderSettings.ExternalAccountProvider GetExternalAccountProvider(string providerName)
		{
			return settings.ExternalAccountProviders.FirstOrDefault(p => p.Provider == providerName) ?? throw new Exception("Unknown external account provider");
		}

		public ExternalAccountProviderSettings.IAuthType GetAuthType(string providerName, string authType)
		{
			var emailProvider = settings.GetExternalAccountProvider(providerName);
			return emailProvider.AuthTypes.FirstOrDefault(a => a.Type == authType) ?? throw new Exception("Unknown auth type");
		}
	}
}