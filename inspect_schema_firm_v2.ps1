
$content = Get-Content 'wsdl.xml' -Raw
$idx = $content.IndexOf('complexType name="ArrayOfFirmMaster"')
if ($idx -ge 0) {
    $start = [math]::Max(0, $idx)
    $len = [math]::Min($content.Length - $start, 1000)
    Write-Output "ArrayOfFirmMaster Def: "
    Write-Output $content.Substring($start, $len)
}

$idx2 = $content.IndexOf('complexType name="FirmMaster"')
if ($idx2 -ge 0) {
    $start = [math]::Max(0, $idx2)
    $len = [math]::Min($content.Length - $start, 1000)
    Write-Output "`nFirmMaster Def: "
    Write-Output $content.Substring($start, $len)
}
