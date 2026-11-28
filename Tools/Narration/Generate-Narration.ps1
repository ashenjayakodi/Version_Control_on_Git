# Optional regeneration tool for Windows PowerShell 5.1 with an installed Windows speech voice.
# Only generated WAV audio is bundled with the app; no Windows speech engine is redistributed.
param(
    [string]$ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path,
    [string]$VoiceName = 'Microsoft Zira'
)
$NarrationManifestPath = Join-Path $ProjectRoot 'Tools\Narration\NarrationScripts.json'
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Runtime.WindowsRuntime
[Windows.Media.SpeechSynthesis.SpeechSynthesizer, Windows.Media.SpeechSynthesis, ContentType=WindowsRuntime] | Out-Null
[Windows.Media.SpeechSynthesis.SpeechSynthesisStream, Windows.Media.SpeechSynthesis, ContentType=WindowsRuntime] | Out-Null
$voiceEngine = New-Object Windows.Media.SpeechSynthesis.SpeechSynthesizer
$voice = [Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices | Where-Object DisplayName -eq $VoiceName | Select-Object -First 1
if (-not $voice) { throw "The requested Windows voice is not installed: $VoiceName" }
$voiceEngine.Voice = $voice
$voiceEngine.Options.SpeakingRate = 0.84
$taskAdapter = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.IsGenericMethod -and $_.GetGenericArguments().Count -eq 1 -and $_.GetParameters().Count -eq 1 } | Select-Object -First 1
$outputFolder = Join-Path $ProjectRoot 'Assets\Resources\Narration'
New-Item -ItemType Directory -Path $outputFolder -Force | Out-Null
$lines = Get-Content $NarrationManifestPath -Raw | ConvertFrom-Json
try {
    foreach ($line in $lines) {
        if ($line.key -notmatch '^[A-Za-z0-9]+$') { throw 'Invalid narration clip key.' }
        $operation = $voiceEngine.SynthesizeTextToStreamAsync($line.text)
        $speechTask = $taskAdapter.MakeGenericMethod([Windows.Media.SpeechSynthesis.SpeechSynthesisStream]).Invoke($null, @($operation))
        $speechTask.Wait()
        $speechStream = $speechTask.Result
        $readStream = [System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($speechStream)
        $wavOutput = [System.IO.File]::Create((Join-Path $outputFolder ($line.key + '.wav')))
        try { $readStream.CopyTo($wavOutput) }
        finally { $wavOutput.Dispose(); $readStream.Dispose() }
        Write-Output ('Generated ' + $line.key)
    }
}
finally { $voiceEngine.Dispose() }
