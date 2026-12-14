using Microsoft.Extensions.Options;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;
using VaultDataApi.Models;
using VaultDataApi.Sessions;

namespace VaultDataApi.Client;

/// <summary>
/// 	Supplies the access token for requests to the Vault Data API.
/// </summary>
/// <remarks>
/// 	Uses <see cref="VaultOptions.AccessToken"/> when it is set.
/// 	Otherwise, signs in with the Vault credentials and keeps the session token until the Vault server rejects it.
/// </remarks>
public sealed class VaultAccessTokenProvider(IOptions<VaultOptions> options)
{
	private const string BearerScheme = "Bearer ";

	private readonly SemaphoreSlim _signInLock = new(1, 1);
	private string? _accessToken;

	/// <summary>
	/// 	Tells if the provider can get a new token after the Vault server rejects one.
	/// </summary>
	/// <remarks>
	/// 	Only a session from the Vault credentials can be made again.
	/// 	A configured <see cref="VaultOptions.AccessToken"/> cannot.
	/// </remarks>
	public bool CanSignInAgain => string.IsNullOrWhiteSpace(options.Value.AccessToken);

	/// <summary>
	/// 	Gets the access token, without the <c>Bearer</c> scheme.
	/// </summary>
	/// <param name="cancellationToken">
	/// 	The token to cancel the sign-in.
	/// </param>
	/// <returns>
	/// 	The access token.
	/// </returns>
	public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
	{
		// Read the field one time, because ForgetAccessTokenAsync can clear it between the check and the return.
		string? currentAccessToken = _accessToken;

		if (currentAccessToken is not null)
		{
			return currentAccessToken;
		}

		VaultOptions vaultOptions = options.Value;

		if (string.IsNullOrWhiteSpace(vaultOptions.AccessToken) is false)
		{
			_accessToken = RemoveBearerScheme(vaultOptions.AccessToken);
			return _accessToken;
		}

		await _signInLock.WaitAsync(cancellationToken);

		try
		{
			_accessToken ??= await SignInAsync(vaultOptions, cancellationToken);
			return _accessToken;
		}
		finally
		{
			_signInLock.Release();
		}
	}

	/// <summary>
	/// 	Forgets a token that the Vault server rejected, so that the next call to <see cref="GetAccessTokenAsync"/> signs in again.
	/// </summary>
	/// <remarks>
	/// 	Forgets the token only if it is still the current one.
	/// 	So when many requests fail at the same time, the provider signs in one time only.
	/// </remarks>
	/// <param name="rejectedAccessToken">
	/// 	The token that the Vault server rejected, without the <c>Bearer</c> scheme.
	/// </param>
	/// <param name="cancellationToken">
	/// 	The token to cancel the wait for the lock.
	/// </param>
	public async Task ForgetAccessTokenAsync(string rejectedAccessToken, CancellationToken cancellationToken = default)
	{
		await _signInLock.WaitAsync(cancellationToken);

		try
		{
			if (_accessToken == rejectedAccessToken)
			{
				_accessToken = null;
			}
		}
		finally
		{
			_signInLock.Release();
		}
	}

	/// <summary>
	/// 	Creates a Vault session with the Vault credentials in <paramref name="vaultOptions"/>.
	/// </summary>
	/// <remarks>
	/// 	<c>POST /sessions</c> needs no authorization, so this client uses an <see cref="AnonymousAuthenticationProvider"/>.
	/// </remarks>
	private static async Task<string> SignInAsync(VaultOptions vaultOptions, CancellationToken cancellationToken)
	{
		using HttpClientRequestAdapter requestAdapter = new(new AnonymousAuthenticationProvider())
		{
			BaseUrl = vaultOptions.BaseUrl,
		};

		VaultApiClient anonymousClient = new(requestAdapter);

		SessionsPostRequestBody body = new()
		{
			Input = new SessionsPostRequestBody_input
			{
				Vault = vaultOptions.VaultName,
				UserName = vaultOptions.UserName,
				Password = vaultOptions.Password ?? string.Empty,
				AppCode = vaultOptions.AppCode,
			},
		};

		Session? session = await anonymousClient.Sessions.PostAsync(body, cancellationToken: cancellationToken);

		return session?.AccessToken is { Length: > 0 } accessToken
			? accessToken
			: throw new InvalidOperationException("The Vault server returned no access token.");
	}

	private static string RemoveBearerScheme(string accessToken)
	{
		string trimmed = accessToken.Trim();

		return trimmed.StartsWith(BearerScheme, StringComparison.OrdinalIgnoreCase)
			? trimmed[BearerScheme.Length..].Trim()
			: trimmed;
	}
}
