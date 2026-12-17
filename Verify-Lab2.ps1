param([Parameter(Mandatory=$true)][ValidateSet(1,2,3)][int]$Part)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$results = Join-Path $PSScriptRoot ("Lab2-Results\Part" + $Part + "-" + (Get-Date -Format 'yyyyMMdd-HHmmssfff'))
New-Item -ItemType Directory -Path $results | Out-Null
Start-Transcript -Path (Join-Path $results 'result.txt') | Out-Null
try {
    Write-Host "LAB 2 - PART $Part"
    dotnet --version
    if ($LASTEXITCODE -ne 0) { throw '.NET SDK not found' }
    $project = "Lab2_Part$Part"
    $projectPath = Join-Path $PSScriptRoot "$project\$project.csproj"
    dotnet build $projectPath --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
    $dll = Join-Path $PSScriptRoot "$project\bin\Debug\net10.0\$project.dll"
    if ($Part -eq 1) {
        $env:LAB2_LOG = Join-Path $results 'lab2.log'
        dotnet $dll
        if ($LASTEXITCODE -ne 0) { throw 'Part 1 failed' }
        if (!(Test-Path $env:LAB2_LOG)) { throw 'FileLogger output missing' }
    }
    elseif ($Part -eq 2) {
        $env:LAB2_LIBRARY_DB = "Data Source=$(Join-Path $results 'library.db')"
        dotnet $dll
        if ($LASTEXITCODE -ne 0) { throw 'Part 2 failed' }
    }
    else {
        Add-Type -AssemblyName System.Net.Http
        $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
        $listener.Start()
        $port = $listener.LocalEndpoint.Port
        $listener.Stop()
        $base = "http://127.0.0.1:$port"
        $env:ConnectionStrings__Users = "Data Source=$(Join-Path $results 'users.db')"
        $env:ASPNETCORE_ENVIRONMENT = 'Development'
        $server = Start-Process -FilePath 'dotnet' -ArgumentList @(('"' + $dll + '"'), '--urls', $base) -WorkingDirectory $results -RedirectStandardOutput (Join-Path $results 'server.log') -RedirectStandardError (Join-Path $results 'server-errors.log') -PassThru -WindowStyle Hidden
        $client = [System.Net.Http.HttpClient]::new()
        $client.Timeout = [TimeSpan]::FromSeconds(5)

        function Invoke-Api($method, $path, $payload, $expected) {
            $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::new($method), "$base$path")
            if ($null -ne $payload) {
                $json = ConvertTo-Json -InputObject $payload -Compress
                $request.Content = [System.Net.Http.StringContent]::new($json, [System.Text.Encoding]::UTF8, 'application/json')
            }
            $response = $null
            try {
                $response = $client.SendAsync($request).GetAwaiter().GetResult()
                $body = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                $status = [int]$response.StatusCode
                Write-Host "$method $path -> HTTP $status"
                if ($null -ne $payload) { Write-Host "Request: $json" }
                Write-Host "Response: $body"
                if ($status -ne $expected) { throw "Expected HTTP $expected, got $status" }
                return ($body | ConvertFrom-Json)
            }
            finally {
                if ($response) { $response.Dispose() }
                $request.Dispose()
            }
        }

        try {
            $ready = $false
            for ($i = 0; $i -lt 40; $i++) {
                if ($server.HasExited) { throw 'API process exited; see server logs' }
                try {
                    $probe = $client.GetAsync("$base/user/999999").GetAwaiter().GetResult()
                    $ready = ([int]$probe.StatusCode -eq 404)
                    $probe.Dispose()
                    if ($ready) { break }
                } catch { }
                Start-Sleep -Milliseconds 500
            }
            if (!$ready) { throw 'API did not start' }
            $sha = [System.Security.Cryptography.SHA256]::Create()
            try { $hash = ([BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes('lab2-example')))).Replace('-','').ToLowerInvariant() }
            finally { $sha.Dispose() }
            $created = Invoke-Api POST '/user' @{ Login = 'example_user'; PassHash = $hash } 201
            $id = $created.id
            $read = Invoke-Api GET "/user/$id" $null 200
            if ($read.login -ne 'example_user' -or ($read.PSObject.Properties.Name -contains 'passHash')) { throw 'GET response invalid' }
            $null = Invoke-Api PUT "/user/$id" @{ Login = 'updated_user'; PassHash = $hash } 200
            $read = Invoke-Api GET "/user/$id" $null 200
            if ($read.login -ne 'updated_user') { throw 'UPDATE did not persist' }
            $null = Invoke-Api POST '/user' @{ Login = 'updated_user'; PassHash = $hash } 409
            $other = Invoke-Api POST '/user' @{ Login = 'other_user'; PassHash = $hash } 201
            $null = Invoke-Api PUT "/user/$($other.id)" @{ Login = 'updated_user'; PassHash = $hash } 409
            $null = Invoke-Api POST '/user' @{ Login = ''; PassHash = $hash } 400
            $null = Invoke-Api POST '/user' @{ Login = 'invalid_hash'; PassHash = 'plain-text' } 400
            $null = Invoke-Api DELETE "/user/$id" $null 200
            $null = Invoke-Api GET "/user/$id" $null 404
        }
        finally {
            $client.Dispose()
            if (!$server.HasExited) { Stop-Process -Id $server.Id -Force }
            $server.Dispose()
        }
    }
    Write-Host "PART $Part PASSED" -ForegroundColor Green
    Write-Host "Results: $results"
}
finally {
    Remove-Item Env:LAB2_LOG, Env:LAB2_LIBRARY_DB, Env:ConnectionStrings__Users -ErrorAction SilentlyContinue
    Stop-Transcript | Out-Null
}
