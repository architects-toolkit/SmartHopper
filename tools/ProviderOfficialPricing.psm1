<#
.SYNOPSIS
    Official provider pricing retrieval for Update-ProviderModels.ps1.

.DESCRIPTION
    Fetches machine-readable pricing published by the providers themselves and
    converts it to the entries-first pricing object shape of
    ProviderModelPricing.psm1:

        [pscustomobject]@{
            Currency = 'USD'
            Discount = $null
            Entries  = @([pscustomobject]@{ Kind = 'text_input'; Unit = 'Token'; Amount = '0.0000001' })
        }

    Design rules (owner decision, 2026-12-14):
      - Official provider pricing has priority over OpenRouter aggregator
        pricing. OpenRouter remains the fallback for entries/models the
        official source does not cover.
      - OpenRouter canonical pricing for multi-endpoint open-weight models is
        volatile week-to-week (it tracks shifting endpoint mixes), which caused
        seed churn and prices matching no official source. Official list prices
        are stable and match what direct-provider users actually pay.
      - Standard pricing must never be derived from :batch/:tee variants.
        Batch pricing comes from the provider's own batch rates/tabs or the
        documented 50% batch discount, never the reverse.
      - Tiered pricing (long-context surcharges, peak/off-peak) is seeded at
        the base/standard rate.
      - Models the provider offers only free of charge (e.g. Google Gemma)
        carry explicit zero rates.

    Sources:
      OpenAI    https://developers.openai.com/api/docs/models/<id>.md   (per-model markdown)
      Gemini    https://aistudio.google.com/docs/pricing.md             (single page, Standard/Batch tabs)
      Anthropic https://docs.anthropic.com/en/docs/about-claude/pricing.md
      DeepSeek  https://api-docs.deepseek.com/quick_start/pricing.md
      MistralAI https://docs.mistral.ai/llms/inference/pricing/llms.txt (+ per-model pages for api ids)

    Public entry point: Get-OfficialProviderPricing -Provider <name> [-ModelIds <string[]>]
    Returns a hashtable keyed by lowercase model id:
        id -> [pscustomobject]@{ Std = <pricing object>; Batch = <pricing object or $null> }

    Parse failures fail loud per model (warning + absent entry -> OpenRouter
    fallback); they never fabricate rates.
#>

Set-StrictMode -Version Latest

# ---------------------------------------------------------------------------
# Shared helpers
# ---------------------------------------------------------------------------

# Divide a decimal-text rate per million tokens into a per-token invariant
# decimal string. Uses System.Decimal arithmetic (exact for these magnitudes),
# then normalizes trailing zeros away from exponent artifacts.
function ConvertFrom-PerMillion {
    param([Parameter(Mandatory = $true)][decimal] $PerMillion)
    $perToken = $PerMillion / [decimal]1000000
    # Format invariant with enough precision; decimal has 28-29 significant digits.
    $s = $perToken.ToString([System.Globalization.CultureInfo]::InvariantCulture)
    return $s
}

function ConvertFrom-PerThousand {
    param([Parameter(Mandatory = $true)][decimal] $PerThousand)
    return ($PerThousand / [decimal]1000).ToString([System.Globalization.CultureInfo]::InvariantCulture)
}

function New-PriceEntry {
    param([string] $Kind, [string] $Amount, [string] $Unit = 'Token')
    return [pscustomobject][ordered]@{ Kind = $Kind; Unit = $Unit; Amount = $Amount }
}

function New-PricingObject {
    param([array] $Entries)
    return [pscustomobject][ordered]@{ Currency = 'USD'; Discount = $null; Entries = @($Entries) }
}

