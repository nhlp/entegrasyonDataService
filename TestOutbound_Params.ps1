# Load Configuration
. "$PSScriptRoot\load_config.ps1"
# $action is set in load_config, but ensuring it matches this specific test if needed:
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
        Write-Host "Response:" -ForegroundColor Green
        $content = $response.Content
        if ($content.Contains("No rows Selected")) {
            Write-Host "NO ROWS" -ForegroundColor Yellow
        }
        else {
            Write-Host "SUCCESS - Data Found!" -ForegroundColor Green
            # Snippet
            if ( $content.Length -gt 500 ) { Write-Host $content.Substring(0, 500) } else { Write-Host $content }
        }
    }
    catch {
        Write-Host "Error: $_" -ForegroundColor Red
    }
    Write-Host "---------------------------------------------------"
}

# 1. Company Code M01 (Found in data)
Send-Soap @"
    <OutboundDeliveryQuery xmlns="">
        <CompanyCode>M01</CompanyCode>
        <WarehouseCode>01</WarehouseCode>
        <StartDate>2024-01-01T00:00:00</StartDate>
    </OutboundDeliveryQuery>
"@ "Case 1: CompanyCode=M01, WH=01"

# 2. Company Code Empty
Send-Soap @"
    <OutboundDeliveryQuery xmlns="">
        <CompanyCode></CompanyCode>
        <WarehouseCode>01</WarehouseCode>
        <StartDate>2024-01-01T00:00:00</StartDate>
    </OutboundDeliveryQuery>
"@ "Case 2: CompanyCode=EMPTY, WH=01"

# 3. Company Code EF (Original)
Send-Soap @"
    <OutboundDeliveryQuery xmlns="">
        <CompanyCode>EF</CompanyCode>
        <WarehouseCode>01</WarehouseCode>
        <StartDate>2024-01-01T00:00:00</StartDate>
    </OutboundDeliveryQuery>
"@ "Case 3: CompanyCode=EF (Original)"

# Case: Empty Company Code with User's Date
Send-Soap @"
    <OutboundDeliveryQuery xmlns="">
        <CompanyCode></CompanyCode>
        <WarehouseCode>01</WarehouseCode>
        <StartDate>2024-02-14T00:00:00</StartDate>
    </OutboundDeliveryQuery>
"@ "Case: User Date + Empty Company Code"
