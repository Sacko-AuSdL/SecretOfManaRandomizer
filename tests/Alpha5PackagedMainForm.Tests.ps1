param([Parameter(Mandatory)][string]$AssemblyPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms
Add-Type -TypeDefinition @"
using System;
using System.IO;
using System.Reflection;
public static class PackagedAssemblyResolver {
 public static void Install(string directory) {
  AppDomain.CurrentDomain.AssemblyResolve += (sender, args) => {
   string file = Path.Combine(directory, new AssemblyName(args.Name).Name + ".dll");
   return File.Exists(file) ? Assembly.LoadFrom(file) : null;
  };
 }
}
"@
[PackagedAssemblyResolver]::Install((Split-Path (Resolve-Path $AssemblyPath).Path))
$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path)
$flags=[Reflection.BindingFlags]'Instance,NonPublic'
$form=[Activator]::CreateInstance($a.GetType('SoMRandomizer.forms.MainForm',$true))
try {
 $manager=$form.GetType().GetField('optionsManager',$flags).GetValue($form)
 $bindings=$manager.GetType().GetField('controlProperties',$flags).GetValue($manager)
 $goals=@($bindings.Keys | Where-Object { $bindings[$_] -eq 'opGoal' })
 if($goals.Count -ne 1 -or $goals[0].Items.Count -ne 5 -or (@($goals[0].Items) -join ' ') -match 'weapon master'){throw 'Incorrect public goal selector'}
 "PASS real MainForm goals: $(@($goals[0].Items) -join ', ')"
 foreach($key in @('weaponCrafting','opWeaponOrbShuffle')){
  if ($key -notin $bindings.Values){throw "Missing MainForm control $key"}
 }
 if(@($bindings.Values | Where-Object { $_ -match 'WeaponMaster|opMtrMandatory|opMtrRequire|FastCannon|Canoni|ExpandedCannon' }).Count){throw 'Excluded MainForm binding'}
 $manager.setOptions('version=1.49 mode=open opGoal=mtr opNumSeeds=5 opBosses=swap weaponCrafting=yes opWeaponOrbShuffle=full')
 $roundTrip=$manager.getOptionsString()
 foreach($token in @('version=1.49','opGoal=mtr','opNumSeeds=5','opBosses=swap','weaponCrafting=yes','opWeaponOrbShuffle=full')){
  if($token -notin $roundTrip.Trim().Split(' ')){throw ('Missing round-trip option '+$token+' from '+$roundTrip)}
 }
 $manager.setOptions($roundTrip)
 if($roundTrip -ne $manager.getOptionsString()){throw 'Round trip changed serialized options'}
 $manager.setOptions('version=1.49 mode=open opBosses=swap')
 $settings=$form.GetType().GetField('openWorldSettings',$flags).GetValue($form)
 if ($settings.get('opWeaponOrbShuffle') -ne 'default' -or $settings.getBool('weaponCrafting')) {throw 'Legacy defaults changed'}
 foreach($pair in @('opGoal=weaponMaster','opWeaponMasterMode=any','opMtrMandatoryMode=random','opMtrMandatoryCount=all','opMtrRequireWater=yes','fastCannonTravel=on','expandedCanoniShuffle=on','canoniChecks=on')){
  $before=$manager.getOptionsString()
  $rejected=$false
  try{$manager.setOptions('version=1.49 mode=open '+$pair)}catch{
    $reason=$_.Exception
    while($reason -and -not $rejected){
     $rejected=($reason.valueError -like '*unavailable in Alpha 0.1 Update 5*') -or ($reason.Message -like '*unavailable in Alpha 0.1 Update 5*')
     $reason=$reason.InnerException
    }
   }
  if(!$rejected -or $before -ne $manager.getOptionsString()){throw "Unsafe MainForm import: $pair"}
  $parts=$pair.Split('=',2)
  $rejected=$false
  try{$settings.set($parts[0],$parts[1])}catch{
    $reason=$_.Exception
    while($reason -and -not $rejected){
     $rejected=($reason.valueError -like '*unavailable in Alpha 0.1 Update 5*') -or ($reason.Message -like '*unavailable in Alpha 0.1 Update 5*')
     $reason=$reason.InnerException
    }
   }
  if(!$rejected){throw "Unsafe direct settings parse: $pair"}
 }
 'PASS packaged MainForm construction, real settings bindings, import/export, legacy defaults and clear unsupported-option errors'
}finally{ $form.Dispose() }
