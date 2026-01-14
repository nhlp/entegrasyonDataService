$url = "http://195.142.120.171:8080/AxataServicePool.svc?singleWsdl"
$username = "Europeantest"
$password = "ETest202519"

# User provided XML (stripped of header)
$payload = @"
<OutboundOrderV1 xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema"><ENT000><S00SKOD>EF</S00SKOD><S00TESN>1-S-4-2</S00TESN><S00DKAN>01</S00DKAN><S00SMUS>12</S00SMUS><S00TMUS>12</S00TMUS><S00FDRM /><S00SNOT /><S00ACIN>FLO</S00ACIN><S00ITAR>20260106</S00ITAR><S00IZMN>142755</S00IZMN><S00IDOC /><S00YUKN xsi:nil="true" /><S00HTP1 /><S00HTP2>C87</S00HTP2><S00CDAT xsi:nil="true" /><S00STAT xsi:nil="true" /><S00UDAT xsi:nil="true" /><S00PRIO xsi:nil="true" /><ERP_ID xsi:nil="true" /><S00CARGO>FLO</S00CARGO><S00ISECOMM xsi:nil="true" /><S00EC_ISKAPODEME xsi:nil="true" /><S00EC_TUTAR xsi:nil="true" /><S00EC_KARGOTESZMN xsi:nil="true" /></ENT000><ENT001_List><ENT001><S01SKOD>EF</S01SKOD><S01TESL>1-S-4-2</S01TESL><S01KALN>1</S01KALN><S01SKU>100010HZM8/W10</S01SKU><S01LOTN /><S01MIKT>1</S01MIKT><S01SIM xsi:nil="true" /><S01TMIK>64</S01TMIK><S01MSTR xsi:nil="true" /><S01ITAR>20260106</S01ITAR><S01IZMN>142755</S01IZMN><S01IDOC /><S01PRICE xsi:nil="true" /><S01CDAT xsi:nil="true" /><S01STAT xsi:nil="true" /><S01UDAT xsi:nil="true" /><ERP_ID xsi:nil="true" /><S01OSMIK xsi:nil="true" /><S01MYTR xsi:nil="true" /><S01PICKSIM xsi:nil="true" /></ENT001></ENT001_List></OutboundOrderV1>
"@

# Construct Envelope
# Trying BARE style first (like addInboundOrder presumed success)
# NOTE: We need to ensure namespaces are correct. User XML has default namespace issues if we put it in axat context?
# User XML has no prefix for OutboundOrderV1.
# We will try to put it under axat namespace or just bare.

# Strategy: Place credentials and the raw payload in Body.
# AND IMPORTANTLY prefix the payload root with axat if needed, or assume xmlns implied.
# But the user XML doesn't use axat prefix. 

$soap = @"
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" xmlns:tem="http://tempuri.org/" xmlns:axat="http://axatawms" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">
   <soapenv:Header/>
   <soapenv:Body>
      <tem:username>$username</tem:username>
      <tem:password>$password</tem:password>
      <axat:OutboundOrderList>
        $payload
      </axat:OutboundOrderList>
   </soapenv:Body>
</soapenv:Envelope>
"@

Write-Host "Sending Request..."
$soap | Out-File -FilePath "debug_payload.xml" -Encoding UTF8

try {
    $response = Invoke-WebRequest -Uri $url -Method Post -Body $soap -ContentType "text/xml; charset=utf-8" -Headers @{ "SOAPAction" = "http://tempuri.org/IAxataServicePool/addOutboundOrder" }
    Write-Host "Success!"
    Write-Host $response.Content
}
catch {
    Write-Host "Error: $_"
    if ($_.Exception.Response) {
        $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
        Write-Host "Response Body: " $reader.ReadToEnd()
    }
}
