$src = "D:\Unit\gameNTO\docs\night\deck.pptx"
$out = "D:\Unit\gameNTO\docs\night\deck.pdf"
$app = New-Object -ComObject PowerPoint.Application
$pres = $app.Presentations.Open($src, $true, $false, $false)
$pres.SaveAs($out, 32)
$pres.Close()
$app.Quit()
Write-Output "ok"
