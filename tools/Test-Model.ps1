param([string]$ResearchGlyphMap)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Add-Type -Path @((Join-Path $root 'Assets/Sea2Engine/Runtime/GridKernel.cs'),
    (Join-Path $root 'Assets/Scripts/UiText.cs'), (Join-Path $root 'Assets/Scripts/VoyageModel.cs'),
    (Join-Path $root 'Assets/Scripts/OriginalFrontEnd.cs'))
$script:checks = 0
function Check([bool]$condition, [string]$name) {
    if (-not $condition) { throw "FAIL: $name" }
    $script:checks++
}
function New-Model { New-Object Sea2.Prototype.VoyageModel }
function Depart($m) {
    Check ($m.FillSupply()) 'fill at dock'
    Check ($m.RequestTransition()) 'request departure'
    Check ($m.ResolveTransition($true)) 'confirm departure'
}

$t = New-Object Sea2.Prototype.UiText
$seen = @{}
$sourcedTexts = @()
foreach ($f in [Sea2.Prototype.TextIds].GetFields()) {
    $id = $f.GetRawConstantValue()
    Check (-not $seen.ContainsKey($id)) "unique ID $id"
    $seen[$id] = $true
    Check ($t.Get($id) -ne "[$id]") "Chinese translation $id"
}
$t.Language = 'en'
Check ($t.Get('ui.area.harbor') -eq '港口') 'unavailable language fallback'
Check ($t.Get('missing.id') -eq '[missing.id]') 'missing ID marker'
$table = New-Object 'System.Collections.Generic.Dictionary[string,string]'
$table.Add('ui.area.harbor', 'Harbor')
$table.Add('ui.supply.status', '{bad}')
$t.RegisterLanguage('en', $table)
$table['ui.area.harbor'] = 'mutated'
Check ($t.Get('ui.area.harbor') -eq 'Harbor') 'translation defensive copy'
Check ($t.Get('ui.area.sea') -eq '海上') 'partial language fallback'
Check ($t.Format('ui.supply.status', 3, 100) -eq '补给：3/100') 'malformed template fallback'
Check ($t.Format('ui.day.status', 2, 4) -eq '第 2 天 · 日内航行 4/12 步') 'format parameters'

$m = New-Model
Check ($m.CurrentArea.ToString() -eq 'Harbor' -and $m.Supply -eq 0) 'initial state'
Check (-not $m.RequestTransition()) 'no supply cannot depart'
Check (-not $m.Move(1,1) -and -not $m.Move(0,0)) 'cardinal grid only'
Check ($m.FillSupply() -and $m.Supply -eq 100) 'fill capacity'
Check ($m.FillSupply() -and $m.Supply -eq 100) 'fill clamps at capacity'
Check ($m.RequestTransition()) 'departure prompt'
Check (-not $m.Move(1,0) -and -not $m.FillSupply() -and -not $m.RequestTransition()) 'modal pauses actions'
Check (-not $m.ResolveTransition($false)) 'cancel returns no commit'
Check ($m.CurrentArea.ToString() -eq 'Harbor' -and $m.X -eq 48 -and $m.Y -eq 69 -and $m.Supply -eq 100) 'cancel preserves state'
Depart $m
Check ($m.CurrentArea.ToString() -eq 'Sea' -and $m.Supply -eq 99 -and $m.Y -eq 50) 'departure spawn and one charge'
Check (-not $m.ResolveTransition($true) -and $m.Supply -eq 99) 'duplicate confirmation cannot charge'
Check (-not $m.FillSupply() -and -not $m.RequestTransition()) 'sea cannot fill or return from far marker'
for ($i = 0; $i -lt 6; $i++) {
    Check ($m.Move(1,0)) 'sea east step'
    Check ($m.Move(-1,0)) 'sea west step'
}
Check ($m.Day -eq 2 -and $m.SeaSteps -eq 0 -and $m.Supply -eq 98) 'twelve steps consume once'
Check ($m.Move(0,-1) -and $m.RequestTransition()) 'approach return marker'
Check (-not $m.ResolveTransition($false) -and $m.CurrentArea.ToString() -eq 'Sea') 'return cancellation'
Check ($m.RequestTransition() -and $m.ResolveTransition($true)) 'confirmed return'
Check ($m.CurrentArea.ToString() -eq 'Harbor' -and $m.Y -eq 69 -and $m.Supply -eq 98 -and $m.Day -eq 2) 'return preserves supplies/calendar'
$oldSteps = $m.SeaSteps
Check ($m.Move(0,1) -and $m.Move(0,-1) -and $m.SeaSteps -eq $oldSteps) 'harbor movement does not advance day'
Check ($m.IsBlocked(14,14)) 'building collision'
Check ($m.IsDynamicBlocked(43,63) -and $m.IsBlocked(44,64)) 'dynamic footprint collision'
Check (-not $m.IsDynamicBlocked(42,64)) 'outside dynamic footprint'
Check ($m.IsBlocked(-1,0) -and $m.IsBlocked(96,95) -and $m.IsBlocked(48,73)) 'edge/water collision'
Check (-not $m.IsBlocked(48,68) -and -not $m.IsBlocked(48,69)) 'dock and spawn walkable'
Check ($m.Move(1,0) -and -not $m.FillSupply() -and -not $m.RequestTransition()) 'dock proximity required'
$m.Reset()
Check ($m.Supply -eq 0 -and $m.Day -eq 1 -and $m.SeaSteps -eq 0 -and $m.Pending.ToString() -eq 'None') 'reset state'