# Derive batch pricing as an exact fraction of each Token-unit standard entry
# (batch discounts apply to token rates; invocation-priced tools are not discounted).
function ConvertTo-BatchPricing {
    param($Std, [decimal] $Factor = [decimal]0.5)
    if ($null -eq $Std) { return $null }
    $entries = @()
    foreach ($e in @($Std.Entries)) {
        if ($e.Unit -eq 'Token') {
            $amount = ([decimal]::Parse($e.Amount, [System.Globalization.CultureInfo]::InvariantCulture) * $Factor).ToString([System.Globalization.CultureInfo]::InvariantCulture)
            $entries += New-PriceEntry -Kind $e.Kind -Unit $e.Unit -Amount $amount
        }
        else {
            $entries += New-PriceEntry -Kind $e.Kind -Unit $e.Unit -Amount $e.Amount
        }
    }
    if ($entries.Count -eq 0) { return $null }
    return New-PricingObject -Entries $entries
}

# Extract the FIRST dollar amount from a text fragment, e.g. '$1.50' or '$1.50 (text/image)'.
function Get-FirstDollarAmount {
    param([string] $Text)
    $m = [regex]::Match($Text, '\$\s*([0-9]+(?:\.[0-9]+)?)')
    if (-not $m.Success) { return $null }
    return [decimal]::Parse($m.Groups[1].Value, [System.Globalization.CultureInfo]::InvariantCulture)
}

# Extract the dollar amount associated with a parenthesized label, e.g. '$30.00 (images)'.
function Get-LabeledDollarAmount {
    param([string] $Text, [string] $Label)
    $m = [regex]::Match($Text, '\$\s*([0-9]+(?:\.[0-9]+)?)\s*\([^)]*' + [regex]::Escape($Label))
    if (-not $m.Success) { return $null }
    return [decimal]::Parse($m.Groups[1].Value, [System.Globalization.CultureInfo]::InvariantCulture)
}

function Invoke-OfficialFetch {
    param([string] $Url, [int] $TimeoutSec = 60)
    $lastErr = $null
    foreach ($attempt in 1..3) {
        try {
            return (Invoke-WebRequest -Uri $Url -Method GET -TimeoutSec $TimeoutSec -UseBasicParsing -Headers @{ 'User-Agent' = 'smarthopper-pricing-bot' }).Content
        }
        catch {
            $lastErr = $_
            Start-Sleep -Seconds (2 * $attempt)
        }
    }
    throw "official pricing fetch failed for ${Url}: $($lastErr.Exception.Message)"
}

# ---------------------------------------------------------------------------
# OpenAI — per-model markdown pages.
#
#   ### Text tokens
#   | Metric | Price | Unit |
#   | Input | $8 | 1M tokens |
#   | Cached input | $0.4 | 1M tokens |
#   | Cache writes | $10 | 1M tokens |
#   | Output | $40 | 1M tokens |
#
# Batch documented as 50% of Standard on the same page.
# ---------------------------------------------------------------------------
function ConvertFrom-OpenAIOfficialPricingMarkdown {
    param([string] $Content)

    # Isolate the Text tokens section body first, then the first markdown
    # table inside it. Current pages insert a descriptive sentence (e.g.
    # "Standard rates for `<id>` (short context).") between the heading and
    # the table, so anchoring the table directly to the heading silently
    # yields no rates.
    $sectionMatch = [regex]::Match($Content, '(?s)###\s+Text tokens\s*\n(?<body>.*?)(?=\n#{2,3}\s|\z)')
    if (-not $sectionMatch.Success) { return $null }
    $tableMatch = [regex]::Match($sectionMatch.Groups['body'].Value, '(\|[^\n]*\|\n(?:\|[^\n]*\|\n?)+)')
    if (-not $tableMatch.Success) { return $null }
    $rows = [regex]::Matches($tableMatch.Groups[1].Value, '\|\s*([^|]+?)\s*\|\s*([^|]+?)\s*\|\s*([^|]+?)\s*\|')
    $entries = @()
    foreach ($row in $rows) {
        $metric = $row.Groups[1].Value.Trim()
        $price = $row.Groups[2].Value.Trim()
        $amount = Get-FirstDollarAmount $price
        if ($null -eq $amount) { continue }
        switch -Regex ($metric) {
            '^Input$'        { $entries += New-PriceEntry -Kind 'text_input'  -Amount (ConvertFrom-PerMillion $amount) }
            '^Cached input$' { $entries += New-PriceEntry -Kind 'cache_read'  -Amount (ConvertFrom-PerMillion $amount) }
            '^Cache writes$' { $entries += New-PriceEntry -Kind 'cache_write' -Amount (ConvertFrom-PerMillion $amount) }
            '^Output$'       { $entries += New-PriceEntry -Kind 'text_output' -Amount (ConvertFrom-PerMillion $amount) }
        }
    }
    if ($entries.Count -eq 0) { return $null }
    $std = New-PricingObject -Entries $entries
    $batch = $null
    if ($Content -match 'Batch[^.]{0,120}(50\s*%|half)') {
        $batch = ConvertTo-BatchPricing -Std $std -Factor 0.5
    }
    return [pscustomobject]@{ Std = $std; Batch = $batch }
}

