<#
.SYNOPSIS
    Queries the provider-native model catalog when available and OpenRouter as the enrichment/fallback metadata source,
    then updates the corresponding *ProviderModels.cs file.

.DESCRIPTION
    Calls OpenRouter's /api/v1/models endpoint for enrichment/fallback metadata
    (modalities, supported parameters, context length, pricing, creation time,
    and expiration_date). When -ProviderApiKey is supplied, the provider-native
    /models endpoint is the authoritative live-model catalog and provider-exposed
    metadata has priority; OpenRouter fills facts the provider does not expose.

    Existing and newly discovered models are merged under that priority order.
    Models absent from the authoritative live catalog are marked Deprecated = true.
    Gemini additionally overlays Google's official deprecation schedule so
    rerouted, shut-down, or soon-retiring models are marked deprecated and
    official release dates are corrected. Streaming support is emitted only
    when machine-readable provider evidence exists; it is not guessed.

.PARAMETER Provider
    Provider name matching the folder under src/SmartHopper.Providers.<Provider>,
    e.g. OpenAI, MistralAI, Anthropic, OpenRouter, DeepSeek, Gemini.

.PARAMETER OpenRouterApiKey
    OpenRouter API key. The same key is used for every provider because
    OpenRouter is the enrichment/fallback metadata source.

.PARAMETER ProviderApiKey
    Optional. The provider's own API key. When supplied, the provider's
    official /models endpoint is queried as the authoritative live-model source. Provider-supplied
    capabilities, context limits, creation dates, aliases, and streaming evidence have priority;
    OpenRouter enriches missing facts such as pricing. Models absent from the authoritative
    live catalog are marked deprecated.

    When the provider API response includes alias information, aliases are
    merged into the Aliases list of the corresponding model entry (additive:
    existing hand-curated aliases are preserved and new ones are appended).

    Alias support by provider API:
      MistralAI  - "aliases" array returned on each model object.
      Anthropic  - no alias mapping in list response (alias IDs appear as
                   separate model entries; no reverse link is exposed).
      OpenAI     - no alias field in the model object.
      DeepSeek   - no alias field in the model object.

.PARAMETER PromptKeys
    Switch. When present, the script interactively prompts for the
    OpenRouter API key and (optionally) the provider API key via
    Read-Host. This is useful when running the script locally and you
    prefer not to pass keys on the command line.

.PARAMETER TargetFile
    Optional. Absolute or repo-relative path to the *ProviderModels.cs file.
    Defaults to src/SmartHopper.Providers.<Provider>/<Provider>ProviderModels.cs.

.PARAMETER UpdateFile
    When present, the source file is rewritten with new models inserted,
    existing models updated, and disappeared models marked as deprecated.

.OUTPUTS
    A JSON string written to stdout with the following shape:
    {
      "provider": "OpenAI",
      "apiUrl": "https://openrouter.ai/api/v1/models",
      "apiModels": [ "gpt-4o", "gpt-4o-mini" ],
      "openrouterModels": [ "gpt-4o", "gpt-4o-mini" ],
      "providerApiModels": [ "gpt-4o", "gpt-4o-mini" ],
      "sourceModels": [ "gpt-4", "gpt-4o" ],
      "newModels": [ "gpt-4o-mini" ],
      "deprecatedModels": [ "gpt-4" ],
      "unchangedModels": [ "gpt-4o" ],
      "fileUpdated": true
    }

.EXAMPLE
    .\tools\Update-ProviderModels.ps1 -Provider OpenAI -OpenRouterApiKey $env.OPENROUTER_API_KEY

    .\tools\Update-ProviderModels.ps1 -Provider Anthropic -OpenRouterApiKey $env.OPENROUTER_API_KEY -UpdateFile
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $false)][string] $Provider,
    [Parameter(Mandatory = $false)][string] $OpenRouterApiKey = "",
    [Parameter(Mandatory = $false)][string] $ProviderApiKey = "",
    [Parameter(Mandatory = $false)][string] $TargetFile = "",
    [Parameter(Mandatory = $false)][string] $BaseFile = "",
    [Parameter(Mandatory = $false)][switch] $UpdateFile,
    [Parameter(Mandatory = $false)][switch] $FailOnValidationErrors,
    [Parameter(Mandatory = $false)][switch] $ValidateOnly,
    [Parameter(Mandatory = $false)][switch] $Help,
    [Parameter(Mandatory = $false)][switch] $PromptKeys
)

$utf8NoBom = [System.Text.UTF8Encoding]::new($false)

# ---------------------------------------------------------------------------
# Help
# ---------------------------------------------------------------------------
if ($Help) {
    $helpText = @"
Update-ProviderModels.ps1
=========================
Queries OpenRouter (and optionally the provider's own API) for model metadata,
then updates or validates the corresponding *ProviderModels.cs file.

SYNTAX
------
    .\Update-ProviderModels.ps1 -Provider <String> [-OpenRouterApiKey <String>]
        [-ProviderApiKey <String>] [-TargetFile <String>] [-UpdateFile]
        [-FailOnValidationErrors] [-ValidateOnly] [-PromptKeys]

    .\Update-ProviderModels.ps1 -Help

PARAMETERS
----------
    -Provider <String>
        Required (unless -Help is used).
        Provider name matching the folder under src/SmartHopper.Providers.<Provider>.
        Supported values: OpenAI, MistralAI, Anthropic, OpenRouter, DeepSeek, Gemini.

    -OpenRouterApiKey <String>
        Optional. OpenRouter API key.
        OpenRouter is queried as the enrichment/fallback metadata source for all providers.
        If omitted, the script falls back to checking the environment variable
        OPENROUTER_API_KEY.

    -ProviderApiKey <String>
        Optional. The provider's own API key.
        When supplied, the provider's official /models endpoint is the
        authoritative live-model catalog. Provider-exposed capabilities,
        context limits, creation dates, aliases, and streaming evidence have
        priority; OpenRouter enriches missing facts such as pricing.

    -TargetFile <String>
        Optional. Absolute or repo-relative path to the *ProviderModels.cs file.
        Defaults to:
          src/SmartHopper.Providers.<Provider>/<Provider>ProviderModels.cs

    -BaseFile <String>
        Optional. Path to the previous version of the *ProviderModels.cs file
        (e.g. the file as it exists on the PR base branch). Used with
        -ValidateOnly: models whose canonical id or aliases are unknown to the
        base file are treated as newly generated, so their missing static
        metadata (ContextLimit, Created, token Pricing) is reported as a
        validation error instead of a legacy warning. A missing or unparseable
        base file means every model is treated as new.

    -UpdateFile
        Switch. When present, the source file is rewritten with:
          - New models inserted
          - Existing models updated (Capabilities, ContextLimit, Deprecated)
          - Missing models marked as Deprecated = true
        Without this switch, the script runs in report-only mode.

    -FailOnValidationErrors
        Switch. Causes the script to exit with a non-zero code when validation
        errors are found (e.g. incomplete newly seeded metadata or pending capabilities).

    -ValidateOnly
        Switch. Skips fetching live data and only performs static validation
        of the existing *ProviderModels.cs file.

    -PromptKeys
        Switch. Interactively prompts for the OpenRouter API key and
        (optionally) the provider API key via secure Read-Host input.
        Useful when running the script locally to avoid exposing keys
        in shell history.

    -Help
        Switch. Displays this help message and exits.

BEHAVIOUR
---------
  OpenRouter source of truth
    Every provider except OpenRouter itself is filtered by a provider-specific
    prefix (e.g. "openai/" for OpenAI). OpenRouter models are kept verbatim.

  Deprecation rules
    A model is marked Deprecated = true when:
      - It is absent from OpenRouter (and from the provider API if queried).
      - Its expiration_date on OpenRouter is closer than one year from now.
      - For Gemini, Google's official deprecation schedule shows a shutdown
        date closer than one year from now, or an N/A shutdown date because
        the endpoint already reroutes to a replacement model.

  Validation rules
    - A model that is Deprecated must NOT be marked Default = true.
    - A Default model must have a Rank value.
    - Aliases must resolve to a known model entry.
    - Every model id must be unique.
    - Only one Default model per provider.

EXAMPLES
--------
  # Report-only run for OpenAI (no file changes)
  .\Update-ProviderModels.ps1 -Provider OpenAI -OpenRouterApiKey `$env:OPENROUTER_API_KEY

  # Update the Anthropic model file
  .\Update-ProviderModels.ps1 -Provider Anthropic -OpenRouterApiKey `$env:OPENROUTER_API_KEY -UpdateFile

  # Enrich with MistralAI's own API to catch unreleased aliases
  .\Update-ProviderModels.ps1 -Provider MistralAI -OpenRouterApiKey `$env:OPENROUTER_API_KEY `
      -ProviderApiKey `$env:MISTRAL_API_KEY -UpdateFile

  # Validate existing file without network calls
  .\Update-ProviderModels.ps1 -Provider OpenAI -ValidateOnly -FailOnValidationErrors

  # Run interactively (prompts for keys so they don't appear in shell history)
  .\Update-ProviderModels.ps1 -Provider OpenAI -PromptKeys -UpdateFile

OUTPUT
------
    A JSON summary is written to stdout with the following shape:
    {
      "provider": "OpenAI",
      "apiUrl": "https://openrouter.ai/api/v1/models",
      "apiModels": [ "gpt-4o", "gpt-4o-mini" ],
      "openrouterModels": [ "gpt-4o", "gpt-4o-mini" ],
      "providerApiModels": [ "gpt-4o", "gpt-4o-mini" ],
      "sourceModels": [ "gpt-4", "gpt-4o" ],
      "newModels": [ "gpt-4o-mini" ],
      "deprecatedModels": [ "gpt-4" ],
      "unchangedModels": [ "gpt-4o" ],
      "fileUpdated": true
    }
"@
    Write-Host $helpText
    exit 0
}

if ([string]::IsNullOrWhiteSpace($Provider)) {
    $Provider = Read-Host -Prompt "Enter provider name (e.g. OpenAI, Anthropic, MistralAI, OpenRouter, DeepSeek, Gemini)"
    if ([string]::IsNullOrWhiteSpace($Provider)) {
        Write-Error "Parameter -Provider is required. Run with -Help for usage information."
        exit 1
    }
}

$ErrorActionPreference = 'Stop'

# Entries-first (smarthopper-models/2) pricing parse/merge/format helpers.
Import-Module (Join-Path $PSScriptRoot 'ProviderModelPricing.psm1') -Force -DisableNameChecking
Import-Module (Join-Path $PSScriptRoot 'ProviderOfficialPricing.psm1') -Force -DisableNameChecking
Import-Module (Join-Path $PSScriptRoot 'ProviderOfficialCapabilities.psm1') -Force -DisableNameChecking
Import-Module (Join-Path $PSScriptRoot 'ProviderModelRisk.psm1') -Force -DisableNameChecking

# ---------------------------------------------------------------------------
# Interactive key prompting
# ---------------------------------------------------------------------------
if ($PromptKeys) {
    $secureOpenRouter = Read-Host -Prompt "Enter OpenRouter API Key" -AsSecureString
    $OpenRouterApiKey = [System.Net.NetworkCredential]::new('', $secureOpenRouter).Password

    $secureProvider = Read-Host -Prompt "Enter Provider API Key (optional, press Enter to skip)" -AsSecureString
    $providerPlain = [System.Net.NetworkCredential]::new('', $secureProvider).Password
    if (-not [string]::IsNullOrWhiteSpace($providerPlain)) {
        $ProviderApiKey = $providerPlain
    }
}

# ---------------------------------------------------------------------------
# Constants
# ---------------------------------------------------------------------------
$OpenRouterUrl    = 'https://openrouter.ai/api/v1/models'
$OneYearFromNow   = (Get-Date).AddYears(1)

# OpenRouter prefix used to filter and strip provider-specific models.
# Note: 'OpenRouter' is special-cased below: every OpenRouter model is kept
# verbatim (no prefix stripping) because that *is* the OpenRouter catalogue.
$ProviderPrefixes = @{
    'OpenAI'     = 'openai/'
    'Anthropic'  = 'anthropic/'
    'MistralAI'  = 'mistralai/'
    'DeepSeek'   = 'deepseek/'
    'Gemini'     = 'google/'
    'OpenRouter' = ''
}

# Per-provider regex matching the "version suffix" appended to a base model id.
# Used to group several provider-API ids that refer to the same logical model:
#   - dated suffix (immutable release):    -YYYYMMDD or -YYYY-MM-DD
#   - rolling alias:                       -latest
# The dated id is treated as canonical; bare and -latest ids become aliases.
# Set to $null for providers whose ids do not encode aliases this way.
$ProviderAliasSuffix = @{
    'OpenAI'     = '-(?:\d{4}-\d{2}-\d{2}|latest)$'
    'Anthropic'  = '-(?:\d{8}|latest)$'
    'MistralAI'  = $null   # uses .name field grouping (handled separately)
    'DeepSeek'   = $null
    'Gemini'     = $null
    'OpenRouter' = $null
}

$CompositeDefaultCapabilities = [ordered]@{
    Text2Text          = @('TextInput', 'TextOutput')
    ToolChat          = @('TextInput', 'TextOutput', 'FunctionCalling')
    ReasoningChat     = @('TextInput', 'TextOutput', 'Reasoning')
    ToolReasoningChat = @('TextInput', 'TextOutput', 'Reasoning', 'FunctionCalling')
    Text2Json         = @('TextInput', 'JsonOutput')
    Text2Image        = @('TextInput', 'ImageOutput')
    Text2Speech       = @('TextInput', 'SpeechOutput')
    Speech2Text       = @('SpeechInput', 'TextOutput')
    Audio2Text        = @('AudioInput', 'TextOutput')
    Text2Audio        = @('TextInput', 'AudioOutput')
    Image2Text        = @('ImageInput', 'TextOutput')
    Image2Image       = @('ImageInput', 'ImageOutput')
}

# Provider-native /models endpoints. Used only when -ProviderApiKey is supplied.
# Each entry returns the URL and a script block that builds auth headers.
# Note: OpenRouter is excluded because it uses the same endpoint as the OpenRouter source of truth.
# For OpenRouter, deprecation is handled by comparing existing models against the current OpenRouter catalogue.
$ProviderApis = @{
    'OpenAI'     = @{ Url = 'https://api.openai.com/v1/models';     Headers = { param($k) @{ Authorization = "Bearer $k" } } }
    'MistralAI'  = @{ Url = 'https://api.mistral.ai/v1/models';     Headers = { param($k) @{ Authorization = "Bearer $k" } } }
    'DeepSeek'   = @{ Url = 'https://api.deepseek.com/v1/models';   Headers = { param($k) @{ Authorization = "Bearer $k" } } }
    'Anthropic'  = @{ Url = 'https://api.anthropic.com/v1/models';  Headers = { param($k) @{ 'x-api-key' = $k; 'anthropic-version' = '2023-06-01' } } }
    'Gemini'     = @{ Url = 'https://generativelanguage.googleapis.com/v1beta/models'; Headers = { param($k) @{ 'x-goog-api-key' = $k } } }
}

# ---------------------------------------------------------------------------
# Gemini official lifecycle helpers
#
# Google's model catalog API exposes live availability, but not the deprecation
# schedule. The deprecations page is published as agent-readable markdown; use
# it as the authoritative lifecycle overlay for deprecation/rerouting state.
# ---------------------------------------------------------------------------
$GeminiLifecycleUrl = 'https://ai.google.dev/gemini-api/docs/deprecations.md'

function ConvertFrom-GeminiLifecycleDate {
    param([string] $Text)

    if ([string]::IsNullOrWhiteSpace($Text)) { return $null }
    if ($Text -match '^(?i)(N/A|No shutdown date announced)\s*$') { return $null }

    $culture = [System.Globalization.CultureInfo]::GetCultureInfo('en-US')
    $styles = [System.Globalization.DateTimeStyles]::None
    $result = [DateTime]::MinValue
    if ([DateTime]::TryParseExact($Text.Trim(), 'MMMM d, yyyy', $culture, $styles, [ref]$result)) {
        return $result
    }

    return $null
}

function ConvertFrom-GeminiLifecycleMarkdown {
    param([string] $Markdown)

    $rows = @{}
    if ([string]::IsNullOrWhiteSpace($Markdown)) { return $rows }

    $inTable = $false
    $lines = $Markdown -split "\r?\n"
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match '\{%\s*table') { $inTable = $true; continue }
        if ($lines[$i] -match '\{%\s*/table') { $inTable = $false; continue }
        if (-not $inTable) { continue }

        $modelMatch = [regex]::Match($lines[$i], '^\s*\* `([^`]+)`\s*$')
        if (-not $modelMatch.Success -or $i + 3 -ge $lines.Count) { continue }

        $values = @()
        $valid = $true
        for ($j = 1; $j -le 3; $j++) {
            $valueMatch = [regex]::Match($lines[$i + $j], '^\s*\*\s*(.*?)\s*$')
            if (-not $valueMatch.Success) { $valid = $false; break }
            $values += $valueMatch.Groups[1].Value
        }
        if (-not $valid) { continue }

        $model = $modelMatch.Groups[1].Value
        $rows[$model] = [pscustomobject]@{
            Model          = $model
            ReleaseDate    = ConvertFrom-GeminiLifecycleDate $values[0]
            ShutdownDate   = ConvertFrom-GeminiLifecycleDate $values[1]
            ShutdownText   = $values[1]
            Replacement    = $values[2]
        }
    }

    return $rows
}

function Test-GeminiLifecycleDeprecated {
    param($LifecycleRow)

    if ($null -eq $LifecycleRow) { return $false }

    # "N/A" in Google's schedule means the old endpoint is already rerouting to
    # its replacement even though it is not being shut down. Keeping it selectable
    # as a current model would misreport the model actually serving the request.
    if ([string]::Equals([string]$LifecycleRow.ShutdownText, 'N/A', 'OrdinalIgnoreCase')) { return $true }

    return ($null -ne $LifecycleRow.ShutdownDate -and $LifecycleRow.ShutdownDate -le $OneYearFromNow)
}

function Resolve-GeminiLifecycleRow {
    param($Model, $LifecycleRows)

    if ($null -eq $LifecycleRows -or $LifecycleRows.Count -eq 0) { return $null }

    $candidates = [System.Collections.Generic.List[string]]::new()
    [void]$candidates.Add([string]$Model.Model)
    foreach ($alias in @($Model.Aliases)) {
        if (-not [string]::IsNullOrWhiteSpace($alias)) {
            $aliasBase = ([string]$alias) -replace ':batch$', ''
            [void]$candidates.Add($aliasBase)
        }
    }

    foreach ($candidate in $candidates) {
        if ($LifecycleRows.ContainsKey($candidate)) { return $LifecycleRows[$candidate] }
    }

    # OpenRouter uses rolling ids such as gemini-2.5-pro-preview while Google's
    # lifecycle table lists the immutable dated release (gemini-2.5-pro-preview-06-05).
    # Match those only when the seeded release date exactly matches the official
    # release date, preventing a rolling id from inheriting the wrong generation.
    if ($Model.Created -is [DateTime] -and $Model.Created -ne [DateTime]::MinValue) {
        $prefix = [string]$Model.Model + '-'
        $matches = @($LifecycleRows.Values | Where-Object {
            ([string]$_.Model).StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase) -and
            $null -ne $_.ReleaseDate -and
            $_.ReleaseDate.Date -eq $Model.Created.Date
        })
        if ($matches.Count -eq 1) { return $matches[0] }
    }

    return $null
}

# ---------------------------------------------------------------------------
# OpenAI official lifecycle helpers
#
# OpenAI's model catalog exposes live availability, but not the deprecation
# schedule. The deprecations page is published as agent-readable markdown; use
# it as the authoritative lifecycle overlay for deprecated and shutdown models.
# ---------------------------------------------------------------------------
$OpenAILifecycleUrl = 'https://platform.openai.com/docs/deprecations.md'

function ConvertFrom-OpenAILifecycleDate {
    param([string] $Text)

    if ([string]::IsNullOrWhiteSpace($Text)) { return $null }

    $clean = $Text.Trim() -replace '\*', ''
    $culture = [System.Globalization.CultureInfo]::GetCultureInfo('en-US')
    $styles = [System.Globalization.DateTimeStyles]::None
    $result = [DateTime]::MinValue
    if ([DateTime]::TryParseExact($clean, 'MMM d, yyyy', $culture, $styles, [ref]$result)) {
        return $result
    }

    return $null
}

function ConvertFrom-OpenAILifecycleMarkdown {
    param([string] $Markdown)

    $rows = @{}
    if ([string]::IsNullOrWhiteSpace($Markdown)) { return $rows }

    $section = ''
    $lines = $Markdown -split "\r?\n"
    foreach ($line in $lines) {
        if ($line -match '^##\s+Upcoming deprecations') { $section = 'upcoming'; continue }
        if ($line -match '^##\s+Feature and endpoint deprecations') { $section = 'feature'; continue }
        if ($line -match '^##\s+Past deprecations') { $section = 'past'; continue }
        if ($section -ne 'upcoming' -and $section -ne 'past') { continue }
        if ($line -notmatch '^\s*\|\s*\*\*') { continue }

        $cells = @($line.Trim().Trim('|').Split('|') | ForEach-Object { $_.Trim() })
        if ($cells.Count -lt 2) { continue }

        $shutdownText = $cells[0] -replace '\*', ''
        $affected = $cells[1]
        $status = if ($section -eq 'upcoming' -and $cells.Count -ge 3) { $cells[2] } else { 'Shutdown' }
        $affectedWithoutAnchors = [regex]::Replace($affected, '<a\b[^>]*>\s*</a>', '')
        if (-not $affectedWithoutAnchors.TrimStart().StartsWith('`')) { continue }

        $idMatches = [regex]::Matches($affected, '`([^`]+)`')
        foreach ($idMatch in $idMatches) {
            $model = $idMatch.Groups[1].Value.Trim()
            if ([string]::IsNullOrWhiteSpace($model)) { continue }
            if ($model.StartsWith('/') -or $model -match '\s') { continue }

            $rows[$model.ToLowerInvariant()] = [pscustomobject]@{
                Model        = $model
                ShutdownDate = ConvertFrom-OpenAILifecycleDate $shutdownText
                ShutdownText = $shutdownText
                Status       = $status
                Section      = $section
            }
        }
    }

    return $rows
}

function Test-OpenAILifecycleDeprecated {
    param($LifecycleRow)

    if ($null -eq $LifecycleRow) { return $false }
    if ($LifecycleRow.Section -eq 'past') { return $true }
    return ([string]$LifecycleRow.Status -match '(?i)\b(deprecated|shutdown)\b')
}

function Resolve-OpenAILifecycleRow {
    param($Model, $LifecycleRows)

    if ($null -eq $LifecycleRows -or $LifecycleRows.Count -eq 0) { return $null }

    $candidates = [System.Collections.Generic.List[string]]::new()
    [void]$candidates.Add(([string]$Model.Model).ToLowerInvariant())
    foreach ($alias in @($Model.Aliases)) {
        if (-not [string]::IsNullOrWhiteSpace($alias)) {
            $aliasBase = ([string]$alias) -replace ':batch$', ''
            [void]$candidates.Add($aliasBase.ToLowerInvariant())
        }
    }

    foreach ($candidate in $candidates) {
        if ($LifecycleRows.ContainsKey($candidate)) { return $LifecycleRows[$candidate] }
    }

    return $null
}

# ---------------------------------------------------------------------------
# Helper: Resolve target file
# ---------------------------------------------------------------------------
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot '..')
if ([string]::IsNullOrWhiteSpace($TargetFile)) {
    $TargetFile = Join-Path $repoRoot "src/SmartHopper.Providers.$Provider/${Provider}ProviderModels.cs"
}
$TargetFile = Resolve-Path $TargetFile -ErrorAction Stop

