<#
.SYNOPSIS
    Deterministic tests for tools/ProviderModelPricing.psm1.

.DESCRIPTION
    Plain-PowerShell assertions (no Pester dependency, no network). Covers the
    entries-first (smarthopper-models/2) pricing parse/format/merge contract
    plus one end-to-end Update-ProviderModels.ps1 run against a temporary
    *ProviderModels.cs file with a mocked Invoke-RestMethod.

    Usage:  pwsh -NoProfile -File tools/tests/ProviderModelPricing.Tests.ps1
    Exit code: 0 = all passed, 1 = at least one failure.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot '..' 'ProviderModelPricing.psm1') -Force -DisableNameChecking
Import-Module (Join-Path $PSScriptRoot '..' 'ProviderModelRisk.psm1') -Force -DisableNameChecking
Import-Module (Join-Path $PSScriptRoot '..' 'ProviderOfficialPricing.psm1') -Force -DisableNameChecking

$script:Pass = 0
$script:Fail = 0
$script:Failures = [System.Collections.Generic.List[string]]::new()

function Test-Case {
    param([string] $Name, [scriptblock] $Body)
    try {
        & $Body
        $script:Pass++
        Write-Host "PASS  $Name"
    }
    catch {
        $script:Fail++
        [void]$script:Failures.Add("${Name}: $($_.Exception.Message)")
        Write-Host "FAIL  $Name — $($_.Exception.Message)"
    }
}

function Assert-True {
    param($Condition, [string] $Message)
    if (-not $Condition) { throw "assert failed: $Message" }
}

function Assert-Equal {
    param($Expected, $Actual, [string] $Message)
    if ($Expected -ne $Actual) { throw "assert failed: $Message (expected [$Expected], got [$Actual])" }
}

function Assert-Throws {
    param([scriptblock] $Body, [string] $Pattern, [string] $Message)
    $threw = $false
    $errText = ''
    try { & $Body } catch { $threw = $true; $errText = $_.Exception.Message }
    Assert-True $threw "$Message (expected a throw, none occurred)"
    if ($Pattern) {
        Assert-True ($errText -match $Pattern) "$Message (error '$errText' did not match /$Pattern/)"
    }
}

function Find-Entry {
    param($Pricing, [string] $Kind, [string] $Unit)
    return @($Pricing.Entries | Where-Object { $_.Kind -eq $Kind -and $_.Unit -eq $Unit }) | Select-Object -First 1
}

function Test-Validation {
    param(
        [bool] $Success = $true,
        [string[]] $Errors = @(),
        [string[]] $Warnings = @(),
        [string[]] $Pending = @()
    )
    return [pscustomobject]@{
        success = $Success
        errors = $Errors
        warnings = $Warnings
        missingDefaultCapabilities = @()
        pendingCapabilityModels = $Pending
        invalidDefaultModels = @()
        realtimeModels = @()
        incompleteStaticMetadataModels = @()
    }
}

# ---------------------------------------------------------------------------
# Risk classification: machine-enforceable review tier for generated model PRs.
# ---------------------------------------------------------------------------
Test-Case 'risk: unchanged scan is none even when legacy validation warnings exist' {
    $risk = Get-ProviderModelRisk -Provider OpenAI -ProviderApiQueried $true -FileUpdated $false `
        -Validation (Test-Validation -Success $false -Warnings @('legacy warning')) -NewModels @() -DeprecatedModels @() -SourceModelCount 20
    Assert-Equal 'none' $risk.tier 'unchanged scan tier'
}

Test-Case 'risk: clean small update with provider-native evidence is low' {
    $risk = Get-ProviderModelRisk -Provider OpenAI -ProviderApiQueried $true -FileUpdated $true `
        -Validation (Test-Validation) -NewModels @('gpt-new') -DeprecatedModels @() -SourceModelCount 20
    Assert-Equal 'low' $risk.tier 'clean update tier'
    Assert-Equal 0 @($risk.reasons).Count 'clean update reason count'
}

Test-Case 'risk: validation errors are high' {
    $risk = Get-ProviderModelRisk -Provider OpenAI -ProviderApiQueried $true -FileUpdated $true `
        -Validation (Test-Validation -Success $false -Errors @('pending capabilities')) -NewModels @('gpt-new') -DeprecatedModels @() -SourceModelCount 20
    Assert-Equal 'high' $risk.tier 'validation-error tier'
    Assert-True (@($risk.reasons) -join ' ' -match 'validation error') 'validation-error reason'
}

Test-Case 'risk: deprecation without provider-native lifecycle evidence is high' {
    $risk = Get-ProviderModelRisk -Provider OpenAI -ProviderApiQueried $false -FileUpdated $true `
        -Validation (Test-Validation) -NewModels @() -DeprecatedModels @('gpt-old') -SourceModelCount 20
    Assert-Equal 'high' $risk.tier 'missing lifecycle evidence tier'
    Assert-True (@($risk.reasons) -join ' ' -match 'provider-native') 'missing lifecycle evidence reason'
}

Test-Case 'risk: mass add/deprecate ratio uses both percentage and absolute floor' {
    $small = Get-ProviderModelRisk -Provider OpenAI -ProviderApiQueried $true -FileUpdated $true `
        -Validation (Test-Validation) -NewModels @('a','b','c','d') -DeprecatedModels @() -SourceModelCount 10
    Assert-Equal 'low' $small.tier 'four additions do not hit the absolute mass-change floor'

    $mass = Get-ProviderModelRisk -Provider OpenAI -ProviderApiQueried $true -FileUpdated $true `
        -Validation (Test-Validation) -NewModels @('a','b','c') -DeprecatedModels @('d','e') -SourceModelCount 20
    Assert-Equal 'high' $mass.tier 'five changes across twenty models are a mass change'
    Assert-True (@($mass.reasons) -join ' ' -match 'mass change') 'mass-change reason'
}

