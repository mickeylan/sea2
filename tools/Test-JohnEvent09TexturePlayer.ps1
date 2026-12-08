param([switch]$SceneMusic)
$ErrorActionPreference='Stop'
$exe=[IO.Path]::GetFullPath('Builds/Windows/Sea2.exe')
$folder=[IO.Path]::GetFullPath($(if($SceneMusic){'Builds/SceneMusicValidation'}else{'Builds/JohnEvent09TextureValidation'}))
[IO.Directory]::CreateDirectory($folder)|Out-Null
$log=Join-Path $folder 'player.log';$start=[DateTime]::UtcNow
$launch=@('-sea2JohnEvent09Texture','-sea2JohnEvent09TextureCapture',$folder,'-screen-width','640','-screen-height','480','-screen-fullscreen','0','-logFile',$log)
if($SceneMusic){$launch+='-sceneMusicTest'}
$p=Start-Process -FilePath $exe -ArgumentList $launch -PassThru
if(!$p.WaitForExit(240000)){throw "Texture test timeout; PID=$($p.Id) pending"}
if(!(Test-Path $log)-or(Get-Item $log).LastWriteTimeUtc-lt$start){throw 'No fresh log'}
$text=[IO.File]::ReadAllText($log)
if($SceneMusic){foreach($id in @(2,11,20,16)){if(!$text.Contains("PASS SCENE_MUSIC_OWNER resource=$id ")){throw "Missing nonzero original resource$id"}};if(!$text.Contains('PASS SCENE_MUSIC_PLAYER actual-career/')-or$text-match'SCENE_MUSIC_FAILED|TITLE_MUSIC_FAILED|DllNotFoundException'){throw 'Scene audio acceptance failed'};$text -split "`n"|Where-Object{$_ -match'SCENE_MUSIC|TITLE_MUSIC'}|Write-Output}
if($p.ExitCode-ne0-or$text.Contains('NullReferenceException')){$text -split "`n"|Where-Object {$_ -match 'FAILED|Exception|mismatch'}|Write-Output;throw "Texture Player exit=$($p.ExitCode)"}
if(!$text.Contains('PASS JOHN_PROTAGONIST_INFORMATION_PLAYER naturalMENU1A-row3/CD71-original-panel/Enter-Esc-0-left-rightACK/modal-F10-middle-keyguards/five307200-independentterrainreturns/full65536-composed-businessDS/noRNG')){throw 'Missing genuine protagonist information and independent F79 return assertions'}
if(!$text.Contains('PASS JOHN_EVENT09_TEXTURE pages=23 frames=120')){throw 'Missing full texture assertion count'}
if(!$text.Contains('PASS JOHN_DIAGONAL_NPC_PLAYER realwalk/no-position-injection/broad-contact-not-aligned/original-side-probe/one-cell-no-overlap/no-auto-talk/full65536DS/307200CPU-GPU/one-common-RNG-tail')){throw 'Missing real diagonal NPC escape assertion'}
$diagonal=Join-Path $folder 'npc-diagonal-escape-texture.png';if(!(Test-Path $diagonal)-or(Get-Item $diagonal).LastWriteTimeUtc-lt$start){throw 'Missing fresh diagonal NPC capture'}
foreach($id in 64..86){$path=Join-Path $folder ('event09-{0:x2}-texture.png' -f $id);if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh $path"}}
if(!$text.Contains('PASS JOHN_NPC_REMAINING_PLAYER realcareer/contacts1-2-3-4-5-6-8/14frames/no-teleport/no-counter-clock-NPC-overrides')){throw 'Missing actual retained-career NPC routes and original dispatch/modal/restore assertions'}
foreach($contact in @(1,2,3,4,5,6,8)){if(!$text.Contains('PASS JOHN_NPC_CONTACT_PLAYER contact='+$contact+' message=')-or!$text.Contains('realwalk/face-in-place/no-auto-talk/Space-explicit/counter-unchanged/65536DS')){throw "Missing face-then-Space assertions for NPC $contact"};foreach($suffix in @('-texture.png','-return-texture.png')){$path=Join-Path $folder ('npc-contact'+$contact+$suffix);if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh NPC $path"}}}
if(!$text.Contains('PASS JOHN_EVENT10_TEXTURE17pages/18frames')){throw 'Missing event10 full Player assertion'}
foreach($id in 1..17){$path=Join-Path $folder ('event10-{0:x2}-texture.png' -f $id);if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh $path"}}
if(!$text.Contains('PASS JOHN_EVENT11_TEXTURE threeprompt+fourC7/8frames')){throw 'Missing event11 assertion'}
if(!$text.Contains('PASS JOHN_SIDE_SLIDE_PLAYER requested=')){throw 'Missing real blocked-input side-slide assertion'}
if(!$text.Contains('PASS JOHN_INITIAL_SLOT1_PLAYER actual7pages38..3E/C4before3C/faces97,98,97,0,97,0,98/finalCD6OR10-D5Czero-B87AF2/twoB303/persistentfleet-weather-palette/full65536DS-exactRNG-cursor-time')){throw 'Missing complete original sevenpage initial slot1 and persistent commonreturn assertion'}
if(!$text.Contains('PASS JOHN_PORT_BLOCK_PLAYER')){throw 'Missing actual port slot3 block assertion'}
foreach($name in @('port-block-88-texture.png','port-block-89-texture.png','port-block-return-texture.png')){$path=Join-Path $folder $name;if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh $path"}}
if(!$text.Contains('PASS JOHN_NORMAL_TRADE_PLAYER')){throw 'Missing normal trade continuous-career assertion'}
if(!$text.Contains('source XOR7 cursor rows0,3,0,1/newgame log768FF')){throw 'Missing actual source cursor/log assertions'}
foreach($name in @('normal-trade-menu-texture.png','normal-trade-cursor-0.png','normal-trade-cursor-1.png','normal-trade-cursor-2.png','normal-trade-return-texture.png')){$path=Join-Path $folder $name;if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh $path"}}
if(!$text.Contains('PASS JOHN_BUY_INTRO_PLAYER')){throw 'Missing normal buy callback/147AB assertion'}
foreach($name in @('buy-intro-02fb-texture.png','buy-intro-wait-complete-texture.png')){$path=Join-Path $folder $name;if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh $path"}}
if(!$text.Contains('PASS JOHN_ZERO_OFFER_PLAYER')){throw 'Missing real zerooffer/fullDS+log/sharedRNG assertions'}
foreach($part in @('market','price','zero','three','above-max','restart-zero','return-goods')){$path=Join-Path $folder ('buy-offer-'+$part+'-texture.png');if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh $path"}}
if(!$text.Contains('PASS JOHN_NORMAL_PURCHASE_PLAYER')){throw 'Missing realcareer purchase/DS+log/RNG assertions'}
foreach($part in @('market','price-choice','ship-table','quantity-zero','quantity-one','committed-goods','return-menu','return-city')){$path=Join-Path $folder ('buy-'+$part+'-texture.png');if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh $path"}}
if(!$text.Contains('PASS JOHN_PURCHASE_REVISIT_PLAYER')){throw 'Missing facilityrevisit two purchases/log-retention assertions'}
foreach($part in @('goods','market','price-choice','ship-table','quantity-zero','quantity-one','committed-goods')){$path=Join-Path $folder ('buy-revisit-'+$part+'-texture.png');if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh $path"}}
if(!$text.Contains('PASS JOHN_NEGOTIATED_PURCHASE_PLAYER')){throw 'Missing actual negotiated money884/logprice35 assertions'}
if(!$text.Contains('PASS JOHN_IDLE_PLAYER explicit32/timed=')){throw 'Missing real Update idle/no-player-drift/shared-RNG/actual moving NPC assertions'}
if(!$text.Contains('PASS JOHN_INFORMATION_CLOCK_PLAYER')){throw 'Missing actual source clock/independent pixel oracle across facility returns'}
if(!$text.Contains('PASS JOHN_ORDINARY_SLOT1_PLAYER natural continuouscareer/post2B')){throw 'Missing natural ordinary greeting11/menu/exit/retained DS assertions'}
if(!$text.Contains('PASS JOHN_ORDINARY_POINTER_PLAYER real enabled row')){throw 'Missing real ordinary pointer/notice isolation/fullstate assertions'}
if(!$text.Contains('PASS JOHN_ORDINARY_REVISIT_PLAYER realwalk/samecareer')){throw 'Missing actual retained-career ordinary revisit/two-stage Esc assertions'}
if(!$text.Contains('PASS JOHN_SLOT5_OVERNIGHT realMENU4row2/99F2/twoB303/continuousIndependentDS-RNG-inputs/onecalendar-day/cursor24/full65536DS/CPU-GPU')){throw 'Missing genuine overnight before source-hours-bounded slot5 repeat'}
if(!$text.Contains('PASS JOHN_SLOT5_BLOCKED_PLAYER realwalk48,7/samecareer')){throw 'Missing genuine slot5 blocked message/retained seed/return0/reentry assertions'}
foreach($name in @('slot5-blocked58-texture.png','slot5-blocked58-return-texture.png','slot5-overnight-nextday-texture.png')){$path=Join-Path $folder $name;if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh $path"}}
foreach($name in @('ordinary-greeting11-visible.png','ordinary-menu0f-visible.png','ordinary-pointer-notice-visible.png')){$path=Join-Path $folder $name;if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh $path"}}
if(!$text.Contains('PASS JOHN_OPERATION_MENU_PLAYER')-or!$text.Contains('PASS JOHN_OPERATION_QUIT_CANCEL_PLAYER')-or!$text.Contains('PASS JOHN_SYSTEM_MENU_PLAYER')-or!$text.Contains('PASS JOHN_SYSTEM_EXIT_PLAYER originalright4->MENU14row3->confirmed')-or!$text.Contains('JOHN_USER_QUIT confirmed')){throw 'Missing modal/cancel/confirmed production exit path'}
if(!$text.Contains('PASS JOHN_CITY_INPUT_PLAYER F1-F4/literal-minus-plus-aliases/Enter-outside-refusal/Enter-hover-shared-border/ordered-hit/modal/no-cross-tag/retainedDS+texture+RNG')){throw 'Missing source city input/ordered hover/no cross-tag/full state assertions'}
if(!$text.Contains('PASS JOHN_OPERATION_NOTICE_PLAYER')){throw 'Missing visible pending-operation notice/input isolation/state invariance assertion'}
if(!$text.Contains('PASS JOHN_OPERATION_RIGHT_CANCEL_PLAYER fourmenus-threepositions/82-Esc/middle-invalid-leftoutside-refusal/MENU14-parent-city/full65536DS-307200texture-RNG-position/no-business')){throw 'Missing actual right-button modal cancel and exact restoration assertions'}
if(!$text.Contains('PASS JOHN_OPERATION_F10_CANCEL_PLAYER nestedNo-Esc-F10/MENU14-parent-city/standalone-no-stale-parent/full65536DS-307200texture-RNG-position')){throw 'Missing F10 and Esc nested-parent restoration and stale-provenance assertions'}
foreach($name in @('operation-notice-before.png','operation-notice-visible.png','protagonist-information-texture.png')){$path=Join-Path $folder $name;if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh $path"}}
foreach($part in @('market','price','offer-zero','offer-three','offer35','accepted0a','table','quantity-zero','quantity-one','committed')){$path=Join-Path $folder ('buy-negotiated-'+$part+'-texture.png');if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh $path"}}
foreach($id in 128..131){$path=Join-Path $folder ('event11-{0:x2}-texture.png' -f $id);if(!(Test-Path $path)-or(Get-Item $path).LastWriteTimeUtc-lt$start){throw "Missing fresh $path"}}
$text -split "`n"|Where-Object {$_ -match 'JOHN_EVENT09_TEXTURE|JOHN_EVENT09_SCREEN|JOHN_EVENT09_C4|JOHN_EVENT10_TEXTURE|JOHN_EVENT11_TEXTURE|JOHN_NORMAL_TRADE_PLAYER|JOHN_PORT_BLOCK_PLAYER|JOHN_BUY_INTRO_PLAYER|JOHN_NORMAL_PURCHASE_PLAYER|JOHN_PURCHASE_REVISIT_PLAYER|JOHN_ZERO_OFFER_PLAYER|JOHN_NEGOTIATED_PURCHASE_PLAYER|JOHN_IDLE_PLAYER|JOHN_SYSTEM_MENU_PLAYER|JOHN_SYSTEM_EXIT_PLAYER|JOHN_OPERATION_MENU_PLAYER|JOHN_OPERATION_QUIT_CANCEL_PLAYER|JOHN_OPERATION_NOTICE_PLAYER|JOHN_OPERATION_RIGHT_CANCEL_PLAYER|JOHN_OPERATION_F10_CANCEL_PLAYER|JOHN_PROTAGONIST_INFORMATION_PLAYER|JOHN_USER_QUIT'}|Write-Output
Write-Output 'PASS independent texture-layer Player only; screen result remains separate; no full-screen gate weakened'