# ---------------------------------------------------------------------------
# Helper: Parse a single AIModelCapabilities C# block into a PSObject
# ---------------------------------------------------------------------------
function ConvertFrom-ModelBlock($blockText) {
    $result = [ordered]@{
        RawBlock            = $blockText
        Provider            = $null
        Model               = $null
        Capabilities        = $null
        Default             = $null
        Verified            = $null
        Deprecated          = $null
        SupportsStreaming   = $null
        SupportsPromptCaching = $null
        SupportsBatch       = $null
        BatchPricing        = $null
        Rank                = $null
        ContextLimit        = $null
        Created             = $null
        Pricing             = $null
        Aliases             = $null
        DiscouragedForTools = $null
        CacheKeyStrategy    = $null
    }

    $rxProps = @{
        Provider            = 'Provider\s*=\s*"([^"]*)"'
        Model               = 'Model\s*=\s*"([^"]*)"'
        Capabilities        = 'Capabilities\s*=\s*([^,\n]+)'
        Default             = 'Default\s*=\s*([^,\n]+)'
        Verified            = 'Verified\s*=\s*(true|false)'
        Deprecated          = 'Deprecated\s*=\s*(true|false)'
        SupportsStreaming   = 'SupportsStreaming\s*=\s*(true|false)'
        SupportsPromptCaching = 'SupportsPromptCaching\s*=\s*(true|false)'
        SupportsBatch       = 'SupportsBatch\s*=\s*(true|false)'
        Rank                = 'Rank\s*=\s*(\d+)'
        ContextLimit        = 'ContextLimit\s*=\s*(\d+)'
        CacheKeyStrategy    = 'CacheKeyStrategy\s*=\s*"([^"]*)"'
    }

    foreach ($prop in $rxProps.GetEnumerator()) {
        $m = [regex]::Match($blockText, $prop.Value)
        if ($m.Success) {
            $result[$prop.Key] = $m.Groups[1].Value.Trim()
        }
    }

    # Created = new DateTime(YYYY, M, D[, H, M, S])
    $createdRx = [regex]::Match($blockText, 'Created\s*=\s*new\s+DateTime\s*\(\s*([^)]+?)\s*\)')
    if ($createdRx.Success) {
        $parts = $createdRx.Groups[1].Value -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ }
        if ($parts.Count -ge 3) {
            try {
                $y = [int]$parts[0]; $mo = [int]$parts[1]; $d = [int]$parts[2]
                $result.Created = [DateTime]::new($y, $mo, $d)
            } catch { }
        }
    }

    # Pricing / BatchPricing = new AIModelPricing { Entries = { ... } }
    # Entries-first (smarthopper-models/2) only — flat-field or malformed
    # pricing fails loudly via the shared module.
    try {
        $result.Pricing      = Read-ModelPricingBlock -BlockText $blockText -PropertyName 'Pricing'
        $result.BatchPricing = Read-ModelPricingBlock -BlockText $blockText -PropertyName 'BatchPricing'
    }
    catch {
        $modelLabel = if ($result.Model) { $result.Model } else { '<unknown>' }
        throw "Model '$modelLabel': $($_.Exception.Message)"
    }

    # Aliases
    $aliasesRx = [regex]::Match($blockText, 'Aliases\s*=\s*new\s+List<string>\s*\{\s*([^}]*)\s*\}')
    if ($aliasesRx.Success) {
        $result.Aliases = $aliasesRx.Groups[1].Value -split ',' | ForEach-Object { $_.Trim().Trim('"') } | Where-Object { $_ }
    }

    # DiscouragedForTools
    $discRx = [regex]::Match($blockText, 'DiscouragedForTools\s*=\s*new\s+List<string>\s*\{\s*([^}]*)\s*\}')
    if ($discRx.Success) {
        $result.DiscouragedForTools = $discRx.Groups[1].Value -split ',' | ForEach-Object { $_.Trim().Trim('"') } | Where-Object { $_ }
    }

    return [pscustomobject]$result
}

