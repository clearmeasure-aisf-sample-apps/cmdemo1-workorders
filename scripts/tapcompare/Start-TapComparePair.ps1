# Starts TWO local UI.Server instances (same Release build) on 127.0.0.1:5101/:5102 with
# separate SQLite databases, seeds identical data into both via /api/test-support, runs
# Compare-ApiResponses.ps1, stops both servers and exits with the compare exit code.
[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$serverDir = Join-Path $repoRoot "src/UI/Server"
$baselineUrl = "http://127.0.0.1:5101"
$candidateUrl = "http://127.0.0.1:5102"
$secret = [guid]::NewGuid().ToString()
$tempRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("tapcompare-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $tempRoot -Force | Out-Null
$serverProcesses = @()

function Stop-ProcessTree($process) {
    if ($null -eq $process) { return }
    if (-not $process.HasExited) {
        $process.Kill($true) 2>$null
        $process.WaitForExit(15000) | Out-Null
    }
    try { $process.Dispose() } catch {}
}

try {
    function Start-ServerInstance($port, $dbFile) {
        $env = @{}
        $env["ASPNETCORE_ENVIRONMENT"] = "Development"
        $env["ConnectionStrings__SqlConnectionString"] = "Data Source=$dbFile"
        $env["ApiKeyAuthentication__Enabled"] = "false"
        $env["DISABLE_AUTO_CANCEL_AGENT"] = "true"
        $env["TestSupport__Enabled"] = "true"
        $env["TestSupport__Secret"] = $secret
        $exe = Join-Path $serverDir "bin/Release/net10.0/ClearMeasure.Bootcamp.UI.Server"
        $psi = New-Object System.Diagnostics.ProcessStartInfo
        $psi.FileName = $exe
        $psi.Arguments = "--urls=http://127.0.0.1:$port"
        $psi.WorkingDirectory = $serverDir
        $psi.UseShellExecute = $false
        foreach ($key in $env.Keys) { $psi.Environment[$key] = $env[$key] }
        $process = New-Object System.Diagnostics.Process
        $process.StartInfo = $psi
        $process.Start() | Out-Null
        Write-Host "Started UI.Server on port $port (pid $($process.Id), db $dbFile)"
        return $process
    }

    $baselineDb = Join-Path $tempRoot "tap1.db"
    $candidateDb = Join-Path $tempRoot "tap2.db"
    $serverProcesses = @()
    $serverProcesses += Start-ServerInstance 5101 $baselineDb
    $serverProcesses += Start-ServerInstance 5102 $candidateDb

    $client = [System.Net.Http.HttpClient]::new()
    $client.Timeout = [TimeSpan]::FromSeconds(60)
    $headers = @{ "X-Test-Support-Secret" = $secret }

    function Wait-ForUrl($url) {
        for ($attempt = 0; $attempt -lt 90; $attempt++) {
            try {
                $response = $client.GetAsync($url).GetAwaiter().GetResult()
                if ($response.IsSuccessStatusCode) { return }
            } catch {}
            Start-Sleep -Seconds 1
        }
        throw "Server at $url did not become ready in 90 seconds."
    }

    function Post-TestSupport($baseUrl, $path, $payload) {
        $json = $payload | ConvertTo-Json -Depth 10 -Compress
        $content = [System.Net.Http.StringContent]::new($json, [System.Text.Encoding]::Utf8, "application/json")
        $content.Headers.Add("X-Test-Support-Secret", $secret)
        $response = $client.PostAsync("$baseUrl/api/test-support/$path", $content).GetAwaiter().GetResult()
        if (-not $response.IsSuccessStatusCode) {
            $body = ($response.Content.ReadAsStringAsync()).GetAwaiter().GetResult()
            throw "Test-support POST $baseUrl/api/test-support/$path failed: $([int]$response.StatusCode) $body"
        }
        $text = ($response.Content.ReadAsStringAsync()).GetAwaiter().GetResult()
        if ($text.Trim() -eq "") { return $null }
        return ($text | ConvertFrom-Json -AsHashtable -Depth 20)
    }

    Wait-ForUrl $baselineUrl
    Wait-ForUrl $candidateUrl

    $employees = @(
        @{ TestTag = "tap-e1"; FirstName = "Ada"; LastName = "Lovelace" },
        @{ TestTag = "tap-e2"; FirstName = "Alan"; LastName = "Turing" },
        @{ TestTag = "tap-e3"; FirstName = "Grace"; LastName = "Hopper" },
        @{ TestTag = "tap-e4"; FirstName = "Katherine"; LastName = "Johnson" },
        @{ TestTag = "tap-e5"; FirstName = "Edsger"; LastName = "Dijkstra" }
    )
    foreach ($url in @($baselineUrl, $candidateUrl)) {
        $userNames = @()
        foreach ($employee in $employees) {
            $created = Post-TestSupport $url "employees" $employee
            # OrderedDictionary keys are case-sensitive; the DTO serializes camelCase "userName".
            $userNames += [string] $created["userName"]
        }
        for ($i = 1; $i -le 20; $i++) {
            $creator = $userNames[($i - 1) % 5]
            $payload = @{
                TestTag = "tap-wo$i"
                CreatorUserName = $creator
                Title = "TAP compare order $i"
                Description = "Seeded by Start-TapComparePair.ps1"
                Number = "TAP$i"
            }
            if ($i % 3 -eq 0) { $payload["Priority"] = "High" }
            if ($i % 4 -eq 0) { $payload["RoomNumber"] = "10$i" }
            Post-TestSupport $url "work-orders" $payload
        }
        Write-Host "Seeded $url with 5 employees and 20 work orders."
    }

    $compareScript = Join-Path $PSScriptRoot "Compare-ApiResponses.ps1"
    & pwsh -NoProfile -File $compareScript -BaselineUrl $baselineUrl -CandidateUrl $candidateUrl
    $exitCode = $LASTEXITCODE
}
finally {
    foreach ($process in $serverProcesses) { Stop-ProcessTree $process }
    if ($exitCode -ne 0) {
        Write-Host "TAP COMPARE failed (exit $exitCode). Keeping server logs in $tempRoot"
    } else {
        try { Remove-Item $tempRoot -Recurse -Force -ErrorAction SilentlyContinue } catch {}
    }
}
exit $exitCode
