using Just5Store.Modules.PianoGame;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using System.Linq;
using TMPro;
using System.IO;
using System.Reflection;
public static class ArtCheck {
const string key="artCheck";
static int step,frame;
static double start;
static MenuMusicManager music;
static TextAsset track;
static Keyboard kb;
static void Check(bool b,string n){if(!b)throw new System.Exception(step+" "+n);}
public static void Run(){Setup();Audit();EditorSceneManager.OpenScene("Assets/Scenes/SongSelectScene.unity");SessionState.SetBool(key,true);EditorApplication.EnterPlaymode();}
[InitializeOnLoadMethod]static void Init(){if(!SessionState.GetBool(key,false))return;start=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}
static void Done(int code){SessionState.EraseBool(key);EditorApplication.update-=Tick;EditorApplication.Exit(code);}
static void Click(Button b){
Canvas.ForceUpdateCanvases();var r=(RectTransform)b.transform;
var e=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center))};
var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(e,hits);
Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==b,"raycast "+b.name+" "+e.position+" "+string.Join(",",hits.Select(h=>h.gameObject.name)));
ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,e,ExecuteEvents.pointerClickHandler);}
static Button B(string n)=>GameObject.Find(n).GetComponent<Button>();
static Button Row(int i)=>GameObject.Find("SongScrollView").GetComponent<ScrollRect>().content.GetChild(i).GetComponent<Button>();

static void Audit(){
int count=0;
void Scan(GameObject go){
foreach(var c in go.GetComponentsInChildren<Component>(true)){
Check(c!=null,"missing "+go.name);
count++;
var so=new SerializedObject(c);var it=so.GetIterator();
while(it.Next(true)){
if(it.propertyType==SerializedPropertyType.ObjectReference&&it.objectReferenceValue==null&&it.objectReferenceInstanceIDValue!=0)throw new System.Exception("broken "+c.name+" "+it.propertyPath);
}
}}
foreach(var path in Directory.GetFiles("Assets/Scenes","*.unity")){
var s=EditorSceneManager.OpenScene(path.Replace('\\','/'));foreach(var root in s.GetRootGameObjects())Scan(root);}
foreach(var path in Directory.GetFiles("Assets","*.prefab",SearchOption.AllDirectories))Scan(AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\','/')));
Debug.Log("CHECK audit "+count);}

static RectTransform Child(Transform p,string n){
var r=(RectTransform)new GameObject(n,typeof(RectTransform)).transform;r.gameObject.layer=5;r.SetParent(p,false);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
static void Setup(){
var scene=EditorSceneManager.OpenScene("Assets/Scenes/GameplayScene.unity");
if(GameObject.Find("Song Background"))return;
var cam=Camera.main;cam.backgroundColor=Color.black;
var go=new GameObject("Song Background",typeof(RectTransform),typeof(Canvas));go.layer=5;
var c=go.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=cam;c.planeDistance=20;c.sortingOrder=-10;
var r=Child(go.transform,"Song Image");var raw=r.gameObject.AddComponent<RawImage>();raw.enabled=false;raw.raycastTarget=false;
r.gameObject.AddComponent<AspectRatioFitter>().aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
var overlay=Child(go.transform,"Black Overlay").gameObject.AddComponent<Image>();overlay.raycastTarget=false;overlay.color=new Color(0,0,0,.85f);
var so=new SerializedObject(Object.FindAnyObjectByType<GameplayUI>());
so.FindProperty("backgroundImage").objectReferenceValue=raw;so.FindProperty("backgroundOverlay").objectReferenceValue=overlay;so.ApplyModifiedPropertiesWithoutUndo();
GameObject.Find("HitLine").GetComponent<SpriteRenderer>().sortingOrder=0;
EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Debug.Log("CHECK configured");}
static Texture tex;
static RenderTexture target;
static RawImage Raw=>GameObject.Find("Song Image").GetComponent<RawImage>();
static void Capture(string n,int w,int h){
var cam=Camera.main;var rt=target;Debug.Log("CHECK sizes "+Raw.canvas.pixelRect+" "+Raw.rectTransform.rect+" "+cam.pixelRect);
cam.GetComponent<PcCamera>().SendMessage("Update");Canvas.ForceUpdateCanvases();
cam.Render();RenderTexture.active=rt;var t=new Texture2D(w,h,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,w,h),0,0);t.Apply();
File.WriteAllBytes("Logs/GameplayArt/"+n+".png",t.EncodeToPNG());Object.Destroy(t);RenderTexture.active=null;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);target=null;}
static void Tick(){try{
Check(EditorApplication.timeSinceStartup-start<70,"timeout");
if(!EditorApplication.isPlaying||Time.frameCount<frame+4)return;
frame=Time.frameCount;
string scene=SceneManager.GetActiveScene().name;
var g=Object.FindAnyObjectByType<GameplayManager>();var m=Object.FindAnyObjectByType<ImportManager>();
var music=MenuMusicManager.Instance;
switch(step){



case 0:
case 2:
case 4:
if(scene!="SongSelectScene"||Time.timeSinceLevelLoad<.5f)return;
Check(!tex,"texture released");
var song=SongLibrary.Songs.First(x=>x.BackgroundPath!=null);
if(step==4){
    // Test missing artwork without shipping a separate test song.
    song=(SongData)System.Activator.CreateInstance(typeof(SongData),BindingFlags.Instance|BindingFlags.NonPublic,
        null,new object[]{song.Id,song.Metadata,song.MidiPath,null,null,song},null);
}
SongSelection.Select(song,step==2?GameplayMode.Watch:GameplayMode.Play);
SceneManager.LoadSceneAsync("GameplayScene");break;
case 1:
case 3:
if(!g||!g.IsPlaying)return;
if(!target){target=RenderTexture.GetTemporary(step==1?960:800,step==1?540:600,24);Camera.main.targetTexture=target;return;}
if(Time.timeSinceLevelLoad<1.6f)return;
Check(Raw.enabled&&Raw.texture&&g.Mode==(step==1?GameplayMode.Play:GameplayMode.Watch),"art and mode");
tex=Raw.texture;
Check(Mathf.Approximately(GameObject.Find("Black Overlay").GetComponent<Image>().color.a,.85f),"dim");
Check(Mathf.Approximately(Raw.GetComponent<AspectRatioFitter>().aspectRatio,(float)tex.width/tex.height),"aspect");
if(step==1){Capture("Play",960,540);g.PauseGame();}
else{Capture("Watch",800,600);g.SendMessage("EndSong");}
Check(Raw.isActiveAndEnabled&&Raw.texture==tex,"panel visibility");g.BackToSongSelect();break;
case 5:
if(!g||!g.IsPlaying||Time.timeSinceLevelLoad<.65f)return;
if(!target){target=RenderTexture.GetTemporary(640,360,24);Camera.main.targetTexture=target;return;}Check(!Raw.enabled&&Camera.main.backgroundColor==Color.black,"black");Capture("Black",640,360);
Debug.Log("CHECK PASS");Done(0);return;}
Debug.Log("CHECK step "+step++);}
catch(System.Exception e){Debug.LogException(e);Done(1);}}
}