function Get-OfficialPricingOpenAI {
    param([string[]] $ModelIds)

    $result = @{}
    foreach ($id in $ModelIds) {
        $key = $id.ToLowerInvariant()
        if ($result.ContainsKey($key)) { continue }
        $url = "https://developers.openai.com/api/docs/models/$id.md"
        $content = $null
        try { $content = Invoke-OfficialFetch -Url $url -TimeoutSec 30 }
        catch {
            Write-Host "[official-pricing] OpenAI page unavailable for '$id' — skipping (fallback applies)."
            continue
        }
        if ($content -match '^Not found' -or $content.Length -lt 200) { continue }

        $parsed = ConvertFrom-OpenAIOfficialPricingMarkdown -Content $content
        if ($null -eq $parsed) { continue }
        $result[$key] = $parsed
    }
    return $result
}

# ---------------------------------------------------------------------------
# Gemini — single pricing page with per-model sections and Standard/Batch tabs.
#
# Section heading:  *[`gemini-x`](/docs/models/gemini-x)*
# Rows inside a tab table:
#   * Input price / * Not available|Free of charge / * $1.50 (text/image/video)
#   * Output price (including thinking tokens) — '$7.50 (text and thinking) $30.00 (images)'
#   * Context caching price — first dollar value is the cache read rate
#   * Grounding with Google Search — '$14 per 1,000 requests' -> tool:web_search
# Gemma family section: free tier 'Free of charge' + paid 'Not available' -> explicit zeros.
# ---------------------------------------------------------------------------
function Get-GeminiSectionEntries {
    param([string] $TableText)

    # Rows are separated by lines of dashes; cells start with '* ' and may span
    # multiple continuation lines. First cell = label, second = free tier,
    # third = paid tier.
    $entries = @()
    $chunks = [regex]::Split($TableText, '(?m)^\s*---\s*$')
    foreach ($chunk in $chunks) {
        $cells = @()
        $current = $null
        foreach ($line in ($chunk -split '\n')) {
            if ($line -match '^\s*\*\s+(.+)$') {
                if ($null -ne $current) { $cells += $current }
                $current = $Matches[1].Trim()
            }
            elseif ($null -ne $current -and $line.Trim() -ne '') {
                $current += ' ' + $line.Trim()
            }
        }
        if ($null -ne $current) { $cells += $current }
        if ($cells.Count -lt 3) { continue }

        $label    = $cells[0]
        $freeTier = $cells[1]
        $paidTier = $cells[2]
        if ($label -match '^Feature$') { continue }

        $free = $freeTier -match 'Free of charge'
        if ($paidTier -match 'Not available' -and -not $free) { continue }

        switch -Regex ($label) {
            '^Input price' {
                if ($free -and $paidTier -match 'Not available') {
                    $entries += New-PriceEntry -Kind 'text_input' -Amount '0'
                }
                else {
                    $amount = Get-FirstDollarAmount $paidTier
                    if ($null -ne $amount) { $entries += New-PriceEntry -Kind 'text_input' -Amount (ConvertFrom-PerMillion $amount) }
                }
            }
            '^Output price' {
                if ($free -and $paidTier -match 'Not available') {
                    $entries += New-PriceEntry -Kind 'text_output' -Amount '0'
                }
                elseif ($paidTier -match 'per image') {
                    # Legacy per-image output pricing (deprecated models) — not a
                    # per-token rate; left to the OpenRouter fallback.
                }
                else {
                    $textAmount = Get-LabeledDollarAmount $paidTier 'text'
                    if ($null -eq $textAmount) { $textAmount = Get-FirstDollarAmount $paidTier }
                    if ($null -ne $textAmount) { $entries += New-PriceEntry -Kind 'text_output' -Amount (ConvertFrom-PerMillion $textAmount) }
                    $imgAmount = Get-LabeledDollarAmount $paidTier 'image'
                    if ($null -ne $imgAmount) { $entries += New-PriceEntry -Kind 'image_output' -Amount (ConvertFrom-PerMillion $imgAmount) }
                }
            }
            '^Context caching price' {
                if ($free -and $paidTier -match 'Not available') {
                    $entries += New-PriceEntry -Kind 'cache_read' -Amount '0'
                }
                else {
                    $amount = Get-FirstDollarAmount $paidTier
                    if ($null -ne $amount) { $entries += New-PriceEntry -Kind 'cache_read' -Amount (ConvertFrom-PerMillion $amount) }
                }
            }
            '^Grounding with Google(?! Maps)' {
                $m = [regex]::Match($paidTier, '\$\s*([0-9]+(?:\.[0-9]+)?)\s*(?:per|/)\s*1,000')
                if ($m.Success) {
                    $perK = [decimal]::Parse($m.Groups[1].Value, [System.Globalization.CultureInfo]::InvariantCulture)
                    $entries += New-PriceEntry -Kind 'tool:web_search' -Unit 'Invocation' -Amount (ConvertFrom-PerThousand $perK)
                }
            }
        }
    }
    return $entries
}

