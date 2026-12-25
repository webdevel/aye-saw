using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AyeSaw {

  internal static class ID {
    internal const string GUID = "farley.humanhost.ayesaw";
    internal const string NAME = "Aye Saw";
    internal const string VERSION = "0.1.0";
    internal const string HOST = "0.8.333";
    internal const string BEPINEX = "5.4.23";
    internal const string UNITY = "2022.3.62";
    internal const string PROCESS = "Human Host.exe";
  }
  [BepInPlugin(ID.GUID, ID.NAME, ID.VERSION)]
  [BepInProcess(ID.PROCESS)]

  public class Plugin : BaseUnityPlugin {

    internal static ManualLogSource Log = new ManualLogSource("");

    private static bool hasFailedRequisites = true;

    private static bool isShowMessagesNotActive = true;

    private static bool isNotFirstUpdate = false;

    internal static string[] messages = [];

    private const string sawAddedMsg = "Enabled Aye Saw features to attached vehicle saws  ";

    private const string sawRemovedMsg = "Disabled Aye Saw features to removed vehicle saws ";

    private enum SceneIndex {
      World = -1,
      Start = 0,
      Empty = 1
    }
    private static RoboWatcher? rootRoboWatcher;

    private static RoboWatcher[] roboWatchers = [];

    internal static Dictionary<int, Saw> saws = new Dictionary<int, Saw>();

    internal struct Metric {

      internal int added;
      internal int removed;

      public Metric() {}
    }
    internal static Metric metric = new Metric();

    private Scene scene = new Scene();

    internal struct Timer {

      internal DateTime created;
      internal DateTime start;
      internal bool isNotTracking;
      internal TimeSpan Running() => DateTime.Now.Subtract(created);
      internal void Start() => start = DateTime.Now;
      internal TimeSpan Stop() => DateTime.Now.Subtract(start);

      public Timer() { created = DateTime.Now; Start(); isNotTracking = true; }
    }
    internal static Timer timer = new Timer();

    private void Awake() {

      Log = base.Logger;
      name = "AyeSawMod";

      //Log.LogDebug(string.Concat("Plugin.Awake ", name, " ", ID.VERSION, " ID ", GetInstanceID(), " - ", Application.productName, " ", Application.version));

      hasFailedRequisites = RequisiteInspector.HasFailed();
    }
    private void Update() {

      if ((Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) && Input.GetKeyDown(KeyCode.M)) ShowMessages();

      if (timer.isNotTracking) return;

      if (20 <= timer.Stop().TotalSeconds) { HideMessages(); timer.isNotTracking = true; }
    }
    private void OnEnable() {

      if (hasFailedRequisites) {

        AppendMessage("Aye Saw has not found the expected Human Host interface.");
        AppendMessage("Aye Saw has an incompatible version that requires update.");
        AppendMessage("Last known working versions are as follows...");
        AppendMessage(string.Concat("HOST ", ID.HOST, " BEPIN ", ID.BEPINEX, " UNITY ", ID.UNITY));
        AppendMessage(RequisiteInspector.message);
        AppendMessage("Aye Saw takes great care to not disrupt game play.");
        AppendMessage("Aye Saw is self-disabling on every start-up until resolved.");
        AppendMessage(string.Concat("Please continue playing Human Host ", Application.version, ". Thank you."));

        return;
      }

      SceneManager.sceneLoaded += OnSceneLoaded;
      SceneManager.sceneUnloaded += OnSceneUnloaded;
    }
    private void OnDestroy() {

      Log = null!;
      Destruct();
      SceneManager.sceneLoaded -= OnSceneLoaded;
      SceneManager.sceneUnloaded -= OnSceneUnloaded;
      messages = null!;
    }
    private void Destruct() {

      saws = null!;

      if (rootRoboWatcher is not null) rootRoboWatcher.onRoboAdd.RemoveListener(OnRoboAdd);

      rootRoboWatcher = null!;

      if (roboWatchers is null) return;

      for (int i = 0; i < roboWatchers.Length; i++) {

        if (roboWatchers[i].onRoboAdd is null) continue;

        roboWatchers[i].onRoboAdd.RemoveListener(OnRoboPartAdd);
      }
      roboWatchers = null!;
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) {

      this.scene = scene;

      if (IsNotWorldScene(scene)) return;

      //Log.LogDebug(string.Concat("Plugin.OnSceneLoaded ", scene.GetHashCode(), " ",  scene.path.Substring(scene.path.Length - 17, 11)," ", scene.buildIndex));

      GameObject[] roots = scene.GetRootGameObjects();

      if (1 > roots.Length) return;

      GameObject? robos = null;

      for (int i = 0; i < roots.Length; i++) {

        if ("Robos" != roots[i].name) continue;

        robos = roots[i];

        break;
      }
      if (robos is null) return;

      saws = new Dictionary<int, Saw>();
      roboWatchers = [];
      metric.removed = 0;

      RoboWatcher rootRoboWatcher = robos.AddComponent<RoboWatcher>();
      rootRoboWatcher.onRoboAdd.AddListener(OnRoboAdd);

      if (timer.isNotTracking) { timer.Start(); timer.isNotTracking = false; }

      ReplaceMessage("AyeSaw is watching vehicles for saws to be attached...", 0);

      // show mod messages during world scene loading for 20 seconds then auto-hide
      if (isShowMessagesNotActive) ShowMessages();
    }
    private void OnSceneUnloaded(Scene scene) {

      if (IsNotWorldScene(scene)) return;

      //Log.LogDebug(string.Concat("Plugin.OnSceneUnloaded ", scene.GetHashCode(), " ", scene.path.Substring(scene.path.Length - 17, 11), " ", scene.buildIndex));

      Destruct();
    }
    private void OnRoboAdd(Transform robo) {

      //Plugin.Log.LogDebug(string.Concat("Plugin.OnRoboAdd ", robo.parent.childCount, " ", robo.GetSiblingIndex(), " ", robo.name));

      robo.gameObject.AddComponent<RoboWatcher>();

      if (!robo.gameObject.TryGetComponent<RoboWatcher>(out RoboWatcher roboWatcher)) return;

      int i = robo.GetSiblingIndex();
      Array.Resize(ref roboWatchers, roboWatchers.Length + 1);
      roboWatchers[i] = roboWatcher;
      roboWatchers[i].onRoboAdd.AddListener(OnRoboPartAdd);
    }
    private void OnRoboPartAdd(Transform part) {

      int id = part.gameObject.GetInstanceID();

      if (IsNotSaw(part) || IsDuplicateSaw(id)) return;

      //Plugin.Log.LogDebug(string.Concat("Plugin.OnRoboPartAdd ", part.parent.childCount, " ", part.GetSiblingIndex(), " ", part.name, " ", id));

      Transform trigger = part.Find("Trigger");

      if (trigger is null) return;

      if (!trigger.TryGetComponent<Trap_RotBlade>(out Trap_RotBlade blade)) return;

      // @TODO make these configurable on demand in pause menu setttings
      blade._TrapSelfDmg = 180;
      blade._TrapDamage = 999999f;
      blade._AllowSelfSmash = false;
      blade._HitReact = 0f;
      blade._TriggerInterval = 0.333f;

      if (!part.TryGetComponent<Build_Info>(out Build_Info info)) return;

      if (!part.parent.gameObject.TryGetComponent<TopOnHit>(out TopOnHit topHit)) return;

      Saw saw = topHit.gameObject.AddComponent<Saw>();
      saw.repair(info);
      SawCollision sawCollision = saw.gameObject.AddComponent<SawCollision>();
      sawCollision.SetSaws(saws);
      saw.Initialize(id, part.gameObject, blade, info, topHit, sawCollision);
      saws.Add(id, saw);

      ReplaceMessage(string.Concat(sawAddedMsg, saws.Count.ToString("D2")), 1);
      ReplaceMessage(string.Concat(sawRemovedMsg, metric.removed.ToString("D2")), 2);

      RoboWatcher partWatcher = part.gameObject.AddComponent<RoboWatcher>();
      partWatcher.onRoboRemove.AddListener(OnRoboPartRemove);
    }
    private void OnRoboPartRemove(Transform robo) {

      if (IsNotSaw(robo)) return;

      //Plugin.Log.LogDebug(string.Concat("Plugin.OnRoboPartRemove ", robo.parent.childCount, " ", robo.GetSiblingIndex(), " ", robo.name, " ", robo.gameObject.GetInstanceID()));

      int id = robo.gameObject.GetInstanceID();

      if (!robo.parent.gameObject.TryGetComponent<TopOnHit>(out TopOnHit topHit)) return;

      Saw[] components = topHit.GetComponents<Saw>();

      for (int i = 0; i < components.Length; i++) { if (id == components[i].id) { Destroy(components[i].GetComponent<SawCollision>()); Destroy(components[i]); break; } }

      if (saws is null) return;

      if (saws.TryGetValue(id, out Saw saw)) saw.StopAllCoroutines();

      if (robo.TryGetComponent<RoboWatcher>(out RoboWatcher partWatcher)) partWatcher.onRoboRemove.RemoveListener(OnRoboPartRemove);

      saws.Remove(id);
      saw = null!;

      metric.removed++;

      ReplaceMessage(string.Concat(sawAddedMsg, saws.Count.ToString("D2")), 1);
      ReplaceMessage(string.Concat(sawRemovedMsg, metric.removed.ToString("D2")), 2);
    }
    private static bool IsNotSaw(Transform transform) {

      if (transform.name is null || 12 > transform.name.Length || transform.parent is null || transform.gameObject is null) return true;

      return transform.name.StartsWith("Rotating_Saw", StringComparison.OrdinalIgnoreCase) ? false : true;
    }
    private static bool IsDuplicateSaw(int id) {

      return saws.ContainsKey(id);
    }
    private static bool IsNotWorldScene(Scene scene) {

      if (scene.path is null || 17 > scene.path.Length) return true;

      //Plugin.Log.LogDebug(string.Concat("Plugin.IsNotWorldScene ", scene.path.Substring(scene.path.Length - 17, 11)));

      return SceneIndex.World == (SceneIndex)scene.buildIndex && "World/World" == scene.path.Substring(scene.path.Length - 17, 11) ? false : true;
    }
    private void HideMessages() {

      isShowMessagesNotActive = true;

      Transform t = transform.Find("MsgBox");

      if (t is null) return;

      GameObject msgBox = t.gameObject;

      if (msgBox is null) return;

      msgBox.SetActive(false);
      Destroy(msgBox);
    }
    // messages look decent at 16:9 1280x720 1368x768 1440x810 1600x900 1920x1080 2560×1440
    private void ShowMessages() {

      isShowMessagesNotActive = isShowMessagesNotActive ? false : true;

      if (isShowMessagesNotActive) {

        HideMessages();

        return;
      }
      GameObject msgBox = new GameObject();
      msgBox.name = "MsgBox";
      msgBox.transform.SetParent(transform);
      Canvas canvas = msgBox.AddComponent<Canvas>();
      canvas.renderMode = RenderMode.ScreenSpaceOverlay;
      canvas.sortingOrder = 32767;
      GameObject backImageGO = new GameObject();
      //GameObject titleImageGO = new GameObject();
      backImageGO.transform.SetParent(msgBox.transform);
      //titleImageGO.transform.SetParent(msgBox.transform);
      Image backImage = backImageGO.AddComponent<Image>();
      //Image titleImage = titleImageGO.AddComponent<Image>();
      GameObject titleGO = new GameObject();
      GameObject bodyGO = new GameObject();
      bodyGO.name = "Body";
      titleGO.transform.SetParent(msgBox.transform);
      bodyGO.transform.SetParent(msgBox.transform);
      Text titleText = titleGO.AddComponent<Text>();
      Text bodyText = bodyGO.AddComponent<Text>();
      RectTransform titleTransform = titleText.GetComponent<RectTransform>();
      RectTransform bodyTransform = bodyText.GetComponent<RectTransform>();

      // 1280x720 17 13, 1600x900 19 15
      titleText.font = Font.CreateDynamicFontFromOSFont("Arial", GetFontSizeScaled(17));
      titleText.fontSize = GetFontSizeScaled(17);
      titleText.fontStyle = FontStyle.Bold;
      titleText.text = string.Concat(" ", ID.NAME, " ", ID.VERSION, " Mod Messages  --  [ ALT + M ]");
      titleText.color = new Color32(199, 122, 23, 255);
      bodyText.font = Font.CreateDynamicFontFromOSFont("Arial", GetFontSizeScaled(13));
      bodyText.fontSize = GetFontSizeScaled(13);
      bodyText.fontStyle = FontStyle.Normal;
      bodyText.text = string.Join("", messages);
      bodyText.color = new Color32(255, 255, 255, 255);
      backImage.color = new Color(0f, 0f, 0f, 0.8f);
      //titleImage.color = new Color(0f, 0f, 0f, 0.45f);

      //Log.LogDebug(string.Concat("Plugin.ShowMessages Screen.width ", Screen.width, " Screen.height ", Screen.height));

      float backImageWidth = Screen.width/3.5f;
      float backImageHeight = Screen.height/3.5f;
      float titleImageHeight = 24;
      float bodyTextWidth = backImageWidth - 4;
      float bodyTextHeight = (backImageHeight - 4) - (titleImageHeight - titleImageHeight);

      //Log.LogDebug(string.Concat("Plugin.ShowMessages Image.width ", backImageWidth, " Image.height ", backImageHeight));

      backImage.rectTransform.sizeDelta = new Vector2(backImageWidth, backImageHeight);
      //titleImage.rectTransform.sizeDelta = new Vector2(backImageWidth, titleImageHeight);

      float backImageX = (Screen.width - ((backImage.rectTransform.rect.width * backImage.canvas.scaleFactor) / 2));
      float backImageY = ((Screen.height / 2) - ((backImage.rectTransform.rect.height * backImage.canvas.scaleFactor) / 2));

      //Log.LogDebug(string.Concat("Plugin.ShowMessages Image.x ", x, " Image.y ", y));

      backImageGO.transform.position = new Vector3(backImageX, backImageY);
      //titleImageGO.transform.position = new Vector3(backImageX, (backImageY + 4 + (backImageY / 2)) - (titleImageHeight * 2));
      titleTransform.sizeDelta = new Vector2(backImageWidth, backImageHeight);
      titleTransform.position = new Vector3(backImageX, backImageY);
      bodyTransform.sizeDelta = new Vector2(bodyTextWidth, bodyTextHeight);
      bodyTransform.position = new Vector3(backImageX + 6, backImageY - (titleImageHeight + (titleImageHeight / 2)));
    }
    internal int GetFontSizeScaled(float baseSize) {

      return (Mathf.RoundToInt((baseSize * (Screen.height / 720))));
    }
    internal void UpdateMessages() {

      Transform bodyTransform = transform.Find("MsgBox/Body");

      if (bodyTransform is null) return;

      GameObject bodyGO = bodyTransform.gameObject;

      if (bodyGO is null) return;

      Text bodyText = bodyGO.GetComponent<Text>();

      if (bodyText is null) return;

      bodyText.text = string.Join("", messages);
    }
    internal void AppendMessage(string message) {

      int length = messages.Length;
      string prefix = 0 < length ? "\n" : "";
      Array.Resize(ref messages, 1 + messages.Length);
      messages[length] = string.Concat(prefix, 1 + length, "  ", message);
      UpdateMessages();
    }
    internal void ReplaceMessage(string message, int index) {

      int length = messages.Length;

      if (index > length) return;

      if (index == length) { AppendMessage(message); return; }

      string prefix = 0 < index ? "\n" : "";
      messages[index] = string.Concat(prefix, 1 + index, "  ", message);
      UpdateMessages();
    }
  }
}
