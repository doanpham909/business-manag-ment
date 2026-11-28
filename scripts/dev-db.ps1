<#
.SYNOPSIS
  Bật / tắt / xem trạng thái PostgreSQL dùng cho phát triển (cụm riêng, cổng 55433).

.DESCRIPTION
  Dữ liệu nằm ở %LOCALAPPDATA%\bms-dev\pgdata (ngoài repo, không mất khi tắt máy).
  Mật khẩu user postgres nằm ở %LOCALAPPDATA%\bms-dev\pgpass.secret; backend đọc chuỗi kết nối từ
  dotnet user-secrets (apps/api). Không commit mật khẩu.

.EXAMPLE
  ./scripts/dev-db.ps1 start
  ./scripts/dev-db.ps1 status
  ./scripts/dev-db.ps1 stop
#>
param([ValidateSet('start', 'stop', 'status')][string]$Action = 'start')

$pgBin = 'C:\Program Files\PostgreSQL\18\bin'
$root = Join-Path $env:LOCALAPPDATA 'bms-dev'
$data = Join-Path $root 'pgdata'
$log = Join-Path $root 'postgres.log'

if (-not (Test-Path (Join-Path $data 'PG_VERSION'))) {
    Write-Error "Chưa có cụm dữ liệu tại $data. Xem apps/api/README.md mục 'Database phát triển'."
    exit 1
}

switch ($Action) {
    'start'  { & "$pgBin\pg_ctl.exe" -D $data -l $log -w start }
    'stop'   { & "$pgBin\pg_ctl.exe" -D $data -w stop }
    'status' { & "$pgBin\pg_ctl.exe" -D $data status }
}
