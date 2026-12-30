# Lokal bazanı hazırlayır: PostgreSQL istifadəçisi, baza, user-secrets, cədvəllər, sonra tətbiqi başladır.
# Bu faylda sirr yoxdur. postgres şifrəsini yalnız sən, bu pəncərədə yazırsan; o heç yerdə saxlanılmır.
# İşə salmaq:  powershell -NoExit -File scripts\setup-db.ps1
# -CheckOnly: heç nə dəyişmir, yalnız psql və portu tapır.
param([switch]$CheckOnly)

$ErrorActionPreference = 'Stop'
$OutputEncoding = [Text.Encoding]::ASCII   # psql-ə və dotnet-ə gedən mətn BOM-suz olsun
$Role = 'login_mvc_app'
$Db = 'login_mvc'
$SecretKey = 'ConnectionStrings:Default'
$Root = Split-Path -Parent $PSScriptRoot

function Say($text, $color = 'Gray') { Write-Host $text -ForegroundColor $color }
function Confirm-Yes($question) { (Read-Host "$question (h = hə / y = yox)").Trim().ToLowerInvariant() -eq 'h' }

function Find-Postgres {
    $svc = Get-CimInstance Win32_Service | Where-Object { $_.Name -like 'postgresql*18*' } | Select-Object -First 1
    if (-not $svc) { throw 'PostgreSQL 18 xidməti tapılmadı.' }
    if ($svc.State -ne 'Running') { throw "PostgreSQL xidməti ($($svc.Name)) işləmir. Əvvəl onu başlat." }
    if ($svc.PathName -notmatch '^"?(.+?)\\pg_ctl\.exe') { throw 'PostgreSQL qovluğu tapılmadı.' }
    $psql = Join-Path $Matches[1] 'psql.exe'
    if (-not (Test-Path -LiteralPath $psql)) { throw "psql.exe tapılmadı: $psql" }
    $ids = @(Get-CimInstance Win32_Process -Filter "ParentProcessId=$($svc.ProcessId)" |
        Where-Object { $_.Name -eq 'postgres.exe' } | ForEach-Object { $_.ProcessId })
    $port = Get-NetTCPConnection -State Listen | Where-Object { $ids -contains $_.OwningProcess } |
        Select-Object -First 1 -ExpandProperty LocalPort
    if (-not $port) { throw 'PostgreSQL-in portu tapılmadı.' }
    [pscustomobject]@{ Psql = $psql; Port = $port }
}

# SQL stdin ilə gedir ki, əmr sətrində görünməsin. terse: xətada SQL mətni (və içindəki şifrə) çap olunmur.
function Invoke-Sql($sql) {
    $out = $sql | & $pg.Psql -X -q -At -w -v ON_ERROR_STOP=1 -v VERBOSITY=terse -h localhost -p $pg.Port -U postgres -d postgres -f -
    if ($LASTEXITCODE -ne 0) { throw 'PostgreSQL əmri alınmadı. Səbəb yuxarıdakı sətirdədir.' }
    ($out | Out-String).Trim()
}

function New-HexPassword {
    $bytes = New-Object byte[] 32
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    -join ($bytes | ForEach-Object { $_.ToString('x2') })
}

function Invoke-Dotnet([string[]]$arguments, $what) {
    & dotnet @arguments
    if ($LASTEXITCODE -ne 0) { throw "$what alınmadı. Səbəb yuxarıdakı sətirlərdədir." }
}