$empty = New-Model
Depart $empty
for ($i = 0; $i -lt 600; $i++) { $null = $empty.Move(1,0); $null = $empty.Move(-1,0) }
Check ($empty.Supply -eq 0 -and $empty.Day -eq 101) 'empty supply saturates at zero'
Check ($empty.Move(0,-1) -and $empty.RequestTransition() -and $empty.ResolveTransition($true)) 'empty supply can still return'

$edge = New-Model
Depart $edge
for ($i = 0; $i -lt 48; $i++) { $null = $edge.Move(-1,0) }
$beforeDay = $edge.Day; $beforeSteps = $edge.SeaSteps; $beforeSupply = $edge.Supply
Check ($edge.X -eq 0 -and -not $edge.Move(-1,0)) 'sea boundary blocks'
Check ($edge.Day -eq $beforeDay -and $edge.SeaSteps -eq $beforeSteps -and $edge.Supply -eq $beforeSupply) 'blocked step never consumes/time advances'

# Original source snapshot: ch-six-names.json; no original executable/save access.
Check ([Sea2.Prototype.OriginalFrontEnd]::MenuCount -eq 4) 'only four original menu choices'
Check ([Sea2.Prototype.OriginalFrontEnd]::CharacterCount -eq 6) 'six original characters'
Check ([Sea2.Prototype.OriginalFrontEnd]::NameSeparator -ceq '・') 'source separator is U+30FB'
Check ([Sea2.Prototype.OriginalFrontEnd]::SimplifiedNameSeparator -ceq '·') 'display separator is U+00B7'
$names = @('约翰·法雷尔','卡特琳娜·艾兰茨','奥托·斯宾诺拉','恩斯特·洛佩斯','皮耶德·康迪','阿兰·维斯特')
$ages = @(18,18,25,23,33,19); $locations = @(0,10,30,50,40,20)
$ranks = @(0,1,3,5,4,2)
$portraits = @(4,2,2,1,0,3); $portraitIds = @(644,634,634,625,620,639)
$portraitXY = @(@(56,184),@(104,280),@(184,56),@(280,80),@(328,256),@(512,168))
$raw = @(@(78,75,73,85,82,82,89),@(80,79,65,52,86,92,95),@(92,72,61,43,88,86,82),
    @(78,92,86,82,62,53,90),@(84,80,75,87,53,61,81),@(80,86,84,65,53,42,80))