Test-Case 'risk: warnings, inferred speech, or unverified native additions are medium' {
    $warning = Get-ProviderModelRisk -Provider OpenAI -ProviderApiQueried $true -FileUpdated $true `
        -Validation (Test-Validation -Warnings @('legacy incomplete metadata')) -NewModels @() -DeprecatedModels @() -SourceModelCount 20
    Assert-Equal 'medium' $warning.tier 'warning tier'

    $nativeGap = Get-ProviderModelRisk -Provider OpenAI -ProviderApiQueried $false -FileUpdated $true `
        -Validation (Test-Validation) -NewModels @('gpt-new') -DeprecatedModels @() -SourceModelCount 20
    Assert-Equal 'medium' $nativeGap.tier 'OpenRouter-only addition tier'

    $speech = Get-ProviderModelRisk -Provider Gemini -ProviderApiQueried $true -FileUpdated $true `
        -Validation (Test-Validation) -NewModels @() -DeprecatedModels @() -SourceModelCount 20 -InferredSpeechCapabilityModels @('gemini-x')
    Assert-Equal 'medium' $speech.tier 'inferred speech tier'
}

# ---------------------------------------------------------------------------
# Read: standard + batch pricing stay independent; exact property boundary.
# ---------------------------------------------------------------------------
Test-Case 'read: Pricing and BatchPricing parse independently' {
    $block = @'
    new AIModelCapabilities
    {
        Model = "m1",
        Pricing = new AIModelPricing
        {
            Entries =
            {
                new AIPriceEntry("text_input", AIPriceUnit.Token, 0.001m),
                new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
            },
        },
        BatchPricing = new AIModelPricing
        {
            Entries =
            {
                new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0005m),
            },
        },
    },
'@
    $p = Read-ModelPricingBlock -BlockText $block -PropertyName 'Pricing'
    Assert-Equal 2 @($p.Entries).Count 'pricing entry count'
    Assert-Equal '0.001' (Find-Entry $p 'text_input' 'Token').Amount 'text_input amount'
    Assert-Equal 'USD' $p.Currency 'currency defaults to USD'
    Assert-True ($null -eq $p.Discount) 'discount absent'

    $b = Read-ModelPricingBlock -BlockText $block -PropertyName 'BatchPricing'
    Assert-Equal 1 @($b.Entries).Count 'batch entry count'
    Assert-Equal '0.0005' (Find-Entry $b 'text_input' 'Token').Amount 'batch text_input amount'
}

Test-Case 'read: BatchPricing-only block is not mistaken for Pricing' {
    $block = @'
    new AIModelCapabilities
    {
        Model = "m2",
        BatchPricing = new AIModelPricing
        {
            Entries =
            {
                new AIPriceEntry("text_output", AIPriceUnit.Token, 0.002m),
            },
        },
    },
'@
    $p = Read-ModelPricingBlock -BlockText $block -PropertyName 'Pricing'
    Assert-True ($null -eq $p) 'Pricing must not match inside BatchPricing'
    $b = Read-ModelPricingBlock -BlockText $block -PropertyName 'BatchPricing'
    Assert-Equal '0.002' (Find-Entry $b 'text_output' 'Token').Amount 'batch amount'
}

Test-Case 'read: custom kind, per-minute, per-item and ComputeSecond units' {
    $block = @'
        Pricing = new AIModelPricing
        {
            Entries =
            {
                new AIPriceEntry("tool:custom_search", AIPriceUnit.Invocation, 0.02m),
                new AIPriceEntry("audio_input", AIPriceUnit.Minute, 0.006m),
                new AIPriceEntry("image_output", AIPriceUnit.Item, 0.04m),
                new AIPriceEntry("custom_compute", AIPriceUnit.ComputeSecond, 0.0002m),
            },
        },
'@
    $p = Read-ModelPricingBlock -BlockText $block -PropertyName 'Pricing'
    Assert-Equal 4 @($p.Entries).Count 'entry count'
    Assert-Equal '0.006' (Find-Entry $p 'audio_input' 'Minute').Amount 'minute amount'
    Assert-Equal '0.04'  (Find-Entry $p 'image_output' 'Item').Amount 'item amount'
    Assert-Equal '0.0002' (Find-Entry $p 'custom_compute' 'ComputeSecond').Amount 'compute amount'
    Assert-Equal '0.02' (Find-Entry $p 'tool:custom_search' 'Invocation').Amount 'tool amount'
}

Test-Case 'read: currency and discount retained' {
    $block = @'
        Pricing = new AIModelPricing
        {
            Currency = "EUR",
            Discount = 0.5m,
            Entries =
            {
                new AIPriceEntry("text_input", AIPriceUnit.Token, 0.001m),
            },
        },
'@
    $p = Read-ModelPricingBlock -BlockText $block -PropertyName 'Pricing'
    Assert-Equal 'EUR' $p.Currency 'currency'
    Assert-Equal '0.5' $p.Discount 'discount'
}

Test-Case 'read: explicit zero and 15+ digit precision survive' {
    $block = @'
        Pricing = new AIModelPricing
        {
            Entries =
            {
                new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                new AIPriceEntry("text_output", AIPriceUnit.Token, 0.123456789012345678m),
            },
        },
'@
    $p = Read-ModelPricingBlock -BlockText $block -PropertyName 'Pricing'
    Assert-Equal '0' (Find-Entry $p 'text_input' 'Token').Amount 'explicit zero kept'
    Assert-Equal '0.123456789012345678' (Find-Entry $p 'text_output' 'Token').Amount 'precision kept'

    $formatted = Format-ModelPricingBlock -Pricing $p -PropertyName 'Pricing'
    $p2 = Read-ModelPricingBlock -BlockText $formatted -PropertyName 'Pricing'
    Assert-Equal '0' (Find-Entry $p2 'text_input' 'Token').Amount 'zero round-trip'
    Assert-Equal '0.123456789012345678' (Find-Entry $p2 'text_output' 'Token').Amount 'precision round-trip'
}

Test-Case 'read: scientific notation normalizes to plain decimal' {
    $block = @'
        Pricing = new AIModelPricing
        {
            Entries =
            {
                new AIPriceEntry("text_input", AIPriceUnit.Token, 1.5e-7m),
            },
        },
'@
    $p = Read-ModelPricingBlock -BlockText $block -PropertyName 'Pricing'
    Assert-Equal '0.00000015' (Find-Entry $p 'text_input' 'Token').Amount 'expanded exponent'
}

Test-Case 'read: explicit zero exponents still expand' {
    $block = @'
        Pricing = new AIModelPricing
        {
            Entries =
            {
                new AIPriceEntry("text_input", AIPriceUnit.Token, 1e0m),
                new AIPriceEntry("text_output", AIPriceUnit.Token, 1e+0m),
                new AIPriceEntry("cache_read", AIPriceUnit.Token, .5e0m),
            },
        },
'@
    $p = Read-ModelPricingBlock -BlockText $block -PropertyName 'Pricing'
    Assert-Equal '1' (Find-Entry $p 'text_input' 'Token').Amount '1e0 expands'
    Assert-Equal '1' (Find-Entry $p 'text_output' 'Token').Amount '1e+0 expands'
    Assert-Equal '0.5' (Find-Entry $p 'cache_read' 'Token').Amount '.5e0 expands'
}

Test-Case 'read: leading zeros normalize to canonical wire form' {
    $block = @'
        Pricing = new AIModelPricing
        {
            Discount = 00.5m,
            Entries =
            {
                new AIPriceEntry("text_input", AIPriceUnit.Token, 0001.50m),
            },
        },
'@
    $p = Read-ModelPricingBlock -BlockText $block -PropertyName 'Pricing'
    Assert-Equal '1.50' (Find-Entry $p 'text_input' 'Token').Amount 'leading zeros stripped'
    Assert-Equal '0.5' ([string]$p.Discount) 'discount canonicalized'
}

Test-Case 'read: C# decimal representability boundary is exact' {
    $mk = { param($lit) @"
        Pricing = new AIModelPricing
        {
            Entries =
            {
                new AIPriceEntry("text_input", AIPriceUnit.Token, ${lit}m),
            },
        },
"@ }
    $p = Read-ModelPricingBlock -BlockText (& $mk '1e-28') -PropertyName 'Pricing'
    Assert-Equal '0.0000000000000000000000000001' (Find-Entry $p 'text_input' 'Token').Amount '1e-28 accepted'
    Assert-Throws { Read-ModelPricingBlock -BlockText (& $mk '1e-29') -PropertyName 'Pricing' } 'cannot be represented' '1e-29 rejected'
    $p2 = Read-ModelPricingBlock -BlockText (& $mk '7.9228162514264337593543950335') -PropertyName 'Pricing'
    Assert-Equal '7.9228162514264337593543950335' (Find-Entry $p2 'text_input' 'Token').Amount 'decimal.MaxValue accepted'
    Assert-Throws { Read-ModelPricingBlock -BlockText (& $mk '7.9228162514264337593543950336') -PropertyName 'Pricing' } 'cannot be represented' 'above decimal.MaxValue rejected'
}

Test-Case 'read: absent pricing returns null; explicit empty pricing yields entries=[]' {
    $none = Read-ModelPricingBlock -BlockText 'Model = "m3",' -PropertyName 'Pricing'
    Assert-True ($null -eq $none) 'absent pricing is null'

    $empty = Read-ModelPricingBlock -BlockText 'Pricing = new AIModelPricing { Entries = { }, },' -PropertyName 'Pricing'
    Assert-True ($null -ne $empty) 'explicit empty pricing is preserved'
    Assert-Equal 0 @($empty.Entries).Count 'empty entries list'
    $fmt = Format-ModelPricingBlock -Pricing $empty -PropertyName 'Pricing'
    Assert-True ($fmt -match 'Entries = \{ \}') 'empty pricing formats explicitly'
}

Test-Case 'read: non-literal pricing expression parses as absent' {
    # `Pricing = modelPricing` / `Pricing = GetDefaultPricing()` carry computed
    # values, not literals — the seed parser only interprets literal
    # `new AIModelPricing` blocks, so these read as "no pricing".
    $block = 'Model = "m4", Pricing = GetDefaultPricing(), BatchPricing = modelPricing,'
    Assert-True ($null -eq (Read-ModelPricingBlock -BlockText $block -PropertyName 'Pricing')) 'computed pricing is not a literal'
}

# ---------------------------------------------------------------------------
# Read: failures — flat v1 fields, malformed rates, duplicates, bad units.
# ---------------------------------------------------------------------------
Test-Case 'read: flat v1 pricing member is rejected' {
    $block = 'Pricing = new AIModelPricing { TextInput = 0.001m, TextOutput = 0.002m },'
    Assert-Throws { Read-ModelPricingBlock -BlockText $block -PropertyName 'Pricing' | Out-Null } 'unsupported.*TextInput' 'flat field rejected'
}

Test-Case 'read: malformed rate literal is rejected' {
    $block = @'
        Pricing = new AIModelPricing
        {
            Entries =
            {
                new AIPriceEntry("text_input", AIPriceUnit.Token, abc),
            },
        },
'@
    Assert-Throws { Read-ModelPricingBlock -BlockText $block -PropertyName 'Pricing' | Out-Null } 'malformed' 'non-numeric rate rejected'
}

Test-Case 'read: duplicate kind/unit pair is rejected' {
    $block = @'
        Pricing = new AIModelPricing
        {
            Entries =
            {
                new AIPriceEntry("text_input", AIPriceUnit.Token, 0.001m),
                new AIPriceEntry("text_input", AIPriceUnit.Token, 0.002m),
            },
        },
'@
    Assert-Throws { Read-ModelPricingBlock -BlockText $block -PropertyName 'Pricing' | Out-Null } 'duplicate' 'duplicate kind/unit rejected'
}

Test-Case 'read: unsupported unit is rejected' {
    $block = 'Pricing = new AIModelPricing { Entries = { new AIPriceEntry("audio_input", AIPriceUnit.Furlong, 0.1m) } },'
    Assert-Throws { Read-ModelPricingBlock -BlockText $block -PropertyName 'Pricing' | Out-Null } 'Furlong' 'unknown unit rejected'
}

Test-Case 'read: invalid kind and out-of-range discount are rejected' {
    Assert-Throws {
        Read-ModelPricingBlock -BlockText 'Pricing = new AIModelPricing { Entries = { new AIPriceEntry("Bad_Kind", AIPriceUnit.Token, 0.1m) } },' -PropertyName 'Pricing' | Out-Null
    } 'kind' 'uppercase kind rejected'
    Assert-Throws {
        Read-ModelPricingBlock -BlockText 'Pricing = new AIModelPricing { Discount = 1m, Entries = { new AIPriceEntry("text_input", AIPriceUnit.Token, 0.1m) } },' -PropertyName 'Pricing' | Out-Null
    } 'Discount' 'discount >= 1 rejected'
}

# ---------------------------------------------------------------------------
# Format: indentation, literal shapes, currency/discount retention.
# ---------------------------------------------------------------------------
Test-Case 'format: emits v2 block at 20-space member indentation' {
    $p = [pscustomobject]@{
        Currency = 'USD'
        Discount = $null
        Entries  = @(
            [pscustomobject]@{ Kind = 'text_input';  Unit = 'Token';      Amount = '0.0000001' }
            [pscustomobject]@{ Kind = 'tool:web_search'; Unit = 'Invocation'; Amount = '0.01' }
        )
    }
    $out = Format-ModelPricingBlock -Pricing $p -PropertyName 'Pricing'
    Assert-True ($out -match '(?m)^                    Pricing = new AIModelPricing\r?$') 'property line at 20 spaces'
    Assert-True ($out -match 'new AIPriceEntry\("text_input", AIPriceUnit\.Token, 0\.0000001m\),') 'positional entry with m suffix'
    Assert-True ($out -match 'new AIPriceEntry\("tool:web_search", AIPriceUnit\.Invocation, 0\.01m\),') 'invocation entry'
    Assert-True ($out -notmatch 'Currency') 'USD currency omitted (C# default)'
    Assert-True ($out -notmatch 'TextInput =|Prompt =') 'no legacy flat field emitted'
}

Test-Case 'format: currency and discount retained in output' {
    $p = [pscustomobject]@{
        Currency = 'EUR'
        Discount = '0.25'
        Entries  = @([pscustomobject]@{ Kind = 'text_input'; Unit = 'Token'; Amount = '0.001' })
    }
    $out = Format-ModelPricingBlock -Pricing $p -PropertyName 'BatchPricing'
    Assert-True ($out -match 'BatchPricing = new AIModelPricing') 'BatchPricing property'
    Assert-True ($out -match 'Currency = "EUR",') 'currency emitted'
    Assert-True ($out -match 'Discount = 0\.25m,') 'discount emitted with m suffix'
}

# ---------------------------------------------------------------------------
# Merge semantics.
# ---------------------------------------------------------------------------
Test-Case 'merge: incoming wins on full kind/unit key; curated entries survive' {
    $existing = [pscustomobject]@{
        Currency = 'USD'
        Discount = '0.5'
        Entries  = @(
            [pscustomobject]@{ Kind = 'text_input';  Unit = 'Token'; Amount = '0.001' }
            [pscustomobject]@{ Kind = 'audio_input'; Unit = 'Minute'; Amount = '0.006' }
        )
    }
    $incoming = [pscustomobject]@{
        Currency = 'USD'
        Discount = $null
        Entries  = @(
            [pscustomobject]@{ Kind = 'text_input';  Unit = 'Token'; Amount = '0.002' }
            [pscustomobject]@{ Kind = 'audio_input'; Unit = 'Token'; Amount = '0.0001' }
        )
    }
    $m = Merge-ModelPricing -Existing $existing -Incoming $incoming
    Assert-Equal '0.002' (Find-Entry $m 'text_input' 'Token').Amount 'incoming wins same key'
    Assert-Equal '0.006' (Find-Entry $m 'audio_input' 'Minute').Amount 'curated other-unit entry survives'
    Assert-Equal '0.0001' (Find-Entry $m 'audio_input' 'Token').Amount 'new key appended'
    Assert-Equal '0.5' $m.Discount 'existing discount kept when incoming omits it'
    Assert-Equal 3 @($m.Entries).Count 'merged entry count'
}

Test-Case 'merge: incoming discount overwrites; different currency replaces whole pricing' {
    $existing = [pscustomobject]@{
        Currency = 'USD'; Discount = '0.5'
        Entries = @([pscustomobject]@{ Kind = 'text_input'; Unit = 'Token'; Amount = '0.001' })
    }
    $withDiscount = [pscustomobject]@{
        Currency = 'USD'; Discount = '0.1'
        Entries = @([pscustomobject]@{ Kind = 'text_input'; Unit = 'Token'; Amount = '0.002' })
    }
    $m = Merge-ModelPricing -Existing $existing -Incoming $withDiscount
    Assert-Equal '0.1' $m.Discount 'incoming discount wins'

    $eur = [pscustomobject]@{
        Currency = 'EUR'; Discount = $null
        Entries = @([pscustomobject]@{ Kind = 'text_input'; Unit = 'Token'; Amount = '0.003' })
    }
    $m2 = Merge-ModelPricing -Existing $existing -Incoming $eur
    Assert-Equal 'EUR' $m2.Currency 'different currency replaces whole pricing'
    Assert-Equal 1 @($m2.Entries).Count 'replaced bucket has only incoming entries'
    Assert-True ($null -eq $m2.Discount) 'replaced bucket drops old discount'
}

Test-Case 'merge: null handling' {
    $p = [pscustomobject]@{ Currency = 'USD'; Discount = $null; Entries = @([pscustomobject]@{ Kind = 'text_input'; Unit = 'Token'; Amount = '0.001' }) }
    Assert-True ([object]::ReferenceEquals($p, (Merge-ModelPricing -Existing $null -Incoming $p))) 'null existing returns incoming'
    Assert-True ([object]::ReferenceEquals($p, (Merge-ModelPricing -Existing $p -Incoming $null))) 'null incoming returns existing'
}

# ---------------------------------------------------------------------------
# OpenRouter conversion: full mapping, zero kept, video_input wins, negatives skipped.
# ---------------------------------------------------------------------------
Test-Case 'openrouter: full field map incl. image item vs image_token token' {
    $raw = [pscustomobject]@{
        prompt             = '0.00000015'
        completion         = '0.0000006'
        request            = '0.001'
        image              = '0.04'
        image_output       = '0.0001'
        image_token        = '0.0000002'
        audio              = '0.0003'
        audio_output       = '0.0004'
        video              = '0.05'
        video_input        = '0.06'
        video_output       = '0.07'
        input_audio_cache  = '0.00008'
        input_cache_read   = '0.000009'
        input_cache_write  = '0.00001'
        internal_reasoning = '0.00002'
        web_search         = '0.01'
        discount           = '0.25'
    }
    $p = ConvertFrom-OpenRouterPricing -Pricing $raw
    Assert-Equal 'USD' $p.Currency 'currency is USD'
    Assert-Equal '0.25' $p.Discount 'discount carried'
    Assert-Equal 15 @($p.Entries).Count 'entry count (video+video_input share one key)'

    $expect = [ordered]@{
        'text_input|Token'         = '0.00000015'
        'text_output|Token'        = '0.0000006'
        'request|Invocation'       = '0.001'
        'image_input|Item'         = '0.04'
        'image_output|Token'       = '0.0001'
        'image_input|Token'        = '0.0000002'
        'audio_input|Token'        = '0.0003'
        'audio_output|Token'       = '0.0004'
        'video_input|Token'        = '0.06'
        'video_output|Token'       = '0.07'
        'audio_cache_read|Token'   = '0.00008'
        'cache_read|Token'         = '0.000009'
        'cache_write|Token'        = '0.00001'
        'internal_reasoning|Token' = '0.00002'
        'tool:web_search|Invocation' = '0.01'
    }
    foreach ($key in $expect.Keys) {
        $kind, $unit = $key -split '\|'
        $hit = Find-Entry $p $kind $unit
        Assert-True ($null -ne $hit) "missing entry $key"
        Assert-Equal $expect[$key] $hit.Amount "$key amount"
    }
}

Test-Case 'openrouter: zero kept, negative and invalid skipped, video_input authoritative' {
    $raw = [pscustomobject]@{
        prompt      = '0'
        completion  = '-0.5'
        audio       = 'not-a-number'
        video       = '0.05'
        video_input = '0.06'
        image       = $null
    }
    $p = ConvertFrom-OpenRouterPricing -Pricing $raw
    Assert-Equal '0' (Find-Entry $p 'text_input' 'Token').Amount 'zero kept'
    Assert-True ($null -eq (Find-Entry $p 'text_output' 'Token')) 'negative skipped'
    Assert-True ($null -eq (Find-Entry $p 'audio_input' 'Token')) 'non-numeric skipped'
    Assert-Equal '0.06' (Find-Entry $p 'video_input' 'Token').Amount 'video_input wins over video'
    Assert-True ($null -eq (Find-Entry $p 'image_input' 'Item')) 'null skipped'
    Assert-Equal 2 @($p.Entries).Count 'only valid entries converted'

    $videoOnly = ConvertFrom-OpenRouterPricing -Pricing ([pscustomobject]@{ video = '0.05' })
    Assert-Equal '0.05' (Find-Entry $videoOnly 'video_input' 'Token').Amount 'video alone maps to video_input'

    Assert-True ($null -eq (ConvertFrom-OpenRouterPricing -Pricing $null)) 'null pricing -> null'
    Assert-True ($null -eq (ConvertFrom-OpenRouterPricing -Pricing ([pscustomobject]@{}))) 'empty pricing -> null'
}

Test-Case 'openrouter: invalid discount skipped, numeric rates accepted' {
    $p = ConvertFrom-OpenRouterPricing -Pricing ([pscustomobject]@{ prompt = '0.001'; discount = '1.5' })
    Assert-True ($null -eq $p.Discount) 'discount >= 1 dropped'
    $p2 = ConvertFrom-OpenRouterPricing -Pricing ([pscustomobject]@{ prompt = 0.0000001 })
    Assert-Equal '0.0000001' (Find-Entry $p2 'text_input' 'Token').Amount 'numeric (non-string) rate converts'
}

# ---------------------------------------------------------------------------
# Cache suppression: Remove-CachePricingEntries drops only cache kinds.
# ---------------------------------------------------------------------------
Test-Case 'cache suppression: cache kinds removed, other entries and discount survive' {
    $p = [pscustomobject]@{
        Currency = 'USD'
        Discount = '0.5'
        Entries  = @(
            [pscustomobject]@{ Kind = 'text_input';       Unit = 'Token'; Amount = '0.000001' }
            [pscustomobject]@{ Kind = 'audio_cache_read'; Unit = 'Token'; Amount = '0.0000001' }
            [pscustomobject]@{ Kind = 'cache_read';       Unit = 'Token'; Amount = '0.0000001' }
            [pscustomobject]@{ Kind = 'cache_write';      Unit = 'Token'; Amount = '0.0000002' }
            [pscustomobject]@{ Kind = 'text_output';      Unit = 'Token'; Amount = '0.000002' }
        )
    }
    $clean = Remove-CachePricingEntries $p
    Assert-Equal 2 @($clean.Entries).Count 'only non-cache entries survive'
    Assert-True ($null -eq (Find-Entry $clean 'cache_read' 'Token')) 'cache_read removed'
    Assert-True ($null -eq (Find-Entry $clean 'cache_write' 'Token')) 'cache_write removed'
    Assert-True ($null -eq (Find-Entry $clean 'audio_cache_read' 'Token')) 'audio_cache_read removed'
    Assert-Equal '0.000001' (Find-Entry $clean 'text_input' 'Token').Amount 'text_input survives'
    Assert-Equal '0.5' ([string]$clean.Discount) 'discount survives'
}

Test-Case 'cache suppression: cache-free pricing returned untouched; null tolerant' {
    $p = [pscustomobject]@{
        Currency = 'USD'
        Discount = $null
        Entries  = @([pscustomobject]@{ Kind = 'text_input'; Unit = 'Token'; Amount = '0.000001' })
    }
    $same = Remove-CachePricingEntries $p
    Assert-True ([object]::ReferenceEquals($same, $p)) 'cache-free pricing is the same object'
    Assert-True ($null -eq (Remove-CachePricingEntries $null)) 'null pricing stays null'
}

# ---------------------------------------------------------------------------
# End-to-end: Update-ProviderModels.ps1 with mocked Invoke-RestMethod.
# ---------------------------------------------------------------------------
Test-Case 'e2e: Update-ProviderModels merges OpenRouter pricing into temp file' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmpricing-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'DeepSeekProviderModels.cs'
    @'
internal static class DeepSeekProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "mock-model",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Verified = false,
                Rank = 50,
                Pricing = new AIModelPricing
                {
                    Entries =
                    {
                        new AIPriceEntry("custom_fee", AIPriceUnit.Item, 0.25m),
                    },
                },
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    function Invoke-RestMethod {
        param($Uri, $Headers, $Method, $TimeoutSec)
        return [pscustomobject]@{
            data = @(
                [pscustomobject]@{
                    id             = 'deepseek/mock-model'
                    context_length = 64000
                    created        = 1700000000
                    architecture   = [pscustomobject]@{ input_modalities = @('text'); output_modalities = @('text') }
                    supported_parameters = @('tools')
                    pricing        = [pscustomobject]@{
                        prompt     = '0.0000005'
                        completion = '0.000001'
                        image_token = '0'
                        web_search = '0.01'
                        audio      = '-1'
                    }
                }
            )
        }
    }

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider DeepSeek -TargetFile $target -UpdateFile | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        Assert-True ($report.fileUpdated -eq $true) 'file should be rewritten'
        Assert-Equal 'low' $report.risk.tier 'report carries machine-enforceable low-risk classification'

        $written = Get-Content $target -Raw
        Assert-True ($written -match 'new AIPriceEntry\("text_input", AIPriceUnit\.Token, 0\.0000005m\)') 'prompt -> text_input/Token'
        Assert-True ($written -match 'new AIPriceEntry\("text_output", AIPriceUnit\.Token, 0\.000001m\)') 'completion -> text_output/Token'
        Assert-True ($written -match 'new AIPriceEntry\("image_input", AIPriceUnit\.Token, 0m\)') 'zero image_token kept'
        Assert-True ($written -match 'new AIPriceEntry\("tool:web_search", AIPriceUnit\.Invocation, 0\.01m\)') 'web_search -> tool kind'
        Assert-True ($written -match 'new AIPriceEntry\("custom_fee", AIPriceUnit\.Item, 0\.25m\)') 'curated entry preserved'
        Assert-True ($written -notmatch 'audio_input') 'negative audio rate skipped'

        # The rewritten file must re-parse cleanly (round-trip stability).
        $blockRx = [regex]::new('new\s+AIModelCapabilities\s*\{(?:[^{}]|\{(?:[^{}]|\{[^{}]*\})*\})*\},?', [System.Text.RegularExpressions.RegexOptions]::Singleline)
        $bm = $blockRx.Matches($written) | Select-Object -First 1
        $reparsed = Read-ModelPricingBlock -BlockText $bm.Value -PropertyName 'Pricing'
        Assert-Equal 5 @($reparsed.Entries).Count 'reparsed entry count'
    }
    finally {
        Remove-Item -Path 'function:Invoke-RestMethod' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Test-Case 'e2e: provider API metadata wins over OpenRouter fallback without guessing streaming' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmprovider-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'MistralAIProviderModels.cs'
    @'
internal static class MistralAIProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "deprecated-fixture",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Deprecated = true,
                Rank = 0,
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    function Invoke-RestMethod {
        param($Uri, $Headers, $Method, $TimeoutSec)
        if ($Uri -eq 'https://api.mistral.ai/v1/models') {
            return [pscustomobject]@{
                data = @(
                    [pscustomobject]@{
                        id                 = 'mistral-provider-priority'
                        name               = 'Mistral Provider Priority'
                        created            = 1760000000
                        max_context_length = 131072
                        capabilities       = [pscustomobject]@{
                            completion_chat  = $true
                            vision           = $true
                            function_calling = $true
                            reasoning        = $true
                        }
                        aliases = @()
                    }
                )
            }
        }

        return [pscustomobject]@{
            data = @(
                [pscustomobject]@{
                    id             = 'mistralai/mistral-provider-priority'
                    context_length = 32000
                    created        = 1700000000
                    architecture   = [pscustomobject]@{ input_modalities = @('text'); output_modalities = @('text') }
                    supported_parameters = @('tools')
                    pricing        = [pscustomobject]@{ prompt = '0.000001'; completion = '0.000002' }
                }
            )
        }
    }

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider MistralAI -ProviderApiKey test-key -TargetFile $target -UpdateFile | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        Assert-True ($report.fileUpdated -eq $true) 'file should be rewritten'

        $written = Get-Content $target -Raw
        Assert-True ($written -match 'ContextLimit = 131072,') 'provider max_context_length wins over OpenRouter context_length'
        $createdLine = [regex]::Match($written, 'Created = new DateTime\([^\)]*\),').Value
        Assert-Equal 'Created = new DateTime(2023, 11, 14),' $createdLine 'Mistral request-time catalog timestamp is ignored and OpenRouter created is fallback'
        Assert-True ($written -match 'AICapability\.ImageInput') 'provider vision capability is mapped'
        Assert-True ($written -match 'AICapability\.FunctionCalling') 'provider function_calling capability is mapped'
        Assert-True ($written -match 'AICapability\.Reasoning') 'provider reasoning capability is mapped'
        Assert-True ($written -match 'new AIPriceEntry\("text_input", AIPriceUnit\.Token, 0\.000001m\)') 'OpenRouter pricing remains fallback metadata'
        Assert-True ($written -notmatch 'SupportsStreaming = true,') 'streaming is not guessed without provider evidence'
    }
    finally {
        Remove-Item -Path 'function:Invoke-RestMethod' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Test-Case 'e2e: Gemini streaming generation method sets SupportsStreaming evidence' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmgemini-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'GeminiProviderModels.cs'
    @'
internal static class GeminiProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "deprecated-fixture",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Deprecated = true,
                Rank = 0,
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    function Invoke-RestMethod {
        param($Uri, $Headers, $Method, $TimeoutSec)
        if ($Uri -eq 'https://generativelanguage.googleapis.com/v1beta/models') {
            return [pscustomobject]@{
                models = @(
                    [pscustomobject]@{
                        name                       = 'models/gemini-stream-evidence'
                        inputTokenLimit            = 123456
                        supportedGenerationMethods = @('generateContent', 'streamGenerateContent')
                    }
                )
            }
        }

        return [pscustomobject]@{
            data = @(
                [pscustomobject]@{
                    id           = 'google/gemini-stream-evidence'
                    architecture = [pscustomobject]@{ input_modalities = @('text'); output_modalities = @('text') }
                }
            )
        }
    }

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider Gemini -ProviderApiKey test-key -TargetFile $target -UpdateFile | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        Assert-True ($report.fileUpdated -eq $true) 'file should be rewritten'

        $written = Get-Content $target -Raw
        Assert-True ($written -match 'SupportsStreaming = true,') 'streamGenerateContent is positive streaming evidence'
        Assert-True ($written -match 'ContextLimit = 123456,') 'Gemini inputTokenLimit wins as provider context metadata'
        $errors = @($report.validation.errors) -join "`n"
        Assert-True ($errors -match 'missing release Created') 'new generated seed missing release date is a validation error'
        Assert-True ($errors -match 'no Pricing entries') 'new generated seed missing pricing is a validation error'
    }
    finally {
        Remove-Item -Path 'function:Invoke-RestMethod' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Test-Case 'validate-only: incomplete legacy static model metadata is a validation warning' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmvalidate-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'OpenAIProviderModels.cs'
    @'
internal static class OpenAIProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "incomplete-chat-model",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Verified = false,
                Rank = 50,
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider OpenAI -TargetFile $target -ValidateOnly | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        $warnings = @($report.validation.warnings) -join "`n"
        Assert-True ($report.validation.success -eq $true) 'legacy incomplete source metadata is reported without failing validate-only validation'
        Assert-True ($warnings -match 'missing ContextLimit') 'missing context limit is reported'
        Assert-True ($warnings -match 'missing release Created') 'missing release date is reported'
        Assert-True ($warnings -match 'no Pricing entries') 'missing pricing is reported'
    }
    finally {
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Test-Case 'e2e: OpenRouter capability enrichment merges into provider capability list' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmmerge-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'MistralAIProviderModels.cs'
    @'
internal static class MistralAIProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "deprecated-fixture",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Deprecated = true,
                Rank = 0,
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    function Invoke-RestMethod {
        param($Uri, $Headers, $Method, $TimeoutSec)
        if ($Uri -eq 'https://api.mistral.ai/v1/models') {
            return [pscustomobject]@{
                data = @(
                    [pscustomobject]@{
                        id                 = 'mistral-merge-test'
                        created            = 1760000000
                        max_context_length = 131072
                        capabilities       = [pscustomobject]@{
                            completion_chat  = $true
                            function_calling = $false
                        }
                        aliases = @()
                    }
                )
            }
        }

        return [pscustomobject]@{
            data = @(
                [pscustomobject]@{
                    id             = 'mistralai/mistral-merge-test'
                    architecture   = [pscustomobject]@{ input_modalities = @('text'); output_modalities = @('text') }
                    # OpenRouter claims tools + JSON output: FunctionCalling must be
                    # added then authoritatively removed (provider says false), and
                    # JsonOutput must be appended to the mutable capability list.
                    supported_parameters = @('tools', 'response_format')
                    pricing        = [pscustomobject]@{ prompt = '0.000001'; completion = '0.000002' }
                }
            )
        }
    }

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider MistralAI -ProviderApiKey test-key -TargetFile $target -UpdateFile | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        Assert-True ($report.fileUpdated -eq $true) 'file should be rewritten'

        $written = Get-Content $target -Raw
        Assert-True ($written -match 'AICapability\.JsonOutput') 'OpenRouter enrichment appends to the provider capability list (mutable, not fixed-size)'
        Assert-True ($written -notmatch 'AICapability\.FunctionCalling') 'provider function_calling=false removes the OpenRouter-inferred flag'
    }
    finally {
        Remove-Item -Path 'function:Invoke-RestMethod' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Test-Case 'e2e: Gemini catalog without streamGenerateContent keeps existing SupportsStreaming' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmgemabsent-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'GeminiProviderModels.cs'
    @'
internal static class GeminiProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "gemini-existing",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                SupportsStreaming = true,
                Rank = 50,
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    function Invoke-RestMethod {
        param($Uri, $Headers, $Method, $TimeoutSec)
        if ($Uri -eq 'https://generativelanguage.googleapis.com/v1beta/models') {
            return [pscustomobject]@{
                models = @(
                    [pscustomobject]@{
                        name                       = 'models/gemini-existing'
                        inputTokenLimit            = 123456
                        supportedGenerationMethods = @('generateContent', 'countTokens')
                    }
                )
            }
        }

        return [pscustomobject]@{
            data = @(
                [pscustomobject]@{
                    id           = 'google/gemini-existing'
                    architecture = [pscustomobject]@{ input_modalities = @('text'); output_modalities = @('text') }
                }
            )
        }
    }

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider Gemini -ProviderApiKey test-key -TargetFile $target -UpdateFile | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        Assert-True ($report.fileUpdated -eq $true) 'file should be rewritten'

        $written = Get-Content $target -Raw
        Assert-True ($written -match 'SupportsStreaming = true,') 'absence of streamGenerateContent is not negative streaming evidence'
        Assert-True ($written -notmatch 'SupportsStreaming = false,') 'existing streaming support must not be cleared by a catalog omission'
    }
    finally {
        Remove-Item -Path 'function:Invoke-RestMethod' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Test-Case 'validate-only: models unknown to -BaseFile are strict static-metadata errors' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmbase-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $base = Join-Path $tempDir 'OpenAIProviderModels.base.cs'
    $target = Join-Path $tempDir 'OpenAIProviderModels.cs'
    @'
internal static class OpenAIProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "base-model",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Verified = false,
                ContextLimit = 128000,
                Created = new DateTime(2025, 10, 9),
                Rank = 50,
                Pricing = new AIModelPricing
                {
                    Entries =
                    {
                        new AIPriceEntry("text_input", AIPriceUnit.Token, 0.001m),
                        new AIPriceEntry("text_output", AIPriceUnit.Token, 0.002m),
                    },
                },
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $base -Encoding utf8NoBOM

    @'
internal static class OpenAIProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "base-model",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Verified = false,
                ContextLimit = 128000,
                Created = new DateTime(2025, 10, 9),
                Rank = 50,
                Pricing = new AIModelPricing
                {
                    Entries =
                    {
                        new AIPriceEntry("text_input", AIPriceUnit.Token, 0.001m),
                        new AIPriceEntry("text_output", AIPriceUnit.Token, 0.002m),
                    },
                },
            },

            new AIModelCapabilities
            {
                Provider = provider,
                Model = "new-model",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Verified = false,
                Rank = 50,
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider OpenAI -TargetFile $target -ValidateOnly -BaseFile $base | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        $errors = @($report.validation.errors) -join "`n"
        $warnings = @($report.validation.warnings) -join "`n"
        Assert-True ($report.validation.success -eq $false) 'models absent from the base file must fail validation like generated seeds'
        Assert-True (@($report.newModels) -contains 'new-model') 'new-model reported as new relative to the base file'
        Assert-True ($errors -match 'new-model.*missing ContextLimit') 'new-model missing ContextLimit is an error'
        Assert-True ($errors -match 'new-model.*missing release Created') 'new-model missing Created is an error'
        Assert-True ($errors -match 'new-model.*no Pricing entries') 'new-model missing Pricing is an error'
        Assert-True ($warnings -notmatch 'new-model') 'new-model gaps must not be downgraded to warnings'
        Assert-True ($errors -notmatch 'base-model.*missing') 'base-model metadata gaps would remain warnings'
    }
    finally {
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Test-Case 'e2e: OpenAI official lifecycle deprecations mark scheduled and shutdown models deprecated' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmopenlifecycle-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'OpenAIProviderModels.cs'
    @'
internal static class OpenAIProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "gpt-4o-2024-08-06",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Verified = false,
                Rank = 50,
                Created = new DateTime(2024, 8, 6),
            },

            new AIModelCapabilities
            {
                Provider = provider,
                Model = "gpt-shutdown-active",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Verified = false,
                Rank = 45,
                Created = new DateTime(2026, 1, 1),
            },

            new AIModelCapabilities
            {
                Provider = provider,
                Model = "gpt-feature-active",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Verified = false,
                Rank = 40,
                Created = new DateTime(2026, 1, 1),
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    function Invoke-RestMethod {
        param($Uri, $Headers, $Method, $TimeoutSec)
        if ($Uri -eq 'https://platform.openai.com/docs/deprecations.md') {
            return @'
# Deprecations

## Upcoming deprecations

| Shutdown date    | Affected model | Status     | Recommended replacement | Notice date  |
| ---------------- | -------------- | ---------- | ----------------------- | ------------ |
| **Jan 14, 2027** | `gpt-4o`       | Deprecated | `gpt-6-luna`            | Oct 14, 2026 |

## Feature and endpoint deprecations

| Shutdown date    | Affected feature or endpoint | Status     | Recommended replacement | Notice date |
| ---------------- | ---------------------------- | ---------- | ----------------------- | ----------- |
| **Feb 26, 2027** | `/v1/audio/translations`     | Deprecated | `/v1/realtime`          | Aug 26, 2026 |

## Past deprecations

| Shutdown date   | Affected model or feature | Listed replacement | Notice date |
| --------------- | ------------------------- | ------------------ | ----------- |
| **Dec 1, 2026** | `gpt-shutdown-active`     | `gpt-new`          | Jun 2, 2026 |
| **Dec 1, 2026** | Fine-tuning on `gpt-feature-active` | `gpt-new` | Jun 2, 2026 |
'@
        }

        if ($Uri -eq 'https://api.openai.com/v1/models') {
            return [pscustomobject]@{
                data = @(
                    [pscustomobject]@{ id = 'gpt-4o'; created = 1715367049 },
                    [pscustomobject]@{ id = 'gpt-4o-2024-08-06'; created = 1722960000 },
                    [pscustomobject]@{ id = 'gpt-shutdown-active'; created = 1767225600 },
                    [pscustomobject]@{ id = 'gpt-feature-active'; created = 1767225600 }
                )
            }
        }

        return [pscustomobject]@{ data = @() }
    }

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider OpenAI -ProviderApiKey test-key -TargetFile $target -UpdateFile | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        Assert-True ($report.fileUpdated -eq $true) 'file should be rewritten'

        $written = Get-Content $target -Raw
        $dated = [regex]::Match($written, 'Model = "gpt-4o-2024-08-06"(?<body>.*?)(?=new AIModelCapabilities|\z)', 'Singleline')
        $shutdown = [regex]::Match($written, 'Model = "gpt-shutdown-active"(?<body>.*?)(?=new AIModelCapabilities|\z)', 'Singleline')
        $feature = [regex]::Match($written, 'Model = "gpt-feature-active"(?<body>.*?)(?=new AIModelCapabilities|\z)', 'Singleline')
        Assert-True ($dated.Value -match 'Deprecated = true,') 'upcoming lifecycle row marks dated model deprecated through its rolling alias'
        Assert-True ($shutdown.Value -match 'Deprecated = true,') 'past lifecycle row marks shutdown model deprecated even while the catalog still lists it'
        Assert-True ($feature.Value -notmatch 'Deprecated = true,') 'feature-specific lifecycle prose must not deprecate the affected model id'
        Assert-True (@($report.deprecatedModels) -contains 'gpt-4o-2024-08-06') 'gpt-4o-2024-08-06 appears in deprecation report'
        Assert-True (@($report.deprecatedModels) -contains 'gpt-shutdown-active') 'gpt-shutdown-active appears in deprecation report'
    }
    finally {
        Remove-Item -Path 'function:Invoke-RestMethod' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}


