# End-to-end smoke test of the Mahyar API on a local machine (Windows PowerShell 5.1 or later).
# The API must already be running. Use a test database only: it makes the test user an administrator
# and imports FAKE sample verses (not Quran text).
param(
    [string]$BaseUrl = "http://localhost:5000",
    [string]$ConnectionString = "Server=(localdb)\MSSQLLocalDB;Database=Mahyar;Trusted_Connection=True;TrustServerCertificate=True"
)
$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"
$script:failed = 0

function Call($Method, $Path, $Body, $Token) {
    $p = @{ Method = $Method; Uri = "$BaseUrl$Path"; UseBasicParsing = $true }
    if ($Token) { $p.Headers = @{ Authorization = "Bearer $Token" } }
    if ($Body) { $p.Body = ($Body | ConvertTo-Json -Depth 8); $p.ContentType = "application/json" }
    try {
        $r = Invoke-WebRequest @p
        $json = $null
        if ($r.Content -is [string] -and $r.Content) { $json = $r.Content | ConvertFrom-Json }
        return @{ Status = [int]$r.StatusCode; Json = $json }
    } catch {
        if (-not $_.Exception.Response) { throw }
        return @{ Status = [int]$_.Exception.Response.StatusCode; Json = $null }
    }
}

function Check($Name, $Response, [int[]]$Expected) {
    if ($Expected -contains $Response.Status) {
        Write-Host ("PASS  {0} ({1})" -f $Name, $Response.Status) -ForegroundColor Green
    } else {
        Write-Host ("FAIL  {0}: expected {1}, got {2}" -f $Name, ($Expected -join "/"), $Response.Status) -ForegroundColor Red
        $script:failed++
    }
}

$email = "test-$([guid]::NewGuid().ToString('N').Substring(0,8))@example.test"
$password = "Test-" + [guid]::NewGuid().ToString("N")
$login = @{ email = $email; password = $password }

Check "Register" (Call POST "/api/v1/identity/register" @{ email = $email; password = $password; displayName = "Test"; language = "fa"; timeZone = "Asia/Tehran" }) 201
$r = Call POST "/api/v1/identity/login" $login
Check "Login" $r 200
$token = $r.Json.accessToken

# There is no use case for roles yet: make the test user a content administrator directly in the database.
$sql = New-Object System.Data.SqlClient.SqlConnection $ConnectionString
$sql.Open()
$cmd = $sql.CreateCommand()
$cmd.CommandText = @"
IF NOT EXISTS (SELECT 1 FROM auth.AspNetRoles WHERE NormalizedName = 'CONTENTADMINISTRATOR')
    INSERT INTO auth.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
    VALUES (NEWID(), 'ContentAdministrator', 'CONTENTADMINISTRATOR', CONVERT(nvarchar(36), NEWID()));
INSERT INTO auth.AspNetUserRoles (UserId, RoleId)
SELECT u.Id, r.Id FROM auth.AspNetUsers u CROSS JOIN auth.AspNetRoles r
WHERE u.NormalizedEmail = @email AND r.NormalizedName = 'CONTENTADMINISTRATOR';
"@
[void]$cmd.Parameters.AddWithValue("@email", $email.ToUpperInvariant())
[void]$cmd.ExecuteNonQuery()
$sql.Close()
$token = (Call POST "/api/v1/identity/login" $login).Json.accessToken

function Surah($Number, $Name, $Count) {
    $verses = @(1..$Count | ForEach-Object { @{ verseNumber = $_; arabicText = "sample text ${Number}:$_"; juz = 1; hizb = 1; page = 1; ruku = 1 } })
    @{ number = $Number; arabicName = "sample $Number"; transliteratedName = $Name; englishMeaning = $Name; revelationType = "Meccan"; orderOfRevelation = $Number; verses = $verses }
}
$import = @{ source = "local-smoke-test"; version = "v1"; surahs = @((Surah 1 "Al-Fatiha" 7), (Surah 2 "Al-Baqarah" 3)) }
Check "Import sample verses (409 = already imported)" (Call POST "/api/v1/content/quran/import" $import $token) 201, 409

Check "List surahs" (Call GET "/api/v1/quran/surahs") 200
Check "Open surah 1" (Call GET "/api/v1/quran/surahs/1") 200
Check "Open verse 1:2" (Call GET "/api/v1/quran/surahs/1/verses/2") 200

Check "Update profile" (Call PUT "/api/v1/users/me/profile" @{ displayName = "Sara"; bio = "Hello" } $token) 200
Check "Update preferences" (Call PUT "/api/v1/users/me/preferences" @{ language = "fa"; theme = "dark"; notificationsEnabled = $true } $token) 200

$today = (Get-Date).ToString("yyyy-MM-dd")
$r = Call POST "/api/v1/reading/plans" @{ fromSurah = 1; fromVerse = 1; toSurah = 1; toVerse = 7; frequency = "Daily"; startDate = $today; deadline = (Get-Date).AddDays(7).ToString("yyyy-MM-dd") } $token
Check "Create reading plan" $r 201
$planId = $r.Json.planId
$r = Call POST "/api/v1/reading/sessions" @{ planId = $planId } $token
Check "Start reading session" $r 200, 201
Check "Complete reading session" (Call POST "/api/v1/reading/sessions/$($r.Json.sessionId)/complete" @{ surah = 1; verse = 3 } $token) 200
Check "Reading progress" (Call GET "/api/v1/reading/progress" $null $token) 200

$r = Call POST "/api/v1/users/me/exports" $null $token
Check "Request data export" $r 202
$exportId = $r.Json.id
Write-Host "Waiting for the export (the background job runs every minute)..."
$status = ""
for ($i = 0; $i -lt 30 -and $status -ne "Ready" -and $status -ne "Failed"; $i++) {
    Start-Sleep -Seconds 5
    $status = @((Call GET "/api/v1/users/me/exports" $null $token).Json)[0].status
}
if ($status -eq "Ready") {
    $zip = Join-Path (Get-Location) "my-data.zip"
    Invoke-WebRequest -UseBasicParsing -Uri "$BaseUrl/api/v1/users/me/exports/$exportId/download" -Headers @{ Authorization = "Bearer $token" } -OutFile $zip
    Write-Host "PASS  Download export -> $zip" -ForegroundColor Green
} else {
    Write-Host "FAIL  Export status: $status" -ForegroundColor Red
    $script:failed++
}

Check "Delete account with a wrong password" (Call POST "/api/v1/users/me/deletion" @{ password = "wrong-password" } $token) 400
Check "Request account deletion" (Call POST "/api/v1/users/me/deletion" @{ password = $password } $token) 202
Check "Account is blocked while deletion is pending" (Call PUT "/api/v1/users/me/profile" @{ displayName = "Sara" } $token) 403
$token = (Call POST "/api/v1/identity/login" $login).Json.accessToken
Check "Cancel deletion" (Call DELETE "/api/v1/users/me/deletion" $null $token) 204
Check "Account works again" (Call PUT "/api/v1/users/me/profile" @{ displayName = "Sara" } $token) 200
Check "Logout" (Call POST "/api/v1/identity/logout" $null $token) 204

Write-Host ""
if ($script:failed -eq 0) { Write-Host "All checks passed." -ForegroundColor Green } else { Write-Host "$script:failed check(s) failed." -ForegroundColor Red; exit 1 }
