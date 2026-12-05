# TAP COMPARE: send the same read-only requests to a baseline and a candidate
# instance, diff the responses after removing volatile fields.
#
# Parameters:
#   -BaselineUrl   Base URL of the baseline instance (default: http://127.0.0.1:5101)
#   -CandidateUrl  Base URL of the candidate instance (default: http://127.0.0.1:5102)
#   -RequestsFile  JSON array of request descriptors (default: requests.json next to this script)
#   -IgnorePaths   Property names (case-insensitive) to ignore; a path segment whose
#                  original name ends in "Date" or "At" (case-sensitive) is always ignored
#                  (default: traceId, timestamp, generatedAt)
#   -KeepGuids     Disable GUID placeholder normalisation (default: off; with the switch,
#                  raw GUIDs are compared as-is). By default every GUID string in a response
#                  is replaced with "<guid-N>" (N = order of first appearance of that GUID in
#                  this response, per response), so two instances of the same build whose
#                  seeded rows got random GUIDs still MATCH while references to the same
#                  entity keep the same placeholder.
#   -VolatilePatterns  Regex patterns (case-sensitive, used with [regex]::Replace) that mark
#                  per-instance volatile strings. Each matching string is replaced with the
#                  pattern rewritten to put "<rand>" in place of the volatile part, e.g. the
#                  default pattern '^(test_[A-Za-z0-9-]+_)[0-9a-f]{8}$' turns
#                  "test_tap-e5_e43ab764" into "test_tap-e5_<rand>". Reason: /api/test-support
#                  appends a random 8-hex suffix to every seeded user name, so each instance
#                  reports different user names for the same logical seed.
#
# Exit code: 0 when every request MATCHES, 1 when any DIFF is found.
[CmdletBinding()]
param(
    [string] $BaselineUrl = "http://127.0.0.1:5101",
    [string] $CandidateUrl = "http://127.0.0.1:5102",
    [string] $RequestsFile = (Join-Path $PSScriptRoot "requests.json"),
    [string[]] $IgnorePaths = @("traceId", "timestamp", "generatedAt"),
    [string[]] $VolatilePatterns = @('^(test_[A-Za-z0-9-]+_)[0-9a-f]{8}$'),
    [switch] $KeepGuids
)

$ErrorActionPreference = "Stop"
$ignoreNames = @($IgnorePaths | ForEach-Object { $_.ToLowerInvariant() })

function Get-IsIgnoredName([string] $name) {
    $lower = $name.ToLowerInvariant()
    if ($lower -in $ignoreNames) { return $true }
    return ($name.EndsWith("Date", [StringComparison]::Ordinal) -or $name.EndsWith("At", [StringComparison]::Ordinal))
}

function Get-TryParseJsonString($value) {
    if ($value -isnot [string]) { return $null }
    $trimmed = $value.Trim()
    if ($trimmed.Length -lt 2) { return $null }
    if (-not ($trimmed.StartsWith("{") -or $trimmed.StartsWith("["))) { return $null }
    try { return ($trimmed | ConvertFrom-Json -AsHashtable -Depth 50) }
    catch { return $null }
}

function Remove-IgnoredKeys($value) {
    if ($null -eq $value) { return $null }
    if ($value -is [System.Collections.IDictionary]) {
        $keys = @($value.Keys)
        foreach ($key in $keys) {
            if (Get-IsIgnoredName ([string] $key)) { $value.Remove($key) }
            else { $value[$key] = Remove-IgnoredKeys $value[$key] }
        }
        return $value
    }
    $parsed = Get-TryParseJsonString $value
    if ($parsed -ne $null) { return (Remove-IgnoredKeys $parsed) }
    if ($value -is [System.Collections.IEnumerable] -and $value -isnot [string]) {
        return @($value | ForEach-Object { Remove-IgnoredKeys $_ })
    }
    return $value
}

$guidPattern = '^[0-9a-fA-F]{8}-([0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12}$'

function Convert-GuidsToPlaceholders($value, [hashtable] $map) {
    if ($null -eq $value) { return $value }
    if ($value -is [System.Collections.IDictionary]) {
        $keys = @($value.Keys)
        foreach ($key in $keys) {
            $value[$key] = Convert-GuidsToPlaceholders $value[$key] $map
        }
        return $value
    }
    $parsed = Get-TryParseJsonString $value
    if ($parsed -ne $null) { return (Convert-GuidsToPlaceholders $parsed $map) }
    if ($value -is [System.Collections.IEnumerable] -and $value -isnot [string]) {
        return @($value | ForEach-Object { Convert-GuidsToPlaceholders $_ $map })
    }
    if ($value -is [string] -and $value -match $guidPattern) {
        $key = $value.ToLowerInvariant()
        if (-not $map.Contains($key)) { $map[$key] = "<guid-$($map.Count + 1)>" }
        return $map[$key]
    }
    return $value
}

function Replace-VolatileStrings($value, [string[]] $patterns) {
    if ($null -eq $value) { return $value }
    if ($value -is [System.Collections.IDictionary]) {
        $keys = @($value.Keys)
        foreach ($key in $keys) {
            $value[$key] = Replace-VolatileStrings $value[$key] $patterns
        }
        return $value
    }
    $parsed = Get-TryParseJsonString $value
    if ($parsed -ne $null) { return (Replace-VolatileStrings $parsed $patterns) }
    if ($value -is [System.Collections.IEnumerable] -and $value -isnot [string]) {
        return @($value | ForEach-Object { Replace-VolatileStrings $_ $patterns })
    }
    if ($value -is [string]) {
        foreach ($pattern in $patterns) {
            $value = [regex]::Replace($value, $pattern, '${1}<rand>')
        }
        return $value
    }
    return $value
}

