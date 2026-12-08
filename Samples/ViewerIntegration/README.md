# Viewer Integration

Show a PDF file from Vault in the [Autodesk Viewer](https://aps.autodesk.com/en/docs/viewer/v7/developers_guide/overview/).
This sample is a working version of the Autodesk tutorial
[Integrate Autodesk Viewer with Vault](https://aps.autodesk.com/en/docs/vaultdataapi/v2/tutorials/viewer-integration/).

## Why the Tutorial Does Not Work for PDF Files

The tutorial gives the URL `/file-versions/{id}/content` to `Autodesk.Viewing.Document.load`, with the Vault token in
the options. This does not show the PDF:

- `Document.load` expects a viewable manifest (ex. `bubble.json`), not the bytes of a PDF file.
- The viewer selects its PDF loader from the extension of the URL. The URL `.../content` has no `.pdf` extension.
- The browser calls the Vault server directly. Vault Gateway enforces strict CORS, so the browser blocks the request.
  The Autodesk Vault team recommends a proxy API.

Christian Gessner tells about this problem in his Autodesk University 2025 class
[Unlocking the Potential of the Autodesk Vault Data API](https://github.com/christiangessner/AU2025_1343).

## How This Sample Works

```text
Browser (Autodesk Viewer)                ViewerIntegration (ASP.NET Core)          Vault server
-------------------------                --------------------------------          ------------
loadModel(".../content.pdf")      --->   GET .../content.pdf
  no token, same origin                    VaultApiClient (Kiota)           --->   GET .../file-versions/{id}/content
                                                                                    Authorization: Bearer V:...
                                   <---    stream as application/pdf        <---   file content
```

1. **The browser calls this application, not Vault.** The proxy endpoints are on the same origin as the page, so there
   is no CORS problem. The access token stays on the server.
2. **The content route ends with `.pdf`.** `GET /api/vault/vaults/{vaultId}/file-versions/{fileVersionId}/content.pdf`
   gives the viewer a URL with the extension that selects its PDF loader.
3. **The proxy streams the content.** The generated `ContentRequestBuilder.GetAsync` returns the response stream of the
   Vault server. The endpoint copies it to the browser as `application/pdf` with no `Content-Disposition: attachment`
   header, so the full file is never in memory.
4. **The viewer starts with no credentials and the `Autodesk.PDF` extension.** `useCredentials: false` in the
   initializer options, and `extensions: ['Autodesk.PDF']` in the viewer configuration.
5. **The page loads the PDF with `viewer.loadModel`**, not `Document.load`.

### The Proxy Endpoint

[VaultEndpoints.cs](VaultEndpoints.cs):

```csharp
group.MapGet("/vaults/{vaultId}/file-versions/{fileVersionId}/content.pdf", GetPdfContentAsync);

Stream? content = await vaultApiClient
	.Vaults[vaultId]
	.FileVersions[fileVersionId]
	.Content
	.GetAsync(cancellationToken: cancellationToken);

return content is null
	? Results.NotFound()
	: Results.Stream(content, "application/pdf");
```

### The Viewer

[wwwroot/js/viewer.js](wwwroot/js/viewer.js):

```javascript
Autodesk.Viewing.Initializer({ env: 'AutodeskProduction', useCredentials: false }, () => {
  const viewer = new Autodesk.Viewing.GuiViewer3D(element, { extensions: ['Autodesk.PDF'] });
  viewer.start();

  viewer.loadModel(
    `api/vault/vaults/${vaultId}/file-versions/${fileVersionId}/content.pdf`,
    { page: 1 },
    (model) => console.log('PDF loaded'),
    (code, message) => console.error('PDF load error', code, message),
  );
});
```

### Endpoints

| Endpoint | Generated client call | Contents |
| --- | --- | --- |
| `GET /api/vault/vaults` | `Vaults.GetAsync` | The Knowledge Vaults |
| `GET /api/vault/vaults/{vaultId}/pdf-files?query=` | `Vaults[id].FileVersions.GetAsync` | The first page of latest file versions with a `.pdf` name |
| `GET /api/vault/vaults/{vaultId}/pdf-files/{fileVersionId}` | `Vaults[id].FileVersions[id].GetAsync` | One PDF file version. `422` if it is not a PDF file. |
| `GET /api/vault/vaults/{vaultId}/file-versions/{fileVersionId}/content.pdf` | `Vaults[id].FileVersions[id].Content.GetAsync` | The PDF content, streamed |

The search response has no folder on each result, only `parentFolderId`. The Vault server sends the folders in a
separate `included.folder` map that uses the folder ID as the key. The search endpoint reads the map with
`GetIncludedAsync` from `VaultDataApi.Client` (see
[Read Included Folders](../VaultDataApi.Client/README.md#read-included-folders-and-property-definitions)).

A Vault error becomes a [problem details](https://www.rfc-editor.org/rfc/rfc9457) response with the status code and
the `detail` text from Vault. The generated client throws `ErrorResponse` for these errors.

The page gets the file version before it calls `loadModel`. The PDF loader of the viewer does not send an HTTP error
(ex. `404`) to the `loadModel` error callback. It throws an error that the page cannot catch, so a missing file would
fail with no message.

## Run the Sample

1. Set the Vault connection with user secrets. See [Connect to Vault](../README.md#connect-to-vault).
2. Start the application:

   ```powershell
   dotnet run --project Samples/ViewerIntegration
   ```

3. Open `http://localhost:5280`, select a Knowledge Vault, and search for a PDF file. Or type a file version ID and
   click **Open**.

## Limits

- PDF files only. For DWF and DWFx files, Vault makes SVF viewables (`GET /file-versions/{id}/svf/bubble.json`). The
  viewer then loads the other SVF files relative to `bubble.json`, and these paths are not in the spec.
- The search shows the first page of results only (50).
- The sample signs in one time and keeps the session token. If the Vault session ends, restart the application.
- The proxy endpoints have no authentication. Do not expose this sample on a public network.
