# Snippets

Short code to copy for the Vault Data API with the Kiota-generated C# client. Each section names its minimum Vault
release and the sample that runs the full code.

All C# snippets use a `VaultApiClient` from [VaultDataApi.Client](VaultDataApi.Client/README.md):

```csharp
builder.Services.AddVaultApiClient(builder.Configuration.GetSection(VaultOptions.SectionName));
```

## Show a PDF in the Autodesk Viewer

Minimum Vault: 2025.2. Full sample: [ViewerIntegration](ViewerIntegration/README.md).

The [viewer integration tutorial](https://aps.autodesk.com/en/docs/vaultdataapi/v2/tutorials/viewer-integration/)
gives `/file-versions/{id}/content` to `Document.load`. That does not show a PDF. Use a proxy endpoint on your server,
and load its URL with `loadModel`.

### 1. Proxy Endpoint (ASP.NET Core)

The route must end with `.pdf`. The viewer selects its PDF loader from the extension of the URL.

```csharp
app.MapGet("/api/vault/vaults/{vaultId}/file-versions/{fileVersionId}/content.pdf",
	async (string vaultId, string fileVersionId, VaultApiClient vaultApiClient, CancellationToken cancellationToken) =>
	{
		Stream? content = await vaultApiClient
			.Vaults[vaultId]
			.FileVersions[fileVersionId]
			.Content
			.GetAsync(cancellationToken: cancellationToken);

		return content is null
			? Results.NotFound()
			: Results.Stream(content, "application/pdf");
	});
```

The browser calls your server, not Vault, so the token stays on the server and there is no CORS problem.

### 2. Start the Viewer

Use no credentials, and load the `Autodesk.PDF` extension.

```javascript
export function initializeViewer(element) {
  return new Promise((resolve, reject) => {
    Autodesk.Viewing.Initializer({ env: 'AutodeskProduction', useCredentials: false }, () => {
      const viewer = new Autodesk.Viewing.GuiViewer3D(element, { extensions: ['Autodesk.PDF'] });

      if (viewer.start() > 0) {
        reject(new Error('Failed to create a viewer: WebGL is not supported.'));
        return;
      }

      resolve(viewer);
    });
  });
}
```

### 3. Load the PDF

```javascript
export function loadPdf(viewer, vaultId, fileVersionId) {
  return new Promise((resolve, reject) => {
    viewer.loadModel(
      `api/vault/vaults/${vaultId}/file-versions/${fileVersionId}/content.pdf`,
      { page: 1 },
      (model) => resolve(model),
      (code, message) => reject(new Error(`The PDF did not load (error ${code}): ${message}`)),
    );
  });
}
```

The PDF loader does not send an HTTP error (ex. `404`) to the error callback. Check that the file version exists
before you call `loadModel`.

## Read the Folder of a Search Result

Minimum Vault: 2025.2. Full sample: [ViewerIntegration](ViewerIntegration/README.md).

A search result has only `parentFolderId`. The folder is in the `included.folder` map of the response.

```csharp
FileVersionResults? fileVersions = await vaultApiClient
	.Vaults[vaultId]
	.FileVersions
	.GetAsync(configuration => configuration.QueryParameters.Q = "pdf");

IReadOnlyDictionary<string, Folder> folders = await (fileVersions?.Included?.Folder)
	.GetIncludedAsync(Folder.CreateFromDiscriminatorValue);
```

`GetIncludedAsync` is in [VaultDataApi.Client](VaultDataApi.Client/README.md#read-included-folders-and-property-definitions).
Kiota does not generate dictionaries from `additionalProperties`, so the map entries are untyped without it.
