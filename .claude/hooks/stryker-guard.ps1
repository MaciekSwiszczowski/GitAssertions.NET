# The PreToolUse hook in .claude/settings.json runs this with the tool call as JSON on stdin. Stryker.NET takes nearly all
# of the CPU for as long as it runs, so tests beside it time out, and a full run can take close to an hour.
#
# - A full Stryker run (no --since and no --mutate) asks a person first.
# - A build, a test run or an inspection is denied while Stryker runs, and so is a second Stryker.
# - Stryker is denied while dotnet test or dotnet build runs.
#
# It stays silent for every other command. It reads the text of the command, so it does not see a Stryker started by a
# script file, but it does see that Stryker's process and denies the builds and tests beside it. Any error in it asks.

$ErrorActionPreference = 'Stop'

function Write-Decision([string] $decision, [string] $reason) {
    @{
        hookSpecificOutput = @{
            hookEventName = 'PreToolUse'
            permissionDecision = $decision
            permissionDecisionReason = $reason
        }
    } | ConvertTo-Json -Compress
}

# Where a program can start: a line, after a separator, a brace, an assignment or a shell keyword, or in a `bash -c` or
# `pwsh -Command` string. A quoted text after = is a value, not a call. Then come variables set for it (NAME=value), a
# wrapper such as time, and its folder.
$start = '(?:^|[;&|(){}`]|=(?![ \t]*["''])|\b(?:do|then|else)\s|(?:-\w*c|-Command)\s+["''])[ \t]*' +
    '(?:\w+=(?:"[^"]*"|''[^'']*''|[^\s;&|]*)[ \t]+)*(?:(?:time|nohup|exec|timeout[ \t]+\S+)[ \t]+)*' +
    '["'']?(?:[^\s;&|"'']*[\\/])?'
$end = '(?=$|[\s;&|(){}"''`])'
$strykerCall = "(?im)${start}dotnet(?:\.exe[`"']?)?(?:-|[ \t]+(?:tool[ \t]+run[ \t]+)?(?:dotnet-)?)stryker(?:\.exe)?[`"']?$end" +
    '(?<arguments>[^;&|\r\n]*)'
$heavyCall = "(?im)${start}(?:dotnet(?:\.exe)?[`"']?[ \t]+(?:test|build|run|publish|pack|msbuild|vstest|jb[ \t]+inspectcode)|" +
    "jb(?:\.exe)?[`"']?[ \t]+inspectcode)$end"

# The command lines of the running programs that matter here.
function Get-CommandLine {
    Get-CimInstance Win32_Process -Filter "Name='dotnet.exe' OR Name='dotnet-stryker.exe' OR Name='wsl.exe'" |
        ForEach-Object { "$($_.Name) $($_.CommandLine)" }
}

try {
    $command = [string](([Console]::In.ReadToEnd() | ConvertFrom-Json).tool_input.command)
    # A command broken over lines with \ or ` is one command.
    $command = $command -replace '[\\`]\r?\n', ' '

    # Asking Stryker for its version or its help runs nothing.
    $strykers = @([regex]::Matches($command, $strykerCall) |
        Where-Object { $_.Groups['arguments'].Value -notmatch '(?:^|\s)(?:--version|--help|-h|-\?)(?:\s|$)' })
    $isHeavy = $command -match $heavyCall
    if ($strykers.Count -eq 0 -and -not $isHeavy) {
        return
    }

    $running = @(Get-CommandLine)
    if ($running -match 'stryker') {
        Write-Decision 'deny' ('Stryker is running and takes nearly all of the CPU, so builds and tests beside it time out. ' +
            'Wait until it ends. Do not stop it to get past this, unless the user asks you to.')
        return
    }

    if ($strykers.Count -eq 0) {
        return
    }

    if ($running -match '\bdotnet(?:\.exe)?"?\s+(?:test|build)\b') {
        Write-Decision 'deny' 'A dotnet test or dotnet build is running, and Stryker would make it time out. Wait until it ends.'
        return
    }

    $full = @($strykers | Where-Object { $_.Groups['arguments'].Value -notmatch '(?:^|[\s"''])(?:--since(?!:false)|--mutate|-m)(?=$|[\s:="''])' })
    if ($full.Count -gt 0) {
        Write-Decision 'ask' ('A full Stryker run: it can take close to an hour and nearly all of the CPU. It belongs only in the ' +
            'first sweep over existing code. Limit any other run with --since or --mutate.')
    }
}
catch {
    Write-Decision 'ask' "The Stryker guard failed, so this command asks: $($_.Exception.Message)"
}
