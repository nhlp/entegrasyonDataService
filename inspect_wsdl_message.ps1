$content = Get-Content wsdl.xml -Raw
# Find "message name=""addSKUBarcode_Req"""
$index = $content.IndexOf("message name=""addSKUBarcode_Req""")
if ($index -ge 0) {
    Write-Host "Found at index $index"
    $snippet = $content.Substring($index, 400) # Read 400 chars around it
    Write-Host $snippet
}
else {
    Write-Host "Not found"
}
