$content = Get-Content -Path "wsdl.xml" -Raw
$methods = @("addFirmMaster", "addFirmAddress", "addSKUMaster", "addSKUBarcode", "addSKUProp", "addInboundOrder", "addOutboundOrder")

foreach ($m in $methods) {
    # Pattern: <wsdl:part name="FirmMasterList" element="q2:FirmMasterList"
    # We look for the message definition associated with the method input.
    # Usually method_Req.
    $msgName = "${m}_Req"
    $regex = '<wsdl:message name="' + $msgName + '">.*?</wsdl:message>'
    $match = [regex]::Match($content, $regex)
    if ($match.Success) {
        # Extract parts
        # We know username/password are there. We want the 3rd part.
        Write-Host "Method: $m"
        $parts = [regex]::Matches($match.Value, '<wsdl:part name="(.*?)" element="(.*?)"')
        foreach($minfo in $parts) {
            $pName = $minfo.Groups[1].Value
            $pElem = $minfo.Groups[2].Value
            if ($pName -ne "username" -and $pName -ne "password") {
                Write-Host "  Payload Part: Name='$pName' Element='$pElem'"
            }
        }
    } else {
        Write-Host "Method: $m (Message not found)"
    }
}
