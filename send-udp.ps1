param([string]$Message = "START", [int]$Port = 5005)

$client = New-Object System.Net.Sockets.UdpClient
$bytes = [System.Text.Encoding]::UTF8.GetBytes($Message)
[void]$client.Send($bytes, $bytes.Length, "127.0.0.1", $Port)
$client.Close()