Test-Case 'e2e: OpenAI maintainer-declared rolling aliases survive newer dated snapshots' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmopenalias-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'OpenAIProviderModels.cs'
    @'
internal static class OpenAIProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "gpt-test-alpha-2024-08-06",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Verified = false,
                Rank = 50,
                Created = new DateTime(2024, 8, 6),
                Aliases = new List<string> { "gpt-test-alpha", "gpt-test-alpha-latest" },
            },

            new AIModelCapabilities
            {
                Provider = provider,
                Model = "gpt-test-alpha-2024-11-20",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Verified = false,
                Rank = 45,
                Created = new DateTime(2024, 11, 20),
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    function Invoke-RestMethod {
        param($Uri, $Headers, $Method, $TimeoutSec)
        if ($Uri -eq 'https://api.openai.com/v1/models') {
            return [pscustomobject]@{
                data = @(
                    [pscustomobject]@{ id = 'gpt-test-alpha'; created = 1715367049 },
                    [pscustomobject]@{ id = 'gpt-test-alpha-2024-08-06'; created = 1722960000 },
                    [pscustomobject]@{ id = 'gpt-test-alpha-2024-11-20'; created = 1732060800 }
                )
            }
        }
        if ($Uri -eq 'https://platform.openai.com/docs/deprecations.md') { return '' }
        return [pscustomobject]@{ data = @() }
    }

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider OpenAI -ProviderApiKey test-key -TargetFile $target -UpdateFile | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        Assert-True ($report.fileUpdated -eq $true) 'file should be rewritten'

        $written = Get-Content $target -Raw
        $august = [regex]::Match($written, 'Model = "gpt-test-alpha-2024-08-06"(?<body>.*?)(?=new AIModelCapabilities|\z)', 'Singleline')
        $november = [regex]::Match($written, 'Model = "gpt-test-alpha-2024-11-20"(?<body>.*?)(?=new AIModelCapabilities|\z)', 'Singleline')
        Assert-True ($august.Value -match '"gpt-test-alpha"') 'maintainer-declared bare rolling alias remains on the seeded default snapshot'
        Assert-True ($august.Value -match '"gpt-test-alpha-latest"') 'maintainer-declared latest rolling alias remains on the seeded default snapshot'
        Assert-True ($november.Value -notmatch '"gpt-test-alpha"') 'newer dated snapshot must not steal the bare rolling alias'
        Assert-True ($november.Value -notmatch '"gpt-test-alpha-latest"') 'newer dated snapshot must not steal the latest rolling alias'
    }
    finally {
        Remove-Item -Path 'function:Invoke-RestMethod' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Test-Case 'e2e: OpenAI healthcare variants inherit base metadata without batch support' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmopenhealthcare-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'OpenAIProviderModels.cs'
    @'
internal static class OpenAIProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "deprecated-fixture",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Deprecated = true,
                Rank = 0,
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    function Invoke-RestMethod {
        param($Uri, $Headers, $Method, $TimeoutSec)
        if ($Uri -eq 'https://api.openai.com/v1/models') {
            return [pscustomobject]@{
                data = @(
                    [pscustomobject]@{ id = 'gpt-test-base'; created = 1791500000 },
                    [pscustomobject]@{ id = 'gpt-test-base-healthcare'; created = 1791600000 }
                )
            }
        }

        return [pscustomobject]@{
            data = @(
                [pscustomobject]@{
                    id                   = 'openai/gpt-test-base'
                    context_length       = 128000
                    created              = 1791500000
                    architecture         = [pscustomobject]@{ input_modalities = @('text', 'image'); output_modalities = @('text') }
                    supported_parameters = @('tools', 'response_format', 'reasoning')
                    pricing              = [pscustomobject]@{ prompt = '0.000001'; completion = '0.000002' }
                },
                [pscustomobject]@{
                    id                   = 'openai/gpt-test-base:batch'
                    context_length       = 128000
                    created              = 1791500000
                    architecture         = [pscustomobject]@{ input_modalities = @('text', 'image'); output_modalities = @('text') }
                    supported_parameters = @('tools', 'response_format', 'reasoning')
                    pricing              = [pscustomobject]@{ prompt = '0.0000005'; completion = '0.000001' }
                }
            )
        }
    }

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider OpenAI -ProviderApiKey test-key -TargetFile $target -UpdateFile | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        Assert-True ($report.fileUpdated -eq $true) 'file should be rewritten'

        $written = Get-Content $target -Raw
        $healthcare = [regex]::Match($written, 'Model = "gpt-test-base-healthcare"(?<body>.*?)(?=new AIModelCapabilities|\z)', 'Singleline')
        Assert-True ($healthcare.Value -match 'AICapability\.TextInput') 'healthcare variant inherits text input from its base model'
        Assert-True ($healthcare.Value -match 'AICapability\.ImageInput') 'healthcare variant inherits image input from its base model'
        Assert-True ($healthcare.Value -match 'AICapability\.FunctionCalling') 'healthcare variant inherits tool calling from its base model'
        Assert-True ($healthcare.Value -match 'ContextLimit = 128000,') 'healthcare variant inherits context limit from its base model'
        Assert-True ($healthcare.Value -match 'new AIPriceEntry\("text_input", AIPriceUnit\.Token, 0\.000001m\)') 'healthcare variant inherits standard pricing from its base model'
        Assert-True ($healthcare.Value -match 'SupportsBatch = false,') 'healthcare variant is explicitly not batch-compatible when only the base has batch evidence'
        Assert-True ($healthcare.Value -notmatch 'BatchPricing = new AIModelPricing') 'healthcare variant must not inherit base batch pricing'
        Assert-True (@($report.validation.pendingCapabilityModels) -notcontains 'gpt-test-base-healthcare') 'healthcare variant no longer has pending capabilities'
    }
    finally {
        Remove-Item -Path 'function:Invoke-RestMethod' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Test-Case 'e2e: Gemini official lifecycle deprecations mark routed and dated-preview models deprecated' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmgemlifecycle-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'GeminiProviderModels.cs'
    @'
internal static class GeminiProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "gemini-4-argon",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Verified = false,
                Rank = 50,
                Created = new DateTime(2026, 10, 1),
                Aliases = new List<string> { "gemini-4-argon:batch" },
            },

            new AIModelCapabilities
            {
                Provider = provider,
                Model = "gemini-2.5-pro-preview",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Verified = false,
                Rank = 45,
                Created = new DateTime(2025, 6, 5),
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    function Invoke-RestMethod {
        param($Uri, $Headers, $Method, $TimeoutSec)
        if ($Uri -eq 'https://ai.google.dev/gemini-api/docs/deprecations.md') {
            return @'
# Gemini deprecations

{% table %}
  * Model
  * Release date
  * Shutdown date
  * Recommended replacement

  ---

  * `gemini-4-argon`
  * October 13, 2026
  * December 15, 2026
  * `gemini-4-carbon`

  ---

  * `gemini-2.5-pro-preview-06-05`
  * June 5, 2025
  * December 2, 2025
  * `gemini-3.8-flash`
{% /table %}
'@
        }

        if ($Uri -eq 'https://generativelanguage.googleapis.com/v1beta/models') {
            return [pscustomobject]@{
                models = @(
                    [pscustomobject]@{
                        name                       = 'models/gemini-4-argon'
                        inputTokenLimit            = 1048576
                        supportedGenerationMethods = @('generateContent')
                    },
                    [pscustomobject]@{
                        name                       = 'models/gemini-2.5-pro-preview'
                        inputTokenLimit            = 1048576
                        supportedGenerationMethods = @('generateContent')
                    }
                )
            }
        }

        return [pscustomobject]@{
            data = @(
                [pscustomobject]@{
                    id             = 'google/gemini-4-argon'
                    context_length = 1048576
                    created        = 1791907477
                    architecture   = [pscustomobject]@{ input_modalities = @('text'); output_modalities = @('text') }
                },
                [pscustomobject]@{
                    id             = 'google/gemini-2.5-pro-preview'
                    canonical_slug = 'google/gemini-2.5-pro-preview-06-05'
                    context_length = 1048576
                    created        = 1749137257
                    architecture   = [pscustomobject]@{ input_modalities = @('text'); output_modalities = @('text') }
                }
            )
        }
    }

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider Gemini -ProviderApiKey test-key -TargetFile $target -UpdateFile | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        Assert-True ($report.fileUpdated -eq $true) 'file should be rewritten'

        $written = Get-Content $target -Raw
        $argon = [regex]::Match($written, 'Model = "gemini-4-argon"(?<body>.*?)(?=new AIModelCapabilities|\z)', 'Singleline')
        $preview = [regex]::Match($written, 'Model = "gemini-2\.5-pro-preview"(?<body>.*?)(?=new AIModelCapabilities|\z)', 'Singleline')
        Assert-True ($argon.Value -match 'Deprecated = true,') 'scheduled shutdown marks gemini-4-argon deprecated'
        Assert-True ($argon.Value -match 'Created = new DateTime\(2026, 10, 13\),') 'official release date corrects stale seeded release metadata'
        Assert-True ($preview.Value -match 'Deprecated = true,') 'dated-preview lifecycle row marks rolling gemini-2.5-pro-preview deprecated through its matching release date'
        Assert-True (@($report.deprecatedModels) -contains 'gemini-4-argon') 'gemini-4-argon appears in deprecation report'
        Assert-True (@($report.deprecatedModels) -contains 'gemini-2.5-pro-preview') 'gemini-2.5-pro-preview appears in deprecation report'
    }
    finally {
        Remove-Item -Path 'function:Invoke-RestMethod' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}


