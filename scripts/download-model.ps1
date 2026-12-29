# Download Ornith-1.5-9B-CRACK Q4_K_M (5.63 GB) from Hugging Face into D:\AI_Models
# Optional: -Vision to also fetch the mmproj file for image input.
param(
    [string]$OutDir = 'D:\AI_Models',
    [string]$TargetName = 'Ornith-1.5-9B-CRACK-Q4_K_M.fixed.gguf',
    [switch]$Vision
)

$ErrorActionPreference = 'Stop'
$Repo = 'dealignai/Ornith-1.5-9B-UNCENSORED-GGUF'
$File = 'Ornith-1.5-9B-CRACK-Q4_K_M.gguf'
$Url  = "https://huggingface.co/$Repo/resolve/main/$File"

New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
$dest = Join-Path $OutDir $TargetName

if (Test-Path $dest) {
    Write-Host "Already exists: $dest"
} else {
    Write-Host "Downloading $File -> $dest"
    # curl.exe ships with Windows 10 1803+ and handles large files / resume better than Invoke-WebRequest
    & curl.exe -L --fail --retry 5 -C - -o $dest $Url
    if ($LASTEXITCODE -ne 0) { throw "Download failed (curl exit code $LASTEXITCODE)" }
}

if ($Vision) {
    $mm = Join-Path $OutDir 'mmproj-Ornith-1.5-9B-f16.gguf'
    if (-not (Test-Path $mm)) {
        & curl.exe -L --fail --retry 5 -C - -o $mm "https://huggingface.co/$Repo/resolve/main/mmproj-Ornith-1.5-9B-f16.gguf"
        if ($LASTEXITCODE -ne 0) { throw "mmproj download failed (curl exit code $LASTEXITCODE)" }
    } else {
        Write-Host "Already exists: $mm"
    }
}

Get-ChildItem $dest, (Join-Path $OutDir 'mmproj-Ornith-1.5-9B-f16.gguf') -ErrorAction SilentlyContinue |
    Select-Object FullName, @{ n = 'GB'; e = { [math]::Round($_.Length / 1GB, 2) } } |
    Format-Table -AutoSize