# ---------------------------------------------------------------------------
# Helper: Generate a C# AIModelCapabilities block from a merged model object
# ---------------------------------------------------------------------------
function Format-ModelBlock($model, $providerVar) {
    $lines = [System.Collections.Generic.List[string]]::new()
    $lines.Add('                new AIModelCapabilities')
    $lines.Add('                {')
    $lines.Add("                    Provider = $providerVar,")
    $lines.Add("                    Model = `"$($model.Model)`",")

    if (-not [string]::IsNullOrWhiteSpace($model.Capabilities)) {
        $suffix = if ($model.Capabilities -eq 'AICapability.None') { ' // TODO: retrieve capabilities' } else { '' }
        $lines.Add("                    Capabilities = $($model.Capabilities),$suffix")
    }

    if (-not [string]::IsNullOrWhiteSpace($model.Default) -and $model.Default -ne 'AICapability.None') {
        $lines.Add("                    Default = $($model.Default),")
    }

    if ($model.SupportsStreaming -eq 'true')  { $lines.Add('                    SupportsStreaming = true,') }
    if ($model.SupportsStreaming -eq 'false') { $lines.Add('                    SupportsStreaming = false,') }

    if ($model.SupportsPromptCaching -eq 'true')  { $lines.Add('                    SupportsPromptCaching = true,') }
    if ($model.SupportsPromptCaching -eq 'false') { $lines.Add('                    SupportsPromptCaching = false,') }

    if ($model.SupportsBatch -eq 'true')  { $lines.Add('                    SupportsBatch = true,') }
    if ($model.SupportsBatch -eq 'false') { $lines.Add('                    SupportsBatch = false,') }

    if ($model.Verified -eq 'true')  { $lines.Add('                    Verified = true,') }
    if ($model.Verified -eq 'false') { $lines.Add('                    Verified = false,') }

    if ($model.Deprecated -eq 'true') {
        $lines.Add('                    Deprecated = true,')
    }

    if (-not [string]::IsNullOrWhiteSpace($model.Rank)) {
        $lines.Add("                    Rank = $($model.Rank),")
    }

    if (-not [string]::IsNullOrWhiteSpace($model.ContextLimit)) {
        $lines.Add("                    ContextLimit = $($model.ContextLimit),")
    }

    if ($model.Created) {
        $dt = $null
        if ($model.Created -is [DateTime]) { $dt = $model.Created }
        else { try { $dt = [DateTime]::Parse([string]$model.Created) } catch { } }
        if ($dt -and $dt -ne [DateTime]::MinValue) {
            $lines.Add("                    Created = new DateTime($($dt.Year), $($dt.Month), $($dt.Day)),")
        }
    }

    if ($model.Pricing) {
        $lines.Add((Format-ModelPricingBlock -Pricing $model.Pricing -PropertyName 'Pricing'))
    }

    if ($model.BatchPricing) {
        $lines.Add((Format-ModelPricingBlock -Pricing $model.BatchPricing -PropertyName 'BatchPricing'))
    }

    if ($model.Aliases -and $model.Aliases.Count -gt 0) {
        $aliasParts = $model.Aliases | ForEach-Object { "`"$_`"" }
        $lines.Add("                    Aliases = new List<string> { $($aliasParts -join ', ') },")
    }

    if ($model.DiscouragedForTools -and $model.DiscouragedForTools.Count -gt 0) {
        $toolParts = $model.DiscouragedForTools | ForEach-Object { "`"$_`"" }
        $lines.Add("                    DiscouragedForTools = new List<string> { $($toolParts -join ', ') },")
    }

    if (-not [string]::IsNullOrWhiteSpace($model.CacheKeyStrategy)) {
        $lines.Add("                    CacheKeyStrategy = `"$($model.CacheKeyStrategy)`",")
    }

    $lines.Add('                },')
    return ($lines -join "`r`n")
}

# ---------------------------------------------------------------------------
# Helper: Map OpenRouter modalities + supported_parameters to AICapability flags
# ---------------------------------------------------------------------------
$inferredSpeechCapabilityModels = [System.Collections.Generic.List[string]]::new()

function ConvertTo-CapabilityFlags($openRouterModel) {
    $caps = [System.Collections.Generic.List[string]]::new()

    $arch = $openRouterModel.architecture
    $inputModalities  = if ($arch) { $arch.input_modalities } else { $null }
    $outputModalities = if ($arch) { $arch.output_modalities } else { $null }
    $supportedParams  = $openRouterModel.supported_parameters
    $modelId = [string]$openRouterModel.id
    $isDedicatedSpeechInput = $Provider -eq 'OpenAI' -and $modelId -match '(?i)(whisper|transcrib|speech-to-text|(^|[/_.-])stt([/_.-]|$))'
    $isDedicatedSpeechOutput = $Provider -in @('OpenAI', 'MistralAI', 'Gemini') -and $modelId -match '(?i)(text-to-speech|(^|[/_.-])tts([/_.-]|$))'
    $supportsSpeechInputViaChat = $Provider -eq 'Gemini'
    $supportsMistralSpeechInput = $Provider -eq 'MistralAI' -and $modelId -match '(?i)voxtral' -and -not $isDedicatedSpeechOutput

    if ($inputModalities -contains 'text')   { $caps.Add('AICapability.TextInput') }
    if ($inputModalities -contains 'image')  { $caps.Add('AICapability.ImageInput') }
    if ($inputModalities -contains 'audio') {
        if ($isDedicatedSpeechInput) {
            $caps.Add('AICapability.SpeechInput')
            $inferredSpeechCapabilityModels.Add("$modelId : SpeechInput")
        }
        else {
            $caps.Add('AICapability.AudioInput')
            if ($supportsSpeechInputViaChat -or $supportsMistralSpeechInput) {
                $caps.Add('AICapability.SpeechInput')
                $inferredSpeechCapabilityModels.Add("$modelId : SpeechInput")
            }
        }
    }
    if ($inputModalities -contains 'video')  { $caps.Add('AICapability.VideoInput') }

    if ($outputModalities -contains 'text')  { $caps.Add('AICapability.TextOutput') }
    if ($outputModalities -contains 'image') { $caps.Add('AICapability.ImageOutput') }
    if ($outputModalities -contains 'audio') {
        if ($isDedicatedSpeechOutput) {
            $caps.Add('AICapability.SpeechOutput')
            $inferredSpeechCapabilityModels.Add("$modelId : SpeechOutput")
        }
        else {
            $caps.Add('AICapability.AudioOutput')
        }
    }
    if ($outputModalities -contains 'video') { $caps.Add('AICapability.VideoOutput') }

    if ($supportedParams -contains 'tools' -or
        $supportedParams -contains 'tool_choice' -or
        $supportedParams -contains 'parallel_tool_calls') {
        $caps.Add('AICapability.FunctionCalling')
    }

    if ($supportedParams -contains 'response_format' -or
        $supportedParams -contains 'structured_outputs') {
        $caps.Add('AICapability.JsonOutput')
    }

    if ($supportedParams -contains 'reasoning' -or
        $supportedParams -contains 'reasoning_effort' -or
        $supportedParams -contains 'include_reasoning') {
        $caps.Add('AICapability.Reasoning')
    }

    # Embed output is indicated by embedding-specific endpoints or model naming patterns
    # OpenRouter: embedding models expose 'embeddings' in output_modalities per the API spec
    if ($outputModalities -contains 'embeddings' -or
        $supportedParams -contains 'embeddings' -or
        $openRouterModel.id -match 'embed' -or
        $openRouterModel.description -match 'embed') {
        $caps.Add('AICapability.EmbedOutput')
    }

    if ($caps.Count -eq 0) {
        return 'AICapability.None'
    }
    return ($caps -join ' | ')
}

function Test-CapabilityExpressionContains($expression, $capabilityName) {
    return -not [string]::IsNullOrWhiteSpace($expression) -and $expression -match "(^|[^A-Za-z0-9_])AICapability\.$([regex]::Escape($capabilityName))([^A-Za-z0-9_]|$)"
}

function Test-CapabilityExpressionHasAll($expression, $capabilityNames) {
    foreach ($capabilityName in $capabilityNames) {
        if (-not (Test-CapabilityExpressionContains $expression $capabilityName)) {
            return $false
        }
    }
    return $true
}

function Merge-CuratedSpeechCapabilities($refreshedExpression, $existingExpression) {
    $parts = [System.Collections.Generic.List[string]]::new()
    if (-not [string]::IsNullOrWhiteSpace($refreshedExpression)) {
        foreach ($part in $refreshedExpression -split '\s*\|\s*') {
            if (-not [string]::IsNullOrWhiteSpace($part) -and -not $parts.Contains($part)) {
                $parts.Add($part)
            }
        }
    }

    foreach ($speechCapability in @('SpeechInput', 'SpeechOutput')) {
        $qualifiedName = "AICapability.$speechCapability"
        if ((Test-CapabilityExpressionContains $existingExpression $speechCapability) -and -not $parts.Contains($qualifiedName)) {
            $parts.Add($qualifiedName)
        }
    }

    if ($parts.Count -gt 0) { return ($parts -join ' | ') }
    return 'AICapability.None'
}

function Get-CapabilityList($expression) {
    $parts = [System.Collections.Generic.List[string]]::new()
    if ([string]::IsNullOrWhiteSpace($expression) -or $expression -eq 'AICapability.None') { return ,$parts }
    foreach ($part in ([string]$expression) -split '\s*\|\s*') {
        $trimmed = $part.Trim()
        if (-not [string]::IsNullOrWhiteSpace($trimmed) -and -not $parts.Contains($trimmed)) {
            $parts.Add($trimmed)
        }
    }
    # The unary comma keeps the List<string> out of the pipeline's enumeration:
    # callers need the mutable list itself (Add/RemoveAt), not a fixed-size
    # array of its elements.
    return ,$parts
}

function Join-CapabilityList($parts) {
    if (-not $parts -or $parts.Count -eq 0) { return 'AICapability.None' }
    return (@($parts) -join ' | ')
}

function Merge-CapabilityExpressions($preferredExpression, $fallbackExpression) {
    $parts = Get-CapabilityList $preferredExpression
    foreach ($part in (Get-CapabilityList $fallbackExpression)) {
        if (-not $parts.Contains($part)) { $parts.Add($part) }
    }
    return Join-CapabilityList $parts
}

function Test-ProviderApiCapabilityFlag($capabilities, [string] $name) {
    if (-not $capabilities) { return $null }
    $property = $capabilities.PSObject.Properties[$name]
    if (-not $property) { return $null }
    return [bool]$property.Value
}

function Remove-CapabilityPart($parts, [string] $capabilityName) {
    $qualifiedName = "AICapability.$capabilityName"
    for ($i = $parts.Count - 1; $i -ge 0; $i--) {
        if ($parts[$i] -eq $qualifiedName) { $parts.RemoveAt($i) }
    }
}

function Get-ProviderApiCapabilities($providerModel) {
    $providerCapabilities = $providerModel.capabilities
    if (-not $providerCapabilities) { return $null }

    $parts = [System.Collections.Generic.List[string]]::new()
    function Add-ProviderCapability([string] $capabilityName) {
        $qualifiedName = "AICapability.$capabilityName"
        if (-not $parts.Contains($qualifiedName)) { $parts.Add($qualifiedName) }
    }

    if ((Test-ProviderApiCapabilityFlag $providerCapabilities 'completion_chat') -or
        (Test-ProviderApiCapabilityFlag $providerCapabilities 'completion_fim')) {
        Add-ProviderCapability 'TextInput'
        Add-ProviderCapability 'TextOutput'
    }
    if ((Test-ProviderApiCapabilityFlag $providerCapabilities 'vision') -or
        (Test-ProviderApiCapabilityFlag $providerCapabilities 'ocr')) {
        Add-ProviderCapability 'ImageInput'
    }
    if (Test-ProviderApiCapabilityFlag $providerCapabilities 'ocr') {
        Add-ProviderCapability 'TextOutput'
    }
    if (Test-ProviderApiCapabilityFlag $providerCapabilities 'audio') {
        Add-ProviderCapability 'AudioInput'
    }
    if (Test-ProviderApiCapabilityFlag $providerCapabilities 'audio_speech') {
        Add-ProviderCapability 'TextInput'
        Add-ProviderCapability 'SpeechOutput'
    }
    if ((Test-ProviderApiCapabilityFlag $providerCapabilities 'audio_transcription') -or
        (Test-ProviderApiCapabilityFlag $providerCapabilities 'audio_transcription_realtime')) {
        Add-ProviderCapability 'SpeechInput'
        Add-ProviderCapability 'TextOutput'
    }
    if (Test-ProviderApiCapabilityFlag $providerCapabilities 'embedding') {
        Add-ProviderCapability 'TextInput'
        Add-ProviderCapability 'EmbedOutput'
    }
    if (Test-ProviderApiCapabilityFlag $providerCapabilities 'function_calling') {
        Add-ProviderCapability 'FunctionCalling'
    }
    if (Test-ProviderApiCapabilityFlag $providerCapabilities 'reasoning') {
        Add-ProviderCapability 'Reasoning'
    }

    return Join-CapabilityList $parts
}

function Merge-ProviderApiCapabilities($providerModel, $openRouterExpression) {
    $providerExpression = Get-ProviderApiCapabilities $providerModel
    if (-not $providerExpression) { return $openRouterExpression }

    $merged = Merge-CapabilityExpressions $providerExpression $openRouterExpression
    $providerCapabilities = $providerModel.capabilities
    if (-not $providerCapabilities) { return $merged }

    # Boolean false values in provider capability objects are authoritative for
    # the dimensions the provider schema explicitly represents. OpenRouter can
    # still enrich dimensions the provider schema does not represent (notably
    # JsonOutput and provider-specific tool parameters).
    $parts = Get-CapabilityList $merged
    if (($providerCapabilities.PSObject.Properties['function_calling']) -and -not [bool]$providerCapabilities.function_calling) {
        Remove-CapabilityPart $parts 'FunctionCalling'
    }
    if (($providerCapabilities.PSObject.Properties['reasoning']) -and -not [bool]$providerCapabilities.reasoning) {
        Remove-CapabilityPart $parts 'Reasoning'
    }
    if (($providerCapabilities.PSObject.Properties['vision']) -and -not [bool]$providerCapabilities.vision -and
        -not (Test-ProviderApiCapabilityFlag $providerCapabilities 'ocr')) {
        Remove-CapabilityPart $parts 'ImageInput'
    }
    if (($providerCapabilities.PSObject.Properties['audio']) -and -not [bool]$providerCapabilities.audio) {
        Remove-CapabilityPart $parts 'AudioInput'
    }
    if (($providerCapabilities.PSObject.Properties['audio_speech']) -and -not [bool]$providerCapabilities.audio_speech) {
        Remove-CapabilityPart $parts 'SpeechOutput'
    }
    if (($providerCapabilities.PSObject.Properties['audio_transcription']) -and -not [bool]$providerCapabilities.audio_transcription -and
        -not (Test-ProviderApiCapabilityFlag $providerCapabilities 'audio_transcription_realtime')) {
        Remove-CapabilityPart $parts 'SpeechInput'
    }
    if (($providerCapabilities.PSObject.Properties['embedding']) -and -not [bool]$providerCapabilities.embedding) {
        Remove-CapabilityPart $parts 'EmbedOutput'
    }

    return Join-CapabilityList $parts
}

function Get-ProviderApiCreated($providerModel) {
    # Mistral's /v1/models created value is the request time on every row, not a release date.
    if ($Provider -eq 'MistralAI') { return $null }

    foreach ($propertyName in @('created', 'created_at', 'createTime')) {
        $property = $providerModel.PSObject.Properties[$propertyName]
        if (-not $property -or $null -eq $property.Value) { continue }
        try {
            if ($property.Value -is [int] -or $property.Value -is [long] -or "$($property.Value)" -match '^\d{9,}$') {
                return [DateTimeOffset]::FromUnixTimeSeconds([long]$property.Value).UtcDateTime
            }
            return [DateTime]::Parse([string]$property.Value).ToUniversalTime()
        } catch { }
    }
    return $null
}

function Get-ProviderApiContextLimit($providerModel) {
    foreach ($propertyName in @('max_context_length', 'inputTokenLimit', 'context_length', 'context_window')) {
        $property = $providerModel.PSObject.Properties[$propertyName]
        if ($property -and $null -ne $property.Value -and [int64]$property.Value -gt 0) {
            return ([int64]$property.Value).ToString()
        }
    }
    return $null
}

function Get-ProviderApiStreamingSupport($providerModel) {
    # Gemini is currently the only supported provider whose model catalog exposes
    # machine-readable streaming evidence. Other catalogs do not expose this fact;
    # leave it unknown instead of guessing. A catalog without streamGenerateContent
    # is also not evidence that streaming is unsupported (the field is a method
    # allow-list, not an exhaustive capability declaration), so only positive
    # evidence is reported and everything else stays unknown.
    $methodsProperty = $providerModel.PSObject.Properties['supportedGenerationMethods']
    if ($methodsProperty -and $methodsProperty.Value -and
        @($methodsProperty.Value) -contains 'streamGenerateContent') {
        return 'true'
    }
    return $null
}

function Get-ProviderApiEnrichment($providerModel) {
    if (-not $providerModel) { return $null }
    return [pscustomobject]@{
        Capabilities      = Get-ProviderApiCapabilities $providerModel
        ContextLimit      = Get-ProviderApiContextLimit $providerModel
        Created           = Get-ProviderApiCreated $providerModel
        SupportsStreaming = Get-ProviderApiStreamingSupport $providerModel
    }
}

function Test-RealtimeModelName($modelName) {
    return -not [string]::IsNullOrWhiteSpace($modelName) -and $modelName -match '(?i)realtime'
}

function Test-LiveOrRealtimeModelName($modelName) {
    return -not [string]::IsNullOrWhiteSpace($modelName) -and $modelName -match '(?i)(realtime|live)'
}

function Test-ProviderModelValidation($models, [string[]] $strictStaticMetadataModels = @()) {
    $validationErrors = [System.Collections.Generic.List[string]]::new()
    $validationWarnings = [System.Collections.Generic.List[string]]::new()
    $missingDefaultCapabilities = [System.Collections.Generic.List[string]]::new()
    $pendingCapabilityModels = [System.Collections.Generic.List[string]]::new()
    $invalidDefaultModels = [System.Collections.Generic.List[string]]::new()
    $realtimeModels = [System.Collections.Generic.List[string]]::new()
    $incompleteStaticMetadataModels = [System.Collections.Generic.List[string]]::new()

    $strictStaticMetadataSet = [System.Collections.Generic.HashSet[string]]::new([string[]]$strictStaticMetadataModels, [System.StringComparer]::OrdinalIgnoreCase)
    $nonDeprecatedModelsForValidation = @($models | Where-Object { $_.Deprecated -ne 'true' })

    # Helper: Check if a model is discouraged for all tools
    function Test-ModelDiscouragedForAllTools($model) {
        if ($model.DiscouragedForTools -and $model.DiscouragedForTools.Count -gt 0) {
            return $model.DiscouragedForTools -contains '*'
        }
        return $false
    }

    foreach ($composite in $CompositeDefaultCapabilities.GetEnumerator()) {
        $capableModels = @($nonDeprecatedModelsForValidation | Where-Object {
            Test-CapabilityExpressionHasAll $_.Capabilities $composite.Value -and
            -not (Test-ModelDiscouragedForAllTools $_)
        })

        if ($capableModels.Count -eq 0) { continue }

        $defaultModels = @($nonDeprecatedModelsForValidation | Where-Object {
            Test-CapabilityExpressionContains $_.Default $composite.Key -and
            -not (Test-ModelDiscouragedForAllTools $_)
        })

        if ($defaultModels.Count -eq 0) {
            [void]$missingDefaultCapabilities.Add($composite.Key)
            # Missing defaults are warnings, not errors. Some providers may only
            # serve a subset of capability categories (e.g. image-generation only).
            [void]$validationWarnings.Add("Missing default for AICapability.$($composite.Key) while $($capableModels.Count) non-deprecated model(s) support $($composite.Value -join ', ').")
        }
    }

    foreach ($m in $models) {
        if ($m.Deprecated -ne 'true' -and (
            [string]::IsNullOrWhiteSpace($m.Capabilities) -or
            $m.Capabilities -eq 'AICapability.None' -or
            $m.RawBlock -match '//\s*TODO:\s*retrieve capabilities')) {
            [void]$pendingCapabilityModels.Add($m.Model)
            [void]$validationErrors.Add("Model '$($m.Model)' is non-deprecated but has pending capability definition.")
        }

        $isTextOrMultimodalChat = (Test-CapabilityExpressionContains $m.Capabilities 'TextInput') -and
            (Test-CapabilityExpressionContains $m.Capabilities 'TextOutput')
        # Live/realtime models intentionally carry no token pricing or context
        # window in this seed contract: SmartHopper does not support their
        # session-oriented endpoints and already marks them discouraged for all
        # tools. Capability evidence is still required above, but static chat
        # metadata must not be demanded merely because the modality list
        # includes text input/output.
        $exemptFromStaticChatMetadata = (Test-LiveOrRealtimeModelName $m.Model) -and (Test-ModelDiscouragedForAllTools $m)
        if ($m.Deprecated -ne 'true' -and $isTextOrMultimodalChat -and -not $exemptFromStaticChatMetadata) {
            $requiresCompleteStaticMetadata = $strictStaticMetadataSet.Contains([string]$m.Model)
            $missingStaticFacts = [System.Collections.Generic.List[string]]::new()
            if ([string]::IsNullOrWhiteSpace([string]$m.ContextLimit)) {
                [void]$missingStaticFacts.Add('ContextLimit')
                $message = "Model '$($m.Model)' is non-deprecated chat-capable but is missing ContextLimit."
                if ($requiresCompleteStaticMetadata) { [void]$validationErrors.Add($message) } else { [void]$validationWarnings.Add($message) }
            }
            if (-not $m.Created -or $m.Created -eq [DateTime]::MinValue) {
                [void]$missingStaticFacts.Add('Created')
                $message = "Model '$($m.Model)' is non-deprecated chat-capable but is missing release Created metadata."
                if ($requiresCompleteStaticMetadata) { [void]$validationErrors.Add($message) } else { [void]$validationWarnings.Add($message) }
            }

            $pricingEntries = if ($m.Pricing -and $m.Pricing.Entries) { @($m.Pricing.Entries) } else { @() }
            $hasTextInputTokenPrice = @($pricingEntries | Where-Object { $_.Kind -eq 'text_input' -and $_.Unit -eq 'Token' }).Count -gt 0
            $hasTextOutputTokenPrice = @($pricingEntries | Where-Object { $_.Kind -eq 'text_output' -and $_.Unit -eq 'Token' }).Count -gt 0
            if (-not $hasTextInputTokenPrice -or -not $hasTextOutputTokenPrice) {
                [void]$missingStaticFacts.Add('Pricing')
                $message = "Model '$($m.Model)' is non-deprecated chat-capable but is missing token Pricing entries for text_input/text_output."
                if ($requiresCompleteStaticMetadata) { [void]$validationErrors.Add($message) } else { [void]$validationWarnings.Add($message) }
            }

            if ($missingStaticFacts.Count -gt 0) {
                [void]$incompleteStaticMetadataModels.Add("$($m.Model) : $($missingStaticFacts -join ', ')")
            }
        }

        foreach ($composite in $CompositeDefaultCapabilities.GetEnumerator()) {
            if ((Test-CapabilityExpressionContains $m.Default $composite.Key) -and
                -not (Test-CapabilityExpressionHasAll $m.Capabilities $composite.Value)) {
                $detail = "$($m.Model) : $($composite.Key)"
                [void]$invalidDefaultModels.Add($detail)
                [void]$validationErrors.Add("Model '$($m.Model)' is default for AICapability.$($composite.Key) but lacks $($composite.Value -join ', ').")
            }
        }

        if (Test-RealtimeModelName $m.Model) {
            [void]$realtimeModels.Add($m.Model)
            [void]$validationErrors.Add("Realtime model '$($m.Model)' is present in the provider model list.")
        }
    }

    return [ordered]@{
        success                    = ($validationErrors.Count -eq 0)
        errors                     = @($validationErrors)
        warnings                   = @($validationWarnings)
        missingDefaultCapabilities = @($missingDefaultCapabilities)
        pendingCapabilityModels    = @($pendingCapabilityModels)
        invalidDefaultModels       = @($invalidDefaultModels)
        realtimeModels             = @($realtimeModels)
        incompleteStaticMetadataModels = @($incompleteStaticMetadataModels)
    }
}

# ---------------------------------------------------------------------------
# 1. Read and parse the existing C# file
# ---------------------------------------------------------------------------
function Read-ProviderModelFile([string] $path) {
    # Read as UTF-8 text (handles BOM correctly), matching Update-LicenseHeaders.ps1
    $content = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
    # Normalize: strip BOM if present so regexes don't see \uFEFF
    $content = $content -replace '^[\uFEFF]', ''

    # Extract the provider variable name used inside RetrieveModels()
    $providerVarRx = [regex]::Match($content, 'var\s+(\w+)\s*=\s*this\.\w+\.Name\.ToLowerInvariant\(\)\s*;')
    $providerVar = if ($providerVarRx.Success) { $providerVarRx.Groups[1].Value } else { 'provider' }

    # Find the RetrieveModels() model list boundaries using brace counting
    $startMarkerRx = [regex]::new('var\s+models\s*=\s*new\s+List<AIModelCapabilities>\s*\n\s*\{\s*\n')
    $startMatch = $startMarkerRx.Match($content)
    if (-not $startMatch.Success) {
        return [pscustomobject]@{ Error = 'start' }
    }

    $startIndex = $startMatch.Index + $startMatch.Length
    $searchContent = $content.Substring($startIndex)

    $depth = 1   # already inside the List<...> { initializer
    $inString = $false
    $stringChar = $null
    $endOffset = -1

    for ($i = 0; $i -lt $searchContent.Length; $i++) {
        $ch = $searchContent[$i]

        if ($inString) {
            if ($ch -eq $stringChar -and ($i -eq 0 -or $searchContent[$i - 1] -ne '\')) {
                $inString = $false
            }
            continue
        }

        if ($ch -eq '"' -or $ch -eq "'") {
            $inString = $true
            $stringChar = $ch
            continue
        }

        if ($ch -eq '{') { $depth++ }
        elseif ($ch -eq '}') {
            $depth--
            if ($depth -eq 0) {
                # check for trailing semicolon
                $j = $i + 1
                while ($j -lt $searchContent.Length -and [char]::IsWhiteSpace($searchContent[$j])) { $j++ }
                if ($j -lt $searchContent.Length -and $searchContent[$j] -eq ';') {
                    $endOffset = $j
                    break
                }
            }
        }
    }

    if ($endOffset -lt 0) {
        return [pscustomobject]@{ Error = 'end' }
    }

    $listContent = $searchContent.Substring(0, $endOffset + 1)

    # Extract existing model blocks
    $blockRx = [regex]::new('new\s+AIModelCapabilities\s*\{(?:[^{}]|\{(?:[^{}]|\{[^{}]*\})*\})*\},?', [System.Text.RegularExpressions.RegexOptions]::Singleline)
    $blockMatches = $blockRx.Matches($listContent)

    $models = @{ }
    foreach ($bm in $blockMatches) {
        $parsed = ConvertFrom-ModelBlock -blockText $bm.Value
        if ($parsed.Model) {
            $models[$parsed.Model] = $parsed
        }
    }

    return [pscustomobject]@{
        Error         = $null
        SourceContent = $content
        ProviderVar   = $providerVar
        BeforeList    = $content.Substring(0, $startIndex)
        ListContent   = $listContent
        AfterList     = $searchContent.Substring($endOffset + 1)
        Models        = $models
    }
}

$parsedSource = Read-ProviderModelFile $TargetFile
if (-not $parsedSource -or $parsedSource.Error -eq 'start') {
    Write-Error "Could not find model list start in $TargetFile"
    exit 5
}
if ($parsedSource.Error -eq 'end') {
    Write-Error "Could not find model list end in $TargetFile"
    exit 6
}

$sourceContent = $parsedSource.SourceContent
$providerVar   = $parsedSource.ProviderVar
$beforeList    = $parsedSource.BeforeList
$listContent   = $parsedSource.ListContent
$afterList     = $parsedSource.AfterList
$existingModels = $parsedSource.Models

# Capture the original deprecated state before any merge/update logic mutates it.
$sourceDeprecatedSet = [System.Collections.Generic.HashSet[string]]::new(
    [string[]]@($existingModels.Keys | Where-Object { $existingModels[$_].Deprecated -eq 'true' }),
    [System.StringComparer]::OrdinalIgnoreCase)

# Aliases declared in the source file, mapped to the model that declares them.
# These are maintainer decisions: when a provider-API id is already listed as
# an alias of a source model, that id belongs to the declared canonical — it
# must not be re-added as a new model or counted as proof that a
# differently-named canonical is alive (e.g. source canonical "claude-opus-5-5"
# declaring OpenRouter id "claude-opus-5.5" as its alias). Version-variant
# spellings are the exception: the provider-API spelling always wins the
# canonical slot (see the version-peer pass below).
$sourceDeclaredAliases = @{}
foreach ($kvp in $existingModels.GetEnumerator()) {
    foreach ($a in @($kvp.Value.Aliases)) {
        if (-not [string]::IsNullOrWhiteSpace($a) -and -not $sourceDeclaredAliases.ContainsKey($a)) {
            $sourceDeclaredAliases[$a] = $kvp.Key
        }
    }
}

Write-Host "[$Provider] Parsed $($existingModels.Count) existing model block(s)."

if ($ValidateOnly) {
    # When -BaseFile is supplied (e.g. the PR check validating a generated file
    # against the PR base), models unknown to the base are treated as newly
    # generated: their static metadata gaps are blocking validation errors, not
    # legacy warnings. A missing or unparseable base file means every model is
    # treated as new.
    $strictNewModels = @()
    if (-not [string]::IsNullOrWhiteSpace($BaseFile)) {
        $baseKnownIds = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
        $parsedBase = if (Test-Path $BaseFile) { Read-ProviderModelFile $BaseFile } else { $null }
        if ($parsedBase -and -not $parsedBase.Error) {
            foreach ($kvp in $parsedBase.Models.GetEnumerator()) {
                [void]$baseKnownIds.Add([string]$kvp.Key)
                foreach ($alias in @($kvp.Value.Aliases)) {
                    if (-not [string]::IsNullOrWhiteSpace($alias)) { [void]$baseKnownIds.Add([string]$alias) }
                }
            }
        }
        $strictNewModels = @($existingModels.Values | Where-Object {
            -not $baseKnownIds.Contains([string]$_.Model) -and
            -not (@($_.Aliases) | Where-Object { $baseKnownIds.Contains([string]$_) })
        } | ForEach-Object { $_.Model } | Sort-Object)
    }
    $validation = Test-ProviderModelValidation @($existingModels.Values) @($strictNewModels)
    $report = [ordered]@{
        provider           = $Provider
        apiUrl             = $null
        providerApiQueried = $false
        providerApiUrl     = $null
        apiModels          = @()
        openrouterModels   = @()
        providerApiModels  = $null
        sourceModels       = @($existingModels.Keys | Sort-Object)
        newModels          = @($strictNewModels)
        deprecatedModels   = @()
        unchangedModels    = @()
        fileUpdated        = $false
        validation          = $validation
        risk               = (Get-ProviderModelRisk -Provider $Provider -ProviderApiQueried $false -FileUpdated $false -Validation $validation -NewModels @($strictNewModels) -DeprecatedModels @() -SourceModelCount $existingModels.Count)
    }

    Write-Output ($report | ConvertTo-Json -Depth 10)

    if ($validation.warnings.Count -gt 0) {
        foreach ($validationWarning in $validation.warnings) {
            Write-Host "::warning title=$Provider provider model validation::$validationWarning"
        }
    }

    if (-not $validation.success) {
        # Surface each validation issue as a GitHub Actions error annotation so
        # the message is visible in the run log. We deliberately use Write-Host
        # (not Write-Error) here: Write-Error under $ErrorActionPreference =
        # 'Stop' throws a terminating exception which propagates out of the
        # script as an opaque [System.Management.Automation.RuntimeException],
        # making downstream catch blocks (e.g. the fetch-models action wrapper)
        # surface a generic "script failed" message instead of the actual
        # validation details.
        foreach ($validationError in $validation.errors) {
            Write-Host "::error title=$Provider provider model validation::$validationError"
        }
    }

    if ($FailOnValidationErrors -and -not $validation.success) {
        exit 9
    }

    exit 0
}

# ---------------------------------------------------------------------------
# 2. Query OpenRouter
# ---------------------------------------------------------------------------
$headers = @{}
if (-not [string]::IsNullOrWhiteSpace($OpenRouterApiKey)) {
    $headers['Authorization'] = "Bearer $OpenRouterApiKey"
}

try {
    $response = Invoke-RestMethod -Uri $OpenRouterUrl -Headers $headers -Method GET -TimeoutSec 60
}
catch {
    Write-Error "[$Provider] OpenRouter request failed: $($_.Exception.Message)"
    exit 7
}

if (-not $ProviderPrefixes.ContainsKey($Provider)) {
    Write-Error "Unknown provider '$Provider'. No OpenRouter prefix mapping."
    exit 8
}
$prefix = $ProviderPrefixes[$Provider]
$isOpenRouterProvider = ($Provider -eq 'OpenRouter')

# Helper: derive the model name stored in the source file from an OpenRouter id.
# For non-OpenRouter providers, also strips OpenRouter pricing-tier suffixes
# (e.g. ":free", ":extended") which are OpenRouter-specific tags.
function Get-ModelName($fullId) {
    if ($isOpenRouterProvider) { return $fullId }
    $name = $fullId.Substring($prefix.Length)
    # Strip pricing-tier suffix: "gemma-4-26b-a4b-it:free" -> "gemma-4-26b-a4b-it"
    $colonIdx = $name.IndexOf(':')
    if ($colonIdx -ge 0) { $name = $name.Substring(0, $colonIdx) }
    return $name
}

function Get-LogicalModelKey($modelName) {
    if ([string]::IsNullOrWhiteSpace($modelName)) { return $modelName }
    return ([string]$modelName).ToLowerInvariant() -replace '(?<=\d)[\.-](?=\d)', '.'
}

$rawOpenRouterModels = [System.Collections.Generic.List[psobject]]::new()
foreach ($item in $response.data) {
    $fullId = $item.id
    if ([string]::IsNullOrWhiteSpace($fullId)) { continue }

    if ($fullId.StartsWith('ft:')) { continue }
    if (Test-RealtimeModelName $fullId) { continue }

    if ($isOpenRouterProvider) {
        # OpenRouter provider: keep every model verbatim (full "vendor/model" id).
        $rawOpenRouterModels.Add($item)
    }
    elseif ($fullId.StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        # Strip provider prefix: "openai/gpt-4o" -> "gpt-4o".
        if (-not [string]::IsNullOrWhiteSpace($fullId.Substring($prefix.Length))) {
            $rawOpenRouterModels.Add($item)
        }
    }
}

# Separate :batch variants. They are not standalone chat models; they are used
# to flag batch support and capture discounted BatchPricing on the base model.
$batchVariantsByBase = [ordered]@{}
$openRouterModels = [System.Collections.Generic.List[psobject]]::new()
foreach ($orm in $rawOpenRouterModels) {
    $fullId = $orm.id
    if ($fullId -match ':batch$') {
        $baseKey = if ($isOpenRouterProvider) { $fullId -replace ':batch$','' } else { Get-ModelName $fullId }
        $batchVariantsByBase[$baseKey] = $orm
    }
    else {
        $openRouterModels.Add($orm)
    }
}

# For OpenRouter, a :batch variant may appear without its base. Synthesize a
# base entry from the batch variant so the model is not dropped.
if ($isOpenRouterProvider) {
    $knownBaseIds = [System.Collections.Generic.HashSet[string]]::new(
        [string[]]@($openRouterModels | ForEach-Object { $_.id }),
        [System.StringComparer]::OrdinalIgnoreCase)
    foreach ($kvp in $batchVariantsByBase.GetEnumerator()) {
        $baseKey = $kvp.Key
        if (-not $knownBaseIds.Contains($baseKey)) {
            $synthetic = $kvp.Value | Select-Object *
            $synthetic.id = $baseKey
            # Invariant: standard pricing is never derived from :batch variants.
            # The batch rates still land on BatchPricing via the merge loop.
            $synthetic.pricing = $null
            $openRouterModels.Add($synthetic)
        }
    }
}

Write-Host "[$Provider] OpenRouter returned $($openRouterModels.Count) base model(s) for prefix '$prefix' ($($batchVariantsByBase.Count) batch variant(s) merged into base models)."

# For non-OpenRouter providers, deduplicate models that differ only by
# OpenRouter pricing-tier suffix (e.g. "model:free" vs "model").
# Keep the entry without a suffix when both exist (it carries richer pricing metadata).
if (-not $isOpenRouterProvider) {
    $dedup = [ordered]@{}
    foreach ($orm in $openRouterModels) {
        $name = Get-ModelName $orm.id
        $rawPart = $orm.id.Substring($prefix.Length)
        $hasSuffix = $rawPart.Contains(':')
        if ($dedup.Contains($name)) {
            # Replace only if current entry has no tier suffix (canonical)
            if (-not $hasSuffix) { $dedup[$name] = $orm }
        }
        else {
            $dedup[$name] = $orm
        }
    }
    $openRouterModels = [System.Collections.Generic.List[psobject]]@($dedup.Values)
    Write-Host "[$Provider] After tier-suffix deduplication: $($openRouterModels.Count) model(s)."
}

# Helper: Normalize model name for cross-reference matching.
# Anthropic uses hyphens in their API (claude-opus-4-7) while OpenRouter uses dots (claude-opus-4.7).
function Get-NormalizedModelName($modelName) {
    return $modelName -replace '\.', '-'
}

# Resolve the OpenRouter entry for a model id, trying (in order):
#   1. exact id
#   2. dot/hyphen normalized id
#   3. each provided alias (exact + normalized)
# OpenRouter typically ships the bare form (e.g. "gpt-4o-mini",
# "claude-haiku-4.5") while our canonical is the dated form
# ("gpt-4o-mini-2024-07-18", "claude-haiku-4-5-20251001"). Without this
# fallback the canonical loses its Created/OutputPrice metadata and falls
# to the bottom of the sort.
function Resolve-OpenRouterEntry($modelId, $aliases) {
    if ([string]::IsNullOrWhiteSpace($modelId)) { return $null }
    $candidates = [System.Collections.Generic.List[string]]::new()
    [void]$candidates.Add($modelId)
    [void]$candidates.Add((Get-NormalizedModelName $modelId))
    if ($aliases) {
        foreach ($a in $aliases) {
            if ([string]::IsNullOrWhiteSpace($a)) { continue }
            [void]$candidates.Add($a)
            [void]$candidates.Add((Get-NormalizedModelName $a))
        }
    }

    # Collect all distinct OpenRouter matches across the candidate set, then
    # pick the most recent (tiebreak: highest output price). This matters when
    # several aliases each map to a different OpenRouter entry — the canonical
    # should reflect the newest release, not whichever alias was checked first.
    $hits = [System.Collections.Generic.List[object]]::new()
    $seen = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
    foreach ($key in $candidates) {
        if (-not $openRouterLookup.ContainsKey($key)) { continue }
        $orm = $openRouterLookup[$key]
        $ormId = if ($orm.id) { [string]$orm.id } else { $key }
        if ($seen.Add($ormId)) { [void]$hits.Add($orm) }
    }

    if ($hits.Count -eq 0) { return $null }
    if ($hits.Count -eq 1) { return $hits[0] }

    return $hits | Sort-Object -Property `
        @{ Expression = { if ($_.created) { [long]$_.created } else { 0 } }; Descending = $true },
        @{ Expression = {
            $p = 0.0
            if ($_.pricing.completion)    { $p += [double]$_.pricing.completion }
            if ($_.pricing.image_output)  { $p += [double]$_.pricing.image_output }
            elseif ($_.pricing.image)     { $p += [double]$_.pricing.image }
            if ($_.pricing.audio_output)  { $p += [double]$_.pricing.audio_output }
            elseif ($_.pricing.audio)     { $p += [double]$_.pricing.audio }
            if ($_.pricing.video_output)  { $p += [double]$_.pricing.video_output }
            $p
        }; Descending = $true } |
        Select-Object -First 1
}

# Build quick lookup by stored model name (original + normalized for cross-reference matching)
$openRouterLookup = @{ }
foreach ($orm in $openRouterModels) {
    $name = Get-ModelName $orm.id
    $openRouterLookup[$name] = $orm
    # Also add normalized key so provider-API hyphenated ids match OpenRouter dotted ids
    $normalized = Get-NormalizedModelName $name
    if ($normalized -ne $name) {
        $openRouterLookup[$normalized] = $orm
    }
}

# ---------------------------------------------------------------------------
# 3. Merge OpenRouter data with existing source models
# ---------------------------------------------------------------------------
$mergedModels = [ordered]@{ }

# -- Seed with existing models (preserve properties we don't derive from OpenRouter)
foreach ($kvp in $existingModels.GetEnumerator()) {
    $mergedModels[$kvp.Key] = $kvp.Value
}

# ---------------------------------------------------------------------------
# 2b. Optional primary source: provider's own /models API
#
# When -ProviderApiKey is supplied, the provider's own API is the authoritative
# live-model catalog. Metadata explicitly exposed by that catalog has priority;
# OpenRouter enriches missing metadata (especially pricing) and remains the
# sole catalog when no provider key is available.
# ---------------------------------------------------------------------------
$providerApiModelNames = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
# Full provider API objects keyed by model id, for alias extraction.
$providerApiLookup = @{}
$providerApiQueried = $false

if (-not [string]::IsNullOrWhiteSpace($ProviderApiKey) -and $ProviderApis.ContainsKey($Provider)) {
    $api = $ProviderApis[$Provider]
    try {
        $providerHeaders = & $api.Headers $ProviderApiKey
        $providerResponse = Invoke-RestMethod -Uri $api.Url -Headers $providerHeaders -Method GET -TimeoutSec 60
        $providerApiQueried = $true

                # Most providers return { data: [{ id: ... }] }.
        # Gemini returns { models: [{ name: "models/<id>" }] } instead.
        if ($Provider -eq 'Gemini') {
            $providerData = if ($providerResponse.models) { $providerResponse.models } else { @() }
            foreach ($pm in $providerData) {
                $rawName = $pm.name
                if ([string]::IsNullOrWhiteSpace($rawName)) { continue }
                if ($rawName.StartsWith('models/', [System.StringComparison]::OrdinalIgnoreCase)) {
                    $rawName = $rawName.Substring('models/'.Length)
                }
                if (Test-RealtimeModelName $rawName) { continue }
                [void]$providerApiModelNames.Add($rawName)
                $providerApiLookup[$rawName] = $pm
            }
        }
        else {
            $providerData = if ($providerResponse.data) { $providerResponse.data } else { @() }
            foreach ($pm in $providerData) {
                if (-not [string]::IsNullOrWhiteSpace($pm.id) -and -not $pm.id.StartsWith('ft:')) {
                    if (Test-RealtimeModelName $pm.id) { continue }
                    [void]$providerApiModelNames.Add($pm.id)
                    $providerApiLookup[$pm.id] = $pm
                }
            }
        }
    }
    catch {
        Write-Warning "[$Provider] Provider API request failed: $($_.Exception.Message). Falling back to OpenRouter only."
    }
}

# ---------------------------------------------------------------------------
# Build provider-API alias + deprecation maps.
#
# Grouping strategy per provider:
#   MistralAI  - Group by the "name" field. Every API entry whose .name == N
#                belongs to the same logical model, but .name is only the
#                grouping key: it is a human-readable display name (e.g.
#                "Voxtral Mini TTS"), not a wire id, so the canonical id is
#                chosen from the group's API ids instead — newest YYMM-dated
#                id first, then the longest non-rolling id, then -latest.
#                The display name itself is kept as an alias. The per-entry
#                "aliases" array is merged in as a supplement (it is sometimes
#                incomplete). "deprecation" != null on any group member marks
#                the canonical as deprecated.
#   OpenAI/Anthropic - No "aliases" field in the API; instead, dated suffixes
#                in the id encode the alias relationship. Group by stripping
#                the suffix (-YYYY-MM-DD / -YYYYMMDD / -latest) to get a base
#                key. The dated id is canonical (immutable release); the bare
#                id and -latest variant become aliases. Driven by
#                $ProviderAliasSuffix table above.
#                Ids that differ only in the version separator ("claude-opus-5-5"
#                vs "claude-opus-5.5") are the same model: the provider-API
#                spelling is canonical and every other spelling becomes an
#                alias (normalized via Get-LogicalModelKey).
#   Other       - Use the per-entry "aliases" array when present (DeepSeek
#                currently doesn't expose aliases, so the map is empty).
# ---------------------------------------------------------------------------
$apiAliasesByCanonical   = @{}
$apiCanonicalByAlias     = [System.Collections.Generic.Dictionary[string,string]]::new([System.StringComparer]::OrdinalIgnoreCase)
$apiDeprecatedCanonicals = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)

if ($providerApiQueried) {
    if ($Provider -eq 'MistralAI') {
        $groups = @{}
        foreach ($pmId in $providerApiModelNames) {
            $pm = $providerApiLookup[$pmId]
            $grpKey = if (-not [string]::IsNullOrWhiteSpace($pm.name)) { $pm.name } else { $pmId }
            if (-not $groups.ContainsKey($grpKey)) {
                $groups[$grpKey] = [System.Collections.Generic.List[string]]::new()
            }
            [void]$groups[$grpKey].Add($pmId)
        }

        # Mistral ids encode releases as -YYMM (e.g. voxtral-mini-tts-2603).
        # Rolling ids can carry -latest as an interior segment too (e.g. glm-5-latest-short).
        $mistralDateRx   = [regex]::new('-(\d{4})$')
        $mistralLatestRx = [regex]::new('(?:^|-)latest(?:-|$)')

        foreach ($kvp in $groups.GetEnumerator()) {
            $grpName = $kvp.Key
            $ids = @($kvp.Value)

            # Canonical must be a provider API id (the slug sent on the wire),
            # never the display name. Prefer the newest dated id, then the
            # longest non-rolling id, then -latest, then the first id.
            $dated = @($ids | Where-Object { $mistralDateRx.IsMatch($_) })
            if ($dated.Count -gt 0) {
                $canonical = @($dated | Sort-Object -Property `
                    @{ Expression = { $mistralDateRx.Match($_).Groups[1].Value }; Descending = $true }, `
                    @{ Expression = { $_.Length }; Descending = $true }, `
                    @{ Expression = { $_ } } | Select-Object -First 1)[0]
            }
            else {
                $nonLatest = @($ids | Where-Object { -not $mistralLatestRx.IsMatch($_) })
                $canonical = if ($nonLatest.Count -gt 0) {
                    @($nonLatest | Sort-Object -Property `
                        @{ Expression = { $_.Length }; Descending = $true }, `
                        @{ Expression = { $_ } } | Select-Object -First 1)[0]
                } else { $ids[0] }
            }

            $aliasSet = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
            $aliasList = [System.Collections.Generic.List[string]]::new()

            foreach ($id in $ids) {
                if (-not [string]::Equals($id, $canonical, 'OrdinalIgnoreCase') -and $aliasSet.Add($id)) {
                    [void]$aliasList.Add($id)
                }
                $pm = $providerApiLookup[$id]
                if ($pm.aliases) {
                    foreach ($a in $pm.aliases) {
                        if ([string]::IsNullOrWhiteSpace($a)) { continue }
                        if ([string]::Equals($a, $canonical, 'OrdinalIgnoreCase')) { continue }
                        if ($aliasSet.Add($a)) { [void]$aliasList.Add($a) }
                    }
                }
                if ($null -ne $pm.deprecation) {
                    [void]$apiDeprecatedCanonicals.Add($canonical)
                }
            }

            # Keep the display name resolvable: it folds existing name-keyed
            # entries back onto the slug canonical on the next run.
            if (-not [string]::Equals($grpName, $canonical, 'OrdinalIgnoreCase') -and $aliasSet.Add($grpName)) {
                [void]$aliasList.Add($grpName)
            }

            $apiAliasesByCanonical[$canonical] = $aliasList.ToArray()
        }
    }
    elseif ($ProviderAliasSuffix.ContainsKey($Provider) -and $ProviderAliasSuffix[$Provider]) {
        # Suffix-based grouping (OpenAI, Anthropic):
        #   baseKey   = id with -YYYY-MM-DD / -YYYYMMDD / -latest stripped
        #   canonical = dated variant (highest date wins on ties); else -latest;
        #               else the bare id (group has no dated release at all)
        $suffixRx = [regex]::new($ProviderAliasSuffix[$Provider])
        $dateRx   = [regex]::new('-(\d{8}|\d{4}-\d{2}-\d{2})$')
        $latestRx = [regex]::new('-latest$')

        $groups = @{}
        foreach ($pmId in $providerApiModelNames) {
            $baseKey = Get-LogicalModelKey ($suffixRx.Replace($pmId, ''))
            if (-not $groups.ContainsKey($baseKey)) {
                $groups[$baseKey] = [System.Collections.Generic.List[string]]::new()
            }
            [void]$groups[$baseKey].Add($pmId)
        }

        foreach ($kvp in $groups.GetEnumerator()) {
            $baseKey = $kvp.Key
            $ids     = @($kvp.Value)

            # Skip groups that contain only the bare baseKey itself: nothing
            # to alias (no dated/-latest variant present). Singleton groups
            # whose sole id is dated are NOT skipped, because the bare baseKey
            # is still an implicit server-side rolling alias we must record.
            if ($ids.Count -eq 1 -and [string]::Equals($ids[0], $baseKey, 'OrdinalIgnoreCase')) {
                continue
            }

            # Only the bare baseKey and -latest variant are rolling aliases.
            # Different dated releases are distinct immutable models and must
            # remain standalone (NOT folded into one group's alias list).
            #
            # Canonical = most recent dated id in the group; the rolling
            # alias slots (bare baseKey, -latest) attach to it.
            $dated = @($ids | Where-Object { $dateRx.IsMatch($_) })
            if ($dated.Count -gt 0) {
                # Compare on the captured date string. Both YYYYMMDD and
                # YYYY-MM-DD sort correctly lexicographically.
                $canonical = $dated | Sort-Object -Property @{
                    Expression = { $dateRx.Match($_).Groups[1].Value }
                } -Descending | Select-Object -First 1
            }
            else {
                $latest = @($ids | Where-Object { $latestRx.IsMatch($_) })
                if ($latest.Count -gt 0) { $canonical = $latest[0] }
                else {
                    # Bare fallback: keep the provider API's own spelling
                    # (e.g. "claude-haiku-5-5"), never the normalized logical
                    # base key ("claude-haiku-5.5"), which would silently
                    # canonicalize away the provider's id.
                    $bare = @($ids | Where-Object {
                        -not $dateRx.IsMatch($_) -and -not $latestRx.IsMatch($_)
                    } | Sort-Object { $_.Contains('.') })
                    $canonical = if ($bare.Count -gt 0) { $bare[0] } else { $ids[0] }
                }
            }

            # Aliases: only the bare baseKey and the -latest variant, when
            # present in the group (or implicit for the bare baseKey).
            $aliasList = [System.Collections.Generic.List[string]]::new()
            foreach ($id in $ids) {
                if ([string]::Equals($id, $canonical, 'OrdinalIgnoreCase')) { continue }
                $isBare   = [string]::Equals($id, $baseKey, 'OrdinalIgnoreCase')
                $isLatest = $latestRx.IsMatch($id)
                if ($isBare -or $isLatest) { [void]$aliasList.Add($id) }
            }

            # Always include the bare and -latest spellings as aliases on the
            # canonical id, in BOTH the provider's separator style and the
            # normalized (dot) style, regardless of whether the API listed them
            # as separate entries. E.g. canonical "claude-haiku-4-5-20251001"
            # gets {claude-haiku-4-5, claude-haiku-4-5-latest, claude-haiku-4.5,
            # claude-haiku-4.5-latest}; canonical "claude-haiku-5-5" gets
            # {claude-haiku-5.5, claude-haiku-5.5-latest, claude-haiku-5-5-latest}.
            $providerBaseKey = $suffixRx.Replace($canonical, '')
            $impliedAliases = [System.Collections.Generic.List[string]]::new()
            foreach ($cand in @($providerBaseKey, $baseKey, "$providerBaseKey-latest", "$baseKey-latest")) {
                if (-not ($impliedAliases | Where-Object { [string]::Equals($_, $cand, 'OrdinalIgnoreCase') })) {
                    [void]$impliedAliases.Add($cand)
                }
            }
            foreach ($implied in $impliedAliases) {
                if (-not [string]::Equals($implied, $canonical, 'OrdinalIgnoreCase') -and
                    -not ($aliasList | Where-Object { [string]::Equals($_, $implied, 'OrdinalIgnoreCase') })) {
                    [void]$aliasList.Add($implied)
                }
            }

            if ($aliasList.Count -gt 0) {
                $apiAliasesByCanonical[$canonical] = $aliasList.ToArray()
            }
        }
    }
    else {
        foreach ($pmId in $providerApiModelNames) {
            $pm = $providerApiLookup[$pmId]
            if ($pm.aliases -and $pm.aliases.Count -gt 0) {
                $apiAliasesByCanonical[$pmId] = @($pm.aliases | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
            }
        }
    }

    foreach ($srcKey in @($existingModels.Keys)) {
        $logicalSourceKey = Get-LogicalModelKey $srcKey
        $canonicalVersionPeer = $providerApiModelNames | Where-Object {
            -not [string]::Equals($_, $srcKey, 'OrdinalIgnoreCase') -and
            [string]::Equals((Get-LogicalModelKey $_), $logicalSourceKey, 'OrdinalIgnoreCase')
        } | Select-Object -First 1

        if (-not $canonicalVersionPeer) { continue }

        # The provider-API id is always the canonical name, even when the
        # source file currently declares that id as an alias of $srcKey (e.g.
        # source canonical "claude-opus-5.5" aliasing API id "claude-opus-5-5").
        # The rekey pass below then renames the entry to the API id and records
        # $srcKey as an alias instead.
        $apiCanonicalByAlias[$srcKey] = $canonicalVersionPeer
        if (-not $apiAliasesByCanonical.ContainsKey($canonicalVersionPeer)) {
            $apiAliasesByCanonical[$canonicalVersionPeer] = @()
        }

        $versionAliases = [System.Collections.Generic.List[string]]::new()
        foreach ($a in @($apiAliasesByCanonical[$canonicalVersionPeer])) { [void]$versionAliases.Add($a) }
        if (-not ($versionAliases | Where-Object { [string]::Equals($_, $srcKey, 'OrdinalIgnoreCase') })) {
            [void]$versionAliases.Add($srcKey)
        }
        $apiAliasesByCanonical[$canonicalVersionPeer] = $versionAliases.ToArray()
    }

    # Reverse map: alias -> canonical.
    foreach ($kvp in $apiAliasesByCanonical.GetEnumerator()) {
        foreach ($a in $kvp.Value) {
            if ([string]::Equals($a, $kvp.Key, 'OrdinalIgnoreCase')) { continue }
            if (-not $apiCanonicalByAlias.ContainsKey($a)) {
                $apiCanonicalByAlias[$a] = $kvp.Key
            }
        }
    }

    # Supplement: source-file -latest models that the provider API no longer lists
    # as standalone entries but belong to a dated canonical family.
    # E.g. "claude-3-5-haiku-latest" is in the source but not in the API response;
    # we still want to fold it into "claude-3-5-haiku-20241022".
    if ($ProviderAliasSuffix.ContainsKey($Provider) -and $ProviderAliasSuffix[$Provider]) {
        $suffixRxSupplement = [regex]::new($ProviderAliasSuffix[$Provider])
        $latestRxSupplement = [regex]::new('-latest$')
        $dateRxSupplement   = [regex]::new('-(\d{8}|\d{4}-\d{2}-\d{2})$')

        foreach ($srcKey in @($existingModels.Keys)) {
            if (-not $latestRxSupplement.IsMatch($srcKey)) { continue }
            if ($apiCanonicalByAlias.ContainsKey($srcKey)) { continue }

            $baseKey = $suffixRxSupplement.Replace($srcKey, '')
            $logicalBaseKey = Get-LogicalModelKey $baseKey

            # Find all dated members of the same family in the provider API
            $datedSiblings = @($providerApiModelNames | Where-Object {
                $dateRxSupplement.IsMatch($_) -and
                [string]::Equals((Get-LogicalModelKey ($suffixRxSupplement.Replace($_, ''))), $logicalBaseKey, 'OrdinalIgnoreCase')
            })

            if ($datedSiblings.Count -eq 0) { continue }

            # Pick the most recent dated sibling as canonical
            $datedCanonical = $datedSiblings | Sort-Object -Property @{
                Expression = { $dateRxSupplement.Match($_).Groups[1].Value }
            } -Descending | Select-Object -First 1

            # Skip if the -latest id is itself the canonical (shouldn't happen, but guard)
            if ([string]::Equals($srcKey, $datedCanonical, 'OrdinalIgnoreCase')) { continue }

            $apiCanonicalByAlias[$srcKey] = $datedCanonical

            # Register the bare baseKey too if not already mapped
            if (-not $apiCanonicalByAlias.ContainsKey($baseKey) -and
                -not [string]::Equals($baseKey, $datedCanonical, 'OrdinalIgnoreCase')) {
                $apiCanonicalByAlias[$baseKey] = $datedCanonical
            }

            # Ensure the dated canonical has the -latest (and bare) in its alias list
            if (-not $apiAliasesByCanonical.ContainsKey($datedCanonical)) {
                $apiAliasesByCanonical[$datedCanonical] = @()
            }
            $existingAliases = [System.Collections.Generic.List[string]]::new()
            foreach ($a in @($apiAliasesByCanonical[$datedCanonical])) { [void]$existingAliases.Add($a) }
            if (-not ($existingAliases | Where-Object { [string]::Equals($_, $srcKey, 'OrdinalIgnoreCase') })) {
                [void]$existingAliases.Add($srcKey)
            }
            if (-not ($existingAliases | Where-Object { [string]::Equals($_, $baseKey, 'OrdinalIgnoreCase') }) -and
                -not [string]::Equals($baseKey, $datedCanonical, 'OrdinalIgnoreCase')) {
                [void]$existingAliases.Add($baseKey)
            }
            $apiAliasesByCanonical[$datedCanonical] = $existingAliases.ToArray()
        }
    }
}

