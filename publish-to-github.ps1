# ═══════════════════════════════════════════════════════════════
# File        : publish-to-github.ps1 (.ps1)
# Description : First-time GitHub publish for this project — init, commit, remote, push, tag.
# Author      : DeZ4p
# Telegram    : https://t.me/DeZ4p
# GitHub      : https://github.com/DeZ4p
# Email       : babak.inj3ct0r@gmail.com
# Usage       : right-click → Run with PowerShell, or: .\publish-to-github.ps1
# ═══════════════════════════════════════════════════════════════
param(
    [string]$User    = "DeZ4p",
    [string]$Repo    = "GtaVPlayApp",
    [string]$Message = "feat: v1.0.0 - GTA V Error Code 0 launcher"
)

$ErrorActionPreference = "Stop"
Set-Location -Path $PSScriptRoot

if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    Write-Host "Git is not installed. Get it from https://git-scm.com/download/win" -ForegroundColor Red
    exit 1
}

$remote = "https://github.com/$User/$Repo.git"
Write-Host "==> repository: $remote" -ForegroundColor Cyan

# 1) a source zip carries files, not history — create the repository here if it is missing
if (-not (Test-Path ".git")) {
    Write-Host "==> git init" -ForegroundColor Cyan
    git init -b main | Out-Null
}

# 2) local identity (only used for commits made by this script)
git config user.name  "DeZ4p"                       | Out-Null
git config user.email "babak.inj3ct0r@gmail.com"    | Out-Null

# 3) commit whatever is new
git add -A
$pending = git status --porcelain
if ($pending) {
    Write-Host "==> commit" -ForegroundColor Cyan
    git commit -m $Message | Out-Null
} else {
    Write-Host "==> nothing new to commit" -ForegroundColor DarkGray
}

# 4) attach (or re-point) the remote
$existing = git remote 2>$null
if ($existing -contains "origin") {
    git remote set-url origin $remote | Out-Null
} else {
    git remote add origin $remote | Out-Null
}

# 5) push main
Write-Host "==> git push -u origin main (a browser window may ask you to sign in)" -ForegroundColor Cyan
git push -u origin main

# 6) tag the version read from the project file
$version = (Select-String -Path "GtaVPlayApp.csproj" -Pattern "<Version>(.+?)</Version>").Matches[0].Groups[1].Value
if (-not (git tag --list "v$version")) {
    git tag -a "v$version" -m "Release v$version"
    git push origin "v$version"
    Write-Host "==> tagged v$version" -ForegroundColor Cyan
}

Write-Host ""
Write-Host "DONE. Next steps:" -ForegroundColor Green
Write-Host "  1) About panel  -> add the description + topics from docs/SEO-KEYWORDS.md"
Write-Host "  2) Releases     -> https://github.com/$User/$Repo/releases/new  (tag v$version)"
Write-Host "     attach: GtaVPlayApp-Setup-$version.exe, -portable.zip, -source.zip"
Write-Host "  3) Issues       -> create and PIN 'GTA V Error Code 0 - fix (Windows 10/11, offline)'"
