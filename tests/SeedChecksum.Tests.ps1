param([Parameter(Mandatory=$true)][string]$AssemblyPath,[string]$ArtifactDirectory)
$ErrorActionPreference='Stop'
$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path)
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($a.Location)
Add-Type -Path (Join-Path $PSScriptRoot 'support/SeedChecksumChecks.cs') -ReferencedAssemblies $refs
$result=[SeedChecksumChecks]::Run()
if($ArtifactDirectory){
 [void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($ArtifactDirectory))
 $keys=@([SoMRandomizer.processing.common.SeedChecksum]::Registries()|ForEach-Object {$_.canonicalValues().Keys}|Sort-Object -Unique)
 @{SettingsCount=$keys.Count;Settings=$keys;Assertions=[int]([regex]::Match($result,'; (\d+) checksum').Groups[1].Value);Result=$result}|ConvertTo-Json -Depth 4|Set-Content (Join-Path $ArtifactDirectory 'results.json')
}
$result
