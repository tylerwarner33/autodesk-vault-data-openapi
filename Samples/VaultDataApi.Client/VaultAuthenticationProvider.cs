using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Authentication;

namespace VaultDataApi.Client;

/// <summary>
/// 	Adds the Vault access token to each request as <c>Authorization: Bearer {token}</c>.
/// </summary>
/// <remarks>
/// 	The Kiota <see cref="BaseBearerTokenAuthenticationProvider"/> refuses URLs that do not use HTTPS.
/// 	Many on-premises Vault servers use HTTP, so this provider does not check the scheme.
/// 	Use HTTPS when the Vault server is not on your local network.
/// </remarks>
public sealed class VaultAuthenticationProvider(VaultAccessTokenProvider accessTokenProvider) : IAuthenticationProvider
{
	private const string AuthorizationHeader = "Authorization";

	/// <inheritdoc />
	public async Task AuthenticateRequestAsync(
		RequestInformation request,
		Dictionary<string, object>? additionalAuthenticationContext = null,
		CancellationToken cancellationToken = default)
	{
		if (request.Headers.ContainsKey(AuthorizationHeader))
		{
			return;
		}

		string accessToken = await accessTokenProvider.GetAccessTokenAsync(cancellationToken);
		request.Headers.Add(AuthorizationHeader, $"Bearer {accessToken}");
	}
}