# ---------------------------------------------------------------------------
# Helper: Merge API-derived pricing into an existing pricing object per
# (kind, unit) entry key. Delegates to the shared entries-first module:
# incoming entries win on matching keys, curated entries survive, and a
# different incoming currency replaces the whole pricing. Returns a new
# pscustomobject.
# ---------------------------------------------------------------------------
function Merge-Pricing($existing, $incoming) {
    return Merge-ModelPricing -Existing $existing -Incoming $incoming
}

# ---------------------------------------------------------------------------
# Helper: Extract enrichment data from an OpenRouter model entry
# ---------------------------------------------------------------------------
function Get-OpenRouterEnrichment($orm) {
    if (-not $orm) { return $null }

    $deprecated = $false
    if ($orm.expiration_date) {
        try {
            $exp = [DateTime]::Parse($orm.expiration_date.ToString())
            if ($exp -lt $OneYearFromNow) { $deprecated = $true }
        } catch { }
    }

    $ctx = $orm.context_length
    if (-not $ctx -and $orm.top_provider) { $ctx = $orm.top_provider.context_length }

    # Created: Unix epoch seconds
    $created = $null
    if ($orm.created) {
        try { $created = [DateTimeOffset]::FromUnixTimeSeconds([long]$orm.created).UtcDateTime } catch { }
    }

    # Pricing: convert OpenRouter snake_case rates into v2 (kind, unit)
    # entries via the shared module. Explicit zero rates are kept; absent,
    # non-numeric and negative values are skipped.
    $pricing = ConvertFrom-OpenRouterPricing -Pricing $orm.pricing

    return [pscustomobject]@{
        Capabilities = ConvertTo-CapabilityFlags -openRouterModel $orm
        ContextLimit = if ($null -ne $ctx) { $ctx.ToString() } else { $null }
        Deprecated   = $deprecated
        Created      = $created
        Pricing      = $pricing
    }
}