for ($i=0; $i -lt 6; $i++) {
    $c = [Sea2.Prototype.OriginalFrontEnd]::Character($i)
    Check ($c.Slot -eq $i -and $c.Name.Simplified -ceq $names[$i]) "original name and order $i"
    Check ($c.Name.Traditional.Contains('・') -and -not $c.Name.Traditional.Contains('·')) "source middle dot separator $i"
    Check ($c.Name.Simplified.Contains('·') -and -not $c.Name.Simplified.Contains('・')) "display middle dot separator $i"
    Check ($c.Age -eq $ages[$i] -and $c.LocationIndex -eq $locations[$i] -and $c.ProfileMessageId -eq 50+$i) "original template fields $i"
    Check ($c.Rank -eq $ranks[$i] -and $c.Rank -eq $locations[$i] / 10) "original rank is position over ten $i"
    Check ($c.PortraitIndex -eq $portraits[$i] -and $c.PortraitResourceId -eq $portraitIds[$i]) "original portrait identity $i"
    Check ($c.PortraitX -eq $portraitXY[$i][0] -and $c.PortraitY -eq $portraitXY[$i][1]) "original portrait position $i"
    for ($j=0; $j -lt 7; $j++) { Check ($c.TemplateAttribute($j) -eq $raw[$i][$j]) "original attribute byte $i/$j" }
    foreach ($entry in @($c.Name,$c.Profile)) {
        $sourcedTexts += $entry
        Check (-not $seen.ContainsKey($entry.Id)) "unique original ID $($entry.Id)"
        $seen[$entry.Id] = $true
        $value = ''
        Check ([Sea2.Prototype.OriginalFrontEnd]::TryGetSimplified($entry.Id,[ref]$value) -and $value -ceq $entry.Simplified) "original lookup $($entry.Id)"
        Check ($entry.Traditional.Length -gt 0 -and $entry.Source.Length -gt 0) "original provenance $($entry.Id)"
        Check ($t.Get($entry.Id) -ceq $entry.Simplified) "original zh-CN fallback $($entry.Id)"
        # Every transcribed character must have an original glyph code behind it.
        Check ($entry.GlyphCodes.Split(' ').Count -eq $entry.Traditional.Length) "original glyph codes match the text $($entry.Id)"
    }
}
$menus = @('继续航海进度','开始新航海','环境设定','结束游戏')
for ($i=0; $i -lt 4; $i++) {
    $entry = [Sea2.Prototype.OriginalFrontEnd]::Menu($i)
    Check ($entry.Simplified -ceq $menus[$i]) "original menu wording/order $i"
    Check (-not $seen.ContainsKey($entry.Id) -and $t.Get($entry.Id) -ceq $menus[$i]) "unique sourced menu ID and lookup $i"
    $seen[$entry.Id] = $true
}
Check ([Sea2.Prototype.OriginalFrontEnd]::Character(3).Profile.Simplified.Contains('地图制作家')) 'profile literal conversion, not rewritten'
Check ([Sea2.Prototype.OriginalFrontEnd]::Character(2).Profile.Simplified.Contains('英国人')) 'retain original name/profile pairing'
Check ([Sea2.Prototype.OriginalFrontEnd]::Character(4).Profile.Simplified.StartsWith('义大利人')) 'literal Traditional to Simplified, not regional rewriting'

Check ([Sea2.Prototype.OriginalFrontEnd]::Character(0).Profile.Traditional.Contains('普萊斯特・約翰')) 'source profile separator'

