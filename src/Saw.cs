using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Lean.Pool;
using System;

namespace AyeSaw {

  internal class Saw : MonoBehaviour {

    internal int id = -1;

    internal GameObject part = new GameObject();

    internal Trap_RotBlade blade = new Trap_RotBlade();

    internal Build_Info buildInfo = new Build_Info();

    internal TopOnHit topHit = new TopOnHit();

    internal SawCollision collision = new SawCollision();

    private Coroutine? bladeRoutine;

    private Coroutine? chuckRoutine;

    private Coroutine? repairRoutine;

    //private Particle_Handler[] particleHandlers = [];

    private Dictionary<Material, Particle_Handler> particleHandlers = new Dictionary<Material, Particle_Handler>();

    private AudioClip bladeAudioClip = null!;

    private AudioSource bladeAudioSource = null!;

    private float previousChuckTime = 0f;

    private float previousRepairTime = 0f;

    private float elapsedTime = 0f;

    private float chuckTime = 0f;

    private float repairTime = 0f;

    private float thisChuckTime = 0f;

    private float thisRepairTime = 0f;

    private float rotateStartTime = 0f;

    private const float SPEED = 888f;

    private const float RUNTIME = 2.5f;

    private const float HALFTIME = RUNTIME * 0.5f;

    private enum Material {
      Metal,
      Rock,
      Wood_Tree,
      Wood_Log,
      Wood_Plank
    }
    private Build_Event_Center eventCenter = new Build_Event_Center();

