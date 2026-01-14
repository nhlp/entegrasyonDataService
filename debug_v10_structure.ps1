
$xmlContent = @"
<InboundOrderV1 xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">
<ENT013_MST><S13SKOD>EF</S13SKOD></ENT013_MST>
</InboundOrderV1>
"@

$nsInbounds = "http://schemas.datacontract.org/2004/07/WMSServiceCore.Models.Inbounds"
$nsModels = "http://schemas.datacontract.org/2004/07/WMSServiceCore.Models"

$xml = New-Object System.Xml.XmlDocument
$xml.LoadXml($xmlContent)

function Set-Namespace($node, $ns) {
    if ($node.NodeType -eq "Element") {
        $newNode = $node.OwnerDocument.CreateElement("", $node.LocalName, $ns)
        foreach ($attr in $node.Attributes) {
            $newAttr = $node.OwnerDocument.CreateAttribute($attr.Name)
            $newAttr.Value = $attr.Value
            $newNode.Attributes.Append($newAttr) | Out-Null
        }
        foreach ($child in $node.ChildNodes) {
            $childNs = $ns
            if ($node.LocalName -eq "ENT013_MST" -or $node.LocalName -eq "ENT013_List" -or $node.LocalName -eq "ENT013") {
                $childNs = $nsModels
            }
            # Also handle ENT013 inside list handled by parent logic? 
            # Logic in V10 was:
            # if ($node.LocalName -eq "ENT013_List" -and $child.LocalName -eq "ENT013") { $childNs = $nsModels }

            # Checking exact V10 logic replication:
            if ($node.LocalName -eq "ENT013_List" -and $child.LocalName -eq "ENT013") {
                $childNs = $nsModels
            }
            if ($node.LocalName -eq "ENT013_MST") {
                $childNs = $nsModels
            }
            if ($node.LocalName -eq "ENT013") {
                $childNs = $nsModels
            }

            if ($child.NodeType -eq "Element") {
                $newChild = Set-Namespace $child $childNs
                $newNode.AppendChild($newChild) | Out-Null
            }
            elseif ($child.NodeType -eq "Text") {
                $newNode.AppendChild($node.OwnerDocument.CreateTextNode($child.Value)) | Out-Null
            }
        }
        return $newNode
    }
    return $node
}

$root = $xml.DocumentElement
$newRoot = Set-Namespace $root $nsInbounds

$sw = New-Object System.IO.StringWriter
$xw = New-Object System.Xml.XmlTextWriter($sw)
$newRoot.WriteTo($xw)
Write-Host $sw.ToString()
