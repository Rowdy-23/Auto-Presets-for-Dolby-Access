// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal sealed class GameGuide {
 public string id {get;set;}
 public string title {get;set;}
 public string exe {get;set;}
 public string level {get;set;}
 public string tip {get;set;}
 public string source {get;set;}
 internal int Atmos {get{return level=="hrtf"?2:1;}}
 internal Color Ink {get{return level=="official"?Skin.Accent:level=="hrtf"?Skin.Mark(3):Skin.Mark(1);}}
 internal string Label {get{return level=="official"?T.Official:level=="hrtf"?T.Hrtf:T.Community;}}
 internal sealed class Catalog {
  public int version {get;set;}
  public GameGuide[] games {get;set;}
  internal Dictionary<string,GameGuide> ids=new Dictionary<string,GameGuide>();
  internal Dictionary<string,GameGuide> names=new Dictionary<string,GameGuide>(StringComparer.OrdinalIgnoreCase);
 }
 sealed class Contents {public string content{get;set;}}
 static readonly string[] hosts={"portkeygamessupport.wbgames.com","feedback.naughtydog.com","professional.dolby.com","www.dolby.com","store.steampowered.com","satsun.org"};
 static string Cache {get{return Path.Combine(Config.Folder,"games-v1.json");}}
 internal static Catalog Parse(string json){
  if(json.Length>262144||json.Contains("__type"))throw new InvalidDataException();
  var cat=new JavaScriptSerializer{RecursionLimit=8}.Deserialize<Catalog>(json);
  if(cat==null||cat.version<1||cat.games==null||cat.games.Length<1||cat.games.Length>1000)throw new InvalidDataException();
  foreach(var g in cat.games){
   uint id;Uri link;
   if(!uint.TryParse(g.id,out id)||id==0||id.ToString()!=g.id||String.IsNullOrWhiteSpace(g.title)||g.title.Length>150||
      !new[]{"official","community","hrtf"}.Contains(g.level)||!new[]{"pubg","tlou","days","hogwarts","spatial"}.Contains(g.tip)||
      (g.level=="hrtf")!=(g.tip=="pubg")||
      !Uri.TryCreate(g.source,UriKind.Absolute,out link)||link.Scheme!="https"||!link.IsDefaultPort||link.UserInfo!=""||
      !hosts.Contains(link.Host)||g.source.Any(c=>char.IsControl(c)||c=='"'||c=='\\')||
      (g.level=="community")!=(link.Host=="satsun.org"))throw new InvalidDataException();
   cat.ids.Add(g.id,g);
   foreach(string key in (g.exe??"").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries)){
    if(key.Length>128||key.IndexOfAny(Path.GetInvalidFileNameChars())>=0)throw new InvalidDataException();
    cat.names.Add(key,g);
   }
  }
  return cat;
 }
 static Catalog Load(){
  Catalog cat;
  using(var r=new StreamReader(typeof(GameGuide).Assembly.GetManifestResourceStream("games.json")))cat=Parse(r.ReadToEnd());
  try{
   var f=new FileInfo(Cache);
   if(f.Exists&&f.Length<=262144){var saved=Parse(File.ReadAllText(Cache));if(saved.version>cat.version)return saved;}
  }catch(Exception){ /* Fall back to the bundled catalog. */ }
  return cat;
 }
 static volatile Catalog current=Load();
 internal static GameGuide Find(string id,string exe){
  GameGuide g;var db=current;
  if(!String.IsNullOrEmpty(id))db.ids.TryGetValue(id,out g);
  else db.names.TryGetValue(Pilot.Normalize(exe??""),out g);
  return g;
 }
 internal static GameGuide For(DataGridViewRow row){return Find(row.Tag as string,Convert.ToString(row.Cells[0].Value));}
 internal static bool Refresh(){
  try{
   var bytes=Updates.Fetch("https://api.github.com/repos/"+Updates.Repo+"/contents/src/games.json?ref=main",450000);
   string encoded=new JavaScriptSerializer().Deserialize<Contents>(Encoding.UTF8.GetString(bytes)).content;
   var raw=Convert.FromBase64String(encoded);if(raw.Length>262144)return false;
   var next=Parse(Encoding.UTF8.GetString(raw));
   if(next.version<=current.version)return false;
   string tmp=Cache+".new";File.WriteAllBytes(tmp,raw);
   if(File.Exists(Cache))File.Replace(tmp,Cache,null);else File.Move(tmp,Cache);
   current=next;return true;
  }catch(Exception){return false;}
 }
}
partial class Pilot {
 bool refreshingGuides;
 async void RefreshGuides(){
  if(refreshingGuides)return;
  refreshingGuides=true;
  try{if(await Task.Run(()=>GameGuide.Refresh())&&options!=null&&!options.IsDisposed)options.UpdateGuideTips();}
  finally{refreshingGuides=false;}
 }
}

