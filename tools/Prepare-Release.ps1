[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidatePattern('^\d+\.\d+(\.\d+)?$')]
    [string]$Version
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$utf8WithoutBom = New-Object System.Text.UTF8Encoding($false, $true)

function Read-Utf8File {
    param([string]$RelativePath)

    $path = Join-Path $repositoryRoot $RelativePath
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Required file was not found: $RelativePath"
    }

    return [System.IO.File]::ReadAllText($path, $utf8WithoutBom)
}

function Replace-OneMatch {
    param(
        [string]$Text,
        [string]$Pattern,
        [string]$Replacement,
        [string]$Description
    )

    $matches = [regex]::Matches($Text, $Pattern)
    if ($matches.Count -ne 1) {
        throw "Expected one match for '$Description', found $($matches.Count)."
    }

    return [regex]::Replace($Text, $Pattern, $Replacement)
}

$projectPath = 'src\FilmRecipeLab.Presentation\FilmRecipeLab.Presentation.csproj'
$readmePath = 'README.md'
$specPath = 'spec.md'
$workflowPath = '.github\workflows\ReleaseCreation.yml'
$releaseNotesPath = 'Resources\ReleaseNotes.md'

$project = Read-Utf8File $projectPath
$readme = Read-Utf8File $readmePath
$spec = Read-Utf8File $specPath
$workflow = Read-Utf8File $workflowPath
$releaseNotes = Read-Utf8File $releaseNotesPath

$projectVersionMatch = [regex]::Match($project, '<Version>([^<]+)</Version>')
if (-not $projectVersionMatch.Success) {
    throw "Project version was not found in $projectPath."
}

$currentVersion = [version]$projectVersionMatch.Groups[1].Value
$newVersion = [version]$Version
if ($newVersion -le $currentVersion) {
    throw "New version ($Version) must be greater than current version ($currentVersion)."
}

$escapedVersion = [regex]::Escape($Version)
if ([regex]::IsMatch($releaseNotes, "(?m)^##[ \t]+v?$escapedVersion[ \t]*\r?$")) {
    throw "Release notes already contain a section for version $Version."
}

$project = Replace-OneMatch $project '<Version>[^<]+</Version>' "<Version>$Version</Version>" 'project version'
$readme = Replace-OneMatch $readme '(?m)^(\*\*Versi\u00F3n actual: )[^*]+(\*\*)\r?$' "`${1}$Version`${2}" 'README version'
$spec = Replace-OneMatch $spec '(?m)^(- Versi\u00F3n de la aplicaci.n: `)[^`]+(`\.)\r?$' "`${1}$Version`${2}" 'specification version'
$spec = Replace-OneMatch $spec '(?m)^(- La versi\u00F3n del ejecutable se define en `FilmRecipeLab\.Presentation\.csproj`; la etiqueta de release correspondiente es `v)[^`]+(`\.)\r?$' "`${1}$Version`${2}" 'specification release tag'
$workflow = Replace-OneMatch $workflow '(?m)^([ \t]*default:[ \t]*")[^"]+(")\r?$' "`${1}$Version`${2}" 'workflow default version'

$readmePattern = '(?s)(## Crear una release desde GitHub\r?\n).*?(El body de cada release)'
$readmeMatches = [regex]::Matches($readme, $readmePattern)
if ($readmeMatches.Count -ne 1) {
    throw "Release instructions section was not found uniquely in $readmePath."
}

$readmeNewline = if ($readme.Contains("`r`n")) { "`r`n" } else { "`n" }
$oAcute = [char]0x00F3
$releaseInstructions = @(
    ('1. Ejecuta `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\Prepare-Release.ps1 -Version X.Y.Z` para actualizar la versi' + $oAcute + 'n y crear la secci' + $oAcute + 'n de notas.')
    ('2. Completa las notas de esa versi' + $oAcute + 'n en `Resources/ReleaseNotes.md`.')
    ('3. Abre **Actions > Crear release**, pulsa **Run workflow** e introduce la versi' + $oAcute + 'n sin prefijo `v`.')
) -join $readmeNewline
$readme = [regex]::Replace(
    $readme,
    $readmePattern,
    [System.Text.RegularExpressions.MatchEvaluator]{
        param($match)
        $match.Groups[1].Value + $releaseInstructions + $readmeNewline + $readmeNewline + $match.Groups[2].Value
    }
)

$firstReleaseHeading = [regex]::Match($releaseNotes, '(?m)^##[ \t]+')
if (-not $firstReleaseHeading.Success) {
    throw "No release section was found in $releaseNotesPath."
}
$releaseNotesNewline = if ($releaseNotes.Contains("`r`n")) { "`r`n" } else { "`n" }
$releaseNotes = $releaseNotes.Insert($firstReleaseHeading.Index, "## $Version$($releaseNotesNewline)$($releaseNotesNewline)")

$updatedFiles = [ordered]@{
    $projectPath = $project
    $readmePath = $readme
    $specPath = $spec
    $workflowPath = $workflow
    $releaseNotesPath = $releaseNotes
}

foreach ($relativePath in $updatedFiles.Keys) {
    if ($PSCmdlet.ShouldProcess($relativePath, "Update for version $Version")) {
        $path = Join-Path $repositoryRoot $relativePath
        [System.IO.File]::WriteAllText($path, $updatedFiles[$relativePath], $utf8WithoutBom)
    }
}

if (-not $WhatIfPreference) {
    Write-Output "Prepared version $Version. Complete $releaseNotesPath before publishing."
}