# Viewer Integration

Show a PDF file from Vault in the [Autodesk Viewer](https://aps.autodesk.com/en/docs/viewer/v7/developers_guide/overview/).
This sample is a working version of the Autodesk tutorial
[Integrate Autodesk Viewer with Vault](https://aps.autodesk.com/en/docs/vaultdataapi/v2/tutorials/viewer-integration/).

## What Makes the PDF Load

Two things are necessary. For the reason behind each one, see
[Show a PDF in the Autodesk Viewer](../Snippets/Show-PDF-In-Viewer.md).

1. **The URL ends with `.pdf`.**
2. **The page calls `viewer.loadModel`, not `Autodesk.Viewing.Document.load`.**

The Vault endpoint `.../file-versions/{id}/content` has no `.pdf` extension, so a proxy endpoint on your server must
give the viewer that URL. The proxy also keeps the token on the server, and the browser has no CORS problem.

The tutorial gives `/file-versions/{id}/content` to `Document.load`, with the Vault token in the options. It fails on
both points. Christian Gessner tells about this problem in his Autodesk University 2025 class
[Unlocking the Potential of the Autodesk Vault Data API](https://github.com/christiangessner/AU2025_1343).

### Tests

Each case changed one thing from the working setup, against a Vault server, in the Autodesk Viewer v7. Cases D and
"useCredentials" ran in a new page, in which no viewer had loaded `Autodesk.PDF` before.

| Case | Change from the working setup | Result |
| --- | --- | --- |
| A | None: a `.pdf` URL, `loadModel` | Loaded |
| B | The URL has no `.pdf` (`.../content`) | Error 13, "File extension not supported" |
| C | No `.pdf` in the URL, with the option `{ fileExt: 'pdf' }` | Error 13. `fileExt` is not a `loadModel` option. |
| D | No `extensions: ['Autodesk.PDF']` in the viewer configuration | Loaded. The viewer loaded `Autodesk.PDF` itself. |
| E | The Vault response headers (`application/octet-stream`, `Content-Disposition: attachment`) | Loaded |
| F | `useCredentials: true` in the initializer options | Loaded |
| G | `Document.load` on the `.pdf` URL | Script error. No callback, and no PDF. |
| H | `Document.load` on `.../content` | Script error. No callback, and no PDF. |

Not tested: a direct call from the browser to the Vault server. That needs the token in the browser.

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
   Vault server. The endpoint copies it to the browser as `application/pdf`, so the full file is never in memory. The
   viewer does not use the content type (test E), but it is correct for other clients.
4. **The page loads the PDF with `viewer.loadModel`**, not `Document.load`. The viewer configuration has no extensions,
   and the initializer options have no token.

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
Autodesk.Viewing.Initializer({ env: 'AutodeskProduction' }, () => {
  const viewer = new Autodesk.Viewing.GuiViewer3D(element);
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
| `GET /api/vault/vaults/{vaultId}/file-versions/{fileVersionId}/content.pdf` | `Vaults[id].FileVersions[id].GetAsync`, then `Content.GetAsync` | The PDF content, streamed. `422` if it is not a PDF file. |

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
- The sample keeps the session token. When the Vault server rejects it (ex. the session ended), the sample signs in again one time. A configured `AccessToken` cannot be renewed: when it expires, set a new one and restart.
- The proxy endpoints have no authentication, and they read Vault with the configured identity. Do not expose this sample on a network.
- `AllowedHosts` in `appsettings.json` accepts only `localhost`, `127.0.0.1`, and `[::1]`. This stops a DNS rebinding attack from a web page. Change it only if you add authentication.
