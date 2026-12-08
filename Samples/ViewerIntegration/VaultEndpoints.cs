using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Serialization;
using VaultDataApi;
using VaultDataApi.Client;
using VaultDataApi.Models;

namespace ViewerIntegration;

/// <summary>
/// 	The proxy endpoints between the browser and the Vault Data API.
/// </summary>
/// <remarks>
/// 	The browser never calls the Vault server.
/// 	The access token stays on this server, and the browser has no CORS problem with the Vault server or Vault Gateway.
/// </remarks>
public static class VaultEndpoints
{
	private const int SearchPageSize = 50;
	private const string PdfExtension = ".pdf";

	/// <summary>
	/// 	Maps the endpoints under <c>/api/vault</c>.
	/// </summary>
	/// <param name="endpoints">
	/// 	The endpoint route builder.
	/// </param>
	/// <returns>
	/// 	The endpoint route builder.
	/// </returns>
	public static IEndpointRouteBuilder MapVaultEndpoints(this IEndpointRouteBuilder endpoints)
	{
		RouteGroupBuilder group = endpoints.MapGroup("/api/vault");

		group.MapGet("/vaults", GetVaultsAsync);
		group.MapGet("/vaults/{vaultId}/pdf-files", SearchPdfFilesAsync);
		group.MapGet("/vaults/{vaultId}/pdf-files/{fileVersionId}", GetPdfFileAsync);

		// The route must end with ".pdf".
		// The viewer uses the extension of the URL to select its PDF loader.
		group.MapGet("/vaults/{vaultId}/file-versions/{fileVersionId}/content.pdf", GetPdfContentAsync);

		return endpoints;
	}

	/// <summary>
	/// 	Gets the Knowledge Vaults on the Vault server.
	/// </summary>
	private static Task<IResult> GetVaultsAsync(VaultApiClient vaultApiClient, CancellationToken cancellationToken) =>
		CallVaultAsync(cancellationToken, async () =>
		{
			VaultCollection? vaults = await vaultApiClient.Vaults.GetAsync(cancellationToken: cancellationToken);

			IEnumerable<VaultSummary> summaries = (vaults?.Results ?? [])
				.Where(vault => vault.Id is not null)
				.Select(vault => new VaultSummary(vault.Id!, vault.Name ?? vault.Id!));

			return Results.Ok(summaries);
		});

	/// <summary>
	/// 	Searches the latest file versions for PDF files.
	/// </summary>
	/// <remarks>
	/// 	Returns the first page of results only.
	/// 	The Vault search looks in all properties, so the endpoint keeps only the results with a <c>.pdf</c> name.
	/// </remarks>
	private static Task<IResult> SearchPdfFilesAsync(
		string vaultId,
		string? query,
		VaultApiClient vaultApiClient,
		CancellationToken cancellationToken) =>
		CallVaultAsync(cancellationToken, async () =>
		{
			string searchText = string.IsNullOrWhiteSpace(query) ? PdfExtension : query.Trim();

			FileVersionResults? fileVersions = await vaultApiClient
				.Vaults[vaultId]
				.FileVersions
				.GetAsync(
					configuration =>
					{
						configuration.QueryParameters.Q = searchText;
						configuration.QueryParameters.OptionlatestOnly = true;
						configuration.QueryParameters.OptionextendedModels = true;
						configuration.QueryParameters.Limit = SearchPageSize;
					},
					cancellationToken);

			// The extension method accepts a null map, so the parentheses keep the call out of the null-conditional chain.
			IReadOnlyDictionary<string, Folder> includedFolders = await (fileVersions?.Included?.Folder)
				.GetIncludedAsync(Folder.CreateFromDiscriminatorValue, cancellationToken);

			IEnumerable<PdfFileSummary> pdfFiles = (fileVersions?.Results ?? [])
				.Select(result => result.FileVersionExtended ?? result.FileVersion)
				.OfType<FileVersion>()
				.Where(IsPdf)
				.Select(fileVersion => ToPdfFileSummary(fileVersion, includedFolders));

			return Results.Ok(pdfFiles);
		});

	/// <summary>
	/// 	Gets one PDF file version.
	/// </summary>
	/// <remarks>
	/// 	The page calls this endpoint before it gives the content URL to the viewer.
	/// 	The PDF loader of the viewer does not report an HTTP error to the <c>loadModel</c> error callback.
	/// </remarks>
	private static Task<IResult> GetPdfFileAsync(
		string vaultId,
		string fileVersionId,
		VaultApiClient vaultApiClient,
		CancellationToken cancellationToken) =>
		CallVaultAsync(cancellationToken, async () =>
		{
			FileVersionExtended? fileVersion = await vaultApiClient
				.Vaults[vaultId]
				.FileVersions[fileVersionId]
				.GetAsync(cancellationToken: cancellationToken);

			if (fileVersion is null)
			{
				return Results.NotFound();
			}

			return IsPdf(fileVersion)
				? Results.Ok(ToPdfFileSummary(fileVersion))
				: NotAPdfProblem(fileVersion);
		});