partial class Options {
 internal static void UseGuide(DataGridViewRow row,GameGuide guide){
  if(guide==null||row.DataGridView==null||GameGuide.For(row)!=guide)return;
  if(guide.Atmos==1)row.Cells[1].Value=0;
  row.Cells[2].Value=guide.Atmos;
 }
 void ShowGuide(int n){
  if(n<0||n>=grid.Rows.Count||app.Scanning)return;
  grid.EndEdit();var row=grid.Rows[n];var guide=GameGuide.For(row);
  string name=Titles.Name(Pilot.Normalize(Convert.ToString(row.Cells[0].Value)),row.Cells[0].Tag as string);
  using(var dialog=new GuideDialog(guide,name)){
   if(dialog.ShowDialog(this)==DialogResult.OK)UseGuide(row,guide);
  }
 }
 internal void UpdateGuideTips(){
  foreach(DataGridViewRow row in grid.Rows)GuideTip(row);
  grid.Invalidate();
 }
 void GuideTip(DataGridViewRow row){
  var g=GameGuide.For(row);
  row.Cells[3].ToolTipText=(g==null?T.Unverified:g.Label+" • "+new Uri(g.source).Host)+"  (F1)";
 }
 void AddGuides(){
  grid.Columns.Add(new DataGridViewButtonColumn{HeaderText=T.SupportHeading,Name="AudioGuide",ReadOnly=true,Width=184,AutoSizeMode=DataGridViewAutoSizeColumnMode.None,SortMode=DataGridViewColumnSortMode.NotSortable});
  grid.Columns[3].DisplayIndex=1;
  grid.CellFormatting+=(s,e)=>{
   if(e.ColumnIndex==3&&e.RowIndex>=0){
    e.Value=T.GuideBadge(GameGuide.For(grid.Rows[e.RowIndex]));e.FormattingApplied=true;
   }
  };
  grid.CellMouseLeave+=(s,e)=>{if(e.ColumnIndex==3)grid.Cursor=Cursors.Default;};
  grid.CellMouseEnter+=(s,e)=>{
   if(e.ColumnIndex!=3||e.RowIndex<0)return;
   grid.Cursor=Cursors.Hand;
   GuideTip(grid.Rows[e.RowIndex]);
  };
  grid.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.F1&&grid.CurrentRow!=null){e.SuppressKeyPress=true;ShowGuide(grid.CurrentRow.Index);}};
 }
}

sealed class GuideDialog:Form {
 Label Line(string text,int y,int h,float size,Color ink,bool bold=false){
  var l=new Label{Text=text,UseMnemonic=false,Bounds=new Rectangle(25,y,470,h),AutoEllipsis=true,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=ink,TextAlign=ContentAlignment.MiddleLeft};
  Controls.Add(l);return l;
 }
 internal GuideDialog(GameGuide guide,string name){
  bool known=guide!=null;
  Text=T.GuideTitle;BackColor=Skin.Bg;ForeColor=Skin.Ink;ShowInTaskbar=false;StartPosition=FormStartPosition.CenterParent;
  FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
  ClientSize=new Size(520,known?402:234);
  Line(known?guide.title:name,14,57,15,Skin.Ink,true);
  Line(known?guide.Label:T.Unverified,71,31,10.5f,known?guide.Ink:Skin.Muted,true);
  Line(known?T.GameTip(guide.tip):T.NoData,107,known?88:62,10,Skin.Ink);
  if(known){
   var src=new LinkLabel{Text=T.Source+"  ·  "+new Uri(guide.source).Host,Bounds=new Rectangle(26,198,464,26),Font=new Font("Segoe UI",10),LinkColor=Skin.Mark(1),ActiveLinkColor=Skin.Accent};
   src.LinkClicked+=(s,e)=>{try{Process.Start(new ProcessStartInfo(new Uri(guide.source).AbsoluteUri){UseShellExecute=true});}catch(Exception ex){MessageBox.Show(this,ex.Message);}};
   Controls.Add(src);
   Line(T.Suggestion,237,24,9,Skin.Muted,true);
   Line("Dolby Atmos   ·   "+T.AtmosModes[guide.Atmos]+(guide.Atmos==1?"       "+T.Profile+"   ·   "+T.Game:""),263,29,11,Skin.Accent,true);
   Line(T.SaveGuide,294,42,9,Skin.Muted);
   var apply=new ActionButton{Text=T.ApplyGuide,Bounds=new Rectangle(185,346,310,38),Primary=true,DialogResult=DialogResult.OK,Font=new Font("Segoe UI Semibold",10)};
   Controls.Add(apply);
  }
  var close=new ActionButton{Text=T.Cancel,Bounds=new Rectangle(25,known?346:177,150,38),DialogResult=DialogResult.Cancel,Font=new Font("Segoe UI",10)};
  Controls.Add(close);CancelButton=close;ActiveControl=close;
 }
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Skin.Caption(Handle);}
}

