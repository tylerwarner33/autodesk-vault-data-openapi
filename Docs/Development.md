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
| Generate API Clients | A pull request to `main` that changes `VaultDataApi.yml` | Generates the API clients with [Microsoft Kiota](https://learn.microsoft.com/en-us/openapi/kiota/overview) (currently C#), uploads them as a workflow artifact, and adds a summary comment to the pull request (not to one from a fork, because its token is read-only). |
| Build Samples | A pull request to `main` that changes `Samples/`, `Generated/ApiClients/`, `VaultDataApi.yml`, or the generate action, or a manual start | Generates the API clients from `VaultDataApi.yml`, then builds `Samples/VaultDataApi.Samples.slnx` against them. A spec change that breaks a sample fails on its pull request. |
| Generate API Clients Pull Request | A push to `main` that changes `VaultDataApi.yml`, or a manual start | Generates the API clients again, and opens (or updates) a pull request from `bot/regenerate-api-clients` that adds them to `Generated/ApiClients/`. You merge it. A manual start on another branch does nothing. |
| Check Upstream Spec | Each Sunday at 06:00 UTC, or a manual start | Reads the public [Vault Data API changelog](https://aps.autodesk.com/en/docs/vaultdataapi/v2/change_history/changelog/). For each version that is newer than `VaultDataApi.upstream-changelog-version.txt`, it opens an issue that names the minimum Vault release. |

### Pull Requests Only

A ruleset on `main` requires a pull request with the approval of a code owner for each change, and blocks a force push
and a deletion. Nobody can push to `main` directly, also the workflows. So all validation runs on the pull request, and
the only workflow that runs after a merge adds the generated clients through another pull request:

1. A pull request changes `VaultDataApi.yml`. Check Spec Overlay, Generate API Clients, and Build Samples run on it.
2. After the merge, Generate API Clients Pull Request generates the same clients, and opens a pull request with them.
   That pull request starts no other workflows, because the workflow opened it with `GITHUB_TOKEN`. The spec pull
   request already built the same clients.
3. A code owner approves and merges that pull request. Until then, `main` has the new spec with the older clients.

No workflow merges a pull request. GitHub does not let you approve your own pull request, so the repository admin can
bypass the approval, but only on a pull request. Do not add required status checks to the ruleset, because the checks
would never run on the pull request that the workflow opens.

If the spec changes again before you merge the generated clients, the workflow updates the same pull request. If a later
run generates the clients that `main` already has, it closes an open pull request from an earlier run, so that nobody
merges older clients.

The generate step is the `.github/actions/generate-api-clients` composite action, so each workflow generates the same
clients.

### Check Upstream Spec

The changelog gives no spec file, so the issue tells you which Vault release to get the spec from. A version that is
not Released gets its status in the issue title (ex. "(Beta)"), and the workflow opens a new issue when Autodesk marks
it Released. The workflow does not open a second issue for the same title, also if you closed the first one. It fails
if the changelog format changes, so that it does not skip a new version quietly.