# ---------------------------------------------------------------------------
# Official provider documentation capability overlays.
# ---------------------------------------------------------------------------
Test-Case 'official docs parser: OpenAI live model maps documented modalities and features' {
    $modulePath = Join-Path $PSScriptRoot '..' 'ProviderOfficialCapabilities.psm1'
    Import-Module $modulePath -Force -DisableNameChecking

    $content = @'
# GPT-Live-1.2

## Model details

- Input modalities: audio, text, video
- Output modalities: audio, text

## Supported features

- streaming
- function_calling
'@

    $parsed = ConvertFrom-OfficialModelMarkdown -Provider OpenAI -ModelId 'gpt-live-1.2' -Content $content
    Assert-True ($parsed.Capabilities -match 'AICapability\.TextInput') 'OpenAI documented text input is mapped'
    Assert-True ($parsed.Capabilities -match 'AICapability\.AudioInput') 'OpenAI documented audio input is mapped'
    Assert-True ($parsed.Capabilities -match 'AICapability\.VideoInput') 'OpenAI documented video input is mapped'
    Assert-True ($parsed.Capabilities -match 'AICapability\.TextOutput') 'OpenAI documented text output is mapped'
    Assert-True ($parsed.Capabilities -match 'AICapability\.AudioOutput') 'OpenAI documented audio output is mapped'
    Assert-True ($parsed.Capabilities -match 'AICapability\.FunctionCalling') 'OpenAI documented function calling is mapped'
    Assert-Equal 'true' $parsed.SupportsStreaming 'OpenAI documented streaming feature is mapped'
}

