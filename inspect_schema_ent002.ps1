
$content = Get-Content 'wsdl.xml' -Raw
$idx = $content.IndexOf('complexType name="ENT002"')
if ($idx -ge 0) {
    $start = [math]::Max(0, $idx)
    $len = [math]::Min($content.Length - $start, 2000)
    Write-Output "ENT002 Def: "
    Write-Output $content.Substring($start, $len)
}
