$url = "http://195.142.120.171:8080/AxataServicePool.svc?singleWsdl"
$action = "http://tempuri.org/IAxataServicePool/getInboundATFList"
$username = "Europeantest"
$password = "ETest202519"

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

# Case 16: Tem Wrapper, Axat Query
Send-Soap @"
<tem:getInboundATFList>
    <tem:username>$username</tem:username>
    <tem:password>$password</tem:password>
    <axat:InboundDeliveryQuery>
        <axat:CompanyCode>01</axat:CompanyCode>
        <axat:WarehouseCode></axat:WarehouseCode>
        <axat:MovementType>WMS_to_Host</axat:MovementType>
    </axat:InboundDeliveryQuery>
</tem:getInboundATFList>
"@ "Case 16: Tem Wrapper, Axat Query"

# Case 17: Tem Wrapper, Mod Query
Send-Soap @"
<tem:getInboundATFList>
    <tem:username>$username</tem:username>
    <tem:password>$password</tem:password>
    <mod:InboundDeliveryQuery>
         <mod:CompanyCode>01</mod:CompanyCode>
         <mod:WarehouseCode></mod:WarehouseCode>
         <mod:MovementType>WMS_to_Host</mod:MovementType>
    </mod:InboundDeliveryQuery>
</tem:getInboundATFList>
"@ "Case 17: Tem Wrapper, Mod Query"
