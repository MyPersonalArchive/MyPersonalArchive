using Backend.Core.Infrastructure;
using Backend.Core.Providers.Store;
using Backend.Core.Services;
using Backend.Core.Services.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Core.Authentication.Services;

[RegisterService(ServiceLifetime.Scoped)]
public class LocalAuthenticationService : SettingsServiceBase<LocalAuthenticationSettings>
{
	protected override string FileName => "LocalAuthenticationSettings.json";

	public LocalAuthenticationService(SystemSettingsFileStoreFactory fileStoreFactory)
		: base(fileStoreFactory.GetFileStore())
	{
	}


	public async Task<LocalAuthenticationSettings> GetLocalAuthenticationSettingsAsync()
	{
		return await LoadSettingsAsync();
	}

	// public async Task StoreLocalAuthenticationSettingsAsync(LocalAuthenticationSettings settings)
	// {
	// 	await SaveSettingsAsync(settings);
	// 	await _signalRService.PublishToTenantChannel(new ISignalRService.Message("LocalAuthenticationSettingsUpdated", null));
	// }
}


public class LocalAuthenticationSettings : SettingsBase
{
	public IEnumerable<LocalUser> Users { get; set; } = [];

	public class LocalUser
	{
		public required string Username { get; set; }
		public required string Fullname { get; set; }
		public required string Email { get; set; }
		public required byte[] HashedPassword { get; set; }
		public required byte[] Salt { get; set; }
	}
}