# ---------------------------------------------------------------------------
# Collapse existing source entries keyed by an alias into their canonical id
# (built in $apiCanonicalByAlias above). Ensures each logical model has a
# single entry after the seed.
# ---------------------------------------------------------------------------
if ($providerApiQueried) {
    if ($apiCanonicalByAlias.Count -gt 0) {
        $rekeyed = [ordered]@{}
        foreach ($kvp in $mergedModels.GetEnumerator()) {
            $key = $kvp.Key
            $val = $kvp.Value
            $canonical = if ($apiCanonicalByAlias.ContainsKey($key)) { $apiCanonicalByAlias[$key] } else { $key }

            if ($rekeyed.Contains($canonical)) {
                $existing = $rekeyed[$canonical]
                $aliases = [System.Collections.Generic.List[string]]::new()
                if ($existing.Aliases) { foreach ($a in @($existing.Aliases)) { [void]$aliases.Add($a) } }

                if ([string]::Equals($key, $canonical, 'OrdinalIgnoreCase')) {
                    # Canonical entry wins: replace data, absorb aliased entry's
                    # old key + aliases into the canonical's Aliases list.
                    if ($val.Aliases) {
                        foreach ($a in @($val.Aliases)) { if (-not $aliases.Contains($a)) { [void]$aliases.Add($a) } }
                    }
                    if (-not [string]::Equals($existing.Model, $canonical, 'OrdinalIgnoreCase') -and -not $aliases.Contains($existing.Model)) {
                        [void]$aliases.Add($existing.Model)
                    }
                    $val.Model = $canonical
                    $val.Aliases = if ($aliases.Count -gt 0) { $aliases.ToArray() } else { $null }
                    $rekeyed[$canonical] = $val
                }
                else {
                    # $val is aliased-in: keep existing canonical data, just
                    # record this key (+ its aliases) under the canonical's Aliases.
                    if (-not $aliases.Contains($key)) { [void]$aliases.Add($key) }
                    if ($val.Aliases) {
                        foreach ($a in @($val.Aliases)) {
                            if (-not $aliases.Contains($a) -and -not [string]::Equals($a, $canonical, 'OrdinalIgnoreCase')) {
                                [void]$aliases.Add($a)
                            }
                        }
                    }
                    $existing.Aliases = $aliases.ToArray()
                }
            }
            else {
                if (-not [string]::Equals($key, $canonical, 'OrdinalIgnoreCase')) {
                    # Rekey: preserve old key as alias, update Model field.
                    $aliases = [System.Collections.Generic.List[string]]::new()
                    if ($val.Aliases) {
                        foreach ($a in @($val.Aliases)) {
                            if (-not [string]::Equals($a, $canonical, 'OrdinalIgnoreCase')) { [void]$aliases.Add($a) }
                        }
                    }
                    if (-not $aliases.Contains($key)) { [void]$aliases.Add($key) }
                    $val.Aliases = $aliases.ToArray()
                    $val.Model = $canonical
                }
                $rekeyed[$canonical] = $val
            }
        }
        $mergedModels = $rekeyed
    }
}

