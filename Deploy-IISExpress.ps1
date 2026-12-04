# Publishes the app and hosts it on IIS Express at http://localhost:8085. Press Q in the window to stop.
param([int]$Port = 8085)

$ErrorActionPreference = 'Stop'
$publish = Join-Path $PSScriptRoot 'publish'
$config = Join-Path $PSScriptRoot 'publish-applicationhost.config'
$iis = "$env:ProgramFiles\IIS Express"

dotnet publish (Join-Path $PSScriptRoot 'CourseApp.Api') -c Release -o $publish
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }

# Start from the standard IIS Express configuration and add one site.
[xml]$xml = Get-Content "$iis\config\templates\PersonalWebServer\applicationhost.config"
$sites = $xml.configuration.'system.applicationHost'.sites
@($sites.site) | Where-Object { $_ } | ForEach-Object { [void]$sites.RemoveChild($_) }

$site = $xml.CreateElement('site')
$site.SetAttribute('name', 'CourseApp'); $site.SetAttribute('id', '1')
$app = $xml.CreateElement('application')
$app.SetAttribute('path', '/'); $app.SetAttribute('applicationPool', 'Clr4IntegratedAppPool')
$dir = $xml.CreateElement('virtualDirectory')
$dir.SetAttribute('path', '/'); $dir.SetAttribute('physicalPath', $publish)
$bindings = $xml.CreateElement('bindings')
$binding = $xml.CreateElement('binding')
$binding.SetAttribute('protocol', 'http'); $binding.SetAttribute('bindingInformation', "*:${Port}:localhost")
[void]$app.AppendChild($dir); [void]$bindings.AppendChild($binding)
[void]$site.AppendChild($app); [void]$site.AppendChild($bindings)
[void]$sites.PrependChild($site)
$xml.Save($config)

# Development makes the app read the local JWT key from appsettings.Development.json.
$env:ASPNETCORE_ENVIRONMENT = 'Development'
Write-Host "Open http://localhost:$Port"
& "$iis\iisexpress.exe" "/config:$config" /site:CourseApp
