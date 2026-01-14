
try {
    # Load the assembly (assuming debug build is relatively fresh or we can just parse the file to check logic if build fails)
    # Since I'm not running a build, I'll inspect the files directly for correctness via grep/content check 
    # But better to try to instantiate if possible. 
    # Let's just do a textual verification of the settings file content for now as a quick check.
    
    $settingsPath = "c:\Users\nebimadmin\Desktop\ulutransIntegrationWin\Properties\Settings.settings"
    [xml]$settings = Get-Content $settingsPath
    $apiUrlExt = $settings.SettingsFile.Settings.Setting | Where-Object { $_.Name -eq "ApiUrlExt" }
    
    if ($apiUrlExt) {
        Write-Host "SUCCESS: ApiUrlExt found in Settings.settings"
        Write-Host "Value: $($apiUrlExt.Value.Profile)"
        if ($apiUrlExt.Value.InnerText -eq "http://195.142.120.171:8080/AxataServicePoolEXT.svc?singleWsdl") {
            Write-Host "SUCCESS: Value matches expected URL"
        }
        else {
            Write-Host "ERROR: Value does not match expected URL"
        }
    }
    else {
        Write-Host "ERROR: ApiUrlExt not found in Settings.settings"
    }

    $soapClientPath = "c:\Users\nebimadmin\Desktop\ulutransIntegrationWin\SoapClient.cs"
    $soapClientContent = Get-Content $soapClientPath -Raw
    if ($soapClientContent -match "bool useExtService = false") {
        Write-Host "SUCCESS: SendSoapRequestAsync signature updated"
    }
    else {
        Write-Host "ERROR: SendSoapRequestAsync signature request NOT updated"
    }
    
    if ($soapClientContent -match "useExtService \? Settings.Default.ApiUrlExt : Settings.Default.ApiUrl") {
        Write-Host "SUCCESS: URL selection logic found"
    }
    else {
        Write-Host "ERROR: URL selection logic NOT found"
    }

}
catch {
    Write-Host "Error during verification: $_"
}
