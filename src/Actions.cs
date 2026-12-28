using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using WildsUI;

public sealed partial class Manager {
    static readonly string[] key="N E W S R1 L1 R2 L2 L3 R3 UP DOWN LEFT RIGHT".Split(' ');
    static readonly string[] actionIds="ATTACK_00 ATTACK_01 ATTACK_SP ATTACK_SP_B WEAPON_ON WEAPON_SP_ON WEAPON_OFF DODGE SIT DASH DASH_TOGGLE CAMERA_RESET CAMERA_LOCK_CHANGE CAMERA_HUNT_SKIP ITEM_SLIDER_OPEN CLIMB_WALL_FALL CLIMB_WALL_JUMP INTERACT_ACTION_START AIM POP FACILITY POP_CHANGE_SELECT POP_CHANGE_SELECT_R UI_DECIDE UI_CANCEL SLINGER_SHOOT CATCH_SLINGER_SHOOT EX_FIELD_CATCH_SHOOT WP_ON_SLINGER_SHOOT WP_ON_ACTIVE_SKILL PC_WP_ON_ACTIVE_SKILL ITEM ACTION_CANCEL FISHING_ACTION MAP_CHANGE BT_RIDE_ENDURE BT_RIDE_CANCEL BT_RIDE_ATTACK_S BT_RIDE_ATTACK_L BT_RIDE_ATTACK_WP PT_CALL PT_CALL_KEEP WEAPON_CHANGE ACCESS_ITEM_BAG PT_SPEED_UP PT_TOGGLE_DASH PT_MAX_SPEED PT_SPEED_DOWN PT_MANUAL_CALL PT_GLIDE PT_DISMOUNT EX_FIELD_U EX_FIELD_D CHAIR_EMOTE_UP CHAIR_EMOTE_DOWN CHAIR_EMOTE_LEFT CHAIR_EMOTE_RIGHT CHAIR_EMOTE_ADD_1 CHAIR_EMOTE_ADD_2 CHAIR_EMOTE_CANCEL CHAIR_EMOTE_STAND MUSICAL_EMOTE_00 MUSICAL_EMOTE_01 MUSICAL_EMOTE_02 MUSICAL_EMOTE_03 MUSICAL_EMOTE_CANCEL DUMMY_MOVE DUMMY_CAMERA MOVE_FRONT MOVE_BACK MOVE_LEFT MOVE_RIGHT CAMERA_UP CAMERA_DOWN CAMERA_LEFT CAMERA_RIGHT COMBINATION PT_GLIDE_JUMP BOOST_WEAPON_OFF BOOST_WEAPON_OFF_DASH BOOST_ONOFF_L BOOST_ONOFF_R BOOST_TRIGGER PC_BOOST_ACTION EX_LOBBY512_DODGE SWIM_DASH STORY_SKIP".Split(' ');
    static readonly string[] native="N E R2 R1 N R2 W S S R1 L3 L1 R3 BOTH L1 S E E L2 E S L2 R2 S E R2 E R1 L3 R2 NONE W S R2 BOTH R2 W E N R1 UP E RIGHT LEFT R1 L3 R1 R2 DOWN R2 S R1 R2 UP DOWN LEFT RIGHT N W S E N E W R1 S LU RS LU LD LL LR UP DOWN LEFT RIGHT NONE E R1 R1 L3 R3 R1 NONE S R1 R3".Split(' ');
    static readonly string[] physical=key.Concat("CREATE TOUCH LU LD LL LR".Split(' ')).ToArray();
    static readonly string[] routeKeys=physical.Take(16).ToArray();
    static readonly string[] pairKeys=physical.Concat(new[]{"BOTH"}).ToArray();
    static readonly int[] legacy={0,1,2,3,4,5,6,7,8,9,10,11,12,14,18,25,28,29,31,35,37,38,39,44,45,46,47,50};
    static readonly int[] weaponOrder={0,3,1,2,4,5,6,7,8,9,10,13,12,11};
    // Stable editor indices. 76 is an independent shortcut editor.
    // The Lua side resolves the actual per-edition enum by action name.
    static int RowCount{get{return edition==1?87:77;}}
    static IEnumerable<int> RealActions(){return Enumerable.Range(0,RowCount).Where(i=>i!=76);}
    static int EditorIndex(int pad){
        if(edition==0||pad<51)return pad;
        if(pad==51)return 77;
        if(pad<=53)return pad-1;
        if(pad<=62)return pad+24;
        return pad-10;
    }
    static bool Writable(int i){return i>=0&&i<RowCount&&i!=76&&i!=30&&i!=66&&i!=67&&i!=83;}
    static readonly string[] optionalKeys=physical.Concat(new[]{"NONE"}).ToArray();
    static string[] Choices(int i){
        if(native[i]=="BOTH")return pairKeys;
        return i==14||i==23||i==24?physical:optionalKeys;
    }
    static bool SplitDash(Layout plan,int w){
        var k=Effective(plan,7,w);
        return plan.tapDash&&k==Effective(plan,9,w)&&routeKeys.Contains(k);
    }
    static string Wp(int i){return "wp"+weaponOrder[i].ToString("D2",System.Globalization.CultureInfo.InvariantCulture);}
    static bool ValidActions(Dictionary<string,string> a){
        return a!=null&&a.All(x=>{int i=Array.IndexOf(actionIds,x.Key);return Writable(i)&&Choices(i).Contains(x.Value);});
    }
    static bool ValidExtras(Layout l){
        if(l.schema==1)return (l.actions==null||l.actions.Count==0)&&(l.weapons==null||l.weapons.Count==0);
        return l.schema==2&&ValidActions(l.actions)&&l.weapons!=null&&l.weapons.All(x=>Enumerable.Range(0,14).Any(i=>Wp(i)==x.Key)&&ValidActions(x.Value));
    }
    static string BaseKey(Layout l,int id){
        if(l.share&&id==14)return "CREATE";
        if(l.share&&id==34)return "TOUCH";
        return legacy.Contains(id)?l.bindings[native[id]]:native[id];
    }
    static string Effective(Layout l,int id,int scope=-1){
        string k;Dictionary<string,string> w;
        if(scope>=0&&l.weapons!=null&&l.weapons.TryGetValue(Wp(scope),out w)&&w.TryGetValue(actionIds[id],out k))return k;
        if(l.actions!=null&&l.actions.TryGetValue(actionIds[id],out k))return k;
        return BaseKey(l,id);
    }
    static void Assign(Layout l,int id,string button,int scope){
        if(!Writable(id)||!Choices(id).Contains(button))throw new IOException(T("invalid"));
        if(l.actions==null)l.actions=new Dictionary<string,string>();
        if(l.weapons==null)l.weapons=new Dictionary<string,Dictionary<string,string>>();
        l.schema=2;
        if(scope<0){
            if(button==BaseKey(l,id))l.actions.Remove(actionIds[id]);else l.actions[actionIds[id]]=button;
        }else{
            string slot=Wp(scope);
            if(!l.weapons.ContainsKey(slot))l.weapons[slot]=new Dictionary<string,string>();
            if(button==Effective(l,id))l.weapons[slot].Remove(actionIds[id]);else l.weapons[slot][actionIds[id]]=button;
            if(l.weapons[slot].Count==0)l.weapons.Remove(slot);
        }
        if(l.actions.Count==0&&l.weapons.Count==0)l.schema=1;
    }
    int weapon=-1;
    string KeyLabel(string b){
        switch(b){
            case "BOTH":return auxNames[data.style]+(HasTouch(data.style)?" / "+T("pad"):"");
            case "TOUCH":return T("pad");
            case "CREATE":return auxNames[data.style];
            case "NONE":return T("unbound");
            case "RS":return "R";
            case "LU":return "L ↑";case "LD":return "L ↓";case "LL":return "L ←";case "LR":return "L →";
            default:return ExtraCode(b)?ExtraLabel(b):Label(b);
        }
    }
    static string NameOf(int i){return i>=77?T("asc"+(i-77)):BaseNames()[i];}
    static string[] BaseNames(){
        string[] a={T("attack")+" 1",T("attack")+" 2",T("guard"),T("strike"),T("draw"),T("n1"),T("sheathe"),
          T("evade"),T("crouch"),T("dash"),T("toggle"),T("camera"),T("target"),T("n2"),T("wheel"),
          T("n3"),T("n4"),T("n5"),Pair("focus","aim"),T("n6"),T("n7"),T("n8")+" 1",T("n8")+" 2",
          T("grouped")+" · "+T("n9"),T("grouped")+" · "+T("n10"),T("n11"),T("n12"),T("n13"),T("combat")+" · "+T("n11"),
          T("combat")+" · "+T("n14"),"PC · "+T("readonly"),T("item"),T("cancelAction"),T("n15"),T("map"),
          T("n16"),T("n17"),T("n18"),T("n19"),T("n20"),T("n21"),T("n22"),T("n23"),T("n24"),T("n25"),
          T("toggle"),T("n26"),T("n27"),T("n28"),T("n29"),T("dismount"),T("n30")+" ↑",T("n30")+" ↓",
          T("n31")+" ↑",T("n31")+" ↓",T("n31")+" ←",T("n31")+" →",T("n31")+" 1",T("n31")+" 2",
          T("n31")+" · "+T("n10"),T("n32"),T("n33")+" 1",T("n33")+" 2",T("n33")+" 3",T("n33")+" 4",
          T("n33")+" · "+T("n10"),T("n34")+" · "+T("readonly"),T("n35")+" · "+T("readonly"),
          T("n34")+" ↑",T("n34")+" ↓",T("n34")+" ←",T("n34")+" →",T("n35")+" ↑",T("n35")+" ↓",T("n35")+" ←",T("n35")+" →",T("combo")};
        for(int i=35;i<=50;i++)a[i]=T(i<=39?"mount":"pet")+" · "+a[i];
        return a;
    }
    string[] names;
    // Panels are local to one edition, language and device. Keep inactive
    // controls collapsed. An edit invalidates other pages lazily on navigation.
    sealed class BindingPage {
        public readonly List<Border> rows=new List<Border>();
        public FrameworkElement surface;
        public ScrollViewer viewport;
        public readonly Dictionary<int,ComboBox> entries=new Dictionary<int,ComboBox>();
        public readonly Dictionary<int,GameLabel> dots=new Dictionary<int,GameLabel>();
        public Button shortcut,alignBoost;
        public long revision=-1;
    }
    readonly Dictionary<string,BindingPage> pages=new Dictionary<string,BindingPage>();
    readonly Grid rowHost=new Grid();
    long bindingRevision;
    List<Border> rows;
    BindingPage visiblePage;
    Dictionary<int,ComboBox> entries;
    Dictionary<int,GameLabel> dots;
    Button shortcut;
    Button selectWeapon,conflict;
    readonly List<string> problems=new List<string>();
    readonly List<int[]> conditional=new List<int[]>();
    readonly Dictionary<int,List<string>> sharedNotes=new Dictionary<int,List<string>>();
    readonly Dictionary<int,List<string>> issues=new Dictionary<int,List<string>>();
    // Contexts of simultaneous input. Native aliases remain valid. Cross-context
    // sharing is shown in the tooltip, not treated as a blocking error.
    static readonly int[][] contexts={
        new[]{0,1,2,7,9,10,11,12,14,18,31,34,40,42,43,48,68,69,70,71},
        new[]{4,5,6,7,9,10,11,12,14,18,31,34},new[]{0,1,2,3,7,11,12,14,18,25,28,29},
        new[]{8,9,10,14,18,31,34},new[]{15,16},new[]{17,19,20,21,22},new[]{23,24},new[]{25,26,27},
        new[]{35,36,37,38,39},new[]{44,45,46,47,49,50,31,14,34,42,43},new[]{40,41,42,43,48,14,34},
        new[]{51,52},new[]{53,54,55,56,57,58,59,60},new[]{61,62,63,64,65},new[]{72,73,74,75}
    };
    static readonly int[][] betaContexts={
        new[]{77,50,49,31,14},new[]{78,0,1,2,7,18,31},new[]{79,9,7,18,31},
        new[]{80,81,82,7,18,31,0,1,2},new[]{84,14,34},new[]{85,14,34}
    };
    static bool Overlap(string a,string b){
        if(a=="NONE"||b=="NONE")return false;
        return a==b||a=="BOTH"&&(b=="CREATE"||b=="TOUCH")||b=="BOTH"&&(a=="CREATE"||a=="TOUCH");
    }
    enum Usage{None,Native,Separate,Conditional,Conflict}
    static bool BoostAction(int i){return i>=78&&i<=82;}
    static Usage CompareUsage(int a,int b,string keyA,string keyB){
        if(a==b||!Writable(a)||!Writable(b)||!Overlap(keyA,keyB))return Usage.None;
        // Compare original physical sources before considering the new buttons.
        // A native pair stays a pair even when moved to another key together.
        if(Overlap(native[a],native[b]))return Usage.Native;
        bool together=contexts.Any(set=>set.Contains(a)&&set.Contains(b));
        if(edition==1)together|=betaContexts.Any(set=>set.Contains(a)&&set.Contains(b));
        if(!together)return Usage.Separate;
        // The PAD table does not say which Boost state, hold or chord is active.
        if(edition==1&&BoostAction(a)!=BoostAction(b))return Usage.Conditional;
        return Usage.Conflict;
    }
    string BindingDetail(int a,int b,string[] current){
        Func<int,string> line=i=>names[i]+"  ·  "+KeyLabel(native[i])+(native[i]==current[i]?"":" → "+KeyLabel(current[i]));
        return line(a)+"\n"+line(b);
    }
    static bool WheelMayBlock(string key){
        return new[]{"N","S","W","E","UP","DOWN","LEFT","RIGHT"}.Contains(key);
    }
    string WheelWarning(string key){return T("wheelRisk").Replace("{0}",KeyLabel(key));}
    void DetectProblems(int scope,List<string> output,bool mark,Layout draft=null,List<int> practiceConflicts=null){
        var plan=draft??data;
        var current=Enumerable.Range(0,RowCount).Select(i=>i==76?"NONE":Effective(plan,i,scope)).ToArray();
        if(mark){conditional.Clear();sharedNotes.Clear();}
        Action<Dictionary<int,List<string>>,int,string> flag=(map,i,n)=>{
            if(!mark)return;
            if(!map.ContainsKey(i))map[i]=new List<string>();
            if(!map[i].Contains(n))map[i].Add(n);
        };
        var ids=RealActions().Where(Writable).ToArray();
        foreach(int a in ids)foreach(int b in ids){
            if(a>=b||(a==14&&b==34&&SharesWheelKey(plan.wheelMode)))continue;
            if((a==7||a==8)&&b==9&&SplitDash(plan,scope))continue;
            var kind=CompareUsage(a,b,current[a],current[b]);
            if(kind==Usage.None)continue;
            // The same follow-up key cannot distinguish Morph Slash and
            // Activate Boost on the Charge Blade guard guide. Keep other
            // Boost states advisory. Respect a weapon-specific correction.
            bool guard=edition==1&&a==0&&b==82&&(scope==9||scope<0&&
                Effective(plan,a,9)==current[a]&&Effective(plan,b,9)==current[b]);
            if(guard)kind=Usage.Conflict;
            if(kind==Usage.Conflict){
                if(practiceConflicts!=null&&a==0)practiceConflicts.Add(b);
                string detail=BindingDetail(a,b,current);
                if(guard)detail=ScopeName(9)+"   ·   "+KeyLabel(Effective(plan,2,9))+" + "+KeyLabel(current[0])+"\n"+detail;
                output.Add(detail);flag(issues,a,detail);flag(issues,b,detail);
            }else if(mark){
                string note=T(kind==Usage.Native?"nativePair":kind==Usage.Conditional?"sameButton":"shareKey");
                flag(sharedNotes,a,note+"  ·  "+names[b]);
                flag(sharedNotes,b,note+"  ·  "+names[a]);
                if(kind==Usage.Conditional)conditional.Add(new[]{a,b});
            }
        }
        output.AddRange(BarConflicts(plan.itemBar,plan,scope));
        if(WheelMayBlock(current[14])){
            string note=KeyLabel(current[14])+"   "+T("wheel")+"  /  "+T("native");
            note+="\n"+WheelWarning(current[14]);
            output.Add(note);flag(issues,14,note);
        }
    }
    bool ApproveChanges(){
        if(!data.enabled)return true;
        var all=new List<string>();
        for(int i=-1;i<14;i++){
            if(i>=0&&(data.weapons==null||!data.weapons.ContainsKey(Wp(i))))continue;
            var check=new List<string>();DetectProblems(i,check,false);
            if(check.Count>0)all.Add(ScopeName(i)+"\n"+String.Join("\n",check));
        }
        RouteWarnings(all);
        return all.Count==0||ConflictWindow(all,true);
    }
    FrameworkElement SharedBindings(){
        var panel=new StackPanel{Margin=new Thickness(0,8,12,3)};
        var help=new TextBlock{Text=T("conditionalHint"),FontSize=17,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4,0,4,12)};
        help.SetResourceReference(TextBlock.ForegroundProperty,"Title");panel.Children.Add(help);
        Action<string,string,string,bool> line=(name,old,now,title)=>{
            var bar=new DockPanel{Margin=new Thickness(6,4,6,4)};
            foreach(string val in new[]{now,old}){
                var cap=Tone(val,title?16:19,title?"Title":bar.Children.Count==0?"Glow":"Rim");
                cap.Width=119;cap.TextAlignment=TextAlignment.Center;
                if(!title)cap.FlowDirection=FlowDirection.LeftToRight;
                Right(bar,cap);
            }
            bar.Children.Add(Tone(name,title?16:18,title?"Title":"Rim"));panel.Children.Add(bar);
        };
        line(T("action"),T("original"),T("button"),true);
        foreach(int[] pair in conditional){
            var sep=new Border{Height=1,Margin=new Thickness(0,4,0,4)};sep.SetResourceReference(Border.BackgroundProperty,"Line");panel.Children.Add(sep);
            foreach(int id in pair)line(names[id],KeyLabel(native[id]),KeyLabel(Effective(data,id,weapon)),false);
        }
        return panel;
    }
    bool ConflictWindow(IEnumerable<string> list,bool saving,bool reportOnly=false){
        string heading=T(!saving&&!reportOnly&&problems.Count==0?"sameButton":"detected");
        var dialog=new Window{Owner=this,Title=heading,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=585,
            MaxHeight=Math.Min(560,SystemParameters.WorkArea.Height),SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,
            UseLayoutRounding=true,SnapsToDevicePixels=true,ShowInTaskbar=false,Language=Language,FontFamily=FontFamily,FlowDirection=FlowDirection,Background=(Brush)Resources["Solid"],Resources=Resources};
        var p=new DockPanel{Margin=new Thickness(24)};
        DockTop(p,Text(heading,22,!saving&&!reportOnly&&problems.Count==0?"#A8D6F6":"#FFDA86"));DockTop(p,Filigree());
        var buttons=Line();buttons.Margin=new Thickness(0,16,0,0);
        if(saving)buttons.Children.Add(Btn("keep",()=>dialog.DialogResult=true,true,false));
        var cancel=Btn(saving?"cancel":"close",()=>dialog.DialogResult=false,false,false);cancel.IsCancel=true;buttons.Children.Add(cancel);Bottom(p,buttons);
        var lines=new StackPanel();
        foreach(string s in list){var text=Text(s,17,"#FFFCF3");text.Margin=new Thickness(0,6,12,3);lines.Children.Add(text);}
        if(!saving&&!reportOnly&&conditional.Count>0){
            if(problems.Count>0)lines.Children.Add(Tone(T("sameButton"),19,"Title"));
            lines.Children.Add(SharedBindings());
        }
        p.Children.Add(ScrollingList(lines));dialog.Content=Frame(p,true);return dialog.ShowDialog()==true;
    }
    string ScopeName(int i){return i<0?T("common"):T("w"+i);}
    void BuildList(bool navigating=false){
        if(!navigating)bindingRevision++;
        MarkTab();
        BindingPage target;
        bool create=!pages.TryGetValue(page,out target);
        if(create)pages.Add(page,target=new BindingPage());
        if(visiblePage!=null&&visiblePage!=target)visiblePage.surface.Visibility=Visibility.Collapsed;
        visiblePage=target;
        rows=target.rows;entries=target.entries;dots=target.dots;
        shortcut=target.shortcut;
        if(create){
            foreach(string group in page=="all"?CatalogGroups():new[]{page}){
                if(page=="all")GroupBand(group);
                foreach(int id in SectionIds(group)){
                    if(group=="combat"&&id==4)GroupBand("sheathGroup");
                    if(id==80){MakeBoostChord();continue;}
                    if(id==81)continue;
                    MakeAction(id,group);
                    if(id==82&&page=="boost")AddBoostAlignment(target);
                }
            }
            target.shortcut=shortcut;
            if(page=="all"){
                var catalog=LongList(out target.viewport);
                catalog.ItemsSource=rows;
                target.surface=catalog;
            }else{
                var stack=new StackPanel();
                foreach(var row in rows)stack.Children.Add(row);
                target.surface=target.viewport=ScrollingList(stack);
            }
            var view=target.viewport;
            view.SizeChanged+=(s,e)=>{if(view==rowViewport){FitRows();AlignRows();}};
            view.Loaded+=(s,e)=>{if(view==rowViewport){FitRows();AlignRows();}};
            view.ScrollChanged+=(s,e)=>{if(view==rowViewport)AlignRows();};
            rowHost.Children.Add(target.surface);
        }
        rowViewport=target.viewport;
        target.surface.Visibility=Visibility.Visible;
        AlignRows();
        if(rowViewport.VerticalOffset>0)rowViewport.ScrollToTop();
        FitRows();
        if(target.revision!=bindingRevision)RefreshActions(false);
    }
    static FontFamily LegendFace(){
        // Keep Latin key legends consistent. Prefer the locale UI face over
        // system-wide substitutions for non-Latin glyphs on the same key.
        return new FontFamily("Segoe UI, Segoe UI Symbol, "+Typeface(locale).Source);
    }
    ComboBox Picker(int i){
        var options=VisibleChoices(i);
        var box=new ComboBox{Width=186,Height=34,FontSize=18,FontWeight=FontWeights.SemiBold,FontFamily=LegendFace(),
            HorizontalContentAlignment=HorizontalAlignment.Center,FlowDirection=FlowDirection.LeftToRight,
            MaxDropDownHeight=385,ItemsSource=options.Select(b=>ChoiceName(b,false)).ToArray()};
        box.SetResourceReference(ComboBox.ForegroundProperty,"Glow");
        entries[i]=box;
        box.PreviewMouseWheel+=(s,e)=>{if(!box.IsDropDownOpen)e.Handled=true;};
        box.SelectionChanged+=(s,e)=>{
            if(locked||box.SelectedIndex<0||(!entries.ContainsKey(i)||entries[i]!=box))return;
            string choice=options[box.SelectedIndex];
            if(choice==Effective(data,i,weapon))return;
            RebindOne(i,choice);
        };
        Shine(box);return box;
    }
    string BoostChord(){
        return KeyText(KeyLabel(Effective(data,80,weapon))+" + "+KeyLabel(Effective(data,81,weapon)));
    }
    bool OfferBoostAlignment(){
        if(edition!=1||Effective(data,82,weapon)!="R1"||Effective(data,0,weapon)!="R1")return false;
        string suggested=Effective(data,3,weapon);
        return suggested!="NONE"&&suggested!="R1"&&suggested==Effective(data,9,weapon)&&VisibleChoices(82).Contains(suggested);
    }
    void AddBoostAlignment(BindingPage target){
        var button=SmallButton("asc5",()=>{
            if(visiblePage==target&&OfferBoostAlignment())RebindOne(82,Effective(data,3,weapon));
        },true);
        button.Name="AlignBoost";target.alignBoost=button;
        rows.Add(new Border{Tag="alignBoost",Child=button,Margin=new Thickness(28,1,8,4)});
    }
    void MakeBoostChord(){
        // One native chord, two independently editable physical components.
        var line=new DockPanel{Margin=new Thickness(9,0,7,0)};
        var row=new Border{Child=line,BorderThickness=new Thickness(0,0,0,1),MinHeight=39,Tag=80};
        row.SetResourceReference(Border.BorderBrushProperty,"Line");rows.Add(row);
        var right=Line();right.Width=186;right.FlowDirection=FlowDirection.LeftToRight;
        var first=Picker(80);var second=Picker(81);first.Width=second.Width=82;
        var plus=Tone("+",17,"Title");plus.TextAlignment=TextAlignment.Center;plus.Width=22;
        right.Children.Add(first);right.Children.Add(plus);right.Children.Add(second);Right(line,right);
        var orig=Text(KeyLabel(native[80])+" + "+KeyLabel(native[81]),16,"#FFFFFF",true);
        orig.TextAlignment=TextAlignment.Center;orig.FlowDirection=FlowDirection.LeftToRight;
        orig.FontFamily=LegendFace();orig.FitWidth=true;orig.TextWrapping=TextWrapping.NoWrap;
        var center=new Grid{Width=130};center.Children.Add(new KeyCap(orig,119));Right(line,center);
        var dot=Text("◇",16,"#DBBF78",true);dot.Width=25;dots[80]=dots[81]=dot;line.Children.Add(dot);
        var title=Text(T("boostOn")+"  ·  "+T("pressBoth"),17,"#FFFFFF");
        title.Margin=new Thickness(0,3,3,3);line.Children.Add(title);
        row.MouseEnter+=(s,e)=>row.Background=Grad(blue?"#703D739D":"#6E90872B","#171F2312",0);
        row.MouseLeave+=(s,e)=>PaintRow(row,80);
    }
    bool ActionIssue(int id){return issues.ContainsKey(id)||id==80&&issues.ContainsKey(81);}
    void MakeAction(int i,string group){
        var line=new DockPanel{Margin=new Thickness(9,0,7,0)};
        var row=new Border{Child=line,BorderThickness=new Thickness(0,0,0,1),MinHeight=39,Tag=i};
        row.SetResourceReference(Border.BorderBrushProperty,"Line");rows.Add(row);
        var right=Line();right.Width=186;
        if(i==76){
            shortcut=Btn("combo",OpenCombo,false,false);
            shortcut.Name="ComboShortcut";shortcut.Width=186;shortcut.MinHeight=34;
            shortcut.Margin=new Thickness(0);shortcut.Padding=new Thickness(5,1,5,2);
            shortcut.SetResourceReference(Button.ForegroundProperty,"Glow");
            shortcut.ToolTip=Tip(T("tip"));right.Children.Add(shortcut);
        }else if(Writable(i))right.Children.Add(Picker(i));
        else right.Children.Add(Text(T("readonly"),16,"#E4DAB4"));
        Right(line,right);
        string text=i==76?Label("N")+" + "+Label("E"):native[i]=="NONE"?"—":KeyLabel(native[i]);
        var orig=Text(text,text.Length>7?14:18,"#FFFFFF",true);orig.TextAlignment=TextAlignment.Center;orig.FlowDirection=FlowDirection.LeftToRight;
        orig.FontFamily=LegendFace();orig.TextWrapping=TextWrapping.NoWrap;orig.FitWidth=true;orig.Language=Language;
        FrameworkElement content=orig;
        if(i==76){
            var chord=Line();chord.HorizontalAlignment=HorizontalAlignment.Center;chord.FlowDirection=FlowDirection.LeftToRight;
            foreach(var symbol in new[]{Label("N"),"+",Label("E")}){
                var part=Text(symbol,18,"#FFFFFF",true);part.FontFamily=orig.FontFamily;
                part.TextWrapping=TextWrapping.NoWrap;part.TextAlignment=TextAlignment.Center;
                chord.Children.Add(part);
            }
            content=chord;
        }
        var cap=new KeyCap(content,text.Length>7?119:text.Length>3?87:46);
        if(i!=76&&native[i]=="BOTH"&&HasTouch(data.style)){
            orig.ToolTip=Tip(text);
            orig.Measure(new Size(double.PositiveInfinity,29));
            if(orig.DesiredSize.Width>cap.Width-8)orig.Text=ChoiceName("BOTH",true);
        }
        var center=new Grid{Width=130};center.Children.Add(cap);Right(line,center);
        var dot=Text("◇",16,"#DBBF78",true);dot.Width=25;dots[i]=dot;line.Children.Add(dot);
        var title=Text(RowLabel(i,group),18,"#FFFFFF");title.Margin=new Thickness(0,3,3,3);line.Children.Add(title);
        row.MouseEnter+=(s,e)=>row.Background=Grad(blue?"#703D739D":"#6E90872B","#171F2312",0);
        row.MouseLeave+=(s,e)=>PaintRow(row,i);
    }
    bool Changed(int i){return i==76?QuickRoute()!=null:Effective(data,i,weapon)!=native[i]||i==80&&Effective(data,81,weapon)!=native[81];}
    void PaintRow(Border row,int i){
        if(ActionIssue(i))row.Background=Grad("#634E210B","#31602A11",0);
        else if(Changed(i))row.SetResourceReference(Border.BackgroundProperty,"Row");
        else row.Background=ColorOf("#350A0B0D");
    }
    void ActionTip(FrameworkElement target,string content){
        var tip=target.ToolTip as ToolTip;
        var label=tip==null?null:tip.Content as GameLabel;
        if(label==null||label.Text!=content)target.ToolTip=Tip(content);
    }
    void RefreshActions(bool changed=true){
        if(changed)bindingRevision++;
        bool was=locked;locked=true;
        try{
            problems.Clear();issues.Clear();DetectProblems(weapon,problems,true);
            bool warn=problems.Count>0;
            conflict.Content=T(warn?"detected":"sameButton")+"  "+(warn?problems.Count:conditional.Count);
            conflict.Foreground=warn?ColorOf("#FFB979"):(Brush)Resources["Title"];
            conflict.Visibility=warn||conditional.Count>0?Visibility.Visible:Visibility.Collapsed;
            selectWeapon.Content=ScopeName(weapon);
            selectWeapon.Tag=weapon<0?null:WeaponImage(weapon);
            foreach(Border row in rows){
                if(row.Child==visiblePage.alignBoost&&visiblePage.alignBoost!=null){
                    row.Visibility=OfferBoostAlignment()?Visibility.Visible:Visibility.Collapsed;
                    if(row.Visibility==Visibility.Visible)visiblePage.alignBoost.Content=T("moveTo").Replace("{0}",names[82]).Replace("{1}",KeyLabel(Effective(data,3,weapon)));
                    continue;
                }
                if(!(row.Tag is int))continue;
                int id=(int)row.Tag;
                bool bad=ActionIssue(id);
                var dot=dots[id];
                string mark=bad?"!":Changed(id)?"◆":"◇";
                if(dot.Text!=mark){
                    dot.Text=mark;
                    dot.SetResourceReference(GameLabel.ForegroundProperty,bad?"Alert":mark=="◆"?"Glow":"Rim");
                    if(!row.IsMouseOver)PaintRow(row,id);
                }
                if(id==76){shortcut.Content=ShortcutCaption();ActionTip(shortcut,ComboHelp());continue;}
                if(entries.ContainsKey(id))SetPicker(entries[id],id);
                if(id==80){
                    SetPicker(entries[81],81);
                    var notes=new[]{80,81}.Where(issues.ContainsKey).SelectMany(n=>issues[n]).Distinct();
                    ActionTip(row,T("boostOn")+"   "+BoostChord()+"\n"+actionIds[80]+" + "+actionIds[81]+(bad?"\n"+String.Join("\n",notes):""));
                    continue;
                }
                string details=actionIds[id];
                if(sharedNotes.ContainsKey(id))details=String.Join("\n",sharedNotes[id])+"\n"+details;
                if(bad)details=T("detected")+"\n"+String.Join("\n",issues[id])+"\n"+details;
                if(weapon>=0&&Effective(data,id,weapon)==Effective(data,id))details=T("inherited")+"\n"+details;
                ActionTip(row,details);
            }
            pages[page].revision=bindingRevision;
        }finally{locked=was;}
    }
    void SetPicker(ComboBox box,int i){
        string current=Effective(data,i,weapon);
        int index=Array.IndexOf(VisibleChoices(i),ViewBinding(i,current));
        if(box.SelectedIndex!=index)box.SelectedIndex=index;
        ActionTip(box,KeyLabel(current));
        double size=box.Width<100&&box.SelectedItem!=null&&box.SelectedItem.ToString().Length>4?14:18;
        if(box.FontSize!=size)box.FontSize=size;
    }
    static readonly BitmapSource atlas=Artwork("Weapons.png");
    static readonly BitmapSource[] icons=new BitmapSource[14];
    static BitmapSource WeaponImage(int i){
        if(icons[i]!=null)return icons[i];
        var icon=new CroppedBitmap(atlas,new Int32Rect(46*i,0,46,46));
        icon.Freeze();return icons[i]=icon;
    }
    void WeaponPanel(){
        var p=PanelBase("weapon");
        Action<int> choose=i=>{weapon=i;HidePanel();UpdateView(()=>T("weapon")+"  ·  "+ScopeName(i),false);};
        var common=Btn("common",()=>choose(-1),weapon<0,false);p.Children.Add(common);
        var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
        for(int j=0;j<14;j++){
            int id=j;
            var b=Btn("w"+j,()=>choose(id),j==weapon,false);b.SetResourceReference(Button.BorderBrushProperty,j==weapon?"Glow":"Line");b.Template=(ControlTemplate)Resources["WeaponAction"];
            b.Tag=WeaponImage(j);b.MinHeight=45;b.FontSize=17;b.Padding=new Thickness(9,3,9,3);
            if(data.weapons!=null&&data.weapons.ContainsKey(Wp(id)))b.SetResourceReference(Button.ForegroundProperty,"Glow");
            grid.Children.Add(b);
        }
        p.Children.Add(grid);
        var bar=new WrapPanel();
        if(weapon>=0)bar.Children.Add(Btn("inherited",()=>{if(data.weapons!=null)data.weapons.Remove(Wp(weapon));HidePanel();UpdateView("changed");},false,false));
        bar.Children.Add(Btn("close",HidePanel,false,false));p.Children.Add(bar);
        PanelFor(p,false,common);
    }
}