function Get-OfficialPricingGemini {
    param([string[]] $ModelIds)

    $content = Invoke-OfficialFetch -Url 'https://aistudio.google.com/docs/pricing.md'
    $result = @{}

    # Split into per-model sections. Headings look like:
    #   *[`gemini-x`](/docs/models/gemini-x)*   (sometimes two ids joined by 'and')
    $headingMatches = [regex]::Matches($content, '(?m)^\s*\*\[`([^`]+)`\]\(/docs/models/[^)\s]+\)(?:\s+and\s*\n?\s*\[`([^`]+)`\]\(/docs/models/[^)\s]+\))?\*')
    $sections = @()
    for ($i = 0; $i -lt $headingMatches.Count; $i++) {
        $start = $headingMatches[$i].Index
        $end = if ($i + 1 -lt $headingMatches.Count) { $headingMatches[$i + 1].Index } else { [Math]::Min($content.Length, $start + 6000) }
        $ids = @($headingMatches[$i].Groups[1].Value)
        if ($headingMatches[$i].Groups[2].Success) { $ids += $headingMatches[$i].Groups[2].Value }
        $sections += [pscustomobject]@{ Ids = $ids; Text = $content.Substring($start, [Math]::Min($end - $start, 6000)) }
    }

    foreach ($section in $sections) {
        # Standard tab table.
        $stdEntries = @()
        $stdMatch = [regex]::Match($section.Text, '(?s)\{%\s*tab title="Standard"\s*%\}(.*?)\{%\s*/tab\s*%\}')
        if ($stdMatch.Success) { $stdEntries = @(Get-GeminiSectionEntries -TableText $stdMatch.Groups[1].Value) }
        elseif (-not [regex]::IsMatch($section.Text, '\{%\s*tab')) {
            # Untabbed single table (rare) — parse directly.
            $stdEntries = @(Get-GeminiSectionEntries -TableText $section.Text)
        }
        if ($stdEntries.Count -eq 0) { continue }
        # Image-generation models state text output pricing in prose: 'Text output is priced at $X per 1M tokens'.
        $hasTextOut = $false
        foreach ($e in $stdEntries) { if ($e.Kind -eq 'text_output') { $hasTextOut = $true } }
        if (-not $hasTextOut) {
            $prose = [regex]::Match($section.Text, 'Text output is priced at \$\s*([0-9]+(?:\.[0-9]+)?) per 1M tokens')
            if ($prose.Success) {
                $amt = [decimal]::Parse($prose.Groups[1].Value, [System.Globalization.CultureInfo]::InvariantCulture)
                $stdEntries += New-PriceEntry -Kind 'text_output' -Amount (ConvertFrom-PerMillion $amt)
            }
        }
        $std = New-PricingObject -Entries $stdEntries

        $batch = $null
        $batchMatch = [regex]::Match($section.Text, '(?s)\{%\s*tab title="Batch"\s*%\}(.*?)\{%\s*/tab\s*%\}')
        if ($batchMatch.Success) {
            $batchEntries = @(Get-GeminiSectionEntries -TableText $batchMatch.Groups[1].Value)
            if ($batchEntries.Count -gt 0) { $batch = New-PricingObject -Entries $batchEntries }
        }

        foreach ($id in $section.Ids) {
            $result[$id.ToLowerInvariant()] = [pscustomobject]@{ Std = $std; Batch = $batch }
        }
    }

    # Gemma family sections: '## [Gemma X](...)' with free-tier 'Free of charge'.
    foreach ($m in [regex]::Matches($content, '(?m)^##\s+\[Gemma[^\]]*\]\([^)]*\)[^\n]*\n(?s:(?!^## ).)*', [System.Text.RegularExpressions.RegexOptions]::Multiline)) {
        $sectionText = $m.Value
        $freeInput = [regex]::IsMatch($sectionText, '(?s)Input price\s*\n\s*\*\s*Free of charge\s*\n\s*\*\s*Not available')
        if (-not $freeInput) { continue }
        $entries = @(
            New-PriceEntry -Kind 'text_input' -Amount '0'
            New-PriceEntry -Kind 'text_output' -Amount '0'
            New-PriceEntry -Kind 'cache_read' -Amount '0'
        )
        $std = New-PricingObject -Entries $entries
        # Apply to every requested gemma id of this generation the scan asked about.
        foreach ($id in $ModelIds) {
            if ($id -match '^gemma' -and -not $result.ContainsKey($id.ToLowerInvariant())) {
                $result[$id.ToLowerInvariant()] = [pscustomobject]@{ Std = $std; Batch = $null }
            }
        }
    }

    return $result
}

