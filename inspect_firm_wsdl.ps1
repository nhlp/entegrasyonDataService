
$content = Get-Content 'wsdl.xml' -Raw
$idx = $content.IndexOf('element name="addFirmMaster"')
if ($idx -eq -1) {
    # Try finding the message part
    $idx = $content.IndexOf('operation name="addFirmMaster"')
}

if ($idx -ge 0) {
    $start = [math]::Max(0, $idx - 1000)
    $len = [math]::Min($content.Length - $start, 3000)
    Write-Output $content.Substring($start, $len)
}
else {
    Write-Output "Not found"
}
