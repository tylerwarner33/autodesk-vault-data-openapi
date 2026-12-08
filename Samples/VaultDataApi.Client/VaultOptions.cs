namespace VaultDataApi.Client;

/// <summary>
/// 	The connection settings for a Vault server.
/// </summary>
/// <remarks>
/// 	Set <see cref="AccessToken"/>, or set <see cref="VaultName"/>, <see cref="UserName"/>, and <see cref="Password"/>.
/// 	Keep secrets out of source control.
/// 	Use user secrets or environment variables (ex. <c>Vault__Password</c>).
/// </remarks>
public sealed class VaultOptions
{
	/// <summary>
	/// 	The name of the configuration section that holds these settings.
	/// </summary>
	public const string SectionName = "Vault";

	/// <summary>
	/// 	The path of the Vault Data API on a Vault server.
	/// </summary>
	public const string ApiPath = "/AutodeskDM/Services/api/vault/v2";

	/// <summary>
	/// 	The address of the Vault server or Vault Gateway (ex. <c>https://vault.example.com</c>).
	/// </summary>
	public string ServerUrl { get; set; } = string.Empty;

	/// <summary>
	/// 	An access token to use for each request.
	/// </summary>
	/// <remarks>
	/// 	A Vault session token (<c>V:...</c>) or a three-legged APS token of a user with an Autodesk ID that maps to a Vault user.
	/// 	A <c>Bearer</c> prefix is optional.
	/// </remarks>
	public string? AccessToken { get; set; }

	/// <summary>
	/// 	The name of the Knowledge Vault to sign in to.
	/// </summary>
	public string? VaultName { get; set; }

	/// <summary>
	/// 	The Vault user name to sign in with.
	/// </summary>
	public string? UserName { get; set; }

	/// <summary>
	/// 	The Vault password to sign in with.
	/// </summary>
	public string? Password { get; set; }

	/// <summary>
	/// 	The application name that the Vault server writes to its audit log.
	/// </summary>
	public string AppCode { get; set; } = "VaultDataApiSamples";

	/// <summary>
	/// 	The base URL of the Vault Data API on <see cref="ServerUrl"/>.
	/// </summary>
	public string BaseUrl => $"{ServerUrl.TrimEnd('/')}{ApiPath}";

	/// <summary>
	/// 	Tells if the settings are sufficient to connect.
	/// </summary>
	/// <remarks>
	/// 	<see cref="ServerUrl"/> must be an absolute HTTP or HTTPS address.
	/// 	A value without a scheme (ex. <c>vault.example.com:8080</c>) is not valid.
	/// </remarks>
	public bool IsValid =>
		Uri.TryCreate(ServerUrl, UriKind.Absolute, out Uri? serverUri)
		&& (serverUri.Scheme == Uri.UriSchemeHttp || serverUri.Scheme == Uri.UriSchemeHttps)
		&& (string.IsNullOrWhiteSpace(AccessToken) is false
			|| (string.IsNullOrWhiteSpace(VaultName) is false && string.IsNullOrWhiteSpace(UserName) is false));
}