Test-Case 'official docs parser: Gemini model maps data types, features, and batch support' {
    $modulePath = Join-Path $PSScriptRoot '..' 'ProviderOfficialCapabilities.psm1'
    Import-Module $modulePath -Force -DisableNameChecking

    $content = @'
# Gemini Helium

<table>
<tr>
<td>

Supported data types

</td>
<td>

**Inputs**
Text, Image, Video, Audio, and Documents

**Output**
Text

</td>
</tr>
<tr>
<td>

Capabilities

</td>
<td>

[**Function calling**](/docs/function-calling)

supported

[**Image generation**](/docs/image-generation)

not-supported

[**Structured outputs**](/docs/structured-output)

supported

[**Thinking**](/docs/thinking)

Supported (minimal, low, medium, high)

</td>
</tr>
<tr>
<td>

Consumption options

</td>
<td>

[**Batch API**](/docs/batch-api)

supported

</td>
</tr>
</table>
'@

    $parsed = ConvertFrom-OfficialModelMarkdown -Provider Gemini -ModelId 'gemini-helium' -Content $content
    foreach ($cap in @('TextInput', 'ImageInput', 'VideoInput', 'AudioInput', 'SpeechInput', 'TextOutput', 'FunctionCalling', 'JsonOutput', 'Reasoning')) {
        Assert-True ($parsed.Capabilities -match "AICapability\.$cap") "Gemini documented $cap is mapped"
    }
    Assert-True ($parsed.Capabilities -notmatch 'AICapability\.ImageOutput') 'Gemini unsupported image generation is not mapped'
    Assert-Equal 'true' $parsed.SupportsBatch 'Gemini documented batch support is mapped'
}

