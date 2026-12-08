# Snippets

Short code to copy for the Vault Data API with the Kiota-generated C# client. Each section names its minimum Vault
release and the sample that runs the full code.

All C# snippets use a `VaultApiClient` from [VaultDataApi.Client](VaultDataApi.Client/README.md):

```csharp
builder.Services.AddVaultApiClient(builder.Configuration.GetSection(VaultOptions.SectionName));
```

## Show a PDF in the Autodesk Viewer

Minimum Vault: 2025.2. Full sample: [ViewerIntegration](ViewerIntegration/README.md).

Two things are necessary:

1. **The URL ends with `.pdf`.**
2. **The page calls `viewer.loadModel`, not `Autodesk.Viewing.Document.load`.**

The Vault Data API has no route that ends with `.pdf`, so a proxy endpoint on your server must supply the URL.

### Why the URL Must End with `.pdf`

`loadModel` selects its file loader from the extension of the URL path. It does not read the `Content-Type` header. The
Vault endpoint `.../file-versions/{id}/content` has no extension, so `loadModel` fails with error 13, "File extension not
supported".

The `.pdf` extension also makes the viewer load the `Autodesk.PDF` extension itself. You do not have to add
`extensions: ['Autodesk.PDF']` to the viewer configuration.

### Why `loadModel` and Not `Document.load`

`Document.load` reads a viewable manifest: a `bubble.json` from Model Derivative, or from the Vault SVF translator for
DWF files. It does not read the bytes of a PDF file. With a PDF, it throws a script error and calls neither of its
callbacks, so nothing tells you why the PDF did not show.

The [viewer integration tutorial](https://aps.autodesk.com/en/docs/vaultdataapi/v2/tutorials/viewer-integration/) gives
`/file-versions/{id}/content` to `Document.load`. It fails for both reasons.

### Why a Proxy Endpoint

- **It supplies the `.pdf` URL.** The Vault endpoint has no extension, and you cannot change its route.
- **It keeps the token on the server.** `loadModel` has no simple way to send an `Authorization` header with this
  request. The tutorial sends the header with `Document.load`, which cannot read a PDF.
- **It prevents CORS problems.** Vault Gateway enforces strict CORS, and the Autodesk Vault team recommends a proxy. The
  page and the proxy have the same origin.

### 1. Proxy Endpoint (ASP.NET Core)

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

`GetAsync` returns the response stream of the Vault server, so the endpoint does not keep the full file in memory.

### 2. Start the Viewer

```javascript
export function initializeViewer(element) {
  return new Promise((resolve, reject) => {
    Autodesk.Viewing.Initializer({ env: 'AutodeskProduction' }, () => {
      const viewer = new Autodesk.Viewing.GuiViewer3D(element);

      if (viewer.start() > 0) {
        reject(new Error('Failed to create a viewer: WebGL is not supported.'));
        return;
      }

      resolve(viewer);
    });
  });
}
```

The initializer options have no token, because the proxy endpoint adds it on the server.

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

The PDF loader does not send an HTTP error (ex. `404`) to the error callback. Check that the file version exists before
you call `loadModel`.

### Not Necessary

The tutorial and other snippets use these settings. The PDF loads with and without each one (see the
[tests](ViewerIntegration/README.md#tests)).

| Settings | Why they are not necessary |
| --- | --- |
| Browser credentials: `useCredentials`, `getAccessToken`, `accessToken` | The browser calls the proxy on the same origin. The proxy adds the Vault token on the server. |
| `extensions: ['Autodesk.PDF']` | `loadModel` loads `Autodesk.PDF` itself for a `.pdf` URL. |
| `{ fileExt: 'pdf' }` | It is not a `loadModel` option. A URL without `.pdf` still fails. |
| Response headers: `Content-Type`, `Content-Disposition` (and `contentDisposition=inline` on the Vault request) | The viewer ignores both headers. The proxy does not copy the Vault headers. Send `Content-Type: application/pdf` anyway, so that a browser that opens the URL itself (ex. a link) shows the PDF. |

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
