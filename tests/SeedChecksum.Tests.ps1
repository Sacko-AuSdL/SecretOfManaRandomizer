param([Parameter(Mandatory=$true)][string]$AssemblyPath,[string]$ArtifactDirectory)
$ErrorActionPreference='Stop'
$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path)
Add-Type -AssemblyName System.Windows.Forms
$refs=@(Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)+@($a.Location)
Add-Type -Path (Join-Path $PSScriptRoot 'support/SeedChecksumChecks.cs') -ReferencedAssemblies $refs
$result=[SeedChecksumChecks]::Run()
$common=[SoMRandomizer.config.settings.CommonSettings]::new()
$settings=[SoMRandomizer.config.settings.OpenWorldSettings]::new($common)
$manager=[SoMRandomizer.config.ui.UiOptionsManager]::new()
$mode=[Windows.Forms.ComboBox]::new();$percent=[Windows.Forms.ComboBox]::new()
try{
 foreach($label in $common.getDisplayValues('playerMagicDamage')){[void]$mode.Items.Add($label)}
 foreach($label in $common.getDisplayValues('playerMagicDamagePercent')){[void]$percent.Items.Add($label)}
 $manager.addComboBox($mode,'playerMagicDamage',$common);$manager.addComboBox($percent,'playerMagicDamagePercent',$common)
 $percent.SelectedIndex=$common.getIndex('playerMagicDamagePercent','45');$options=$manager.getOptionsString()
 if(-not$options.Contains('playerMagicDamagePercent=45')){throw 'Inactive UI option omitted'}
 $expected=[SoMRandomizer.processing.common.SeedChecksum]::Serialize($settings)
 $percent.SelectedIndex=$common.getDefaultIndex('playerMagicDamagePercent');$manager.setOptions($options)
 if([SoMRandomizer.processing.common.SeedChecksum]::Serialize($settings)-ne$expected){throw 'Inactive UI option checksum round trip'}
}finally{$mode.Dispose();$percent.Dispose()}
if($ArtifactDirectory){
 [void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($ArtifactDirectory))
 $keys=@([SoMRandomizer.processing.common.SeedChecksum]::Registries()|ForEach-Object {$_.registeredDefaults().Keys}|Sort-Object -Unique)
 @{SettingsCount=$keys.Count;Settings=$keys;Assertions=2+[int]([regex]::Match($result,'; (\d+) checksum').Groups[1].Value);Result=$result;UIRoundTripAssertions=2}|ConvertTo-Json -Depth 4|Set-Content (Join-Path $ArtifactDirectory 'results.json')
}
$result
'PASS 2 actual UI serialization checks: inactive nondefault value retained and checksum round-trip identical'
