$url = "http://195.142.120.171:8080/AxataServicePool.svc?singleWsdl"
$action = "http://tempuri.org/IAxataServicePool/addFirmMaster"
$user = "Europeantest"
$pass = "ETest202519"

# Mimic the C# Logic EXACTLY
$nsAxata = "http://axatawms"
$nsModels = "http://schemas.datacontract.org/2004/07/WMSServiceCore.Models"

# 1. Inner Content (Data)
$inner = "<S02SKOD>EF</S02SKOD><S02BAYK>120.01.34.2469</S02BAYK><S02MUSA>TEST FIRM</S02MUSA>"

# 2. Inner Prop Wrapper (ENT002) - with namespace declaration
$prop = "<mod:ENT002 xmlns:mod='$nsModels'>$inner</mod:ENT002>"

# 3. Item Wrapper (FirmMaster) - with namespace declaration REPEATED
$item = "<mod:FirmMaster xmlns:mod='$nsModels'>$prop</mod:FirmMaster>"

# 4. List Wrapper (FirmMasterList)
$list = "<axat:FirmMasterList xmlns:axat='$nsAxata'>$item</axat:FirmMasterList>"


# 5. Envelope (No Method Wrapper)
$env = @"
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" xmlns:tem="http://tempuri.org/" xmlns:axat="http://axatawms">
   <soapenv:Header/>
   <soapenv:Body>
      <tem:username>$user</tem:username>
      <tem:password>$pass</tem:password>
      $list
   </soapenv:Body>
</soapenv:Envelope>
"@

Write-Host "--- Generated Envelope ---"
Write-Host $env
Write-Host "--------------------------"

try {
    $response = Invoke-WebRequest -Uri $url -Method Post -ContentType "text/xml; charset=utf-8" -Body $env -Headers @{ "SOAPAction" = $action }
    Write-Host "Status: $($response.StatusCode)" -ForegroundColor Green
    Write-Host "Response: $($response.Content)" -ForegroundColor Green
} catch {
    Write-Host "Status: $($_.Exception.Response.StatusCode)" -ForegroundColor Red
    if ($_.Exception.Response) {
         $reader = New-Object System.IO.StreamReader $_.Exception.Response.GetResponseStream()
         Write-Host "Fault: $($reader.ReadToEnd())" -ForegroundColor Red
    }
}
