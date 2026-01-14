$content = Get-Content 'wsdl.xml' -Raw
$idx = $content.IndexOf('targetNamespace="http://schemas.datacontract.org/2004/07/WMSServiceCore.Models"')
if ($idx -ge 0) {
    # Check 100 chars before
    $start = [math]::Max(0, $idx - 100)
    $len = [math]::Min($content.Length - $start, 300)
    Write-Output $content.Substring($start, $len)
}
else {
    Write-Output "Not found"
}