# ---------------------------------------------------------------------------
# 3. Merge logic
# ---------------------------------------------------------------------------
if ($providerApiQueried) {
    # ---- Provider API is the live-model source of truth ----
    # Explicit provider metadata has priority where exposed. OpenRouter remains
    # the fallback/enrichment source for missing metadata, especially pricing.
    # Unknown streaming support is left unset rather than guessed.
    foreach ($pmId in $providerApiModelNames) {
        # Skip API ids that are aliases of another canonical (avoids duplicate entries).
        if ($apiCanonicalByAlias.ContainsKey($pmId)) { continue }

        $apiAliases = if ($apiAliasesByCanonical.ContainsKey($pmId)) { @($apiAliasesByCanonical[$pmId]) } else { @() }
        $isApiDeprecated = $apiDeprecatedCanonicals.Contains($pmId)

        # When the source declares this API id as an alias, refresh the model
        # that declares it instead of adding the id as a new entry.
        $canonicalId = $pmId
        if ($sourceDeclaredAliases.ContainsKey($pmId) -and
            $mergedModels.Contains($sourceDeclaredAliases[$pmId])) {
            $canonicalId = $sourceDeclaredAliases[$pmId]
        }

        $providerApiModel = $providerApiLookup[$pmId]
        $providerEnrichment = Get-ProviderApiEnrichment $providerApiModel

        if ($mergedModels.Contains($canonicalId)) {
            # Provider metadata has priority for facts the provider API exposes.
            # OpenRouter remains the fallback/enrichment source for facts the
            # provider catalog does not expose (currently pricing in particular).
            $ormRefresh = Resolve-OpenRouterEntry $pmId $apiAliases
            $enrichRefresh = Get-OpenRouterEnrichment -orm $ormRefresh
            $openRouterCapabilities = if ($enrichRefresh) { $enrichRefresh.Capabilities } else { $null }

            $existing = $mergedModels[$canonicalId]
            $fallbackCapabilities = Merge-CapabilityExpressions $existing.Capabilities $openRouterCapabilities
            $mergedCapabilities = Merge-ProviderApiCapabilities $providerApiModel $fallbackCapabilities
            if (-not [string]::IsNullOrWhiteSpace($mergedCapabilities) -and $mergedCapabilities -ne 'AICapability.None') {
                $existing.Capabilities = $mergedCapabilities
            }

            if ($providerEnrichment -and $providerEnrichment.ContextLimit) {
                $existing.ContextLimit = $providerEnrichment.ContextLimit
            }
            elseif ($enrichRefresh -and $enrichRefresh.ContextLimit) {
                $existing.ContextLimit = $enrichRefresh.ContextLimit
            }

            $hasSeededCreated = $existing.Created -and $existing.Created -ne [DateTime]::MinValue
            if (-not $hasSeededCreated) {
                if ($providerEnrichment -and $providerEnrichment.Created) {
                    $existing | Add-Member -NotePropertyName 'Created' -NotePropertyValue $providerEnrichment.Created -Force
                }
                elseif ($enrichRefresh -and $enrichRefresh.Created) {
                    $existing | Add-Member -NotePropertyName 'Created' -NotePropertyValue $enrichRefresh.Created -Force
                }
            }

            if ($providerEnrichment -and $providerEnrichment.SupportsStreaming) {
                $existing | Add-Member -NotePropertyName 'SupportsStreaming' -NotePropertyValue $providerEnrichment.SupportsStreaming -Force
            }

            if ($enrichRefresh -and $enrichRefresh.Pricing) {
                $existingPricing = $existing.Pricing
                $mergedPricing = Merge-Pricing $existingPricing $enrichRefresh.Pricing
                $existing | Add-Member -NotePropertyName 'Pricing' -NotePropertyValue $mergedPricing -Force
            }

            # Update aliases from provider API (additive merge: keep existing
            # aliases, add any new ones from the API) and propagate provider deprecation.
            $currentAliases = [System.Collections.Generic.List[string]]::new()
            if ($existing.Aliases) {
                foreach ($a in @($existing.Aliases)) { [void]$currentAliases.Add($a) }
            }
            foreach ($a in $apiAliases) {
                if (-not $currentAliases.Contains($a)) { [void]$currentAliases.Add($a) }
            }
            # Drop stale aliases that are themselves provider-API canonicals
            # (i.e. listed as a top-level model and NOT registered as our alias).
            # This corrects historical entries where a different dated release
            # was previously folded in as an alias.
            $cleaned = [System.Collections.Generic.List[string]]::new()
            foreach ($a in $currentAliases) {
                $isOtherCanonical = ($providerApiModelNames -contains $a) -and (
                    -not $apiCanonicalByAlias.ContainsKey($a) -or
                    -not [string]::Equals($apiCanonicalByAlias[$a], $canonicalId, 'OrdinalIgnoreCase')
                ) -and -not (
                    $sourceDeclaredAliases.ContainsKey($a) -and
                    [string]::Equals($sourceDeclaredAliases[$a], $canonicalId, 'OrdinalIgnoreCase')
                )
                if (-not $isOtherCanonical) { [void]$cleaned.Add($a) }
            }
            $existing.Aliases = if ($cleaned.Count -gt 0) { $cleaned.ToArray() } else { $null }
            if ($isApiDeprecated) { $existing.Deprecated = 'true' }
            continue
        }

        $ormLookup = Resolve-OpenRouterEntry $pmId $apiAliases
        $enrichment = Get-OpenRouterEnrichment -orm $ormLookup

        $openRouterCapabilities = if ($enrichment) { $enrichment.Capabilities } else { $null }
        $caps = Merge-ProviderApiCapabilities $providerApiModel $openRouterCapabilities

        $deprecated = if ($isApiDeprecated -or ($enrichment -and $enrichment.Deprecated)) { 'true' } else { $null }
        $ctx = if ($providerEnrichment -and $providerEnrichment.ContextLimit) {
            $providerEnrichment.ContextLimit
        } elseif ($enrichment) {
            $enrichment.ContextLimit
        } else {
            $null
        }
        $created = if ($providerEnrichment -and $providerEnrichment.Created) {
            $providerEnrichment.Created
        } elseif ($enrichment) {
            $enrichment.Created
        } else {
            $null
        }

        $mergedModels[$pmId] = [pscustomobject][ordered]@{
            Provider              = $null   # filled by Format-ModelBlock
            Model                 = $pmId
            Capabilities          = $caps
            Verified              = 'false'
            Deprecated            = $deprecated
            SupportsStreaming     = if ($providerEnrichment) { $providerEnrichment.SupportsStreaming } else { $null }
            SupportsPromptCaching = $null
            Rank                  = '50'
            ContextLimit          = $ctx
            Created               = $created
            Pricing               = if ($enrichment) { $enrichment.Pricing } else { $null }
            Aliases               = if ($apiAliases.Count -gt 0) { $apiAliases } else { $null }
            DiscouragedForTools   = if (Test-LiveOrRealtimeModelName $pmId) { @('*') } else { $null }
            CacheKeyStrategy      = $null
        }
    }
}
else {
    # ---- OpenRouter-only mode (legacy behaviour) ----
    # OpenRouter is the source of truth: capabilities and context limits are
    # refreshed for every model and brand-new entries are added.
    foreach ($orm in $openRouterModels) {
        $modelName  = Get-ModelName $orm.id
        $enrichment = Get-OpenRouterEnrichment -orm $orm

        if ($mergedModels.Contains($modelName)) {
            $existing = $mergedModels[$modelName]
            # Only overwrite Capabilities when OpenRouter returned a real value.
            # Preserve hand-curated flags when the API reports None.
            if (-not [string]::IsNullOrWhiteSpace($enrichment.Capabilities) -and $enrichment.Capabilities -ne 'AICapability.None') {
                $existing.Capabilities = if ($Provider -eq 'OpenRouter') {
                    $enrichment.Capabilities
                } else {
                    Merge-CuratedSpeechCapabilities $enrichment.Capabilities $existing.Capabilities
                }
            }
            if ($null -ne $enrichment.ContextLimit) { $existing.ContextLimit = $enrichment.ContextLimit }
            if ($enrichment.Deprecated -or $existing.Deprecated -eq 'true') { $existing.Deprecated = 'true' }
            $hasSeededCreated = $existing.Created -and $existing.Created -ne [DateTime]::MinValue
            if (-not $hasSeededCreated -and $enrichment.Created) { $existing | Add-Member -NotePropertyName 'Created' -NotePropertyValue $enrichment.Created -Force }
            if ($enrichment.Pricing) {
                $mergedPricing = Merge-Pricing $existing.Pricing $enrichment.Pricing
                $existing | Add-Member -NotePropertyName 'Pricing' -NotePropertyValue $mergedPricing -Force
            }
        }
        else {
            $mergedModels[$modelName] = [pscustomobject][ordered]@{
                Provider              = $null
                Model                 = $modelName
                Capabilities          = $enrichment.Capabilities
                Verified              = 'false'
                Deprecated            = if ($enrichment.Deprecated) { 'true' } else { $null }
                SupportsStreaming     = $null
                SupportsPromptCaching = $null
                Rank                  = '50'
                ContextLimit          = $enrichment.ContextLimit
                Created               = $enrichment.Created
                Pricing               = $enrichment.Pricing
                Aliases               = $null
                DiscouragedForTools   = if (Test-LiveOrRealtimeModelName $modelName) { @('*') } else { $null }
                CacheKeyStrategy      = $null
            }
        }
    }
}

# ---------------------------------------------------------------------------
# Merge :batch variant metadata into the base model.
#
# OpenRouter returns :batch variants as separate models. They are not standalone
# chat models; they are used to flag batch support and to capture the discounted
# BatchPricing on the base model. The original :batch slug is kept as an alias.
# ---------------------------------------------------------------------------
foreach ($kvp in $batchVariantsByBase.GetEnumerator()) {
    $baseKey = $kvp.Key
    $batchVariant = $kvp.Value
    if (-not $mergedModels.Contains($baseKey)) { continue }

    $model = $mergedModels[$baseKey]
    $batchEnrichment = Get-OpenRouterEnrichment -orm $batchVariant
    if ($batchEnrichment -and $batchEnrichment.Pricing) {
        $model | Add-Member -NotePropertyName 'BatchPricing' -NotePropertyValue $batchEnrichment.Pricing -Force
    }
    $model | Add-Member -NotePropertyName 'SupportsBatch' -NotePropertyValue 'true' -Force

    $batchAlias = if ($isOpenRouterProvider) { $batchVariant.id } else { $batchVariant.id.Substring($prefix.Length) }
    if (-not [string]::IsNullOrWhiteSpace($batchAlias)) {
        $aliases = [System.Collections.Generic.List[string]]::new()
        if ($model.Aliases) { foreach ($a in @($model.Aliases)) { [void]$aliases.Add($a) } }
        $already = $aliases | Where-Object { [string]::Equals($_, $batchAlias, 'OrdinalIgnoreCase') } | Select-Object -First 1
        if (-not $already) { [void]$aliases.Add($batchAlias) }
        $model.Aliases = $aliases.ToArray()
    }
}

# For the OpenRouter provider, any base model without a :batch variant is
# explicitly not batch-compatible. Other providers leave SupportsBatch as null
# (unknown/try) unless a :batch variant was found above.
if ($isOpenRouterProvider) {
    foreach ($m in $mergedModels.Values) {
        if ($m.SupportsBatch -ne 'true') {
            $m | Add-Member -NotePropertyName 'SupportsBatch' -NotePropertyValue 'false' -Force
        }
    }
}

# ---------------------------------------------------------------------------
# Normalize Aliases: remove self-references and duplicates (case-insensitive).
# ---------------------------------------------------------------------------
foreach ($m in $mergedModels.Values) {
    if (-not $m.Aliases) { continue }
    $seen = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
    $clean = [System.Collections.Generic.List[string]]::new()
    foreach ($a in @($m.Aliases)) {
        if ([string]::IsNullOrWhiteSpace($a)) { continue }
        if ([string]::Equals($a, $m.Model, 'OrdinalIgnoreCase')) { continue }
        if ($seen.Add($a)) { [void]$clean.Add($a) }
    }
    $m.Aliases = if ($clean.Count -gt 0) { $clean.ToArray() } else { $null }
}

# ---------------------------------------------------------------------------
# Official provider pricing overlay.
#
# Owner decision (2026-12-14): official provider pricing has priority over
# OpenRouter aggregator pricing for the native providers. OpenRouter remains
# the fallback/enrichment source for kinds and models the official source does
# not cover. Batch pricing comes from the provider's own batch rates/tabs or
# the documented batch discount — standard pricing is never derived from
# :batch/:tee variants. Models the provider offers only free of charge (e.g.
# Google Gemma) carry explicit zero rates.
# ---------------------------------------------------------------------------
if ($Provider -in @('OpenAI', 'Gemini', 'Anthropic', 'DeepSeek', 'MistralAI')) {
    $officialPricing = @{}
    try {
        $officialPricing = Get-OfficialProviderPricing -Provider $Provider -ModelIds @($mergedModels.Keys)
    }
    catch {
        Write-Host "[$Provider] WARNING: official pricing retrieval failed ($($_.Exception.Message)) — OpenRouter fallback pricing applies."
    }

    if ($officialPricing.Count -gt 0) {
        $appliedOfficial = 0
        foreach ($m in $mergedModels.Values) {
            # Match the official entry by canonical id first, then aliases
            # (dot/hyphen tolerant, matching the OpenRouter cross-reference style).
            $off = $null
            $matchKeys = [System.Collections.Generic.List[string]]::new()
            [void]$matchKeys.Add(([string]$m.Model).ToLowerInvariant())
            [void]$matchKeys.Add((Get-NormalizedModelName ([string]$m.Model)).ToLowerInvariant())
            foreach ($a in @($m.Aliases)) {
                if ([string]::IsNullOrWhiteSpace($a)) { continue }
                $aliasBase = ([string]$a) -replace ':batch$', ''
                [void]$matchKeys.Add($aliasBase.ToLowerInvariant())
                [void]$matchKeys.Add((Get-NormalizedModelName $aliasBase).ToLowerInvariant())
            }
            foreach ($mk in $matchKeys) {
                if ($officialPricing.ContainsKey($mk)) { $off = $officialPricing[$mk]; break }
            }
            if ($null -eq $off -or $null -eq $off.Std) { continue }

            # Official entries win per (kind, unit); OpenRouter-derived kinds the
            # official source does not cover (audio, image token rates, tools) survive.
            $mergedOfficial = Merge-Pricing $m.Pricing $off.Std
            $m | Add-Member -NotePropertyName 'Pricing' -NotePropertyValue $mergedOfficial -Force

            if ($off.Batch) {
                $mergedOfficialBatch = Merge-Pricing $m.BatchPricing $off.Batch
                $m | Add-Member -NotePropertyName 'BatchPricing' -NotePropertyValue $mergedOfficialBatch -Force
                $m | Add-Member -NotePropertyName 'SupportsBatch' -NotePropertyValue 'true' -Force
            }
            $appliedOfficial++
        }
        Write-Host "[$Provider] Official provider pricing applied to $appliedOfficial model(s) (OpenRouter fallback for the rest)."
    }
}