function Get-CanonicalJson($value) {
    $json = $value | ConvertTo-Json -Depth 50 -Compress
    return $json
}

function Get-IsScalar($value) {
    if ($null -eq $value) { return $true }
    if ($value -is [string]) { return $true }
    if ($value -is [System.Collections.IDictionary]) { return $false }
    if ($value -is [System.Collections.IEnumerable]) { return $false }
    return $true
}

function Get-FirstDifferingPath($baseline, $candidate) {
    $bIsDict = $baseline -is [System.Collections.IDictionary]
    $cIsDict = $candidate -is [System.Collections.IDictionary]
    if ($bIsDict -ne $cIsDict) { return "(type: dict vs scalar)" }
    if ($bIsDict) {
        $allKeys = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
        foreach ($k in $baseline.Keys) { [void] $allKeys.Add([string] $k) }
        foreach ($k in $candidate.Keys) { [void] $allKeys.Add([string] $k) }
        foreach ($k in @($allKeys | Sort-Object)) {
            if (-not $candidate.Contains($k)) { return "$k (missing in candidate)" }
            if (-not $baseline.Contains($k)) { return "$k (missing in baseline)" }
            $sub = Get-FirstDifferingPath $baseline[$k] $candidate[$k]
            if ($sub -ne $null) { return "$k/$sub" }
        }
        return $null
    }
    $bIsArr = (-not (Get-IsScalar $baseline))
    $cIsArr = (-not (Get-IsScalar $candidate))
    if ($bIsArr -ne $cIsArr) { return "(type: array vs scalar)" }
    if ($bIsArr) {
        $bArr = @($baseline); $cArr = @($candidate)
        if ($bArr.Count -ne $cArr.Count) { return "(array length $bArr vs $cArr)" }
        for ($i = 0; $i -lt $bArr.Count; $i++) {
            $sub = Get-FirstDifferingPath $bArr[$i] $cArr[$i]
            if ($sub -ne $null) { return "[$i]/$sub" }
        }
        return $null
    }
    if ("$baseline" -ne "$candidate") {
        $bTrunc = ([string] $baseline); $cTrunc = ([string] $candidate)
        if ($bTrunc.Length -gt 60) { $bTrunc = $bTrunc.Substring(0, 60) + "..." }
        if ($cTrunc.Length -gt 60) { $cTrunc = $cTrunc.Substring(0, 60) + "..." }
        return "(value $bTrunc vs $cTrunc)"
    }
    return $null
}

function Get-CapturedResponse($baseUrl, $request) {
    $statusCode = 0
    $body = $null
    if ($null -ne $request.Body) { $body = $request.Body | ConvertTo-Json -Depth 20 -Compress }
    try {
        $response = Invoke-WebRequest -Uri ($baseUrl + $request.Url) -Method $request.Method `
            -ContentType "application/json" -Body $body -UseBasicParsing
        $statusCode = [int] $response.StatusCode
        $content = $response.Content
    }
    catch {
        $statusCode = [int] ($_.Exception.Response.StatusCode.value__)
        $content = $_.ErrorRecord.Exception.Message
    }
    return @{ Status = $statusCode; Content = $content }
}

function Get-ParsedJson($content) {
    $trimmed = $content.Trim()
    if ($trimmed -eq "" -or -not ($trimmed.StartsWith("{") -or $trimmed.StartsWith("["))) {
        return $content
    }
    return ($trimmed | ConvertFrom-Json -AsHashtable -Depth 50)
}

$requests = (Get-Content -Raw -Path $RequestsFile) | ConvertFrom-Json
$diffCount = 0
foreach ($request in $requests) {
    $name = [string] $request.Name
    $baseline = Get-CapturedResponse $BaselineUrl $request
    $candidate = Get-CapturedResponse $CandidateUrl $request
    if ($baseline.Status -ne $candidate.Status) {
        Write-Host "DIFF  $name (status ${baseline.Status} vs ${candidate.Status})"
        $diffCount++
        continue
    }
    $b = Remove-IgnoredKeys (Get-ParsedJson $baseline.Content)
    $c = Remove-IgnoredKeys (Get-ParsedJson $candidate.Content)
    if (-not $KeepGuids) {
        $b = Convert-GuidsToPlaceholders $b @{}
        $c = Convert-GuidsToPlaceholders $c @{}
    }
    $b = Replace-VolatileStrings $b $VolatilePatterns
    $c = Replace-VolatileStrings $c $VolatilePatterns
    $bJson = Get-CanonicalJson $b
    $cJson = Get-CanonicalJson $c
    if ($bJson -eq $cJson) {
        Write-Host "MATCH $name"
        continue
    }
    $path = Get-FirstDifferingPath $b $c
    Write-Host "DIFF  $name (first difference at: $path)"
    $diffCount++
}

if ($diffCount -gt 0) {
    Write-Host "TAP COMPARE: $diffCount diff(s) found."
    exit 1
}
Write-Host "TAP COMPARE: all requests matched."
exit 0
