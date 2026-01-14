$content = Get-Content 'wsdl.xml' -Raw
$idx = $content.IndexOf('element name="InboundOrderList"')
if ($idx -eq -1) {
    $idx = $content.IndexOf('InboundOrderList')
}

if ($idx -ge 0) {
    $start = [math]::Max(0, $idx - 200)
    $len = [math]::Min($content.Length - $start, 1000)
    Write-Output $content.Substring($start, $len)
}
else {
    Write-Output "Not found"
}
