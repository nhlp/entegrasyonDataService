# Load Configuration
. "$PSScriptRoot\load_config.ps1"
$action = "http://tempuri.org/IAxataServicePool/getInboundATFList"
function Send-Soap ($bodyContent, $desc) {
    $envelope = @"
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" 
                  xmlns:tem="http://tempuri.org/" 
                  xmlns:mod="http://schemas.datacontract.org/2004/07/WMSServiceCore.Models" 
                  xmlns:axat="http://axatawms">
   <soapenv:Header/>
   <soapenv:Body>
      $bodyContent
   </soapenv:Body>
</soapenv:Envelope>
"@

    Write-Host "Testing $desc..." -ForegroundColor Cyan
    try {
        $response = Invoke-WebRequest -Uri $url -Method Post -ContentType "text/xml; charset=utf-8" -Body $envelope -Headers @{ "SOAPAction" = $action }
        Write-Host "Response:" -ForegroundColor Green
        Write-Host $response.Content
    }
    catch {
        Write-Host "Error: $_" -ForegroundColor Red
        if ($_.Exception.Response) {
            $reader = New-Object System.IO.StreamReader $_.Exception.Response.GetResponseStream()
            Write-Host $reader.ReadToEnd()
        }
    }
    Write-Host "---------------------------------------------------"
}

# Case 18: Completely Unqualified Query + Bare
Send-Soap @"
    <tem:username>$username</tem:username>
    <tem:password>$password</tem:password>
    <InboundDeliveryQuery xmlns="">
        <CompanyCode>01</CompanyCode>
        <WarehouseCode></WarehouseCode>
        <MovementType>WMS_to_Host</MovementType>
    </InboundDeliveryQuery>
"@ "Case 18: Unqualified Query + Unqualified Fields"