try {
    Set-Location -LiteralPath $Root
    $pg = Find-Postgres
    Say "PostgreSQL tapıldı: localhost:$($pg.Port)"
    if ($CheckOnly) { Say "psql: $($pg.Psql)"; Say 'Yoxlama bitdi, heç nə dəyişmədi.' 'Green'; return }

    Say ''
    Say 'Bu skript nə edəcək:' 'Cyan'
    Say "  1. PostgreSQL-də '$Role' istifadəçisini və '$Db' bazasını yaradacaq"
    Say '  2. Təsadüfi şifrə yaradıb qoşulma məlumatını user-secrets-ə yazacaq (ekranda göstərmədən)'
    Say '  3. Cədvəlləri yaradacaq'
    Say '  4. Tətbiqi bu pəncərədə yenidən başladacaq'
    Say 'Mövcud heç nə silinmir. Ləğv etmək üçün pəncərəni bağla.'
    Say ''

    $listed = & dotnet user-secrets list
    if ($LASTEXITCODE -ne 0) { throw 'user-secrets oxunmadı.' }
    if (@($listed) -match "^$SecretKey\s*=") {
        if (-not (Confirm-Yes 'user-secrets-də qoşulma məlumatı artıq var. Yenisi ilə əvəz olunsun?')) { Say 'Ləğv edildi, heç nə dəyişmədi.' 'Yellow'; return }
    }
    $listed = $null

    try {
        $ok = $false
        for ($i = 1; $i -le 3 -and -not $ok; $i++) {
            $secure = Read-Host "PostgreSQL-in 'postgres' istifadəçisinin şifrəsi (quraşdıranda yazdığın)" -AsSecureString
            $env:PGPASSWORD = [Net.NetworkCredential]::new('', $secure).Password
            if (-not $env:PGPASSWORD) { Say 'Şifrə boşdur.' 'Yellow'; continue }
            try { $ok = (Invoke-Sql 'SELECT 1;') -eq '1' } catch { Say 'Qoşulmaq olmadı. Səbəb yuxarıdakı sətirdədir; çox vaxt şifrə səhv olur.' 'Yellow' }
        }
        if (-not $ok) { throw 'postgres istifadəçisi ilə qoşulmaq alınmadı. Heç nə dəyişmədi.' }

        $owner = Invoke-Sql "SELECT pg_get_userbyid(datdba) FROM pg_database WHERE datname = '$Db';"
        if ($owner -and $owner -ne $Role) { throw "'$Db' bazası artıq var, amma sahibi '$owner'-dir. Ona toxunmadım." }
        $roleExists = (Invoke-Sql "SELECT 1 FROM pg_roles WHERE rolname = '$Role';") -eq '1'
        if ($roleExists -and -not (Confirm-Yes "'$Role' istifadəçisi artıq var. Ona yeni şifrə verilsin?")) { Say 'Ləğv edildi, heç nə dəyişmədi.' 'Yellow'; return }

        $password = New-HexPassword
        $verb = if ($roleExists) { 'ALTER' } else { 'CREATE' }
        # SET sətirləri: şifrə olan əmr PostgreSQL-in jurnalına düşməsin.
        Invoke-Sql @"
SET log_statement = 'none';
SET log_min_duration_statement = -1;
SET log_min_error_statement = 'panic';
SET password_encryption = 'scram-sha-256';
$verb ROLE $Role WITH LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD '$password';
"@ | Out-Null
        Say "İstifadəçi hazırdır: $Role" 'Green'

        if ($owner) { Say "Baza artıq var, saxlanıldı: $Db" 'Green' }
        else { Invoke-Sql "CREATE DATABASE $Db OWNER $Role;" | Out-Null; Say "Baza yaradıldı: $Db" 'Green' }
    }
    finally { Remove-Item Env:PGPASSWORD -ErrorAction SilentlyContinue; $secure = $null }

    @{ $SecretKey = "Host=localhost;Port=$($pg.Port);Database=$Db;Username=$Role;Password=$password" } |
        ConvertTo-Json -Compress | & dotnet user-secrets set | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Qoşulma məlumatı user-secrets-ə yazılmadı.' }
    $password = $null
    Say 'Qoşulma məlumatı user-secrets-ə yazıldı.' 'Green'

    Remove-Item Env:ConnectionStrings__Default -ErrorAction SilentlyContinue
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    # Yalnız bu layihə qovluğundan işləyən tətbiq dayandırılır.
    Get-CimInstance Win32_Process -Filter "Name='Login_Mvc.exe'" |
        Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith("$Root\", [StringComparison]::OrdinalIgnoreCase) } |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force }
    Start-Sleep -Seconds 2

    Invoke-Dotnet @('tool', 'restore') 'dotnet-ef alətinin bərpası'
    Invoke-Dotnet @('ef', 'database', 'update') 'Cədvəllərin yaradılması'
    Say ''
    Say 'Baza hazırdır. Tətbiq başlayır: http://localhost:5143/Account/Register' 'Green'
    Say 'Bu pəncərə açıq qaldıqca tətbiq işləyir.' 'Green'
    & dotnet run --launch-profile http
}
catch { Say ''; Say "XƏTA: $($_.Exception.Message)" 'Red' }