# Check the implemented report interpretation, not proof of the original label
# pairing: cursor escapes and the complete original layout remain unverified.
$statLabels = @('统御力','航海术','知识','直觉','勇气','剑术','魅力')
$statValues = [Enum]::GetValues([Sea2.Prototype.CharacterStat])
Check ([Sea2.Prototype.OriginalFrontEnd]::StatCount -eq 7) 'seven attribute labels'
Check ($statValues.Count -eq 7) 'seven named statistics'
for ($j=0; $j -lt 7; $j++) {
    $stat = $statValues[$j]
    $label = [Sea2.Prototype.OriginalFrontEnd]::AttributeLabel($stat)
    $sourcedTexts += $label
    Check ($label.Simplified -ceq $statLabels[$j]) "attribute label and order $j"
    Check (-not $seen.ContainsKey($label.Id)) "unique attribute label ID $($label.Id)"
    $seen[$label.Id] = $true
    Check ($t.Get($label.Id) -ceq $label.Simplified) "attribute label zh-CN fallback $($label.Id)"
    Check ($label.GlyphCodes.Split(' ').Count -eq $label.Traditional.Length) "attribute label glyph codes $($label.Id)"
    for ($i=0; $i -lt 6; $i++) {
        $c = [Sea2.Prototype.OriginalFrontEnd]::Character($i)
        Check ($c.Attribute($stat) -eq $raw[$i][$j]) "named attribute value $i/$j"
    }
}
Check ([Sea2.Prototype.OriginalFrontEnd]::AgeHeading.Traditional -ceq '年齡') 'age row heading'
Check ([Sea2.Prototype.OriginalFrontEnd]::AgeUnitText.Traditional -ceq '歲') 'age unit'
Check ([Sea2.Prototype.OriginalFrontEnd]::SkillHeadingText.Traditional -ceq '技能') 'skill row heading'
Check ([Sea2.Prototype.OriginalFrontEnd]::RenamePromptText.Traditional.StartsWith('請重新取名')) 'rename prompt'
foreach ($entry in @([Sea2.Prototype.OriginalFrontEnd]::AgeHeading,
    [Sea2.Prototype.OriginalFrontEnd]::AgeUnitText,
    [Sea2.Prototype.OriginalFrontEnd]::SkillHeadingText,
    [Sea2.Prototype.OriginalFrontEnd]::RenamePromptText)) {
    $sourcedTexts += $entry
    Check (-not $seen.ContainsKey($entry.Id)) "unique heading ID $($entry.Id)"
    $seen[$entry.Id] = $true
    Check ($t.Get($entry.Id) -ceq $entry.Simplified) "heading zh-CN fallback $($entry.Id)"
    Check ($entry.GlyphCodes.Split(' ').Count -eq $entry.Traditional.Length) "heading glyph codes $($entry.Id)"
}
# Five original skill strings visually transcribed from pinned1.PAT glyphs.
# Separate from the23-text research-map list, whose missing codes are not
# silently patched. Exact extraction bytes/slots are in skills-manifest.json.
$skillTraditional = @('測量','地圖製作','砲術','會計','交涉')
$skillSimplified = @('测量','地图制作','炮术','会计','交涉')
$skillIds = @('original.skill.survey','original.skill.cartography','original.skill.gunnery',
    'original.skill.accounting','original.skill.negotiation')
