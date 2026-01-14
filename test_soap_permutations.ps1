$url = "http://195.142.120.171:8080/AxataServicePool.svc?singleWsdl"
$action = "http://tempuri.org/IAxataServicePool/addFirmMaster"
$user = "Europeantest"
$pass = "ETest202519"
# Minimal valid payload matching what we think is correct
$payload = "<axat:FirmMasterList xmlns:axat='http://axatawms'><ENT002><S02SKOD>EF</S02SKOD><S02MUSA>TEST</S02MUSA></ENT002></axat:FirmMasterList>"

# Helper for testing payload variations with "No Wrapper" strategy
function Test-Payload($name, $innerXml) {
    Write-Host "Testing Payload: $name" -ForegroundColor Cyan
    
    $env = @"
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" xmlns:tem="http://tempuri.org/" xmlns:axat="http://axatawms">
   <soapenv:Header/>
   <soapenv:Body>
      <tem:username>$user</tem:username>
      <tem:password>$pass</tem:password>
      $innerXml
   </soapenv:Body>
</soapenv:Envelope>
"@

    try {
        $response = Invoke-WebRequest -Uri $url -Method Post -ContentType "text/xml; charset=utf-8" -Body $env -Headers @{ "SOAPAction" = $action }
        $xml = [xml]$response.Content
        $msg = $xml.Envelope.Body.Body.message
        if (-not $msg) { $msg = $xml.Envelope.Body.InnerXml }
        Write-Host "  Response: $msg" -ForegroundColor Yellow
    } catch {
        Write-Host "  Error: $_" -ForegroundColor Red
        if ($_.Exception.Response) {
             $reader = New-Object System.IO.StreamReader $_.Exception.Response.GetResponseStream()
             Write-Host "  Fault: $($reader.ReadToEnd())"
        }
    }
    Write-Host "--------------------------------"
}

# 1. Base (Already tried): Unqualified ENT002 inside axat:FirmMasterList
Test-Payload "1. Unqualified ENT002" "<axat:FirmMasterList><ENT002><S02SKOD>EF</S02SKOD><S02MUSA>TEST</S02MUSA></ENT002></axat:FirmMasterList>"

# 2. Qualified ENT002 (axat prefix)
Test-Payload "2. Qualified ENT002 (axat)" "<axat:FirmMasterList><axat:ENT002><axat:S02SKOD>EF</axat:S02SKOD><axat:S02MUSA>TEST</axat:S02MUSA></axat:ENT002></axat:FirmMasterList>"

# 3. Qualified ENT002 (axat prefix) but inner fields unqualified (Common)
Test-Payload "3. Qualified ENT002 (axat) + Unqualified Fields" "<axat:FirmMasterList><axat:ENT002><S02SKOD>EF</S02SKOD><S02MUSA>TEST</S02MUSA></axat:ENT002></axat:FirmMasterList>"

# 4. Qualified ENT002 (tem prefix? unlikely)
Test-Payload "4. Qualified ENT002 (tem)" "<axat:FirmMasterList><tem:ENT002><S02SKOD>EF</S02SKOD><S02MUSA>TEST</S02MUSA></tem:ENT002></axat:FirmMasterList>"

# 6. Deep Nesting: FirmMasterList -> FirmMaster -> ENT002
# Namespaces: 
# FirmMasterList -> http://axatawms (q2 in wsdl)
# FirmMaster -> http://schemas.datacontract.org/2004/07/WMSServiceCore.Models
# ENT002 -> http://schemas.datacontract.org/2004/07/WMSServiceCore.Models
$nsModel = "http://schemas.datacontract.org/2004/07/WMSServiceCore.Models"
$deepXml = @"
<axat:FirmMasterList xmlns:axat='http://axatawms' xmlns:mod='$nsModel'>
  <mod:FirmMaster>
     <mod:ENT002>
        <S02SKOD>EF</S02SKOD><S02MUSA>TEST</S02MUSA>
     </mod:ENT002>
  </mod:FirmMaster>
</axat:FirmMasterList>
"@

Test-Payload "6. Deep Nesting (Models NS)" $deepXml

# 7. Deep Nesting (All Axat NS - unlikely but possible if schema import defaults)
$deepXml2 = @"
<axat:FirmMasterList xmlns:axat='http://axatawms'>
  <axat:FirmMaster>
     <axat:ENT002>
        <S02SKOD>EF</S02SKOD><S02MUSA>TEST</S02MUSA>
     </axat:ENT002>
  </axat:FirmMaster>
</axat:FirmMasterList>
"@

Test-Payload "7. Deep Nesting (Axat NS)" $deepXml2


