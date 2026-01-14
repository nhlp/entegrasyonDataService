
# Credentials
$username = "Europeantest"
$password = "ETest202519"
$url = "http://195.142.120.171:8080/AxataServicePool.svc?singleWsdl"

$userXml = '<?xml version="1.0" encoding="utf-8"?><ArrayOfSKUMaster xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema"><SKUMaster><ENT004><S04SKOD>EF</S04SKOD><S04MKOD>11016001M10/W12</S04MKOD><S04KTAN>Crocband</S04KTAN><S04UTAN>Crocband</S04UTAN><S04SNFK /><S04MGRP /><S04MKBR>AD</S04MKBR><S04MBBR>AD</S04MBBR><S04BKOR>1</S04BKOR><S04PSTAN xsi:nil="true" /><S04AGRL xsi:nil="true" /><S04NETA xsi:nil="true" /><S04EN xsi:nil="true" /><S04BOY xsi:nil="true" /><S04YUK xsi:nil="true" /><S04PUAN xsi:nil="true" /><S04HTIP>CROCS</S04HTIP><S04HNUM xsi:nil="true" /><S04ROMUR xsi:nil="true" /><S04SKTAR xsi:nil="true" /><S04RAFUY xsi:nil="true" /><S04RAFUY2 xsi:nil="true" /><S04LOT2 xsi:nil="true" /><S04LOT3 xsi:nil="true" /><S04PALTIP>10</S04PALTIP><S04KULBRM>0</S04KULBRM><S04GTKON xsi:nil="true" /><S04SERI xsi:nil="true" /><S04DSIM>0</S04DSIM><S04FIFO xsi:nil="true" /><S04FOFF xsi:nil="true" /><S04FOFFE xsi:nil="true" /><S04DBSUR xsi:nil="true" /><S04KARAN xsi:nil="true" /><S04IKOD xsi:nil="true" /><S04SERITIP xsi:nil="true" /><S04OND xsi:nil="true" /><S04ISIK xsi:nil="true" /><S04ISIE xsi:nil="true" /><S04ISIA xsi:nil="true" /><S04FGYUZ xsi:nil="true" /><S04SKTGUN xsi:nil="true" /><S04AGR_ALT_LIMIT xsi:nil="true" /><S04AGR_UST_LIMIT xsi:nil="true" /><S04ENT1>11016</S04ENT1><S04ENT2>001</S04ENT2><S04ENT3>M10/W12</S04ENT3><S04KKNT xsi:nil="true" /><S04KYER xsi:nil="true" /><S04SRHVZ xsi:nil="true" /><S04ITAR>20260105</S04ITAR><S04IZMN>151243</S04IZMN><S04CATI xsi:nil="true" /><ERP_ID xsi:nil="true" /><S04WMSSTAT xsi:nil="true" /><S04SERIURET xsi:nil="true" /><S04FLOORCAP xsi:nil="true" /><S04SERI2 xsi:nil="true" /><S04SERI2UN xsi:nil="true" /><S04SERI3 xsi:nil="true" /><S04SERI3UN xsi:nil="true" /><S04SYMYILTUKETIM xsi:nil="true" /><S04SYMMALIYET xsi:nil="true" /><S04PRICE xsi:nil="true" /><S041B1SCAN xsi:nil="true" /><S04C1B1SCAN xsi:nil="true" /><S04CUBISCAN xsi:nil="true" /><S04OVERSIZE xsi:nil="true" /><S04SIOC xsi:nil="true" /><S04HISEC xsi:nil="true" /><S04HAZMAT xsi:nil="true" /><S04FRAGILE xsi:nil="true" /><S042DBARUSE xsi:nil="true" /><S04IZLN xsi:nil="true" /></ENT004></SKUMaster></ArrayOfSKUMaster>'

# Extract inner content
$xmlInner = $userXml -replace '<\?xml.*?\?>', ''
if ($xmlInner -match '<ArrayOfSKUMaster[^>]*>(.*)</ArrayOfSKUMaster>') {
    $xmlInner = $matches[1]
}

# Apply Namespace Prefixes
# 1. ENT004 Fields (S04..., ERP_ID) => NO PREFIX (Unqualified)
# The user XML is already unqualified. So we just leave them alone.

# 2. ENT004 => sku:ENT004
$xmlModified = $xmlInner -replace '<ENT004>', '<sku:ENT004>' -replace '</ENT004>', '</sku:ENT004>'

# 3. SKUMaster => sku:SKUMaster
$xmlModified = $xmlModified -replace '<SKUMaster>', '<sku:SKUMaster>' -replace '</SKUMaster>', '</sku:SKUMaster>'

# --- Case 8: SKUMaster in SKU NS, Fields in Empty NS ---
$envelope8 = @"
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" xmlns:tem="http://tempuri.org/" xmlns:axat="http://axatawms" xmlns:sku="http://schemas.datacontract.org/2004/07/WMSServiceCore.Models.SKUMaster" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
   <soapenv:Header/>
   <soapenv:Body>
      <tem:username>$username</tem:username>
      <tem:password>$password</tem:password>
      <axat:SKUMasterList>
         $xmlModified
      </axat:SKUMasterList>
   </soapenv:Body>
</soapenv:Envelope>
"@

function Send-Soap {
    param($env, $name)
    Write-Host "--- Sending $name ---"
    try {
        $response = Invoke-WebRequest -Uri $url -Method Post -Body $env -ContentType "text/xml; charset=utf-8" -Headers @{ "SOAPAction" = "http://tempuri.org/IAxataServicePool/addSKUMaster" }
        Write-Host "Status: $($response.StatusCode)"
        Write-Host "Content: $($response.Content)"
    }
    catch {
        Write-Host "Error: $_"
        if ($_.Exception.Response) {
            $reader = New-Object System.IO.StreamReader $_.Exception.Response.GetResponseStream()
            Write-Host "Response Body: $($reader.ReadToEnd())"
        }
    }
}

Send-Soap $envelope8 "Case 8: SKU NS Container, Empty NS Fields"
