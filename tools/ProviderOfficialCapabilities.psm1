<#
.SYNOPSIS
    Official provider documentation capability retrieval for Update-ProviderModels.ps1.

.DESCRIPTION
    Fetches provider-authored per-model markdown documentation and converts the
    documented modalities/features into AIModelCapabilities seed metadata. This
    overlay is intentionally narrow: it is used when provider and OpenRouter
    catalogs prove that a model exists but neither catalog exposes machine-
    readable capability metadata.

    Sources:
      OpenAI https://developers.openai.com/api/docs/models/<id>.md
      Gemini https://aistudio.google.com/docs/models/<id>.md

    Parse failures fail closed: the model is simply absent from the returned
    hashtable and keeps the normal pending-capability validation error.
#>

Set-StrictMode -Version Latest

function Add-OfficialCapability {
    param([System.Collections.Generic.List[string]] $Parts, [string] $Name)
    $qualified = "AICapability.$Name"
    if (-not $Parts.Contains($qualified)) { $Parts.Add($qualified) }
}

function Join-OfficialCapabilityList {
    param([System.Collections.Generic.List[string]] $Parts)
    if ($Parts.Count -eq 0) { return $null }
    return ($Parts -join ' | ')
}

function Test-OfficialRowSupported {
    param([string] $Section, [string] $RowName)
    if ([string]::IsNullOrWhiteSpace($Section)) { return $false }
    $pattern = '\[\*\*' + [regex]::Escape($RowName) + '\*\*\]\([^\n]*\)\s*\n\s*(?<status>[^\n]+)'
    $match = [regex]::Match($Section, $pattern, [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
    return $match.Success -and $match.Groups['status'].Value.Trim().StartsWith('supported', [System.StringComparison]::OrdinalIgnoreCase)
}

function Get-OfficialMarkdownSection {
    param([string] $Content, [string] $Heading)
    if ([string]::IsNullOrWhiteSpace($Content)) { return $null }
    $pattern = '(?s)' + [regex]::Escape($Heading) + '\s*\n\s*</td>\s*\n<td>\s*(?<body>.*?)\n\s*</td>'
    $match = [regex]::Match($Content, $pattern, [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
    if (-not $match.Success) { return $null }
    return $match.Groups['body'].Value
}

function ConvertFrom-OpenAIOfficialModelMarkdown {
    param([string] $ModelId, [string] $Content)

    $parts = [System.Collections.Generic.List[string]]::new()
    $inputMatch = [regex]::Match($Content, '(?im)^\s*-\s*Input modalities:\s*(?<value>.+?)\s*$')
    $outputMatch = [regex]::Match($Content, '(?im)^\s*-\s*Output modalities:\s*(?<value>.+?)\s*$')
    if (-not $inputMatch.Success -or -not $outputMatch.Success) { return $null }

    $inputs = $inputMatch.Groups['value'].Value.ToLowerInvariant()
    $outputs = $outputMatch.Groups['value'].Value.ToLowerInvariant()
    if ($inputs -match '(?<![a-z])text(?![a-z])')   { Add-OfficialCapability $parts 'TextInput' }
    if ($inputs -match '(?<![a-z])image(?![a-z])')  { Add-OfficialCapability $parts 'ImageInput' }
    if ($inputs -match '(?<![a-z])audio(?![a-z])')  { Add-OfficialCapability $parts 'AudioInput' }
    if ($inputs -match '(?<![a-z])video(?![a-z])')  { Add-OfficialCapability $parts 'VideoInput' }
    if ($outputs -match '(?<![a-z])text(?![a-z])')  { Add-OfficialCapability $parts 'TextOutput' }
    if ($outputs -match '(?<![a-z])image(?![a-z])') { Add-OfficialCapability $parts 'ImageOutput' }
    if ($outputs -match '(?<![a-z])audio(?![a-z])') { Add-OfficialCapability $parts 'AudioOutput' }
    if ($outputs -match '(?<![a-z])video(?![a-z])') { Add-OfficialCapability $parts 'VideoOutput' }

    $featureMatch = [regex]::Match($Content, '(?s)##\s+Supported features\s*(?<body>.*?)(?:\n##\s|\z)')
    $features = if ($featureMatch.Success) { $featureMatch.Groups['body'].Value.ToLowerInvariant() } else { '' }
    if ($features -match '^\s*-\s*function_calling\s*$' -or $features -match '(?m)^\s*-\s*function_calling\s*$') {
        Add-OfficialCapability $parts 'FunctionCalling'
    }
    if ($features -match '(?m)^\s*-\s*reasoning\s*$') { Add-OfficialCapability $parts 'Reasoning' }
    if ($features -match '(?m)^\s*-\s*structured_outputs?\s*$') { Add-OfficialCapability $parts 'JsonOutput' }

    $capabilities = Join-OfficialCapabilityList $parts
    if (-not $capabilities) { return $null }

    $supportsStreaming = if ($features -match '(?m)^\s*-\s*streaming\s*$') { 'true' } else { $null }
    $supportsBatch = if ($Content -match '(?im)^\|\s*Batch\s*\|[^|\n]+\|\s*Supported\s*\|') { 'true' } else { $null }
    $discouraged = if ($Content -match '(?im)^\|\s*(Live|Realtime)\s*\|[^|\n]+\|\s*Supported\s*\|') { @('*') } else { $null }

    return [pscustomobject][ordered]@{
        Capabilities        = $capabilities
        SupportsStreaming   = $supportsStreaming
        SupportsBatch       = $supportsBatch
        DiscouragedForTools = $discouraged
        SourceModelId       = $ModelId
    }
}

function ConvertFrom-GeminiOfficialModelMarkdown {
    param([string] $ModelId, [string] $Content)

    $dataSection = Get-OfficialMarkdownSection -Content $Content -Heading 'Supported data types'
    if (-not $dataSection) { return $null }

    $inputMatch = [regex]::Match($dataSection, '(?s)\*\*Inputs?\*\*\s*\n(?<value>.*?)(?=\n\s*\*\*Output\*\*)')
    $outputMatch = [regex]::Match($dataSection, '(?s)\*\*Output\*\*\s*\n(?<value>.*?)\z')
    if (-not $inputMatch.Success -or -not $outputMatch.Success) { return $null }

    $inputs = ($inputMatch.Groups['value'].Value -replace '<[^>]+>', ' ').ToLowerInvariant()
    $outputs = ($outputMatch.Groups['value'].Value -replace '<[^>]+>', ' ').ToLowerInvariant()
    $parts = [System.Collections.Generic.List[string]]::new()

    if ($inputs -match '(?<![a-z])text(?![a-z])' -or $inputs -match '\bdocument') { Add-OfficialCapability $parts 'TextInput' }
    if ($inputs -match '(?<![a-z])images?(?![a-z])') { Add-OfficialCapability $parts 'ImageInput' }
    if ($inputs -match '(?<![a-z])video(?![a-z])')   { Add-OfficialCapability $parts 'VideoInput' }
    $hasAudioInput = $inputs -match '(?<![a-z])audio(?![a-z])'
    if ($hasAudioInput) {
        Add-OfficialCapability $parts 'AudioInput'
        # Gemini chat audio input is speech-capable in the existing seed contract.
        Add-OfficialCapability $parts 'SpeechInput'
    }

    if ($outputs -match '(?<![a-z])text(?![a-z])')   { Add-OfficialCapability $parts 'TextOutput' }
    if ($outputs -match '(?<![a-z])images?(?![a-z])') { Add-OfficialCapability $parts 'ImageOutput' }
    if ($outputs -match '(?<![a-z])video(?![a-z])')   { Add-OfficialCapability $parts 'VideoOutput' }
    $hasAudioOutput = $outputs -match '(?<![a-z])audio(?![a-z])'
    if ($hasAudioOutput) { Add-OfficialCapability $parts 'AudioOutput' }

    $capabilitySection = Get-OfficialMarkdownSection -Content $Content -Heading 'Capabilities'
    $consumptionSection = Get-OfficialMarkdownSection -Content $Content -Heading 'Consumption options'

    if (Test-OfficialRowSupported $capabilitySection 'Function calling') { Add-OfficialCapability $parts 'FunctionCalling' }
    if (Test-OfficialRowSupported $capabilitySection 'Structured outputs') { Add-OfficialCapability $parts 'JsonOutput' }
    if (Test-OfficialRowSupported $capabilitySection 'Thinking') { Add-OfficialCapability $parts 'Reasoning' }
    if (Test-OfficialRowSupported $capabilitySection 'Audio transcription') {
        Add-OfficialCapability $parts 'SpeechInput'
    }
    if ($hasAudioOutput -and ((Test-OfficialRowSupported $capabilitySection 'Audio generation') -or $ModelId -match '(?i)(^|[-_.])tts([-_.]|$)')) {
        Add-OfficialCapability $parts 'SpeechOutput'
    }

    $capabilities = Join-OfficialCapabilityList $parts
    if (-not $capabilities) { return $null }

    $supportsBatch = if (Test-OfficialRowSupported $consumptionSection 'Batch API') { 'true' } else { $null }
    $discouraged = if (Test-OfficialRowSupported $capabilitySection 'Live API') { @('*') } else { $null }

    return [pscustomobject][ordered]@{
        Capabilities        = $capabilities
        SupportsStreaming   = $null
        SupportsBatch       = $supportsBatch
        DiscouragedForTools = $discouraged
        SourceModelId       = $ModelId
    }
}

function ConvertFrom-OfficialModelMarkdown {
    param(
        [Parameter(Mandatory = $true)][ValidateSet('OpenAI', 'Gemini')]
        [string] $Provider,
        [Parameter(Mandatory = $true)][string] $ModelId,
        [Parameter(Mandatory = $true)][string] $Content
    )

    switch ($Provider) {
        'OpenAI' { return ConvertFrom-OpenAIOfficialModelMarkdown -ModelId $ModelId -Content $Content }
        'Gemini' { return ConvertFrom-GeminiOfficialModelMarkdown -ModelId $ModelId -Content $Content }
    }
}

function Get-OfficialModelDocumentUrl {
    param(
        [Parameter(Mandatory = $true)][ValidateSet('OpenAI', 'Gemini')]
        [string] $Provider,
        [Parameter(Mandatory = $true)][string] $ModelId
    )
    switch ($Provider) {
        'OpenAI' { return "https://developers.openai.com/api/docs/models/$ModelId.md" }
        'Gemini' { return "https://aistudio.google.com/docs/models/$ModelId.md" }
    }
}

function Get-OfficialProviderCapabilities {
    param(
        [Parameter(Mandatory = $true)][ValidateSet('OpenAI', 'Gemini')]
        [string] $Provider,
        [string[]] $ModelIds = @(),
        [hashtable] $ProviderApiLookup = @{}
    )

    $result = @{}
    $documentCache = @{}
    foreach ($modelId in $ModelIds) {
        if ([string]::IsNullOrWhiteSpace($modelId)) { continue }
        $key = $modelId.ToLowerInvariant()
        if ($result.ContainsKey($key)) { continue }

        $candidates = [System.Collections.Generic.List[string]]::new()
        [void]$candidates.Add([string]$modelId)
        if ($ProviderApiLookup.ContainsKey($modelId)) {
            $apiModel = $ProviderApiLookup[$modelId]
            foreach ($propertyName in @('baseModelId', 'version')) {
                $property = $apiModel.PSObject.Properties[$propertyName]
                if (-not $property -or [string]::IsNullOrWhiteSpace([string]$property.Value)) { continue }
                $candidate = ([string]$property.Value) -replace '^models/', ''
                if (-not $candidates.Contains($candidate)) { [void]$candidates.Add($candidate) }
            }
        }

        foreach ($candidate in $candidates) {
            $url = Get-OfficialModelDocumentUrl -Provider $Provider -ModelId $candidate
            try {
                if (-not $documentCache.ContainsKey($url)) {
                    $documentCache[$url] = [string](Invoke-RestMethod -Uri $url -Method GET -TimeoutSec 30)
                }
                $content = [string]$documentCache[$url]
                if ($content.Length -lt 200 -or $content -match 'Page Not Found|Error 404|^Not found') { continue }
                $parsed = ConvertFrom-OfficialModelMarkdown -Provider $Provider -ModelId $candidate -Content $content
                if ($null -ne $parsed) {
                    $result[$key] = $parsed
                    break
                }
            }
            catch {
                $documentCache[$url] = ''
            }
        }
    }
    return $result
}

Export-ModuleMember -Function ConvertFrom-OfficialModelMarkdown, Get-OfficialProviderCapabilities