internal static partial class T {
 internal static string SupportHeading {get{return Pick("Підтримка Atmos","Atmos support","Atmos-Support","Obsługa Atmos","Prise en charge Atmos","Soporte de Atmos");}}
 internal static string GuideBadge(GameGuide g){
  if(g==null)return Pick("Немає даних","No data","Keine Daten","Brak danych","Inconnu","Sin datos");
  if(g.level=="official")return Pick("Підтверджено","Confirmed","Bestätigt","Potwierdzono","Confirmé","Confirmado");
  if(g.level=="hrtf")return Pick("Власний HRTF","In-game HRTF","Spiel-HRTF","HRTF w grze","HRTF intégré","HRTF del juego");
  return Pick("3D · Спільнота","3D · Community","3D · Community","3D · Społeczność","3D · Communauté","3D · Comunidad");
 }
 internal static string GuideTitle {get{return Pick("Звук у грі","Game audio","Spielaudio","Dźwięk gry","Audio du jeu","Audio del juego");}}
 internal static string Official {get{return Pick("Dolby Atmos на ПК · Офіційно підтверджено","Dolby Atmos on PC · Officially confirmed","Dolby Atmos am PC · Offiziell bestätigt","Dolby Atmos na PC · Oficjalne potwierdzenie","Dolby Atmos sur PC · Confirmation officielle","Dolby Atmos en PC · Confirmación oficial");}}
 internal static string Hrtf {get{return Pick("Власний HRTF · Підтримка Atmos невідома","In-game HRTF · Atmos support unknown","Spiel-HRTF · Atmos unbestätigt","HRTF w grze · Atmos niepotwierdzony","HRTF intégré · Atmos non confirmé","HRTF del juego · Atmos sin confirmar");}}
 internal static string Community {get{return Pick("Просторовий звук · Перевірено спільнотою","Spatial audio · Community tested","Raumklang · Community-Test","Dźwięk przestrzenny · Test społeczności","Son spatial · Test communautaire","Audio espacial · Prueba de la comunidad");}}
 internal static string Unverified {get{return Pick("Підтримка Atmos невідома","Atmos support unknown","Atmos-Unterstützung unbekannt","Brak danych o Atmos","Compatibilité Atmos inconnue","Compatibilidad con Atmos desconocida");}}
 internal static string NoData {get{return Pick("Поки немає перевіреної інструкції для цієї програми на ПК. Твоє правило залишиться без змін.","No verified PC guidance yet. Your rule will stay unchanged.","Keine geprüfte PC-Anleitung. Deine Regel bleibt unverändert.","Brak instrukcji dla PC. Reguła pozostanie bez zmian.","Aucun guide PC vérifié. Votre règle reste inchangée.","Sin guía verificada para PC. La regla no cambiará.");}}
 internal static string Source {get{return Pick("Джерело","Source","Quelle","Źródło","Source","Fuente");}}
 internal static string Suggestion {get{return Pick("Що пропонує Atmos AutoSwitch","Atmos AutoSwitch suggestion","Vorschlag von Atmos AutoSwitch","Propozycja Atmos AutoSwitch","Conseil Atmos AutoSwitch","Sugerencia de Atmos AutoSwitch");}}
 internal static string ApplyGuide {get{return Pick("Застосувати рекомендації","Apply recommendations","Empfehlungen übernehmen","Zastosuj zalecenia","Appliquer les conseils","Aplicar recomendaciones");}}
 internal static string SaveGuide {get{
  return Pick("Зміни з’являться в таблиці. Натисни «Зберегти», щоб активувати правило. Налаштування самої гри не зміняться.","Review the row and click Save to activate it. In-game settings stay unchanged.","Regel prüfen und speichern. Spieloptionen bleiben unverändert.","Sprawdź regułę i kliknij Zapisz. Opcje gry nie zmienią się.","Vérifiez la règle puis enregistrez. Les réglages du jeu restent inchangés.","Revisa la regla y pulsa Guardar. No se modifican los ajustes del juego.");
 }}
 internal static string GameTip(string code){
  if(code=="hogwarts")return Pick("Гра підтримує Dolby Atmos до 7.1.4 на ПК. У Windows вибери Dolby Atmos for Headphones. У грі спробуй аудіопрофіль для навушників.","PC supports Dolby Atmos up to 7.1.4. Select Dolby Atmos for Headphones in Windows. Try the headphone mix in the game.","PC unterstützt Atmos bis 7.1.4. In Windows Dolby Atmos for Headphones wählen und im Spiel den Kopfhörermix testen.","PC obsługuje Atmos do 7.1.4. W Windows wybierz Dolby Atmos for Headphones. Wypróbuj miks słuchawkowy w grze.","Atmos jusqu’à 7.1.4 sur PC. Sélectionnez Dolby Atmos for Headphones sous Windows et essayez le mix casque du jeu.","Atmos hasta 7.1.4 en PC. Elige Dolby Atmos for Headphones en Windows y prueba la mezcla de auriculares en el juego.");
  if(code=="tlou")return Pick("Інструкція Naughty Dog для Atmos стосується домашнього кінотеатру. Для навушників спробуй режим Spatial і перевір, чи гра показує [AUTO] 3D Spatial Sound.","Naughty Dog’s Atmos guide covers home theater. For headphones, try Spatial output and check for [AUTO] 3D Spatial Sound in the game.","Die Atmos-Anleitung betrifft Heimkino. Mit Kopfhörern Spatial testen und im Spiel auf [AUTO] 3D Spatial Sound achten.","Poradnik Atmos dotyczy kina domowego. Dla słuchawek przetestuj Spatial i sprawdź [AUTO] 3D Spatial Sound.","Le guide Atmos concerne le home cinéma. Au casque, essayez Spatial et vérifiez [AUTO] 3D Spatial Sound.","La guía Atmos es para cine en casa. Con auriculares prueba Spatial y comprueba [AUTO] 3D Spatial Sound.");
  if(code=="pubg")return Pick("PUBG використовує HRTF для позиціонування звуків. Спробуй HRTF у грі з вимкненим просторовим звуком Windows. Порівняй напрямок пострілів в обох режимах.","PUBG uses HRTF for directional cues. Try in-game HRTF with Windows spatial sound off. Compare gunshot direction with and without Atmos.","PUBG nutzt HRTF. Teste HRTF ohne Windows-Raumklang und vergleiche die Richtung der Schüsse mit und ohne Atmos.","PUBG używa HRTF. Wypróbuj HRTF bez dźwięku przestrzennego Windows. Porównaj kierunek strzałów z Atmos i bez niego.","PUBG utilise HRTF. Essayez HRTF sans son spatial Windows. Comparez la direction des tirs avec et sans Atmos.","PUBG usa HRTF. Prueba HRTF sin sonido espacial de Windows. Compara la dirección de los disparos con y sin Atmos.");
  if(code=="days")return Pick("Спільнота повідомляє, що для просторового звуку потрібно увімкнути в грі режим 3D Headphones. Перевір його після ввімкнення Atmos у Windows.","Community tests suggest enabling the 3D Headphones option in the game after enabling Atmos in Windows.","Laut Community zuerst Atmos in Windows und dann 3D Headphones im Spiel aktivieren.","Według społeczności po włączeniu Atmos w Windows włącz w grze 3D Headphones.","Selon la communauté, activez Atmos sous Windows puis 3D Headphones dans le jeu.","Según la comunidad, activa Atmos en Windows y luego 3D Headphones en el juego.");
  return Pick("Вибери Dolby Atmos for Headphones у Windows перед запуском гри. Перевір просторовий звук на слух, порівнявши одну й ту саму сцену з Atmos і без нього.","Select Dolby Atmos for Headphones in Windows before launching. Compare the same scene with Atmos on and off.","Vor dem Start Dolby Atmos for Headphones in Windows auswählen. Vergleiche dieselbe Szene mit und ohne Atmos.","Przed uruchomieniem wybierz Dolby Atmos for Headphones w Windows. Porównaj tę samą scenę z Atmos i bez niego.","Avant de jouer, sélectionnez Dolby Atmos for Headphones sous Windows. Comparez une scène avec et sans Atmos.","Elige Dolby Atmos for Headphones en Windows antes de jugar. Compara la misma escena con y sin Atmos.");
 }
}
