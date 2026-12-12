param([string]$AssemblyPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms
[void][Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path)
function New-Options {
 $common=New-Object SoMRandomizer.config.settings.CommonSettings;$common.set('mode','open');$s=New-Object SoMRandomizer.config.settings.OpenWorldSettings($common)
 $manager=New-Object SoMRandomizer.config.ui.UiOptionsManager
 $mode=New-Object Windows.Forms.ComboBox;foreach($v in $s.getOptionsValues('spellRemoval')){[void]$mode.Items.Add($v)};$manager.addComboBox($mode,'spellRemoval',$s)
 $amount=New-Object Windows.Forms.NumericUpDown;$manager.addNumericUpDown($amount,'spellRemovalAmount',$s)
 $distribution=New-Object Windows.Forms.ComboBox;foreach($v in $s.getOptionsValues('spellRemovalDistribution')){[void]$distribution.Items.Add($v)};$manager.addComboBox($distribution,'spellRemovalDistribution',$s)
 $percent=New-Object Windows.Forms.NumericUpDown;$manager.addNumericUpDown($percent,'spellRemovalPercent',$s)
 $mana=New-Object Windows.Forms.CheckBox;$manager.addCheckbox($mana,'spellRemovalManaMagic',$s)
 @{Settings=$s;Manager=$manager;Mode=$mode;Amount=$amount;Distribution=$distribution;Mana=$mana;Percent=$percent}
}
$a=New-Options
if($a.Amount.Minimum-ne1-or$a.Amount.Maximum-ne63-or$a.Amount.DecimalPlaces-ne0-or$a.Mode.SelectedIndex-ne0-or-not$a.Mana.Checked){throw 'UI defaults/limits differ'}
$a.Mode.SelectedIndex=1;$a.Amount.Value=13;$a.Distribution.SelectedIndex=1;$a.Mana.Checked=$false
$serialized=$a.Manager.getOptionsString();foreach($expected in @('spellRemoval=fixed','spellRemovalAmount=13','spellRemovalDistribution=balanced','spellRemovalManaMagic=no')){if(-not$serialized.Contains($expected)){throw ('Missing serialized setting '+$expected)}}
$b=New-Options;$b.Manager.setOptions($serialized)
foreach($key in @('spellRemoval','spellRemovalAmount','spellRemovalDistribution','spellRemovalManaMagic')){if($a.Settings.get($key)-ne$b.Settings.get($key)){throw ('UI roundtrip differs '+$key)}}
$b.Mode.SelectedIndex=3;$b.Percent.Value=37;$c=New-Options;$c.Manager.setOptions($b.Manager.getOptionsString());if($c.Settings.get('spellRemoval')-ne'percentage'-or$c.Settings.getInt('spellRemovalPercent')-ne37-or$c.Percent.Minimum-ne0-or$c.Percent.Maximum-ne100){throw 'Percentage UI/roundtrip differs'}
$b.Mode.SelectedIndex=2;if($b.Settings.get('spellRemoval')-ne'random'){throw 'Random Amount UI dispatch differs'}
'PASS UI controls, 1-63 integer limits, default Off/Mana Yes, settings-string serialization and UI roundtrip'
