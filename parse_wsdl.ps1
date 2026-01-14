$content = Get-Content -Path "wsdl.xml" -Raw
$matches = [regex]::Matches($content, 'soapAction="([^"]+)"')
foreach($match in $matches) {
    if($match.Groups[1].Value -like "*addFirmMaster*") {
        Write-Host $match.Groups[1].Value
    }
}
