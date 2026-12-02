[CmdletBinding()]
param(
    [string] $Destination = (Join-Path $env:LOCALAPPDATA 'Sat.Mcp/schemas'),
    [ValidateSet('3.3','4.0')]
    [string[]] $Version = @('3.3','4.0')
)

$ErrorActionPreference = 'Stop'
$schemaRoot = [System.IO.Path]::GetFullPath($Destination).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
$official = 'https://www.sat.gob.mx/sitio_internet/cfd/'
$pending = [System.Collections.Generic.Queue[uri]]::new()
$seen = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)

foreach ($number in $Version) {
    $file = if ($number -eq '4.0') { '4/cfdv40.xsd' } else { '3/cfdv33.xsd' }
    $pending.Enqueue([uri]($official + $file))
}
$pending.Enqueue([uri]($official + 'TimbreFiscalDigital/TimbreFiscalDigitalv11.xsd'))

while ($pending.Count -gt 0) {
    $source = $pending.Dequeue()
    if ($source.Scheme -notin @('http','https') -or $source.Host -ne 'www.sat.gob.mx' -or
        !$source.IsDefaultPort -or $source.UserInfo -or $source.Query -or $source.Fragment -or
        !$source.AbsolutePath.StartsWith('/sitio_internet/cfd/', [StringComparison]::Ordinal) -or
        !$source.AbsolutePath.EndsWith('.xsd', [StringComparison]::OrdinalIgnoreCase)) {
        throw 'El esquema señaló una dependencia fuera del repositorio oficial de XSD del SAT.'
    }

    $uri = [uri]('https://www.sat.gob.mx' + $source.AbsolutePath)
    if (!$seen.Add($uri.AbsoluteUri)) { continue }

    $relative = [uri]::UnescapeDataString($uri.AbsolutePath.Substring(1))
    $path = [IO.Path]::GetFullPath((Join-Path $schemaRoot $relative))
    if (!$path.StartsWith($schemaRoot, [StringComparison]::OrdinalIgnoreCase)) {
        throw 'La dependencia no tiene una ruta local válida.'
    }

    $response = Invoke-WebRequest -Uri $uri -MaximumRedirection 0 -TimeoutSec 30
    $settings = [System.Xml.XmlReaderSettings]::new()
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.MaxCharactersInDocument = 32MB
    $bytes = $response.RawContentStream.ToArray()
    $content = [IO.MemoryStream]::new($bytes, $false)
    $reader = [System.Xml.XmlReader]::Create($content, $settings)
    try {
        $document = [System.Xml.XmlDocument]::new()
        $document.XmlResolver = $null
        $document.Load($reader)
        if ($document.DocumentElement.NamespaceURI -ne 'http://www.w3.org/2001/XMLSchema' -or
            $document.DocumentElement.LocalName -ne 'schema') {
            throw 'El servidor no devolvió un esquema XSD.'
        }

        $names = [Xml.XmlNamespaceManager]::new($document.NameTable)
        $names.AddNamespace('xsd', 'http://www.w3.org/2001/XMLSchema')
        foreach ($dependency in $document.SelectNodes('/*/*[(self::xsd:include or self::xsd:import or self::xsd:redefine) and @schemaLocation]', $names)) {
            $pending.Enqueue([uri]::new($uri, $dependency.GetAttribute('schemaLocation')))
        }
    }
    finally {
        $reader.Dispose()
        $content.Dispose()
    }

    New-Item -ItemType Directory -Force -Path ([IO.Path]::GetDirectoryName($path)) | Out-Null
    $tmp = $path + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
    try {
        [IO.File]::WriteAllBytes($tmp, $bytes)
        [IO.File]::Move($tmp, $path, $true)
    }
    finally {
        [IO.File]::Delete($tmp)
    }
}

Write-Output ("Esquemas oficiales instalados: " + $seen.Count)
