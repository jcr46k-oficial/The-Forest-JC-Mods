using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;

// Offline test executable. Pass a patched DLL, the game's Managed path and a factor.
// Uses in-memory dummy inventory data. No save or game file is written.
class Tests
{
    const string Prefix = "TheForest.Items.Inventory.";
    static int checks;
    static readonly BindingFlags flags = BindingFlags.Instance | BindingFlags.Static |
        BindingFlags.Public | BindingFlags.NonPublic;
    static void Expect(bool pass, string name)
    {
        if (!pass) throw new Exception("Failed at " + name);
        checks++;
    }
    static object Empty(Type t)
    {
        var o = FormatterServices.GetUninitializedObject(t);
        GC.SuppressFinalize(o);
        return o;
    }
    static void Set(object o, string name, object value)
    {
        o.GetType().GetField(name, flags).SetValue(o, value);
    }
    static object Call(object o, string name, params object[] args)
    {
        return o.GetType().GetMethod(name, flags).Invoke(o, args);
    }
    static IDictionary Cache(object o, string name)
    {
        var table = (IDictionary)Activator.CreateInstance(o.GetType().GetField(name, flags).FieldType);
        Set(o, name, table);
        return table;
    }
    static readonly Dictionary<string, Assembly> libs = new Dictionary<string, Assembly>();
    static void Run(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e) {
            var name = new AssemblyName(e.Name).Name;
            if (libs.ContainsKey(name)) return libs[name];
            string file = Path.Combine(args[1], name + ".dll");
            if (!File.Exists(file)) return null;
            return libs[name] = Assembly.Load(File.ReadAllBytes(file));
        };
        var game = libs["Assembly-CSharp"] = Assembly.Load(File.ReadAllBytes(args[0]));
        int factor = Int32.Parse(args[2]);
        var it = game.GetType(Prefix + "InventoryItem", true);
        var db = Empty(game.GetType("TheForest.Items.ItemDatabase", true));
        db.GetType().GetField("_instance", flags).SetValue(null, db);
        var defs = Cache(db, "_itemsCache");
        var player = Empty(game.GetType(Prefix + "PlayerInventory", true));
        var bag = Cache(player, "_possessedItemCache");
        Set(player, "_equipmentSlots", Array.CreateInstance(game.GetType(Prefix + "InventoryItemView", true), 5));
                var ui = game.GetType("LocalMods.JCQOL");
        game.GetType("TheForest.Utils.LocalPlayer",true).GetField("Inventory",flags).SetValue(null,player);
        var cog=Empty(game.GetType("TheForest.Items.Craft.CraftingCog",true));
        Set(cog,"_inventory",player);
        var recipe=Empty(game.GetType("TheForest.Items.Craft.Receipe",true));var eligible = new Dictionary<int,int> {
            {29,5},{37,7},{56,1},{71,9},{175,5},{31,5},{41,4},{43,10},{49,5},{53,5},{54,4},{57,10},{67,10},{68,5},{82,10},
            {89,15},{92,10},{94,4},{97,10},{98,10},{99,10},{100,5},{109,10},{112,30},
            {113,30},{114,30},{115,10},{116,10},{126,10},{129,10},{131,3},{132,3},
            {137,10},{144,4},{178,15},{204,10},{206,30},{211,30},{212,5},{213,5},
            {262,5},{275,10},{276,10},{277,10},{278,10},{292,10},{293,10},{301,10},{307,10}
        };
        var storage = Empty(game.GetType("TheForest.Items.Core.ItemStorage+InventoryItemX", true));
        for (int id = -1; id <= 320; ++id)
        {
            int raw;
            bool selected = eligible.TryGetValue(id, out raw);
            if (!selected) raw = 7;
            int max = selected && raw > 1 ? raw * factor : raw;
            var def = Empty(game.GetType("TheForest.Items.Item", true));
            Set(def, "_id", id);
            Set(def, "_maxAmount", raw);
            defs[id] = def;
            Expect((int)Call(player, "GetMaxAmountOf", id) == max, "first lookup " + id);
            Set(def, "_maxAmount", 0);
            Expect((int)Call(player, "GetMaxAmountOf", id) == Int32.MaxValue, "unlimited " + id);
            Set(def, "_maxAmount", raw);
            var item = Empty(it);
            Set(item, "_itemId", id);
            bag[id] = item;
            foreach (int special in new int[] {-1, 0, 1, Int32.MaxValue, Int32.MaxValue / factor + 1})
            {
                Set(item, "_maxAmount", special);
                Expect((int)Call(item, "get_MaxAmount") == special, "special " + id);
            }
            Set(item, "_maxAmount", raw);
            Set(storage, "_itemId", id);
            Set(storage, "_maxAmount", raw);
            Expect((int)Call(storage, "get_MaxAmount") == raw, "storage " + id);
            Expect((int)Call(player, "GetMaxAmountOf", id) == max, "cached lookup " + id);
            Expect((int)Call(item, "Add", max - 1, false) == 0, "ordinary pickup " + id);
                        Set(recipe,"_productItemID",id);
            Expect((bool)Call(cog,"CanCarryProduct",recipe),"recipe " + id);
            Expect(ui==null,"sin contador");Expect((bool)Call(player, "HasRoomFor", id, 1), "room for last item " + id);
            Expect(!(bool)Call(player, "HasRoomFor", id, 2), "no room for two " + id);
            Expect((int)Call(item, "Add", 4, false) == 3, "overflow " + id);
            Expect(!(bool)Call(player, "HasRoomFor", id, 1), "full " + id);
            Expect((bool)Call(item, "Remove", 1), "consume " + id);
            Expect((int)Call(item, "Add", 1, true) == 1, "equipped reserve " + id);
            Expect((int)Call(item, "Add", 1, false) == 0, "refill " + id);
                        Expect(!(bool)Call(cog,"CanCarryProduct",recipe),"recipe full " + id);
            if(id==56){
                Set(item,"_maxAmountBonus",4);
                Expect((int)Call(player,"GetMaxAmountOf",id)==5*factor,"spear bag");
            }
            if(id==175){
                Expect((int)it.GetField("_amount",flags).GetValue(item)==5*factor,"dynamite");
                for(int k=0;k<5*factor;++k)Expect((bool)Call(item,"Remove",1),"use dynamite");
                Expect(!(bool)Call(item,"Remove",1),"empty dynamite");
                Expect((int)Call(item,"Add",max,false)==0,"refill dynamite");
            }Set(item, "_maxAmountBonus", 10);
            Expect((int)Call(player, "GetMaxAmountOf", id) == (raw+10)*(selected ? factor : 1), "bag bonus " + id);
            Expect((int)it.GetField("_maxAmount", flags).GetValue(item) == raw, "unchanged base " + id);
        }
        Console.WriteLine("{0}x passed {1} checks across {2} targeted stacks and excluded IDs.", factor, checks, eligible.Count);
    }
    static int Main(string[] args)
    {
        try { Run(args); return 0; }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
