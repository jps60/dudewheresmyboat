$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
$env:GIT_TERMINAL_PROMPT = '0'
$env:GCM_INTERACTIVE = 'Never'
$credentialResult = "protocol=https`nhost=github.com`n`n" | git -c credential.interactive=never credential fill 2>$null
if ($LASTEXITCODE -ne 0) { throw 'GitHub login is required.' }
$credentialFields = @{}
foreach ($line in $credentialResult) {
    if ($line -match '^([^=]+)=(.*)$') { $credentialFields[$matches[1]] = $matches[2] }
}
if (-not $credentialFields.password) { throw 'GitHub login did not provide a credential.' }
$headers = @{ Authorization = ('Bearer ' + $credentialFields.password); Accept = 'application/vnd.github+json'; 'User-Agent' = 'DudeWheresMyBoat-publish'; 'X-GitHub-Api-Version' = '2022-11-28' }
$account = Invoke-RestMethod -Uri 'https://api.github.com/user' -Headers $headers
if ($account.login -ne 'jps60') { throw ('Expected jps60, authenticated as ' + $account.login) }
$repoApi = 'https://api.github.com/repos/jps60/dudewheresmyboat'
$repository = $null
try { $repository = Invoke-RestMethod -Uri $repoApi -Headers $headers }
catch { if ([int]$_.Exception.Response.StatusCode -ne 404) { throw } }
if (-not $repository) {
    $body = @{ name = 'dudewheresmyboat'; description = 'Swiftfingers standalone fork of DFG DudeWheresMyBoat, with custom vehicle icons, hex colors and local-only map pins.'; private = $false; auto_init = $false } | ConvertTo-Json
    $repository = Invoke-RestMethod -Method Post -Uri 'https://api.github.com/user/repos' -Headers $headers -ContentType 'application/json' -Body $body
    Write-Output ('Created public repository: ' + $repository.html_url)
} elseif ($repository.private) {
    throw 'A private repository already uses this name; it was not modified.'
}
if ($repository.private) { throw 'Repository is still private.' }
$remoteUrl = 'https://github.com/jps60/dudewheresmyboat.git'
$remoteNames = @(git remote)
if ($remoteNames -contains 'origin') {
    if ((git remote get-url origin) -ne $remoteUrl) { throw 'An unexpected origin is configured; it was not changed.' }
} else { git remote add origin $remoteUrl }
git -c credential.interactive=never push --set-upstream origin main
if ($LASTEXITCODE -ne 0) { throw 'Git push failed. No force push was attempted.' }
$head = git rev-parse HEAD
$branch = Invoke-RestMethod -Uri ($repoApi + '/branches/main') -Headers $headers
if ($branch.commit.sha -ne $head) { throw 'Remote main does not match the local commit.' }
if ($repository.default_branch -ne 'main') {
    $repository = Invoke-RestMethod -Method Patch -Uri $repoApi -Headers $headers -ContentType 'application/json' -Body '{"default_branch":"main"}'
}
$publicRepository = Invoke-RestMethod -Uri $repoApi -Headers @{ Accept = 'application/vnd.github+json'; 'User-Agent' = 'DudeWheresMyBoat-public-check' }
if ($publicRepository.private) { throw 'Public visibility verification failed.' }
Write-Output ('Verified public repository: ' + $publicRepository.html_url)
Write-Output ('Verified pushed commit: ' + $head)
