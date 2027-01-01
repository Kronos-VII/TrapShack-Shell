# Builds the app, saves changes to GitHub and publishes releases. Started by "TrapShack-Tools.cmd".
# Without an action it shows a menu. This file only uses ASCII, which Windows PowerShell 5.1 needs.
param(
    [ValidateSet('menu', 'run', 'save', 'release', 'installer')]
    [string]$Action = 'menu',
    [string]$Message,    # save: what changed
    [string]$Version,    # release: a number such as 1.2.0, instead of the next one
    [string]$Notes,      # release: what's new
    [switch]$Yes         # don't ask anything, use the suggestions
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$output = Join-Path $root 'Output'
$release = Join-Path $output 'Release'
$staging = Join-Path $output 'Staging'
$packages = Join-Path $output 'Packages'
$versionFile = Join-Path $root 'src\SolutionAssemblyInfo.cs'
$branch = 'main'

Set-Location -LiteralPath $root
$repository = [regex]::Match((Get-Content 'src\TrapShack.Shell.Infrastructure\Constant.cs' -Raw), 'GitHubRepository = "([^"]+)"').Groups[1].Value

#region Helpers

function Write-Step($text) { Write-Host "`n> $text" -ForegroundColor Red }

function Write-Done($text) { Write-Host "`n$text" -ForegroundColor Green }

# Runs a program and stops when it fails
function Invoke-Program([scriptblock]$command, $problem) {
    & $command | Out-Host
    if ($LASTEXITCODE -ne 0) { throw $problem }
}

function Read-Answer($question, $default) {
    if ($Yes) { return $default }
    $answer = Read-Host $question
    if ([string]::IsNullOrWhiteSpace($answer)) { return $default }
    return $answer.Trim()
}

function Confirm-Step($question) {
    return $Yes -or (Read-Host "$question [Y/n]") -notmatch '^\s*n'
}

function Assert-Tool($name, $url) {
    if (-not (Get-Command $name -ErrorAction SilentlyContinue)) {
        throw "$name isn't installed. Get it from $url and start this again."
    }
}

function Write-TextFile($path, $text, $withBom) {
    [IO.File]::WriteAllText($path, $text, (New-Object Text.UTF8Encoding $withBom))
}

#endregion

#region Build

function Stop-App {
    $running = @(Get-Process 'TrapShack.Shell' -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -and $_.Path.StartsWith($output, [StringComparison]::OrdinalIgnoreCase) })
    if (-not $running) { return }

    Write-Host 'Closing the running app, because its files get replaced.'
    $running | ForEach-Object { $_.Kill(); $_.WaitForExit() }
}

function Build-App {
    Assert-Tool 'dotnet' 'https://dotnet.microsoft.com/download'
    Stop-App

    Write-Step 'Building the app (about a minute)'
    # Start empty so that files of removed components don't stay. UserData has the settings of a portable copy.
    if (Test-Path $release) { Get-ChildItem $release -Force | Where-Object Name -ne 'UserData' | Remove-Item -Recurse -Force }
    Invoke-Program { dotnet build TrapShack.Shell.sln -c Release --nologo -v q -clp:ErrorsOnly } 'The build failed, see the errors above.'
}

function Test-App {
    Write-Step 'Running the tests'
    Invoke-Program { dotnet test TrapShack.Shell.sln -c Release --no-build --nologo -v q } 'A test failed, see above. Nothing was uploaded.'
}

