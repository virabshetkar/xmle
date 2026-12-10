# xmle — AGENTS.md

## Build & Run

- **Build**: `dotnet build` (net9.0, self-contained tool)
- **Run**: `dotnet run` or, after pack, `xmle <command> <args>`
- **Pack as tool**: `dotnet pack` then `dotnet nuget push nupkg/*.nupkg ...` (CI uses self-hosted runner)

## Commands (System.CommandLine-based)

All commands are auto-discovered via `RootCommandBuilder.GetAllCommands()` from assembly-exported types inheriting `System.CommandLine.Command`.

| Command | Alias/Short | Args/options |
|---|---|---|
| `update` | | `<xml-path> <csv-path> -r --root -n --node -k --key -m --map` (options optional, default from config) |
| `view-csv` | | `<csv-path>` |
| `view-xml` | | `<xml-path> -r --root -n --node -m --map` (options required; default from config) |
| `xml-csv` | | `<xml-path> <csv-path> -r --root -n --node -m --map` (options required; default from config) |

- `--map` takes repeatable `key:value` pairs mapping a column title to an XPath, e.g. `-m id:./@name -m de-AT:./value`. Values containing `:` are rejected by the parser.
- `view-xml`, `xml-csv`, and `update` read config from `.xmle.json` (upward from CWD) for `--root`, `--node`, `--map` defaults (`update` also uses `--key`).
- `.xmle.json` format: `{ "rootPath", "rowPath", "keyTitle", "map": { "<title>": "<xpath>" } }` — see `.xmle.json` at repo root. Legacy `columnPaths`/`titles` keys are ignored by the model.

## Key project structure

- `Program.cs` — entry point: builds `ServiceCollection`, registers singletons (`IXmlService`, `IXmlToCsvService`, `ICsvService`, `IConfigService`, `IUpdateXmlFromCsvService`, `TextWriter`), then adds all commands transiently. Unhandled exceptions print to stderr and return exit code `1`.
- `Commands/RootCommandBuilder.cs` — `GetAllCommands()` finds non-abstract types assignable from `System.CommandLine.Command`.
- `Services/ConfigService.cs` — `FindConfigFilePath(".xmle.json")` walks upward from `Directory.GetCurrentDirectory()` to find config.
- Models are `record` types in `xmle.Models`: `ViewCsvAsJsonRequest`, `ViewXmlAsJsonRequest`, `XmlToCsvRequest`, `UpdateXmlFromCsvRequest`. `UpdateXmlRequest` still exists but is unused/dead code.
- `Utils/FileUtil.cs` — `GetFullPath(path)` throws if not found; `GetFullPath2(path)` gets full path without existence check.
- `Utils/XmlUtils.cs` — XML load/select helpers plus `SortChildNodes`, `AddChildNode`, `UpsertChildNode`.
- `Utils/CsvUtils.cs` — `ReadAllRecords(path)` reads a CSV into `List<Dictionary<string,string>>`.

## Testing

- Test resources in `Test/Resources/`: `test1.xml`, `test1.csv`.
- No test project found; add `dotnet test` if needed.

## Commands order (CI)

CI (`main.yml`) runs: `dotnet restore` → `dotnet build` → `dotnet nuget push` → GitHub release.

## Gotchas / Quirks

- `XmlToCsvService.CovertXmlToCsv()` (note: typo in interface — `Covert`, not `Convert`) writes via CsvHelper's `CsvWriter`, so fields are quoted/escaped and the newline is `Environment.NewLine`; an empty `map` produces no columns.
- Config service walks upward from CWD looking for `.xmle.json`; if missing, `GetConfig()` returns null and commands using defaults may behave unexpectedly.
- `ViewXmlAsJsonCommand` and `XmlToCsvCommand` have `Required = true` options that default to config values — if config is absent, empty string / empty dictionary defaults apply.
- `update` has `Required = false` options that default to `.xmle.json` config values (`rootPath`, `rowPath`, `keyTitle`, `map`); CLI options always override; if config absent and no CLI opts provided, command validates and throws descriptive errors for missing key/row node.
- `update` propagates errors (it no longer swallows them) and exits non-zero. It throws `KeyNotFoundException` if a CSV column is absent from `map`; XPath key values are escaped, and map paths may be either `./x` or `@x`.
