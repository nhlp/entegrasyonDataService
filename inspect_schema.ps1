$content = Get-Content -Path "wsdl.xml" -Raw

# Search for ENT003_List definition
$pattern = 'name="ENT003_List"'
$index = $content.IndexOf($pattern)
if ($index -ge 0) {
    $start = $index - 200
    if ($start -lt 0) { $start = 0 }
    $len = 1000
    if ($start + $len -gt $content.Length) { $len = $content.Length - $start }
    Write-Host "--- Context around name='ENT003_List' ---"
    Write-Host $content.Substring($start, $len)
}

# Search for ArrayOfENT003 (likely type)
$pattern2 = 'name="ArrayOfENT003"'
$index2 = $content.IndexOf($pattern2)
if ($index2 -ge 0) {
    $start2 = $index2 - 200
    if ($start2 -lt 0) { $start2 = 0 }
    $len2 = 1000
    if ($start2 + $len2 -gt $content.Length) { $len2 = $content.Length - $start2 }
    Write-Host "--- Context around name='ArrayOfENT003' ---"
    Write-Host $content.Substring($start2, $len2)
}


