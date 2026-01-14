$content = Get-Content -Path "wsdl.xml" -Raw
$index = $content.IndexOf('name="addFirmMaster"')
if ($index -ge 0) {
    $start = $index - 50
    $length = 500
    if ($start -lt 0) { $start = 0 }
    if ($start + $length -gt $content.Length) { $length = $content.Length - $start }
    Write-Host "Context found:"
    Write-Host $content.Substring($start, $length)
} else {
    Write-Host "Not found"
}
