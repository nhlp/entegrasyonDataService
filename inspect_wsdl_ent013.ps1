$content = Get-Content 'wsdl.xml' -Raw
$idx = $content.IndexOf('complexType name="ENT013_MST"')
if ($idx -ge 0) {
    $start = [math]::Max(0, $idx - 100)
    $len = [math]::Min($content.Length - $start, 2000)
    Write-Output $content.Substring($start, $len)
}
else {
    Write-Output "Not found"
}
