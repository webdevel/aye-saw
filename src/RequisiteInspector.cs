using System;
using System.Runtime.Remoting;
using System.Reflection;

namespace AyeSaw {

  internal class RequisiteInspector {

    internal struct EnumType {

      internal string name;

      internal string[] fieldNames;
    }
    private struct Requisite {

      internal string assemblyName;

      internal string typeName;

      internal EnumType[] enumTypes;

      internal string[] methodNames;

      internal string[] fieldNames;
    }
    private static readonly Requisite[] requisites = {
      new Requisite {
        assemblyName = "Trap",
        typeName = "Trap_RotBlade",
        methodNames = new string[] { },
        fieldNames = new string[] { "_RotAxis", "_TrapSelfDmg", "_TrapDamage", "_AllowSelfSmash", "_HitReact", "_TriggerInterval", "_rotMR" },
        enumTypes = new EnumType[] { new EnumType { name = "RotAxis", fieldNames = new string[] { "X_AxisRotate", "Y_AxisRotate", "Z_AxisRotate"} } }
      },
      new Requisite {
        assemblyName = "Global_Funcs",
        typeName = "Global_Infos",
        methodNames = new string[] { },
        fieldNames = new string[] { "_IsWorldScene" },
        enumTypes = new EnumType[] { }
      },
      new Requisite {
        assemblyName = "Build_System",
        typeName = "Battle_Info",
        methodNames = new string[] { },
        fieldNames = new string[] { "FatherBI" },
        enumTypes = new EnumType[] { }
      },
      new Requisite {
        assemblyName = "Build_System",
        typeName = "Build_Info",
        methodNames = new string[] { },
        fieldNames = new string[] { "DamagedRender", "top_Info", "BaIs_HP_Lefts", "Shards_HP_All", "Shards_HP_Left", "Dictionary_Key", "_soundObj" },
        enumTypes = new EnumType[] { }
      },
       new Requisite {
        assemblyName = "Build_System",
        typeName = "Top_Info",
        methodNames = new string[] { },
        fieldNames = new string[] { "RoboTop_IsDirty", "NeedSaveRoboCubes", "BIs_Dictionary" },
        enumTypes = new EnumType[] { }
      },
       new Requisite {
        assemblyName = "Build_System",
        typeName = "Smash_Fallen_Manager",
        methodNames = new string[] { },
        fieldNames = new string[] { "_HitParticleRecycle" },
        enumTypes = new EnumType[] { }
      },
     new Requisite {
        assemblyName = "Build_System",
        typeName = "TopOnHit",
        methodNames = new string[] { "None_Collision_On_RayHit" },
        fieldNames = new string[] { },
        enumTypes = new EnumType[] { }
      },
      new Requisite {
        assemblyName = "Hand_Tools",
        typeName = "Tool_Interact_Mgr",
        methodNames = new string[] { },
        fieldNames = new string[] { "_weaponHitNameToSet" },
        enumTypes = new EnumType[] { }
      },
      new Requisite {
        assemblyName = "Sound_FX",
        typeName = "WeaponHit_Set",
        methodNames = new string[] { },
        fieldNames = new string[] { "HitSettings" },
        enumTypes = new EnumType[] { new EnumType { name = "HitInfo", fieldNames = new string[] { "hitSoundMat", "hitParticles" } } }
      },
      new Requisite {
        assemblyName = "Sound_FX",
        typeName = "Particle_Handler",
        methodNames = new string[] { },
        fieldNames = new string[] { },
        enumTypes = new EnumType[] { }
      },
      new Requisite {
        assemblyName = "Sound_FX",
        typeName = "Sound_Mgr",
        methodNames = new string[] { "Play_SoundClip_Directly" },
        fieldNames = new string[] { },
        enumTypes = new EnumType[] { }
      },
      new Requisite {
        assemblyName = "Sound_FX",
        typeName = "Sound_Object",
        methodNames = new string[] { },
        fieldNames = new string[] { "_soundMatName" },
        enumTypes = new EnumType[] { }
      },
      new Requisite {
        assemblyName = "UI",
        typeName = "Craft_Mgr",
        methodNames = new string[] { "Play_Workbench_SoundSFX" },
        fieldNames = new string[] { },
        enumTypes = new EnumType[] { new EnumType { name = "WorkbenchType", fieldNames = new string[] { "CuttingWorkbench" } },
                                     new EnumType { name = "SoundType", fieldNames = new string[] { "Craft" } } }
      },
      new Requisite {
        assemblyName = "Build_System",
        typeName = "Init",
        methodNames = new string[] { },
        fieldNames = new string[] { "EventCenter" },
        enumTypes = new EnumType[] { }
      },
      new Requisite {
        assemblyName = "Build_System",
        typeName = "Build_System",
        methodNames = new string[] { "ChangeDamagedBI_Color" },
        fieldNames = new string[] { },
        enumTypes = new EnumType[] { }
      },
      new Requisite {
        assemblyName = "Build_System",
        typeName = "Build_Event_Center",
        methodNames = new string[] { },
        fieldNames = new string[] { "On_GetOn_MainSeat" },
        enumTypes = new EnumType[] { }
      },
      new Requisite {
        assemblyName = "Trap",
        typeName = "Trap_Mgr",
        methodNames = new string[] {  },
        fieldNames = new string[] { "_TrapSelfSoundSets" },
        enumTypes = new EnumType[] { new EnumType { name = "TrapSelfSoundSet", fieldNames = new string[] { } },
                                     new EnumType { name = "TrapSelfSound", fieldNames = new string[] { "RoundSaw" } } }
      }
    };
    internal static string message = "";

