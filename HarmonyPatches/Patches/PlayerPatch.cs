
using HarmonyLib;
using IF_Teleporter.DataClasses;
using IF_Teleporter.Managers;
using UnityEngine;

namespace IF_Teleporter.HarmonyPatches.Patches
{
    [HarmonyPatch(typeof(Player), nameof(Player.Awake))]
    public class PlayerPatch
    {
        // Declare the static field at the class level
        public static TeleManager MyTeleManager;
        public static MySaveData SaveData;
        
        
        [HarmonyPostfix]
        public static void Postfix(Player __instance)
        {
            Plugin.LogDebug("Player Awake Start");
            SaveData = new MySaveData();
            SaveData.Load();
            MyTeleManager = new TeleManager(SaveData);

        }
    }
    
    [HarmonyPatch(typeof(IngameMenu), nameof(IngameMenu.SaveGameAsync))]
    public class SaveGameAsyncPatch
    {
        [HarmonyPrefix]
        public static bool PreFix()
        {

            PlayerPatch.SaveData.Save();
            return true;
        }
    }
}
    
    