$skillCodes = @('a0c0 a1d7','9483 a4b6 a5fa 9531','9c37 9f4a','a2c3 9a6f','9437 9bc3')
$skillPointers = @(620,625,634,639,644)
Check ([Sea2.Prototype.OriginalFrontEnd]::SkillCount -eq 5) 'five original skill strings, not professions'
for ($i=0; $i -lt 5; $i++) {
    $skill = [Sea2.Prototype.OriginalFrontEnd]::Skill($i)
    Check ($skill.Traditional -ceq $skillTraditional[$i]) "original skill literal glyph reading $i"
    Check ($skill.Simplified -ceq $skillSimplified[$i]) "skill literal Simplified conversion $i"
    Check ($skill.Id -ceq $skillIds[$i] -and -not $seen.ContainsKey($skill.Id)) "stable unique skill ID $i"
    $seen[$skill.Id] = $true
    Check ($skill.GlyphCodes -ceq $skillCodes[$i]) "original skill exact source glyphs $i"
    Check ($skill.Source.Contains("DS:$($skillPointers[$i])") -and $skill.Source.Contains('1.PAT')) "skill pointer/font provenance $i"
    Check ($t.Get($skill.Id) -ceq $skillSimplified[$i]) "skill Chinese fallback $i"
}
for ($i=0; $i -lt 6; $i++) {
    $c = [Sea2.Prototype.OriginalFrontEnd]::Character($i)
    Check ([Object]::ReferenceEquals($c.Skill, [Sea2.Prototype.OriginalFrontEnd]::Skill($portraits[$i]))) "original slot skill binding $i"
    Check ($c.Skill.Id -ceq $skillIds[$portraits[$i]]) "slot skill keeps original pairing $i"
}
# New source-backed confirmation text is independent of the old23-text map.
$prompt = [Sea2.Prototype.OriginalFrontEnd]::ConfirmPromptText
Check ($prompt.Id -ceq 'original.character.confirm' -and -not $seen.ContainsKey($prompt.Id)) 'stable unique confirmation ID'
$seen[$prompt.Id] = $true
Check ($prompt.Traditional -ceq '可以了嗎？' -and $prompt.Simplified -ceq '可以了吗？') 'literal confirmation transcription,not invented prompt'
Check ($prompt.GlyphCodes -ceq '93aa 9389 92a6 a259 8138') 'five exact confirmation glyph codes'
Check ($prompt.Source.Contains('0x3b3') -and $prompt.Source.Contains('1.PAT')) 'confirmation resource provenance'
Check ($t.Get($prompt.Id) -ceq '可以了吗？') 'confirmation Chinese fallback'
$popupY = @(200,216,216,216,200,216)
for ($i=0; $i -lt 6; $i++) {
    Check ([Sea2.Prototype.OriginalFrontEnd]::ConfirmationY($i) -eq $popupY[$i]) "bounded source profile cursor/popup $i"
}
# User-authorized manual input policy; not the original keyboard/byte codec.
for ($i=0; $i -lt 6; $i++) {
    $entry = New-Object Sea2.Prototype.ManualNameEntry($names[$i])
    Check ($entry.FullName -ceq $names[$i] -and -not $entry.Reviewing) "manual defaults $i"
    $entry.Given = ''; $entry.Surname = '   '
    Check ($entry.TryReview() -and $entry.FullName -ceq $names[$i]) "blank fields keep names $i"
    Check ($entry.Confirm() -and $entry.Accepted -and -not $entry.Confirm()) "confirm once $i"
    Check ([Sea2.Prototype.OriginalFrontEnd]::Character($i).Name.Simplified -ceq $names[$i]) "manual name never mutates template $i"
}
$entry = New-Object Sea2.Prototype.ManualNameEntry('约翰·法雷尔')
Check (-not $entry.Confirm()) 'cannot accept unreviewed draft'
$entry.Given = ' 海风 '; $entry.Surname = 'Voyage'
Check ($entry.TryReview() -and $entry.FullName -ceq '海风·Voyage') 'manual Chinese and Latin with edge-space trimming'
$entry.Given = 'other'
Check (-not $entry.TryReview() -and $entry.FullName -ceq '海风·Voyage') 'review snapshot is immutable'
$entry.Cancel()
Check ($entry.FullName -ceq '约翰·法雷尔' -and $entry.Given -ceq '约翰' -and -not $entry.Reviewing) 'cancel review restores backup'
foreach ($invalid in @('一二三四五六七', "`n海风", "海`r风", "海`t风", '海·风', '海・风', [string][char]0xd800, [string][char]0xdc00, [string][char]0x2028)) {
    $entry.Given = $invalid
    Check (-not $entry.TryReview() -and -not $entry.Accepted) 'invalid input cannot progress'
}
$entry.Given = '海风'; $entry.Surname = '一二三四五六七'
Check (-not $entry.TryReview()) 'both fields must be valid'
$entry.Given = '一二三四五六'; $entry.Surname = ''
Check ($entry.TryReview() -and $entry.FullName -ceq '一二三四五六·法雷尔') 'six character boundary and independent blank preservation'
$entry.Cancel()
$entry.Given = ('e' + [char]0x301) * 6; $entry.Surname = '海'
Check ($entry.TryReview()) 'six combining text elements,not UTF16 length'
$entry.Cancel()
$entry.Given = [char]::ConvertFromUtf32(0x20000); $entry.Surname = '海'
Check ($entry.TryReview() -and $entry.Confirm()) 'valid Unicode surrogate pair remains intact'
Check ([Sea2.Prototype.OriginalFrontEnd]::Character(0).Name.Simplified -ceq '约翰·法雷尔') 'source name still unchanged after commit'

