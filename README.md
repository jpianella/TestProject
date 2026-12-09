# File Browser

A small web API and single page app for browsing, searching, uploading, downloading and deleting files under a configurable home directory. The API returns JSON only. All HTML is built client-side with vanilla JavaScript.

## Requirements

- .NET 8 SDK
- A modern browser

## Running

1. Choose a home directory and create it. It must exist, or the app fails at startup.
2. Set `FileBrowser:RootPath` (see Configuration).
3. From the `TestProject` folder, run:

   ```
   dotnet run
   ```

4. Open the URL printed in the console, for example `https://localhost:7146/`.

In Visual Studio, select the `TestProject` profile and press F5.

## Configuration

Settings are in the `FileBrowser` section of `appsettings.json`. Use `appsettings.Development.json` for local overrides.

| Setting | Meaning | Default |
|---|---|---|
| `FileBrowser:RootPath` | Home directory exposed by the API. Required, must exist. | none |
| `FileBrowser:MaxUploadBytes` | Maximum upload size in bytes | `104857600` (100 MiB) |
| `FileBrowser:MaxSearchResults` | Entries per page in listings | `20` |

## Deep links

The UI state is kept in the URL hash:

| URL | Shows |
|---|---|
| `/` or `/#/` | Root folder |
| `/#/docs/reports` | The `docs/reports` folder |

Pasting a link into a new tab opens the same folder.

## API

All paths are relative to the root. Errors are returned as `{ "error": "message" }`.

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/browse?path=&page=&searchPattern=` | List a folder with counts, total size and paging |
| GET | `/api/download?path=` | Stream a file |
| POST | `/api/upload?path=` | Upload one file |
| POST | `/api/create-directory?path=&folderName=` | Create a folder |
| DELETE | `/api/delete-directory?path=&folderName=` | Delete an empty folder |
| DELETE | `/api/delete-file?path=&fileName=` | Delete a file |

Status codes:

| Code | Meaning |
|---|---|
| 400 | Invalid name, path or file |
| 403 | Path outside the root, or access denied |
| 404 | File or folder not found |
| 409 | Name already exists, or the folder is not empty |
| 413 | Request body too large |

## Architecture

```
Controllers/   ApiController: thin HTTP layer, one service call per action
Services/      IFileService / FileService: file system work, no HTTP types
               IPathResolver / PathResolver: resolves client paths, rejects escapes
Middleware/    ExceptionHandlingMiddleware: maps exceptions to status codes and JSON
Models/        DTOs returned by the API
Options/       FileBrowserOptions: typed configuration
wwwroot/       index.html and ES modules in js/ (api, router, results rendering)
TestProject.Tests/   xUnit tests
```

- **Dependency injection:** The controller depends on `IFileService`. The service depends on `IPathResolver` and the options.
- **Path safety:** Every client path goes through `PathResolver`, which combines it with the root and rejects anything that resolves outside it.
- **Error handling:** Services throw exceptions. One middleware turns them into status codes and messages. Unexpected errors return a generic message and are logged.
- **Client:** `api.js` wraps `fetch`, `router.js` reads and builds hash URLs, and `results.js` builds the DOM using `textContent`, so file names can't inject HTML.

## Features

- Browse folders, with paging, sorted folders first and then by name
- Wildcard search on names (`*` and `?`) in the current folder
- Summary of folder count, file count and total file size
- Upload and download files
- Create folders, delete files and empty folders (with confirmation)
- Breadcrumb navigation and deep-linkable URLs

## Design decisions and trade-offs

- **Hash routing** (`#/docs`): deep links work without a server fallback route. The History API gives cleaner URLs but needs extra server configuration.
- **Paging sorts in memory:** each page request reads and sorts the whole folder. This is simple and fine for thousands of entries, but a very large folder is re-read for every page. A short-lived cache would fix that.
- **Counts are non-recursive:** the summary covers the current folder only, which keeps it cheap.
- **Empty folders only:** deleting a folder with contents is refused, to avoid accidental data loss.
- **Uploads:** file names are sanitized, existing names get a numeric suffix (`name (1).ext`), partial files are removed if an upload fails, and the size limit is enforced in the service and by Kestrel.
- **Downloads** stream from disk.
- **Confirmation dialogs** use `confirm()` for simplicity.

## Tests

```
dotnet test
```

The path resolver tests cover traversal (`..`), sibling folders with a matching prefix, absolute paths, and separator variations.

## Known limitations

- No authentication or authorization.
- Symbolic links and junctions are not resolved when checking the root.
- Move and copy are not implemented.
- Search is not recursive.