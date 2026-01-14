$url = "http://195.142.120.171:8080/AxataServicePool.svc?singleWsdl"
$username = "Europeantest" 
$password = "ETest202519"

# Load payload
$payloadRaw = Get-Content -Path "user_payload.xml" -Raw
$payloadXml = [xml]$payloadRaw
$innerItems = $payloadXml.ArrayOfENT003.InnerXml

Function Send-Soap ($methodName, $bodyContent) {
    $soap = @"
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" xmlns:tem="http://tempuri.org/" xmlns:axat="http://axatawms" xmlns:mod="http://schemas.datacontract.org/2004/07/WMSServiceCore.Models" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">
   <soapenv:Header/>
   <soapenv:Body>
      <tem:username>$username</tem:username>
      <tem:password>$password</tem:password>
      $bodyContent
   </soapenv:Body>
</soapenv:Envelope>
"@
    Write-Host "Sending to $methodName..."
    try {
        $response = Invoke-WebRequest -Uri $url -Method Post -Body $soap -ContentType "text/xml; charset=utf-8" -Headers @{ "SOAPAction" = "http://tempuri.org/IAxataServicePool/$methodName" }
        Write-Host "Response Code: $($response.StatusCode)"
        Write-Host "Response Body: $($response.Content)"
    }
    catch {
        Write-Host "Error: $_"
        if ($_.Exception.Response) {
            $reader = New-Object System.IO.StreamReader $_.Exception.Response.GetResponseStream()
            Write-Host "Fault Response: $($reader.ReadToEnd())"
        }
    }
    Write-Host "--------------------------------------------------"
}

# TEST 18: axat:ENT003_List with axat:ENT003 items
Write-Host "TEST 18: ENT003_List with axat: items"
$innerAxat = $innerItems -replace "<ENT003>", "<axat:ENT003>" -replace "</ENT003>", "</axat:ENT003>"
$body18 = @"
<axat:ENT003_List>
$innerAxat
</axat:ENT003_List>
"@
Send-Soap "addSKUBarcode" $body18
