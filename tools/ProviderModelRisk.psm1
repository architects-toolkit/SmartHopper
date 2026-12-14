<#
.SYNOPSIS
    Machine-enforceable risk classification for generated provider-model updates.

.DESCRIPTION
    Classifies an Update-ProviderModels report into none/low/medium/high risk.
    The classifier is intentionally conservative: validation errors, mass
    lifecycle changes, and deprecations inferred without provider-native
    lifecycle evidence are never low risk.
#>

function Get-ProviderModelRisk {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory = $true)][string] $Provider,
        [Parameter(Mandatory = $false)][bool] $ProviderApiQueried = $false,
        [Parameter(Mandatory = $false)][bool] $FileUpdated = $false,
        [Parameter(Mandatory = $false)] $Validation,
        [Parameter(Mandatory = $false)][string[]] $NewModels = @(),
        [Parameter(Mandatory = $false)][string[]] $DeprecatedModels = @(),
        [Parameter(Mandatory = $false)][int] $SourceModelCount = 0,
        [Parameter(Mandatory = $false)][string[]] $InferredSpeechCapabilityModels = @()
    )

    $new = @($NewModels | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
    $deprecated = @($DeprecatedModels | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
    $inferredSpeech = @($InferredSpeechCapabilityModels | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
    $errors = @($Validation.errors | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
    $warnings = @($Validation.warnings | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
    $pending = @($Validation.pendingCapabilityModels | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })

    if (-not $FileUpdated) {
        return [ordered]@{ tier = 'none'; reasons = @('source file unchanged') }
    }

    $highReasons = [System.Collections.Generic.List[string]]::new()
    if ($errors.Count -gt 0 -or $pending.Count -gt 0) {
        [void]$highReasons.Add("validation error or pending capability data present ($($errors.Count) error(s), $($pending.Count) pending model(s))")
    }

    $nativeProviders = @('OpenAI', 'MistralAI', 'Anthropic', 'DeepSeek', 'Gemini')
    $requiresNativeEvidence = $nativeProviders -contains $Provider
    if ($requiresNativeEvidence -and -not $ProviderApiQueried -and $deprecated.Count -gt 0) {
        [void]$highReasons.Add("deprecation inference lacks provider-native lifecycle evidence for $Provider")
    }

    $lifecycleChangeCount = $new.Count + $deprecated.Count
    $changePct = if ($SourceModelCount -gt 0) { [math]::Round(($lifecycleChangeCount * 100.0) / $SourceModelCount, 2) } elseif ($lifecycleChangeCount -gt 0) { 100 } else { 0 }
    if ($lifecycleChangeCount -ge 5 -and $changePct -gt 20) {
        [void]$highReasons.Add("mass change: $lifecycleChangeCount added/deprecated model(s), $changePct% of the source section")
    }

    if ($highReasons.Count -gt 0) {
        return [ordered]@{ tier = 'high'; reasons = @($highReasons) }
    }

    $mediumReasons = [System.Collections.Generic.List[string]]::new()
    if ($warnings.Count -gt 0) {
        [void]$mediumReasons.Add("validation warnings present ($($warnings.Count))")
    }
    if ($inferredSpeech.Count -gt 0) {
        [void]$mediumReasons.Add("heuristic speech capabilities inferred ($($inferredSpeech.Count) model(s))")
    }
    if ($requiresNativeEvidence -and -not $ProviderApiQueried -and $new.Count -gt 0) {
        [void]$mediumReasons.Add("new direct-provider model evidence comes from OpenRouter only for $Provider")
    }

    if ($mediumReasons.Count -gt 0) {
        return [ordered]@{ tier = 'medium'; reasons = @($mediumReasons) }
    }

    return [ordered]@{ tier = 'low'; reasons = @() }
}

Export-ModuleMember -Function Get-ProviderModelRisk
