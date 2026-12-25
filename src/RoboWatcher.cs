using UnityEngine;
using UnityEngine.Events;

namespace AyeSaw {

  public class RoboWatcher : MonoBehaviour {

    private int last = 0;

    public UnityEvent<Transform> onRoboAdd = new UnityEvent<Transform>();

    public UnityEvent<Transform> onRoboRemove = new UnityEvent<Transform>();

    private void Awake() {

      last = transform.childCount;
    }
    private void OnTransformChildrenChanged() {

      int count = transform.childCount;

      if (count > last) onRoboAdd.Invoke(transform.GetChild(count - 1));

      last = count;
    }
    // use with robo part remove
    private void OnDestroy() {

      onRoboRemove.Invoke(transform);
      onRoboAdd = null!;
      onRoboRemove = null!;
    }
  }
}

