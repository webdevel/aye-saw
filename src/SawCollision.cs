using UnityEngine;
using System.Collections.Generic;
using System;

namespace AyeSaw {

  public class SawCollision : MonoBehaviour {

    private enum Layer {

      Default = 0,
      TransparentFX = 1,
      IgnoreRaycast = 2,
      Ivy = 3,
      Water = 4,
      UI = 5,
      Wheel = 6,
      Trap = 7,
      Scene = 8,
      Armor = 9,
      Battle = 10,
      Build = 11,
      Preview = 12,
      Creature = 13,
      Ragdoll = 14,
      Bullet = 15,
      Projectile = 16,
      Culling = 17,
      Smashed = 18,
      AntiCreature = 19,
      AntiWall = 20,
      DroppedItem = 21,
      SFE = 22,
      AntiWheel = 23
    }
    private static LayerMask hitMask
      = (1 << (int)Layer.Scene)
      | (1 << (int)Layer.Build);

    private static LayerMask ignoreCollisionMask
      = (1 << (int)Layer.Build)
      | (1 << (int)Layer.Creature)
      | (1 << (int)Layer.Ragdoll)
      | (1 << (int)Layer.Scene)
      | (1 << (int)Layer.DroppedItem)
      | (1 << (int)Layer.Smashed);

    private int IID = -1;

    private GameObject lastCollision = null!;

    internal static Dictionary<int, Saw> saws = new Dictionary<int, Saw>();

    private void Start() {

      //for (int i = 0; i < 32; i++) Plugin.Log.LogDebug(string.Concat(i, " ", LayerMask.LayerToName(i)));
    }
    private static bool IsIgnoreCollision(int layer) {

      return (ignoreCollisionMask & (1 << layer)) != 0;
    }
    private static bool IsNotHit(int layer) {

      return (hitMask & (1 << layer)) == 0;
    }
    private void OnCollisionEnter(Collision collision) {

      // mitigate duplicate collisions
      int iid = collision.gameObject.GetInstanceID();
      GameObject thisCollision = collision.gameObject;

      /*
      if (1 > saws.Count
       || lastCollision == thisCollision
       || (int)Layer.Battle != collision.gameObject.layer
       || collision.collider.transform.parent is null
       || IsNotCuttable(collision.collider.transform.parent.name)) return;
       */

      if (!Global_Infos.ins._IsWorldScene
       || saws is null
       || 1 > saws.Count
       || collision.collider.transform.parent is null
       || IsIgnoreCollision(collision.gameObject.layer)) return;

      Battle_Info battleInfo = collision.gameObject.GetComponent<Battle_Info>();

      if (battleInfo is null || collision.contacts is null || collision.contacts.Length < 1) return;

      Collider thisCollider = collision.contacts[0].thisCollider;

      if (thisCollider.transform.parent is null) return;

      GameObject colliderSaw = thisCollider.transform.parent.gameObject;
      int colliderSawId = colliderSaw.GetInstanceID();

      // this collision handler is only for aye saw enabled colliders
      if (!saws.TryGetValue(colliderSawId, out Saw saw) || !colliderSaw.name.StartsWith("Rotating_Saw", StringComparison.OrdinalIgnoreCase)) return;

      // mitigate duplicate collisions
      iid = collision.gameObject.GetInstanceID();
      thisCollision = collision.gameObject;

      //if (IID == iid || lastCollision == thisCollision) return;

      IID = iid;
      lastCollision = thisCollision;

      // do not cut other saws
      if (collision.collider.transform.parent.gameObject.name.StartsWith("Rotating_Saw", StringComparison.OrdinalIgnoreCase)) return;

      saw.Cut(battleInfo, collision);
    }
    private static bool IsNotCuttable(string name) {

      return ((-1 != name.IndexOf("fract", StringComparison.OrdinalIgnoreCase)
            || -1 == name.IndexOf("tree", StringComparison.OrdinalIgnoreCase)
            || -1 == name.IndexOf("stump", StringComparison.OrdinalIgnoreCase)
            || -1 == name.IndexOf("wood", StringComparison.OrdinalIgnoreCase)
            || -1 == name.IndexOf("debris", StringComparison.OrdinalIgnoreCase))
            && -1 == name.IndexOf("_pine", StringComparison.OrdinalIgnoreCase)) ? true : false;
    }
    internal void SetSaws(Dictionary<int, Saw> s) {

      saws = s;
    }
    private void OnDestroy() {

      saws = null!;
      lastCollision = null!;
    }
  }
}
