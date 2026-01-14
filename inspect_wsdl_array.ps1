$content = Get-Content 'wsdl.xml' -Raw
$idx = $content.IndexOf('complexType name="ArrayOfInboundOrderV1"')
if ($idx -ge 0) {
    $start = [math]::Max(0, $idx - 100)
    $len = [math]::Min($content.Length - $start, 1000)
    Write-Output $content.Substring($start, $len)
}
else {
    Write-Output "Not found"
}
