using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

public sealed partial class Manager {
    readonly DockPanel normalStatus=new DockPanel();
    readonly DockPanel peerOffer=new DockPanel{Visibility=Visibility.Collapsed,VerticalAlignment=VerticalAlignment.Center};
    Action returnToStudio;
    FrameworkElement ActionWithOriginal(int id){
        var label=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(3,0,5,0)};
        label.Children.Add(Tone(names[id],16,"Rim"));
        var original=Tone(T("original")+"  "+ChoiceName(native[id],true),14,"Title");
        original.Name="Original"+id;
        label.Children.Add(original);
        if(id==80||id==81)label.Children.Add(Tone(BoostChord(),14,"Glow"));
        label.ToolTip=Tip(names[id]+"\n"+T("original")+"  "+KeyLabel(native[id])+"  ·  "+actionIds[id]);
        return label;
    }
    void ClearPeerOffer(){
        peerOffer.Children.Clear();peerOffer.Visibility=Visibility.Collapsed;
        normalStatus.Visibility=Visibility.Visible;
        if(potion!=null)potion.Content=T("profiles");
    }
    int[] OtherDefaults(int origin,string target){
        // Match the original PAD row, never a coincidence on the current key.
        return RealActions().Where(i=>i!=origin&&Writable(i)&&native[i]==native[origin]&&
            VisibleChoices(i).Contains(target)&&ViewBinding(i,Effective(data,i,weapon))!=target).ToArray();
    }
    // Sharing a physical key does not imply shared intent across all scenes.
    static readonly int[][] suggestedGroups={
        new[]{3,9,82},new[]{0,4},new[]{7,8},new[]{6,31},new[]{17,19},new[]{44,46}
    };
    bool SuggestPeer(int origin,int id){
        if(!Writable(id)||!suggestedGroups.Any(g=>g.Contains(origin)&&g.Contains(id)))return false;
        if(Effective(data,id,weapon)!=native[id])return false;
        // A deliberate per-weapon reset to stock is still an override.
        return weapon<0||data.weapons==null||!data.weapons.ContainsKey(Wp(weapon))||
            !data.weapons[Wp(weapon)].ContainsKey(actionIds[id]);
    }
    Button RebindOne(int id,string target,string studioKey=null){
        var old=Effective(data,id,weapon);
        Assign(data,id,target,weapon);
        UpdateView(()=>names[id]+"  →  "+KeyText(KeyLabel(target)));
        if(target=="NONE")return null;
        var peers=OtherDefaults(id,target);
        if(peers.Length==0)return null;
        var model=data;int scope=weapon,game=edition;long rev=bindingRevision;
        Func<bool> valid=()=>data==model&&scope==weapon&&game==edition&&rev==bindingRevision;
        var review=SmallButton("peerTitle",()=>{
            if(!valid())return;
            ClearPeerOffer();
            if(studioKey!=null){
                StopPad();
                returnToStudio=()=>Studio(false,null,null,false,studioKey);
            }
            ReviewPeers(id,old,target,peers,valid);
        },true);
        review.Name="ReviewPeers";
        review.Content=T("peerOffer").Replace("{0}",peers.Length.ToString()).Replace("{1}",ChoiceName(native[id],true));
        review.ToolTip=Tip(names[id]+"   "+KeyLabel(old)+" → "+KeyLabel(target)+"\n"+T("peerHelp"));
        if(studioKey==null){
            var close=SmallButton("cancel",ClearPeerOffer);
            close.Content="×";close.Name="DismissPeers";close.ToolTip=Tip(T("peerKeep"));
            System.Windows.Automation.AutomationProperties.SetName(close,T("peerKeep"));
            Right(peerOffer,close);peerOffer.Children.Add(review);
            potion.Content="";potion.ToolTip=Tip(T("profiles"));
            normalStatus.Visibility=Visibility.Collapsed;peerOffer.Visibility=Visibility.Visible;
        }
        return review;
    }
    List<string> PeerWarnings(Layout plan){
        var result=new List<string>();
        DetectProblems(weapon,result,false,plan);
        if(weapon<0&&plan.weapons!=null){
            var common=new HashSet<string>(result);
            for(int w=0;w<14;w++)if(plan.weapons.ContainsKey(Wp(w))){
                var specific=new List<string>();DetectProblems(w,specific,false,plan);
                foreach(var text in specific.Where(s=>!common.Contains(s)))result.Add(ScopeName(w)+"  ·  "+text);
            }
        }
        RouteWarnings(result,plan);
        return result;
    }
    void ReviewPeers(int origin,string old,string target,int[] peers,Func<bool> valid){
        var p=PanelBase("peerTitle");
        p.Children.Add(Caption(ScopeName(weapon)+"   ·   "+names[origin]+"    "+KeyLabel(old)+" → "+KeyLabel(target),"Glow",18));
        var head=new DockPanel();
        var all=new CheckBox{Content=T("peerAll"),FontSize=16,VerticalAlignment=VerticalAlignment.Center,Name="AllPeers"};
        Right(head,all);
        head.Children.Add(Caption(T("original")+"  "+KeyLabel(native[origin]),"Gold",17));p.Children.Add(head);
        var list=new StackPanel{Margin=new Thickness(3,0,6,0)};
        var boxes=new List<CheckBox>();
        bool? heading=null;
        foreach(int id in peers.OrderByDescending(i=>SuggestPeer(origin,i)).ThenByDescending(i=>i==82||i==9||i==3).ThenByDescending(BoostAction)){
            bool suggested=SuggestPeer(origin,id);
            if(heading!=suggested){
                heading=suggested;
                list.Children.Add(Caption(T(suggested?"peerYes":"peerOther"),suggested?"Glow":"Gold",15));
            }
            var line=new DockPanel();
            string from=KeyLabel(Effective(data,id,weapon));
            var keys=Caption(from+"  →  "+KeyLabel(target),"Title");
            keys.FlowDirection=FlowDirection.LeftToRight;
            Right(line,keys);
            var check=new CheckBox{Content=names[id],Name="Peer"+id,Tag=id,FontSize=16,
                Margin=new Thickness(0,4,6,4),VerticalAlignment=VerticalAlignment.Center,IsChecked=suggested};
            boxes.Add(check);line.Children.Add(check);list.Children.Add(line);
        }
        var viewport=ScrollingList(list);viewport.MaxHeight=253;p.Children.Add(viewport);
        p.Children.Add(Filigree());
        var summary=Caption("","Gold");summary.Name="PeerSummary";p.Children.Add(summary);
        var added=new StackPanel();
        var warnings=ScrollingList(added);warnings.MaxHeight=109;p.Children.Add(warnings);
        var bar=new UniformGrid{Columns=2,Margin=new Thickness(0,7,0,0)};
        var applyGroup=SmallButton("peerApply",()=>{
            if(!valid()){HidePanel();return;}
            foreach(var box in boxes.Where(b=>b.IsChecked==true))Assign(data,(int)box.Tag,target,weapon);
            UpdateView("changed");HidePanel();
        },true);
        applyGroup.Name="ApplyPeers";
        var cancel=SmallButton("peerKeep",HidePanel);cancel.Name="KeepOne";
        bar.Children.Add(applyGroup);bar.Children.Add(cancel);p.Children.Add(bar);
        var before=PeerWarnings(data);
        var snapshot=json.Serialize(data);
        Action preview=()=>{
            var draft=json.Deserialize<Layout>(snapshot);
            int n=0;
            foreach(var box in boxes.Where(b=>b.IsChecked==true)){Assign(draft,(int)box.Tag,target,weapon);n++;}
            all.IsChecked=n==boxes.Count;
            applyGroup.IsEnabled=n>0;
            applyGroup.Content=T("peerApply")+"  ("+n+")";
            var after=PeerWarnings(draft);
            var delta=after.Except(before).ToList();
            summary.Text=T("peerConflicts")+"  "+before.Count+" → "+after.Count+(delta.Count==0?"":"    (+"+delta.Count+")");
            added.Children.Clear();
            foreach(string text in delta)added.Children.Add(Caption("+  "+text,"Alert",15));
            warnings.Visibility=delta.Count>0?Visibility.Visible:Visibility.Collapsed;
            warnings.ScrollToTop();
        };
        foreach(var check in boxes)check.Click+=(o,e)=>preview();
        all.Click+=(o,e)=>{foreach(var b in boxes)b.IsChecked=all.IsChecked;preview();};
        preview();PanelFor(p,false,cancel,true);
    }
}
