$ErrorActionPreference='Stop'
# Existing literal-format oracle, extended only with authenticated retained DS08DE
# indexes. Keep original six-country tests intact. Never reads original artifacts.
$s=[IO.File]::ReadAllText('tools/Test-JohnRow3Greeting.ps1')
function Replace-Once([string]$old,[string]$new){if(([regex]::Matches($script:s,[regex]::Escape($old))).Count -ne 1){throw "Extended greeting harness drift: $old"};$script:s=$script:s.Replace($old,$new)}
Replace-Once 'var r=new Sea2.Prototype.JohnRow3GreetingResources(bank);' 'byte[] npc=File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-city-npc-remaining.bytes");var r=new Sea2.Prototype.JohnRow3GreetingResources(bank,npc);foreach(string country in countries){byte[] rawCountry=H(country);for(int i=0;i<rawCountry.Length;i+=2)C(r.Glyph(rawCountry[i]*256+rawCountry[i+1]).Length==28,"supplementary sourcePAT coverage");}byte[] badNpc=(byte[])npc.Clone();badNpc[100]^=255;bool invalidNpc=false;try{new Sea2.Prototype.JohnRow3GreetingResources(bank,badNpc);}catch(InvalidDataException){invalidNpc=true;}C(invalidNpc,"supplementary identity corruption refused");'
Replace-Once 'new[]{0,1,4,5,9,10,19,20,29,30,39,40,49,50,59,255}' 'Fleets()'
Replace-Once 'new[]{60,69,70,254}' 'new[]{60,69,160,254}'
Replace-Once 'public static void Run(string[] messages' 'static int[] Fleets(){var f=new List<int>();for(int i=0;i<160;i++)if(i<60||i>=70)f.Add(i);f.Add(255);return f.ToArray();}public static void Run(string[] messages'
Replace-Once 'PASS6270 greeting ' 'PASS6270 extended DS08DE0..15 greeting '
Replace-Once '[GreetingOracle]::Run(' @'
$npcManifest=Get-Content -Raw 'Builds/PortEntryEvidence/npc-remaining-resources.json'|ConvertFrom-Json
$literalPointers=@(573,580,587,598,603,610,615,620,625,634,639,644,649,656,663,668)
$m.countries=@($literalPointers|ForEach-Object {$p=$_;$row=@($npcManifest.strings|Where-Object {$_.pointer-eq$p});if($row.Count-ne1){throw "Missing exact retained constant $p"};$row[0].hex})
[GreetingOracle]::Run(
'@
Invoke-Expression $s
