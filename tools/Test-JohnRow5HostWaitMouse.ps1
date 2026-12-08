$ErrorActionPreference='Stop'
$hostSource=[IO.File]::ReadAllText('Assets/Scripts/OriginalJohnCityPlayer.cs')
$m=[regex]::Match($hostSource,'(?s)public bool OrdinaryWaitMouse\(int button\)\s*\{(.*?)if\(row3Visit')
if(!$m.Success){throw 'Missing exact host mouse guard and row5 dispatch prefix'}
$phase=[regex]::Match([IO.File]::ReadAllText('Assets/Scripts/JohnFacility1Row5Visit.cs'),'public enum Phase \{([^}]+)\}')
if(!$phase.Success){throw 'Missing actual row5 phases'}
$opening=[regex]::Match([IO.File]::ReadAllText('Assets/Scripts/JohnRow5OpeningVisit.cs'),'public enum Phase \{([^}]+)\}')
$round=[regex]::Match([IO.File]::ReadAllText('Assets/Scripts/JohnRow5BlackjackVisit.cs'),'public enum Phase \{([^}]+)\}')
$dice=[regex]::Match([IO.File]::ReadAllText('Assets/Scripts/JohnRow5DiceVisit.cs'),'public enum Phase \{([^}]+)\}')
if(!$opening.Success-or!$round.Success-or!$dice.Success){throw 'Missing real opening/blackjack/dice phases'}
$source=@'
using System;
public class JohnFacility1Row5Visit {public enum Phase { PHASES } public Phase Stage;public JohnRow5OpeningVisit OpeningOwner;}
public class JohnRow5OpeningVisit {public enum Phase { OPENING } public Phase Stage;public JohnRow5BlackjackVisit RoundOwner;public JohnRow5DiceVisit DiceOwner;}
public class JohnRow5BlackjackVisit {public enum Phase { ROUND } public Phase Stage;}
public class JohnRow5DiceVisit {public enum Phase { DICE } public Phase Stage;}
public class Row5HostMouseOracle {
 bool OrdinaryOpen=true,SystemMenuOpen,ParentMenuInputBlocked,OrdinaryNotice;
 JohnFacility1Row5Visit row5Visit=new JohnFacility1Row5Visit();int calls;
 bool OrdinaryKey(int key){if(key!=13)throw new Exception("ACK must route through existing key owner");calls++;return true;}
 public bool Mouse(int button){ PREFIX return false;}
 public static void Run(){int n=0;var h=new Row5HostMouseOracle();
 foreach(JohnFacility1Row5Visit.Phase phase in Enum.GetValues(typeof(JohnFacility1Row5Visit.Phase)))
 for(int op=-1;op<Enum.GetValues(typeof(JohnRow5OpeningVisit.Phase)).Length;op++)
 for(int game=0;game<2;game++)
 for(int round=-1;round<Enum.GetValues(game==0?typeof(JohnRow5BlackjackVisit.Phase):typeof(JohnRow5DiceVisit.Phase)).Length;round++)
 for(int mask=0;mask<16;mask++)for(int button=-1;button<4;button++){
  h.row5Visit.OpeningOwner=op<0?null:new JohnRow5OpeningVisit{Stage=(JohnRow5OpeningVisit.Phase)op,RoundOwner=game!=0||round<0?null:new JohnRow5BlackjackVisit{Stage=(JohnRow5BlackjackVisit.Phase)round},DiceOwner=game!=1||round<0?null:new JohnRow5DiceVisit{Stage=(JohnRow5DiceVisit.Phase)round}};
  h.row5Visit.Stage=phase;h.OrdinaryOpen=(mask&1)==0;h.SystemMenuOpen=(mask&2)!=0;h.ParentMenuInputBlocked=(mask&4)!=0;h.OrdinaryNotice=(mask&8)!=0;
  string name=round<0?"null":game==0?((JohnRow5BlackjackVisit.Phase)round).ToString():((JohnRow5DiceVisit.Phase)round).ToString();
  bool gameWait=game==0?(name=="ResultWait"||name=="PoorWait"||name=="CommentWait"):(name=="IntroWait"||name=="ResultWait"||name=="PoorWait"||name=="GainWait"||name=="LossWait");
  bool wait=phase.ToString()=="PoorWait"||phase.ToString()=="Opening"&&op>=0&&((JohnRow5OpeningVisit.Phase)op).ToString()=="Round"&&gameWait;
  int before=h.calls;bool want=mask==0&&(button==0||button==1)&&wait;
  if(h.Mouse(button)!=want||h.calls-before!=(want?1:0))throw new Exception("row5 mouse "+phase+" guard="+mask+" button="+button);n++;
 }
 Console.WriteLine("PASS exact extracted host row5 source490B poor-blackjack-dice mouse prefix/all-real-phases-nullowners16guards5buttons/no-fallthrough "+n+" cases; shim NOT physical OS input or other-game wait certification");}
}
'@
$source=$source.Replace('PHASES',$phase.Groups[1].Value).Replace('OPENING',$opening.Groups[1].Value).Replace('ROUND',$round.Groups[1].Value).Replace('DICE',$dice.Groups[1].Value).Replace('PREFIX',$m.Groups[1].Value)
Add-Type -TypeDefinition $source
[Row5HostMouseOracle]::Run()
