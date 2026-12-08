$ErrorActionPreference='Stop'
$source=Get-Content -Raw -Encoding UTF8 Assets/Scripts/OriginalFrontEnd.cs
$harness=@'
public static class NewGameRequestChecks
{
 static int checks;
 static void Check(bool value) {checks++;if(!value)throw new System.Exception("New game request assertion "+checks);}
 static void Reject(System.Action action) {bool rejected=false;try{action();}catch(System.ArgumentException){rejected=true;}Check(rejected);}
 public static int Run()
 {
  for(int slot=0;slot<Sea2.Prototype.OriginalFrontEnd.CharacterCount;slot++)
  {
   var original=Sea2.Prototype.OriginalFrontEnd.Character(slot);
   string name=original.Name.Simplified;
   byte[] before=new byte[7];for(int i=0;i<7;i++)before[i]=original.TemplateAttribute(i);
   var draft=new Sea2.Prototype.ManualNameEntry(name);
   Reject(()=>new Sea2.Prototype.NewGameRequest(slot,draft));
   draft.Given="\u6d4b\u8bd5";draft.Surname="\u8239\u957f";Check(draft.TryReview());
   Reject(()=>new Sea2.Prototype.NewGameRequest(slot,draft));
   // Changes after review must never enter the accepted immutable snapshot.
   draft.Given="\u53d8\u5316";draft.Surname="\u53d8\u5316";Check(draft.Confirm());
   var request=new Sea2.Prototype.NewGameRequest(slot,draft);
   Check(request.CharacterSlot==slot && request.GivenName=="\u6d4b\u8bd5" && request.Surname=="\u8239\u957f");
   Check(request.FullName=="\u6d4b\u8bd5"+Sea2.Prototype.OriginalFrontEnd.SimplifiedNameSeparator+"\u8239\u957f");
   Check(request.InitializationState==Sea2.Prototype.NewGameInitializationState.Uninitialized);
   draft.Given="\u518d\u6b21";draft.Cancel();Check(request.GivenName=="\u6d4b\u8bd5");
   Check(!draft.Confirm());Check(original.Name.Simplified==name);
   for(int i=0;i<7;i++)Check(original.TemplateAttribute(i)==before[i]);
   var cancelled=new Sea2.Prototype.ManualNameEntry(name);Check(cancelled.TryReview());cancelled.Cancel();
   Reject(()=>new Sea2.Prototype.NewGameRequest(slot,cancelled));
  }
  var accepted=new Sea2.Prototype.ManualNameEntry("\u7ea6\u7ff0"+Sea2.Prototype.OriginalFrontEnd.SimplifiedNameSeparator+"\u6cd5\u96f7\u5c14");
  Check(accepted.TryReview() && accepted.Confirm());
  var john=new Sea2.Prototype.NewGameRequest(0,accepted);
  Check(john.CharacterSlot==0 && john.FullName==accepted.FullName);
  Reject(()=>new Sea2.Prototype.NewGameRequest(-1,accepted));
  Reject(()=>new Sea2.Prototype.NewGameRequest(6,accepted));
  Reject(()=>new Sea2.Prototype.NewGameRequest(0,null));
  // Guard the boundary: runtime attributes, money, ship, map, time must not
  // accidentally become guessed defaults on this selection-only object.
  Check(typeof(Sea2.Prototype.NewGameRequest).GetFields().Length==3);
  Check(typeof(Sea2.Prototype.NewGameRequest).GetProperties().Length==2);
  return checks;
 }
}
'@
Add-Type -TypeDefinition ($source+$harness)
$count=[NewGameRequestChecks]::Run()
Write-Output "PASS NewGameRequest: $count assertions; six slots/reviewed immutable names/cancel/bounds/template unchanged; selection handoff NOT original initialization"
