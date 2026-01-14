
$content = Get-Content 'wsdl.xml' -Raw
$idx = $content.IndexOf('message name="addFirmMaster_Req"')

if ($idx -ge 0) {
    $start = [math]::Max(0, $idx)
    $len = [math]::Min($content.Length - $start, 1000)
    Write-Output $content.Substring($start, $len)
}
else {
    Write-Output "Not found"
}