Test-Case 'e2e: OpenAI official docs complete live-model capabilities without requiring token metadata' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmopenlivecaps-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'OpenAIProviderModels.cs'
    @'
internal static class OpenAIProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "deprecated-fixture",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Deprecated = true,
                Rank = 0,
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    function Invoke-RestMethod {
        param($Uri, $Headers, $Method, $TimeoutSec)
        if ($Uri -eq 'https://api.openai.com/v1/models') {
            return [pscustomobject]@{
                data = @(
                    [pscustomobject]@{ id = 'gpt-live-1.2'; created = 1797300000 }
                )
            }
        }
        if ($Uri -eq 'https://developers.openai.com/api/docs/models/gpt-live-1.2.md') {
            return @'
# GPT-Live-1.2

## Model details

- Input modalities: audio, text, video
- Output modalities: audio, text

| Endpoint | Type | Supported |
|----------|------|-----------|
| Live     | Realtime API | Supported |

## Supported features

- streaming
- function_calling
'@
        }
        if ($Uri -eq 'https://platform.openai.com/docs/deprecations.md') { return '' }
        return [pscustomobject]@{ data = @() }
    }

    function Invoke-WebRequest {
        param($Uri, $Method, $TimeoutSec, $UseBasicParsing, $Headers)
        return [pscustomobject]@{ Content = 'Not found' }
    }

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider OpenAI -ProviderApiKey test-key -TargetFile $target -UpdateFile | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        Assert-True ($report.fileUpdated -eq $true) 'file should be rewritten'
        Assert-True (@($report.validation.pendingCapabilityModels) -notcontains 'gpt-live-1.2') 'official documentation completes live-model capabilities'
        Assert-True (@($report.validation.errors | Where-Object { $_ }).Count -eq 0) 'validation has no errors'
        Assert-True (@($report.validation.warnings | Where-Object { $_ -match 'gpt-live-1\.2' }).Count -eq 0) 'all-tools-discouraged live models do not require token pricing or context metadata'

        $written = Get-Content $target -Raw
        $live = [regex]::Match($written, 'Model = "gpt-live-1\.2"(?<body>.*?)(?=new AIModelCapabilities|\z)', 'Singleline')
        Assert-True ($live.Value -match 'AICapability\.VideoInput') 'written live model includes documented video input'
        Assert-True ($live.Value -match 'AICapability\.FunctionCalling') 'written live model includes documented function calling'
        Assert-True ($live.Value -match 'SupportsStreaming = true,') 'written live model includes documented streaming'
        Assert-True ($live.Value -match 'DiscouragedForTools = new List<string> \{ "\*" \}') 'written live model remains discouraged for all tools'
        Assert-True ($live.Value -notmatch 'ContextLimit =') 'written live model intentionally has no context limit'
    }
    finally {
        Remove-Item -Path 'function:Invoke-RestMethod' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path 'function:Invoke-WebRequest' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Test-Case 'e2e: Gemini official docs complete provider-only model capabilities' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmgeminicaps-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'GeminiProviderModels.cs'
    @'
internal static class GeminiProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "deprecated-fixture",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Deprecated = true,
                Rank = 0,
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    function Invoke-RestMethod {
        param($Uri, $Headers, $Method, $TimeoutSec)
        if ($Uri -eq 'https://generativelanguage.googleapis.com/v1beta/models') {
            return [pscustomobject]@{
                models = @(
                    [pscustomobject]@{
                        name                       = 'models/gemini-helium'
                        inputTokenLimit            = 1048576
                        supportedGenerationMethods = @('generateContent', 'streamGenerateContent')
                    }
                )
            }
        }
        if ($Uri -eq 'https://aistudio.google.com/docs/models/gemini-helium.md') {
            return @'
# Gemini Helium

<table>
<tr>
<td>

Supported data types

</td>
<td>

**Inputs**
Text, Image, Video, Audio, and Documents

**Output**
Text

</td>
</tr>
<tr>
<td>

Capabilities

</td>
<td>

[**Function calling**](/docs/function-calling)

supported

[**Image generation**](/docs/image-generation)

not-supported

[**Structured outputs**](/docs/structured-output)

supported

[**Thinking**](/docs/thinking)

Supported (minimal, low, medium, high)

</td>
</tr>
<tr>
<td>

Consumption options

</td>
<td>

[**Batch API**](/docs/batch-api)

supported

</td>
</tr>
</table>
'@
        }
        if ($Uri -eq 'https://ai.google.dev/gemini-api/docs/deprecations.md') { return '' }
        return [pscustomobject]@{ data = @() }
    }

    function Invoke-WebRequest {
        param($Uri, $Method, $TimeoutSec, $UseBasicParsing, $Headers)
        return [pscustomobject]@{ Content = 'Not found' }
    }

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider Gemini -ProviderApiKey test-key -TargetFile $target -UpdateFile | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        Assert-True ($report.fileUpdated -eq $true) 'file should be rewritten'
        Assert-True (@($report.validation.pendingCapabilityModels) -notcontains 'gemini-helium') 'official documentation completes Gemini capabilities'

        $written = Get-Content $target -Raw
        $helium = [regex]::Match($written, 'Model = "gemini-helium"(?<body>.*?)(?=new AIModelCapabilities|\z)', 'Singleline')
        foreach ($cap in @('VideoInput', 'AudioInput', 'SpeechInput', 'FunctionCalling', 'JsonOutput', 'Reasoning')) {
            Assert-True ($helium.Value -match "AICapability\.$cap") "written Gemini model includes documented $cap"
        }
        Assert-True ($helium.Value -match 'SupportsBatch = true,') 'written Gemini model includes documented batch support'
        Assert-True ($helium.Value -match 'ContextLimit = 1048576,') 'provider API context limit is preserved'
    }
    finally {
        Remove-Item -Path 'function:Invoke-RestMethod' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path 'function:Invoke-WebRequest' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Test-Case 'e2e: preserved defaults inconsistent with capabilities are dropped' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmdefaults-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'OpenRouterProviderModels.cs'
    @'
internal static class OpenRouterProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "mock/music-text-only",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Default = AICapability.Text2Speech,
                Verified = false,
                Rank = 50,
            },
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "mock/audio-valid",
                Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.TextOutput,
                Default = AICapability.Audio2Text,
                Verified = false,
                Rank = 60,
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    function Invoke-RestMethod {
        param($Uri, $Headers, $Method, $TimeoutSec)
        return [pscustomobject]@{
            data = @(
                [pscustomobject]@{
                    id             = 'mock/music-text-only'
                    context_length = 32000
                    created        = 1700000000
                    architecture   = [pscustomobject]@{ input_modalities = @('text'); output_modalities = @('text') }
                    supported_parameters = @()
                    pricing        = [pscustomobject]@{ prompt = '0.0000005'; completion = '0.000001' }
                }
                [pscustomobject]@{
                    id             = 'mock/audio-valid'
                    context_length = 32000
                    created        = 1700000000
                    architecture   = [pscustomobject]@{ input_modalities = @('text', 'audio'); output_modalities = @('text') }
                    supported_parameters = @()
                    pricing        = [pscustomobject]@{ prompt = '0.0000005'; completion = '0.000001' }
                }
            )
        }
    }

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider OpenRouter -TargetFile $target -UpdateFile | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        Assert-True (@($report.validation.errors) -notmatch 'is default for AICapability' -or @($report.validation.errors).Count -eq 0) 'no invalid-default validation errors remain'

        $written = Get-Content $target -Raw
        $music = [regex]::Match($written, 'Model = "mock/music-text-only"(?<body>.*?)(?=new AIModelCapabilities|\z)', 'Singleline')
        Assert-True ($music.Value -notmatch 'Default\s*=\s*AICapability\.Text2Speech') 'invalid Text2Speech default dropped from text-only model'
        $audio = [regex]::Match($written, 'Model = "mock/audio-valid"(?<body>.*?)(?=new AIModelCapabilities|\z)', 'Singleline')
        Assert-True ($audio.Value -match 'Default\s*=\s*AICapability\.Audio2Text') 'valid Audio2Text default preserved on audio-capable model'
    }
    finally {
        Remove-Item -Path 'function:Invoke-RestMethod' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Test-Case 'official pricing parser: OpenAI table found despite descriptive sentence before it' {
    $markdown = @'
# GPT Fixture

## Pricing

Prices are per 1M tokens.

### Text tokens

Standard rates for `gpt-fixture` (short context).

| Metric | Price | Unit |
| --- | ---: | --- |
| Input | $8 | 1M tokens |
| Cached input | $0.4 | 1M tokens |
| Cache writes | $10 | 1M tokens |
| Output | $40 | 1M tokens |

### Pricing notes

- Batch costs half the Standard rate. Fast mode costs twice the Standard rate.

## Endpoints
'@
    $parsed = ConvertFrom-OpenAIOfficialPricingMarkdown -Content $markdown
    Assert-True ($null -ne $parsed) 'pricing parsed despite sentence between heading and table'
    $input = Find-Entry $parsed.Std 'text_input' 'Token'
    $output = Find-Entry $parsed.Std 'text_output' 'Token'
    Assert-Equal '0.000008' ([string]$input.Amount) 'input rate per token'
    Assert-Equal '0.00004' ([string]$output.Amount) 'output rate per token'
    Assert-True ($null -ne $parsed.Batch) 'batch pricing derived from half-rate note'
    $batchInput = Find-Entry $parsed.Batch 'text_input' 'Token'
    Assert-True ([decimal]$batchInput.Amount -eq [decimal]'0.000004') 'batch input is half of standard'
}

Test-Case 'e2e: Gemini image-output model cache pricing stripped, text-only Gemini cache pricing kept' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmcache-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'OpenRouterProviderModels.cs'
    @'
internal static class OpenRouterProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM


    function Invoke-RestMethod {
        param($Uri, $Headers, $Method, $TimeoutSec)
        return [pscustomobject]@{
            data = @(
                [pscustomobject]@{
                    id             = 'google/gemini-fixture-image'
                    created        = 1760000000
                    context_length = 65536
                    architecture   = [pscustomobject]@{ input_modalities = @('text', 'image'); output_modalities = @('text', 'image') }
                    pricing        = [pscustomobject]@{
                        prompt            = '0.0000015'
                        completion        = '0.0000075'
                        input_cache_read  = '0.00000015'
                        input_cache_write = '0.000000375'
                    }
                }
                [pscustomobject]@{
                    id             = 'google/gemini-fixture-text'
                    created        = 1760000000
                    context_length = 65536
                    architecture   = [pscustomobject]@{ input_modalities = @('text'); output_modalities = @('text') }
                    pricing        = [pscustomobject]@{
                        prompt            = '0.000001'
                        completion        = '0.000005'
                        input_cache_read  = '0.0000001'
                        input_cache_write = '0.00000025'
                    }
                }
            )
        }
    }


    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider OpenRouter -TargetFile $target -UpdateFile | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        Assert-True ($report.fileUpdated -eq $true) 'file should be rewritten'

        $written = Get-Content $target -Raw
        $imageBlock = [regex]::Match($written, '(?s)Model = "google/gemini-fixture-image".*?(?=new AIModelCapabilities|\z)').Value
        $textBlock  = [regex]::Match($written, '(?s)Model = "google/gemini-fixture-text".*?(?=new AIModelCapabilities|\z)').Value
        Assert-True ($imageBlock.Length -gt 0) 'image model block present'
        Assert-True ($textBlock.Length -gt 0) 'text model block present'
        Assert-True ($imageBlock -notmatch '"cache_read"') 'image-output model: aggregator cache_read stripped'
        Assert-True ($imageBlock -notmatch '"cache_write"') 'image model: aggregator cache_write stripped'
        Assert-True ($imageBlock -match '"text_input"') 'image model: non-cache pricing survives'
        Assert-True ($textBlock -match '"cache_read"') 'text model: cache_read kept (no ImageOutput capability)'
        Assert-True ($textBlock -match '"cache_write"') 'text model: cache_write kept'
    }
    finally {
        Remove-Item -Path 'function:Invoke-RestMethod' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Test-Case 'validate-only: invocation-priced chat model without token pricing passes pricing validation' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pminvoc-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'OpenAIProviderModels.cs'
    @'
internal static class OpenAIProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "search-api-model",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Verified = false,
                Rank = 50,
                Pricing = new AIModelPricing
                {
                    Entries =
                    {
                        new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                    },
                },
            },
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "priceless-chat-model",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Verified = false,
                Rank = 40,
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider OpenAI -TargetFile $target -ValidateOnly | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        $warnings = @($report.validation.warnings) -join "`n"
        Assert-True ($warnings -notmatch 'search-api-model.*no Pricing entries') 'invocation-priced model must not trigger pricing validation'
        Assert-True ($warnings -match 'priceless-chat-model.*no Pricing entries') 'model with zero pricing entries is still reported'
    }
    finally {
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Test-Case 'e2e: deprecated models lose Default flags, live models keep them' {
    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pmdeprec-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    $target = Join-Path $tempDir 'DeepSeekProviderModels.cs'
    @'
internal static class DeepSeekProviderModels
{
    private static List<AIModelCapabilities> RetrieveModels()
    {
        var provider = this.ProviderName.Name.ToLowerInvariant();
        var models = new List<AIModelCapabilities>
        {
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "deprecated-defaulted",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Default = AICapability.Text2Text,
                Deprecated = true,
                Verified = false,
                Rank = -10,
            },
            new AIModelCapabilities
            {
                Provider = provider,
                Model = "live-defaulted",
                Capabilities = AICapability.TextInput | AICapability.TextOutput,
                Default = AICapability.Text2Text | AICapability.ToolChat,
                Verified = false,
                Rank = 50,
            },
        };
        return models;
    }
}
'@ | Set-Content -Path $target -Encoding utf8NoBOM

    function Invoke-RestMethod {
        param($Uri, $Headers, $Method, $TimeoutSec)
        return [pscustomobject]@{
            data = @(
                [pscustomobject]@{
                    id             = 'deepseek/live-defaulted'
                    context_length = 64000
                    created        = 1700000000
                    architecture   = [pscustomobject]@{ input_modalities = @('text'); output_modalities = @('text') }
                    supported_parameters = @('tools')
                    pricing        = [pscustomobject]@{ prompt = '0.0000005'; completion = '0.000001' }
                }
            )
        }
    }

    try {
        $scriptPath = Join-Path $PSScriptRoot '..' 'Update-ProviderModels.ps1'
        $reportJson = & $scriptPath -Provider DeepSeek -TargetFile $target -UpdateFile | Out-String
        $report = $reportJson.Trim() | ConvertFrom-Json
        Assert-True ($report.fileUpdated -eq $true) 'file should be rewritten'

        $written = Get-Content $target -Raw
        $deprecatedBlock = [regex]::Match($written, '(?s)Model = "deprecated-defaulted".*?(?=new AIModelCapabilities|\z)').Value
        $liveBlock       = [regex]::Match($written, '(?s)Model = "live-defaulted".*?(?=new AIModelCapabilities|\z)').Value
        Assert-True ($deprecatedBlock.Length -gt 0) 'deprecated model block present'
        Assert-True ($liveBlock.Length -gt 0) 'live model block present'
        Assert-True ($deprecatedBlock -match 'Deprecated = true,') 'deprecated model stays deprecated'
        Assert-True ($deprecatedBlock -notmatch 'Default\s*=') 'deprecated model: Default stripped'
        Assert-True ($liveBlock -match 'Default = AICapability\.Text2Text') 'live model: Default preserved'
    }
    finally {
        Remove-Item -Path 'function:Invoke-RestMethod' -Force -ErrorAction SilentlyContinue
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

# ---------------------------------------------------------------------------
Write-Host ''
Write-Host "Results: $($script:Pass) passed, $($script:Fail) failed"
if ($script:Failures.Count -gt 0) {
    foreach ($f in $script:Failures) { Write-Host "  - $f" }
}
exit $(if ($script:Fail -gt 0) { 1 } else { 0 })
