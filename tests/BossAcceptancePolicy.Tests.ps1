$ErrorActionPreference='Stop'
$cp=[CodeDom.Compiler.CompilerParameters]::new();$cp.GenerateInMemory=$true
foreach($r in @('System.dll','System.Core.dll')){[void]$cp.ReferencedAssemblies.Add($r)}
$result=([Microsoft.CSharp.CSharpCodeProvider]::new()).CompileAssemblyFromFile($cp,[string[]]@((Join-Path $PSScriptRoot 'support/BossAcceptancePolicy.cs')))
if($result.Errors.HasErrors){throw ($result.Errors|Out-String)}
$policy=$result.CompiledAssembly.GetType('BossAcceptancePolicy')
$policy.GetMethod('Tests').Invoke($null,@())
$recipe=$policy.GetMethod('Recipe')
$a=$recipe.Invoke($null,@(,[byte[]]@(0x50,0xA1,0xA2,0x28,8,0x51,0x30,0x20,4,0)))
$b=$recipe.Invoke($null,@(,[byte[]]@(0x50,0xB1,0xB2,0xB3,0x28,8,0x51,0x30,0x20,4,0)))
$c=$recipe.Invoke($null,@(,[byte[]]@(0x50,0xB1,0x28,8,0x51,0x30,0x20,3,0)))
if(-not [Linq.Enumerable]::SequenceEqual([byte[]]$a,[byte[]]$b)){throw 'Harmless dialogue glyphs changed recipe equivalence.'}
if([Linq.Enumerable]::SequenceEqual([byte[]]$a,[byte[]]$c)){throw 'Progression flag change was ignored.'}
'PASS: each missing evidence/unsafe lifecycle gate rejects promotion; text-only differences allowed; progression changes rejected.'