# ---------------------------------------------------------------------------
# Gemini context-caching suppression.
#
# Google documents context caching as unsupported for Gemini image-generation
# models, yet the OpenRouter catalog still exposes generic input_cache_read /
# input_cache_write pricing fields for them, which the enrichment merge imports
# verbatim into both standard and batch pricing. The official Gemini pricing
# page is per-model exhaustive for paid features: when a model's section parses
# to a non-empty standard price list without any cache rate entries, caching is
# not a paid feature of that model. Use that evidence to strip the aggregator-
# invented cache pricing kinds so generated seeds stop contradicting the
# documented caching boundary (regression: GeminiImageModelPricingTests).
# Models whose official section does carry cache rates keep them untouched.
# ---------------------------------------------------------------------------
$geminiFamilyModels = @($mergedModels.Values | Where-Object { ([string]$_.Model) -match '^(google/)?gemini-' })
if ($geminiFamilyModels.Count -gt 0) {
    $geminiCacheEvidence = $null
    if ($Provider -eq 'Gemini' -and $officialPricing -and $officialPricing.Count -gt 0) {
        # Already fetched for the official pricing overlay above.
        $geminiCacheEvidence = $officialPricing
    }
    else {
        try {
            $geminiEvidenceIds = @($geminiFamilyModels | ForEach-Object { (([string]$_.Model) -replace '^google/', '') })
            $geminiCacheEvidence = Get-OfficialProviderPricing -Provider 'Gemini' -ModelIds $geminiEvidenceIds
        }
        catch {
            Write-Host "[$Provider] WARNING: Gemini official pricing evidence unavailable ($($_.Exception.Message)) — cache pricing left untouched."
            $geminiCacheEvidence = @{}
        }
    }

    $cacheKinds = @('cache_read', 'cache_write', 'audio_cache_read')
    $suppressedCache = 0
    foreach ($m in $geminiFamilyModels) {
        $baseId = (([string]$m.Model) -replace '^google/', '').ToLowerInvariant()
        $off = $null
        $evidenceKeys = [System.Collections.Generic.List[string]]::new()
        [void]$evidenceKeys.Add($baseId)
        [void]$evidenceKeys.Add((Get-NormalizedModelName $baseId).ToLowerInvariant())
        foreach ($a in @($m.Aliases)) {
            if ([string]::IsNullOrWhiteSpace($a)) { continue }
            $aliasBase = (([string]$a) -replace '^google/', '') -replace ':batch$', ''
            [void]$evidenceKeys.Add($aliasBase.ToLowerInvariant())
            [void]$evidenceKeys.Add((Get-NormalizedModelName $aliasBase).ToLowerInvariant())
        }
        foreach ($ek in $evidenceKeys) {
            if ($geminiCacheEvidence.ContainsKey($ek)) { $off = $geminiCacheEvidence[$ek]; break }
        }
        if ($null -eq $off -or $null -eq $off.Std) { continue }

        $officialEntries = @($off.Std.Entries)
        if ($officialEntries.Count -eq 0) { continue }
        $officialHasCache = $false
        foreach ($e in $officialEntries) {
            if ($cacheKinds -contains $e.Kind) { $officialHasCache = $true; break }
        }
        if ($officialHasCache) { continue }

        $stripped = $false
        if ($null -ne $m.Pricing) {
            $clean = Remove-CachePricingEntries $m.Pricing
            if (-not [object]::ReferenceEquals($clean, $m.Pricing)) {
                $m | Add-Member -NotePropertyName 'Pricing' -NotePropertyValue $clean -Force
                $stripped = $true
            }
        }
        if ($m.PSObject.Properties['BatchPricing'] -and $null -ne $m.BatchPricing) {
            $cleanBatch = Remove-CachePricingEntries $m.BatchPricing
            if (-not [object]::ReferenceEquals($cleanBatch, $m.BatchPricing)) {
                $m | Add-Member -NotePropertyName 'BatchPricing' -NotePropertyValue $cleanBatch -Force
                $stripped = $true
            }
        }
        if ($stripped) { $suppressedCache++ }
    }
    if ($suppressedCache -gt 0) {
        Write-Host "[$Provider] Stripped unsupported cache pricing from $suppressedCache Gemini model(s) per official pricing evidence."
    }
}

# ---------------------------------------------------------------------------
# Default discouragement for live / realtime models.
#
# Models that are designed for realtime or live interaction are not suitable
# as default choices for any tool, so mark them as discouraged by default.
# ---------------------------------------------------------------------------
foreach ($m in $mergedModels.Values) {
    if (Test-LiveOrRealtimeModelName $m.Model) {
        if (-not $m.DiscouragedForTools -or $m.DiscouragedForTools.Count -eq 0) {
            $m.DiscouragedForTools = @('*')
        }
    }
}

# ---------------------------------------------------------------------------
# Official provider documentation capability overlay.
#
# Provider catalog APIs prove that these models exist, but some catalogs do not
# expose modalities or feature switches in machine-readable form. Before falling
# back to sibling inference or leaving a model pending, use the provider's own
# per-model documentation as direct evidence. This overlay only completes
# capability-pending models; it does not overwrite richer curated/OpenRouter
# capability expressions.
# ---------------------------------------------------------------------------
if ($Provider -in @('OpenAI', 'Gemini') -and -not $ValidateOnly) {
    $capabilityPending = @($mergedModels.Values | Where-Object {
        $_.Deprecated -ne 'true' -and (
            [string]::IsNullOrWhiteSpace($_.Capabilities) -or
            $_.Capabilities -eq 'AICapability.None' -or
            $_.RawBlock -match '//\s*TODO:\s*retrieve capabilities')
    })

    if ($capabilityPending.Count -gt 0) {
        try {
            $officialCapabilities = Get-OfficialProviderCapabilities -Provider $Provider -ModelIds @($capabilityPending | ForEach-Object { [string]$_.Model }) -ProviderApiLookup $providerApiLookup
        }
        catch {
            Write-Host "[$Provider] WARNING: official capability documentation retrieval failed ($($_.Exception.Message)) — pending validation remains authoritative."
            $officialCapabilities = @{}
        }

        $appliedOfficialCapabilities = 0
        foreach ($m in $capabilityPending) {
            $official = $officialCapabilities[([string]$m.Model).ToLowerInvariant()]
            if ($null -eq $official -or [string]::IsNullOrWhiteSpace($official.Capabilities)) { continue }

            $m.Capabilities = $official.Capabilities
            if ($official.SupportsStreaming -and [string]::IsNullOrWhiteSpace([string]$m.SupportsStreaming)) {
                $m.SupportsStreaming = $official.SupportsStreaming
            }
            if ($official.SupportsBatch) {
                $m | Add-Member -NotePropertyName 'SupportsBatch' -NotePropertyValue $official.SupportsBatch -Force
            }
            if ($official.DiscouragedForTools -and $official.DiscouragedForTools -contains '*') {
                $tools = [System.Collections.Generic.List[string]]::new()
                foreach ($tool in @($m.DiscouragedForTools)) {
                    if (-not [string]::IsNullOrWhiteSpace([string]$tool) -and -not $tools.Contains([string]$tool)) { [void]$tools.Add([string]$tool) }
                }
                if (-not $tools.Contains('*')) { [void]$tools.Add('*') }
                $m.DiscouragedForTools = $tools.ToArray()
            }
            $appliedOfficialCapabilities++
        }

        if ($appliedOfficialCapabilities -gt 0) {
            Write-Host "[$Provider] Official provider documentation completed capabilities for $appliedOfficialCapabilities model(s)."
        }
    }
}

# ---------------------------------------------------------------------------
# Sibling capability inheritance.
#
# Different dated releases that share a baseKey (e.g. gpt-4o-mini-transcribe-
# 2025-03-20 vs gpt-4o-mini-transcribe-2025-12-15) are distinct models, but
# OpenRouter only documents the bare alias. Older/peripheral dated entries
# therefore land with Capabilities = AICapability.None. Inherit caps and
# context from a sibling that has real data.
# ---------------------------------------------------------------------------
if ($ProviderAliasSuffix.ContainsKey($Provider) -and $ProviderAliasSuffix[$Provider]) {
    $suffixRxInherit = [regex]::new($ProviderAliasSuffix[$Provider])

    $byBase = @{}
    foreach ($m in $mergedModels.Values) {
        $bk = $suffixRxInherit.Replace($m.Model, '')
        if (-not $byBase.ContainsKey($bk)) {
            $byBase[$bk] = [System.Collections.Generic.List[object]]::new()
        }
        [void]$byBase[$bk].Add($m)
    }

    foreach ($kvp in $byBase.GetEnumerator()) {
        $siblings = $kvp.Value
        if ($siblings.Count -le 1) { continue }

        # Donor: any sibling with real (non-None/non-empty) capabilities.
        $donor = $siblings | Where-Object {
            -not [string]::IsNullOrWhiteSpace($_.Capabilities) -and
            $_.Capabilities -ne 'AICapability.None'
        } | Select-Object -First 1
        if (-not $donor) { continue }

        foreach ($m in $siblings) {
            if ([System.Object]::ReferenceEquals($m, $donor)) { continue }
            if ([string]::IsNullOrWhiteSpace($m.Capabilities) -or $m.Capabilities -eq 'AICapability.None') {
                $m.Capabilities = $donor.Capabilities
            }
            if ($null -eq $m.ContextLimit -and $null -ne $donor.ContextLimit) {
                $m.ContextLimit = $donor.ContextLimit
            }
            if ([string]::IsNullOrWhiteSpace($m.SupportsStreaming) -and -not [string]::IsNullOrWhiteSpace($donor.SupportsStreaming)) {
                $m.SupportsStreaming = $donor.SupportsStreaming
            }
        }
    }
}

# ---------------------------------------------------------------------------
# OpenAI healthcare-variant metadata inheritance.
#
# OpenAI exposes specialized `-healthcare` ids through the model catalog, but
# neither OpenRouter nor the public per-model documentation describes them.
# Existing seeds treat them as the corresponding base model with equivalent
# request capabilities/context/standard pricing and no batch support unless
# direct batch evidence appears for the healthcare id itself.
# ---------------------------------------------------------------------------
if ($Provider -eq 'OpenAI') {
    foreach ($m in @($mergedModels.Values)) {
        if ([string]::IsNullOrWhiteSpace($m.Model) -or $m.Model -notmatch '-healthcare$') { continue }

        $baseModelId = [string]$m.Model -replace '-healthcare$', ''
        if (-not $mergedModels.Contains($baseModelId)) { continue }
        $donor = $mergedModels[$baseModelId]
        if ([System.Object]::ReferenceEquals($m, $donor)) { continue }

        if ([string]::IsNullOrWhiteSpace($m.Capabilities) -or $m.Capabilities -eq 'AICapability.None') {
            $m.Capabilities = $donor.Capabilities
        }
        if ($null -eq $m.ContextLimit -and $null -ne $donor.ContextLimit) {
            $m.ContextLimit = $donor.ContextLimit
        }
        if ([string]::IsNullOrWhiteSpace($m.SupportsStreaming) -and -not [string]::IsNullOrWhiteSpace($donor.SupportsStreaming)) {
            $m.SupportsStreaming = $donor.SupportsStreaming
        }
        if ($null -eq $m.Pricing -and $null -ne $donor.Pricing) {
            $m | Add-Member -NotePropertyName 'Pricing' -NotePropertyValue $donor.Pricing -Force
        }

        if ($m.SupportsBatch -ne 'true') {
            $m | Add-Member -NotePropertyName 'SupportsBatch' -NotePropertyValue 'false' -Force
            if ($m.PSObject.Properties['BatchPricing']) {
                $m.PSObject.Properties.Remove('BatchPricing')
            }
        }
    }
}

# ---------------------------------------------------------------------------
# Mark models that no longer appear in the authoritative source as deprecated.
# Authoritative = provider API when queried, otherwise OpenRouter.
#
# For OpenRouter provider specifically:
# - OpenRouter API is both source of truth AND authoritative source.
# - Models present in OpenRouterProviderModels.cs but missing from current OpenRouter catalogue are marked Deprecated = true
# - This ensures OpenRouter models are deprecated when removed from OpenRouter's available models list
# ---------------------------------------------------------------------------
if ($providerApiQueried) {
    $apiModelNames = $providerApiModelNames
}
else {
    $apiModelNames = [System.Collections.Generic.HashSet[string]]::new(
        [string[]]@($openRouterModels | ForEach-Object { Get-ModelName $_.id }),
        [System.StringComparer]::OrdinalIgnoreCase)
}

foreach ($kvp in $mergedModels.GetEnumerator()) {
    if (-not $apiModelNames.Contains($kvp.Key)) {
        # The canonical name may legitimately be absent from the API when the
        # source file declares the API's id as an alias instead (e.g. canonical
        # "claude-opus-5-5" served by alias id "claude-opus-5.5"). The model is
        # still live unless the API has remapped that id to another model.
        $stillListed = $false
        foreach ($a in @($kvp.Value.Aliases)) {
            if ($apiModelNames.Contains($a) -and
                $sourceDeclaredAliases.ContainsKey($a) -and
                [string]::Equals($sourceDeclaredAliases[$a], $kvp.Key, 'OrdinalIgnoreCase') -and
                (-not $apiCanonicalByAlias.ContainsKey($a) -or
                 [string]::Equals($apiCanonicalByAlias[$a], $a, 'OrdinalIgnoreCase') -or
                 [string]::Equals($apiCanonicalByAlias[$a], $kvp.Key, 'OrdinalIgnoreCase'))) {
                $stillListed = $true
                break
            }
        }
        if (-not $stillListed) { $kvp.Value.Deprecated = 'true' }
    }
}

# ---------------------------------------------------------------------------
# OpenAI official lifecycle overlay.
#
# OpenAI's catalog API can still list models whose retirement has already been
# announced or whose shutdown date has passed. Overlay the official deprecation
# schedule after availability-based deprecation so those models do not remain
# eligible for automatic selection.
# ---------------------------------------------------------------------------
if ($Provider -eq 'OpenAI' -and -not $ValidateOnly) {
    try {
        $lifecycleMarkdown = Invoke-RestMethod -Uri $OpenAILifecycleUrl -Headers @{ Accept = 'text/markdown' } -Method GET -TimeoutSec 60
        $lifecycleRows = ConvertFrom-OpenAILifecycleMarkdown ([string]$lifecycleMarkdown)
        if ($lifecycleRows.Count -eq 0) {
            Write-Host "[$Provider] WARNING: OpenAI official lifecycle page returned no parseable rows; availability-based deprecation only applies."
        }
        else {
            foreach ($model in $mergedModels.Values) {
                $lifecycleRow = Resolve-OpenAILifecycleRow $model $lifecycleRows
                if ($null -ne $lifecycleRow -and (Test-OpenAILifecycleDeprecated $lifecycleRow)) {
                    $model.Deprecated = 'true'
                }
            }
        }
    }
    catch {
        Write-Host "[$Provider] WARNING: OpenAI official lifecycle retrieval failed ($($_.Exception.Message)); availability-based deprecation only applies."
    }
}

# ---------------------------------------------------------------------------
# Gemini official lifecycle overlay.
#
# Google's catalog API can still list models whose endpoints are deprecated,
# shut down, or transparently rerouted. Overlay the official deprecation schedule
# after availability-based deprecation so those models do not remain eligible
# for automatic selection.
# ---------------------------------------------------------------------------
if ($Provider -eq 'Gemini' -and -not $ValidateOnly) {
    try {
        $lifecycleMarkdown = Invoke-RestMethod -Uri $GeminiLifecycleUrl -Headers @{ Accept = 'text/markdown' } -Method GET -TimeoutSec 60
        $lifecycleRows = ConvertFrom-GeminiLifecycleMarkdown ([string]$lifecycleMarkdown)
        if ($lifecycleRows.Count -eq 0) {
            Write-Host "[$Provider] WARNING: Gemini official lifecycle page returned no parseable rows; availability-based deprecation only applies."
        }
        else {
            foreach ($model in $mergedModels.Values) {
                $lifecycleRow = Resolve-GeminiLifecycleRow $model $lifecycleRows
                if ($null -eq $lifecycleRow) { continue }

                if ($null -ne $lifecycleRow.ReleaseDate -and
                    (-not ($model.Created -is [DateTime]) -or $model.Created.Date -ne $lifecycleRow.ReleaseDate.Date)) {
                    $model | Add-Member -NotePropertyName 'Created' -NotePropertyValue $lifecycleRow.ReleaseDate -Force
                }

                if (Test-GeminiLifecycleDeprecated $lifecycleRow) {
                    $model.Deprecated = 'true'
                }
            }
        }
    }
    catch {
        Write-Host "[$Provider] WARNING: Gemini official lifecycle retrieval failed ($($_.Exception.Message)); availability-based deprecation only applies."
    }
}

foreach ($key in @($mergedModels.Keys)) {
    if (Test-RealtimeModelName $key) {
        [void]$mergedModels.Remove($key)
    }
}

