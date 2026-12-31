# Builds Glide.exe from the vendored, pin-checked source in third_party\glide.
# Never downloads a Glide binary. Needs Rust (edition 2024) and windres (MinGW) on PATH.
# Usage:  powershell -ExecutionPolicy Bypass -File scripts\build-glide.ps1
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Set-Location $root

$pinFile = Join-Path $root 'third_party\glide\PINNED_COMMIT'
$want = '2ba2f1d8a2ef4bde08b468975edd40214554a58e'
if (-not (Test-Path $pinFile)) { throw "missing $pinFile" }
$got = (Get-Content -LiteralPath $pinFile -Raw).Trim()
if ($got -ne $want) { throw "Glide pin mismatch: PINNED_COMMIT is '$got', expected $want" }

$src = Join-Path $root 'third_party\glide'
foreach ($need in @('Cargo.toml', 'Cargo.lock', 'build.rs', 'LICENSE', 'src\main.rs', 'assets\glide.ico')) {
  $p = Join-Path $src $need
  if (-not (Test-Path $p)) { throw "vendored Glide is missing $need" }
}

function Add-MingwWindres {
  $candidates = @(
    'C:\msys64\mingw64\bin',
    'C:\msys64\ucrt64\bin',
    'C:\mingw64\bin',
    'C:\ProgramData\chocolatey\bin'
  )
  foreach ($d in $candidates) {
    if (Test-Path (Join-Path $d 'windres.exe')) {
      $env:PATH = $d + ';' + $env:PATH
      Write-Host "windres: $(Join-Path $d 'windres.exe')"
      return
    }
  }
  $wr = Get-Command windres -ErrorAction SilentlyContinue
  if ($wr) { Write-Host "windres: $($wr.Source)"; return }
  throw 'windres (MinGW) was not found. Glide build.rs needs it on PATH.'
}

Add-MingwWindres

$rustup = Get-Command rustup -ErrorAction SilentlyContinue
if (-not $rustup) { throw 'rustup was not found' }
$cargo = Get-Command cargo -ErrorAction SilentlyContinue
if (-not $cargo) { throw 'cargo was not found' }

Write-Host ("rustc: " + (& rustc --version))
Write-Host ("cargo: " + (& cargo --version))

# Glide's own docs build with the GNU target (windres). Fall back to MSVC if GNU is unavailable.
$gnu = 'x86_64-pc-windows-gnu'
$msvc = 'x86_64-pc-windows-msvc'
& rustup target add $gnu | Out-Host
$target = $gnu
$env:CARGO_TARGET_DIR = Join-Path $root 'third_party\glide\target'

Push-Location $src
try {
  & cargo build --release --locked --bin Glide --target $target
  if ($LASTEXITCODE -ne 0) {
    Write-Host "GNU target build failed ($LASTEXITCODE); trying $msvc"
    & rustup target add $msvc | Out-Host
    $target = $msvc
    & cargo build --release --locked --bin Glide --target $target
    if ($LASTEXITCODE -ne 0) { throw "Glide cargo build failed ($LASTEXITCODE)" }
  }
} finally {
  Pop-Location
}

$built = Join-Path $env:CARGO_TARGET_DIR (Join-Path $target 'release\Glide.exe')
if (-not (Test-Path $built)) { throw "Glide.exe was not produced at $built" }

$outDir = Join-Path $root 'modules\glide'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
Copy-Item -LiteralPath $built -Destination (Join-Path $outDir 'Glide.exe') -Force
Copy-Item -LiteralPath (Join-Path $root 'LICENSE-Glide.txt') -Destination (Join-Path $outDir 'LICENSE-Glide.txt') -Force

$f = Get-Item (Join-Path $outDir 'Glide.exe')
Write-Host ("Built modules\glide\Glide.exe  {0} bytes  SHA256 {1}  pin {2}  target {3}" -f $f.Length, (Get-FileHash $f.FullName -Algorithm SHA256).Hash, $want, $target)
