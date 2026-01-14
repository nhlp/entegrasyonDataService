$connString = "Server=localhost;Database=master;User Id=Asist;Password=18811938;TrustServerCertificate=True;"
try {
    $conn = New-Object System.Data.SqlClient.SqlConnection($connString)
    $conn.Open()
    Write-Host "SUCCESS: Connected to SQL Server."
    Write-Host "Available Databases:"
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = "SELECT name FROM sys.databases WHERE name NOT IN ('master','tempdb','model','msdb') ORDER BY name"
    $reader = $cmd.ExecuteReader()
    while ($reader.Read()) { 
        Write-Host " - $($reader["name"])" 
    }
    $conn.Close()
} catch {
    Write-Host "ERROR: Connection Failed."
    Write-Host $_.Exception.Message
}