    // Return true on fail
    internal static bool HasFailed() {

      /*Plugin.Log.LogDebug(string.Concat("RequisiteInspector.Inspect AssemblyName ",
                          typeof(Sound_Object).Assembly.GetName().Name, " TypeName ", typeof(Sound_Object).FullName));*/

      for (int i = 0; i < requisites.Length; i++) {

        if (HasFailedAssembly(ref requisites[i], out Assembly assembly)) return true;

        if (HasFailedType(ref requisites[i], out Type classType)) return true;

        if (HasFailedField(ref classType, ref requisites[i].fieldNames, out FieldInfo fieldInfo)) return true;

        if (HasFailedMethod(ref classType, ref requisites[i].methodNames, out MethodInfo methodInfo)) return true;

        if (HasFailedEnum(ref assembly, ref classType, ref requisites[i], out Type enumType)) return true;
      }
      return false; // <-- False, we did NOT fail
    }
    private static bool HasFailedAssembly(ref readonly Requisite requisite, out Assembly assembly) {

      try {

        assembly = Assembly.Load(requisite.assemblyName);

      } catch (Exception e) {

        Plugin.Log.LogDebug(string.Concat("RequisiteInspector.HasFailedAssembly ", requisite.assemblyName, " ", e.Message));
        message = string.Concat("ASSEMBLY FAIL ", requisite.assemblyName);

        assembly = null!;

        return true;
      }
      return false;
    }
    private static bool HasFailedType(ref readonly Requisite requisite, out Type classType) {

      classType = null!;

      try {
        ObjectHandle handle = Activator.CreateInstance(requisite.assemblyName, requisite.typeName);

        if (handle is null) return true;

        classType = handle.Unwrap().GetType();

        if (classType is null) return true;

      } catch (Exception e) {

        Plugin.Log.LogDebug(string.Concat("RequisiteInspector.HasFailedType ", requisite.typeName, " ", e.Message));
        message = string.Concat("TYPE FAIL ", requisite.typeName);

        return true;
      }
      return false;
    }
    private static bool HasFailedField(ref readonly Type classType, ref readonly string[] fieldNames, out FieldInfo fieldInfo) {

      fieldInfo = null!;

      for (int i = 0; i < fieldNames.Length; i++) {

        try {
          fieldInfo = classType.GetField(fieldNames[i]);

          if (fieldInfo is null) throw new ArgumentException(string.Concat("Field null ", fieldNames[i]));

        } catch (Exception e) {

          Plugin.Log.LogDebug(string.Concat("RequisiteInspector.HasFailedField ", fieldNames[i], " ", e.Message));
          message = string.Concat("FIELD FAIL ", fieldNames[i]);

          return true;
        }
      }
      return false;
    }
    private static bool HasFailedMethod(ref readonly Type classType, ref readonly string[] methodNames, out MethodInfo methodInfo) {

      methodInfo = null!;

      for (int i = 0; i < methodNames.Length; i++) {

        try {
          methodInfo = classType.GetMethod(methodNames[i]);

          if (methodInfo is null) throw new ArgumentException(string.Concat("Method null ", methodNames[i]));

        } catch (Exception e) {

          Plugin.Log.LogDebug(string.Concat("RequisiteInspector.HasFailedMethod ", methodNames[i], " ", e.Message));
          message = string.Concat("METHOD FAIL ", methodNames[i]);

          return true;
        }
      }
      return false;
    }
    private static bool HasFailedEnum(ref readonly Assembly assembly, ref readonly Type classType, ref readonly Requisite requisite, out Type enumType) {

      enumType = null!;

      for (int i = 0; i < requisite.enumTypes.Length; i++) {

        try {
          enumType = assembly.GetType(string.Concat(classType.Name, "+", requisite.enumTypes[i].name));

          if (enumType is null) throw new ArgumentException(string.Concat("Enum null ", requisite.enumTypes[i].name));

        } catch (Exception e) {

          Plugin.Log.LogDebug(string.Concat("RequisiteInspector.HasFailedEnum ", requisite.enumTypes[i].name, " ", e.Message));
          message = string.Concat("ENUM FAIL ", requisite.enumTypes[i].name);

          return true;
        }

        if (HasFailedEnumField(ref enumType, ref requisite.enumTypes[i].fieldNames, out FieldInfo enumFieldInfo)) return true;
      }
      return false;
    }
    private static bool HasFailedEnumField(ref readonly Type enumType, ref readonly string[] fieldNames, out FieldInfo enumFieldInfo) {

      enumFieldInfo = null!;

      for (int i = 0; i < fieldNames.Length; i++) {

        try {
          enumFieldInfo = enumType.GetField(fieldNames[i]);

          if (enumFieldInfo is null) throw new ArgumentException(string.Concat("EnumField null ", fieldNames[i]));

        } catch (Exception e) {

          Plugin.Log.LogDebug(string.Concat("RequisiteInspector.HasFailedEnumField ", fieldNames[i], " ", e.Message));
          message = string.Concat("ENUM FIELD FAIL ", fieldNames[i]);

          return true;
        }
      }
      return false;
    }
  }
}