	/// <summary>
	/// 	Streams the content of a PDF file version from Vault to the viewer.
	/// </summary>
	/// <remarks>
	/// 	The Kiota client returns the response stream of the Vault server.
	/// 	The endpoint copies that stream to the browser without a buffer of the full file.
	/// 	It streams PDF files only, so the proxy does not give other files to the browser.
	/// 	That check is an optional enhancement, not a requirement of the viewer.
	/// </remarks>
	private static Task<IResult> GetPdfContentAsync(
		string vaultId,
		string fileVersionId,
		VaultApiClient vaultApiClient,
		CancellationToken cancellationToken) =>
		CallVaultAsync(cancellationToken, async () =>
		{
			// Optional enhancement: the viewer does not need this check to show a PDF.
			// Without it, this endpoint streams any file that the Vault user can read, because a caller can skip the page
			// and its check. The check costs one more small Vault call for each PDF.
			// To show only the content call, remove the code from here to the next comment.
			FileVersionExtended? fileVersion = await vaultApiClient
				.Vaults[vaultId]
				.FileVersions[fileVersionId]
				.GetAsync(cancellationToken: cancellationToken);

			if (fileVersion is null)
			{
				return Results.NotFound();
			}

			if (IsPdf(fileVersion) is false)
			{
				return NotAPdfProblem(fileVersion);
			}

			// End of the optional check.
			Stream? content = await vaultApiClient
				.Vaults[vaultId]
				.FileVersions[fileVersionId]
				.Content
				.GetAsync(cancellationToken: cancellationToken);

			// No file download name, so the response has no "Content-Disposition: attachment" header.
			return content is null
				? Results.NotFound()
				: Results.Stream(content, "application/pdf");
		});

	private static IResult NotAPdfProblem(FileVersion fileVersion) =>
		Results.Problem(
			title: "Not a PDF file",
			detail: $"{fileVersion.Name} is not a PDF file. This sample shows PDF files only.",
			statusCode: StatusCodes.Status422UnprocessableEntity);

	private static bool IsPdf(FileVersion fileVersion) =>
		fileVersion.Id is not null
		&& fileVersion.Name?.EndsWith(PdfExtension, StringComparison.OrdinalIgnoreCase) is true;

	/// <summary>
	/// 	Makes the summary of a PDF file version.
	/// </summary>
	/// <remarks>
	/// 	A search result has no parent folder, only <see cref="FileVersion.ParentFolderId"/>.
	/// 	The folder is in the <c>included.folder</c> map of the response (see <paramref name="includedFolders"/>).
	/// </remarks>
	private static PdfFileSummary ToPdfFileSummary(FileVersion fileVersion, IReadOnlyDictionary<string, Folder>? includedFolders = null)
	{
		Folder? parent = fileVersion.Parent;

		if (parent is null && fileVersion.ParentFolderId is not null)
		{
			includedFolders?.TryGetValue(fileVersion.ParentFolderId, out parent);
		}

		return new PdfFileSummary(fileVersion.Id!, fileVersion.Name!, fileVersion.Version, parent?.FullName);
	}

	/// <summary>
	/// 	Runs a call to the Vault Data API, and changes a Vault error into a problem details response.
	/// </summary>
	/// <remarks>
	/// 	Kiota throws <see cref="ErrorResponse"/> for the error responses in the spec, and <see cref="ApiException"/> for other errors.
	/// 	<see cref="HttpClient"/> throws <see cref="OperationCanceledException"/> for a timeout and for a canceled request.
	/// 	The token of the request tells which one it is.
	/// </remarks>
	private static async Task<IResult> CallVaultAsync(CancellationToken cancellationToken, Func<Task<IResult>> call)
	{
		try
		{
			return await call();
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			// The browser closed the request. Nothing reads the response.
			return Results.Empty;
		}
		catch (OperationCanceledException)
		{
			return Results.Problem(
				title: "The Vault server did not respond in time",
				detail: "The request to the Vault server timed out.",
				statusCode: StatusCodes.Status504GatewayTimeout);
		}
		catch (ErrorResponse errorResponse)
		{
			return Results.Problem(
				title: errorResponse.Title ?? "Vault error",
				detail: errorResponse.Detail,
				statusCode: errorResponse.ResponseStatusCode is > 0 ? errorResponse.ResponseStatusCode : StatusCodes.Status502BadGateway);
		}
		catch (ApiException apiException)
		{
			return Results.Problem(
				title: "Vault error",
				detail: apiException.Message,
				statusCode: apiException.ResponseStatusCode is > 0 ? apiException.ResponseStatusCode : StatusCodes.Status502BadGateway);
		}
		catch (HttpRequestException httpRequestException)
		{
			return Results.Problem(
				title: "The Vault server is not available",
				detail: httpRequestException.Message,
				statusCode: StatusCodes.Status502BadGateway);
		}
	}

	/// <summary>
	/// 	A Knowledge Vault.
	/// </summary>
	public sealed record VaultSummary(string Id, string Name);

	/// <summary>
	/// 	A PDF file version that the viewer can show.
	/// </summary>
	public sealed record PdfFileSummary(string FileVersionId, string Name, double? Version, string? Folder);
}
