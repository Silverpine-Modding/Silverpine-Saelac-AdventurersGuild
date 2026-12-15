using System;
using System.Reflection;
using BepInEx.Bootstrap;

namespace AdventurersGuild;

internal static class PartyBridge
{
    internal const string Id = "silverpine.companionparty";
    internal static Func<NeuralNPC, bool> Unavailable = _ => false, IsDown = _ => false;
    internal static Action<NeuralNPC> Prepare = _ => { }, Assist = _ => { };
    internal static Func<NeuralNPC, string, int, string, bool> Pay;
    internal static bool TryPay(NeuralNPC npc,string receipt,int gold,string item)
    {
        if (!npc || Pay==null) return false;
        try { return Pay(npc,receipt,gold,item); }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Guild transfer {receipt} held for retry: {ex.Message}");
            return false;
        }
    }

    internal static void Bind()
    {
        if (!Chainloader.PluginInfos.TryGetValue(Id, out var info)) return;
        var api = info.Instance?.GetType().Assembly.GetType("CompanionParty.ExpeditionApi");
        if (api == null) { Plugin.Log.LogWarning("Companion Party lacks the expedition API. The guild will hold member earnings."); return; }
        T Method<T>(string name) where T : Delegate
        {
            var method=api.GetMethod(name,BindingFlags.Static | BindingFlags.Public) ?? throw new MissingMethodException(api.FullName,name);
            return (T)method.CreateDelegate(typeof(T));
        }
        // Publish the optional integration only after checking the entire API.
        try
        {
            var register=Method<Action<Func<NeuralNPC,bool>,Func<NeuralNPC,bool>>>("Register");
            var unavailable=Method<Func<NeuralNPC,bool>>("Unavailable");
            var down=Method<Func<NeuralNPC,bool>>("IsDown");
            var prepare=Method<Action<NeuralNPC>>("Prepare");
            var assist=Method<Action<NeuralNPC>>("Assist");
            var pay=Method<Func<NeuralNPC,string,int,string,bool>>("Pay");
            register(Expeditions.Assigned,Expeditions.CanFight);
            Unavailable=unavailable; IsDown=down; Prepare=prepare; Assist=assist; Pay=pay;
        }
        catch (Exception ex) { Plugin.Log.LogWarning($"Companion Party integration unavailable. The guild will hold member earnings. {ex.Message}"); }
    }
}
