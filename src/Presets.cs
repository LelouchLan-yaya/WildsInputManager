using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;

public sealed partial class Manager {
    // A preset contains only the current scope's buttons. Whole profiles,
    // preferences and turn overrides are deliberately outside this format.
    public sealed class ButtonSlot{
        public string name{get;set;}
        public Dictionary<string,string> map{get;set;}
    }
    readonly ButtonSlot[] slots=new ButtonSlot[2];
    readonly Layout[] templates=new Layout[2];
    string slotGroup;
    string SlotGroup{get{return appIds[edition]+"-"+IconType(data.style);}}
    string SlotPath(int n){return Path.Combine(home,"Presets",SlotGroup+"-"+n+".slot");}
    string SlotName(int n){return String.IsNullOrWhiteSpace(slots[n].name)?T(n==0?"stockPreset":"newPreset"):slots[n].name;}
    static Layout NewButtons(int style){
        var result=Preset("CREATE");
        if(!HasTouch(style))ConvertButtons(result);
        result.style=style;return result;
    }
    static bool MatchButtons(Layout a,Layout b,int scope){
        return RealActions().Where(Writable).All(i=>Effective(a,i,scope)==Effective(b,i));
    }
    ButtonSlot ReadSlot(int n){
        string path=SlotPath(n);
        try{
            if(File.Exists(path)&&new FileInfo(path).Length<32768){
                var slot=json.Deserialize<ButtonSlot>(File.ReadAllText(path,Encoding.UTF8));
                if(slot!=null&&(slot.name==null||slot.name.Length<=36)&&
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
            name=name==T(n==0?"stockPreset":"newPreset")?null:name,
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
            next.comboBuffer=data.comboBuffer;next.comboMs=data.comboMs;next.diveGrace=data.diveGrace;next.diveMs=data.diveMs;
            next.routes=data.routes;next.turns=data.turns;next.learnTurns=data.learnTurns;
            if(next.weapons!=null&&next.weapons.Count>0){
                next.schema=2;if(next.actions==null)next.actions=new Dictionary<string,string>();
            }
            data=next;
        }else foreach(int i in RealActions().Where(Writable))Assign(data,i,Effective(plan,i),weapon);
        UpdateView("changed");
    }
    string NewHint(){
        var plan=NewButtons(data.style);
        return T("newIdea")+"\n"+T("combo")+" "+KeyText(Label("R1")+" + "+Label("L1"))+"    "+
            T("wheel")+" "+KeyLabel(Effective(plan,14))+"    "+T("map")+" "+KeyLabel(Effective(plan,34))+
            (HasTouch(data.style)?"":"\n"+T("wheelRisk"));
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
