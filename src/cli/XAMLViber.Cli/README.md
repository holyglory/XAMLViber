# XAMLViber.Cli (`xvib`)

Single-file CLI. Published as:

```
dotnet publish -c Release -p:PublishSingleFile=true -p:SelfContained=true -r <rid>
```

Subcommands live in `Commands/`, one class per tool, organized by the same category folders as `XAMLViber.Mcp.Tools`.

## Usage

```
xvib open ./App.sln
xvib run --project App.Maui --device pixel8
xvib screenshot > screen.png
xvib click "Button[Name='Submit']"
xvib xaml apply MainPage.xaml
xvib logs --follow
```