# ---------------------------------------------------------------------------
# Reassign generic alias (bare baseKey) to latest non-deprecated family member
# ---------------------------------------------------------------------------
if ($ProviderAliasSuffix.ContainsKey($Provider) -and $ProviderAliasSuffix[$Provider]) {
    $suffixRxAlias = [regex]::new($ProviderAliasSuffix[$Provider])
    $byBaseAlias = @{}
    foreach ($m in $mergedModels.Values) {
        $bk = $suffixRxAlias.Replace($m.Model, '')
        if (-not $byBaseAlias.ContainsKey($bk)) {
            $byBaseAlias[$bk] = [System.Collections.Generic.List[object]]::new()
        }
        [void]$byBaseAlias[$bk].Add($m)
    }

    foreach ($kvp in $byBaseAlias.GetEnumerator()) {
        $siblings = @($kvp.Value)
        $baseKey = $kvp.Key

        # Skip if the only member is the bare baseKey itself (no dated variant present)
        if ($siblings.Count -eq 1 -and [string]::Equals($siblings[0].Model, $baseKey, 'OrdinalIgnoreCase')) { continue }

        # Latest non-deprecated: sort by model-ID date string first (most reliable),
        # then by OpenRouter epoch as tiebreaker (Created not yet computed at this stage).
        $dateRxSort  = [regex]::new('-(\d{8}|\d{4}-\d{2}-\d{2})$')
        $getDateKey  = { param($m)
            $dm = $dateRxSort.Match($m.Model)
            if ($dm.Success) { $dm.Groups[1].Value } else { '' }
        }
        $getCreatedEpoch = { param($m)
            $orm = Resolve-OpenRouterEntry $m.Model $m.Aliases
            if ($orm -and $orm.created) { [long]$orm.created } else { [long]0 }
        }

        $candidates = $siblings |
            Where-Object { $_.Deprecated -ne 'true' } |
            Sort-Object -Property @(
                @{ Expression = { & $getDateKey $_ };  Descending = $true }
                @{ Expression = { & $getCreatedEpoch $_ }; Descending = $true }
            )

        # Winner = most recent non-deprecated; fallback = most recent deprecated
        $winner = if ($candidates) {
            $candidates | Select-Object -First 1
        } else {
            $siblings | Sort-Object -Property @(
                @{ Expression = { & $getDateKey $_ };  Descending = $true }
                @{ Expression = { & $getCreatedEpoch $_ }; Descending = $true }
            ) | Select-Object -First 1
        }

        # Implied rolling aliases for this family
        $impliedAliases = @($baseKey, "$baseKey-latest")

        foreach ($m in $siblings) {
            $current = [System.Collections.Generic.List[string]]::new()
            if ($m.Aliases) { foreach ($a in @($m.Aliases)) { [void]$current.Add($a) } }

            foreach ($implied in $impliedAliases) {
                # Never add an alias that is identical to the model name itself
                if ([string]::Equals($implied, $m.Model, 'OrdinalIgnoreCase')) { continue }

                # Rolling aliases do not always point at the newest dated snapshot
                # (for example, OpenAI documents gpt-4o as defaulting to
                # gpt-4o-2024-08-06 even though a newer dated snapshot exists).
                # A maintainer-declared alias in the seed is stronger evidence
                # than the recency heuristic when its owner is still present.
                $aliasTarget = $winner
                if ($sourceDeclaredAliases.ContainsKey($implied)) {
                    $declaredOwner = [string]$sourceDeclaredAliases[$implied]
                    $declaredSibling = @($siblings | Where-Object {
                        [string]::Equals($_.Model, $declaredOwner, 'OrdinalIgnoreCase') -or
                        [string]::Equals((Get-LogicalModelKey $_.Model), (Get-LogicalModelKey $declaredOwner), 'OrdinalIgnoreCase')
                    } | Select-Object -First 1)
                    if ($declaredSibling.Count -gt 0) { $aliasTarget = $declaredSibling[0] }
                }

                $hasImplied = $current | Where-Object { [string]::Equals($_, $implied, 'OrdinalIgnoreCase') }
                if ([System.Object]::ReferenceEquals($m, $aliasTarget)) {
                    if (-not $hasImplied) { [void]$current.Add($implied) }
                } else {
                    if ($hasImplied) {
                        $current = [System.Collections.Generic.List[string]](
                            $current | Where-Object { -not [string]::Equals($_, $implied, 'OrdinalIgnoreCase') }
                        )
                    }
                }
            }

            $m.Aliases = if ($current.Count -gt 0) { $current.ToArray() } else { $null }
        }
    }
}

# ---------------------------------------------------------------------------
# Compute sorting keys for every merged model. Sorting keys are derived from
# the best available metadata but must not overwrite the seeded Created fact:
# provider/manual Created values have priority over OpenRouter sorting hints.
# ---------------------------------------------------------------------------
foreach ($m in $mergedModels.Values) {
    $orm = Resolve-OpenRouterEntry $m.Model $m.Aliases
    $sortCreated = if ($m.Created) { $m.Created } else { [DateTime]::MinValue }

    if ($orm) {
        if (-not $sortCreated -or $sortCreated -eq [DateTime]::MinValue) {
            if ($orm.created) {
                $sortCreated = [DateTimeOffset]::FromUnixTimeSeconds([long]$orm.created).DateTime
            }
        }

        # Output pricing: sum of applicable output prices (completion, image, audio_output)
        $prices = [System.Collections.Generic.List[decimal]]::new()
        if ($orm.pricing.completion) { $prices.Add([decimal]$orm.pricing.completion) }

        $imgPrice = if ($null -ne $orm.pricing.image_output) { $orm.pricing.image_output }
                    elseif ($null -ne $orm.pricing.image) { $orm.pricing.image }
                    else { $null }
        if ($null -ne $imgPrice) { $prices.Add([decimal]$imgPrice) }

        $audioPrice = if ($null -ne $orm.pricing.audio_output) { $orm.pricing.audio_output }
                      elseif ($null -ne $orm.pricing.audio) { $orm.pricing.audio }
                      else { $null }
        if ($null -ne $audioPrice) { $prices.Add([decimal]$audioPrice) }

        if ($null -ne $orm.pricing.video_output) { $prices.Add([decimal]$orm.pricing.video_output) }

        $sumPrice = if ($prices.Count -gt 0) { ($prices | Measure-Object -Sum).Sum } else { [decimal]::MaxValue }
        $m | Add-Member -NotePropertyName 'OutputPrice' -NotePropertyValue $sumPrice -Force
    }
    else {
        $m | Add-Member -NotePropertyName 'OutputPrice' -NotePropertyValue ([decimal]::MaxValue) -Force
    }

    $m | Add-Member -NotePropertyName 'SortCreated' -NotePropertyValue $sortCreated -Force
}

# ---------------------------------------------------------------------------
# 4. Diff for reporting
# ---------------------------------------------------------------------------
$allModelNames = $mergedModels.Keys | Sort-Object
$apiModelNamesList = $apiModelNames | Sort-Object
$sourceModelNamesList = $existingModels.Keys | Sort-Object

# A model is considered already known when its canonical id OR any of its
# aliases was present in the source file before this run. Comparing against
# the raw provider-API id list would mis-flag alias ids (e.g. the rolling
# "gpt-5-pro" alias of "gpt-5-pro-2025-10-06") as brand-new models, because
# aliases are folded into a canonical entry's Aliases list rather than added
# as standalone entries. Diffing on canonical entries keeps the report in
# sync with what is actually written to the source file.
$sourceModelSet = [System.Collections.Generic.HashSet[string]]::new(
    [string[]]$sourceModelNamesList,
    [System.StringComparer]::OrdinalIgnoreCase)

function Test-KnownInSource($model) {
    if ($sourceModelSet.Contains([string]$model.Model)) { return $true }
    if ($model.Aliases) {
        foreach ($alias in @($model.Aliases)) {
            if (-not [string]::IsNullOrWhiteSpace($alias) -and $sourceModelSet.Contains([string]$alias)) {
                return $true
            }
        }
    }
    return $false
}

function Test-SourceDeprecated($model) {
    if ($sourceDeprecatedSet.Contains([string]$model.Model)) { return $true }
    if ($model.Aliases) {
        foreach ($alias in @($model.Aliases)) {
            if (-not [string]::IsNullOrWhiteSpace($alias) -and $sourceDeprecatedSet.Contains([string]$alias)) {
                return $true
            }
        }
    }
    return $false
}



$newModels        = @($mergedModels.Values | Where-Object { -not (Test-KnownInSource $_) } | ForEach-Object { $_.Model } | Sort-Object)
# Only report a model as "deprecated" when it was not already deprecated in the source.
# Previously-deprecated models are treated as unchanged for the PR summary and details table.
$deprecatedModels = @($mergedModels.Values | Where-Object { (Test-KnownInSource $_) -and $_.Deprecated -eq 'true' -and -not (Test-SourceDeprecated $_) } | ForEach-Object { $_.Model } | Sort-Object)
$unchangedModels  = @($mergedModels.Values | Where-Object { (Test-KnownInSource $_) -and -not ($_.Deprecated -eq 'true' -and -not (Test-SourceDeprecated $_)) } | ForEach-Object { $_.Model } | Sort-Object)

# ---------------------------------------------------------------------------
# Invalid composite default sanitation.
#
# Curated Default flags are preserved across scans by design, but a composite
# default is only meaningful while the model's capabilities satisfy the
# composite input/output pair (see $CompositeDefaultCapabilities). When a
# capability refresh changes the modality set — or a legacy seed carries an
# inconsistent hand curation — preserving the stale default reproduces the
# same validation error on every scan and the seed can never self-heal. Drop
# the inconsistent composite flags before validation instead: the entry keeps
# the rest of its curation and validation starts from a consistent state.
# ---------------------------------------------------------------------------
$droppedInvalidDefaults = [System.Collections.Generic.List[string]]::new()
foreach ($m in $mergedModels.Values) {
    if ([string]::IsNullOrWhiteSpace($m.Default) -or $m.Default -eq 'AICapability.None') { continue }
    if ([string]::IsNullOrWhiteSpace($m.Capabilities) -or $m.Capabilities -eq 'AICapability.None') { continue }

    $defaultFlags = @($m.Default -split '\s*\|\s*' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    $keptFlags = [System.Collections.Generic.List[string]]::new()
    $droppedAny = $false
    foreach ($flag in $defaultFlags) {
        $flagName = $flag -replace '^AICapability\.', ''
        if ($CompositeDefaultCapabilities.Contains($flagName) -and
            -not (Test-CapabilityExpressionHasAll $m.Capabilities $CompositeDefaultCapabilities[$flagName])) {
            $droppedAny = $true
            [void]$droppedInvalidDefaults.Add("$($m.Model) : $flagName")
            continue
        }
        [void]$keptFlags.Add($flag)
    }
    if ($droppedAny) {
        $m.Default = if ($keptFlags.Count -gt 0) { $keptFlags -join ' | ' } else { $null }
    }
}
if ($droppedInvalidDefaults.Count -gt 0) {
    Write-Host "[$Provider] Dropped $($droppedInvalidDefaults.Count) invalid composite default(s) inconsistent with model capabilities: $($droppedInvalidDefaults -join '; ')"
}

$validation = Test-ProviderModelValidation @($mergedModels.Values) @($newModels)

# ---------------------------------------------------------------------------
# 5. Optional file update
# ---------------------------------------------------------------------------
$fileUpdated = $false
if ($UpdateFile) {
    # Compute term index (Q1=most recent 3 months, Q2=3-6 months, ..., Q8=18-24 months).
    $now = Get-Date
    $termStart = for ($i = 0; $i -le 8; $i++) { $now.AddMonths(-3 * $i) }

    function Get-TermIndex($created) {
        if (-not $created -or $created -eq [DateTime]::MinValue) { return 99 }
        for ($i = 1; $i -le 8; $i++) {
            if ($created -ge $termStart[$i]) { return $i }
        }
        return 99
    }

    foreach ($m in $mergedModels.Values) {
        $m | Add-Member -NotePropertyName 'TermIndex' -NotePropertyValue (Get-TermIndex $m.SortCreated) -Force
    }

    # Sort by: deprecated first, then term (most recent first), then verified first, then output price (cheapest first), then created date (newest first), then name
    $sorted = $mergedModels.Values | Sort-Object -Property @(
        @{ Expression = { if ($_.Deprecated -eq 'true') { 1 } else { 0 } }; Ascending = $true }
        @{ Expression = { $_.TermIndex }; Ascending = $true }
        @{ Expression = { if ($_.Verified -eq 'true') { 0 } else { 1 } }; Ascending = $true }
        @{ Expression = { $_.OutputPrice }; Ascending = $true }
        @{ Expression = { $_.SortCreated }; Descending = $true }
        @{ Expression = { $_.Model }; Ascending = $true }
    )

    # Assign ranks: non-deprecated models get descending ranks starting at 10000, in steps of 5
    $nonDeprecated = $sorted | Where-Object { $_.Deprecated -ne 'true' }
    for ($i = 0; $i -lt $nonDeprecated.Count; $i++) {
        $nonDeprecated[$i].Rank = (10000 - ($i * 5)).ToString()
    }

    # Deprecated models get low ranks starting at 0, in steps of 5
    $deprecated = $sorted | Where-Object { $_.Deprecated -eq 'true' }
    for ($i = 0; $i -lt $deprecated.Count; $i++) {
        $deprecated[$i].Rank = (0 - ($i * 5)).ToString()
    }

    function Get-SectionComment($model) {
        if ($model.Deprecated -eq 'true') { return '// Deprecated models' }

        $ci  = [System.Globalization.CultureInfo]::GetCultureInfo('en-US')
        $fmt = 'MMMM yyyy'
        switch ($model.TermIndex) {
            1       { return "// Released between $($now.AddMonths(-3).ToString($fmt, $ci)) and $($now.ToString($fmt, $ci))" }
            2       { return "// Released between $($now.AddMonths(-6).ToString($fmt, $ci)) and $($now.AddMonths(-3).ToString($fmt, $ci))" }
            3       { return "// Released between $($now.AddMonths(-9).ToString($fmt, $ci)) and $($now.AddMonths(-6).ToString($fmt, $ci))" }
            4       { return "// Released between $($now.AddMonths(-12).ToString($fmt, $ci)) and $($now.AddMonths(-9).ToString($fmt, $ci))" }
            5       { return "// Released between $($now.AddMonths(-15).ToString($fmt, $ci)) and $($now.AddMonths(-12).ToString($fmt, $ci))" }
            6       { return "// Released between $($now.AddMonths(-18).ToString($fmt, $ci)) and $($now.AddMonths(-15).ToString($fmt, $ci))" }
            7       { return "// Released between $($now.AddMonths(-21).ToString($fmt, $ci)) and $($now.AddMonths(-18).ToString($fmt, $ci))" }
            8       { return "// Released between $($now.AddMonths(-24).ToString($fmt, $ci)) and $($now.AddMonths(-21).ToString($fmt, $ci))" }
            default { return "// Released before $($now.AddMonths(-24).ToString($fmt, $ci)) or unknown release date" }
        }
    }

    $newBlocks = [System.Collections.Generic.List[string]]::new()
    $currentSection = $null
    foreach ($m in $sorted) {
        $section = Get-SectionComment $m
        if ($section -ne $currentSection) {
            if ($newBlocks.Count -gt 0) {
                $newBlocks.Add('')
            }
            $newBlocks.Add("                $section")
            $currentSection = $section
        }
        $newBlocks.Add((Format-ModelBlock -model $m -providerVar $providerVar))
    }

    # Remove the trailing comma from the last block so the list initializer ends
    # with "};" instead of "},\r\n};" – avoids brace-scanner mismatches on re-runs.
    if ($newBlocks.Count -gt 0) {
        $last = $newBlocks[$newBlocks.Count - 1]
        $newBlocks[$newBlocks.Count - 1] = $last -replace ',\s*$', ''
    }

    $newListContent = ($newBlocks -join "`r`n`r`n")
    $newFileContent = $beforeList + $newListContent + "`r`n            };" + $afterList

    # The regenerated `// Released between ...` section headers embed the current
    # month, so a rewrite can differ from the file on disk only in comments even
    # when no model data changed. Committing that drift opens pull requests whose
    # entire diff is comment churn (e.g. PR #918). Compare old and new content
    # with comment-only and blank lines stripped; when nothing else changed,
    # leave the file untouched so downstream steps see a clean working tree and
    # skip PR creation. Inline trailing comments (e.g. `// TODO: retrieve
    # capabilities`) stay attached to their code line and still count as changes.
    $oldMeaningful = @($sourceContent  -split "`r?`n" | Where-Object { $_ -notmatch '^\s*(//.*)?$' }) -join "`n"
    $newMeaningful = @($newFileContent -split "`r?`n" | Where-Object { $_ -notmatch '^\s*(//.*)?$' }) -join "`n"

    if ([string]::Equals($newFileContent, $sourceContent, [System.StringComparison]::Ordinal)) {
        Write-Host "[$Provider] $TargetFile is already up to date."
    }
    elseif ([string]::Equals($newMeaningful, $oldMeaningful, [System.StringComparison]::Ordinal)) {
        Write-Host "[$Provider] Only generated comments would change in $TargetFile; leaving the file untouched to avoid a comment-only PR."
    }
    else {
        [System.IO.File]::WriteAllText($TargetFile, $newFileContent, $utf8NoBom)
        $fileUpdated = $true
        Write-Host "[$Provider] Wrote $($sorted.Count) model(s) to $TargetFile."
    }
}

# ---------------------------------------------------------------------------
# 6. JSON report
# ---------------------------------------------------------------------------
$openRouterModelNamesList  = @($openRouterModels | ForEach-Object { Get-ModelName $_.id } | Sort-Object)
$providerApiModelNamesList = @($providerApiModelNames | Sort-Object)

$risk = Get-ProviderModelRisk `
    -Provider $Provider `
    -ProviderApiQueried $providerApiQueried `
    -FileUpdated $fileUpdated `
    -Validation $validation `
    -NewModels @($newModels) `
    -DeprecatedModels @($deprecatedModels) `
    -SourceModelCount @($sourceModelNamesList).Count `
    -InferredSpeechCapabilityModels @($inferredSpeechCapabilityModels)

$report = [ordered]@{
    provider           = $Provider
    apiUrl             = $OpenRouterUrl
    providerApiQueried = $providerApiQueried
    providerApiUrl     = if ($providerApiQueried) { $ProviderApis[$Provider].Url } else { $null }
    apiModels          = @($apiModelNamesList)
    openrouterModels   = $openRouterModelNamesList
    providerApiModels  = if ($providerApiQueried) { $providerApiModelNamesList } else { $null }
    sourceModels       = @($sourceModelNamesList)
    newModels          = @($newModels)
    deprecatedModels   = @($deprecatedModels)
    unchangedModels                 = @($unchangedModels)
    inferredSpeechCapabilityModels = @($inferredSpeechCapabilityModels | Sort-Object -Unique)
    fileUpdated                     = $fileUpdated
    validation                      = $validation
    risk                           = $risk
}

Write-Output ($report | ConvertTo-Json -Depth 10)

if ($validation.warnings.Count -gt 0) {
    foreach ($validationWarning in $validation.warnings) {
        Write-Host "::warning title=$Provider provider model validation::$validationWarning"
    }
}

if (-not $validation.success) {
    # Surface each validation issue as a GitHub Actions error annotation so the
    # message is visible in the run log. See the matching block in the
    # -ValidateOnly path above for the rationale (Write-Error + EAP=Stop would
    # throw and obscure the cause).
    foreach ($validationError in $validation.errors) {
        Write-Host "::error title=$Provider provider model validation::$validationError"
    }
}

if ($FailOnValidationErrors -and -not $validation.success) {
    exit 9
}

exit 0
