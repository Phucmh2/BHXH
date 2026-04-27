# ============================================================
# download-libs.ps1
# Tải toàn bộ thư viện client-side về wwwroot/lib/
# Chạy một lần trên máy dev trước khi publish lên server
# ============================================================
$ErrorActionPreference = "Stop"
$base = "$PSScriptRoot\wwwroot\lib"

function Download($url, $dest) {
    $dir = Split-Path $dest -Parent
    if (!(Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
    Write-Host "  GET $url" -ForegroundColor Cyan
    Invoke-WebRequest -Uri $url -OutFile $dest -UseBasicParsing
}

# ── DataTables 1.13.7 ────────────────────────────────────────────────────────
$dtBase = "https://cdn.datatables.net/1.13.7"
Download "$dtBase/css/dataTables.bootstrap5.min.css"  "$base\datatables\css\dataTables.bootstrap5.min.css"
Download "$dtBase/js/jquery.dataTables.min.js"        "$base\datatables\js\jquery.dataTables.min.js"
Download "$dtBase/js/dataTables.bootstrap5.min.js"    "$base\datatables\js\dataTables.bootstrap5.min.js"

Write-Host "`nHoan tat! Bay gio chay: libman restore" -ForegroundColor Green
