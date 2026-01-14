$url = "http://195.142.120.171:8080/AxataServicePool.svc?singleWsdl"
$action = "http://tempuri.org/IAxataServicePool/getOutBoundDeliveryList"
$username = "Europeantest"
$password = "ETest202519"

$envelope = @"
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" 
                  xmlns:tem="http://tempuri.org/" 
                  xmlns:axat="http://axatawms">
   <soapenv:Header/>
   <soapenv:Body>
        <tem:username>$username</tem:username>
        <tem:password>$password</tem:password>
        <OutboundDeliveryQuery xmlns="">
            <CompanyCode>EF</CompanyCode>
            <WarehouseCode>01</WarehouseCode>
            <Status>0</Status>
        </OutboundDeliveryQuery>
   </soapenv:Body>
</soapenv:Envelope>
"@

Write-Host "Testing Outbound Delivery List (Integration Test)..." -ForegroundColor Cyan
try {
    $response = Invoke-WebRequest -Uri $url -Method Post -ContentType "text/xml; charset=utf-8" -Body $envelope -Headers @{ "SOAPAction" = $action }
    Write-Host "Success! Response received." -ForegroundColor Green
    $content = $response.Content
    Write-Host $content

    if ($content -match "OutboundDeliveryList") {
        Write-Host "Parsing Verification: OK (Found OutboundDeliveryList)" -ForegroundColor Green
    }
    else {
        Write-Host "Parsing Verification: Warning (OutboundDeliveryList not found in response)" -ForegroundColor Yellow
    }
}
catch {
    Write-Host "Error: $_" -ForegroundColor Red
    if ($_.Exception.Response) {
        $reader = New-Object System.IO.StreamReader $_.Exception.Response.GetResponseStream()
        Write-Host $reader.ReadToEnd()
    }
}
