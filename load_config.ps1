$configFile = "$PSScriptRoot\secrets.json"
if (-not (Test-Path $configFile)) {
    Write-Warning "secrets.json not found. Creating from example..."
    # Fallback to defaults or throw
    throw "secrets.json not found! Please create it."
}

$config = Get-Content $configFile | ConvertFrom-Json

# Export global variables for legacy scripts
$global:url = $config.ApiUrl
$global:action = "http://tempuri.org/IAxataServicePool/getOutBoundDeliveryList" # This might be specific
$global:username = $config.ApiUsername
$global:password = $config.ApiPassword
$global:companyCode = $config.CompanyCode
$global:warehouseCode = if ($config.WarehouseCodes) { $config.WarehouseCodes } else { "01" }

Write-Host "Configuration Loaded from secrets.json" -ForegroundColor Cyan
