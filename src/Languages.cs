using WildsUI;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

public sealed partial class Manager {
    static readonly string[] codes="auto zh-hans zh-hant en ja ko fr de it es es419 pt-br pl ru th ar".Split(' ');
    static readonly Dictionary<string,Dictionary<string,string>> words=LoadWords();
    static string locale="en";
    static Dictionary<string,Dictionary<string,string>> LoadWords(){
        using(var f=typeof(Manager).Assembly.GetManifestResourceStream("lang.json"))
        using(var reader=new StreamReader(f)){
            return new JavaScriptSerializer().Deserialize<Dictionary<string,Dictionary<string,string>>>(reader.ReadToEnd());
        }
    }
    static string T(string id){return words[locale][id];}
    static string ForCulture(string name){
        string lang=name.Split('-')[0].ToLowerInvariant();
        if(lang=="zh")return Regex.IsMatch(name,"-(TW|HK|MO|Hant)(-|$)",RegexOptions.IgnoreCase)?"zh-hant":"zh-hans";
        if(lang=="es" && name.Contains("-") && !name.Equals("es-ES",StringComparison.OrdinalIgnoreCase))return "es419";
        if(lang=="pt")return "pt-br";
        return words.ContainsKey(lang)?lang:"en";
    }
    static string Detect(string manifest,string culture){
        try{
            if(File.Exists(manifest)){
                var match=Regex.Match(File.ReadAllText(manifest),@"""language""\s+""([^""]+)""", RegexOptions.IgnoreCase);
                foreach(var entry in words)
                    if(entry.Value["steam"].Equals(match.Groups[1].Value,StringComparison.OrdinalIgnoreCase))return entry.Key;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return ForCulture(culture);
    }
    readonly string preference;
    readonly ComboBox languages=new ComboBox();
    readonly List<Action> translations=new List<Action>();
    static int ReadChoice(string path){
        try{if(File.Exists(path))return Math.Max(0,Array.IndexOf(codes,File.ReadAllText(path).Trim()));}
        catch(IOException){}catch(UnauthorizedAccessException){}
        return 0;
    }
    static FontFamily Typeface(string code){
        string face=code=="zh-hans"?"Noto Sans SC, Microsoft YaHei UI":code=="zh-hant"?"Microsoft JhengHei UI":
            code=="ja"?"Yu Gothic UI":code=="ko"?"Malgun Gothic":code=="th"?"Leelawadee UI":"Segoe UI";
        return new FontFamily(face+(face=="Segoe UI"?"":", Segoe UI")+", Global User Interface");
    }
    void Localize(int index){
        locale=index==0?autoCode:codes[index];
        FontFamily=Typeface(locale);
        Language=XmlLanguage.GetLanguage(T("tag"));
        FlowDirection=locale=="ar"?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
        string autoLabel=T("auto")+" · "+words[autoCode]["name"];
        var auto=(ComboBoxItem)languages.Items[0];
        auto.Content=autoLabel.Length>24?T("auto")+" · "+words[autoCode]["tag"]:autoLabel;
        auto.ToolTip=Tip(autoLabel);
        auto.FlowDirection=FlowDirection;auto.Language=Language;
        auto.FontFamily=FontFamily;
        foreach(var translate in translations)translate();
    }
    void SetupLanguages(){
        foreach(string code in codes){
            string id=code=="auto"?autoCode:code;
            languages.Items.Add(new ComboBoxItem{Content=words[id]["name"],FontFamily=Typeface(id),Language=XmlLanguage.GetLanguage(words[id]["tag"]),
                FlowDirection=id=="ar"?FlowDirection.RightToLeft:FlowDirection.LeftToRight});
        }
        languages.MaxDropDownHeight=440;
        languages.VerticalContentAlignment=VerticalAlignment.Center;
        languages.PreviewMouseWheel+=(o,e)=>{if(!languages.IsDropDownOpen)e.Handled=true;};
        languages.SelectedIndex=ReadChoice(preference);
        Localize(languages.SelectedIndex);
        languages.SelectionChanged+=(o,e)=>{
            int index=languages.SelectedIndex;
            if(index<0||locked)return;
            Localize(index);
            UpdateView(currentNote,false);
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(preference));
                File.WriteAllText(preference,codes[index]);
            }catch(Exception){message.Text=T("prefError");}
        };
    }
    GameLabel Caption(string id,int size,string color,bool bold=true){
        var t=Text("",size,color,bold);
        translations.Add(()=>t.Text=T(id));
        return t;
    }
    static string Pair(string a,string b){return T(a)+" / "+T(b);}
    static string KeyText(string label){return locale=="ar"?"\u202a"+label+"\u202c":label;}
    bool ConfirmClose(){
        var dialog=new Window{Owner=this,Title=WindowTitle(),WindowStartupLocation=WindowStartupLocation.CenterOwner,
            SizeToContent=SizeToContent.WidthAndHeight,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,
            FontFamily=FontFamily,FontSize=14,FlowDirection=FlowDirection,Background=(Brush)Resources["Solid"],Resources=Resources};
        var content=new StackPanel{Margin=new Thickness(24)};
        content.Children.Add(Text(EditionLabel(edition)+"   ·   "+T("confirm"),16,"#FFF6D9",true));
        var buttons=Line();buttons.Margin=new Thickness(0,20,0,0);
        buttons.Children.Add(Btn("save",()=>{Store();if(!dirty)dialog.DialogResult=true;},true,false));
        buttons.Children.Add(Btn("discard",()=>dialog.DialogResult=true,false,false));
        var cancel=Btn("cancel",()=>dialog.DialogResult=false,false,false);
        cancel.IsCancel=true;buttons.Children.Add(cancel);
        content.Children.Add(buttons);dialog.Content=content;
        return dialog.ShowDialog()==true;
    }
}
