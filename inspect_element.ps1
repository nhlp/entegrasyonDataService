$content = Get-Content -Path "wsdl.xml" -Raw
# Find the element definition for addFirmMaster
# It should look like <xs:element name="addFirmMaster"> ... </xs:element>
# Since it's one line, we use regex to grab the chunk.
$regex = '<xs:element name="addFirmMaster">.*?</xs:element>'
$match = [regex]::Match($content, $regex)
if ($match.Success) {
    Write-Host "Found Element Definition:"
    Write-Host $match.Value
} else {
    # It might be a complex type with name "addFirmMaster" or anonymous type inside element.
    # Let's verify if we can find the complexType inside the element.
    # The file is minified, so let's just find the immediate context.
    $regex2 = '<xs:element name="addFirmMaster"(.*?)>'
    $match2 = [regex]::Match($content, $regex2)
    if($match2.Success) {
         Write-Host "Found Element Start: " $match2.Value
         # Try to grab a bit more context
         $start = $match2.Index
         $length = 1000 # Grab 1000 chars
         if($start + $length -gt $content.Length) { $length = $content.Length - $start }
         Write-Host "Context:"
         Write-Host $content.Substring($start, $length)
    }
}
