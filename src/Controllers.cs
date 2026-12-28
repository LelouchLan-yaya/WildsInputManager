using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using WildsUI;
public sealed partial class Manager {
    // Existing layouts use 0=PS, 1=XInput and 2=Switch. The game numbers the
    // icon families in a different order. Never reinterpret old profile IDs.
    static readonly int[] byType={1,4,0,3,2};
    static readonly string[] deviceNames={"DualSense","Xbox One / Series","Switch Pro","DUALSHOCK 4","Xbox 360"};
    // SHARE is the player-facing legend on both PS controllers. CREATE is
    // still the physical-code token understood by existing profiles and Lua.
    const string PsShare="SHARE";
    static readonly string[] auxNames={PsShare,"View","−",PsShare,"Back"};
    static readonly string[] deviceHints={PsShare+"  ·  Options","View  ·  Menu","−  ·  +     L / R / ZL / ZR",PsShare+"  ·  Options","Back  ·  Start"};
    static readonly string[][] labels={
        "△ ○ □ × R1 L1 R2 L2 L3 R3 ↑ ↓ ← →".Split(' '),
        "Y B X A RB LB RT LT LS RS ↑ ↓ ← →".Split(' '),
        "X A Y B R L ZR ZL LS RS ↑ ↓ ← →".Split(' '),
        "△ ○ □ × R1 L1 R2 L2 L3 R3 ↑ ↓ ← →".Split(' '),
        "Y B X A RB LB RT LT LSB RSB ↑ ↓ ← →".Split(' ')
    };
    static bool HasTouch(int s){return s==0||s==3;}
    static int IconType(int s){return Array.IndexOf(byType,s)+1;}
    string ChoiceName(string code,bool compact){
        string text=KeyLabel(code);
        if(compact&&code=="TOUCH")return T("padShort");
        if(code=="BOTH"&&HasTouch(data.style)&&(compact||locale=="ru"||locale=="pl"))
            return PsShare+" / "+T("padShort");
        return text;
    }
    string[] VisibleChoices(int id){
        return HasTouch(data.style)?Choices(id):Choices(id).Where(k=>k!="TOUCH"&&(k!="CREATE"||native[id]!="BOTH")).ToArray();
    }
    string ViewBinding(int id,string code){
        return !HasTouch(data.style)&&native[id]=="BOTH"&&code=="CREATE"?"BOTH":code;
    }
    static bool UsesTouch(Route r){return r.input.Contains("TOUCH")||r.output.Contains("@TOUCH");}
    static bool NeedsConversion(Layout l){
        return (l.routes!=null&&l.routes.Any(r=>r.on&&UsesTouch(r))) || l.share || (l.actions!=null && l.actions.ContainsValue("TOUCH")) ||
            (l.weapons!=null && l.weapons.Values.Any(w=>w.ContainsValue("TOUCH")));
    }
    static void ConvertButtons(Layout l){
        if(l.routes!=null)foreach(var r in l.routes.Where(UsesTouch))r.on=false;
        // The wheel panel can assign SHARE and touchpad even on a stock base.
        // Convert that pair together. Preserve the legacy shoulder preset.
        bool oldExample=Effective(l,14)=="UP"&&Effective(l,40)=="CREATE"&&Effective(l,34)=="TOUCH";
        bool sharedMap=Effective(l,14)=="CREATE"&&Effective(l,34)=="TOUCH";
        if(oldExample||(sharedMap&&(!l.share||Effective(l,9)=="L1"&&Effective(l,1)=="N")))
            if(!SharesWheelKey(l.wheelMode))l.wheelMode="tapWheel";
        if(oldExample&&!l.share){Assign(l,14,"CREATE",-1);Assign(l,40,"UP",-1);}
        if(l.share){
            var plan=Preset(null);
            foreach(int id in RealActions().Where(Writable)){
                string code=Effective(l,id);
                if(oldExample&&id==14)code="CREATE";
                if(oldExample&&id==40)code="UP";
                if(id==14&&code=="CREATE"&&!SharesWheelKey(l.wheelMode))code="E"; // Legacy shoulder preset.
                if(code=="TOUCH")code=native[id]=="BOTH"?"BOTH":"CREATE";
                Assign(plan,id,code,-1);
            }
            l.bindings=plan.bindings;l.share=false;l.actions=plan.actions;l.schema=2;
            if(l.weapons==null)l.weapons=new Dictionary<string,Dictionary<string,string>>();
        }
        Action<Dictionary<string,string>> replace=map=>{
            if(map==null)return;
            foreach(string name in map.Keys.ToArray()){
                if(map[name]=="TOUCH")map[name]=native[Array.IndexOf(actionIds,name)]=="BOTH"?"BOTH":"CREATE";
            }
        };
        replace(l.actions);
        if(l.weapons!=null)foreach(var w in l.weapons.Values)replace(w);
    }
    string DeviceKey{get{return "device-"+appIds[edition];}}
    bool initialDevice;
    Button device;
    ButtonSlot captionSlot;
    string captionLocale;
    void DeviceCaption(){
        LoadSlots();
        if(captionSlot==slots[0]&&captionLocale==locale)return;
        captionSlot=slots[0];captionLocale=locale;
        // Prepare only the current shell after higher-priority input and layout work.
        if(!sandbox)Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,
            new Action(()=>{if(IsLoaded)Housing(data.style,blue);}));
        device.Content=IconType(data.style)+"   ·   "+deviceNames[data.style];
        device.ToolTip=Tip(deviceHints[data.style]+"\n"+T("iconTip"));
        for(int i=0;i<2;i++){
            var b=presets[i];var plan=templates[i];
            b.Content=SlotName(i);
            b.ToolTip=Tip(SlotName(i)+"\n"+T("combo")+"  "+KeyText(KeyLabel(Effective(plan,0))+" + "+KeyLabel(Effective(plan,1)))+
                "\n"+T("wheel")+"  "+KeyLabel(Effective(plan,14))+" ("+WheelModeLabel(plan.wheelMode)+")     "+T("n21")+"  "+KeyLabel(Effective(plan,40))+"     "+T("map")+"  "+KeyLabel(Effective(plan,34)));
        }
    }
    void DeviceFirst(bool start){
        if(Option(DeviceKey,"")!=data.style.ToString()||(!HasTouch(data.style)&&NeedsConversion(data)))DevicePanel(true,start);
        else if(start&&never.IsChecked!=true)Guide();
    }
    bool Adapt(Layout l,int s){
        if(!HasTouch(s)&&NeedsConversion(l)){
            var next=json.Deserialize<Layout>(json.Serialize(l));
            ConvertButtons(next);
            Func<int,string> legend=id=>{
                var b=Effective(next,id);
                return b=="CREATE"||b=="BOTH"?auxNames[s]:key.Contains(b)?labels[s][Array.IndexOf(key,b)]:b;
            };
            string text=T("padConvert")+"\n\n"+T("wheel")+"   →   "+legend(14)+"  ("+WheelModeLabel(next.wheelMode)+")"+"\n"+T("n21")+"   →   "+legend(40)+"\n"+T("n22")+"   →   "+legend(41)+"\n"+T("dash")+"   →   "+legend(9)+"\n"+T("strike")+"   →   "+legend(3)+"\n"+T("map")+"   →   "+legend(34)+"\n"+T("toggle")+"   →   "+legend(10);
            if(l.routes!=null)foreach(var r in l.routes.Where(r=>r.on&&UsesTouch(r)))text+="\n"+r.title+"   ·   "+T("disabledMap");
            if(WheelMayBlock(Effective(next,14)))text+="\n\n"+T("wheelRisk").Replace("{0}",legend(14));
            if(!sandbox&&MessageBox.Show(this,text,deviceNames[s],MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)!=MessageBoxResult.OK)return false;
            ConvertButtons(l);
        }
        else if(!HasTouch(l.style)&&HasTouch(s)){
            // Recognize both generations without replacing a customized layout.
            var legacy=Preset("CREATE");ConvertButtons(legacy);
            var original=MatchButtons(l,NewButtons(l.style),-1)?NewButtons(s):
                MatchButtons(l,legacy,-1)?Preset("CREATE"):null;
            if(original!=null){
                l.share=original.share;l.bindings=original.bindings;l.actions=original.actions;
                l.schema=original.schema;l.wheelMode=original.wheelMode;
                if(l.weapons==null)l.weapons=original.weapons;
                if(l.weapons!=null&&l.weapons.Count>0&&l.actions==null){
                    l.schema=2;l.actions=new Dictionary<string,string>();
                }
            }
        }
        l.style=s;return true;
    }
    void DevicePanel(bool required=false,bool start=false){
        initialDevice=required;
        var p=PanelBase("device");
        var tip=Text(T("iconTip"),16,"#FFFAEB");tip.Margin=new Thickness(2,1,0,9);p.Children.Add(tip);
        Button current=null;
        foreach(int number in byType){
            int s=number;
            var b=Btn("device",()=>{
                bool changed=data.style!=s||!HasTouch(s)&&NeedsConversion(data);
                if(!Adapt(data,s))return;
                Remember(DeviceKey,s.ToString());initialDevice=false;
                HidePanel();UpdateView(changed?"changed":"tip",changed);
                if(start&&never.IsChecked!=true)Guide();
            },false,false);
            b.Name="Device"+IconType(s);
            b.Template=(ControlTemplate)Resources["DeviceChoice"];
            b.Margin=new Thickness(0,1,0,5);b.Padding=new Thickness(13,4,13,4);
            b.SetResourceReference(Button.BorderBrushProperty,s==data.style?"Glow":"Line");
            b.SetResourceReference(Button.BackgroundProperty,s==data.style?"Hot":"Btn");
            if(s==data.style)current=b;
            var block=new StackPanel{FlowDirection=FlowDirection.LeftToRight};
            var head=new DockPanel();
            var hint=Text(deviceHints[s],15,"#FFDE95");hint.Margin=new Thickness(4,0,0,0);Right(head,hint);
            var title=Text(T("iconType")+" "+IconType(s)+"   ·   "+deviceNames[s],18,"#FFFFFF");
            head.Children.Add(title);block.Children.Add(head);
            var strip=Line();strip.Margin=new Thickness(0,1,0,0);
            foreach(int slot in new[]{0,1,2,3,10,9,8,4,5,6,7}){
                var keyArt=new Image{Source=PadSymbol(s,slot),Width=37,Height=37,Margin=new Thickness(0,0,5,0)};
                strip.Children.Add(keyArt);
            }
            block.Children.Add(strip);
            b.Content=block;
            System.Windows.Automation.AutomationProperties.SetName(b,title.Text+" "+hint.Text);
            p.Children.Add(b);
        }
        p.Children.Add(Caption(T("steamHelp"),"Rim",15));
        if(!required)p.Children.Add(Btn("cancel",HidePanel,false,false));
        PanelFor(p,false,current,true);
    }
}
