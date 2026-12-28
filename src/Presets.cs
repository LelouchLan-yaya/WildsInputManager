using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;

public sealed partial class Manager {
    // Presets store buttons and the common wheel mode. Whole profiles,
    // preferences and turn overrides are deliberately outside this format.
    public sealed class ButtonSlot{
        public string name{get;set;}
        public string wheelMode{get;set;}
        public Dictionary<string,string> map{get;set;}
    }
    readonly ButtonSlot[] slots=new ButtonSlot[2];
    readonly Layout[] templates=new Layout[2];
    string slotGroup;
    string SlotGroup{get{return appIds[edition]+"-"+IconType(data.style);}}
    string SlotPath(int n){return Path.Combine(home,"Presets",SlotGroup+"-"+n+".slot");}
    string SlotName(int n){return String.IsNullOrWhiteSpace(slots[n].name)?T(n==0?"stockPreset":"examplePreset"):slots[n].name;}
    static Layout NewButtons(int style){
        // PS hunter actions rotate R1 -> L1 -> East -> North -> R1.
        // Keep scene-specific interactions and assists independent.
        var result=Preset("CREATE");
        result.style=style;
        result.wheelMode="toggle";
        result.schema=2;
        result.weapons=new Dictionary<string,Dictionary<string,string>>();
        result.actions=new Dictionary<string,string>{
            {"ATTACK_SP_B","L1"},{"DASH","L1"},{"ATTACK_01","N"},
            {"DODGE","S"},{"SIT","S"},{"BT_RIDE_CANCEL","S"},{"PT_DISMOUNT","S"},
            {"WEAPON_OFF","W"},{"CLIMB_WALL_FALL","W"},{"ITEM","W"}
        };
        // Ascendance has a separate Boost trigger in the action guide.
        // Leave both sheathed actions and the stick toggles independent.
        if(edition==1)Assign(result,82,Effective(result,3),-1);
        if(!HasTouch(style))ConvertButtons(result);
        return result;
    }
    static bool MatchButtons(Layout a,Layout b,int scope){
        return (scope>=0||a.wheelMode==b.wheelMode)&&RealActions().Where(Writable).All(i=>Effective(a,i,scope)==Effective(b,i));
    }
    ButtonSlot ReadSlot(int n){
        string path=SlotPath(n);
        try{
            if(File.Exists(path)&&new FileInfo(path).Length<32768){
                var slot=json.Deserialize<ButtonSlot>(File.ReadAllText(path,Encoding.UTF8));
                if(slot!=null&&(slot.wheelMode==null||WheelModes.Contains(slot.wheelMode))&&(slot.name==null||slot.name.Length<=36)&&
                    (slot.map==null||ValidActions(slot.map)&&slot.map.Count==RealActions().Count(Writable)&&
                      (HasTouch(data.style)||!slot.map.ContainsValue("TOUCH"))))return slot;
            }
        }catch(Exception){}
        return new ButtonSlot();
    }
    void LoadSlots(){
        if(slotGroup==SlotGroup)return;
        slotGroup=SlotGroup;
        for(int n=0;n<2;n++){
            var slot=slots[n]=ReadSlot(n);
            var plan=templates[n]=n==0?Preset(null):NewButtons(data.style);
            plan.style=data.style;
            if(slot.map!=null)plan.wheelMode=slot.wheelMode??"hold";
            if(slot.map!=null)foreach(int id in RealActions().Where(Writable))Assign(plan,id,slot.map[actionIds[id]],-1);
        }
    }
    void WriteSlot(int n,string name,bool capture,bool reset){
        LoadSlots();
        name=name.Trim();
        if(!reset&&(String.IsNullOrEmpty(name)||name.Length>36||name.Any(Char.IsControl)))throw new IOException(T("badName"));
        if(!reset&&String.Equals(name,SlotName(1-n),StringComparison.CurrentCultureIgnoreCase))throw new IOException(T("duplicateName"));
        string path=SlotPath(n);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var slot=reset?new ButtonSlot():new ButtonSlot{
            name=name==T(n==0?"stockPreset":"examplePreset")?null:name,
            wheelMode=capture?data.wheelMode:slots[n].wheelMode,
            map=capture?RealActions().Where(Writable).ToDictionary(i=>actionIds[i],i=>Effective(data,i,weapon)):slots[n].map};
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(tmp,json.Serialize(slot),new UTF8Encoding(false));
            if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
        slotGroup=null;UpdateView("tip",false);
    }
    void UseSlot(int n){
        LoadSlots();var plan=templates[n];
        if(MatchButtons(data,plan,weapon))return;
        if(weapon<0){
            var next=json.Deserialize<Layout>(json.Serialize(plan));
            next.weapons=data.weapons??next.weapons;next.enabled=data.enabled;
            next.holdAttack=data.holdAttack;next.holdItem=data.holdItem;next.holdGather=data.holdGather;
            next.tapDash=data.tapDash;next.dashMs=data.dashMs;
            next.comboBuffer=data.comboBuffer;next.comboMs=data.comboMs;next.diveTrace=data.diveTrace;next.comboTrace=data.comboTrace;next.diveGrace=data.diveGrace;next.diveMs=data.diveMs;next.wheelMs=data.wheelMs;next.mapHoldMs=data.mapHoldMs;
            next.itemBar=data.itemBar;next.routes=data.routes;next.turns=data.turns;next.learnTurns=data.learnTurns;
            if(next.weapons!=null&&next.weapons.Count>0){
                next.schema=2;if(next.actions==null)next.actions=new Dictionary<string,string>();
            }
            data=next;
        }else foreach(int i in RealActions().Where(Writable))Assign(data,i,Effective(plan,i),weapon);
        UpdateView("changed");
    }
    string ExampleHint(){
        LoadSlots();
        var plan=templates[1];
        string wheel=Effective(plan,14);
        return SlotName(1)+"   ·   "+T("combo")+" "+KeyText(KeyLabel(Effective(plan,0))+" + "+KeyLabel(Effective(plan,1)))+"\n"+
            T("wheel")+" "+KeyLabel(wheel)+" ("+WheelModeLabel(plan.wheelMode)+")"+"    "+T("n21")+" "+KeyLabel(Effective(plan,40))+"    "+T("map")+" "+KeyLabel(Effective(plan,34))+
            "\n"+T("dash")+" "+KeyLabel(Effective(plan,9))+"    "+T("n22")+" "+KeyLabel(Effective(plan,41))+
            (WheelMayBlock(wheel)?"\n"+WheelWarning(wheel):"");
    }
    void EditSlot(int n){
        LoadSlots();
        var p=PanelBase("presets");
        var info=Text(EditionLabel(edition)+"   ·   "+deviceNames[data.style]+"   ·   "+ScopeName(weapon),17,"#F2DBA2");
        p.Children.Add(info);
        var field=new TextBox{Text=SlotName(n),MaxLength=36,FontSize=19,Foreground=Brushes.White,
            Background=(Brush)Resources["Slot"],BorderBrush=(Brush)Resources["Rim"],Padding=new Thickness(9,6,9,6),Margin=new Thickness(0,12,0,12)};
        p.Children.Add(field);
        p.Children.Add(Text(T("tourPreset"),16,"#FFF8DE"));
        var error=Text("",15,"#FFAD7B");p.Children.Add(error);
        Action<bool,bool> write=(capture,reset)=>{
            try{WriteSlot(n,field.Text,capture,reset);HidePanel();UpdateView(()=>SlotName(n)+"   ·   "+T(reset?"resetSlot":capture?"putSlot":"rename"),false);}
            catch(Exception e){error.Text=e.Message;}
        };
        var bar=new WrapPanel{Margin=new Thickness(0,9,0,0)};
        bar.Children.Add(Btn("rename",()=>write(false,false),false,false));
        bar.Children.Add(Btn("putSlot",()=>write(true,false),true,false));
        bar.Children.Add(Btn("resetSlot",()=>write(false,true),false,false));
        var cancel=Btn("cancel",HidePanel,false,false);bar.Children.Add(cancel);p.Children.Add(bar);
        PanelFor(p,false,cancel,true);field.Focus();field.SelectAll();
    }
}
