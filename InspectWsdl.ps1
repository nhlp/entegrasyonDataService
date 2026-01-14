[xml]$wsdl = Get-Content wsdl.xml

Write-Host "Searching for InboundDeliveryQuery element definition..."

$nsm = New-Object System.Xml.XmlNamespaceManager($wsdl.NameTable)
$nsm.AddNamespace("xs", "http://www.w3.org/2001/XMLSchema")
$nsm.AddNamespace("wsdl", "http://schemas.xmlsoap.org/wsdl/")

$nodes = $wsdl.SelectNodes("//xs:element[@name='InboundDeliveryQuery']", $nsm)
foreach ($node in $nodes) {
    Write-Host "XPath Found: $($node.name)"
    $parentSchema = $node.ParentNode
    if ($parentSchema.LocalName -eq "schema") {
        Write-Host "Parent Schema NS: $($parentSchema.targetNamespace)"
        Write-Host "Nillable: $($node.nillable)"
        Write-Host "Type: $($node.type)"
    }
}
