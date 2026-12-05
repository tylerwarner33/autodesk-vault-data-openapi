# Development

How to add a server spec, change a local fix, and build `VaultDataApi.yml`, and what each workflow does. For the files
and the server specs in this repository, read [Server Specs](Server-Specs.md).

## Requirements

- [Node.js](https://nodejs.org/), to build `VaultDataApi.yml` with
  [openapi-format](https://github.com/thim81/openapi-format).
- Access to a Vault server of the release that you add, to get its spec.

## Add a Server Spec

1. Get the spec from `{VaultServerAddress}/AutodeskDM/Services/api/vault/v2/openapi-spec.yml`. Save the raw response to
   a file (ex. Postman "Save response to file"). Do not copy it from the response pane, because that can change the
   whitespace and line endings.
2. Save it as `Upstream/VaultDataApi.<year>.<update>.yml` without edits, and add a row to the server spec table in
   [Server Specs](Server-Specs.md#server-specs-in-this-repository).
3. Build `VaultDataApi.yml` (see [Build the Spec](#build-the-spec)).
4. Set `VaultDataApi.upstream-changelog-version.txt` to the changelog version that the new spec agrees with.
5. Open one pull request with all of these changes.

If Check Spec Overlay reports a missing target, Autodesk moved or fixed that part of the spec. Review that action in
`VaultDataApi.overlay.yml`: change its target, or remove it if Autodesk fixed the problem.

## Change a Fix

1. Change `VaultDataApi.overlay.yml`. Give each action a description that tells why the fix is necessary.
2. Write each target as a simple dotted path (`$.a.b.c`). Check Spec Overlay rejects other JSONPath forms.
3. Build `VaultDataApi.yml`, and open a pull request.

Do not edit `VaultDataApi.yml` by hand. Check Spec Overlay fails if it is not the built spec.

## Build the Spec

Build `VaultDataApi.yml` from the newest server spec:

```powershell
npx openapi-format@1.34.0 Upstream/VaultDataApi.2027.2.yml --overlayFile VaultDataApi.overlay.yml --output VaultDataApi.yml --no-sort
```

## Workflows

| Workflow | Starts on | What it does |
| --- | --- | --- |
| Check Spec Overlay | A pull request that changes `Upstream/`, the overlay, or `VaultDataApi.yml` | Fails if an overlay target is not in the newest server spec, or if `VaultDataApi.yml` is not the newest server spec with the overlay applied. The compare ignores formatting and key order. |
| Generate API Clients | A pull request to `main` that changes `VaultDataApi.yml` | Generates the API clients with [Microsoft Kiota](https://learn.microsoft.com/en-us/openapi/kiota/overview) (currently C#), uploads them as a workflow artifact, and adds a summary comment to the pull request. |
| Generate & Commit API Clients | A push to `main` that changes `VaultDataApi.yml` | Generates the API clients again and commits them to `Generated/ApiClients/`. |
| Check Upstream Spec | Each Sunday at 06:00 UTC, or a manual start | Reads the public [Vault Data API changelog](https://aps.autodesk.com/en/docs/vaultdataapi/v2/change_history/changelog/). For each version that is newer than `VaultDataApi.upstream-changelog-version.txt`, it opens an issue that names the minimum Vault release. |

### Check Upstream Spec

The changelog gives no spec file, so the issue tells you which Vault release to get the spec from. A version that is
not Released gets its status in the issue title (ex. "(Beta)"), and the workflow opens a new issue when Autodesk marks
it Released. The workflow does not open a second issue for the same title, also if you closed the first one. It fails
if the changelog format changes, so that it does not skip a new version quietly.
