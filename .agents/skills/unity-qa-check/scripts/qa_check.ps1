param(
    [switch]$SkipCompile,
    [switch]$StrictMeta,
    [string]$ProjectRoot = ""
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($ProjectRoot)) {
    $d = $PSScriptRoot
    for ($i = 0; $i -lt 4; $i++) {
        $d = Split-Path -Parent $d
    }
    $ProjectRoot = $d
}

Set-Location -LiteralPath $ProjectRoot

$failures = 0
$warnings = 0

function Write-GateHeader([string]$title) {
    Write-Host "`n=== $title ===" -ForegroundColor Cyan
}

function Report-Pass([string]$msg) {
    Write-Host "[PASS] $msg" -ForegroundColor Green
}

function Report-Warn([string]$msg) {
    $script:warnings++
    Write-Host "[WARN] $msg" -ForegroundColor Yellow
}

function Report-Fail([string]$msg) {
    $script:failures++
    Write-Host "[FAIL] $msg" -ForegroundColor Red
}

# =============================================================================
# GATE 1: Dynamic Roslyn Compile (Assembly-CSharp + Assembly-CSharp-Editor)
# =============================================================================
Write-GateHeader "GATE 1: Roslyn Compile Verification"

if ($SkipCompile) {
    Report-Warn "Roslyn compile skipped (-SkipCompile)."
}
else {
    $editorBase = 'C:\Program Files\Unity\Hub\Editor'
    $preferredUnity = Join-Path $editorBase '6000.1.9f1'
    $unityDir = $null

    if (Test-Path (Join-Path $preferredUnity 'Editor\Data\DotNetSdkRoslyn\csc.dll')) {
        $unityDir = $preferredUnity
    }
    elseif (Test-Path $editorBase) {
        $candidate = Get-ChildItem $editorBase -Directory -ErrorAction SilentlyContinue |
            Where-Object { Test-Path (Join-Path $_.FullName 'Editor\Data\DotNetSdkRoslyn\csc.dll') } |
            Sort-Object Name -Descending |
            Select-Object -First 1
        if ($candidate) { $unityDir = $candidate.FullName }
    }

    $dagDir = $null
    $beeArtifacts = Join-Path $ProjectRoot 'Library\Bee\artifacts'
    if (Test-Path $beeArtifacts) {
        $dagCandidate = Get-ChildItem $beeArtifacts -Directory -ErrorAction SilentlyContinue |
            Where-Object { Test-Path (Join-Path $_.FullName 'Assembly-CSharp.rsp') } |
            Select-Object -First 1
        if ($dagCandidate) { $dagDir = $dagCandidate.FullName }
    }

    if (-not $unityDir) {
        Report-Fail "Unity 6 Roslyn compiler (csc.dll) not found under $editorBase"
    }
    elseif (-not $dagDir) {
        Report-Fail "Library/Bee/artifacts/*.dag/Assembly-CSharp.rsp not found. Open the project in Unity once."
    }
    else {
        $dotnet = Join-Path $unityDir 'Editor\Data\NetCoreRuntime\dotnet.exe'
        $csc = Join-Path $unityDir 'Editor\Data\DotNetSdkRoslyn\csc.dll'
        $tempDir = Join-Path $ProjectRoot 'Temp'
        if (-not (Test-Path $tempDir)) { New-Item -ItemType Directory -Path $tempDir | Out-Null }

        $utf8NoBom = New-Object System.Text.UTF8Encoding($false)

        $rtRspPath = Join-Path $dagDir 'Assembly-CSharp.rsp'
        $rtRsp2Path = Join-Path $dagDir 'Assembly-CSharp.rsp2'
        $rtLines = [System.IO.File]::ReadAllLines($rtRspPath, $utf8NoBom) | Where-Object {
            $_ -notmatch '^-out:' -and $_ -notmatch '^-refout:'
        }
        $rtList = [System.Collections.Generic.List[string]]::new()
        foreach ($l in $rtLines) { $rtList.Add($l) }

        # Append any runtime .cs files not yet in Bee's .rsp (excluding Editor subfolders)
        $codesDir = Join-Path $ProjectRoot 'Assets\Game\Codes'
        if (Test-Path $codesDir) {
            Get-ChildItem $codesDir -Recurse -Filter '*.cs' -File | ForEach-Object {
                if ($_.FullName -notmatch '[\\/]Editor[\\/]') {
                    $rel = $_.FullName.Substring($ProjectRoot.Length + 1).Replace('\', '/')
                    $already = $false
                    foreach ($line in $rtList) {
                        if ($line.IndexOf($rel, [System.StringComparison]::OrdinalIgnoreCase) -ge 0) {
                            $already = $true
                            break
                        }
                    }
                    if (-not $already) {
                        Write-Host "  + Adding unindexed runtime script: $rel"
                        $rtList.Add('"' + $rel + '"')
                    }
                }
            }
        }

        $rtOut = 'Temp/TestCompile_Runtime.dll'
        $rtRefOut = 'Temp/TestCompile_Runtime.ref.dll'
        $rtList.Add("-out:`"$rtOut`"")
        $rtList.Add("-refout:`"$rtRefOut`"")

        $testRtRsp = Join-Path $tempDir 'test_runtime.rsp'
        [System.IO.File]::WriteAllLines($testRtRsp, $rtList, $utf8NoBom)

        $rtArgs = @('exec', $csc, '/nostdlib', '/noconfig', "@Temp/test_runtime.rsp")
        if (Test-Path $rtRsp2Path) { $rtArgs += "@$($rtRsp2Path.Substring($ProjectRoot.Length + 1).Replace('\', '/'))" }

        $rtOutput = & $dotnet @rtArgs 2>&1
        $rtExit = $LASTEXITCODE
        Write-Host "Runtime compile exit code: $rtExit"
        if ($rtExit -ne 0) {
            $rtOutput | ForEach-Object { Write-Host $_ }
            Report-Fail "Assembly-CSharp failed Roslyn compilation (exit $rtExit)."
        }
        else {
            Report-Pass "Assembly-CSharp compiled with 0 errors."
        }

        # Editor Assembly
        $edRspPath = Join-Path $dagDir 'Assembly-CSharp-Editor.rsp'
        $edRsp2Path = Join-Path $dagDir 'Assembly-CSharp-Editor.rsp2'
        $edLines = [System.IO.File]::ReadAllLines($edRspPath, $utf8NoBom) | Where-Object {
            $_ -notmatch 'Assembly-CSharp\.ref\.dll' -and $_ -notmatch '^-out:' -and $_ -notmatch '^-refout:'
        }
        $edList = [System.Collections.Generic.List[string]]::new()
        foreach ($l in $edLines) { $edList.Add($l) }

        $editorScriptsDir = Join-Path $ProjectRoot 'Assets\Editor'
        if (Test-Path $editorScriptsDir) {
            Get-ChildItem $editorScriptsDir -Recurse -Filter '*.cs' -File | ForEach-Object {
                $rel = $_.FullName.Substring($ProjectRoot.Length + 1).Replace('\', '/')
                $already = $false
                foreach ($line in $edList) {
                    if ($line.IndexOf($rel, [System.StringComparison]::OrdinalIgnoreCase) -ge 0) {
                        $already = $true
                        break
                    }
                }
                if (-not $already) {
                    Write-Host "  + Adding unindexed editor script: $rel"
                    $edList.Add('"' + $rel + '"')
                }
            }
        }

        $edList.Add("-r:`"$rtRefOut`"")
        $edList.Add('-out:"Temp/TestCompile_Editor.dll"')
        $edList.Add('-refout:"Temp/TestCompile_Editor.ref.dll"')

        $testEdRsp = Join-Path $tempDir 'test_editor.rsp'
        [System.IO.File]::WriteAllLines($testEdRsp, $edList, $utf8NoBom)

        $edArgs = @('exec', $csc, '/nostdlib', '/noconfig', "@Temp/test_editor.rsp")
        if (Test-Path $edRsp2Path) { $edArgs += "@$($edRsp2Path.Substring($ProjectRoot.Length + 1).Replace('\', '/'))" }

        $edOutput = & $dotnet @edArgs 2>&1
        $edExit = $LASTEXITCODE
        Write-Host "Editor compile exit code: $edExit"
        if ($edExit -ne 0) {
            $edOutput | ForEach-Object { Write-Host $_ }
            Report-Fail "Assembly-CSharp-Editor failed Roslyn compilation (exit $edExit)."
        }
        else {
            Report-Pass "Assembly-CSharp-Editor compiled with 0 errors."
        }

        Remove-Item (Join-Path $tempDir 'TestCompile_*'), (Join-Path $tempDir 'test_*.rsp') -Force -ErrorAction SilentlyContinue
    }
}

# =============================================================================
# GATE 2: Missing .meta Audit
# =============================================================================
Write-GateHeader "GATE 2: Assets .meta Completeness"

$missingMetas = [System.Collections.Generic.List[string]]::new()
Get-ChildItem (Join-Path $ProjectRoot 'Assets') -Recurse -ErrorAction SilentlyContinue | ForEach-Object {
    if ($_.Name.StartsWith('.')) { return }
    if (-not $_.PSIsContainer -and $_.Extension -eq '.meta') { return }
    if ($_.PSIsContainer) {
        $hasChildren = @(Get-ChildItem -LiteralPath $_.FullName -Force -ErrorAction SilentlyContinue | Select-Object -First 1).Count -gt 0
        if (-not $hasChildren) { return }
    }
    if (-not (Test-Path -LiteralPath ($_.FullName + '.meta'))) {
        $missingMetas.Add($_.FullName.Substring($ProjectRoot.Length + 1).Replace('\', '/'))
    }
}

if ($missingMetas.Count -eq 0) {
    Report-Pass "All assets and non-empty directories have matching .meta files."
}
else {
    $msg = "Found $($missingMetas.Count) item(s) without .meta (click Unity Editor to generate before committing):"
    if ($StrictMeta) { Report-Fail $msg } else { Report-Warn $msg }
    $missingMetas | Select-Object -First 20 | ForEach-Object { Write-Host "  - $_" }
}

# =============================================================================
# GATE 3: SampleScene.unity Sanity & Invariant Audit
# =============================================================================
Write-GateHeader "GATE 3: SampleScene.unity Sanity & Socket Audit"

$scenePath = Join-Path $ProjectRoot 'Assets\Scenes\SampleScene.unity'
if (-not (Test-Path -LiteralPath $scenePath)) {
    Report-Fail "Assets/Scenes/SampleScene.unity not found!"
}
else {
    $sceneText = [System.IO.File]::ReadAllText($scenePath, [System.Text.Encoding]::UTF8)

    $missingScriptMatches = [regex]::Matches($sceneText, 'm_Script:\s*\{fileID:\s*0\}')
    if ($missingScriptMatches.Count -gt 0) {
        Report-Fail "Found $($missingScriptMatches.Count) Missing Script component(s) in SampleScene.unity!"
    }
    else {
        Report-Pass "0 Missing Script components in SampleScene.unity."
    }

    # Check Player1 critical serialized references
    if ($sceneText -match '(?s)(  Total_Rifle_Ammo:.*?\n)--- !u!') {
        $pStart = $sceneText.LastIndexOf('MonoBehaviour:', $sceneText.IndexOf('Total_Rifle_Ammo:'))
        $pEnd = $sceneText.IndexOf('--- !u!', $pStart)
        $playerBlock = $sceneText.Substring($pStart, $pEnd - $pStart)

        $criticalRefs = @('Pistol', 'Shotgun', 'Rifle', 'Weapon_Anim_System', 'VFXManager', 'SwaySystem', 'RifleAnimUI')
        $brokenRefs = @()
        foreach ($refName in $criticalRefs) {
            if ($playerBlock -match ("(?m)^\s*${refName}:\s*\{fileID:\s*([0-9-]+)")) {
                if ($Matches[1] -eq '0') { $brokenRefs += $refName }
            }
            else {
                $brokenRefs += "$refName (missing)"
            }
        }

        if ($brokenRefs.Count -gt 0) {
            Report-Warn "Player1 has null/unlinked reference(s) in SampleScene.unity: $($brokenRefs -join ', ')"
        }
        else {
            Report-Pass "All 7 critical Player1 component/weapon references are wired in SampleScene.unity."
        }

        $cooldown = if ($playerBlock -match 'Fire_Cooldown_Rifle:\s*([0-9.]+)') { $Matches[1] } else { '?' }
        $rAmmo = if ($playerBlock -match 'Total_Rifle_Ammo:\s*([0-9]+)') { $Matches[1] } else { '?' }
        Write-Host "  Info: Player1 Fire_Cooldown_Rifle=${cooldown}s | Total_Rifle_Ammo=$rAmmo"
    }
    else {
        Report-Warn "Could not isolate Player1 MonoBehaviour block in SampleScene.unity."
    }

    # Check AK74 FPSWeaponSocket (&1939620716)
    $sockMarker = '--- !u!114 &1939620716'
    $sIdx = $sceneText.IndexOf($sockMarker)
    if ($sIdx -ge 0) {
        $sEnd = $sceneText.IndexOf('--- !u!', $sIdx + $sockMarker.Length)
        $sockBlock = if ($sEnd -gt $sIdx) { $sceneText.Substring($sIdx, $sEnd - $sIdx) } else { $sceneText.Substring($sIdx) }
        $pos = if ($sockBlock -match 'positionOffset:\s*(\{[^}]+\})') { $Matches[1] } else { '?' }
        $rot = if ($sockBlock -match 'rotationOffset:\s*(\{[^}]+\})') { $Matches[1] } else { '?' }
        $scl = if ($sockBlock -match 'scaleOffset:\s*(\{[^}]+\})') { $Matches[1] } else { '?' }
        Write-Host "  Info: AK74 FPSWeaponSocket -> pos=$pos rot=$rot scale=$scl"
    }
}

# =============================================================================
# GATE 4: Loop Animation Seam Audit
# =============================================================================
Write-GateHeader "GATE 4: Loop Animation Seam Audit"

$animDir = Join-Path $ProjectRoot 'Assets\Game\Animations'
$loopAnims = Get-ChildItem $animDir -File -ErrorAction SilentlyContinue |
    Where-Object { $_.Name -match '^(Pistol|Shotgun|Rifle)_(Idle|Sprint|Run)_Fixed\.anim$' } |
    Sort-Object Name

$seamWarns = 0
foreach ($anim in $loopAnims) {
    $t = [System.IO.File]::ReadAllText($anim.FullName, [System.Text.Encoding]::UTF8)
    $ri = $t.IndexOf('m_RotationCurves:')
    $pi = $t.IndexOf('m_PositionCurves:')
    $si = $t.IndexOf('m_ScaleCurves:')
    if ($ri -lt 0 -or $pi -lt 0 -or $si -lt 0) { continue }

    $maxRot = 0.0
    $maxPos = 0.0
    foreach ($pair in @(@($t.Substring($ri, $pi - $ri), 'rot'), @($t.Substring($pi, $si - $pi), 'pos'))) {
        $bs = $pair[0] -split "  - curve:\r?\n"
        for ($i = 1; $i -lt $bs.Length; $i++) {
            $vm = [regex]::Matches($bs[$i], 'value:\s*\{([^}]+)\}')
            if ($vm.Count -lt 2) { continue }
            $v0 = ($vm[0].Groups[1].Value -split ',') | ForEach-Object { [double](($_ -split ':')[1]) }
            $v1 = ($vm[$vm.Count - 1].Groups[1].Value -split ',') | ForEach-Object { [double](($_ -split ':')[1]) }
            if ($pair[1] -eq 'rot' -and $v0.Count -ge 4 -and $v1.Count -ge 4) {
                $dot = 0.0
                for ($c = 0; $c -lt 4; $c++) { $dot += $v0[$c] * $v1[$c] }
                $sgn = if ($dot -lt 0) { -1.0 } else { 1.0 }
                for ($c = 0; $c -lt 4; $c++) {
                    $d = [math]::Abs($v1[$c] - $sgn * $v0[$c])
                    if ($d -gt $maxRot) { $maxRot = $d }
                }
            }
            elseif ($pair[1] -eq 'pos' -and $v0.Count -ge 3 -and $v1.Count -ge 3) {
                for ($c = 0; $c -lt 3; $c++) {
                    $d = [math]::Abs($v1[$c] - $v0[$c])
                    if ($d -gt $maxPos) { $maxPos = $d }
                }
            }
        }
    }

    $inv = [System.Globalization.CultureInfo]::InvariantCulture
    $statLine = ("{0,-28} maxRotDiff={1} maxPosDiff={2}" -f $anim.Name, $maxRot.ToString('F5', $inv), $maxPos.ToString('F5', $inv))
    if ($maxRot -gt 0.05 -or $maxPos -gt 0.05) {
        $seamWarns++
        Report-Warn "Loop seam detected: $statLine"
    }
    else {
        Write-Host "  [OK] $statLine"
    }
}
if ($seamWarns -eq 0 -and $loopAnims.Count -gt 0) {
    Report-Pass "Checked $($loopAnims.Count) looping animations — 0 large seams (>0.05)."
}

# =============================================================================
# GATE 5: Large File Guard (> 50 MB)
# =============================================================================
Write-GateHeader "GATE 5: GitHub Large File Guard (>50 MB)"

$limitBytes = 50MB
$largeFiles = [System.Collections.Generic.List[string]]::new()
foreach ($sub in @('Assets', 'Packages', 'ProjectSettings')) {
    $p = Join-Path $ProjectRoot $sub
    if (Test-Path $p) {
        Get-ChildItem $p -Recurse -File -ErrorAction SilentlyContinue | Where-Object { $_.Length -gt $limitBytes } | ForEach-Object {
            $mb = [math]::Round($_.Length / 1MB, 1)
            $largeFiles.Add("$($_.FullName.Substring($ProjectRoot.Length + 1).Replace('\', '/')) (${mb} MB)")
        }
    }
}

if ($largeFiles.Count -eq 0) {
    Report-Pass "0 tracked-folder files exceed 50 MB."
}
else {
    Report-Fail "Found $($largeFiles.Count) file(s) > 50 MB that will bloat GitHub:"
    $largeFiles | ForEach-Object { Write-Host "  - $_" }
}

# =============================================================================
# SUMMARY
# =============================================================================
Write-Host "`n=========================================" -ForegroundColor Cyan
Write-Host "QA SUMMARY: Failures=$failures | Warnings=$warnings" -ForegroundColor $(if ($failures -gt 0) { 'Red' } elseif ($warnings -gt 0) { 'Yellow' } else { 'Green' })
Write-Host "=========================================" -ForegroundColor Cyan

if ($failures -gt 0) {
    exit 1
}
exit 0
