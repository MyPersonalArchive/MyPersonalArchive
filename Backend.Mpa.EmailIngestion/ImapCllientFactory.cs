using Backend.Core.Authentication;
using Backend.Core.Infrastructure;
using Backend.Core.ExternalAccounts.Services;
using MailKit.Net.Imap;
using MailKit.Security;
using Microsoft.Extensions.DependencyInjection;
using Backend.Core.ExternalAccounts;

namespace Backend.Mpa.EmailIngestion;

[RegisterService(ServiceLifetime.Scoped)]
public class ImapClientFactory
{
	private readonly ExternalAccountService _externalAccountService;
	private readonly ExternalAccountProviderService _emailProviderService;
	private readonly AccessTokenHelper _accessTokenHelper;

	public ImapClientFactory(ExternalAccountService externalAccountService,
		ExternalAccountProviderService emailProviderService,
		AccessTokenHelper accessTokenHelper)
	{
		_externalAccountService = externalAccountService;
		_emailProviderService = emailProviderService;
		_accessTokenHelper = accessTokenHelper;
	}

	public async Task<IImapClient> GetImapClient(Guid externalAccountId)
	{
		var externalAccountSettings = await _externalAccountService.GetExternalAccountSettingsAsync();
		var externalAccount = externalAccountSettings.GetExternalAccount(externalAccountId);

		var emailProviderSettings = await _emailProviderService.GetExternalAccountProviderSettingsAsync();
		var authType = emailProviderSettings.GetAuthType(externalAccount.Provider, externalAccount.Credentials.Type);
		var emailProvider = emailProviderSettings.GetExternalAccountProvider(externalAccount.Provider);

		var auth = externalAccount.Credentials;

		var refreshedAuth = await _accessTokenHelper.RefreshAccessTokenIfNeeded(auth, authType);
		if (refreshedAuth != auth)
		{
			externalAccount.Credentials = refreshedAuth;
			await _externalAccountService.Replace(externalAccount);
		}

		try
		{
			var imapClient = await ImapClientFactory.ConnectAsync(refreshedAuth, externalAccount.EmailAddress, emailProvider);
			return imapClient;
		}
		catch (AuthenticationException) when (refreshedAuth is OAuthContext)
		{
			// Token was rejected by the server despite our clock saying it's valid.
			// This can happen due to clock drift, revocation, or provider-side expiry.
			// Force a refresh and retry once.
			var forcedAuth = await _accessTokenHelper.ForceRefreshAccessToken(refreshedAuth, authType);
			externalAccount.Credentials = forcedAuth;
			await _externalAccountService.Replace(externalAccount);

			return await ImapClientFactory.ConnectAsync(forcedAuth, externalAccount.EmailAddress, emailProvider);
		}
	}


	private static async Task<IImapClient> ConnectAsync(IAuthContext auth, string emailAddress, ExternalAccountProviderSettings.ExternalAccountProvider emailProvider)
	{
		var emailService = emailProvider.Services
			.OfType<ExternalAccountProviderSettings.EmailServiceSettings>()
			.SingleOrDefault()
			?? throw new InvalidOperationException($"External account provider '{emailProvider.Provider}' has no email service settings.");
		var secureSocketOptions = Enum.Parse<SecureSocketOptions>(emailService.SecureSocketOptions);

		var imapClient = new ImapClient();
		await imapClient.ConnectAsync(emailService.ImapHost, emailService.ImapPort, secureSocketOptions);

		switch (auth)
		{
			case OAuthContext oauth:
				if(oauth.AccessToken is null) throw new InvalidOperationException("OAuthContext must have a valid access token.");
				await imapClient.AuthenticateAsync(new SaslMechanismOAuth2(emailAddress, oauth.AccessToken));
				break;

			case BasicAuthContext basicAuth:
				await imapClient.AuthenticateAsync(basicAuth.Username, basicAuth.Password);
				break;

			default:
				throw new ArgumentException("Unsupported auth context type.");
		}

		return imapClient;
	}
}