    internal void Initialize (int id, GameObject part, Trap_RotBlade blade, Build_Info buildInfo, TopOnHit topHit, SawCollision collision) {

      this.id = id;
      this.part = part;
      this.blade = blade;
      this.buildInfo = buildInfo;
      this.topHit = topHit;
      this.collision = collision;
    }
    private void Start() {

      GetBladeAudioClip();
      GetParticleHandlers();
      eventCenter = Init.ins.EventCenter;
      eventCenter.On_GetOn_MainSeat.AddListener(OnGetOnMainSeat);
    }
    private void OnGetOnMainSeat(Top_Info topInfo) {

      if (!topInfo.BIs_Dictionary.TryGetValue(this.buildInfo.Dictionary_Key, out Build_Info info)) return;

      repair(info);
    }
    internal AudioClip? GetBladeAudioClip() {

      if (bladeAudioClip is not null) return bladeAudioClip;

      Trap_Mgr.TrapSelfSoundSet? sound = null;

      for (int i = 0; i < Trap_Mgr.ins._TrapSelfSoundSets.Length; i++) {

        sound = Trap_Mgr.ins._TrapSelfSoundSets[i];

        if (Trap_Mgr.TrapSelfSound.RoundSaw == sound.type) break;
      }
      if (sound is null) return null;

      bladeAudioClip = sound.clip;

      return bladeAudioClip;
    }
    internal void PlayBladeAudio() {

      bladeAudioSource = Sound_Mgr.ins.Play_SoundClip_Directly(bladeAudioClip, 1f, blade._rotMR.transform.position);
      Craft_Mgr.ins.Play_Workbench_SoundSFX(Craft_Mgr.WorkbenchType.CuttingWorkbench, Craft_Mgr.SoundType.Craft);
    }
    internal void GetParticleHandlers() {

      //WeaponHit_Set.HitInfo? materialInfo = null;
	  WeaponHit_Set hitSet = Tool_Interact_Mgr.ins._weaponHitNameToSet["Axe_Iron_Hit_Set"];

      if (hitSet is null || hitSet.HitSettings is null) return;

      for (int i = 0; i < hitSet.HitSettings.Length; i++) {

        // Creature
        //Plugin.Log.LogDebug(string.Concat("Saw.GetParticleHandlers HitSoundMat ", hitSet.HitSettings[i].hitSoundMat.name, " HitSettings.Length ", hitSet.HitSettings.Length));

        if (hitSet.HitSettings[i] is null || hitSet.HitSettings[i].hitSoundMat is null || hitSet.HitSettings[i].hitSoundMat.name is null) continue;

        if (HasSetForMaterial(hitSet.HitSettings[i].hitSoundMat.name, Material.Wood_Tree)) { SetParticleHandler(hitSet.HitSettings[i], Material.Wood_Tree); continue; }

        if (HasSetForMaterial(hitSet.HitSettings[i].hitSoundMat.name, Material.Metal))  { SetParticleHandler(hitSet.HitSettings[i], Material.Metal); continue; }

        if (HasSetForMaterial(hitSet.HitSettings[i].hitSoundMat.name, Material.Rock))  { SetParticleHandler(hitSet.HitSettings[i], Material.Rock); continue; }

        if (2 < particleHandlers.Count) break;
      }
    }
    private bool HasSetForMaterial(string setName, Material key) {

      //Plugin.Log.LogDebug(string.Concat("Saw.HasSetForMaterial ", key.ToString(), " Set ", setName));

      return string.Equals(key.ToString(), setName, StringComparison.OrdinalIgnoreCase);
    }
    private void SetParticleHandler(WeaponHit_Set.HitInfo? materialInfo, Material key) {

      if (materialInfo is null || materialInfo.hitParticles is null || 1 > materialInfo.hitParticles.Length) return;

      particleHandlers[key] = materialInfo.hitParticles[0];
    }
    internal bool IsNotRepairing() {

      return (repairRoutine is null) ? true : false;
    }
    internal bool IsNotChucking() {

      return (chuckRoutine is null) ? true : false;
    }
    internal bool IsNotRotating() {

      return (bladeRoutine is null) ? true : false;
    }
    internal bool IsRepairing() {

      return (repairRoutine is null) ? false : true;
    }
    internal bool IsChucking() {

      return (chuckRoutine is null) ? false : true;
    }
    internal bool IsRotating() {

      return (bladeRoutine is null) ? false : true;
    }
    internal void repair(Build_Info buildInfo) {

      buildInfo.BaIs_HP_Lefts[0] = 999999;
      buildInfo.Shards_HP_All = 999999;
      buildInfo.Shards_HP_Left = 999999;
      Build_System.Ins.ChangeDamagedBI_Color(buildInfo);

      if (buildInfo.DamagedRender is not null) buildInfo.DamagedRender.enabled = false;
    }
    private IEnumerator EnumerateRepair() {

      while (buildInfo is not null && RUNTIME > (Time.time - rotateStartTime)) {

        previousRepairTime = repairTime;
        repairTime = (Time.time - rotateStartTime);
        thisRepairTime = thisRepairTime + (repairTime - previousRepairTime);

        if (thisRepairTime > 0.3f && buildInfo is not null) {

          repair(buildInfo);
          thisRepairTime = 0f;
        }
        yield return null;
      }
      repairRoutine = null;
      if (bladeAudioSource is not null) bladeAudioSource.Stop();
    }
    private Material GetMaterial(Battle_Info battleInfo) {

      if (battleInfo.FatherBI is null || battleInfo.FatherBI._soundObj is null || battleInfo.FatherBI._soundObj._soundMatName is null) return Material.Metal;

      //Plugin.Log.LogDebug(string.Concat("SawCollision.OnCollisionEnter SoundMatName ", battleInfo.FatherBI._soundObj._soundMatName));

      string key = battleInfo.FatherBI._soundObj._soundMatName;

      if (IsWoodMaterial(key)) return Material.Wood_Tree;

      if (string.Equals(Material.Rock.ToString(), key, StringComparison.OrdinalIgnoreCase)) return Material.Rock;

      return Material.Metal;
    }
    private bool IsWoodMaterial(string key) {

      if (string.Equals(Material.Wood_Tree.ToString(), key, StringComparison.OrdinalIgnoreCase)
       || string.Equals(Material.Wood_Log.ToString(), key, StringComparison.OrdinalIgnoreCase)
       || string.Equals(Material.Wood_Plank.ToString(), key, StringComparison.OrdinalIgnoreCase)) return true;

      return false;
    }
    internal void Cut(Battle_Info battleInfo, Collision collision) {

      if (IsNotRotating()) { PlayBladeAudio(); RotateBlade(GetMaterial(battleInfo)); }

      //saw.ShowHitDecal(collision.contacts[0].point, collision.contacts[0].normal);

      topHit.None_Collision_On_RayHit(battleInfo, collision.contacts[0].point, collision.contacts[0].normal, 99999, true);

      //NotificationSystem.ins.Add_Notice("AyeSaw Mod Cut", Color.white, autoTranslation: false);

      if (IsRepairing() || buildInfo is null) return;

      repairTime = 0f;
      previousRepairTime = 0f;
      thisRepairTime = 0f;
      repairRoutine = StartCoroutine(EnumerateRepair());
    }
    private void BladeChuck(Material key) {

      if (IsChucking() || blade is null || particleHandlers.Count < 1) return;

      chuckTime = 0f;
      previousChuckTime = 0f;
      thisChuckTime = 0f;
      chuckRoutine = StartCoroutine(EnumerateChuck(key));
    }
    private IEnumerator EnumerateChuck(Material key) {

      while (blade is not null && 2.2f > (Time.time - rotateStartTime)) {

        previousChuckTime = chuckTime;
        chuckTime = (Time.time - rotateStartTime);
        thisChuckTime = thisChuckTime + (chuckTime - previousChuckTime);

        //  && particleHandlers.TryGetValue(key, out Particle_Handler particleHandler)
        if (thisChuckTime > 0.1f && blade is not null && particleHandlers.TryGetValue(key, out Particle_Handler particleHandler)) {

          Particle_Handler particles = LeanPool.Spawn(particleHandler, Smash_Fallen_Manager.ins._HitParticleRecycle);
          particles.transform.position = (new Vector3(0.39f,0.07f,-0.61f) + blade._rotMR.transform.position);
          LeanPool.Despawn(particles, 5f);
          thisChuckTime = 0f;
        }
        yield return null;
      }
      chuckRoutine = null;
    }
    private void RotateBlade(Material key) {

      if (IsRotating() || blade is null) return;

	  blade._rotMR.staticShadowCaster = false;
      rotateStartTime = Time.time; // <-- Start Time for Blade enumerator

      if (IsChucking()) return;

      BladeChuck(key);

      bladeRoutine = StartCoroutine(EnumerateBlade());
    }
    private IEnumerator EnumerateBlade() {

      elapsedTime = 0f;

      while (blade is not null && RUNTIME > (Time.time - rotateStartTime)) {

        float time = Time.time;
        elapsedTime = time - rotateStartTime;
        Transform t = blade._rotMR.transform;

        if (elapsedTime < HALFTIME && blade is not null) {

            t.localEulerAngles = new Vector3(0f, 0f, t.localEulerAngles.z - Time.deltaTime * SPEED * 1f);
            yield return null;
        }
        float rate = Mathf.Min(1f, (elapsedTime - HALFTIME) / HALFTIME);
        float thisRate = 1f - rate;
        t.localEulerAngles = new Vector3(0f, 0f, t.localEulerAngles.z - Time.deltaTime * SPEED * thisRate);
        yield return null;
      }
	  if (blade is not null) blade._rotMR.staticShadowCaster = true;
      bladeRoutine = null;
    }
    private void OnDestroy() {

      //Plugin.Log.LogDebug(string.Concat("Saw.OnDestroy Name ", gameObject.name, " Tag ", gameObject.tag, " ID ", gameObject.GetInstanceID()));

      StopAllCoroutines();
      part = null!;
      blade = null!;
      buildInfo = null!;
      topHit = null!;
      collision = null!;
      bladeRoutine = null;
      chuckRoutine = null;
      repairRoutine = null;
      bladeAudioClip = null!;
      bladeAudioSource = null!;
      particleHandlers = null!;
      eventCenter.On_GetOn_MainSeat.RemoveListener(OnGetOnMainSeat);
      eventCenter = null!;
    }
  }
}
