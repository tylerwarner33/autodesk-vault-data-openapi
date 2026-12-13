using System.Net;
using System.Net.Http.Headers;

namespace VaultDataApi.Client;

/// <summary>
/// 	Signs in again and sends the request one more time when the Vault server rejects the session token.
/// </summary>
/// <remarks>
/// 	A Vault session ends after a time without use, and when the Vault server restarts.
/// 	The Vault server then returns <c>401 Unauthorized</c> for the old token.
/// 	Without this handler, each request after that fails until the application restarts.
/// 	The handler does nothing when the token comes from <see cref="VaultOptions.AccessToken"/>, because it cannot get a new one.
/// </remarks>
public sealed class VaultSessionRefreshHandler(VaultAccessTokenProvider accessTokenProvider) : DelegatingHandler
{
	private const string BearerScheme = "Bearer";

	/// <inheritdoc />
	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		// Keep a copy of the body, because a sent request cannot be sent again.
		if (request.Content is not null)
		{
			await request.Content.LoadIntoBufferAsync(cancellationToken);
		}

		HttpResponseMessage response = await base.SendAsync(request, cancellationToken);

		if (response.StatusCode is not HttpStatusCode.Unauthorized
			|| accessTokenProvider.CanSignInAgain is false
			|| request.Headers.Authorization is not { Scheme: BearerScheme, Parameter: { Length: > 0 } rejectedAccessToken })
		{
			return response;
		}

		await accessTokenProvider.ForgetAccessTokenAsync(rejectedAccessToken, cancellationToken);
		string accessToken = await accessTokenProvider.GetAccessTokenAsync(cancellationToken);

		// Do not dispose this request. The response refers to it, and the Kiota retry handler copies its body after a 503.
		HttpRequestMessage retryRequest = await CopyRequestAsync(request, cancellationToken);
		retryRequest.Headers.Authorization = new AuthenticationHeaderValue(BearerScheme, accessToken);

		response.Dispose();
		return await base.SendAsync(retryRequest, cancellationToken);
	}

	private static async Task<HttpRequestMessage> CopyRequestAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		HttpRequestMessage copy = new(request.Method, request.RequestUri)
		{
			Version = request.Version,
			VersionPolicy = request.VersionPolicy,
		};

		foreach (KeyValuePair<string, IEnumerable<string>> header in request.Headers)
		{
			copy.Headers.TryAddWithoutValidation(header.Key, header.Value);
		}

		foreach (KeyValuePair<string, object?> option in request.Options)
		{
			copy.Options.Set(new HttpRequestOptionsKey<object?>(option.Key), option.Value);
		}

		if (request.Content is not null)
		{
			byte[] body = await request.Content.ReadAsByteArrayAsync(cancellationToken);
			copy.Content = new ByteArrayContent(body);

			foreach (KeyValuePair<string, IEnumerable<string>> header in request.Content.Headers)
			{
				copy.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
			}
		}

		return copy;
	}
}
