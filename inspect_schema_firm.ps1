
$content = Get-Content 'wsdl.xml' -Raw
# Find element name="FirmMasterList" to see its type
$idx = $content.IndexOf('element name="FirmMasterList"')
if ($idx -ge 0) {
    $start = [math]::Max(0, $idx)
    $len = [math]::Min($content.Length - $start, 500)
    Write-Output "Element Def: "
    Write-Output $content.Substring($start, $len)
}

# It probably says type="tns:..." or similar. Search for the type def.
# Let's search for "FirmMasterList" generally to find the complexType.
$idx2 = $content.IndexOf('complexType name="FirmMasterList"')
if ($idx2 -ge 0) {
    $start = [math]::Max(0, $idx2)
    $len = [math]::Min($content.Length - $start, 2000)
    Write-Output "`nComplexType Def: "
    Write-Output $content.Substring($start, $len)
}
