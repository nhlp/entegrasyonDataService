
$xmlContent = @"
<ArrayOfFirmMaster xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema"><FirmMaster><ENT002><S02SKOD>EF</S02SKOD><S02BAYK>120.01.01.0009</S02BAYK><S02BAYT>2</S02BAYT><S02MGRP>3</S02MGRP><S02MUSK>EURO SHOES - MUSTAFA BENZER</S02MUSK><S02MUSA>EURO SHOES - MUSTAFA BENZER</S02MUSA><S02ADR1>CEMAL PAŞA MAH. 5. SOK. NO:31/A</S02ADR1><S02ADR2 /><S02ADR3 /><S02PKOD>01120</S02PKOD><S02UKOD>TR</S02UKOD><S02IKOD>01</S02IKOD><S02TEL1 /><S02TEL2 /><S02VERD>ZİYAPAŞA</S02VERD><S02VERN>21883063180</S02VERN><S02IPTK>0</S02IPTK><S02EIEN>0</S02EIEN><S02EMAIL /><S02HNUM xsi:nil="true" /><S02ITAR>20251230</S02ITAR><S02IZMN>193832</S02IZMN><S02ILCK>00116</S02ILCK><S02ENT1>Adana</S02ENT1><S02ENT2>SEYHAN</S02ENT2><S02MFIFO xsi:nil="true" /><S02ISMM xsi:nil="true" /><S02ELFAT xsi:nil="true" /><S02CDAT xsi:nil="true" /><ERP_ID xsi:nil="true" /><S02WMSSTAT xsi:nil="true" /><S02SRENGEL xsi:nil="true" /><S02YTENGEL xsi:nil="true" /></ENT002></FirmMaster><FirmMaster><ENT002><S02SKOD>EF</S02SKOD><S02BAYK>120.01.01.0009-2</S02BAYK><S02BAYT>2</S02BAYT><S02MGRP>3</S02MGRP><S02MUSK>YENİ SEVK ADRES</S02MUSK><S02MUSA>EURO SHOES - MUSTAFA BENZERYENİ SEVK ADRES</S02MUSA><S02ADR1>KURTULUŞ MAH. ATATÜRK CAD.NO.88A</S02ADR1><S02ADR2 /><S02ADR3 /><S02PKOD>34000</S02PKOD><S02UKOD>TR</S02UKOD><S02IKOD>01</S02IKOD><S02TEL1 /><S02TEL2 /><S02VERD>ZİYAPAŞA</S02VERD><S02VERN>21883063180</S02VERN><S02IPTK>0</S02IPTK><S02EIEN>0</S02EIEN><S02EMAIL /><S02HNUM xsi:nil="true" /><S02ITAR>20251230</S02ITAR><S02IZMN>193832</S02IZMN><S02ILCK>00116</S02ILCK><S02ENT1>Adana</S02ENT1><S02ENT2>SEYHAN</S02ENT2><S02MFIFO xsi:nil="true" /><S02ISMM xsi:nil="true" /><S02ELFAT xsi:nil="true" /><S02CDAT xsi:nil="true" /><ERP_ID xsi:nil="true" /><S02WMSSTAT xsi:nil="true" /><S02SRENGEL xsi:nil="true" /><S02YTENGEL xsi:nil="true" /></ENT002></FirmMaster><FirmMaster><ENT002><S02SKOD>EF</S02SKOD><S02BAYK>120.01.01.0009-1</S02BAYK><S02BAYT>2</S02BAYT><S02MGRP>3</S02MGRP><S02MUSK>CEMAL PAŞA MAH. 5. SOK. NO:31/A</S02MUSK><S02MUSA>EURO SHOES - MUSTAFA BENZERCEMAL PAŞA MAH. 5. SOK. NO:31/A</S02MUSA><S02ADR1>CEMAL PAŞA MAH. 5. SOK. NO:31/A</S02ADR1><S02ADR2 /><S02ADR3 /><S02PKOD>34000</S02PKOD><S02UKOD>TR</S02UKOD><S02IKOD>01</S02IKOD><S02TEL1 /><S02TEL2 /><S02VERD>ZİYAPAŞA</S02VERD><S02VERN>21883063180</S02VERN><S02IPTK>0</S02IPTK><S02EIEN>0</S02EIEN><S02EMAIL /><S02HNUM xsi:nil="true" /><S02ITAR>20251230</S02ITAR><S02IZMN>193832</S02IZMN><S02ILCK>00116</S02ILCK><S02ENT1>Adana</S02ENT1><S02ENT2>SEYHAN</S02ENT2><S02MFIFO xsi:nil="true" /><S02ISMM xsi:nil="true" /><S02ELFAT xsi:nil="true" /><S02CDAT xsi:nil="true" /><ERP_ID xsi:nil="true" /><S02WMSSTAT xsi:nil="true" /><S02SRENGEL xsi:nil="true" /><S02YTENGEL xsi:nil="true" /></ENT002></FirmMaster></ArrayOfFirmMaster>
"@

$url = "http://195.142.120.171:8080/AxataServicePool.svc?singleWsdl"
$action = "http://tempuri.org/IAxataServicePool/addFirmMaster"
$username = "Europeantest"
$password = "ETest202519"

# Construct Envelope
# We place the User's XML inside the addFirmMaster tag, alongside username/password.
# We strip the <?xml header from the user content if present (though I didn't include it in snippet above)
$soapEnv = @"
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" xmlns:tem="http://tempuri.org/" xmlns:axat="http://axatawms">
   <soapenv:Header/>
   <soapenv:Body>
      <axat:addFirmMaster>
         <tem:username>$username</tem:username>
         <tem:password>$password</tem:password>
         $xmlContent
      </axat:addFirmMaster>
   </soapenv:Body>
</soapenv:Envelope>
"@

$outputFile = "c:\Users\nebimadmin\Desktop\ulutransIntegrationWin\test_firm_output.txt"

Write-Host "Sending SOAP Request..."
Write-Host "--------------------"
# Write-Host $soapEnv
Write-Host "--------------------"

try {
    $response = Invoke-WebRequest -Uri $url -Method Post -ContentType "text/xml; charset=utf-8" -Body $soapEnv -Headers @{ "SOAPAction" = $action }
    $msg = "SUCCESS: " + $response.StatusCode + "`n" + $response.Content
    Write-Host $msg -ForegroundColor Green
    $msg | Out-File $outputFile
}
catch {
    $msg = "FAILED: " + $_.Exception.Message
    if ($_.Exception.Response) {
        $reader = New-Object System.IO.StreamReader $_.Exception.Response.GetResponseStream()
        $body = $reader.ReadToEnd()
        $msg += "`nRESPONSE BODY: " + $body
    }
    Write-Host $msg -ForegroundColor Red
    $msg | Out-File $outputFile
}
