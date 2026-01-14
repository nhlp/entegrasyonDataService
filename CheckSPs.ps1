$connString = "Server=localhost;Database=EFSI_V3;User Id=Asist;Password=18811938;TrustServerCertificate=True;"
$spList = @(
    "qry_ExportAccountForUlustrans",
    "qry_ExportAccountAddressForUlustrans",
    "qry_ExportProductForUlustrans",
    "qry_ExportProductBarcodeForUlustrans",
    "qry_ExportProductPropertyForUlustrans",
    "qry_GoodsInForUlustrans",
    "qry_GoodsOutForUlustrans"
)

try {
    $conn = New-Object System.Data.SqlClient.SqlConnection($connString)
    $conn.Open()
    Write-Host "Connected to EFSI_V3."
    
    foreach ($sp in $spList) {
        $cmd = $conn.CreateCommand()
        $cmd.CommandText = "SELECT COUNT(*) FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[$sp]') AND type in (N'P', N'PC')"
        $result = $cmd.ExecuteScalar()
        
        if ($result -eq 1) {
            Write-Host "[OK] Found SP: $sp" -ForegroundColor Green
        } else {
            Write-Host "[MISSING] Could not find SP: $sp" -ForegroundColor Red
        }
    }
    $conn.Close()
} catch {
    Write-Host "Connection Error: $_"
}