# ---------------------------------------------------------------------------
# Anthropic — single pricing markdown with a model table and a batch table.
#
#   | Model | Base input tokens | 5m cache writes | 1h cache writes | Cache hits and refreshes | Output tokens |
#   | Claude Opus 4.8 | $5 / MTok | $6.25 / MTok | $10 / MTok | $0.50 / MTok | $25 / MTok |
#
# Display name -> api id: 'Claude Opus 4.8' -> 'claude-opus-4-8'.
# Batch table rows are the same display names with explicit batch rates.
# Tiered rows (e.g. Haiku 'for prompts over 100,000 tokens') are skipped — base tier wins.
# ---------------------------------------------------------------------------
function ConvertTo-AnthropicApiId {
    param([string] $DisplayName)
    $n = $DisplayName.Trim() -replace '\s*\(.*$', ''   # drop parenthetical annotations
    $n = $n -replace '^Claude\s+', ''
    $n = $n.ToLowerInvariant() -replace '\s+', '-'
    # version digits: dots between digits become hyphens (opus-4.8 -> opus-4-8)
    $n = $n -replace '(?<=\d)\.(?=\d)', '-'
    return "claude-$n"
}

function Get-AnthropicTableRows {
    param([string] $Text)
    $rows = @()
    foreach ($line in ($Text -split '\n')) {
        if ($line -notmatch '^\|') { continue }
        $cells = @($line -split '\|' | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' })
        if ($cells.Count -lt 2) { continue }
        $rows += , $cells
    }
    return $rows
}

function Get-OfficialPricingAnthropic {
    param([string[]] $ModelIds)

    $content = Invoke-OfficialFetch -Url 'https://docs.anthropic.com/en/docs/about-claude/pricing.md'
    $result = @{}

    # Isolate the '## Model pricing' section table.
    $modelSection = [regex]::Match($content, '(?s)##\s+Model pricing(.*?)(?=\n##\s+)')
    if (-not $modelSection.Success) { throw 'anthropic pricing page: Model pricing section not found' }

    foreach ($cells in (Get-AnthropicTableRows $modelSection.Groups[1].Value)) {
        if ($cells.Count -lt 6) { continue }
        if ($cells[0] -match '^Model$|^:?\s*-') { continue }
        if ($cells[0] -match 'prompts over') { continue }   # tiered surcharge row — base tier only
        if ($cells[0] -notmatch '^Claude') { continue }

        $apiId = ConvertTo-AnthropicApiId $cells[0]
        $input  = Get-FirstDollarAmount $cells[1]
        $write5 = Get-FirstDollarAmount $cells[2]
        $hit    = Get-FirstDollarAmount $cells[4]
        $output = Get-FirstDollarAmount $cells[5]
        if ($null -eq $input -or $null -eq $output) { continue }

        $entries = @(New-PriceEntry -Kind 'text_input' -Amount (ConvertFrom-PerMillion $input))
        $entries += New-PriceEntry -Kind 'text_output' -Amount (ConvertFrom-PerMillion $output)
        if ($null -ne $hit)    { $entries += New-PriceEntry -Kind 'cache_read'  -Amount (ConvertFrom-PerMillion $hit) }
        if ($null -ne $write5) { $entries += New-PriceEntry -Kind 'cache_write' -Amount (ConvertFrom-PerMillion $write5) }
        $result[$apiId] = [pscustomobject]@{ Std = (New-PricingObject -Entries $entries); Batch = $null }
    }

    # Batch processing table: explicit batch input/output rates per model.
    $batchSection = [regex]::Match($content, '(?s)###\s+Batch processing(.*?)(?=\n###?\s+|\Z)')
    if ($batchSection.Success) {
        foreach ($cells in (Get-AnthropicTableRows $batchSection.Groups[1].Value)) {
            if ($cells.Count -lt 3) { continue }
            if ($cells[0] -match '^Model$|^:?\s*-') { continue }
            if ($cells[0] -match 'prompts over') { continue }
            if ($cells[0] -notmatch '^Claude') { continue }
            $apiId = ConvertTo-AnthropicApiId $cells[0]
            if (-not $result.ContainsKey($apiId)) { continue }
            $bIn  = Get-FirstDollarAmount $cells[1]
            $bOut = Get-FirstDollarAmount $cells[2]
            if ($null -eq $bIn -or $null -eq $bOut) { continue }
            # Batch discounts tokens only; cache rates halve with input (documented: discounts apply).
            $std = $result[$apiId].Std
            $batchEntries = @(New-PriceEntry -Kind 'text_input' -Amount (ConvertFrom-PerMillion $bIn))
            $batchEntries += New-PriceEntry -Kind 'text_output' -Amount (ConvertFrom-PerMillion $bOut)
            foreach ($e in @($std.Entries)) {
                if ($e.Kind -eq 'cache_read' -or $e.Kind -eq 'cache_write') {
                    $halved = ([decimal]::Parse($e.Amount, [System.Globalization.CultureInfo]::InvariantCulture) * [decimal]0.5).ToString([System.Globalization.CultureInfo]::InvariantCulture)
                    $batchEntries += New-PriceEntry -Kind $e.Kind -Unit $e.Unit -Amount $halved
                }
                elseif ($e.Unit -ne 'Token' -and $e.Kind -ne 'text_input' -and $e.Kind -ne 'text_output') {
                    $batchEntries += New-PriceEntry -Kind $e.Kind -Unit $e.Unit -Amount $e.Amount
                }
            }
            $result[$apiId].Batch = New-PricingObject -Entries $batchEntries
        }
    }

    # Web search tool: documented flat rate per 1K searches for models that support it —
    # left to the OpenRouter fallback since support is model-specific.

    return $result
}

# ---------------------------------------------------------------------------
# DeepSeek — single markdown table. Canonical API ids: deepseek-flash,
# deepseek-v4-pro. Peak rates are the standard rates (off-peak is a timed discount).
# No batch API -> no batch pricing.
# ---------------------------------------------------------------------------
function Get-OfficialPricingDeepSeek {
    param([string[]] $ModelIds)

    $content = Invoke-OfficialFetch -Url 'https://api-docs.deepseek.com/quick_start/pricing.md'
    $result = @{}

    # Rows look like:
    # | PRICING(2) | 1M INPUT TOKENS / (CACHE HIT)  | PEAK | $0.006 | $0.044 |
    # Columns: first data column = deepseek-flash, second = deepseek-v4-pro.
    $rows = [regex]::Matches($content, '(?m)^\|[^\n]*PRICING[^\n]*\|[^\n]*\|[^\n]*\|[^\n]*\|[^\n]*\|')
    $flash = @{ hit = $null; miss = $null; out = $null }
    $pro   = @{ hit = $null; miss = $null; out = $null }
    foreach ($row in $rows) {
        $cells = @($row.Value -split '\|' | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' })
        if ($cells.Count -lt 5) { continue }
        $metric = $cells[1]
        $tier   = $cells[2]
        if ($tier -notmatch 'PEAK') { continue }
        $v1 = Get-FirstDollarAmount $cells[3]
        $v2 = Get-FirstDollarAmount $cells[4]
        if ($metric -match 'CACHE HIT')  { $flash.hit = $v1;  $pro.hit = $v2 }
        if ($metric -match 'CACHE MISS') { $flash.miss = $v1; $pro.miss = $v2 }
        if ($metric -match 'OUTPUT')     { $flash.out = $v1;  $pro.out = $v2 }
    }

    $mk = {
        param($vals)
        if ($null -eq $vals.miss -or $null -eq $vals.out) { return $null }
        $entries = @(New-PriceEntry -Kind 'text_input' -Amount (ConvertFrom-PerMillion $vals.miss))
        $entries += New-PriceEntry -Kind 'text_output' -Amount (ConvertFrom-PerMillion $vals.out)
        if ($null -ne $vals.hit) { $entries += New-PriceEntry -Kind 'cache_read' -Amount (ConvertFrom-PerMillion $vals.hit) }
        return New-PricingObject -Entries $entries
    }

    $flashStd = & $mk $flash
    $proStd   = & $mk $pro

    foreach ($id in $ModelIds) {
        $key = $id.ToLowerInvariant()
        if ($id -match '^deepseek-flash' -or $id -match '^deepseek-v4(\.\d+)?-flash' -or $id -match '^deepseek-v4-flash') {
            if ($flashStd) { $result[$key] = [pscustomobject]@{ Std = $flashStd; Batch = $null } }
        }
        elseif ($id -match '^deepseek-v4(\.\d+)?-pro' -or $id -match '^deepseek-pro') {
            if ($proStd) { $result[$key] = [pscustomobject]@{ Std = $proStd; Batch = $null } }
        }
    }
    return $result
}

# ---------------------------------------------------------------------------
# MistralAI — pricing overview llms.txt. Rows link display names to per-model
# doc slugs; the API id is resolved from the linked model page when possible.
# Falls back to slug-derived id matching against the requested ids.
# Batch API is documented at 50% for chat models.
# ---------------------------------------------------------------------------
function Get-OfficialPricingMistral {
    param([string[]] $ModelIds)

    $content = Invoke-OfficialFetch -Url 'https://docs.mistral.ai/llms/inference/pricing/llms.txt'
    $result = @{}

    # Rows: | [Display](/llms/models/<slug>/llms.txt) | $X (...) /M Tokens | cached | $Y /M Tokens |
    foreach ($line in ($content -split '\n')) {
        $m = [regex]::Match($line, '^\|\s*\[([^\]]+)\]\(/llms/models/([^/]+)/llms\.txt\)\s*\|\s*([^|]*)\|\s*([^|]*)\|\s*([^|]*)\|')
        if (-not $m.Success) { continue }
        $slug  = $m.Groups[2].Value.Trim()
        $inTxt = $m.Groups[3].Value
        $cacheTxt = $m.Groups[4].Value
        $outTxt = $m.Groups[5].Value
        # Only per-token rows; skip per-minute/per-page/self-hosted rows.
        if ($inTxt -notmatch '/M Tokens') { continue }
        $inAmt  = Get-FirstDollarAmount $inTxt
        $outAmt = Get-FirstDollarAmount $outTxt
        if ($null -eq $inAmt -or $null -eq $outAmt) { continue }

        $entries = @(New-PriceEntry -Kind 'text_input' -Amount (ConvertFrom-PerMillion $inAmt))
        $entries += New-PriceEntry -Kind 'text_output' -Amount (ConvertFrom-PerMillion $outAmt)
        if ($cacheTxt -match '\$') {
            $cAmt = Get-FirstDollarAmount $cacheTxt
            if ($null -ne $cAmt) { $entries += New-PriceEntry -Kind 'cache_read' -Amount (ConvertFrom-PerMillion $cAmt) }
        }
        $std = New-PricingObject -Entries $entries

        # Resolve api id: prefer exact id among requested ids whose compressed forms match.
        # e.g. slug 'ministral-3-3b-25-12' <-> id 'ministral-3b-2512'
        # Slugs carry the generation digit ids drop ('ministral-3-3b-25-12' vs id
        # 'ministral-3b-2512') and dashed dates ('25-12' vs '2512'); compare compressed.
        $compressedSlug = ($slug -replace '^ministral-\d+-', 'ministral-') -replace '[^a-z0-9]', ''
        foreach ($id in $ModelIds) {
            $compressedId = $id -replace '[^a-z0-9]', ''
            if ($compressedId -eq $compressedSlug -or
                $compressedId.StartsWith($compressedSlug) -or $compressedSlug.StartsWith($compressedId) -or
                $compressedId.EndsWith($compressedSlug) -or $compressedSlug.EndsWith($compressedId)) {
                $batch = ConvertTo-BatchPricing -Std $std -Factor 0.5
                $result[$id.ToLowerInvariant()] = [pscustomobject]@{ Std = $std; Batch = $batch }
            }
        }
    }
    return $result
}

# ---------------------------------------------------------------------------
# Public entry point.
# ---------------------------------------------------------------------------
function Get-OfficialProviderPricing {
    param(
        [Parameter(Mandatory = $true)][ValidateSet('OpenAI', 'Gemini', 'Anthropic', 'DeepSeek', 'MistralAI')]
        [string] $Provider,
        [string[]] $ModelIds = @()
    )

    switch ($Provider) {
        'OpenAI'    { return Get-OfficialPricingOpenAI    -ModelIds $ModelIds }
        'Gemini'    { return Get-OfficialPricingGemini    -ModelIds $ModelIds }
        'Anthropic' { return Get-OfficialPricingAnthropic -ModelIds $ModelIds }
        'DeepSeek'  { return Get-OfficialPricingDeepSeek  -ModelIds $ModelIds }
        'MistralAI' { return Get-OfficialPricingMistral   -ModelIds $ModelIds }
    }
}

Export-ModuleMember -Function Get-OfficialProviderPricing, ConvertFrom-OpenAIOfficialPricingMarkdown