function New-Installer($version, $previousTag) {
    Write-Step 'Collecting the files'
    foreach ($folder in $staging, $packages) {
        if (Test-Path $folder) { Remove-Item $folder -Recurse -Force }
        New-Item $folder -ItemType Directory | Out-Null
    }
    robocopy $release $staging /E /XD UserData /XF *.xml /NFL /NDL /NJH /NJS /NP /MT:8 | Out-Null
    if ($LASTEXITCODE -ge 8) { throw 'Copying the build failed.' }

    # Includes .NET, so that people don't have to install it. A backslash before the closing quote would break paths with spaces.
    Invoke-Program {
        dotnet publish src\TrapShack.Shell\TrapShack.Shell.csproj -c Release -r win-x64 --self-contained `
            "-p:OutputPath=$staging/" "-p:PublishDir=$staging/" --nologo -v q -clp:ErrorsOnly
    } 'Preparing the files failed, see the errors above.'

    # The plugins use the libraries of the app when they have the same version
    Get-ChildItem "$staging\Plugins" -Filter *.dll -Recurse | ForEach-Object {
        $shared = Get-Item (Join-Path $staging $_.Name) -ErrorAction SilentlyContinue
        if ($shared -and $shared.VersionInfo.FileVersion -eq $_.VersionInfo.FileVersion) { Remove-Item $_.FullName }
    }

    Write-Step 'Making the installer'
    # The packaging tool has to match the version of the update library
    $vpkVersion = [regex]::Match((Get-Content 'src\TrapShack.Shell.Core\TrapShack.Shell.Core.csproj' -Raw), 'Include="Velopack" Version="([^"]+)"').Groups[1].Value
    $tools = Join-Path $output "Tools\vpk-$vpkVersion"
    if (-not (Test-Path "$tools\vpk.exe")) {
        Invoke-Program { dotnet tool install vpk --version $vpkVersion --tool-path $tools } "Couldn't install the packaging tool."
    }
    if ($previousTag) {
        # With the previous version, an update only has to download what changed
        gh release download $previousTag --repo $repository --pattern '*-full.nupkg' --dir $packages
        if ($LASTEXITCODE -ne 0) { Write-Host "Couldn't get $previousTag. This update will be a full download." -ForegroundColor Yellow }
    }

    $rollForward = $env:DOTNET_ROLL_FORWARD
    $env:DOTNET_ROLL_FORWARD = 'LatestMajor'
    try {
        Invoke-Program {
            & "$tools\vpk.exe" pack --packId TrapShackShell --packVersion $version --packTitle 'TrapShack Shell' `
                --packAuthors TrapShack --runtime win-x64 --packDir $staging --mainExe TrapShack.Shell.exe `
                --icon src\TrapShack.Shell\Resources\app.ico --outputDir $packages
        } 'Making the installer failed, see above.'
    } finally { $env:DOTNET_ROLL_FORWARD = $rollForward }

    Move-Item "$packages\TrapShackShell-win-Setup.exe" "$packages\TrapShack-Shell-Setup.exe"
    Move-Item "$packages\TrapShackShell-win-Portable.zip" "$packages\TrapShack-Shell-Portable.zip"

    # With a UserData folder, the app keeps its settings next to itself
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::Open("$packages\TrapShack-Shell-Portable.zip", 'Update')
    try { $zip.CreateEntry('UserData/') | Out-Null } finally { $zip.Dispose() }

    # Each release only lists its own files, the app puts the lists together
    $list = Get-Content "$packages\releases.win.json" -Raw | ConvertFrom-Json
    $own = @($list.Assets | Where-Object Version -eq $version)
    if (-not $own) { throw 'The list of update files is empty.' }
    Write-TextFile "$packages\releases.win.json" (@{ Assets = $own } | ConvertTo-Json -Depth 5) $false
    $keep = @($own.FileName) + 'releases.win.json', 'TrapShack-Shell-Setup.exe', 'TrapShack-Shell-Portable.zip'
    Get-ChildItem $packages | Where-Object Name -notin $keep | Remove-Item

    Remove-Item $staging -Recurse -Force
}

#endregion

#region GitHub

function Initialize-GitHub {
    Assert-Tool 'git' 'https://git-scm.com'
    Assert-Tool 'gh' 'https://cli.github.com'

    gh auth token --hostname github.com | Out-Null
    if ($LASTEXITCODE -ne 0) {
        Write-Step 'Signing in to GitHub, follow the steps in your browser'
        Invoke-Program { gh auth login --hostname github.com --git-protocol https --web } "Couldn't sign in to GitHub."
    }

    if (-not (Test-Path '.git')) {
        Write-Step "Connecting this folder to $repository"
        Invoke-Program { git init -q -b $branch } "Couldn't set up Git."
    }
    if (-not (git remote)) { Invoke-Program { git remote add origin "https://github.com/$repository.git" } "Couldn't connect to GitHub." }
    if (-not (git config --local user.email)) {
        # Everyone can see the address in a commit, so use the one that GitHub provides for this
        $user = gh api user | ConvertFrom-Json
        if (-not $user.id) { throw "Couldn't read your GitHub account. Check your connection." }
        git config --local user.name $user.login
        git config --local user.email "$($user.id)+$($user.login)@users.noreply.github.com"
    }
    if ((git branch --show-current) -ne $branch) { throw "Switch to the branch $branch first." }

    # The credentials of the GitHub CLI also work for Git
    $script:git = '-c', 'credential.https://github.com.helper=', '-c', 'credential.https://github.com.helper=!gh auth git-credential', '-c', 'core.safecrlf=false'
    Invoke-Program { git @script:git fetch -q --tags origin } "Couldn't reach GitHub. Check your connection."
}

# Stops before anything private or too large gets public
function Assert-SafeToUpload {
    $files = @(git -c core.quotepath=off diff --cached --name-only --diff-filter=ACMR)
    $private = @($files | Where-Object { $_ -match '(^|/)(\.env[^/]*|UserData/.*|[^/]+\.(pfx|p12|pem|key|snk))$' })
    $secret = 'gh[pousr]_[A-Za-z0-9]{30}|github_pat_[A-Za-z0-9_]{30}|sk-[A-Za-z0-9_-]{32}|AKIA[A-Z0-9]{16}|BEGIN [A-Z ]*PRIVATE KEY'
    $private += @(git grep --cached -lIE $secret)
    $large = @($files | Where-Object { (Get-Item -LiteralPath $_ -Force).Length -gt 50MB })
    if (-not $private -and -not $large) { return }

    git reset -q
    $private | Sort-Object -Unique | ForEach-Object { Write-Host "  May be private: $_" -ForegroundColor Yellow }
    $large | ForEach-Object { Write-Host "  Too large:      $_" -ForegroundColor Yellow }
    throw 'Nothing was uploaded. Move these files out of the folder, or add them to .gitignore.'
}

# Returns whether there was something to commit
function Save-Commit($message) {
    Invoke-Program { git @script:git add -A } "Couldn't collect the changes."
    git diff --cached --quiet
    if ($LASTEXITCODE -eq 0) { return $false }
    Assert-SafeToUpload
    # Windows PowerShell drops quotes that aren't escaped
    $escaped = $message -replace '"', '\"'
    Invoke-Program { git commit -q -m $escaped } "Couldn't save the changes."
    return $true
}

function Push-Commits {
    git rev-parse -q --verify "origin/$branch" | Out-Null
    if ($LASTEXITCODE -eq 0) {
        # Adds your changes on top of anything that is new on GitHub
        git rebase -q "origin/$branch" | Out-Host
        if ($LASTEXITCODE -ne 0) {
            git rebase --abort
            throw 'The same lines were changed on GitHub and here. Your changes are saved on this PC, but have to be merged by hand.'
        }
    }
    Invoke-Program { git @script:git push -q -u origin $branch } 'The upload failed. Your changes are saved on this PC, so you can try again.'
}

function Get-LatestTag {
    return git tag --list 'v*' | Where-Object { $_ -match '^v\d+\.\d+\.\d+$' } | Sort-Object { [version]$_.Substring(1) } | Select-Object -Last 1
}

function Get-AppVersion { return [regex]::Match((Get-Content $versionFile -Raw), 'AssemblyVersion\("(\d+\.\d+\.\d+)').Groups[1].Value }

function Set-AppVersion($version) {
    $text = [IO.File]::ReadAllText($versionFile)
    Write-TextFile $versionFile ([regex]::Replace($text, '((?:Assembly|File|Informational)Version\(")[^"]+', "`${1}$version")) $true
}

function Read-ReleaseNotes($latestTag) {
    if ($Notes) { return $Notes }
    $lines = @()
    if (-not $Yes) {
        Write-Host "`nWhat's new? One thing per line. Press Enter on an empty line when you're done."
        Write-Host '(Leave it empty to list the changes you saved since the last version.)' -ForegroundColor DarkGray
        while ($line = (Read-Host '-').Trim()) { $lines += $line }
    }
    if (-not $lines -and $latestTag) {
        $lines = @(git log "$latestTag..HEAD" --no-merges --format=%s | Where-Object { $_ -notmatch '^(Release v|Update \d)' })
    }
    if (-not $lines) { $lines = @($(if ($latestTag) { 'Improvements and fixes' } else { 'First release' })) }
    return ($lines | ForEach-Object { "- $_" }) -join "`n"
}

#endregion

#region Actions

function Invoke-Run {
    Build-App
    Write-Done 'The app is built and starting. Press Alt+Space to open it.'
    Start-Process "$release\TrapShack.Shell.exe"
}

function Invoke-Save {
    Initialize-GitHub

    $changes = @(git -c core.quotepath=off status --porcelain)
    if ($changes) {
        Write-Host "`n$($changes.Count) changed:"
        $changes | Select-Object -First 15 | ForEach-Object { Write-Host "  $_" -ForegroundColor DarkGray }
        if ($changes.Count -gt 15) { Write-Host "  and $($changes.Count - 15) more" -ForegroundColor DarkGray }

        $text = if ($Message) { $Message } else { Read-Answer "`nWhat did you change? (Enter to skip)" "Update $(Get-Date -Format yyyy-MM-dd)" }
        Save-Commit $text | Out-Null
    }

    Write-Step 'Uploading to GitHub'
    Push-Commits
    Write-Done "Everything is on GitHub: https://github.com/$repository"
}

function Invoke-Release {
    Initialize-GitHub
    $latestTag = Get-LatestTag
    $current = [version](Get-AppVersion)

    # Goes up by one: 1.0.0, 1.0.1, ... After a failed attempt the number is already raised, so it stays the same
    $latest = if ($latestTag) { [version]$latestTag.Substring(1) }
    $suggested = if (-not $latest -or $current -gt $latest) { "$current" } else { "$($latest.Major).$($latest.Minor).$($latest.Build + 1)" }
    if ($latestTag) { Write-Host "`nThe latest version is $latest." } else { Write-Host "`nThis is the first version." }

    $new = if ($Version) { $Version } else { $suggested }
    $new = $new.TrimStart('v')
    if ($new -notmatch '^\d+\.\d+\.\d+$') { throw "'$new' isn't a version number like 1.2.0." }
    if ($latest -and [version]$new -le $latest) { throw "The new version has to be higher than $latest." }
    $text = Read-ReleaseNotes $latestTag

    Write-Host "`nVersion $new`n$text`n"
    if (-not (Confirm-Step 'Build, test and publish this for everyone?')) { Write-Host 'Nothing was changed.'; return }

    $previousVersionFile = [IO.File]::ReadAllBytes($versionFile)
    try {
        Set-AppVersion $new
        Build-App
        Test-App
        New-Installer $new $latestTag
    } catch {
        [IO.File]::WriteAllBytes($versionFile, $previousVersionFile)
        throw
    }

    Write-Step 'Uploading the code'
    Save-Commit "Release v$new" | Out-Null
    Push-Commits

    Write-Step 'Publishing the release (a few hundred MB, this can take some minutes)'
    $notesFile = Join-Path $output 'release-notes.md'
    Write-TextFile $notesFile $text $false
    $files = @(Get-ChildItem $packages | ForEach-Object FullName)
    $commit = git rev-parse HEAD
    Invoke-Program {
        gh release create "v$new" @files --repo $repository --target $commit --title "TrapShack Shell $new" --notes-file $notesFile
    } 'Publishing failed. The code is on GitHub, so choose this again to retry with the same version.'
    Remove-Item $notesFile
    git @script:git fetch -q --tags origin

    Write-Done "Version $new is out: https://github.com/$repository/releases/tag/v$new"
    Write-Host 'Installed copies update on their own.'
}

function Invoke-Installer {
    Build-App
    Test-App
    New-Installer (Get-AppVersion)
    Write-Done "The installer is in $packages"
    if (-not $Yes) { Start-Process explorer.exe $packages }
}

function Invoke-Action($name) {
    try {
        switch ($name) {
            'run' { Invoke-Run }
            'save' { Invoke-Save }
            'release' { Invoke-Release }
            'installer' { Invoke-Installer }
        }
        return $true
    } catch {
        Write-Host "`n$($_.Exception.Message)" -ForegroundColor Yellow
        return $false
    }
}

#endregion

if ($Action -ne 'menu') { exit [int](-not (Invoke-Action $Action)) }

while ($true) {
    Write-Host "`n  TrapShack Shell $(Get-AppVersion)" -ForegroundColor Red
    Write-Host '
  1  Build and run the app
  2  Save my changes to GitHub
  3  Publish a new version
  4  Make the installer only (nothing is uploaded)
  5  Open the GitHub page
  0  Close
'
    switch ((Read-Host '  Choose').Trim()) {
        '1' { Invoke-Action 'run' | Out-Null }
        '2' { Invoke-Action 'save' | Out-Null }
        '3' { Invoke-Action 'release' | Out-Null }
        '4' { Invoke-Action 'installer' | Out-Null }
        '5' { Start-Process "https://github.com/$repository" }
        '0' { exit }
    }
}
