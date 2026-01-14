$content = Get-Content -Path "wsdl.xml" -Raw

# 1. Find message addFirmMaster_Req
Write-Host "--- Message Parts for addFirmMaster_Req ---"
$matches = [regex]::Matches($content, '<wsdl:message name="addFirmMaster_Req">(.*?)</wsdl:message>')
foreach($m in $matches) {
    Write-Host $m.Value
}

# 2. Find bindings to see if headers are defined
Write-Host "`n--- Bindings for addFirmMaster ---"
# Binding usually has <wsdl:operation name="addFirmMaster"> ... <soap:body ...> ... <soap:header ...>
# Since it's one line, we look for the operation inside binding
$bindingSection = [regex]::Match($content, '<wsdl:binding name=".*?" type=".*?">.*?</wsdl:binding>')
if ($bindingSection.Success) {
    $ops = [regex]::Matches($bindingSection.Value, '<wsdl:operation name="addFirmMaster">.*?</wsdl:operation>')
    foreach($op in $ops) {
        Write-Host $op.Value
    }
}

# 3. Check element definition again
Write-Host "`n--- Element addFirmMaster definition ---"
$elem = [regex]::Match($content, '<xs:element name="addFirmMaster">.*?</xs:element>')
if ($elem.Success) {
    Write-Host $elem.Value
}