# Snapshot values only; biography plausibility is not evidence of pairing.
Check ([Sea2.Prototype.OriginalFrontEnd]::Character(3).Attribute([Sea2.Prototype.CharacterStat]::Seamanship) -eq 92) 'geographer sails best'
Check ([Sea2.Prototype.OriginalFrontEnd]::Character(3).Attribute([Sea2.Prototype.CharacterStat]::Swordsmanship) -eq 53) 'geographer fights worst'
Check ([Sea2.Prototype.OriginalFrontEnd]::Character(2).Attribute([Sea2.Prototype.CharacterStat]::Command) -eq 92) 'knight commands best'
Check ([Sea2.Prototype.OriginalFrontEnd]::Character(1).Attribute([Sea2.Prototype.CharacterStat]::Charm) -eq 95) 'pirate charms best'
$englishFront = New-Object 'System.Collections.Generic.Dictionary[string,string]'
$englishFront.Add([Sea2.Prototype.OriginalFrontEnd]::NewVoyage, 'New voyage')
$englishFront.Add([Sea2.Prototype.OriginalFrontEnd]::Character(4).Name.Id, '{bad}')
$englishFront.Add('original.skill.survey', 'Surveying')
$t.RegisterLanguage('en', $englishFront)
Check ($t.Get([Sea2.Prototype.OriginalFrontEnd]::NewVoyage) -ceq 'New voyage') 'original IDs can be localized'
Check ($t.Format([Sea2.Prototype.OriginalFrontEnd]::Character(4).Name.Id) -ceq '皮耶德·康迪') 'original format fallback'
Check ($t.Get([Sea2.Prototype.OriginalFrontEnd]::Continue) -ceq '继续航海进度') 'partial original translation fallback'
Check ($t.Get([Sea2.Prototype.OriginalFrontEnd]::Character(4).Skill.Id) -ceq 'Surveying') 'skill IDs can be localized'
Check ($t.Get([Sea2.Prototype.OriginalFrontEnd]::Character(0).Skill.Id) -ceq '交涉') 'partial skill translation fallback'
if ($ResearchGlyphMap) {
    # Optional read-only comparison to the delivered research transcription map.
    # This reads JSON only, not original resources or any research scripts/saves.
    $glyphMap = Get-Content -LiteralPath $ResearchGlyphMap -Raw -Encoding UTF8 | ConvertFrom-Json
    Check ($sourcedTexts.Count -eq 23) 'all 23 glyph-backed texts included (menu has no glyph snapshot)'
    foreach ($entry in $sourcedTexts) {
        $decoded = ''
        foreach ($code in $entry.GlyphCodes.Split(' ')) {
            $property = $glyphMap.PSObject.Properties[$code]
            Check ($null -ne $property) "mapped code $code in $($entry.Id)"
            $decoded += [string]$property.Value
        }
        Check ($decoded -ceq $entry.Traditional) "exact research transcription $($entry.Id)"
    }
    Write-Output 'PASS research transcription: 23 texts match glyph map character-for-character; map provenance not independently revalidated'
}
Write-Output "PASS Test-Model: $script:checks assertions; $($seen.Count) unique checked text IDs; harbor/sea and original front-end data"
