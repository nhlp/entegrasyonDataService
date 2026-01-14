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

# Case 1: All Tempuri (Method + Param) + Models for Fields
# Matches standard WCF with DataContract
Send-Soap @"
<tem:getInboundATFList>
    <tem:username>$username</tem:username>
    <tem:password>$password</tem:password>
    <tem:InboundDeliveryQuery>
        <mod:CompanyCode>01</mod:CompanyCode>
        <mod:MovementType>WMS_to_Host</mod:MovementType>
        <mod:WarehouseCode></mod:WarehouseCode>
    </tem:InboundDeliveryQuery>
</tem:getInboundATFList>
"@ "Case 1: Tem Method, Tem Query, Mod Fields"

# Case 2: All Tempuri (Method + Param + Fields)
Send-Soap @"
<tem:getInboundATFList>
    <tem:username>$username</tem:username>
    <tem:password>$password</tem:password>
    <tem:InboundDeliveryQuery>
        <tem:CompanyCode>01</tem:CompanyCode>
        <tem:MovementType>WMS_to_Host</tem:MovementType>
        <tem:WarehouseCode></tem:WarehouseCode>
    </tem:InboundDeliveryQuery>
</tem:getInboundATFList>
"@ "Case 2: Tem Method, Tem Query, Tem Fields"

# Case 3: Tem Method, Unqualified Param, Mod Fields
Send-Soap @"
<tem:getInboundATFList>
    <tem:username>$username</tem:username>
    <tem:password>$password</tem:password>
    <InboundDeliveryQuery xmlns="http://schemas.datacontract.org/2004/07/WMSServiceCore.Models">
        <CompanyCode>01</CompanyCode>
        <MovementType>WMS_to_Host</MovementType>
        <WarehouseCode></WarehouseCode>
    </InboundDeliveryQuery>
</tem:getInboundATFList>
"@ "Case 3: Tem Method, Mod Default Namespace"

# Case 4: The original AXAT namespace usage (Baseline)
# This is what failed, but re-verifying exact payload logic
Send-Soap @"
<axat:getInboundATFList>
    <tem:username>$username</tem:username>
    <tem:password>$password</tem:password>
    <axat:InboundDeliveryQuery>
        <axat:CompanyCode>01</axat:CompanyCode>
        <axat:WarehouseCode></axat:WarehouseCode>
        <axat:MovementType>WMS_to_Host</axat:MovementType>
    </axat:InboundDeliveryQuery>
</axat:getInboundATFList>
"@ "Case 4: AXAT Namespace (Baseline)"

# Case 5: Wrapper is getInboundDelivery (Shared Schema Element)
Send-Soap @"
<tem:getInboundDelivery>
    <tem:username>$username</tem:username>
    <tem:password>$password</tem:password>
    <tem:InboundDeliveryQuery>
        <mod:CompanyCode>01</mod:CompanyCode>
        <mod:MovementType>WMS_to_Host</mod:MovementType>
        <mod:WarehouseCode></mod:WarehouseCode>
    </tem:InboundDeliveryQuery>
</tem:getInboundDelivery>
"@ "Case 5: Wrapper getInboundDelivery"

# Case 6: Wrapper getInboundDelivery + Local Params
Send-Soap @"
<tem:getInboundDelivery>
    <tem:username>$username</tem:username>
    <tem:password>$password</tem:password>
    <tem:InboundDeliveryQuery>
        <tem:CompanyCode>01</tem:CompanyCode>
        <tem:MovementType>WMS_to_Host</tem:MovementType>
        <tem:WarehouseCode></tem:WarehouseCode>
    </tem:InboundDeliveryQuery>
</tem:getInboundDelivery>
"@ "Case 6: Wrapper getInboundDelivery + Local Params"

# Case 7: Bare Style (No Operation Wrapper)
Send-Soap @"
    <tem:username>$username</tem:username>
    <tem:password>$password</tem:password>
    <mod:InboundDeliveryQuery>
        <mod:CompanyCode>01</mod:CompanyCode>
        <mod:MovementType>WMS_to_Host</mod:MovementType>
        <mod:WarehouseCode></mod:WarehouseCode>
    </mod:InboundDeliveryQuery>
"@ "Case 7: Bare Style (Multipart Literal)"

# Case 8: Bare Style + tempuri Query
Send-Soap @"
    <tem:username>$username</tem:username>
    <tem:password>$password</tem:password>
    <tem:InboundDeliveryQuery>
        <tem:CompanyCode>01</tem:CompanyCode>
        <tem:WarehouseCode></tem:WarehouseCode>
        <tem:MovementType>WMS_to_Host</tem:MovementType>
    </tem:InboundDeliveryQuery>
"@ "Case 8: Bare Style + tempuri Query"

# Case 9: Bare Style + axat Query
Send-Soap @"
    <tem:username>$username</tem:username>
    <tem:password>$password</tem:password>
    <axat:InboundDeliveryQuery>
        <axat:CompanyCode>01</axat:CompanyCode>
        <axat:WarehouseCode></axat:WarehouseCode>
        <axat:MovementType>WMS_to_Host</axat:MovementType>
    </axat:InboundDeliveryQuery>
"@ "Case 9: Bare Style + axat Query"

# Case 11: Bare Style + Unqualified Query Element + Mod Fields
Send-Soap @"
    <tem:username>$username</tem:username>
    <tem:password>$password</tem:password>
    <InboundDeliveryQuery xmlns="">
        <mod:CompanyCode>01</mod:CompanyCode>
        <mod:WarehouseCode></mod:WarehouseCode>
        <mod:MovementType>WMS_to_Host</mod:MovementType>
    </InboundDeliveryQuery>
"@ "Case 11: Unqualified Query Wrapper"



