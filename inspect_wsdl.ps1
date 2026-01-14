$content = Get-Content 'wsdl.xml' -Raw
$idx = $content.IndexOf('element name="addInboundOrder"')
if ($idx -eq -1) {
    $idx = $content.IndexOf('addInboundOrder')
}

if ($idx -ge 0) {
    $start = [math]::Max(0, $idx - 500)
    $len = [math]::Min($content.Length - $start, 3000)
    Write-Output $content.Substring($start, $len)
}
else {
    Write-Output "Not found"
}
