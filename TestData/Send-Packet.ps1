# Sends one packet (-Packet) or each line of a file (-File) to the FDMS Ground Terminal, one per second.
param([string]$Server = "127.0.0.1", [int]$Port = 5000, [string]$Packet, [string]$File)
$client = [System.Net.Sockets.TcpClient]::new($Server, $Port)
$writer = [System.IO.StreamWriter]::new($client.GetStream())
$writer.AutoFlush = $true
$lines = if ($File) { Get-Content $File } else { @($Packet) }
foreach ($line in $lines) { $writer.Write($line + "`n"); Start-Sleep -Seconds 1 }
$writer.Dispose(); $client.Dispose()
