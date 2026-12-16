param([Parameter(Mandatory=$true)][string]$AssemblyPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath))
$type=$assembly.GetType('SoMRandomizer.forms.MainForm')
# Exercise the real handler without constructing/showing the application or
# loading/saving personal UI settings. Only its four referenced fields exist.
$form=[Runtime.Serialization.FormatterServices]::GetUninitializedObject($type)
$fields=[Reflection.BindingFlags]'Instance,NonPublic'
$stats=[Windows.Forms.ComboBox]::new();$difficulty=[Windows.Forms.ComboBox]::new();$boss=[Windows.Forms.ComboBox]::new()
[void]$stats.Items.AddRange(@('Player','Bosses','Timed','No Future','Vanilla'));[void]$boss.Items.AddRange(@('Vanilla','Swap','Random'))
$common=[Activator]::CreateInstance($assembly.GetType('SoMRandomizer.config.settings.CommonSettings'))
$settings=[Activator]::CreateInstance($assembly.GetType('SoMRandomizer.config.settings.OpenWorldSettings'),[object[]]@($common))
foreach($p in @(@('cmbOpenStatGrowth',$stats),@('cmbOpenStatGrowthDifficulty',$difficulty),@('cmbOpenRandomizeBosses',$boss),@('openWorldSettings',$settings))){$type.GetField($p[0],$fields).SetValue($form,$p[1])}
try{
 foreach($mode in @(0,1,2)){foreach($growth in 0..4){
  $boss.SelectedIndex=$mode;$stats.SelectedIndex=$growth
  [void]$type.GetMethod('cmbOpenStatGrowth_SelectedIndexChanged',$fields).Invoke($form,@($stats,[EventArgs]::Empty))
  if($boss.SelectedIndex -ne $mode -or $difficulty.Enabled -ne ($growth -ne 4)){throw 'Stat growth changed boss mode or incorrect difficulty enable state.'}
 }}
 'PASS real WinForms handler: all15 stat-growth/boss-mode combinations, independent Swap and Random, no boss-mode mutation; no window or user settings changes.'
}finally{$stats.Dispose();$difficulty.Dispose();$boss.Dispose()}
