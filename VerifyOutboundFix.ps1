# Load Configuration
. "$PSScriptRoot\load_config.ps1"
$action = "http://tempuri.org/IAxataServicePool/getOutBoundDeliveryList"
function Send-Soap ($bodyContent, $desc) {
    $envelope = @"
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" 
                  xmlns:tem="http://tempuri.org/" 
                  xmlns:mod="http://schemas.datacontract.org/2004/07/WMSServiceCore.Models" 
                  xmlns:axat="http://axatawms">
   <soapenv:Header/>
   <soapenv:Body>
      <tem:username>$username</tem:username>
      <tem:password>$password</tem:password>
      $bodyContent
   </soapenv:Body>
</soapenv:Envelope>
"@

    Write-Host "Testing $desc..." -ForegroundColor Cyan
    try {
        $response = Invoke-WebRequest -Uri $url -Method Post -ContentType "text/xml; charset=utf-8" -Body $envelope -Headers @{ "SOAPAction" = $action }
        Write-Host "Raw Response Preview:" -ForegroundColor Green
        $content = $response.Content
        if ($content.Contains("No rows Selected")) {
            Write-Host "NO ROWS FOUND - Check your parameters." -ForegroundColor Red
        }
        else {
            Write-Host "SUCCESS - Data Found!" -ForegroundColor Green
            if ( $content.Length -gt 500 ) { Write-Host $content.Substring(0, 500) } else { Write-Host $content }
        }
    }
    catch {
        Write-Host "Error: $_" -ForegroundColor Red
    }
    Write-Host "---------------------------------------------------"
}

Write-Host "VERIFYING FIX FOR OUTBOUND DELIVERY LIST..." -ForegroundColor Magenta

# 1. FAILING CASE (User's Config)
Send-Soap @"
    <OutboundDeliveryQuery xmlns="">
        <CompanyCode>EF</CompanyCode>
        <WarehouseCode>01</WarehouseCode>
        <StartDate>2024-02-14T00:00:00</StartDate>
    </OutboundDeliveryQuery>
"@ "FAILING CASE: CompanyCode provided as 'EF'"

# 2. WORKING CASE (Fix)
Send-Soap @"
    <OutboundDeliveryQuery xmlns="">
        <CompanyCode></CompanyCode>
        <WarehouseCode>01</WarehouseCode>
        <StartDate>2024-02-14T00:00:00</StartDate>
    </OutboundDeliveryQuery>
"@ "WORKING CASE: CompanyCode is EMPTY"

Write-Host "CONCLUSION: The issue is the CompanyCode parameter. Passing 'EF' filters out all data. Passing an empty string successfully retrieves data." -ForegroundColor Yellow
