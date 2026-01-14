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
        Write-Host "Response:" -ForegroundColor Green
        # Pretty print if possible, or just raw
        $content = $response.Content
        if ($content.Length -gt 1000) {
            Write-Host $content.Substring(0, 1000) "... (truncated)"
        }
        else {
            Write-Host $content
        }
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

# 1. Standard Case (As logged)
Send-Soap @"
    <OutboundDeliveryQuery xmlns="">
        <CompanyCode>EF</CompanyCode>
        <WarehouseCode>01</WarehouseCode>
        <MovementType>WMS_to_Host</MovementType>
        <StartDate>2024-01-01T00:00:00</StartDate>
    </OutboundDeliveryQuery>
"@ "Case 1: Standard Logged Request (Last 2 Years)"

# 2. Add EndDate (Maybe required?)
Send-Soap @"
    <OutboundDeliveryQuery xmlns="">
        <CompanyCode>EF</CompanyCode>
        <WarehouseCode>01</WarehouseCode>
        <MovementType>WMS_to_Host</MovementType>
        <StartDate>2024-01-01T00:00:00</StartDate>
        <EndDate>2026-12-31T23:59:59</EndDate>
    </OutboundDeliveryQuery>
"@ "Case 2: With EndDate"

# 3. Minimal - Just StartDate
Send-Soap @"
    <OutboundDeliveryQuery xmlns="">
        <StartDate>2024-01-01T00:00:00</StartDate>
    </OutboundDeliveryQuery>
"@ "Case 3: Minimal (Only StartDate)"

# 4. Minimal - StartDate and Company/WH
Send-Soap @"
    <OutboundDeliveryQuery xmlns="">
        <CompanyCode>EF</CompanyCode>
        <WarehouseCode>01</WarehouseCode>
        <StartDate>2024-01-01T00:00:00</StartDate>
    </OutboundDeliveryQuery>
"@ "Case 4: StartDate + WH/Comp Only"

# 5. Namespace: tem (tempuri)
Send-Soap @"
    <tem:OutboundDeliveryQuery>
        <tem:CompanyCode>EF</tem:CompanyCode>
        <tem:WarehouseCode>01</tem:WarehouseCode>
        <tem:StartDate>2024-01-01T00:00:00</tem:StartDate>
    </tem:OutboundDeliveryQuery>
"@ "Case 5: Tempuri Namespace"

# 6. Status Parameters
Send-Soap @"
    <OutboundDeliveryQuery xmlns="">
        <CompanyCode>EF</CompanyCode>
        <WarehouseCode>01</WarehouseCode>
        <Status>1</Status>
        <StartDate>2024-01-01T00:00:00</StartDate>
    </OutboundDeliveryQuery>
"@ "Case 6: Status = 1"

# 7. Empty Movement Type
Send-Soap @"
    <OutboundDeliveryQuery xmlns="">
        <CompanyCode>EF</CompanyCode>
        <WarehouseCode>01</WarehouseCode>
        <MovementType></MovementType>
        <StartDate>2024-01-01T00:00:00</StartDate>
    </OutboundDeliveryQuery>
"@ "Case 7: Empty Movement Type"
