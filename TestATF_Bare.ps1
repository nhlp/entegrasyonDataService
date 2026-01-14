$url = "http://195.142.120.171:8080/AxataServicePool.svc?singleWsdl"
$username = "Europeantest"
$password = "ETest202519"

Function Send-Soap-Bare ($desc, $bodyContent) {
    $soap = @"
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" xmlns:tem="http://tempuri.org/" xmlns:axat="http://axatawms" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">
   <soapenv:Header/>
   <soapenv:Body>
       <tem:username>$username</tem:username>
       <tem:password>$password</tem:password>
       $bodyContent
   </soapenv:Body>
</soapenv:Envelope>
"@
    Write-Host "TEST: $desc"
    # Write-Host "Payload: $soap"
    try {
        $response = Invoke-WebRequest -Uri $url -Method Post -Body $soap -ContentType "text/xml; charset=utf-8" -Headers @{ "SOAPAction" = "http://tempuri.org/IAxataServicePool/getInboundATFList" }
        Write-Host "Response Code: $($response.StatusCode)"
        $content = $response.Content
        if ($content -match "<message>(.*?)</message>") {
            Write-Host "Message: $($matches[1])"
        }
        else {
            Write-Host "Response Body: $content"
        }
    }
    catch {
        Write-Host "Error: $_"
        if ($_.Exception.Response) {
            $reader = New-Object System.IO.StreamReader $_.Exception.Response.GetResponseStream()
            $fault = $reader.ReadToEnd()
            if ($fault -match "<message>(.*?)</message>") {
                Write-Host "Fault Message: $($matches[1])"
            }
            else {
                Write-Host "Fault Response: $fault"
            }
        }
    }
    Write-Host "--------------------------------------------------"
}

# 6. BARE BODY (No method wrapper) + InboundDeliveryQuery (No Namespace)
$body6 = @"
<InboundDeliveryQuery xmlns="">
    <CompanyCode>EF</CompanyCode>
    <WarehouseCode>01</WarehouseCode>
    <Status>0</Status>
    <MovementType>WMS_to_Host</MovementType>
</InboundDeliveryQuery>
"@
Send-Soap-Bare "6. Bare Body, No NS Query" $body6

# 7. BARE BODY + InboundDeliveryQuery (tem Namespace - Just in case)
$body7 = @"
<tem:InboundDeliveryQuery>
    <tem:CompanyCode>EF</tem:CompanyCode>
    <tem:WarehouseCode>01</tem:WarehouseCode>
    <tem:Status>0</tem:Status>
    <tem:MovementType>WMS_to_Host</tem:MovementType>
</tem:InboundDeliveryQuery>
"@
Send-Soap-Bare "7. Bare Body, tem NS" $body7

# 8. BARE BODY + InboundDeliveryQuery (Mixed: Wrapper tem, Inner Bare)
$body8 = @"
<tem:InboundDeliveryQuery>
    <CompanyCode>EF</CompanyCode>
    <WarehouseCode>01</WarehouseCode>
    <Status>0</Status>
    <MovementType>WMS_to_Host</MovementType>
</tem:InboundDeliveryQuery>
"@
Send-Soap-Bare "8. Bare Body, Mixed NS" $body8
