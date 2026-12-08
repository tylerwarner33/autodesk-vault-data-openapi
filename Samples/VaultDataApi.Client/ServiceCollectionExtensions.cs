using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Kiota.Http.HttpClientLibrary;

namespace VaultDataApi.Client;

/// <summary>
/// 	Registers the Kiota-generated <see cref="VaultApiClient"/> for dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
	/// <summary>
	/// 	Adds a singleton <see cref="VaultApiClient"/> that authenticates with the settings in <paramref name="configuration"/>.
	/// </summary>
	/// <param name="services">
	/// 	The service collection.
	/// </param>
	/// <param name="configuration">
	/// 	The configuration section that holds the <see cref="VaultOptions"/>.
	/// </param>
	/// <returns>
	/// 	The service collection.
	/// </returns>
	public static IServiceCollection AddVaultApiClient(this IServiceCollection services, IConfiguration configuration)
	{
		services
			.AddOptions<VaultOptions>()
			.Bind(configuration)
			.Validate(
				vaultOptions => vaultOptions.IsValid,
				$"Set {VaultOptions.SectionName}:ServerUrl to an HTTP or HTTPS address, and set {VaultOptions.SectionName}:AccessToken or {VaultOptions.SectionName}:VaultName and {VaultOptions.SectionName}:UserName.")
			.ValidateOnStart();

		services.AddSingleton<VaultAccessTokenProvider>();

		services.AddSingleton(serviceProvider =>
		{
			VaultOptions vaultOptions = serviceProvider.GetRequiredService<IOptions<VaultOptions>>().Value;
			VaultAccessTokenProvider accessTokenProvider = serviceProvider.GetRequiredService<VaultAccessTokenProvider>();
			VaultAuthenticationProvider authenticationProvider = new(accessTokenProvider);

			// The Kiota default handlers (retry, redirect, and others), then the handler that signs in again after a 401.
			IList<DelegatingHandler> handlers = KiotaClientFactory.CreateDefaultHandlers();
			handlers.Add(new VaultSessionRefreshHandler(accessTokenProvider));
			HttpClient httpClient = KiotaClientFactory.Create(handlers);

			// Set the absolute base URL before the client is created.
			// If BaseUrl is empty, the client sets it to the relative server URL in the spec ("/AutodeskDM/Services/api/vault/v2").
			HttpClientRequestAdapter requestAdapter = new(authenticationProvider, httpClient: httpClient)
			{
				BaseUrl = vaultOptions.BaseUrl,
			};

			return new VaultApiClient(requestAdapter);
		});

		return services;
	}
}
